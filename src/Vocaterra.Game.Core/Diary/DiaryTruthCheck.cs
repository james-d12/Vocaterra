using System.Globalization;
using System.Text;
using Vocaterra.Game.Core.Content;
using Vocaterra.Game.Core.Event;
using Vocaterra.Game.Core.Items;
using Vocaterra.Game.Core.Language.Checks;
using Vocaterra.Game.Core.Npc;
using Vocaterra.Nlp.Content;
using Vocaterra.Nlp.Core.Stages;

namespace Vocaterra.Game.Core.Diary;

/// <summary>How the diary answered the player's line (DY03, diary-plan 3.4).</summary>
public enum DiaryReplyKind
{
    /// <summary>What the player wrote matches the day's log: a warm confirmation.</summary>
    True,

    /// <summary>What the player wrote does not match the day's log: a gentle aside naming what happened, never a fail.</summary>
    Aside,

    /// <summary>No truth check applies (present-tense question, no specific noun named, or "no sé"): a calm acknowledgement.</summary>
    Ok,

    /// <summary>An answer to tomorrow's plan question.</summary>
    Plan,

    /// <summary>The core did not understand the line: the player can try again or skip.</summary>
    NotUnderstood,
}

/// <summary>The diary's response to one graded answer (DY03): the reply kind, the Spanish line, its recording id (if pre-rendered), and any grammar recast.</summary>
/// <param name="Kind">Whether the answer matched the day, triggered a gentle aside, was acknowledged, was a plan, or was not understood.</param>
/// <param name="Spanish">The diary's Spanish reply (empty for <see cref="DiaryReplyKind.NotUnderstood"/>).</param>
/// <param name="RecordingId">The recording id to play (<c>diary.reply.true.1</c>), or <see langword="null"/> for dynamic asides or unrecorded lines.</param>
/// <param name="Correction">The core's grammar recast or hint when there was a slip, or <see langword="null"/>.</param>
public sealed record DiaryReply(
    DiaryReplyKind Kind,
    string Spanish,
    string? RecordingId,
    string? Correction);

/// <summary>
/// The diary's truth check and reply picker (DY03, diary-plan 3.4). Grammar comes first (the core's verdict and recast stand as they are);
/// then the game compares the nouns or NPCs in <see cref="CheckGrade.Words"/> against <see cref="DayLog"/>. An answer that does not match
/// gets a gentle aside naming what really happened (<c>¿Manzana? Comiste pan.</c>) and never fails the player. Pure and deterministic.
/// </summary>
public static class DiaryTruthCheck
{
    private const string PoolTrue = "diary.reply.true";
    private const string PoolTrueMeal = "diary.reply.true.meal_eaten";
    private const string PoolOk = "diary.reply.ok";
    private const string PoolPlan = "diary.reply.plan";
    private const string AsidePrefix = "diary.reply.aside.";

