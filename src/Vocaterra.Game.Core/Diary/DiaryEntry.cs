namespace Vocaterra.Game.Core.Diary;

/// <summary>
/// One thing the player did in a diary day (DY01): an event kind, its noun and how many times. <c>meal_eaten</c>, <c>pan</c>, 2 is "ate bread twice". The kind is a
/// <see cref="DiaryKinds"/> name (a world event's name, <c>talk_opened</c> with an NPC's id as its noun, or <c>lesson_completed</c> with a lesson's id).
/// </summary>
/// <param name="Kind">The event kind.</param>
/// <param name="Noun">What it was about (the event's detail: the food, the thing made, the NPC, the lesson).</param>
/// <param name="Count">How many times it happened that day (at least 1).</param>
public sealed record DiaryEntry(string Kind, string Noun, int Count);

/// <summary>One kept day of the log, as the save holds it (DY01).</summary>
/// <param name="Day">The day's number (the village day, <c>GuideSession.Day</c>).</param>
/// <param name="Entries">What was done that day, in the order it first happened.</param>
public sealed record DiaryDaySave(int Day, IReadOnlyList<DiaryEntry> Entries);
