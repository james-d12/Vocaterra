namespace Vocaterra.Game.Core.Diary;

/// <summary>
/// One answered question of the diary (DY03, diary-plan 3.4 and 3.6): the day it was written, the bundle prompt asked, the Spanish question,
/// what the player answered, the core's recast when there was a slip, and the diary's Spanish reply with its recording id when it has one.
/// Kept in the save (<see cref="DiaryJournal"/>) for the Entries tab. Plain values; no engine type.
/// </summary>
/// <param name="Day">The village day (<c>GuideSession.Day</c>) the entry was written on.</param>
/// <param name="PromptId">The bundle prompt id (<c>diary.ate_today</c>).</param>
/// <param name="Question">The Spanish question shown to the player.</param>
/// <param name="Answer">What the player typed or spoke.</param>
/// <param name="Correction">The core's recast or feedback note when there was a slip, or <see langword="null"/> when clean.</param>
/// <param name="Reply">The diary's Spanish reply (warm confirmation, gentle aside, or acknowledgement).</param>
/// <param name="QuestionLineId">The speech recording id of the question (<c>prompt.diary.ate_today</c>), or <see langword="null"/>.</param>
/// <param name="ReplyLineId">The speech recording id of the reply (<c>diary.reply.true.1</c>), or <see langword="null"/> for a dynamic aside.</param>
public sealed record DiaryPageEntry(
    int Day,
    string PromptId,
    string Question,
    string Answer,
    string? Correction,
    string Reply,
    string? QuestionLineId = null,
    string? ReplyLineId = null);

/// <summary>
/// The diary's kept entries across days (DY03, DY05): oldest first in storage, capped at <see cref="MaxEntries"/> so a long save never grows
/// without bound. Today's entries show on the writing page; past days show newest first on the Entries tab. Plain values; no clock.
/// </summary>
public sealed class DiaryJournal
{
    /// <summary>The most entries a save keeps; older entries are dropped from the front once the cap is exceeded.</summary>
    public const int MaxEntries = 100;

    private readonly List<DiaryPageEntry> _entries = [];

    /// <summary>Every kept entry, in the order written (oldest first).</summary>
    public IReadOnlyList<DiaryPageEntry> All => _entries;

    /// <summary>The distinct days that have at least one entry, newest first.</summary>
    public IReadOnlyList<int> Days => _entries.Select(static e => e.Day).Distinct().OrderByDescending(static d => d).ToArray();

    /// <summary>The entries written on one village day, in the order they were answered.</summary>
    /// <param name="day">The village day.</param>
    public IReadOnlyList<DiaryPageEntry> ForDay(int day) => _entries.Where(e => e.Day == day).ToArray();

    /// <summary>Whether the player has already answered this prompt on this day.</summary>
    /// <param name="day">The village day.</param>
    /// <param name="promptId">The bundle prompt id.</param>
    public bool HasAnswered(int day, string promptId) =>
        _entries.Any(e => e.Day == day && string.Equals(e.PromptId, promptId, StringComparison.Ordinal));

    /// <summary>Appends an answered entry and trims to <see cref="MaxEntries"/>.</summary>
    /// <param name="entry">The entry to keep.</param>
    public void Add(DiaryPageEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        _entries.Add(entry);
        Trim();
    }

    /// <summary>The entries the save keeps (oldest first, at most <see cref="MaxEntries"/>).</summary>
    public IReadOnlyList<DiaryPageEntry> Capture()
    {
        Trim();
        return _entries.ToArray();
    }

    /// <summary>Puts saved entries back, dropping any malformed row (missing prompt, question, answer or reply).</summary>
    /// <param name="saved">The saved entries, or <see langword="null"/> for none.</param>
    public void Restore(IReadOnlyList<DiaryPageEntry>? saved)
    {
        _entries.Clear();
        foreach (var entry in saved ?? [])
        {
            if (entry is not null
                && !string.IsNullOrEmpty(entry.PromptId)
                && !string.IsNullOrEmpty(entry.Question)
                && !string.IsNullOrEmpty(entry.Answer)
                && !string.IsNullOrEmpty(entry.Reply))
            {
                _entries.Add(entry);
            }
        }

        Trim();
    }

    private void Trim()
    {
        if (_entries.Count > MaxEntries)
        {
            _entries.RemoveRange(0, _entries.Count - MaxEntries);
        }
    }
}
