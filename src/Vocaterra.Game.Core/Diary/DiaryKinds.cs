using Vocaterra.Game.Core.Event;

namespace Vocaterra.Game.Core.Diary;

/// <summary>
/// The events the diary keeps and asks about (DY01, diary-plan 3.2): the one list of tracked kinds. It is a constant table here, not a data file, because the day log is
/// its only reader so far; DY04 adds <c>game/diary.json</c> (verbs to activities, the reward) and may move the list there. A kind is a world event's name, plus two the diary
/// makes of other events: <see cref="Talked"/> (an NPC's panel opened; the noun is the NPC) and <see cref="LessonDone"/> (a lesson completed; the noun is the lesson's id).
/// Every kind has a label in the support language (<see cref="UiKeys"/>) for the diary's list.
/// </summary>
public static class DiaryKinds
{
    /// <summary>The kind of an NPC the player talked with: the panel opened on them (the noun is the NPC's id).</summary>
    public const string Talked = WorldEvents.TalkOpened;

    /// <summary>The kind of a lesson completed (the noun is the lesson's id).</summary>
    public const string LessonDone = "lesson_completed";

    /// <summary>The tracked kinds, in the order the diary lists them, each with the locale key of its label.</summary>
    public static IReadOnlyList<DiaryKind> All { get; } =
    [
        new(WorldEvents.MealEaten, "diaryAte"),
        new(WorldEvents.WaterDrunk, "diaryDrank"),
        new(WorldEvents.ItemCrafted, "diaryMade"),
        new(WorldEvents.BushPlanted, "diaryPlanted"),
        new(WorldEvents.ProcedureDone, "diaryDid"),
        new(WorldEvents.OrderAccepted, "diaryOrdersTaken"),
        new(WorldEvents.OrderDelivered, "diaryOrdersDelivered"),
        new(Talked, "diaryTalked"),
        new(LessonDone, "diaryLessons"),
    ];

    /// <summary>The locale keys of the labels (<c>ui.&lt;key&gt;</c>).</summary>
    public static IReadOnlyList<string> UiKeys { get; } = All.Select(static kind => kind.LabelKey).ToArray();

    /// <summary>The tracked kind of this name, or <see langword="null"/>.</summary>
    /// <param name="kind">An event kind.</param>
    public static DiaryKind? Find(string kind) => All.FirstOrDefault(k => string.Equals(k.Kind, kind, StringComparison.Ordinal));

    /// <summary>What the diary keeps of a game event: its kind and noun, or <see langword="null"/> when the diary does not track it.</summary>
    /// <param name="gameEvent">An event the session logged.</param>
    public static (string Kind, string Noun)? Read(GameEvent gameEvent)
    {
        ArgumentNullException.ThrowIfNull(gameEvent);
        if (gameEvent is LessonEvent { Kind: LessonEventKind.LessonCompleted } lesson)
        {
            return (LessonDone, lesson.Lesson);
        }

        if (gameEvent is not WorldEvent world || Find(world.Name) is null)
        {
            return null;
        }

        if (string.Equals(world.Name, Talked, StringComparison.Ordinal))
        {
            // The key words that come before an NPC's first question are not a second conversation.
            return world.Npc is { Length: > 0 } npc && !string.Equals(world.Detail, "key_words", StringComparison.Ordinal) ? (Talked, npc) : null;
        }

        var detail = world.Detail;
        if (string.Equals(world.Name, WorldEvents.OrderAccepted, StringComparison.Ordinal) && detail is not null)
        {
            var comma = detail.IndexOf(',', StringComparison.Ordinal);
            detail = comma < 0 ? detail : detail[..comma]; // "<order>, <how>": the order is what was taken
        }

        return detail is { Length: > 0 } ? (world.Name, detail) : null;
    }
}

/// <summary>One tracked kind: the event's name and the locale key of the diary's label for it.</summary>
/// <param name="Kind">The event kind.</param>
/// <param name="LabelKey">The <c>ui.&lt;key&gt;</c> label (<c>Ate</c>, <c>Made</c>).</param>
public sealed record DiaryKind(string Kind, string LabelKey);
