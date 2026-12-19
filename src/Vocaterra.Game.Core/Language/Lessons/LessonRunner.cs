using System.Globalization;
using Vocaterra.Game.Core.Content;
using Vocaterra.Game.Core.Event;
using Vocaterra.Game.Core.Language.Phrases;
using Vocaterra.Game.Core.Language.Speech;
using Vocaterra.Game.Core.Language.Words;
using Vocaterra.Game.Core.Npc;
using Vocaterra.Game.Core.Save;
using Vocaterra.Game.Core.Session;
using PhraseNegation = Vocaterra.Game.Core.Language.Lessons.AnswerReadings.PhraseNegation;

namespace Vocaterra.Game.Core.Language.Lessons;

/// <summary>Where a lesson stands.</summary>
public enum LessonStatus
{
    /// <summary>Not begun.</summary>
    NotStarted,

    /// <summary>Begun and not finished (it may be paused: the panel is closed, or the learner left it).</summary>
    InProgress,

    /// <summary>Every step ended (done, skipped or moved on from).</summary>
    Completed,
}

/// <summary>
/// What the lesson strip draws for the lesson step in progress: plain values, no engine type. The English is the step's text, in its own colour; the
/// Spanish is the line to hear or the phrase to say.
/// </summary>
/// <param name="LessonId">The lesson's id.</param>
/// <param name="Title">The lesson's English title.</param>
/// <param name="StepNumber">The step's number from 1.</param>
/// <param name="StepCount">The number of steps.</param>
/// <param name="Type">What the step asks.</param>
/// <param name="Heading">The step's kind in English (<c>Say it</c>).</param>
/// <param name="English">The step's English text.</param>
/// <param name="Spanish">The Spanish line (the NPC's line, or the phrase to say), or <see langword="null"/>.</param>
/// <param name="Translation">The meaning of the Spanish line in English, or <see langword="null"/>.</param>
/// <param name="Hint">The English hint after the help path or a retry, or <see langword="null"/>.</param>
/// <param name="Options">For a listen step, the English options.</param>
/// <param name="Picked">For a listen step, the option picked (-1: none yet).</param>
/// <param name="CanContinue">Whether Continue ends the step now.</param>
/// <param name="WaitsOnTurn">Whether the step waits for the learner to say something.</param>
/// <param name="WaitsOnWorld">Whether the step waits for something to happen in the world.</param>
/// <param name="RecapLines">For a recap step, the phrases practised as <c>Hola. = Hello.</c>.</param>
public sealed record LessonView(
    string LessonId,
    string Title,
    int StepNumber,
    int StepCount,
    LessonStepType Type,
    string Heading,
    string English,
    string? Spanish,
    string? Translation,
    string? Hint,
    IReadOnlyList<string> Options,
    int Picked,
    bool CanContinue,
    bool WaitsOnTurn,
    bool WaitsOnWorld,
    IReadOnlyList<string> RecapLines)
{
    /// <summary>A speaking exercise is currently giving help or a retry for this answer, rather than a note about a previous step.</summary>
    public bool AnswerHint { get; init; }

    /// <summary>Practice can be skipped. A checked recap must be finished.</summary>
    public bool CanSkip { get; init; } = true;

    /// <summary>Which question is showing, or zero outside a check.</summary>
    public int CheckNumber { get; init; }
}

/// <summary>A lesson on offer at an NPC: a positive reply starts (or resumes) it.</summary>
/// <param name="LessonId">The lesson's id.</param>
/// <param name="Title">The lesson's English title.</param>
/// <param name="English">One line about it.</param>
/// <param name="Resume">Whether the learner has begun it already.</param>
public sealed record LessonOffer(string LessonId, string Title, string English, bool Resume)
{
    /// <summary>Show a lesson action only when there is no invitation awaiting a spoken or typed reply.</summary>
    public bool ShowButton { get; init; }

    /// <summary>Whether the button repeats a completed lesson.</summary>
    public bool Practice { get; init; }

    /// <summary>The action on the teacher's lesson button.</summary>
    public string ActionKey => Resume ? "bookResume" : Practice ? "bookPractise" : "startLesson";
}

/// <summary>One step of a lesson as the record shows it: the step's id and how it ended.</summary>
/// <param name="StepId">The step's id.</param>
/// <param name="Outcome">Done, skipped or moved on.</param>
public sealed record LessonUnitRow(string StepId, StepOutcome Outcome);

/// <summary>
/// One lesson in the learner's record (S19): where it stands, the units (steps) finished so far in the current run, the session it was last completed in,
/// the turns taken at its turn steps, the help used (the English hint, "no sé", the repeats asked for), and the phrases it teaches. The counts are over every
/// run of the lesson; <see cref="Units"/> is the current run's.
/// </summary>
/// <param name="LessonId">The lesson's id.</param>
/// <param name="Title">The lesson's English title.</param>
/// <param name="English">The lesson's English line.</param>
/// <param name="Status">Not started, in progress or completed.</param>
/// <param name="StepCount">The number of steps (units) in the lesson.</param>
/// <param name="Units">The finished steps, in order.</param>
/// <param name="CompletedSession">The play session the lesson was last completed in, or <see langword="null"/> (never, or before this record was kept: a load of a version 1 save).</param>
/// <param name="Turns">The turns the learner took at the lesson's turn steps (a repeat or answer step).</param>
/// <param name="HelpUses">The times the help path was used (the English hint shown, the model line again, the card).</param>
/// <param name="DontKnowUses">The times "no sé" was said or pressed in the lesson.</param>
/// <param name="RepeatUses">The times the learner asked the guide to say the lesson's line again ("Otra vez, por favor", "Más despacio, por favor").</param>
/// <param name="Phrases">The phrases the lesson teaches, in order.</param>
/// <param name="Summary">The lesson's English summary for a completed lesson (what the learner can say now), or <see langword="null"/>.</param>
/// <param name="StepIds">The lesson's step ids in order (the book groups them into units), or <see langword="null"/> for a version 1 load.</param>
/// <param name="Class">Whether the lesson is a class (L01): every lesson but the introduction, which starts by itself.</param>
public sealed record LessonRecordRow(
    string LessonId,
    string Title,
    string English,
    LessonStatus Status,
    int StepCount,
    IReadOnlyList<LessonUnitRow> Units,
    int? CompletedSession,
    int Turns,
    int HelpUses,
    int DontKnowUses,
    int RepeatUses,
    IReadOnlyList<string> Phrases,
    string? Summary = null,
    IReadOnlyList<string>? StepIds = null,
    bool Class = false);

/// <summary>
/// Runs the lessons of <c>game/lessons.json</c> (S16): a data-driven sequence of steps attached to an NPC. One lesson runs at a time; each practice step has a skip and a
/// help path; a failed or uncertain turn moves on after the step's attempts (fail-forward, D-game-9: the recognition's trouble is never the learner's failure and
/// the final checks use choices with unlimited retries). The runner is plain state with no engine type, no clock and no random numbers: the session feeds it the turns
/// and world events it applies, and everything it does is a <see cref="LessonEvent"/> in the session's events (the console and the session log).
/// </summary>
/// <remarks>
/// <para>
/// <b>The steps.</b> <c>explain</c>, <c>model</c> and <c>recap</c> end on <see cref="Continue"/>. <c>listen</c> ends on a right pick (then Continue), or moves on after
/// its attempts with the right meaning shown. <c>repeat</c> keeps the phrase's card and audio up and counts the learner's use as a supported use of the phrase
/// (S8); <c>answer</c> shows no card and counts the use by the S8 rules for a phrase the NPC asked (unaided, or supported after help). Both are real turns through the
/// core, evaluated at the step's bundle prompt: a turn the core understood as the phrase ends the step (a slip in it is the phrase tracking's business, not the
/// lesson's); a turn it did not understand, an uncertain recognition or another phrase is an attempt that did not work, and after <see cref="LessonStep.Attempts"/>
/// of them the step moves on. Asking for help or saying "no sé" is never an attempt. <c>do</c> ends on the world event the game raises (a pickup...).
/// </para>
/// <para>
/// <b>Practice steps can be skipped</b> (<see cref="Skip"/>) <b>and has a help path</b> (<see cref="Help"/>: the step's English hint, its model line again and, for a step with a
/// phrase, the card and the English). Progress is saved with the game (<see cref="Capture"/> and <see cref="Restore"/>).
/// </para>
/// <para>
/// <b>Engaged or not.</b> A lesson only takes over the NPC's conversation while it is <i>engaged</i> (<see cref="Engaged"/>): started with <see cref="Start"/> (a positive reply) or
/// by itself for a lesson with <c>autoStart</c>. Closing the panel pauses a lesson that is not <c>autoStart</c>; an <c>autoStart</c> lesson engages again the next time
/// the player talks to its NPC. A paused lesson is offered again (<see cref="OfferFor"/>); the NPC's ordinary conversation is never hijacked by a lesson the
/// learner left.
/// </para>
/// </remarks>
public sealed partial class LessonRunner
{
    private sealed class State
    {
        public LessonStatus Status { get; set; }

        public int Step { get; set; }

        public List<(string StepId, StepOutcome Outcome)> Outcomes { get; } = [];

        public int ChecksDone { get; set; }

        public bool FirstMeeting { get; set; }

        public int Attempts { get; set; }

        public bool Helped { get; set; }

        public int Picked { get; set; } = -1;

        public StepOutcome? Pending { get; set; }

        public string? Hint { get; set; }

        // The review step in progress, resolved to the candidate it asks (X06): the step with that candidate's phrase, line, prompt and translation. Null for any other step.
        public LessonStep? Asked { get; set; }

        // A rest between two activities. It has no outcome or credit. A save resumes at the next real step.
        public LessonStep? Pause { get; set; }

        // The record of the lesson (S19), over every run of it: the turns that reached its turn steps, the help uses, the "no sé" uses, the
        // repeats asked for, and the session it was last completed in.
        public int Turns { get; set; }

        public int HelpUses { get; set; }

        public int DontKnowUses { get; set; }

        public int RepeatUses { get; set; }

        public int? CompletedSession { get; set; }

        // Whether the lesson was ever completed (S26): a replay puts the lesson back in progress, and what unlocks after it, and the objective, must not forget.
        public bool Done { get; set; }
    }

