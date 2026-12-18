using System.Globalization;
using Vocaterra.Game.Core.Content;
using Vocaterra.Game.Core.Event;
using Vocaterra.Game.Core.Items;
using Vocaterra.Game.Core.Language.Lessons;
using Vocaterra.Game.Core.Language.Words;
using Vocaterra.Game.Core.Session;
using Vocaterra.Nlp.Content;

namespace Vocaterra.Game.Core.Diary;

/// <summary>
/// One guided question on a diary page (DY03, diary-plan 3.3): its bundle prompt id, the Spanish question, the English gloss, the tracked
/// event kind and day offset it asks about (both <see langword="null"/> for present-tense or plan questions), and its recording id.
/// </summary>
/// <param name="PromptId">The bundle prompt id (<c>diary.ate_today</c>).</param>
/// <param name="Spanish">The Spanish question (<c>¿Qué comiste hoy?</c>).</param>
/// <param name="English">The English gloss (<c>What did you eat today?</c>).</param>
/// <param name="Kind">The <see cref="DiaryKinds"/> event kind checked against the day log, or <see langword="null"/> when none applies.</param>
/// <param name="DaysAgo">0 for today, 1 for yesterday, or <see langword="null"/> when not tied to a past day's log.</param>
/// <param name="RecordingId">The speech recording id (<c>prompt.diary.ate_today</c>), or <see langword="null"/> for a dynamic question such as a plan follow-up.</param>
/// <param name="GradePromptId">The bundle prompt id used to grade answers when different from <see cref="PromptId"/> (DY04: the dynamic plan follow-up), or <see langword="null"/> to grade on <see cref="PromptId"/>.</param>
/// <param name="Suggestions">Short Spanish answer suggestions derived from the prompt's answer set (optional; empty when omitted).</param>
public sealed record DiaryQuestion(
    string PromptId,
    string Spanish,
    string English,
    string? Kind,
    int? DaysAgo,
    string? RecordingId,
    string? GradePromptId = null,
    IReadOnlyList<string>? Suggestions = null)
{
    /// <summary>The bundle prompt id passed to the core when grading an answer to this question.</summary>
    public string EffectiveGradePromptId => GradePromptId ?? PromptId;

    /// <summary>The suggested Spanish answers for this question, or an empty list when none are available.</summary>
    public IReadOnlyList<string> EffectiveSuggestions => Suggestions ?? [];
}

/// <summary>
/// Chooses a diary page's guided questions from the day's log, the words the player has met, and the tenses completed lessons have taught
/// (DY03, diary-plan 3.3). A page holds three to five questions when enough are eligible: log-backed preterite questions once the preterite
/// has been taught, present-tense questions when the log is thin (or on a fresh game before past/future lessons), and the tomorrow plan
/// question always last once <c>ir a</c> has been taught. Plain values; deterministic; no clock.
/// </summary>
public static class DiaryQuestions
{
    /// <summary>The prompt id of the plan question (<c>¿Qué vas a hacer mañana?</c>), always asked last when eligible.</summary>
    public const string PlanPromptId = "diary.plan";

    /// <summary>The id of the preterite follow-up question for yesterday's plan (DY04).</summary>
    public const string PlanFollowUpPromptId = "diary.plan_followup";

    /// <summary>The target minimum number of questions on a page (when enough eligible questions exist).</summary>
    public const int MinQuestions = 3;

    /// <summary>The most questions a single diary page asks.</summary>
    public const int MaxQuestions = 5;

    private const string PreteriteTense = "pret";
    private const int MaxSuggestions = 4;

    private static readonly HashSet<string> MetaAnswerIds = new(StringComparer.Ordinal)
    {
        "help",
        "dont-know",
        "again",
        "slower",
    };

    private static readonly (string PromptId, string Kind, int DaysAgo)[] EventPrompts =
    [
        ("diary.ate_today", WorldEvents.MealEaten, 0),
        ("diary.talked_today", DiaryKinds.Talked, 0),
        ("diary.made_today", WorldEvents.ItemCrafted, 0),
        ("diary.planted_today", WorldEvents.BushPlanted, 0),
        ("diary.drank_today", WorldEvents.WaterDrunk, 0),
        ("diary.ate_yesterday", WorldEvents.MealEaten, 1),
        ("diary.talked_yesterday", DiaryKinds.Talked, 1),
        ("diary.made_yesterday", WorldEvents.ItemCrafted, 1),
        ("diary.planted_yesterday", WorldEvents.BushPlanted, 1),
        ("diary.drank_yesterday", WorldEvents.WaterDrunk, 1),
    ];

    private static readonly string[] PresentPrompts =
    [
        "diary.how",
        "diary.weather",
    ];

