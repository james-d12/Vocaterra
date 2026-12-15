using System.Globalization;
using System.Text;
using Vocaterra.Game.Core.Content;
using Vocaterra.Game.Core.Event;
using Vocaterra.Game.Core.Language.Checks;
using Vocaterra.Game.Core.Npc;
using Vocaterra.Nlp.Core.Stages;
using Vocaterra.Nlp.Language.Morphology;

namespace Vocaterra.Game.Core.Diary;

/// <summary>
/// The player's one active diary plan (DY04, diary-plan 3.5): made from an answer to <c>diary.plan</c> (<c>¿Qué vas a hacer mañana?</c>),
/// due on <see cref="ForDay"/> (<c>MadeOnDay + 1</c>). Kept the first time a matching event happens on <see cref="ForDay"/>, earning the
/// toast and the small stamina top-up; asked about in the preterite on <see cref="ForDay"/>'s diary page; expires quietly after <see cref="ForDay"/>.
/// </summary>
/// <param name="MadeOnDay">The village day the plan was written.</param>
/// <param name="ForDay">The village day the plan is for (the next day).</param>
/// <param name="Said">The Spanish sentence the player wrote or spoke.</param>
/// <param name="Verb">The plan verb infinitive from <c>game/diary.json</c> (<c>plantar</c>, <c>comer</c>).</param>
/// <param name="Kind">The tracked <see cref="DiaryKinds"/> event kind (<c>bush_planted</c>, <c>meal_eaten</c>).</param>
/// <param name="Target">An optional specific target (an NPC id for <c>talk_opened</c>, or a catalogue noun lemma), or <see langword="null"/> for any event of <see cref="Kind"/>.</param>
/// <param name="Kept">Whether the player has already carried out the plan on <see cref="ForDay"/>.</param>
public sealed record DiaryPlan(
    int MadeOnDay,
    int ForDay,
    string Said,
    string Verb,
    string Kind,
    string? Target = null,
    bool Kept = false);

/// <summary>What keeping a plan produces (DY04): the updated plan, the Spanish toast, and the small stamina reward from <c>game/diary.json</c>.</summary>
/// <param name="Plan">The kept plan (<see cref="DiaryPlan.Kept"/> is true).</param>
/// <param name="Toast">The Spanish toast (<c>¡Lo hiciste! Plantaste.</c>).</param>
/// <param name="StaminaReward">The small stamina top-up to grant.</param>
public sealed record DiaryPlanKeptResult(DiaryPlan Plan, string Toast, double StaminaReward);

/// <summary>
/// Tracks at most one active diary plan (DY04, diary-plan 3.5): extracts a plan from a graded <c>diary.plan</c> answer, detects when the
/// player keeps it on the next day, formats the Spanish toast and the preterite follow-up question, and quietly expires unkept plans once
/// their day has passed. Plain state; deterministic; no clock.
/// </summary>
public sealed class DiaryPlanTracker
{
    /// <summary>The currently active plan (made today for tomorrow, or made yesterday for today), or <see langword="null"/>.</summary>
    public DiaryPlan? Current { get; private set; }

    /// <summary>The plan made yesterday for <paramref name="day"/> (asked about in the preterite on <paramref name="day"/>'s diary page), or <see langword="null"/>.</summary>
    /// <param name="day">The current village day.</param>
    public DiaryPlan? ForToday(int day) => Current is { } plan && plan.ForDay == day ? plan : null;

    /// <summary>
    /// Extracts a trackable plan from a communicated answer to <c>diary.plan</c>. Replaces any existing active plan (at most one plan is active).
    /// Returns the new plan, or <see langword="null"/> when the answer names no verb in <c>game/diary.json</c>.
    /// </summary>
    /// <param name="grade">The graded answer.</param>
    /// <param name="data">The game data (<c>game/diary.json</c>, nouns and NPCs).</param>
    /// <param name="day">The current village day.</param>
    public DiaryPlan? TrySetFromAnswer(CheckGrade grade, GameData data, int day)
    {
        ArgumentNullException.ThrowIfNull(grade);
        ArgumentNullException.ThrowIfNull(data);
        if (!grade.Communicated || grade.Words is not { Count: > 0 } words)
        {
            return null;
        }

        DiaryActivityRule? rule = null;
        foreach (var word in words)
        {
            if (word.Role == WordRole.Word
                && string.Equals(word.Pos, "verb", StringComparison.Ordinal)
                && word.Lemma is { Length: > 0 } lemma
                && data.Diary.FindVerb(lemma) is { } found)
            {
                rule = found;
                break;
            }
        }

        if (rule is null)
        {
            return null;
        }

        var target = ExtractTarget(rule.Kind, words, data);
        var plan = new DiaryPlan(day, day + 1, grade.Transcript.Trim(), rule.Verb, rule.Kind, target, Kept: false);
        Current = plan;
        return plan;
    }

    /// <summary>
    /// Checks whether a newly logged event on <paramref name="day"/> keeps the active plan. Fires at most once per plan.
    /// Returns the toast and reward when the plan is newly kept, or <see langword="null"/> otherwise.
    /// </summary>
    /// <param name="day">The current village day.</param>
    /// <param name="kind">The tracked <see cref="DiaryKinds"/> event kind.</param>
    /// <param name="noun">The event's noun or NPC id.</param>
    /// <param name="data">The game data.</param>
    /// <param name="morphology">The language morphology (for conjugating the plan verb to 2sg preterite).</param>
    public DiaryPlanKeptResult? OnEvent(int day, string kind, string noun, GameData data, IMorphology morphology)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(morphology);
        if (Current is not { Kept: false } plan || plan.ForDay != day)
        {
            return null;
        }