    private readonly GuideSession _session;
    private readonly LessonBook _book;
    private readonly LocaleText _locale;
    private readonly TypedUtteranceEvaluator _reader;
    private readonly Dictionary<string, State> _states = new(StringComparer.Ordinal);

    // Z02c: the negation each phrase expects at a prompt, read once from the phrase's own Spanish (null: not compared), per phrase and prompt.
    private readonly Dictionary<(string Phrase, string Prompt), PhraseNegation?> _negations = new();
    private string? _activeId;
    private string? _testLessonId;
    private string? _replayId;
    private bool _engaged;
    private int _version;

    internal LessonRunner(GuideSession session, LessonBook book, LocaleText english, TypedUtteranceEvaluator reader)
    {
        _session = session;
        _book = book;
        _locale = english;
        _reader = reader;
        foreach (var lesson in book.Lessons)
        {
            _states[lesson.Id] = new State();
        }
    }

    /// <summary>The lessons the runner can run.</summary>
    public LessonBook Book => _book;

    /// <summary>A number that changes whenever what the strip draws changes (a step began or ended, a hint appeared, a pick was made).</summary>
    public int Version => _version;

    /// <summary>
    /// The learner's record of every lesson (S19), in the bundle's lesson order: where each stands, its finished steps, the session it was completed in, the turns
    /// taken and the help used. It is kept by the runner's own events and saved with the game.
    /// </summary>
    public IReadOnlyList<LessonRecordRow> Record => _book.Lessons.Select(lesson =>
    {
        var state = _states[lesson.Id];
        return new LessonRecordRow(
            lesson.Id,
            lesson.Title,
            lesson.English,
            state.Status,
            lesson.Steps.Count,
            state.Outcomes.Select(static o => new LessonUnitRow(o.StepId, o.Outcome)).ToArray(),
            state.CompletedSession,
            state.Turns,
            state.HelpUses,
            state.DontKnowUses,
            state.RepeatUses,
            lesson.TaughtPhrases,
            lesson.Summary,
            lesson.Steps.Select(static step => step.Id).ToArray(),
            !lesson.AutoStart);
    }).ToArray();

    /// <summary>The lesson that has begun and not finished, or <see langword="null"/>.</summary>
    public LessonDefinition? Active => _activeId is null ? null : _book.Find(_activeId);

    /// <summary>Whether the active lesson has the NPC's conversation (see the type's remarks).</summary>
    public bool Engaged => _engaged && _activeId is not null;

    /// <summary>The step in progress of the active lesson, or <see langword="null"/>.</summary>
    public LessonStep? Current => Active is { } lesson ? StepOf(lesson, _states[lesson.Id]) : null;

    /// <summary>The current recap question, before the final summary.</summary>
    public LessonCheck? CurrentCheck => Active is { } lesson ? Current?.Checks.ElementAtOrDefault(_states[lesson.Id].ChecksDone) : null;

    /// <summary>Whether the next exercise is waiting for the learner to continue after a break.</summary>
    public bool AtPause => Active is { } lesson && _states[lesson.Id].Pause is not null;

    /// <summary>The number of the step in progress, from 1 (0 when no lesson is active).</summary>
    public int StepNumber => Active is { } lesson ? _states[lesson.Id].Step + 1 : 0;

    /// <summary>Where a lesson stands.</summary>
    /// <param name="lessonId">The lesson's id.</param>
    public LessonStatus StatusOf(string lessonId) => _states.TryGetValue(lessonId, out var state) ? state.Status : LessonStatus.NotStarted;

    /// <summary>Whether the lesson was completed at some time (S26): true while a replay of it is under way too.</summary>
    /// <param name="lessonId">The lesson's id.</param>
    public bool IsDone(string lessonId) => _states.TryGetValue(lessonId, out var state) && (state.Done || state.Status == LessonStatus.Completed);

    // A save can have gaps when a lesson is inserted. Always return to the first gap and keep later completions.
    internal LessonDefinition? NextLesson => Active ?? _book.Lessons.FirstOrDefault(l => !IsDone(l.Id));

    private bool JourneyPending => _session is VoxelSession { Journey.HasRoute: true } world
        && (world.Day == 1 || world.Journey.Stage != LunaJourneyStage.SettledAtCottage);

    private bool WaitingForJourney(LessonDefinition lesson) => lesson.Id == FirstClassId && JourneyPending;

    /// <summary>Only the next lesson in the book opens for the first time. Completed lessons remain available for practice.</summary>
    /// <param name="lesson">The lesson.</param>
    public bool IsUnlocked(LessonDefinition lesson)
    {
        ArgumentNullException.ThrowIfNull(lesson);
        return (lesson.AutoStart || _session.HasMet(lesson.Npc)) && (IsDone(lesson.Id) || (lesson.Id == NextLesson?.Id && !WaitingForJourney(lesson)));
    }

    /// <summary>Whether the learner has begun a lesson or done it (village-plan V20): free talk credits the phrases it teaches (<see cref="Credits"/>).</summary>
    /// <param name="lessonId">The lesson's id.</param>
    public bool IsBegun(string lessonId) => StatusOf(lessonId) != LessonStatus.NotStarted || IsDone(lessonId);

    /// <summary>
    /// Whether free talk credits a phrase said at any NPC (village-plan V20, handover 9.3 D (b)): a lesson the learner has begun or done teaches it. Before, free talk
    /// credited only the rows of the NPC's focus, so <c>Mañana compraré pan.</c> said to Luz after its lesson counted no use.
    /// </summary>
    /// <param name="phraseId">The phrase sheet's id.</param>
    public bool Credits(string phraseId) => _book.TeachersOf(phraseId).Any(lesson => IsBegun(lesson.Id));

    /// <summary>The phrases free talk credits now (<see cref="Credits"/>): those of the lessons begun or done, for a turn's scene (<see cref="Npc.GuideScene.Credited"/>).</summary>
    public IReadOnlySet<string> CreditedPhrases => _book.Lessons.Where(lesson => IsBegun(lesson.Id)).SelectMany(static lesson => lesson.TaughtPhrases).ToHashSet(StringComparer.Ordinal);

    /// <summary>
    /// Why a lesson that is not begun waits (L01, the book's Lessons page): its teacher is not met yet (<see cref="LessonWaitKind.Meet"/>), the lesson it comes after is not
    /// done (<see cref="LessonWaitKind.After"/>), or the class is on offer (<see cref="LessonWaitKind.Open"/>). <see langword="null"/> for a lesson begun or done, or an unknown one.
    /// </summary>
    /// <param name="lessonId">The lesson's id.</param>
    public LessonWait? WaitOf(string lessonId)
    {
        ArgumentNullException.ThrowIfNull(lessonId);
        if (_book.Find(lessonId) is not { } lesson || StatusOf(lesson.Id) != LessonStatus.NotStarted || IsDone(lesson.Id))
        {
            return null;
        }

        if (NextLesson is { } next && next.Id != lesson.Id)
        {
            // Only the next lesson should send the learner to meet a teacher.
            var blocker = lesson.After is { } after && !IsDone(after) ? after : next.Id;
            return new LessonWait(LessonWaitKind.After, lesson.Session, lesson.Npc, blocker);
        }

        if (WaitingForJourney(lesson))
        {
            return new LessonWait(LessonWaitKind.Journey, lesson.Session, lesson.Npc);
        }

        if (lesson.AutoStart)
        {
            return new LessonWait(LessonWaitKind.Next, lesson.Session, lesson.Npc);
        }

        if (!_session.HasMet(lesson.Npc))
        {
            return new LessonWait(LessonWaitKind.Meet, lesson.Session, lesson.Npc);
        }

        return new LessonWait(LessonWaitKind.Open, lesson.Session, lesson.Npc);
    }

    /// <summary>The id of the lesson the learner asked to practise again from the book, which starts when they talk to its NPC; <see langword="null"/> when none.</summary>
    public string? ReplayPending => _replayId;

    /// <summary>Whether a completed lesson is being practised or has been requested again.</summary>
    public bool PractisingAgain => (_activeId ?? _replayId) is { } id && IsDone(id);

    /// <summary>Leaves optional practice without awarding a completion or ending a first attempt.</summary>
    public bool EndPractice()
    {
        if (!PractisingAgain)
        {
            return false;
        }

        _replayId = null;
        if (Active is { } lesson)
        {
            var state = _states[lesson.Id];
            state.Status = LessonStatus.Completed;
            state.Step = lesson.Steps.Count - 1;
            state.ChecksDone = 0;
            state.Asked = null;
            state.Pause = null;
            _activeId = null;
            _engaged = false;
            _session.RefreshLessonSupport();
        }

        _version++;
        return true;
    }

    /// <summary>
    /// Asks for a class (the book's "Ask for a class", L01) or to practise a completed lesson again ("Practise again", S26). The lesson starts when the learner talks to its NPC,
    /// from its first step (a paused one where it stopped); a done lesson's progress stays "done" meanwhile. Refused (<see langword="false"/>) for an unknown lesson, one that is not
    /// open yet (its teacher not met, its earlier lesson not done), or while another lesson is under way.
    /// </summary>
    /// <param name="lessonId">The lesson's id.</param>
    public bool RequestReplay(string lessonId)
    {
        ArgumentNullException.ThrowIfNull(lessonId);
        if (_book.Find(lessonId) is not { } lesson)
        {
            return false;
        }

        if (_activeId is not null)
        {
            if (_activeId != lessonId)
            {
                return false;
            }

            // A paused replay is still "done" for progression, but resumes at its current teacher.
            _replayId = lesson.Id;
            _session.LessonReplayAsked(TalkTarget ?? CurrentNpcOf(lesson));
            _version++;
            return true;
        }

        if (!IsDone(lessonId) && !IsUnlocked(lesson))
        {
            return false;
        }

        _replayId = lesson.Id;
        _session.LogEvent(new LessonEvent(_session.CurrentTick, _session.StoredTime.UnixSeconds, LessonEventKind.ReplayRequested, lesson.Id, 0, string.Empty, string.Empty, null, null));
        _session.LessonReplayAsked(lesson.Npc);
        _version++;
        return true;
    }