    /// <summary>Chooses today's questions for the session from its day log, met nouns, and completed lessons.</summary>
    /// <param name="session">The active session.</param>
    public static IReadOnlyList<DiaryQuestion> Choose(GuideSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        var taughtTenses = TaughtTensesOf(session);
        var questions = Choose(session.Diary, session.Words, session.Data, taughtTenses, session.Bundle, session.Locale, session.DiaryPlan.ForToday(session.Day));
        // One familiar question is enough on a new diary page. Add weather once the player has used it.
        return session.Learner.History.Any(static turn => turn is { Intent: "state_weather" or "ask_weather", Communicated: true })
            ? questions : questions.Where(static q => q.PromptId != "diary.weather").ToArray();
    }

    /// <summary>The tenses taught by lessons the learner has completed (used to gate preterite and <c>ir a</c> questions).</summary>
    /// <param name="session">The active session.</param>
    public static IReadOnlySet<string> TaughtTensesOf(GuideSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        return session.Lessons.Book.Lessons
            .Where(lesson => session.Lessons.StatusOf(lesson.Id) == LessonStatus.Completed)
            .SelectMany(static lesson => lesson.TaughtVerbs)
            .Select(static verb => verb.Tense)
            .ToHashSet(StringComparer.Ordinal);
    }

    /// <summary>Pure selection overload: chooses today's questions from explicit inputs.</summary>
    /// <param name="log">The day log (today and yesterday).</param>
    /// <param name="words">The learner's noun progress (a noun not yet met is not asked about).</param>
    /// <param name="data">The game data (NPCs and noun catalogue).</param>
    /// <param name="taughtTenses">The tenses taught by completed lessons (<c>pret</c>, <c>ir-a</c>).</param>
    /// <param name="bundle">The content bundle (the prompt texts).</param>
    /// <param name="locale">The support locale (the English glosses).</param>
    /// <param name="yesterdayPlan">Yesterday's active plan for today (DY04), or <see langword="null"/> when none applies.</param>
    public static IReadOnlyList<DiaryQuestion> Choose(
        DayLog log,
        WordProgress words,
        GameData data,
        IReadOnlySet<string> taughtTenses,
        ContentBundle bundle,
        LocaleText locale,
        DiaryPlan? yesterdayPlan = null)
    {
        ArgumentNullException.ThrowIfNull(log);
        ArgumentNullException.ThrowIfNull(words);
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(taughtTenses);
        ArgumentNullException.ThrowIfNull(bundle);
        ArgumentNullException.ThrowIfNull(locale);

        var knowsPreterite = taughtTenses.Contains(PreteriteTense);
        var knowsNearFuture = taughtTenses.Contains(TaughtVerbForm.NearFuture);
        var hasPlan = knowsNearFuture && bundle.Prompts.ContainsKey(PlanPromptId);
        var bodyCap = MaxQuestions - (hasPlan ? 1 : 0);
        var minBody = MinQuestions - (hasPlan ? 1 : 0);

        var picked = new List<DiaryQuestion>(MaxQuestions);

        if (knowsPreterite && yesterdayPlan is not null && picked.Count < bodyCap && bundle.Prompts.ContainsKey(data.Diary.FollowUpPrompt))
        {
            var spanish = DiaryPlanTracker.FormatFollowUp(yesterdayPlan, data, bundle.LanguageMorphology);
            var english = locale.Ui("diaryPlanFollowUpEnglish", ("said", yesterdayPlan.Said));
            var suggestions = SuggestionsFor(data.Diary.FollowUpPrompt, null, null, log, data, bundle, yesNoOnly: true);
            picked.Add(new DiaryQuestion(PlanFollowUpPromptId, spanish, english, yesterdayPlan.Kind, 0, null, data.Diary.FollowUpPrompt, suggestions));
        }

        if (knowsPreterite)
        {
            foreach (var (promptId, kind, daysAgo) in EventPrompts)
            {
                if (picked.Count >= bodyCap)
                {
                    break;
                }

                if (!bundle.Prompts.ContainsKey(promptId))
                {
                    continue;
                }

                if (HasKnownEvent(log, words, data, daysAgo, kind))
                {
                    picked.Add(Build(promptId, kind, daysAgo, log, data, bundle, locale));
                }
            }
        }

        // Pad with present-tense questions when the log is thin (or on a fresh game before past/future lessons).
        foreach (var promptId in PresentPrompts)
        {
            if (picked.Count >= minBody && knowsPreterite)
            {
                break;
            }

            if (picked.Count >= bodyCap)
            {
                break;
            }

            if (bundle.Prompts.ContainsKey(promptId))
            {
                picked.Add(Build(promptId, null, null, log, data, bundle, locale));
            }
        }

        if (hasPlan)
        {
            picked.Add(Build(PlanPromptId, null, null, log, data, bundle, locale));
        }

        return picked;
    }