        if (!Matches(plan, kind, noun))
        {
            return null;
        }

        Current = plan with { Kept = true };
        var verbPast = PreteriteSecondSingular(plan.Verb, morphology);
        var toast = data.Diary.KeptToast.Replace("{verb}", verbPast, StringComparison.Ordinal);
        return new DiaryPlanKeptResult(Current, toast, data.Diary.RewardStamina);
    }

    /// <summary>Expires any plan whose target day is already behind <paramref name="day"/> (quietly, with no reproach).</summary>
    /// <param name="day">The new village day after a sleep.</param>
    public void ExpireBefore(int day)
    {
        if (Current is { } plan && plan.ForDay < day)
        {
            Current = null;
        }
    }

    /// <summary>Formats the preterite follow-up question for a plan made yesterday (<c>Ayer dijiste: "...". ¿Plantaste?</c>).</summary>
    /// <param name="plan">The plan made yesterday.</param>
    /// <param name="data">The game data.</param>
    /// <param name="morphology">The language morphology.</param>
    public static string FormatFollowUp(DiaryPlan plan, GameData data, IMorphology morphology)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(morphology);
        var verbPast = PreteriteSecondSingular(plan.Verb, morphology);
        var said = plan.Said.TrimEnd('.', '!', '?');
        return data.Diary.FollowUp
            .Replace("{said}", said, StringComparison.Ordinal)
            .Replace("{verb}", verbPast, StringComparison.Ordinal);
    }

    /// <summary>Captures the active plan for the save, or <see langword="null"/> when none is active.</summary>
    public DiaryPlan? Capture() => Current;

    /// <summary>Restores a saved plan, dropping any malformed record.</summary>
    /// <param name="saved">The saved plan, or <see langword="null"/>.</param>
    public void Restore(DiaryPlan? saved)
    {
        Current = saved is not null
            && !string.IsNullOrEmpty(saved.Verb)
            && !string.IsNullOrEmpty(saved.Kind)
            && !string.IsNullOrEmpty(saved.Said)
            && saved.ForDay >= saved.MadeOnDay
            ? saved
            : null;
    }

    private static bool Matches(DiaryPlan plan, string kind, string noun)
    {
        if (!string.Equals(plan.Kind, kind, StringComparison.Ordinal))
        {
            return false;
        }

        if (string.IsNullOrEmpty(plan.Target)
            || string.Equals(kind, WorldEvents.WaterDrunk, StringComparison.Ordinal)
            || string.Equals(kind, WorldEvents.ProcedureDone, StringComparison.Ordinal))
        {
            return true;
        }

        return string.Equals(plan.Target, noun, StringComparison.OrdinalIgnoreCase);
    }

    private static string? ExtractTarget(string kind, IReadOnlyList<GuideWord> words, GameData data)
    {
        if (string.Equals(kind, WorldEvents.WaterDrunk, StringComparison.Ordinal)
            || string.Equals(kind, WorldEvents.ProcedureDone, StringComparison.Ordinal))
        {
            return null;
        }

        if (string.Equals(kind, DiaryKinds.Talked, StringComparison.Ordinal))
        {
            foreach (var word in words)
            {
                if (FindNpc(data, word.Text) is { } byText)
                {
                    return byText.Id;
                }

                if (word.Lemma is not null && FindNpc(data, word.Lemma) is { } byLemma)
                {
                    return byLemma.Id;
                }
            }

            return null;
        }

        var timeTokens = data.Words.NearFuture.TimeWords
            .SelectMany(static phrase => phrase.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var word in words)
        {
            if (word.Role == WordRole.Word && string.Equals(word.Pos, "noun", StringComparison.Ordinal))
            {
                var noun = word.Lemma ?? word.Text;
                if (!string.IsNullOrWhiteSpace(noun) && !timeTokens.Contains(noun) && data.Nouns.ForLemma(noun) is not null)
                {
                    return noun;
                }
            }
        }

        return null;
    }

    private static string PreteriteSecondSingular(string verb, IMorphology morphology)
    {
        var form = morphology.Conjugate(verb, "2", "sg", "pret") ?? verb;
        return string.IsNullOrEmpty(form) ? form : char.ToUpper(form[0], CultureInfo.InvariantCulture) + form[1..];
    }

    private static NpcEntry? FindNpc(GameData data, string token)
    {
        var needle = Fold(token);
        if (needle.Length == 0)
        {
            return null;
        }

        foreach (var npc in data.Npcs.All)
        {
            if (string.Equals(Fold(npc.Called), needle, StringComparison.Ordinal)
                || string.Equals(Fold(npc.Id), needle, StringComparison.Ordinal))
            {
                return npc;
            }
        }

        return null;
    }

    private static string Fold(string text)
    {
        var normalized = text.Trim().Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(normalized.Length);
        foreach (var ch in normalized)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark)
            {
                sb.Append(char.ToLowerInvariant(ch));
            }
        }

        return sb.ToString();
    }
}
