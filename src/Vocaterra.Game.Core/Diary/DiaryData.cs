using System.Text.Json;
using Vocaterra.Game.Core.Content;
using Vocaterra.Nlp.Content;

namespace Vocaterra.Game.Core.Diary;

/// <summary>One mapping in <c>game/diary.json</c> (DY04): a Spanish verb lemma in a tomorrow plan and the tracked <see cref="DiaryKinds"/> event kind that keeps it.</summary>
/// <param name="Verb">The Spanish verb infinitive (<c>comer</c>, <c>plantar</c>).</param>
/// <param name="Kind">The tracked event kind (<c>meal_eaten</c>, <c>bush_planted</c>).</param>
public sealed record DiaryActivityRule(string Verb, string Kind);

/// <summary>
/// The diary's data from <c>game/diary.json</c> (DY04, diary-plan 3.5 and 3.7): the verb-to-activity table for plans, the small stamina top-up
/// reward for keeping a plan, the Spanish toast template, and the next-day preterite follow-up template and grading prompt. Immutable; shared
/// across sessions.
/// </summary>
public sealed class DiaryData
{
    private readonly Dictionary<string, DiaryActivityRule> _byVerb;

    /// <summary>Creates the diary's data.</summary>
    /// <param name="activities">The plan verb-to-activity rules.</param>
    /// <param name="rewardStamina">The small stamina top-up granted when a plan is kept.</param>
    /// <param name="keptToast">The Spanish toast template (<c>{verb}</c> is the 2sg preterite).</param>
    /// <param name="followUp">The Spanish follow-up question template (<c>{said}</c> and <c>{verb}</c>).</param>
    /// <param name="followUpPrompt">The bundle prompt id used to grade answers to the follow-up question.</param>
    public DiaryData(
        IReadOnlyList<DiaryActivityRule> activities,
        double rewardStamina,
        string keptToast,
        string followUp,
        string followUpPrompt)
    {
        ArgumentNullException.ThrowIfNull(activities);
        ArgumentException.ThrowIfNullOrWhiteSpace(keptToast);
        ArgumentException.ThrowIfNullOrWhiteSpace(followUp);
        ArgumentException.ThrowIfNullOrWhiteSpace(followUpPrompt);
        Activities = activities;
        RewardStamina = rewardStamina;
        KeptToast = keptToast;
        FollowUp = followUp;
        FollowUpPrompt = followUpPrompt;
        _byVerb = activities.ToDictionary(static a => a.Verb, StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>The plan verb-to-activity mappings in file order.</summary>
    public IReadOnlyList<DiaryActivityRule> Activities { get; }

    /// <summary>The small stamina top-up awarded once when a plan is kept on its day.</summary>
    public double RewardStamina { get; }

    /// <summary>The Spanish toast shown when a plan is kept (<c>{verb}</c> is replaced by the 2sg preterite).</summary>
    public string KeptToast { get; }

    /// <summary>The Spanish follow-up question asked in the diary the day after a plan was made (<c>{said}</c>, <c>{verb}</c>).</summary>
    public string FollowUp { get; }

    /// <summary>The bundle prompt id used to grade answers to the plan follow-up question.</summary>
    public string FollowUpPrompt { get; }

    /// <summary>Looks up the activity rule for a verb infinitive, or <see langword="null"/> when the diary does not track that verb as a plan.</summary>
    /// <param name="verb">A Spanish verb lemma.</param>
    public DiaryActivityRule? FindVerb(string verb) =>
        !string.IsNullOrEmpty(verb) && _byVerb.TryGetValue(verb, out var rule) ? rule : null;

    /// <summary>Loads <c>game/diary.json</c> from the verified content bundle.</summary>
    /// <param name="bundle">The content bundle.</param>
    public static DiaryData Load(ContentBundle bundle) => Parse(GameData.HostText(bundle, GameFiles.Diary));

    /// <summary>Parses <c>game/diary.json</c>.</summary>
    /// <param name="json">The file's JSON text.</param>
    public static DiaryData Parse(string json)
    {
        ArgumentNullException.ThrowIfNull(json);
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        if (!root.TryGetProperty("schemaVersion", out var version) || version.GetInt32() != 1)
        {
            throw new InvalidDataException($"{GameFiles.Diary}: schemaVersion must be 1.");
        }

        if (!root.TryGetProperty("activities", out var activitiesEl) || activitiesEl.ValueKind != JsonValueKind.Array)
        {
            throw new InvalidDataException($"{GameFiles.Diary}: missing activities array.");
        }

        var activities = new List<DiaryActivityRule>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in activitiesEl.EnumerateArray())
        {
            var verb = RequiredString(item, "verb");
            var kind = RequiredString(item, "kind");
            if (!seen.Add(verb))
            {
                throw new InvalidDataException($"{GameFiles.Diary}: duplicate verb '{verb}'.");
            }

            activities.Add(new DiaryActivityRule(verb, kind));
        }

        if (activities.Count == 0)
        {
            throw new InvalidDataException($"{GameFiles.Diary}: activities must not be empty.");
        }

        if (!root.TryGetProperty("reward", out var rewardEl) || !rewardEl.TryGetProperty("stamina", out var staminaEl))
        {
            throw new InvalidDataException($"{GameFiles.Diary}: missing reward.stamina.");
        }

        var stamina = staminaEl.GetDouble();
        if (!(stamina > 0) || stamina > 100)
        {
            throw new InvalidDataException($"{GameFiles.Diary}: reward.stamina must be in (0, 100].");
        }

        var keptToast = RequiredString(root, "keptToast");
        var followUp = RequiredString(root, "followUp");
        var followUpPrompt = RequiredString(root, "followUpPrompt");
        return new DiaryData(activities, stamina, keptToast, followUp, followUpPrompt);
    }

    private static string RequiredString(JsonElement parent, string name)
    {
        if (!parent.TryGetProperty(name, out var el) || el.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(el.GetString()))
        {
            throw new InvalidDataException($"{GameFiles.Diary}: missing or empty '{name}'.");
        }

        return el.GetString()!;
    }
}