    /// <summary>The English objective line for a lesson practised again (S26): where to go and which lesson, or <see langword="null"/> when none is pending.</summary>
    public string? ReplayHud => _replayId is { } id && _book.Find(id) is { } lesson
        ? _activeId is null
            ? _locale.Ui(IsDone(id) ? "replayHud" : "classHud", ("npc", _locale.NpcName(lesson.Npc).ToLowerInvariant()), ("title", lesson.ShortTitle))
            : _locale.Ui("resumeLesson", ("npc", _locale.Called(TalkTarget ?? CurrentNpcOf(lesson))), ("title", lesson.ShortTitle))
        : null;

    /// <summary>The NPC the step in progress is said at: the step's own, or its lesson's; <see langword="null"/> when no lesson is active.</summary>
    public string? CurrentNpc => Active is { } lesson && Current is { } step ? lesson.NpcOf(step) : null;

    /// <summary>
    /// The NPC the learner is to be talking to for the step in progress (S26): the NPC a <c>do</c> step walks them to (<see cref="LessonStep.At"/>), else <see cref="CurrentNpc"/>.
    /// The scripted run walks there.
    /// </summary>
    public string? TalkTarget => Current is { At: { } at } ? at : CurrentNpc;

    /// <summary>How the steps of a lesson ended so far, in order.</summary>
    /// <param name="lessonId">The lesson's id.</param>
    public IReadOnlyList<(string StepId, StepOutcome Outcome)> OutcomesOf(string lessonId) =>
        _states.TryGetValue(lessonId, out var state) ? state.Outcomes.ToArray() : [];

    /// <summary>The tries used on the step in progress.</summary>
    public int Attempts => Active is { } lesson ? _states[lesson.Id].Attempts : 0;

    /// <summary>Whether the help path was used on the step in progress.</summary>
    public bool Helped => Active is { } lesson && _states[lesson.Id].Helped;

    /// <summary>
    /// The paused class, requested practice or next lesson, only at its teacher. Returns <see langword="null"/> during a lesson.
    /// </summary>
    /// <param name="npc">The NPC's agent id.</param>
    public LessonOffer? OfferFor(string npc)
    {
        ArgumentNullException.ThrowIfNull(npc);
        if (Engaged)
        {
            return null;
        }

        var lesson = _activeId is not null && _book.Find(_activeId) is { } paused && string.Equals(CurrentNpcOf(paused), npc, StringComparison.Ordinal)
            ? paused
            : Available(npc);
        return lesson is null ? null : new LessonOffer(lesson.Id, lesson.Title, lesson.English, StatusOf(lesson.Id) == LessonStatus.InProgress);
    }

    // A requested replay takes precedence until the learner reaches its teacher.
    private LessonDefinition? Available(string npc)
    {
        if (_activeId is not null)
        {
            return null;
        }

        if (_replayId is { } replay && _book.Find(replay) is { } again)
        {
            return again.Npc == npc && (IsDone(again.Id) || IsUnlocked(again)) ? again : null;
        }

        return NextLesson is { } next && next.Npc == npc && IsUnlocked(next) ? next : null;
    }

    // The NPC the active lesson's step in progress is said at.
    private string CurrentNpcOf(LessonDefinition lesson) => lesson.NpcOf(lesson.Steps[_states[lesson.Id].Step]);

    /// <summary>
    /// Starts a lesson, or takes up the paused one again where it stopped. Refused (<see langword="false"/>) for an unknown lesson or when another lesson is
    /// active. A completed lesson starts again from its first step.
    /// </summary>
    /// <param name="lessonId">The lesson's id.</param>
    public bool Start(string lessonId) => Start(lessonId, scripted: false);

    // Scripted screenshots intentionally exercise isolated lessons outside the normal sequence.
    internal bool Start(string lessonId, bool scripted)
    {
        ArgumentNullException.ThrowIfNull(lessonId);
        if (_book.Find(lessonId) is not { } lesson || (_activeId is not null && !string.Equals(_activeId, lessonId, StringComparison.Ordinal)))
        {
            return false;
        }

        if (_activeId is null && !scripted && !IsDone(lessonId) && !IsUnlocked(lesson))
        {
            return false;
        }

        // An explicit start or resume can supersede a review already on the panel.
        // Otherwise the review's prompt takes precedence over the lesson on the next turn.
        if (_session.TalkOpenOn(CurrentNpcOf(lesson)))
        {
            _session.EndReview();
        }

        // The learner may have pressed Start without answering the spoken invitation.
        _offerId = null;
        _offerNpc = null;
        var state = _states[lesson.Id];
        if (_activeId is null)
        {
            if (state.Status == LessonStatus.Completed)
            {
                state.Done = true; // a replay: the lesson stays done while it runs again (S26)
                state.Outcomes.Clear();
                state.Step = 0;
            }

            if (string.Equals(_replayId, lesson.Id, StringComparison.Ordinal))
            {
                _replayId = null;
            }

            _activeId = lesson.Id;
            state.Status = LessonStatus.InProgress;
            _engaged = true;
            Emit(LessonEventKind.LessonStarted, lesson, null, null, null, state.Step > 0 ? "resumed" : null);
            Enter(lesson, state, starting: true);
            return true;
        }

        if (!_engaged)
        {
            _engaged = true;
            Enter(lesson, state); // taken up again after a pause: the same step, as new
        }

        return true;
    }

    /// <summary>What the lesson strip draws now, or <see langword="null"/> when no lesson is engaged.</summary>
    public LessonView? View
    {
        get
        {
            if (!Engaged || Active is not { } lesson)
            {
                return null;
            }

            var state = _states[lesson.Id];
            var step = StepOf(lesson, state);
            var spanish = step.Line?.Text ?? (step.Phrase is { } phrase && !HidesPhrase(step, state) ? _session.Phrases.Find(phrase)?.Spanish : null);
            var heading = _locale.Ui(step.Type switch
            {
                LessonStepType.Explain => "stepExplain",
                LessonStepType.Model => "stepModel",
                LessonStepType.Listen => "stepListen",
                LessonStepType.Repeat => "stepRepeat",
                LessonStepType.Answer => "stepAnswer",
                LessonStepType.Do => "stepDo",
                LessonStepType.Review => "stepReview",
                _ => "stepRecap",
            });
            var check = CurrentCheck;
            var instruction = check is null
                ? _session.LessonTradeText(lesson.NpcOf(step), step.Phrase, step.English, step.HoldShop || IsDone(lesson.Id))
                : _locale.Ui(check.Spoken ? "lessonSayCheck" : "lessonCheck", ("n", (state.ChecksDone + 1).ToString(CultureInfo.InvariantCulture)),
                    ("total", step.Checks.Count.ToString(CultureInfo.InvariantCulture)), ("question", check.Question));
            return new LessonView(
                lesson.Id,
                lesson.Title,
                state.Step + 1,
                lesson.Steps.Count,
                step.Type,
                heading,
                instruction,
                spanish,
                step.Translation,
                state.Hint,
                check is { Spoken: true } ? [] : check?.Options ?? step.Options,
                state.Picked,
                state.Pending is not null,
                step.WaitsOnTurn || (check is { Spoken: true } && state.Pending is null),
                step.Type == LessonStepType.Do,
                step.Type == LessonStepType.Recap && check is null ? RecapLines(lesson, step) : [])
            {
                CanSkip = step.Checks.Count == 0,
                CheckNumber = check is null ? 0 : state.ChecksDone + 1,
                AnswerHint = step.WaitsOnTurn && state.Hint is not null && (state.Helped || state.Attempts > 0),
            };
        }
    }

    /// <summary>
    /// The short English line the objective area shows while an engaged lesson waits on a <c>do</c> step that has one (S17: "Pick a fruit from a berry bush, then
    /// go back to Luna"), or <see langword="null"/>.
    /// </summary>
    public string? HudLine => Engaged && Current is { Type: LessonStepType.Do, Hud: { } hud } ? hud : null;

    /// <summary>
    /// The prompt the next line the learner sends is evaluated at, while the step in progress waits on a turn and the panel is open on the lesson's NPC; otherwise
    /// <see langword="null"/> (the NPC's own prompt).
    /// </summary>
    public string? ActivePrompt => TurnStep()?.Prompt;

    /// <summary>The phrase the step in progress has in play, for the support state: the card is up for a <c>repeat</c> step (a build step, Z02, keeps it down until help) and down for an <c>answer</c> step, and a <c>review</c> step follows the phrase's rung.</summary>
    public LessonFocus? Focus => TurnStep() is { Phrase: { } phrase } step ? new LessonFocus(phrase, step.Type == LessonStepType.Repeat && !step.Build, step.Type == LessonStepType.Review) : null;

    // A build step (Z02) keeps the phrase's Spanish off the strip while it waits: until the help key, or a turn that did not work, shows it (an answer step shows its NPC's line, never the phrase).
    private static bool HidesPhrase(LessonStep step, State state) => step.Build && !state.Helped && state.Attempts == 0;

    /// <summary>Whether the help and "no sé" buttons belong to the lesson now (a lesson is engaged and the panel is open on its NPC).</summary>
    public bool HandlesHelp => Engaged && CurrentNpc is { } npc && _session.TalkOpenOn(npc) && !_session.HandOverOpen; // a hand-over waiting (issue #42) takes them

    /// <summary>What a Spanish line of a lesson means in English (the translation of the <c>model</c>, <c>listen</c> or <c>answer</c> step that plays it), or <see langword="null"/>.</summary>
    /// <param name="spanish">The line's text.</param>
    public string? TranslationOf(string spanish)
    {
        ArgumentNullException.ThrowIfNull(spanish);
        var plain = PhraseSheet.Plain(spanish);
        return _book.Lessons
            .SelectMany(static l => l.Steps)
            .FirstOrDefault(s => s.Line is not null && s.Translation is not null && string.Equals(PhraseSheet.Plain(s.Line.Text), plain, StringComparison.Ordinal))
            ?.Translation;
    }

    /// <summary>
    /// Whether the English under an NPC's Spanish line is withheld now (Z04b): the engaged lesson has a <c>listen</c> step with <c>holdEnglish</c> that plays this line and is
    /// not answered yet, so the gloss would answer the quiz before it is asked. It holds for the line wherever it was said (the model step before, the repeat after «otra vez»).
    /// </summary>
    /// <param name="spanish">The line's text.</param>
    public bool HoldsEnglishOf(string spanish)
    {
        ArgumentNullException.ThrowIfNull(spanish);
        if (!Engaged || Active is not { } lesson)
        {
            return false;
        }

        var state = _states[lesson.Id];
        var plain = PhraseSheet.Plain(spanish);
        for (var index = state.Step; index < lesson.Steps.Count; index++)
        {
            if (lesson.Steps[index] is { Type: LessonStepType.Listen, HoldEnglish: true, Line: { } line } && string.Equals(PhraseSheet.Plain(line.Text), plain, StringComparison.Ordinal))
            {
                return index > state.Step || state.Pending is null; // the quiz itself: held until it is picked
            }
        }

        return false;
    }

