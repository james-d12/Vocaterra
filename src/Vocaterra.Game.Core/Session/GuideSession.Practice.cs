using System.Globalization;
using System.Text;
using Vocaterra.Game.Core.Event;
using Vocaterra.Game.Core.Language.Checks;
using Vocaterra.Game.Core.Language.Learner;
using Vocaterra.Game.Core.Language.Phrases;
using Vocaterra.Game.Core.Language.Words;
using Vocaterra.Game.Core.Npc;
using Vocaterra.Nlp.Core.Audio;

namespace Vocaterra.Game.Core.Session;

/// <summary>
/// Result of one direct journal practice attempt (ON02): graded without opening a live NPC turn or applying any world side effects.
/// </summary>
/// <param name="PhraseId">The practised phrase id.</param>
/// <param name="Text">What the player typed or spoke.</param>
/// <param name="Understood">Whether the attempt matched the target phrase.</param>
/// <param name="Assisted">Whether help/card was visible before answering (keeps assisted and independent attempts distinct).</param>
/// <param name="Errors">Grammar/spelling errors reported by the core, if any.</param>
/// <param name="ExpectedSpanish">The target phrase's model Spanish.</param>
/// <param name="Correction">A gentle correction or recast if available.</param>
public sealed record PracticeOutcome(
    string PhraseId,
    string Text,
    bool Understood,
    bool Assisted,
    IReadOnlyList<GuideError> Errors,
    string ExpectedSpanish,
    string? Correction);

// Direct journal practice and phrase favourites (ON02): reuses PhraseProgress and ReviewDeck spacing without opening a live NPC turn
// or executing coins/items/quest side effects.
public abstract partial class GuideSession
{
    private readonly HashSet<string> _favouritePhrases = new(StringComparer.Ordinal);

    /// <summary>The phrase ids the player marked as favourites (ON02/ON04). Marking a favourite earns no speaking credit.</summary>
    public IReadOnlySet<string> FavouritePhrases => _favouritePhrases;

    /// <summary>Whether a phrase is currently favourited.</summary>
    /// <param name="phraseId">The phrase sheet id.</param>
    public bool IsFavouritePhrase(string phraseId) => _favouritePhrases.Contains(phraseId);

    /// <summary>Toggles a phrase as a favourite (ON02). Never grants speaking credit or touches learning progress.</summary>
    /// <param name="phraseId">The phrase sheet id.</param>
    /// <returns>True if the phrase is now favourited; false if it was removed.</returns>
    public bool ToggleFavouritePhrase(string phraseId)
    {
        ArgumentNullException.ThrowIfNull(phraseId);
        if (_favouritePhrases.Remove(phraseId))
        {
            return false;
        }

        _favouritePhrases.Add(phraseId);
        return true;
    }

    internal IReadOnlyList<string>? CaptureFavouritePhrases() =>
        _favouritePhrases.Count == 0 ? null : _favouritePhrases.Order(StringComparer.Ordinal).ToArray();

    internal void RestoreFavouritePhrases(IReadOnlyList<string>? favourites)
    {
        _favouritePhrases.Clear();
        if (favourites is null)
        {
            return;
        }

        foreach (var id in favourites)
        {
            if (Phrases.Find(id) is not null)
            {
                _favouritePhrases.Add(id);
            }
        }
    }

    /// <summary>
    /// Resolves the evaluation prompt for direct journal practice of a phrase (ON02).
    /// </summary>
    /// <param name="phraseId">The phrase sheet id.</param>
    public string? PracticePromptFor(string phraseId)
    {
        ArgumentNullException.ThrowIfNull(phraseId);
        var row = Phrases.Find(phraseId);
        if (row is not { IsLearnerPhrase: true })
        {
            return null;
        }

        if (!string.IsNullOrEmpty(row.Prompt) && Bundle.Prompts.ContainsKey(row.Prompt))
        {
            return row.Prompt;
        }

        return PhraseReviews.Create(phraseId, Phrases, Bundle)?.Prompt ?? (Bundle.Prompts.ContainsKey("guide.open") ? "guide.open" : Bundle.Prompts.Keys.FirstOrDefault());
    }

