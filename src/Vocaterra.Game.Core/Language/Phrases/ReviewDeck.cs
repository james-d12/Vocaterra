using Vocaterra.Game.Core.Language.Words;
using Vocaterra.Game.Core.Session;

namespace Vocaterra.Game.Core.Language.Phrases;

/// <summary>Schedules familiar phrases for a conversation or a lesson without creating a separate task.</summary>
public sealed class ReviewDeck
{
    /// <summary>Default number of due phrases to consider.</summary>
    public const int MaxItems = 4;

    private readonly GuideSession _session;
    private readonly Queue<string> _notes = new();

    internal ReviewDeck(GuideSession session) => _session = session;

    /// <summary>Due phrases for which the guide has an authored question.</summary>
    public IReadOnlyList<string> Due() => Select(_session.PhraseProgress, _session.StoredTime.UnixSeconds, _session.Credit,
        id => PhraseReviews.Create(id, _session.Phrases, _session.Bundle) is not null);

    internal void Reset() => _notes.Clear();

    /// <summary>
    /// The phrases eligible for review: the due ones the guide has a request line for, the most overdue first, then those with the most "no sé" uses, then the sheet's
    /// order, at most <paramref name="max"/>; <paramref name="first"/> goes to the front when it is among them.
    /// </summary>
    /// <param name="progress">The phrase progress.</param>
    /// <param name="now">The stored time in Unix seconds.</param>
    /// <param name="rules">The credit rules (the gaps).</param>
    /// <param name="askable">Whether the guide can ask a phrase (it has a request line).</param>
    /// <param name="max">The most items.</param>
    /// <param name="first">A phrase to put first, or <see langword="null"/>.</param>
    public static IReadOnlyList<string> Select(PhraseProgress progress, long now, CreditRules rules, Func<string, bool> askable, int max = MaxItems, string? first = null)
    {
        ArgumentNullException.ThrowIfNull(progress);
        ArgumentNullException.ThrowIfNull(rules);
        ArgumentNullException.ThrowIfNull(askable);
        var due = progress.DuePhrases(now, rules).Where(d => askable(d.PhraseId)).ToList();
        var ordered = due
            .Select((d, i) => (Due: d, Order: i))
            .OrderByDescending(static x => x.Due.OverdueSeconds)
            .ThenByDescending(x => progress.RecordOf(x.Due.PhraseId).DontKnow)
            .ThenBy(static x => x.Order)
            .Select(static x => x.Due.PhraseId)
            .ToList();
        if (first is not null && ordered.Remove(first))
        {
            ordered.Insert(0, first);
        }

        return ordered.Take(Math.Max(0, max)).ToList();
    }

    /// <summary>Adds an English note for the front-end to show (a lesson's review step had nothing due, V23a).</summary>
    /// <param name="note">The note.</param>
    internal void Note(string note) => _notes.Enqueue(note);

    /// <summary>Takes the English notes the front-end is to show (a review step had nothing due), oldest first.</summary>
    public IReadOnlyList<string> TakeNotes()
    {
        var notes = _notes.ToArray();
        _notes.Clear();
        return notes;
    }
}