    // The step in progress when it waits on a turn, the lesson is engaged and the panel is open on its NPC.
    private LessonStep? TurnStep() =>
        Engaged && Current is { WaitsOnTurn: true } step && CurrentNpc is { } npc && _session.TalkOpenOn(npc) ? step : null;

    // ---- What the learner does.

    // The worker receives the current question, never the live runner. Ignore late answers after Continue.
    internal LessonCheck? SpokenCheck => HandlesHelp && CurrentCheck is { Spoken: true } check ? check : null;

    internal bool AnswerCheck(LessonCheck check, GuideTurn turn)
    {
        if (Active is not { } lesson || !ReferenceEquals(check, SpokenCheck) || turn.Npc != CurrentNpc
            || _states[lesson.Id].Pending is not null || turn.Input == InputKind.Button)
        {
            return false;
        }

        var state = _states[lesson.Id];
        state.Turns++;
        if (turn.AnswerAccepted == true)
        {
            state.Pending = StepOutcome.Done;
            state.Hint = _locale.Ui("lessonSaid");
        }
        else
        {
            state.Attempts++;
            state.Hint = turn.Uncertain ? _locale.Ui("micFailed") : _locale.Ui("lessonTrySaying", ("answer", check.Answers[0]));
            Emit(LessonEventKind.Retry, lesson, state, StepOf(lesson, state), null, $"check {state.ChecksDone + 1}, {turn.Input}");
        }

        _version++;
        return true;
    }

    /// <summary>Ends the step in progress when it is waiting for Continue (explain, model, recap, and a listen step that was picked). Returns whether it did.</summary>
    public bool Continue()
    {
        if (!Engaged || Active is not { } lesson)
        {
            return false;
        }

        var state = _states[lesson.Id];
        if (state.Pause is not null)
        {
            Enter(lesson, state);
            return true;
        }

        if (state.Pending is not { } outcome)
        {
            return false;
        }

        if (CurrentCheck is not null)
        {
            state.ChecksDone++;
            state.Hint = null;
            state.Picked = -1;
            state.Pending = CurrentCheck is null ? StepOutcome.Done : null;
            _version++;
            return true;
        }

        Finish(lesson, state, outcome, null);
        return true;
    }

    /// <summary>Skips a practice step. The final checks and their summary cannot be skipped.</summary>
    public bool Skip()
    {
        if (!Engaged || Active is not { } lesson)
        {
            return false;
        }

        if (_states[lesson.Id].Pause is not null)
        {
            return Continue();
        }

        if (Current is { Checks.Count: > 0 })
        {
            return false;
        }

        Finish(lesson, _states[lesson.Id], StepOutcome.Skipped, null);
        return true;
    }

    /// <summary>
    /// The help path of the step in progress: its English hint, its model line again and, for a step with a phrase, the phrase's card and English (the help key shows
    /// the English at every rung). Never an attempt, never a failure. Returns whether a lesson was engaged.
    /// </summary>
    public bool Help()
    {
        if (!Engaged || Active is not { } lesson)
        {
            return false;
        }

        var state = _states[lesson.Id];
        var step = StepOf(lesson, state);
        state.Helped = true;
        state.HelpUses++;
        state.Hint = CurrentCheck is { Spoken: true } check
            ? _locale.Ui("lessonTrySaying", ("answer", check.Answers[0]))
            : CurrentCheck?.Help ?? step.Help ?? _locale.Ui("helpDefault");
        Emit(LessonEventKind.Help, lesson, state, step, null, null);
        if (step.Line is { } line)
        {
            _session.Support.Enqueue(new AudioCue(line.Speaker, line.Text, line.LineId, "lesson-help"));
        }

        if (step.WaitsOnTurn)
        {
            _session.RevealLessonSupport();
        }

        _version++;
        return true;
    }

    /// <summary>
    /// "No sé" during the lesson: the help path, and for a step with a phrase a "no sé" use of it in the phrase tracking (the ladder steps up). Never an attempt.
    /// Returns whether a lesson was engaged.
    /// </summary>
    public bool DontKnow()
    {
        if (!Engaged || Active is not { } lesson)
        {
            return false;
        }

        var step = StepOf(lesson, _states[lesson.Id]);
        _states[lesson.Id].DontKnowUses++;
        _session.LogVoice(VoiceEventKind.NoSe);
        if (step.WaitsOnTurn && step.Phrase is { } phrase)
        {
            _session.LogLessonDontKnow(lesson.NpcOf(step), step.Prompt ?? string.Empty, phrase);
        }

        return Help();
    }

    /// <summary>
    /// Picks an option of a recap check or listen step (0-based). Recap questions allow unlimited retries. A right pick ends the step once the learner continues; a wrong one is an attempt, and when the attempts run out the
    /// step shows the right meaning and moves on at Continue. Returns whether the pick was taken.
    /// </summary>
    /// <param name="option">The index in the step's options.</param>
    public bool Pick(int option)
    {
        if (!Engaged || Active is not { } lesson)
        {
            return false;
        }

        var state = _states[lesson.Id];
        var step = StepOf(lesson, state);
        if (CurrentCheck is { } check)
        {
            if (check.Spoken || state.Pending is not null || option < 0 || option >= check.Options.Count)
            {
                return false;
            }

            if (option == check.Correct)
            {
                state.Picked = option;
                state.Pending = StepOutcome.Done;
                state.Hint = _locale.Ui("lessonCorrect", ("answer", check.Options[option]), ("help", check.Help));
            }
            else
            {
                state.Attempts++;
                state.Hint = _locale.Ui("lessonRetry", ("help", check.Help));
                Emit(LessonEventKind.Retry, lesson, state, step, null, $"check {state.ChecksDone + 1}, pick {option + 1}");
            }

            _version++;
            return true;
        }

        if (step.Type != LessonStepType.Listen || state.Pending is not null || option < 0 || option >= step.Options.Count)
        {
            return false;
        }

        state.Picked = option;
        if (option == step.Correct)
        {
            state.Pending = StepOutcome.Done;
            state.Hint = null;
        }
        else
        {
            state.Attempts++;
            if (state.Attempts >= step.Attempts)
            {
                state.Pending = StepOutcome.MovedOn;
                state.Hint = $"{step.Translation} ({step.Options[step.Correct]})";
            }
            else
            {
                state.Picked = -1;
                state.Hint = step.Retry ?? _locale.Ui("retry");
            }

            Emit(LessonEventKind.Retry, lesson, state, step, null, $"pick {(option + 1).ToString(CultureInfo.InvariantCulture)}");
        }

        _version++;
        return true;
    }

    /// <summary>
    /// Whether a lesson has, or is about to take, this NPC's conversation: one is engaged at the NPC, or an <c>autoStart</c> lesson is active or available there. The
    /// guide then opens with the lesson and not with a review question of a due phrase or word (the two would both be waiting for the learner's next line).
    /// </summary>
    /// <param name="npc">The NPC's agent id.</param>
    public bool OwnsConversation(string npc)
    {
        ArgumentNullException.ThrowIfNull(npc);
        if (_activeId is not null)
        {
            return _book.Find(_activeId) is { } active && (_engaged || active.AutoStart || string.Equals(_replayId, active.Id, StringComparison.Ordinal))
                && (string.Equals(CurrentNpcOf(active), npc, StringComparison.Ordinal) || Current is { At: { } at } && string.Equals(at, npc, StringComparison.Ordinal)); // or the NPC a do step walks the learner to (S26)
        }

        return Available(npc) is { } next && (next.AutoStart || string.Equals(_replayId, next.Id, StringComparison.Ordinal));
    }

    // ---- What the session tells the runner.

    // The lesson unit ("lesson/step") a line said to this NPC now lands on: the engaged lesson's step that waits on a turn, at that NPC; otherwise null.
    internal string? UnitFor(string npc) =>
        Engaged && Active is { } lesson && Current is { } step && (step.WaitsOnTurn || CurrentCheck is { Spoken: true }) && string.Equals(lesson.NpcOf(step), npc, StringComparison.Ordinal)
            ? $"{lesson.Id}/{step.Id}"
            : null;

    // A real request at a do step must reach the shop and remain available even after an earlier gift.
    internal bool WaitsForItemFrom(string npc) =>
        Engaged && Current is { Type: LessonStepType.Do, Trigger: { Event: WorldEvents.ItemGiven } trigger }
        && string.Equals(trigger.Npc, npc, StringComparison.Ordinal);

    // Snapshot the exercise before submitting a turn. The learner may close the dialogue while speech is processed.
    internal LessonTrade? TradeAt(string npc)
    {
        if (!Engaged || Active is not { } lesson)
        {
            return null;
        }

        var state = _states[lesson.Id];
        var step = lesson.Steps[state.Step];
        if (step.Event == WorldEvents.ItemGiven && step.At == npc)
        {
            var item = step.Detail?.Split(',')[0].Trim();
            return new LessonTrade(item, step.PurchaseCount, state.Pause?.English ?? step.Help ?? step.English, state.Pause is not null);
        }

        if (CurrentNpc != npc || Current is not { WaitsOnTurn: true } graded)
        {
            return null;
        }

        var intent = graded.Phrase is { } phrase ? _session.Phrases.Find(phrase)?.Intent : null;
        if (graded.Slot is { } slot && AnswerReadings.SplitSlot(slot) is { Name: NpcEffect.ItemSlot } expected)
        {
            return new LessonTrade(expected.Value, Intent: intent);
        }

        return graded.Word is { } word && _session.Nouns.ForLemma(word) is not null ? new LessonTrade(word, Intent: intent) : null;
    }

    // Whether the step that waits on a line at this NPC holds the shop (Z10, "holdShop"): her sale or purchase answers are not made or said for the line.
    internal bool ShopHeldAt(string npc) =>
        Engaged && Active is { } lesson && Current is { WaitsOnTurn: true } step && (step.HoldShop || IsDone(lesson.Id)) && string.Equals(lesson.NpcOf(step), npc, StringComparison.Ordinal);