    /// <summary>Evaluates a graded answer to a diary question against the day's log and picks the diary's reply deterministically.</summary>
    /// <param name="question">The question being answered.</param>
    /// <param name="grade">The core's grade of the player's answer.</param>
    /// <param name="log">The day log (today and yesterday).</param>
    /// <param name="data">The game data (NPC names).</param>
    /// <param name="bundle">The content bundle (the <c>diary.reply.*</c> dialogue pools).</param>
    /// <param name="day">The village day (used for deterministic variant selection).</param>
    /// <param name="questionIndex">The zero-based question index on the page (used for deterministic variant selection).</param>
    /// <param name="yesterdayPlan">Yesterday's plan when answering <see cref="DiaryQuestions.PlanFollowUpPromptId"/> (DY04), or <see langword="null"/>.</param>
    public static DiaryReply Evaluate(
        DiaryQuestion question,
        CheckGrade grade,
        DayLog log,
        GameData data,
        ContentBundle bundle,
        int day,
        int questionIndex,
        DiaryPlan? yesterdayPlan = null)
    {
        ArgumentNullException.ThrowIfNull(question);
        ArgumentNullException.ThrowIfNull(grade);
        ArgumentNullException.ThrowIfNull(log);
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(bundle);

        if (!grade.Communicated)
        {
            return new DiaryReply(DiaryReplyKind.NotUnderstood, string.Empty, null, null);
        }

        var correction = grade.Recast;
        var seed = Math.Abs((day * 31) + questionIndex);

        if (grade.DontKnow || string.Equals(grade.Intent, "dont_know", StringComparison.Ordinal))
        {
            return PickPool(bundle, PoolOk, DiaryReplyKind.Ok, seed, correction);
        }

        if (string.Equals(question.PromptId, DiaryQuestions.PlanPromptId, StringComparison.Ordinal))
        {
            return PickPool(bundle, PoolPlan, DiaryReplyKind.Plan, seed, correction);
        }

        if (string.Equals(question.PromptId, DiaryQuestions.PlanFollowUpPromptId, StringComparison.Ordinal))
        {
            var denied = string.Equals(grade.Intent, "deny", StringComparison.Ordinal);
            var kept = yesterdayPlan?.Kept == true || (question.Kind is not null && log.Of(0, question.Kind).Count > 0);
            return !denied && kept
                ? PickPool(bundle, PoolTrue, DiaryReplyKind.True, seed, correction)
                : PickPool(bundle, PoolOk, DiaryReplyKind.Ok, seed, correction);
        }

        if (question.Kind is null || question.DaysAgo is null)
        {
            return PickPool(bundle, PoolOk, DiaryReplyKind.Ok, seed, correction);
        }

        var logged = log.Of(question.DaysAgo.Value, question.Kind);
        if (logged.Count == 0)
        {
            return PickPool(bundle, PoolOk, DiaryReplyKind.Ok, seed, correction);
        }

        var words = grade.Words ?? [];
        if (string.Equals(question.Kind, DiaryKinds.Talked, StringComparison.Ordinal))
        {
            return EvaluateTalked(words, logged, data, bundle, seed, correction);
        }

        if (string.Equals(question.Kind, WorldEvents.WaterDrunk, StringComparison.Ordinal))
        {
            return EvaluateDrank(words, logged, data, bundle, seed, correction);
        }

        return EvaluateNounEvent(question.Kind, words, logged, data, bundle, seed, correction);
    }

    private static DiaryReply EvaluateTalked(
        IReadOnlyList<GuideWord> words,
        IReadOnlyList<DiaryEntry> logged,
        GameData data,
        ContentBundle bundle,
        int seed,
        string? correction)
    {
        var mentionedNpcs = new List<(string Id, string Name)>();
        var unknownNames = new List<string>();
        foreach (var word in words)
        {
            if (FindNpc(data, word.Text) is { } byText)
            {
                mentionedNpcs.Add((byText.Id, byText.Called));
            }
            else if (word.Lemma is not null && FindNpc(data, word.Lemma) is { } byLemma)
            {
                mentionedNpcs.Add((byLemma.Id, byLemma.Called));
            }
            else if (word.Role == WordRole.Name)
            {
                unknownNames.Add(Capitalize(word.Text));
            }
        }

        var loggedIds = logged.Select(static e => e.Noun).ToHashSet(StringComparer.Ordinal);
        if (mentionedNpcs.Any(npc => loggedIds.Contains(npc.Id)))
        {
            return PickPool(bundle, PoolTrue, DiaryReplyKind.True, seed, correction);
        }

        var said = mentionedNpcs.Count > 0
            ? mentionedNpcs[0].Name
            : unknownNames.Count > 0 ? unknownNames[0] : null;
        if (said is null)
        {
            return PickPool(bundle, PoolOk, DiaryReplyKind.Ok, seed, correction);
        }

        var did = JoinSpanish(logged.Select(e => data.Npcs.CalledOf(e.Noun)).Distinct(StringComparer.Ordinal).ToArray(), data.Words.ListJoiner);
        return FormatAside(bundle, DiaryKinds.Talked, said, did, correction);
    }

