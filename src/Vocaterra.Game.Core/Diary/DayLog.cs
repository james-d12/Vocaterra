using Vocaterra.Game.Core.Event;

namespace Vocaterra.Game.Core.Diary;

/// <summary>
/// What the player did, per diary day (DY01, diary-plan 3.2). A diary day is a village day (<c>GuideSession.Day</c>: the play session that a sleep ends and the next begins).
/// The log keeps today and yesterday in full and drops older days; each day holds its <see cref="DiaryEntry"/> rows (kind, noun, count) in the order they first happened.
/// The session feeds it every event it logs (<see cref="Note"/>), and the save keeps it (<see cref="Capture"/>, <see cref="Restore"/>). "Yesterday" is the day before today's
/// number: after a test aid that jumps days it is empty. Plain values; no clock.
/// </summary>
public sealed class DayLog
{
    private readonly Func<int> _today;
    private readonly Dictionary<int, List<DiaryEntry>> _days = [];

    /// <summary>Creates an empty log.</summary>
    /// <param name="today">The current diary day's number (read each time, so a sleep moves the log on by itself).</param>
    public DayLog(Func<int> today)
    {
        ArgumentNullException.ThrowIfNull(today);
        _today = today;
    }

    /// <summary>Everything done today, in the order it first happened.</summary>
    public IReadOnlyList<DiaryEntry> Today => Of(0);

    /// <summary>Everything done yesterday (empty when there was no yesterday).</summary>
    public IReadOnlyList<DiaryEntry> Yesterday => Of(1);

    /// <summary>What was done on the day <paramref name="daysAgo"/> days back: 0 is today, 1 yesterday; older days are not kept.</summary>
    /// <param name="daysAgo">0 or 1.</param>
    public IReadOnlyList<DiaryEntry> Of(int daysAgo) => daysAgo is 0 or 1 && _days.TryGetValue(_today() - daysAgo, out var rows) ? rows : [];

    /// <summary>What was done on a day back, of one kind (<c>meal_eaten</c>), with its nouns and counts.</summary>
    /// <param name="daysAgo">0 (today) or 1 (yesterday).</param>
    /// <param name="kind">The event kind.</param>
    public IReadOnlyList<DiaryEntry> Of(int daysAgo, string kind) => Of(daysAgo).Where(row => string.Equals(row.Kind, kind, StringComparison.Ordinal)).ToArray();

    /// <summary>How many times something of this kind and noun was done on a day back (0 for none).</summary>
    /// <param name="daysAgo">0 (today) or 1 (yesterday).</param>
    /// <param name="kind">The event kind.</param>
    /// <param name="noun">The noun.</param>
    public int CountOf(int daysAgo, string kind, string noun) => Of(daysAgo, kind).Where(row => string.Equals(row.Noun, noun, StringComparison.Ordinal)).Sum(static row => row.Count);

    /// <summary>Writes a game event into today's day when the diary tracks it; drops the days older than yesterday. Returns whether it was kept.</summary>
    /// <param name="gameEvent">An event the session logged.</param>
    public bool Note(GameEvent gameEvent)
    {
        var read = DiaryKinds.Read(gameEvent);
        if (read is not { } entry)
        {
            return false;
        }

        Add(_today(), entry.Kind, entry.Noun, 1);
        Prune();
        return true;
    }

    /// <summary>Adds an entry to a day (the days older than yesterday go at the next <see cref="Note"/> or <see cref="Capture"/>).</summary>
    /// <param name="day">The day's number.</param>
    /// <param name="kind">The event kind.</param>
    /// <param name="noun">The noun.</param>
    /// <param name="count">How many.</param>
    public void Add(int day, string kind, string noun, int count)
    {
        if (!_days.TryGetValue(day, out var rows))
        {
            rows = [];
            _days[day] = rows;
        }

        var at = rows.FindIndex(row => string.Equals(row.Kind, kind, StringComparison.Ordinal) && string.Equals(row.Noun, noun, StringComparison.Ordinal));
        if (at < 0)
        {
            rows.Add(new DiaryEntry(kind, noun, count));
        }
        else
        {
            rows[at] = rows[at] with { Count = rows[at].Count + count };
        }
    }

    /// <summary>The days the save keeps (today and yesterday), oldest first.</summary>
    public IReadOnlyList<DiaryDaySave> Capture()
    {
        Prune();
        return _days.OrderBy(static pair => pair.Key).Where(static pair => pair.Value.Count > 0).Select(static pair => new DiaryDaySave(pair.Key, pair.Value.ToArray())).ToArray();
    }

    /// <summary>Puts a saved log back (the session's day may be set after it, so nothing is dropped here). A malformed row (no kind or noun, a count under 1) is left out.</summary>
    /// <param name="saved">The saved days, or <see langword="null"/> for a save without any.</param>
    public void Restore(IReadOnlyList<DiaryDaySave>? saved)
    {
        _days.Clear();
        foreach (var day in saved ?? [])
        {
            foreach (var row in day.Entries ?? [])
            {
                if (!string.IsNullOrEmpty(row.Kind) && !string.IsNullOrEmpty(row.Noun) && row.Count >= 1)
                {
                    Add(day.Day, row.Kind, row.Noun, row.Count);
                }
            }
        }
    }

    private void Prune()
    {
        var today = _today();
        foreach (var day in _days.Keys.Where(day => day > today || day < today - 1).ToArray())
        {
            _ = _days.Remove(day);
        }
    }
}