    // The learner asked the lesson's NPC to say her last line again, while the lesson has her conversation (S19's repeats).
    internal void NoteRepeat(string npc)
    {
        if (Engaged && Active is { } lesson && string.Equals(CurrentNpcOf(lesson), npc, StringComparison.Ordinal))
        {
            _states[lesson.Id].RepeatUses++;
        }
    }

    internal void OnTalkOpened(string npc)
    {
        if (Active is { } lesson && string.Equals(CurrentNpcOf(lesson), npc, StringComparison.Ordinal))
        {
            if (!_engaged && (lesson.AutoStart || string.Equals(_replayId, lesson.Id, StringComparison.Ordinal)))
            {
                _replayId = null; // a paused class resumes: the learner asked for it (L01)
                _engaged = true;
                Enter(lesson, _states[lesson.Id]);
            }
            else if (_engaged)
            {
                _replayId = null;
                _session.RefreshLessonSupport();
            }
            else
            {
                MakeOffer(npc); // a paused class is offered again (L01)
            }

            return;
        }

        if (_activeId is null && Available(npc) is { } next && (next.AutoStart || string.Equals(_replayId, next.Id, StringComparison.Ordinal)))
        {
            _ = Start(next.Id); // the introduction, which starts by itself, or a class the learner asked for or to practise again (S26, L01)
            return;
        }

        MakeOffer(npc); // L01: a class open at this teacher is offered in one line, with Sí or No
    }

    internal void OnTalkClosed()
    {
        _offerId = null;
        _offerNpc = null;
        _offerLines.Clear();
        if (_engaged && Active is { AutoStart: false } && Current is not { Type: LessonStepType.Do })
        {
            // Esc pauses a class and frees its NPC (L01): the ordinary conversation is not taken over by a lesson the learner left. A do step is the exception: the panel is closed to
            // walk to the bush or the stall, so the class stays engaged until the world event it waits for; it holds back nothing meanwhile.
            _engaged = false;
            _version++;
        }
    }

    // A turn the session applied. Only a turn at the lesson's NPC, while a repeat or answer step waits, is the lesson's. Returns whether the lesson took the
    // turn (the core understood it): the lesson then speaks for the guide, so her ordinary reply is not shown (S17). A turn the core did not understand, or that
    // the recognizer was unsure of, is not taken: her not-understood line and the help lines stay.
    internal bool OnTurn(GuideTurn turn, string? replay, out bool? accepted)
    {
        // Capture the verdict here. A miss can advance the step, and Help can later
        // change the displayed hint without changing the verdict on this answer.
        accepted = null;
        if (!Engaged || Active is not { } lesson || !string.Equals(turn.Npc, CurrentNpcOf(lesson), StringComparison.Ordinal))
        {
            return false;
        }

        var state = _states[lesson.Id];
        var step = StepOf(lesson, state);
        if (!step.WaitsOnTurn)
        {
            return false;
        }

        state.Turns++;
        if (turn.Communicated && string.Equals(turn.Intent, "dont_know", StringComparison.Ordinal))
        {
            state.DontKnowUses++; // "no sé" said at the turn step, whether it is the step's phrase or a help request (S19)
        }

        var taken = true;
        if (turn.Unsure || turn.Uncertain || !turn.Communicated)
        {
            // An unclear recording needs another take, not the step's language correction.
            var unclear = turn.Unsure || (turn.Uncertain && turn.Input == InputKind.Spoken);
            Miss(lesson, state, step, unclear ? "uncertain recognition" : "not understood", unclear ? _locale.Ui("micFailed") : null);
            taken = false;
            accepted = false;
        }
        else if (IsServiceIntent(turn.Intent) && !MatchesPhrase(turn, step.Phrase!))
        {
            state.Helped = true;
            state.HelpUses++;
            state.Hint = step.Help ?? _locale.Ui("helpDefault");
            Emit(LessonEventKind.Help, lesson, state, step, null, turn.Intent);
            _version++;
        }
        else if (turn.Intent == "deny" && _session.Data.Objectives.Objectives.Any(o => o.IsOrder && o.Lesson == lesson.Id && o.LessonStep == step.Id))
        {
            Finish(lesson, state, StepOutcome.Skipped, "declined");
        }
        else if (turn.Choice)
        {
            Finish(lesson, state, StepOutcome.MovedOn, "picked among the offered choices"); // recognition only: the lesson goes on, the phrase tracking counts it as a choice
        }
        else if (MatchesPhrase(turn, step.Phrase!))
        {
            if (FormMiss(step, turn) is { } miss)
            {
                // The answer is the right phrase with another person's or another tense's verb and no error for the core to flag (no subject pronoun said, no time word): quieres for quiero,
                // or quiero at "¿Qué quieren ustedes?" (S26); comí at "¿Qué vas a comer?" (S27). It is a miss, and the retry names the ending or the form. A wrong person next to a
                // pronoun (yo quieres) or a tense next to a time word (mañana comí) is the core's conj.*: a slip, the step ends.
                accepted = false;
                Miss(lesson, state, step, miss.Reason, miss.Retry);
            }
            else
            {
                accepted = true;
                var other = OtherFuture(step, turn);
                Finish(lesson, state, StepOutcome.Done, other ?? (turn.Errors.Count == 0 ? null : "with a slip"), replay);
                if (other is not null && (step.Tense == TaughtVerbForm.SimpleFuture ? step.FutureNote : step.PresentNote) is { } note && _activeId is not null)
                {
                    // Correct Spanish is never a miss (S27, V16): the future said another right way is credited, and the next step opens with a gentle note naming the form this
                    // lesson practises (an ir-a step's presentNote, a fut step's futureNote).
                    state.Hint = note;
                    _version++;
                }
            }
        }
        else
        {
            accepted = false;
            Miss(lesson, state, step, $"said {turn.Intent}");
        }

        return taken;
    }

    /// <summary>
    /// Whether the lesson will count this turn as a miss for the person or the tense of its verb (S26, S27), without changing anything. The session asks before it credits the phrase
    /// the turn used, so a wrong-person or wrong-tense answer is not credited as a use of the phrase it was not.
    /// </summary>
    /// <param name="turn">The turn the session applied.</param>
    internal bool IsFormMiss(GuideTurn turn)
    {
        if (!Engaged || Active is not { } lesson || !string.Equals(turn.Npc, CurrentNpcOf(lesson), StringComparison.Ordinal))
        {
            return false;
        }

        var step = StepOf(lesson, _states[lesson.Id]);
        return step.WaitsOnTurn
            && turn.Communicated && !turn.Unsure && !turn.Uncertain && !turn.Choice
            && !IsServiceIntent(turn.Intent)
            && MatchesPhrase(turn, step.Phrase!)
            && FormMiss(step, turn) is not null;
    }

    // The reason and the retry line when the answer is the step's phrase with the wrong person or tense of verb, else null. Person first, then tense.
    private (string Reason, string? Retry)? FormMiss(LessonStep step, GuideTurn turn)
    {
        if (step.Person is { } person && WrongPerson(step, turn, person) is { } said)
        {
            return ($"wrong person: said {said}, expected {person}", step.PersonRetry);
        }

        if (step.Tense is { } tense && WrongTense(step, turn) is { } saidTense)
        {
            return ($"wrong tense: said {saidTense}, expected {tense}", step.TenseRetry);
        }

        // Z06b (G3): the spine verb. The finite verb's lemma is the core's reading («voy a buscar» reads ir, «puedo buscar» reads poder).
        if (step.Lemma is { } lemma && WrongLemma(turn, lemma) is { } saidLemma)
        {
            return ($"wrong verb: said {saidLemma}, expected {lemma}", step.LemmaRetry);
        }

        // Z16: the value the phrase is told apart by when the intent does not see it (quince panes and veinte panes are both state_have; caro and barato both describe): a slot value
        // the reading has («qty=15»), or a word it has not (the lemma barato).
        if (step.Slot is { } slotSpec && AnswerReadings.WrongSlot(turn.Slots, slotSpec) is { } saidSlot)
        {
            return ($"wrong value: said {saidSlot}, expected {slotSpec}", step.ValueRetry);
        }

        if (step.Word is { } wantedWord && AnswerReadings.WrongWord(turn.Words, wantedWord) is { } saidWord)
        {
            return ($"wrong word: {saidWord}", step.ValueRetry);
        }

        // Z02c: the line with the other negation than the phrase («tengo agua» for «no tengo agua»). The phrase's own reading at the step's prompt is the reference.
        if (step.Phrase is { } phrase && !NegationAgrees(turn, phrase, step.Prompt ?? turn.Prompt))
        {
            return ($"negation: said {(turn.Negated ? "negated" : "affirmative")}", step.NegationRetry);
        }

        return null;
    }

    /// <summary>
    /// Whether the line has the negation the phrase expects (Z02c): the same <see cref="GuideTurn.Negated"/>, and, when the phrase has a clause list, the same
    /// <see cref="GuideTurn.ClauseNegation"/>. A phrase with no expectation (its intent is <c>confirm</c>, <c>deny</c> or <c>dont_know</c>, an answer particle, or its
    /// own reading does not communicate at the prompt) is not compared, so it agrees with any line.
    /// </summary>
    /// <param name="turn">The line as the core read it.</param>
    /// <param name="phraseId">The phrase the line is credited as.</param>
    /// <param name="promptId">The prompt the phrase is read at.</param>
    internal bool NegationAgrees(GuideTurn turn, string phraseId, string promptId)
    {
        if (NegationOf(phraseId, promptId) is not { } expected)
        {
            return true;
        }

        return expected.Agrees(turn.Negated, turn.ClauseNegation);
    }

    // The negation the phrase's Spanish has at the prompt, read once and kept (Z02c): the typed reading of the phrase's own text, with its player's name filled as the
    // sheet holds it. Null when the phrase has no row, its intent is one of the answer particles or carries no negation to compare, or its reading does not communicate.
    private PhraseNegation? NegationOf(string phraseId, string promptId)
    {
        var key = (phraseId, promptId);
        if (_negations.TryGetValue(key, out var known))
        {
            return known;
        }

        PhraseNegation? expected = null;
        if (_session.Phrases.Find(phraseId) is { Intent: { } intent } row
            && _session.Bundle.Prompts.TryGetValue(promptId, out var prompt))
        {
            expected = PhraseNegation.Of(intent, _reader.Analyze(row.Spanish, prompt).Verdict);
        }

        _negations[key] = expected;
        return expected;
    }