    private static bool HasKnownEvent(DayLog log, WordProgress words, GameData data, int daysAgo, string kind)
    {
        var entries = log.Of(daysAgo, kind);
        if (entries.Count == 0)
        {
            return false;
        }

        if (string.Equals(kind, DiaryKinds.Talked, StringComparison.Ordinal))
        {
            return entries.Any(entry => data.Npcs.Find(entry.Noun) is not null);
        }

        if (string.Equals(kind, WorldEvents.WaterDrunk, StringComparison.Ordinal))
        {
            // Drinking logs where the water came from (bottle, well, lake, river); the answer names water's catalogue noun.
            var water = data.Nouns.ForItem(ItemId.WaterBottle)?.Lemma;
            return water is null || words.RecordOf(water).Seen;
        }

        return entries.Any(entry => words.Catalogue.ForLemma(entry.Noun) is null || words.RecordOf(entry.Noun).Seen);
    }

    private static DiaryQuestion Build(string promptId, string? kind, int? daysAgo, DayLog log, GameData data, ContentBundle bundle, LocaleText locale)
    {
        var prompt = bundle.Prompts[promptId];
        var recordingId = "prompt." + promptId;
        var english = locale.Line(recordingId) ?? string.Empty;
        var suggestions = SuggestionsFor(promptId, kind, daysAgo, log, data, bundle, yesNoOnly: false);
        return new DiaryQuestion(promptId, prompt.Text ?? promptId, english, kind, daysAgo, recordingId, Suggestions: suggestions);
    }

    private static IReadOnlyList<string> SuggestionsFor(
        string promptId,
        string? kind,
        int? daysAgo,
        DayLog log,
        GameData data,
        ContentBundle bundle,
        bool yesNoOnly)
    {
        if (!bundle.Prompts.TryGetValue(promptId, out var prompt) || !bundle.AnswerSets.TryGetValue(prompt.AnswerSetId, out var set))
        {
            return [];
        }

        if (yesNoOnly)
        {
            return set.Answers
                .Where(static a => !MetaAnswerIds.Contains(a.AnswerId))
                .Take(2)
                .Select(a => FormatSuggestion(a.Aliases.Count > 0 ? a.Aliases[0] : a.Canonical, data))
                .Where(static s => s.Length > 0)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        var answers = set.Answers
            .Where(static a => !MetaAnswerIds.Contains(a.AnswerId) && !string.IsNullOrWhiteSpace(a.Canonical))
            .ToList();
        if (answers.Count == 0)
        {
            return [];
        }

        var loggedTerms = LoggedTermsFor(log, data, kind, daysAgo);
        var ordered = loggedTerms.Count == 0
            ? answers
            : answers
                .OrderByDescending(a => MatchesAnyTerm(a.Canonical, loggedTerms))
                .ToList();

        var suggestions = new List<string>(MaxSuggestions);
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        void Add(string raw)
        {
            if (suggestions.Count >= MaxSuggestions || string.IsNullOrWhiteSpace(raw))
            {
                return;
            }

            var formatted = FormatSuggestion(raw, data);
            if (formatted.Length > 0 && seen.Add(formatted))
            {
                suggestions.Add(formatted);
            }
        }

        foreach (var answer in ordered)
        {
            Add(answer.Canonical);
        }

        // Single-answer prompts (e.g. diary.how) supplement with a couple of short aliases so the learner sees variety.
        if (answers.Count == 1 && suggestions.Count < 3)
        {
            foreach (var alias in answers[0].Aliases)
            {
                if (alias.Contains(' ', StringComparison.Ordinal))
                {
                    Add(alias);
                    if (suggestions.Count >= 3)
                    {
                        break;
                    }
                }
            }
        }

        return suggestions;
    }

    private static List<string> LoggedTermsFor(DayLog log, GameData data, string? kind, int? daysAgo)
    {
        if (kind is null || daysAgo is null)
        {
            return [];
        }

        var terms = new List<string>();
        foreach (var entry in log.Of(daysAgo.Value, kind))
        {
            if (string.Equals(kind, DiaryKinds.Talked, StringComparison.Ordinal))
            {
                if (data.Npcs.Find(entry.Noun)?.Called is { Length: > 0 } called)
                {
                    terms.Add(called);
                }
            }
            else if (!string.IsNullOrWhiteSpace(entry.Noun))
            {
                terms.Add(entry.Noun);
            }
        }

        return terms;
    }

    private static bool MatchesAnyTerm(string text, IReadOnlyList<string> terms)
    {
        foreach (var term in terms)
        {
            if (text.Contains(term, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private static string FormatSuggestion(string raw, GameData data)
    {
        var trimmed = raw.Trim();
        if (trimmed.Length == 0)
        {
            return string.Empty;
        }

        var words = trimmed.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        for (var i = 0; i < words.Length; i++)
        {
            foreach (var npc in data.Npcs.All)
            {
                if (string.Equals(words[i], npc.Called, StringComparison.OrdinalIgnoreCase))
                {
                    words[i] = npc.Called;
                    break;
                }
            }
        }

        var joined = string.Join(' ', words);
        return char.ToUpper(joined[0], CultureInfo.InvariantCulture) + joined[1..];
    }
}