    private static DiaryReply EvaluateDrank(
        IReadOnlyList<GuideWord> words,
        IReadOnlyList<DiaryEntry> logged,
        GameData data,
        ContentBundle bundle,
        int seed,
        string? correction)
    {
        var nouns = ExtractNouns(words, data);
        var water = data.Nouns.ForItem(ItemId.WaterBottle)?.Lemma;
        var bottle = data.Nouns.ForItem(ItemId.Bottle)?.Lemma;
        var loggedNouns = logged.Select(static e => e.Noun).ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (nouns.Any(n => (water is not null && string.Equals(n, water, StringComparison.OrdinalIgnoreCase))
            || (bottle is not null && string.Equals(n, bottle, StringComparison.OrdinalIgnoreCase))
            || loggedNouns.Contains(n)))
        {
            return PickPool(bundle, PoolTrue, DiaryReplyKind.True, seed, correction);
        }

        if (nouns.Count == 0)
        {
            return PickPool(bundle, PoolTrue, DiaryReplyKind.True, seed, correction);
        }

        return FormatAside(bundle, WorldEvents.WaterDrunk, Capitalize(nouns[0]), water ?? logged[0].Noun, correction);
    }

    private static DiaryReply EvaluateNounEvent(
        string kind,
        IReadOnlyList<GuideWord> words,
        IReadOnlyList<DiaryEntry> logged,
        GameData data,
        ContentBundle bundle,
        int seed,
        string? correction)
    {
        var nouns = ExtractNouns(words, data);
        if (nouns.Count == 0)
        {
            return PickPool(bundle, PoolOk, DiaryReplyKind.Ok, seed, correction);
        }

        var loggedNouns = logged.Select(static e => e.Noun).ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (nouns.Any(loggedNouns.Contains))
        {
            var pool = string.Equals(kind, WorldEvents.MealEaten, StringComparison.Ordinal) ? PoolTrueMeal : PoolTrue;
            return PickPool(bundle, pool, DiaryReplyKind.True, seed, correction);
        }

        var did = JoinSpanish(logged.Select(static e => e.Noun).Distinct(StringComparer.OrdinalIgnoreCase).ToArray(), data.Words.ListJoiner);
        return FormatAside(bundle, kind, Capitalize(nouns[0]), did, correction);
    }

    private static List<string> ExtractNouns(IReadOnlyList<GuideWord> words, GameData data)
    {
        var timeTokens = data.Words.NearFuture.TimeWords
            .SelectMany(static phrase => phrase.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var catalogue = new List<string>();
        var other = new List<string>();
        foreach (var word in words)
        {
            if (word.Role != WordRole.Word || !string.Equals(word.Pos, "noun", StringComparison.Ordinal))
            {
                continue;
            }

            var noun = word.Lemma ?? word.Text;
            if (string.IsNullOrWhiteSpace(noun) || timeTokens.Contains(noun))
            {
                continue;
            }

            if (data.Nouns.ForLemma(noun) is not null)
            {
                catalogue.Add(noun);
            }
            else
            {
                other.Add(noun);
            }
        }

        return catalogue.Count > 0 ? catalogue : other;
    }

    private static DiaryReply PickPool(ContentBundle bundle, string poolId, DiaryReplyKind kind, int seed, string? correction)
    {
        if (!bundle.Dialogue.Pools.TryGetValue(poolId, out var pool) || pool.Variants.Count == 0)
        {
            return new DiaryReply(kind, string.Empty, null, correction);
        }

        var variant = pool.Variants[seed % pool.Variants.Count];
        return new DiaryReply(kind, variant.Text, variant.LineId, correction);
    }

    private static DiaryReply FormatAside(ContentBundle bundle, string kind, string said, string did, string? correction)
    {
        var poolId = AsidePrefix + kind;
        var template = bundle.Dialogue.Pools.TryGetValue(poolId, out var pool) && pool.Variants.Count > 0
            ? pool.Variants[0].Text
            : "¿{said}? {did}.";
        var text = template
            .Replace("{said}", said, StringComparison.Ordinal)
            .Replace("{did}", did, StringComparison.Ordinal);
        return new DiaryReply(DiaryReplyKind.Aside, text, null, correction);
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

    private static string Capitalize(string text) =>
        string.IsNullOrEmpty(text) ? text : char.ToUpper(text[0], CultureInfo.InvariantCulture) + text[1..];

    private static string JoinSpanish(IReadOnlyList<string> items, string joiner) => items.Count switch
    {
        0 => string.Empty,
        1 => items[0],
        2 => $"{items[0]} {joiner} {items[1]}",
        _ => $"{string.Join(", ", items.Take(items.Count - 1))} {joiner} {items[^1]}",
    };
}