    // "Ayuda" and "no sé" ask for help and are never an attempt, except in the step that teaches the phrase itself (S17: "No sé" is a lesson phrase).
    private static bool IsServiceIntent(string intent) =>
        string.Equals(intent, "ask_help", StringComparison.Ordinal) || string.Equals(intent, "dont_know", StringComparison.Ordinal);

    // A world event the session logged: a do step waits for it.
    internal void OnEvent(GameEvent gameEvent)
    {
        if (!Engaged || Active is not { } lesson || gameEvent is not WorldEvent world)
        {
            return;
        }

        var state = _states[lesson.Id];
        var step = StepOf(lesson, state);
        // The step's trigger (C06): its event, and the NPC (S26: the walk from the mayor to the stall ignores another NPC's panel) and the exact detail
        // when it names them.
        if (step.Type != LessonStepType.Do || step.Trigger is not { } trigger || (!trigger.Matches(world) && !(step.AlsoOn?.Any(also => also.Matches(world)) ?? false)))
        {
            return;
        }

        Finish(lesson, state, StepOutcome.Done, world.Detail);
    }

    // Counts a lesson as completed in a play session it was not played in (V12c, --skip-to-session, a test aid): its state is a completed lesson's, every step recorded
    // as skipped (the learner took none of them), done, completed in that session. Nothing else moves: no turn, no phrase use, no lesson event (a lesson's completion
    // changes no phrase record by itself; its turns do).
    internal void CountAsCompleted(string lessonId, int session)
    {
        if (_book.Find(lessonId) is not { } lesson)
        {
            throw new ArgumentException($"There is no lesson '{lessonId}'.", nameof(lessonId));
        }

        if (string.Equals(_activeId, lesson.Id, StringComparison.Ordinal) || string.Equals(_replayId, lesson.Id, StringComparison.Ordinal))
        {
            throw new InvalidOperationException($"The lesson '{lesson.Id}' is under way or asked for again; it cannot be counted as completed.");
        }

        var state = _states[lesson.Id];
        state.Status = LessonStatus.Completed;
        state.Done = true;
        state.CompletedSession = session;
        state.Step = lesson.Steps.Count - 1; // where a completed lesson stands
        state.Outcomes.Clear();
        state.Outcomes.AddRange(lesson.Steps.Select(static step => (step.Id, StepOutcome.Skipped)));
        state.Attempts = 0;
        state.Helped = false;
        state.Picked = -1;
        state.Pending = null;
        state.Hint = null;
        state.Asked = null;
        _version++;
    }

    // SessionSkip has prepared a new world. Let the normal opening enter the chosen step at its own teacher.
    internal void QueueTestStep(LessonDefinition lesson, int index)
    {
        var state = _states[lesson.Id];
        state.Status = LessonStatus.InProgress;
        state.Step = index;
        state.Outcomes.AddRange(lesson.Steps.Take(index).Select(static step => (step.Id, StepOutcome.Skipped)));
        _testLessonId = _activeId = _replayId = lesson.Id;
        _version++;
    }

    // ---- The save (S10).

    internal LessonsSave Capture() => new(
        _book.Lessons.Select(lesson =>
        {
            var state = _states[lesson.Id];
            return new LessonProgressSave(
                lesson.Id,
                state.Status,
                state.Step,
                state.Outcomes.Select(static o => new StepOutcomeSave(o.StepId, o.Outcome)).ToArray(),
                state.Attempts,
                state.Helped,
                state.Turns,
                state.HelpUses,
                state.DontKnowUses,
                state.RepeatUses,
                state.CompletedSession,
                state.Done || state.Status == LessonStatus.Completed,
                state.ChecksDone);
        }).ToArray(),
        _activeId,
        _replayId);

    internal void Restore(LessonsSave save)
    {
        var active = 0;
        foreach (var progress in save.Lessons)
        {
            if (_book.Find(progress.Id) is not { } lesson || !_states.TryGetValue(progress.Id, out var state))
            {
                throw new ArgumentException($"The lesson '{progress.Id}' is not one of the game's.", nameof(save));
            }

            if (progress.Step < 0 || progress.Step >= lesson.Steps.Count || progress.Outcomes.Count > lesson.Steps.Count)
            {
                throw new ArgumentException($"The lesson '{progress.Id}' is saved at a step it does not have.", nameof(save));
            }

            state.Status = progress.Status;
            state.Step = progress.Step;
            // A story may have gained a model between visits. Resume after the last exercise already answered.
            if (progress.Status == LessonStatus.InProgress && progress.Step > 0 && progress.Outcomes.Count == progress.Step
                && lesson.Steps[progress.Step - 1].Id != progress.Outcomes[^1].StepId)
            {
                var previous = lesson.Steps.ToList().FindIndex(s => s.Id == progress.Outcomes[^1].StepId);
                if (previous >= 0 && previous + 1 < lesson.Steps.Count)
                {
                    state.Step = previous + 1;
                }
            }

            if (progress.ChecksDone < 0 || progress.ChecksDone > lesson.Steps[state.Step].Checks.Count)
            {
                throw new ArgumentException($"Invalid recap progress for '{lesson.Id}'.", nameof(save));
            }

            state.ChecksDone = progress.Status == LessonStatus.InProgress ? progress.ChecksDone : 0;
            state.Attempts = progress.Attempts;
            state.Helped = progress.Helped;
            state.Turns = progress.Turns;
            state.HelpUses = progress.HelpUses;
            state.DontKnowUses = progress.DontKnowUses;
            state.RepeatUses = progress.RepeatUses;
            state.CompletedSession = progress.CompletedSession;
            state.Done = progress.EverCompleted ?? progress.Status == LessonStatus.Completed; // a save before S26 has no flag: a completed lesson was done
            state.Picked = -1;
            state.Pending = null;
            state.Hint = null;
            state.Asked = null;
            state.Pause = null;
            state.Outcomes.Clear();
            state.Outcomes.AddRange(progress.Outcomes.Select(static o => (o.StepId, o.Outcome)));
            active += progress.Status == LessonStatus.InProgress ? 1 : 0;
        }

        if (save.Active is { } id && (_book.Find(id) is null || StatusOf(id) != LessonStatus.InProgress || active != 1))
        {
            throw new ArgumentException($"The active lesson '{id}' is not an unfinished lesson of the game's.", nameof(save));
        }

        // A pending request for a previously open class may now have a new prerequisite.
        // Drop only the request. An active class still resumes where the learner left it.
        if (save.Active is null && save.Replay is { } requested && !IsDone(requested)
            && _book.Find(requested) is { } queued && !IsUnlocked(queued) && _session.HasMet(queued.Npc))
        {
            save = save with { Replay = null };
        }

        if (save.Replay is { } replay && (_book.Find(replay) is null || (save.Active is not null && !string.Equals(save.Active, replay, StringComparison.Ordinal)) || (!IsDone(replay) && !string.Equals(save.Active, replay, StringComparison.Ordinal) && !IsUnlocked(_book.Find(replay)!))))
        {
            throw new ArgumentException($"The lesson '{replay}' is asked for, but it is not a lesson of the game's that can be taken, or another lesson is active.", nameof(save));
        }

        _activeId = save.Active;
        _replayId = save.Replay;
        // A walk to another speaker stays engaged when the panel closes. It must
        // also hear the destination's talk_opened event after a load.
        _engaged = Current is { Type: LessonStepType.Do, Event: WorldEvents.TalkOpened };
        _version++;
    }

    // ---- Steps.

    // A repeat request can also introduce a listening question. The turn supplies its text and
    // slow audio once. Skipping the request or resuming the lesson still plays the lesson cue.
    internal bool ReplayingListenLine { get; private set; }