    /// <summary>
    /// Practises a phrase directly inside the journal synchronously (ON02): evaluates in an isolated throwaway context so coins,
    /// items, NPC state, and quests are never affected. Updates the single learning history (<see cref="Learner"/> and <see cref="PhraseProgress"/>)
    /// while keeping assisted and independent attempts distinct and respecting existing spacing rules.
    /// </summary>
    /// <param name="phraseId">The phrase sheet id.</param>
    /// <param name="text">What the learner typed or said.</param>
    /// <param name="assisted">Whether the learner had help/card revealed before answering.</param>
    /// <param name="input">Typed or spoken input kind.</param>
    public PracticeOutcome PractisePhrase(string phraseId, string text, bool assisted, InputKind input = InputKind.Typed)
    {
        ArgumentNullException.ThrowIfNull(phraseId);
        ArgumentNullException.ThrowIfNull(text);
        var row = Phrases.Find(phraseId) ?? throw new ArgumentException($"Unknown phrase '{phraseId}'.", nameof(phraseId));
        var prompt = PracticePromptFor(phraseId) ?? throw new InvalidOperationException($"No evaluation prompt for phrase '{phraseId}'.");
        var grader = new CheckGrader(Bundle, WorldSeed, Phrases);
        var grade = grader.GradePromptTyped(prompt, text, input, StoredTime, StateDigest());
        return ApplyPracticeGrade(new PracticeRequest(row.Id, prompt, assisted), grade, StoredTime.UnixSeconds);
    }

    /// <summary>
    /// Submits a direct journal practice attempt asynchronously on the turn worker (ON02), supporting both typed and spoken input
    /// without opening a live NPC turn or applying world side effects.
    /// </summary>
    /// <param name="phraseId">The phrase sheet id.</param>
    /// <param name="assisted">Whether help/card was revealed before answering.</param>
    /// <param name="source">Typed, Clip, Speak, or Wav.</param>
    /// <param name="text">Typed or synthesized text, or null for clip/wav.</param>
    /// <param name="clip">Spoken audio clip, or null.</param>
    /// <param name="wavPath">Optional wav file path.</param>
    public TurnRequest SubmitPractice(string phraseId, bool assisted, TurnSource source, string? text, PcmClip? clip = null, string? wavPath = null)
    {
        ArgumentNullException.ThrowIfNull(phraseId);
        var prompt = PracticePromptFor(phraseId) ?? throw new ArgumentException($"Phrase '{phraseId}' cannot be practised.", nameof(phraseId));
        return Submit(source, text, clip, wavPath, cursor: null, check: null, diaryPrompt: null, practice: new PracticeRequest(phraseId, prompt, assisted));
    }

    /// <summary>
    /// Applies one isolated practice grade to the shared learning history (<see cref="Learner"/> and <see cref="PhraseProgress"/>)
    /// without touching NPCs, coins, items, or objectives.
    /// </summary>
    internal PracticeOutcome ApplyPracticeGrade(PracticeRequest practice, CheckGrade grade, long storedTime)
    {
        var row = Phrases.Find(practice.PhraseId);
        var expected = row?.Spanish ?? practice.PhraseId;
        var understood = MatchesPracticeTarget(row, grade);

        Learner.Append(new InputEntry(
            Learner.NextId,
            Day,
            storedTime,
            SourceOf(grade.Input),
            grade.Transcript,
            null,
            practice.Prompt,
            InputPlace.Practice,
            practice.PhraseId,
            grade.Intent,
            understood,
            false,
            grade.Errors ?? [],
            grade.Words ?? []));

        var kind = practice.Assisted ? PhraseUseKind.Supported : PhraseUseKind.Unaided;
        var support = practice.Assisted ? SupportLevel.EnglishAndCard : SupportLevel.None;
        Log(new PhraseUse(
            Tick,
            storedTime,
            practice.PhraseId,
            kind,
            Npc: "journal",
            Prompt: practice.Prompt,
            Line: grade.Transcript,
            Detail: "practice",
            Input: grade.Input,
            Correct: understood,
            Support: support));

        var correction = understood ? null : (grade.Recast ?? expected);
        return new PracticeOutcome(
            practice.PhraseId,
            grade.Transcript,
            understood,
            practice.Assisted,
            grade.Errors ?? [],
            expected,
            correction);
    }

    private static bool MatchesPracticeTarget(PhraseRow? row, CheckGrade grade)
    {
        if (row is null)
        {
            return grade.Communicated;
        }

        if (grade.DontKnow)
        {
            return false;
        }

        if (string.Equals(NormalizeForPractice(grade.Transcript), NormalizeForPractice(row.Spanish), StringComparison.Ordinal))
        {
            return true;
        }

        if (!grade.Communicated)
        {
            return false;
        }

        return string.IsNullOrEmpty(row.Intent) || string.Equals(grade.Intent, row.Intent, StringComparison.Ordinal);
    }

    private static string NormalizeForPractice(string text)
    {
        var decomposed = text.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(decomposed.Length);
        var lastSpace = true;
        foreach (var ch in decomposed)
        {
            var cat = CharUnicodeInfo.GetUnicodeCategory(ch);
            if (cat == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            if (char.IsLetterOrDigit(ch))
            {
                sb.Append(ch);
                lastSpace = false;
            }
            else if (!lastSpace)
            {
                sb.Append(' ');
                lastSpace = true;
            }
        }

        return sb.ToString().Trim();
    }
}
