using Vocaterra.Game.Core.Language.Phrases;
using Vocaterra.Game.Core.Npc;

namespace Vocaterra.Game.Core.Language.Lessons;

// The guided sequence of classes (L01, D-game-25): the teacher's one-line offer with Sí or No, the answer, and the old saves' split of the first lesson.
public sealed partial class LessonRunner
{
    /// <summary>The lesson that was split in two: the introduction keeps the id, its second half became <see cref="FirstClassId"/>.</summary>
    internal const string IntroductionId = "first-words";

    /// <summary>Luna's first class (units u4 and u4v of the first lesson before L01).</summary>
    internal const string FirstClassId = "first-class";

    private readonly Queue<string> _offerLines = new();
    private readonly HashSet<string> _declined = new(StringComparer.Ordinal);
    private int _declinedDay;
    private string? _offerId;
    private string? _offerNpc;

    /// <summary>The lines the teachers said this frame (the offers), for the panel; the audio goes through the support cues.</summary>
    public IReadOnlyList<string> TakeLines()
    {
        var lines = _offerLines.ToList();
        _offerLines.Clear();
        return lines;
    }

    /// <summary>The id of the lesson a teacher has just offered at this NPC (Sí takes it), or <see langword="null"/> when no offer stands.</summary>
    /// <param name="npc">The NPC's agent id.</param>
    public string? OfferStandingAt(string npc) => _offerId is not null && string.Equals(_offerNpc, npc, StringComparison.Ordinal) ? _offerId : null;

    /// <summary>
    /// The class a teacher would offer at a talk opening now (L01), or <see langword="null"/>: none while a lesson is engaged, none at a teacher the learner said no to today.
    /// A teacher offers a single class or job at a time. A linked job waits for a successful answer.
    /// </summary>
    /// <param name="npc">The NPC's agent id.</param>
    internal string? ClassOfferedAt(string npc)
    {
        if (Engaged || (_declinedDay == _session.Day && _declined.Contains(npc)))
        {
            return null;
        }

        return ClassAt(npc)?.Id;
    }

    // A quiet visit can repeat this teacher's latest class. This is a button only, so it
    // never takes a "Sí" meant for an offer or changes which teacher the journal points to.
    internal LessonOffer? PracticeFor(string npc)
    {
        if (JourneyPending || _activeId is not null || _replayId is not null)
        {
            return null;
        }

        var lesson = _book.Lessons.LastOrDefault(l => l.Npc == npc && IsDone(l.Id));
        return lesson is null ? null : new LessonOffer(lesson.Id, lesson.Title, lesson.Summary ?? lesson.English, false) { Practice = true };
    }

    // The panel opened on a teacher: when a class is open there, one line offers it (once a day, and not after a No). A paused class is offered again.
    private void MakeOffer(string npc)
    {
        _offerId = null;
        _offerNpc = null;
        if (Engaged || !_session.MayOfferClass(npc))
        {
            return;
        }

        if (_declinedDay != _session.Day)
        {
            _declined.Clear();
            _declinedDay = _session.Day;
        }

        if (_declined.Contains(npc) || ClassAt(npc) is not { } lesson)
        {
            return;
        }

        var lineId = $"{npc}.class_offer.1"; // the teacher's own pool (CL09: <npc>.class_offer), so the offer is in his voice
        var line = _session.Data.Speech.FirstOrDefault(l => string.Equals(l.LineId, lineId, StringComparison.Ordinal));
        if (line is null)
        {
            return;
        }

        _offerId = lesson.Id;
        _offerNpc = npc;
        _offerLines.Enqueue(line.Text);
        _session.Support.Enqueue(new AudioCue(line.Speaker, line.Text, line.LineId, "lesson"));
        _session.NoteNpcLine(npc, line.Text);
        _version++;
    }

    // The class a teacher can give now: the paused one at this NPC, else the next lesson in the book.
    private LessonDefinition? ClassAt(string npc)
    {
        if (_activeId is not null)
        {
            return _book.Find(_activeId) is { AutoStart: false } paused && string.Equals(CurrentNpcOf(paused), npc, StringComparison.Ordinal) ? paused : null;
        }

        return Available(npc) is { AutoStart: false } next ? next : null;
    }

    // In an exercise that asks for a repeat before a listening question, an interruption
    // or the teacher's invitation to resume may have displaced the line to listen to.
    internal string? ListeningLineAt(string npc)
    {
        if (!Engaged || CurrentNpc != npc || Current?.Phrase is not (PhraseIds.AgainPlease or PhraseIds.SlowerPlease)
            || Active is not { } lesson)
        {
            return null;
        }

        return lesson.Steps.ElementAtOrDefault(_states[lesson.Id].Step + 1) is { Type: LessonStepType.Listen } next
            ? next.Line?.Text : null;
    }

    // A repeated invitation still needs an answer. A different conversation withdraws
    // the offer so a later «Sí» answers the NPC's own question.
    internal bool OnClassTurn(GuideTurn turn, bool repeat)
    {
        if (repeat || turn.Unsure)
        {
            return false;
        }

        var standing = OfferStandingAt(turn.Npc);
        _offerId = null;
        _offerNpc = null;
        if (Engaged)
        {
            return false;
        }

        var answer = _session.Data.Words.Classes.Read(turn.Line);
        if (standing is not null && answer == ClassAnswer.Yes)
        {
            return Start(standing);
        }

        if (standing is not null && answer == ClassAnswer.No)
        {
            _ = _declined.Add(turn.Npc);
            _version++;
            return true;
        }

        if (answer == ClassAnswer.Ask && ClassAt(turn.Npc) is { } lesson)
        {
            return Start(lesson.Id);
        }

        return false;
    }
}