    // A step begins: its state is fresh, its sounds are queued and the support state follows. `advanced` is true when the learner reached the step from the one before it (not a lesson
    // starting or taken up again after a pause or a load).
    private void Enter(LessonDefinition lesson, State state, bool advanced = false, string? replay = null, bool starting = false)
    {
        ReplayingListenLine = false;
        var step = lesson.Steps[state.Step];
        state.Asked = null;
        state.Pause = null;
        if (step.Meeting is { } meeting)
        {
            // Choose once for both greetings. On resume the current step already records
            // which greeting was chosen, even after a save or closing the first conversation.
            if (!starting && !advanced)
            {
                state.FirstMeeting = meeting == "first";
            }
            else if (starting || lesson.Steps[state.Step - 1].Meeting is null)
            {
                state.FirstMeeting = _session.FirstTalkWith(lesson.NpcOf(step));
            }

            if (state.FirstMeeting != (meeting == "first"))
            {
                Finish(lesson, state, StepOutcome.Skipped, state.FirstMeeting ? "first talk" : "met before");
                return;
            }
        }

        if (step.Type == LessonStepType.Review)
        {
            // A review step asks the first of its candidates that is due (X06, R07), and is skipped when none is: nothing not yet met, and nothing still inside its spacing gap.
            // A fresh QA world has no phrase history. Show a real candidate without seeding learner credit.
            var review = ChooseReview(step) ?? (_testLessonId == lesson.Id ? step.Candidates?.FirstOrDefault() : null);
            if (review is not { } chosen)
            {
                _session.Deck.Note(_locale.Ui("reviewNothingDue")); // the learner is told it ran (V23a)
                Finish(lesson, state, StepOutcome.Skipped, "nothing due");
                return;
            }

            step = state.Asked = step with { Phrase = chosen.Phrase, Prompt = chosen.Prompt, Line = chosen.Line, Translation = chosen.Translation };
        }

        // Rehearse every exchange, even for a job already delivered. Only travel between
        // speakers needs to happen again. Do not wait for another gift, purchase or errand.
        if (state.Done && step.Type == LessonStepType.Do
            && (step.Event != WorldEvents.TalkOpened || (step.At is { } target && _session.TalkOpenOn(target))))
        {
            Finish(lesson, state, StepOutcome.Skipped, "practice");
            return;
        }

        if (!state.Done && advanced && step.Type is LessonStepType.Answer or LessonStepType.Repeat && _session.OrderOfStepKnown(lesson.Id, step.Id))
        {
            // Z08: the step is where its order is told and asked for (the objective's lessonStep), and the player took the order from its NPC's own offer before this class was open, or has
            // done it: the NPC does not ask for it again. Skipped, not done: the learner said nothing.
            Finish(lesson, state, StepOutcome.Skipped, "order known");
            return;
        }

        if (step is { Type: LessonStepType.Do, Trigger: { Event: WorldEvents.OrderDelivered, Detail: { } order } } && _session.OrderDelivered(order))
        {
            // The goods of an order were brought before the step asked for them (V11): walking up with them is enough (D-game-8), so the step has nothing to wait for.
            Finish(lesson, state, StepOutcome.Done, "delivered before");
            return;
        }

        // Goods already handed over should never send the learner back to collect them.
        if (step.Event is WorldEvents.BeaconReached or WorldEvents.ItemPickedUp && state.Step + 1 < lesson.Steps.Count
            && lesson.Steps[state.Step + 1].Trigger is { Event: WorldEvents.OrderDelivered, Detail: { } delivery }
            && (_session.OrderDelivered(delivery) || _session.CanDeliver(delivery)))
        {
            Finish(lesson, state, StepOutcome.Done, "held before");
            return;
        }

        if (step is { Type: LessonStepType.Do, Trigger: { Event: WorldEvents.BottleFilled or WorldEvents.ItemCrafted, Detail: { } made } }
            && _session.HoldsPickup(made, 1))
        {
            Finish(lesson, state, StepOutcome.Done, "held before");
            return;
        }

        if (step is { Type: LessonStepType.Do, Trigger: { Event: WorldEvents.ItemPickedUp, Detail: { } picked } } && _session.HoldsPickup(picked, PickupsNeeded(lesson, state.Step, picked)))
        {
            // The bag holds what the step waits to see picked up (V23a): gathered before the lesson asked for it, so the step has nothing to wait for.
            Finish(lesson, state, StepOutcome.Done, "held before");
            return;
        }

        state.Attempts = 0;
        state.Helped = false;
        state.Picked = -1;
        state.Hint = null;
        state.Pending = step.Type is LessonStepType.Explain or LessonStepType.Model || (step.Type == LessonStepType.Recap && CurrentCheck is null) ? StepOutcome.Done : null;
        if (advanced && _session.TalkOpenOn(lesson.NpcOf(step))
            && _locale.Find(LessonBook.StepId(lesson.Id, step.Id, "pause")) is { } pause)
        {
            // Do not play the next question, point the player anywhere or enable its answers until they continue.
            state.Pause = new LessonStep(step.Id, LessonStepType.Explain, pause, null, null, null, null, null,
                null, [], -1, null, [], 1, Npc: step.Npc);
            state.Pending = StepOutcome.Done;
            _version++;
            _session.RefreshLessonSupport();
            return;
        }

        Emit(LessonEventKind.StepStarted, lesson, state, step, null, step.Phrase ?? step.Line?.LineId ?? step.Event);
        if (step.Line is { } line)
        {
            ReplayingListenLine = step.Type == LessonStepType.Listen && line.Text == replay && _session.TalkOpenOn(lesson.NpcOf(step));
            if (!ReplayingListenLine)
            {
                _session.Support.Enqueue(new AudioCue(line.Speaker, line.Text, line.LineId, "lesson"));
            }

            _session.NoteNpcLine(lesson.NpcOf(step), line.Text); // what "Otra vez, por favor" repeats (S17)
        }

        if (step.Point is { } noun)
        {
            _session.LessonPointAt(lesson.NpcOf(step), noun); // a do step may send the beacon to what the learner is to pick up (S17)
        }
        else if (step.PointPlace is { } place)
        {
            _session.LessonPointAtPlace(lesson.NpcOf(step), place, step.PointWhile); // or to a place of the scene, whose arrival (beacon_reached) the step may wait for (village-plan V02)
        }

        _version++;
        _session.RefreshLessonSupport();
    }

    // How many of a noun a pickup step is for: the goods of the order the next step waits to see delivered, when they hold the noun's item (the five wood of the baker's
    // oven, V23a); otherwise one, the pickup itself.
    private int PickupsNeeded(LessonDefinition lesson, int index, string lemma)
    {
        if (index + 1 < lesson.Steps.Count && lesson.Steps[index + 1] is { Type: LessonStepType.Do, Trigger: { Event: WorldEvents.OrderDelivered, Detail: { } order } }
            && _session.Data.Objectives.Objectives.FirstOrDefault(o => string.Equals(o.Id, order, StringComparison.Ordinal)) is { } spec && _session.Nouns.ForLemma(lemma) is { } noun)
        {
            return spec.Goods.Where(g => noun.Items.Contains(g.Item)).Select(static g => g.Count).DefaultIfEmpty(1).Max();
        }

        return 1;
    }

    // The step in progress: for a review step, the step as resolved to the candidate asked (X06).
    private static LessonStep StepOf(LessonDefinition lesson, State state) => state.Pause ?? state.Asked ?? lesson.Steps[state.Step];

    // The candidate of a review step that is due now (the stored time, the spacing gaps of D-game-6): the most overdue of those due, the step's order of preference
    // breaking a tie. Null when none is due: the phrase was never credited, its help is gone, or its gap has not passed.
    private ReviewCandidate? ChooseReview(LessonStep step)
    {
        var due = _session.PhraseProgress.DuePhrases(_session.StoredTime.UnixSeconds, _session.Credit);
        ReviewCandidate? best = null;
        var bestOverdue = long.MinValue;
        foreach (var candidate in step.Candidates ?? [])
        {
            var found = due.FirstOrDefault(d => string.Equals(d.PhraseId, candidate.Phrase, StringComparison.Ordinal));
            if (found is not null && found.OverdueSeconds > bestOverdue)
            {
                best = candidate;
                bestOverdue = found.OverdueSeconds;
            }
        }

        return best;
    }

    private void Finish(LessonDefinition lesson, State state, StepOutcome outcome, string? detail, string? replay = null)
    {
        var step = StepOf(lesson, state);
        state.ChecksDone = 0;
        state.Outcomes.Add((step.Id, outcome));
        Emit(LessonEventKind.StepDone, lesson, state, step, outcome, detail);
        // Skip the confirmation when the learner skipped the request and received no goods.
        if (step.Event == WorldEvents.ItemGiven && outcome == StepOutcome.Skipped && state.Step + 1 < lesson.Steps.Count
            && lesson.Steps[state.Step + 1].Type == LessonStepType.Model)
        {
            var confirmation = lesson.Steps[++state.Step];
            state.Outcomes.Add((confirmation.Id, StepOutcome.Skipped));
            Emit(LessonEventKind.StepDone, lesson, state, confirmation, StepOutcome.Skipped, "purchase skipped");
        }

        // A skipped or declined job cannot leave its delivery or purchase waiting forever.
        if (!state.Done && !_session.OrderOfStepKnown(lesson.Id, step.Id)
            && _session.Data.Objectives.Objectives.Any(o => o.IsOrder && o.Lesson == lesson.Id && o.LessonStep == step.Id))
        {
            while (state.Step + 1 < lesson.Steps.Count && lesson.Steps[state.Step + 1].Type != LessonStepType.Recap)
            {
                state.Step++;
                var omitted = lesson.Steps[state.Step];
                state.Outcomes.Add((omitted.Id, StepOutcome.Skipped));
                Emit(LessonEventKind.StepDone, lesson, state, omitted, StepOutcome.Skipped, "job not taken");
            }
        }

        if (step.Type == LessonStepType.Review && outcome == StepOutcome.Done)
        {
            _session.NoteReviewed(step.Phrase!, "lesson"); // the summary log counts the phrases reviewed (X06)
        }

        state.Asked = null;
        if (state.Step + 1 < lesson.Steps.Count)
        {
            state.Step++;
            Enter(lesson, state, advanced: true, replay: replay);
            return;
        }

        state.Status = LessonStatus.Completed;
        state.Done = true;
        state.CompletedSession = _session.Day;
        _replayId = null;
        _activeId = null;
        _engaged = false;
        var done = state.Outcomes.Count(static o => o.Outcome == StepOutcome.Done);
        var skipped = state.Outcomes.Count(static o => o.Outcome == StepOutcome.Skipped);
        var moved = state.Outcomes.Count(static o => o.Outcome == StepOutcome.MovedOn);
        Emit(LessonEventKind.LessonCompleted, lesson, null, null, null, string.Create(CultureInfo.InvariantCulture, $"done {done}, skipped {skipped}, moved on {moved}"));
        _version++;
        _session.RefreshLessonSupport();
    }

    // The person and number (1sg...) of the first finite verb that is not the expected one, else null (Z07c). Every finite verb of the line must have the step's person: the
    // step knows its line is all one person, so «quieres comprar pan, pero no tengo monedas» is a miss at a 1sg step whether or not the core flags it (core M105 did; M107 does not).
    // Not judged: a line with no finite verb; a verb in a clause the player ended with «?» while another verb stands outside one (the game reads it from the raw line, so a spoken
    // line has none; a line that is only a question is judged whole: «¿cómo te llamas?» is not the answer); a line the core owns (see CoreOwnsPerson); and, when the step's own
    // phrase has a verb of another person, the old rule, one verb of the wanted person is enough.
    internal string? WrongPerson(LessonStep step, GuideTurn turn, string wanted)
    {
        if (turn.Words is not { } words || CoreOwnsPerson(turn, words, wanted))
        {
            return null;
        }

        var all = FiniteVerbs(words);
        var asserted = all.Where(static w => !w.InQuestion).ToList();
        var verbs = (asserted.Count > 0 ? asserted : all).Select(PersonOf).ToList();
        if (verbs.Count == 0)
        {
            return null;
        }

        if (PhrasePersons(step, turn).Any(person => !string.Equals(person, wanted, StringComparison.Ordinal)))
        {
            return verbs.Contains(wanted, StringComparer.Ordinal) ? null : verbs[0];
        }

        return verbs.FirstOrDefault(person => !string.Equals(person, wanted, StringComparison.Ordinal));
    }

    private static string PersonOf(GuideWord word) => word.Person is { Length: > 0 } person && word.Number is { Length: > 0 } number ? person[0] + (number[0] is 'p' or 'P' ? "pl" : "sg") : string.Empty;

    // Whether the core's own error stands for the line's person: any conj.* other than conj.person (a tense next to a time word), or a conj.person that is not core M105's. M105's
    // was a second-person verb after no subject pronoun (past at most adverbs) beside a first-person clause, so at a 1sg step such an error is the step's to judge (M107 removes the
    // error, the outcome stays). Another conj.person (yo quieres, él trabajo, te llama, Luz y Mar comió, me gusta las manzanas) stays the core's slip.
    private static bool CoreOwnsPerson(GuideTurn turn, IReadOnlyList<GuideWord> words, string wanted)
    {
        if (turn.Errors.Any(static e => e.Tag.StartsWith("conj.", StringComparison.Ordinal) && e.Tag != "conj.person"))
        {
            return true;
        }

        foreach (var error in turn.Errors.Where(static e => e.Tag == "conj.person"))
        {
            var at = words.ToList().FindIndex(w => w.Span == error.Span);
            if (at < 0 || !string.Equals(wanted, "1sg", StringComparison.Ordinal) || PersonOf(words[at]) is not "2sg" || !string.Equals(words[at].Pos, "verb", StringComparison.Ordinal))
            {
                return true;
            }

            var before = at - 1;
            while (before >= 0 && string.Equals(words[before].Pos, "adv", StringComparison.Ordinal))
            {
                before--;
            }

            if (before >= 0 && string.Equals(words[before].Pos, "pron", StringComparison.Ordinal))
            {
                return true; // a pronoun subject the core flags (yo quieres): its slip, not the step's retry
            }
        }

        return false;
    }

    // The persons the verbs of the step's own phrase (and its variants) have, read once and kept; empty when the step has no phrase row.
    private HashSet<string> PhrasePersons(LessonStep step, GuideTurn turn)
    {
        var promptId = step.Prompt ?? turn.Prompt;
        var key = (step.Phrase ?? string.Empty, promptId);
        if (_phrasePersons.TryGetValue(key, out var known))
        {
            return known;
        }

        var persons = new HashSet<string>(StringComparer.Ordinal);
        if (step.Phrase is { } phraseId && _session.Phrases.Find(phraseId) is { } row && _session.Bundle.Prompts.TryGetValue(promptId, out var prompt))
        {
            foreach (var text in row.Texts)
            {
                if (_reader.Analyze(text, prompt).Words is { } resolved)
                {
                    var words = GuideWord.From(resolved);
                    persons.UnionWith(FiniteVerbs(words).Where(static w => !w.InQuestion).Select(PersonOf));
                }
            }
        }

        _phrasePersons[key] = persons;
        return persons;
    }

    private readonly Dictionary<(string Phrase, string Prompt), HashSet<string>> _phrasePersons = new();

    // The lemma of the answer's finite verb when it is not the expected one and the core found no error to flag, else null (AnswerReadings, shared with the checks' grader).
    private string? WrongLemma(GuideTurn turn, string wanted) => AnswerReadings.WrongLemma(turn.Errors, turn.Words, wanted, _session.Data.Words.NearFuture.Mark);

    // The finite verbs of an answer: those with a person and a number that are not infinitives. A verb inside a time word is not the answer's (V16: the viene of la
    // semana que viene, game/words.json's nearFuture.timeWords).
    private List<GuideWord> FiniteVerbs(IReadOnlyList<GuideWord> words) => AnswerReadings.FiniteVerbs(words, TimeWordsOf(words));

    // Which words of an answer belong to a future-time word (S27, V16): mañana, luego, la semana que viene (a time word of several words is matched as a whole).
    private bool[] TimeWordsOf(IReadOnlyList<GuideWord> words) => _session.Data.Words.NearFuture.Mark(words.Select(static w => w.Text).ToList());

    // The future said right in another form than the step's (S27, V16: "correct Spanish is never a miss"), with no conj.* error from the core: at an ir-a step a plan in the
    // present with a future-time word (mañana voy al río) or the simple future (compraré pan); at a fut step the near future (voy a comprar pan) or a plan in the present
    // with a time word (mañana compro pan). It is credited, and the next step opens with the step's note. The outcome's detail for the log, or null when the answer has the
    // step's own form or is none of these.
    private string? OtherFuture(LessonStep step, GuideTurn turn)
    {
        if (step.Tense is not (TaughtVerbForm.NearFuture or TaughtVerbForm.SimpleFuture) || turn.Errors.Any(static e => e.Tag.StartsWith("conj.", StringComparison.Ordinal))
            || turn.Words is not { } words)
        {
            return null;
        }

        var finite = FiniteVerbs(words);
        var near = HasNearFuture(words, finite);
        var simple = HasSimpleFuture(finite);
        if (step.Tense == TaughtVerbForm.NearFuture ? near : simple)
        {
            return null; // the step's own form
        }

        return near ? "near future for a plan, credited"
            : simple ? "simple future for a plan, credited"
            : PresentForPlan(words, finite) ? "present for a plan, credited"
            : null;
    }

    // A plan said in the present with a future-time word (S27): "mañana voy al río", "mañana como pan", "la semana que viene compro pan". It is correct Spanish.
    private bool PresentForPlan(IReadOnlyList<GuideWord> words, List<GuideWord> finite) =>
        TimeWordsOf(words).Any(static time => time) && finite.Any(static w => string.Equals(w.Tense, "pres", StringComparison.OrdinalIgnoreCase))
        && !finite.Any(static w => string.Equals(w.Tense, "pret", StringComparison.OrdinalIgnoreCase) || string.Equals(w.Tense, "impf", StringComparison.OrdinalIgnoreCase));

    // The simple future (V16): a finite verb the core reads in the future (compraré, iré, hará: the lexicon's tense fut).
    private static bool HasSimpleFuture(List<GuideWord> finite) =>
        finite.Any(static w => string.Equals(w.Tense, TaughtVerbForm.SimpleFuture, StringComparison.OrdinalIgnoreCase));

    private bool HasNearFuture(IReadOnlyList<GuideWord> words, List<GuideWord> finite)
    {
        for (var i = 0; i + 2 < words.Count; i++)
        {
            if (IsNearFutureAt(words, finite, i))
            {
                return true;
            }
        }

        return false;
    }

    // The near future at a word: a finite form of its verb (ir) in the present, then its joiner (a), then an infinitive (game/words.json, C05). The core may read vamos as an
    // imperative with no tense (S27), which counts; ir in a past (iba a comprar, fui a comprar) is not the near future (V16).
    private bool IsNearFutureAt(IReadOnlyList<GuideWord> words, List<GuideWord> finite, int i)
    {
        var nearFuture = _session.Data.Words.NearFuture;
        return string.Equals(words[i].Lemma, nearFuture.Verb, StringComparison.Ordinal) && finite.Contains(words[i])
            && (words[i].Tense is null || string.Equals(words[i].Tense, "pres", StringComparison.OrdinalIgnoreCase))
            && string.Equals(words[i + 1].Text, nearFuture.Joiner, StringComparison.Ordinal)
            && string.Equals(words[i + 2].Pos, "verb", StringComparison.Ordinal) && (words[i + 2].Mood is "inf" or "infinitive" || words[i + 2].Person is not { Length: > 0 });
    }

    // The tense (S27) of the answer's verb when it is not the step's and the core found no error to flag, else null: the tense said (pres, pret, ...) or "none". The near
    // future (ir-a) is a finite form of ir, then "a", then an infinitive; the simple future (fut, V16) is the core's reading of the verb. A line with no finite verb is not
    // judged. When the line has several verbs, one with the expected tense is enough. Another right way of saying the future at a future step is no miss (OtherFuture).
    private string? WrongTense(LessonStep step, GuideTurn turn)
    {
        if (turn.Errors.Any(static e => e.Tag.StartsWith("conj.", StringComparison.Ordinal)) || turn.Words is not { } words || step.Tense is not { } wanted)
        {
            return null;
        }

        var finite = FiniteVerbs(words);
        if (finite.Count == 0)
        {
            return null;
        }

        var right = string.Equals(wanted, TaughtVerbForm.NearFuture, StringComparison.Ordinal)
            ? HasNearFuture(words, finite)
            : finite.Any(w => string.Equals(w.Tense, wanted, StringComparison.OrdinalIgnoreCase));
        return right || OtherFuture(step, turn) is not null ? null : finite[0].Tense ?? "none"; // right Spanish for the future said another way: credited, with a note (see OnTurn)
    }

    // An attempt that did not work: try again, or after the step's attempts move on (fail-forward).
    private void Miss(LessonDefinition lesson, State state, LessonStep step, string reason, string? retry = null)
    {
        state.Attempts++;
        if (state.Attempts >= step.Attempts)
        {
            Finish(lesson, state, StepOutcome.MovedOn, reason);
            return;
        }

        state.Hint = retry ?? step.Retry ?? _locale.Ui("retry");
        Emit(LessonEventKind.Retry, lesson, state, step, null, reason);
        _version++;
    }

    // Whether the core understood the line as the step's phrase: the intent of its row. Phrases that share an intent (Sí and Sí, por favor) are one answer to
    // the core, and the step's own phrase is the one the tracking credits (GuideSession.PhraseOf).
    private bool MatchesPhrase(GuideTurn turn, string phraseId) =>
        _session.Phrases.Find(phraseId) is { Intent: { } intent } && string.Equals(intent, turn.Intent, StringComparison.Ordinal);

    private IReadOnlyList<string> RecapLines(LessonDefinition lesson, LessonStep step)
    {
        var ids = step.Phrases.Count > 0 ? step.Phrases : lesson.TaughtPhrases;
        var lines = new List<string>();
        foreach (var id in ids)
        {
            if (_session.Phrases.Find(id) is { } row)
            {
                lines.Add($"{row.Spanish} = {row.English}");
            }
        }

        return lines;
    }

    private void Emit(LessonEventKind kind, LessonDefinition lesson, State? state, LessonStep? step, StepOutcome? outcome, string? detail) =>
        _session.LogEvent(new LessonEvent(
            _session.CurrentTick,
            _session.StoredTime.UnixSeconds,
            kind,
            lesson.Id,
            state is null ? 0 : state.Step + 1,
            step?.Id ?? string.Empty,
            step is null ? string.Empty : LessonStepTypes.Of(step.Type),
            outcome,
            detail));
}
