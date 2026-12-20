using Vocaterra.Game.Core.Diary;
using Vocaterra.Game.Core.Event;
using Vocaterra.Game.Core.Language.Checks;
using Vocaterra.Game.Core.Language.Learner;
using Vocaterra.Game.Core.Language.Lessons;
using Vocaterra.Game.Core.Language.Phrases;
using Vocaterra.Game.Core.Language.Speech;
using Vocaterra.Game.Core.Language.Words;
using Vocaterra.Game.Core.Npc;
using Vocaterra.Nlp.Core.Audio;

namespace Vocaterra.Game.Core.Session;

public abstract partial class GuideSession
{
    /// <summary>
    /// The player types a line to the NPC the panel is open on (the guide by default). Evaluates it, moves the conversation on, applies what its
    /// host events mean in the world, and, if the guide points at something, puts the arrow out (replacing any earlier one). Call it between
    /// ticks, never while the worker is running.
    /// </summary>
    /// <param name="line">The typed line.</param>
    /// <param name="cursor">The cell under the mouse pointer or the crosshair, for "¿qué es esto?" (ignored while a <see cref="Review"/> is open: the pointed cell counts).</param>
    public GuideTurn Say(string line, GuideCell? cursor = null)
    {
        ArgumentNullException.ThrowIfNull(line);
        if (Lessons.SpokenCheck is { } check)
        {
            var answer = check.Grade(CurrentNpc, StateDigest(), line, InputKind.Typed);
            _ = ApplyCheckAnswer(check, answer, StoredTime.UnixSeconds);
            return answer;
        }

        var review = Review;
        var phraseReview = PhraseReview;
        var support = Support.Snapshot();
        var scene = review is null
            ? new GuideScene(Viewpoint, cursor, Pointer is not null, Inventory: LiveInventory, PromptOverride: phraseReview?.Prompt ?? LessonPrompt, Credited: Lessons.CreditedPhrases, OrderHeld: OrderHeldAt(CurrentNpc), ClosedGifts: ClosedGifts, Grant: TeachingNpc is null ? null : PlanGrant(), Offer: BakeOfferOf(CurrentNpc, asked: true), WeatherKey: WeatherKey, Land: PlotFactsFor(CurrentNpc), LessonHolds: Lessons.ShopHeldAt(CurrentNpc), Trade: HandOverOpen ? null : Lessons.TradeAt(CurrentNpc))
            : new GuideScene(Viewpoint, review.Target, Pointer is not null, Review: true, Inventory: LiveInventory, WeatherKey: WeatherKey);
        var turn = _npcs.Say(CurrentNpc, line, scene, StoredTime, StateDigest());
        if (review is not null && turn.Communicated)
        {
            EndReview(); // understood: the question is answered (a line the guide did not understand leaves it open for another try)
        }
        else if (phraseReview is not null && turn.Communicated && !IsHelpRequest(turn) && ReferenceEquals(phraseReview, PhraseReview))
        {
            PhraseReview = null; // answered (a request for help leaves the review open: the card goes up and the next line is the answer)
        }

        if (turn.Pointer is { Blocks: > 0 } pointer)
        {
            Pointer = new PointerMarker(pointer.Place, pointer.Target, Point: pointer.Point);
        }

        turn = AsClassAnswer(turn);
        LastWordTurn = Words.RecordTurn(turn, turn.CreditKind, Credit, StoredTime.UnixSeconds);
        RecordTurnLine(turn, StoredTime.UnixSeconds); // the learner's history (S19): the synchronous path records its lines like the worker's
        return AfterTurn(turn, Tick, StoredTime.UnixSeconds, phraseReview, support);
    }

    /// <summary>
    /// Starts the turn worker: a dedicated thread that loads the bundle's pipeline and the speech models (the loading screen shows until
    /// <see cref="TurnWorker.IsReady"/>) and then evaluates the submitted turns. From here on use the <c>Submit</c> methods and
    /// <see cref="Collect"/>, not <see cref="Say"/>.
    /// </summary>
    /// <param name="clockMilliseconds">A clock for the timings only (the front-end's); <see langword="null"/> gives zeros.</param>
    /// <param name="loadSpeech">Whether to load Vosk (false: typed turns only, nothing is read from the models folder).</param>
    /// <param name="defaultModelsFolder">The game's own models folder, read when <c>VOCATERRA_MODELS_DIR</c> names none (G03), or <see langword="null"/> to read the variable only.</param>
    public TurnWorker StartWorker(Func<double>? clockMilliseconds = null, bool loadSpeech = true, string? defaultModelsFolder = null)
    {
        if (_worker is not null)
        {
            throw new InvalidOperationException("The turn worker is already started.");
        }

        _worker = new TurnWorker(_npcs, Bundle, clockMilliseconds, loadSpeech, WorldSeed, defaultModelsFolder, phrases: Phrases);
        _worker.Start();
        return _worker;
    }

    /// <summary>Stops the worker (after the turn it is on) and waits for its thread; the recognizer is disposed on that thread.</summary>
    public void StopWorker()
    {
        _worker?.Dispose();
        _worker = null;
    }

    /// <summary>Stops the worker, if one is running (see <see cref="StopWorker"/>).</summary>
    public void Dispose() => StopWorker();

    /// <summary>Submits a typed line. Returns at once; the turn is applied by a later <see cref="Collect"/>.</summary>
    /// <param name="line">The line.</param>
    /// <param name="cursor">The cell under the mouse pointer or the crosshair (ignored while a review is open: the pointed cell counts).</param>
    public TurnRequest SubmitTyped(string line, GuideCell? cursor = null)
    {
        ArgumentNullException.ThrowIfNull(line);
        return Submit(TurnSource.Typed, line, null, null, cursor);
    }

    /// <summary>
    /// Submits the choice the player picked among those the repair ladder offered (S7). The line goes to the NPC the panel is open on like a typed
    /// one, marked as a choice: a recognition signal that is logged as a phrase use of kind <see cref="PhraseUseKind.Choice"/> and earns no word credit.
    /// The press is logged as a voice event. Returns at once.
    /// </summary>
    /// <param name="line">The phrase the NPC offered (<see cref="ChoiceOption.Line"/>).</param>
    /// <param name="cursor">The cell under the crosshair.</param>
    public TurnRequest SubmitChoice(string line, GuideCell? cursor = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(line);
        LogVoice(VoiceEventKind.Choice, line);
        return Submit(TurnSource.Choice, line, null, null, cursor);
    }

    /// <summary>The <c>Ayuda</c> button: sends "ayuda" to the NPC the panel is open on (it answers with the model phrase or the hint), logged as a voice event. Returns at once.</summary>
    /// <param name="cursor">The cell under the crosshair.</param>
    public TurnRequest SubmitHelp(GuideCell? cursor = null)
    {
        LogVoice(VoiceEventKind.Hint);
        RevealSupport();
        return Submit(TurnSource.Button, HelpLine, null, null, cursor);
    }

    /// <summary>The <c>No sé</c> button: sends "no sé" to the NPC the panel is open on (a <c>dont_know</c> turn, never a failure), logged as a voice event. Returns at once.</summary>
    /// <param name="cursor">The cell under the crosshair.</param>
    public TurnRequest SubmitDontKnow(GuideCell? cursor = null)
    {
        LogVoice(VoiceEventKind.NoSe);
        RevealSupport();
        return Submit(TurnSource.Button, DontKnowLine, null, null, cursor);
    }

    /// <summary>
    /// Submits a check answer (S11): a typed line, the "No sé" button, or a clip, WAV or line to synthesize, for a production item. The worker
    /// grades it through the core in a throwaway context; no conversation, learner model, word or phrase changes (<see cref="TurnOutcome.Grade"/>).
    /// Returns at once. Call it only while the check battery runs.
    /// </summary>
    /// <param name="item">The production item.</param>
    /// <param name="source">Typed, Button (no sé), Clip, Speak or Wav.</param>
    /// <param name="text">The typed line or the "no sé" text, or the line to synthesize.</param>
    /// <param name="clip">A recorded clip (for <see cref="TurnSource.Clip"/>).</param>
    /// <param name="wavPath">A WAV file (for <see cref="TurnSource.Wav"/>).</param>
    public TurnRequest SubmitCheck(CheckItem item, TurnSource source, string? text, PcmClip? clip, string? wavPath)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (item.Kind != CheckItemKind.Production)
        {
            throw new ArgumentException($"The item '{item.Id}' is a comprehension item: its answer is a pick, not a submission.", nameof(item));
        }

        if (source is not (TurnSource.Typed or TurnSource.Button or TurnSource.Clip or TurnSource.Speak or TurnSource.Wav))
        {
            throw new ArgumentOutOfRangeException(nameof(source), source, "A check answer is typed, a button, a clip, a line to speak or a WAV file.");
        }

        return Submit(source, text, clip, wavPath, null, item);
    }

    /// <summary>Submits a clip for the mic check: the worker recognizes it and the outcome carries what it heard (<see cref="TurnOutcome.MicCheck"/>). It is no turn. Returns at once.</summary>
    /// <param name="clip">The prepared clip (16 kHz), or <see langword="null"/> for silence.</param>
    public TurnRequest SubmitHear(PcmClip? clip) => Submit(TurnSource.Hear, null, clip, null, null);

    /// <summary>Submits a line for the worker to synthesize with Kokoro and hear for the mic check (the scripted mic check). Returns at once.</summary>
    /// <param name="text">The text to speak.</param>
    public TurnRequest SubmitHearSpeak(string text)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(text);
        return Submit(TurnSource.HearSpeak, text, null, null, null);
    }

    /// <summary>
    /// Cancels the turns that are still on the worker (Esc while "Pensando…", S7): they are rolled back there, their outcomes come back marked
    /// cancelled and <see cref="Collect"/> drops them, so nothing of them reaches the conversation, the words or the world. Logged as a voice event.
    /// </summary>
    /// <returns>How many requests were cancelled.</returns>
    public int CancelPending()
    {
        var cancelled = _worker?.CancelPending() ?? 0;
        if (cancelled > 0)
        {
            LogVoice(VoiceEventKind.Cancel);
        }

        return cancelled;
    }

    /// <summary>
    /// Logs a voice event at the current tick and stored time, against the NPC the panel is open on (the front-end's controls: replay, slower, the
    /// timeout, the typing fallback). The turns log their own voice events.
    /// </summary>
    /// <param name="kind">What happened.</param>
    /// <param name="detail">The line concerned or the reason, or <see langword="null"/>.</param>
    public void LogVoice(VoiceEventKind kind, string? detail = null) => Log(new VoiceEvent(Tick, StoredTime.UnixSeconds, kind, CurrentNpc, detail));

    /// <summary>Logs the result of the mic check (no NPC is involved).</summary>
    /// <param name="kind">One of the three mic-check kinds.</param>
    /// <param name="heard">What the recognizer heard, or <see langword="null"/>.</param>
    public void LogMicCheck(VoiceEventKind kind, string? heard = null)
    {
        if (kind is not (VoiceEventKind.MicCheckPassed or VoiceEventKind.MicCheckFailed or VoiceEventKind.MicCheckSkipped))
        {
            throw new ArgumentOutOfRangeException(nameof(kind), kind, "Not a mic-check event.");
        }

        Log(new VoiceEvent(Tick, StoredTime.UnixSeconds, kind, null, heard));
    }

    /// <summary>Submits a recorded clip (16 kHz, from <see cref="AudioClips.Prepare"/>). Returns at once.</summary>
    public TurnRequest SubmitClip(PcmClip clip, GuideCell? cursor = null)
    {
        ArgumentNullException.ThrowIfNull(clip);
        return Submit(TurnSource.Clip, null, clip, null, cursor);
    }

    /// <summary>Submits a WAV file for the worker to read, convert and recognize (<c>--wav</c>). Returns at once.</summary>
    public TurnRequest SubmitWav(string path, GuideCell? cursor = null)
    {
        ArgumentException.ThrowIfNullOrEmpty(path);
        return Submit(TurnSource.Wav, null, null, path, cursor);
    }

    /// <summary>Submits a line for the worker to synthesize with Kokoro and then recognize as spoken input (<c>--speak</c>). Returns at once.</summary>
    public TurnRequest SubmitSpeak(string text, GuideCell? cursor = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(text);
        return Submit(TurnSource.Speak, text, null, null, cursor);
    }

    /// <summary>Submits a typed or spoken answer to a diary question (DY03): graded in a throwaway context on the worker without moving NPCs or the world.</summary>
    /// <param name="promptId">The diary question's prompt id (<c>diary.ate_today</c>).</param>
    /// <param name="source">How the answer arrived (<see cref="TurnSource.Typed"/>, <see cref="TurnSource.Clip"/>, <see cref="TurnSource.Speak"/> or <see cref="TurnSource.Wav"/>).</param>
    /// <param name="text">The typed or synthesized line, or <see langword="null"/> for a clip or WAV.</param>
    /// <param name="clip">The recorded clip (16 kHz mono), or <see langword="null"/>.</param>
    /// <param name="wavPath">The WAV file path, or <see langword="null"/>.</param>
    public TurnRequest SubmitDiary(string promptId, TurnSource source, string? text, PcmClip? clip, string? wavPath = null)
    {
        ArgumentException.ThrowIfNullOrEmpty(promptId);
        return Submit(source, text, clip, wavPath, cursor: null, check: null, diaryPrompt: promptId);
    }

    /// <summary>
    /// Applies the turns the worker has finished, in the order they were submitted, and returns them (empty when none). The arrow, the
    /// review question and the word counts change here, on the caller's thread, never on the worker's; <see cref="LastWordTurn"/> is the
    /// last applied turn's. A request that failed (no microphone model, an unreadable file) is returned with its problem and changes nothing.
    /// </summary>
    public IReadOnlyList<AppliedTurn> Collect()
    {
        var applied = new List<AppliedTurn>();
        while (_worker is { } worker && worker.TryTake(out var outcome))
        {
            var one = Apply(outcome!);
            applied.Add(one);
            Applied?.Invoke(one); // after this turn's events are logged: the session log writes the turn with its events (S11)
        }

        FlushSkills();
        CompleteTeachEnd();
        CompleteHandOver();
        return applied;
    }

    // One finished request, on the caller's thread: a cancelled one is dropped (its turn never happened), a mic check is no turn, and a turn changes
    // the arrow, the review, the words and the events.
    internal AppliedTurn Apply(TurnOutcome outcome)
    {
        WordTurnResult? words = null;
        if (!outcome.Cancelled && outcome.Turn is { } turn)
        {
            if (outcome.Request.Recap is { } recap)
            {
                var applied = ApplyCheckAnswer(recap, turn, outcome.Request.Now.UnixSeconds);
                return new AppliedTurn(applied ? outcome : outcome with { Turn = null, Cancelled = true }, null);
            }

            if (outcome.Request.Review is { } review && turn.Communicated && ReferenceEquals(review, Review))
            {
                EndReview();
            }
            else if (outcome.Request.PhraseReview is { } phraseReview && turn.Communicated && !IsHelpRequest(turn) && ReferenceEquals(phraseReview, PhraseReview))
            {
                PhraseReview = null;
            }

            if (turn.Pointer is { Blocks: > 0 } pointer)
            {
                Pointer = new PointerMarker(pointer.Place, pointer.Target, Point: pointer.Point);
            }

            var graded = AsClassAnswer(turn);
            words = Words.RecordTurn(graded, graded.CreditKind, Credit, outcome.Request.Now.UnixSeconds);
            LastWordTurn = words;
            RecordTurnLine(graded, outcome.Request.Now.UnixSeconds);
            var shown = AfterTurn(graded, outcome.Request.Tick, outcome.Request.Now.UnixSeconds, outcome.Request.PhraseReview, outcome.Request.Support);
            if (!ReferenceEquals(shown, turn))
            {
                outcome = outcome with { Turn = shown }; // the lesson took the turn, or the guide says her last line again (S17)
            }
        }
        else if (!outcome.Cancelled && outcome.Grade is { } grade && outcome.Request.Check is { } item)
        {
            // A check answer (S11) is a line the learner gave too (S19). It changes nothing else: the battery grades it; the world and the progress do not move.
            Learner.Append(new InputEntry(
                Learner.NextId,
                Day,
                outcome.Request.Now.UnixSeconds,
                SourceOf(grade.Input),
                grade.Transcript,
                null,
                item.Prompt,
                InputPlace.Check,
                item.Id,
                grade.Intent,
                grade.Communicated,
                false,
                grade.Errors ?? [],
                grade.Words ?? []));
        }
        else if (!outcome.Cancelled && outcome.Grade is { } diaryGrade && outcome.Request.DiaryPrompt is { } diaryPrompt)
        {
            // A diary answer (DY03) is a real entry in the learner's record (diary-plan 2 and 3.7), so the book's Verbs, Nouns and What I said pages count it.
            Learner.Append(new InputEntry(
                Learner.NextId,
                Day,
                outcome.Request.Now.UnixSeconds,
                SourceOf(diaryGrade.Input),
                diaryGrade.Transcript,
                null,
                diaryPrompt,
                InputPlace.Diary,
                diaryPrompt,
                diaryGrade.Intent,
                diaryGrade.Communicated,
                false,
                diaryGrade.Errors ?? [],
                diaryGrade.Words ?? []));
        }
        else if (!outcome.Cancelled && outcome.Grade is { } practiceGrade && outcome.Request.Practice is { } practice)
        {
            // ON02: direct journal practice feeds the single learning history without any NPC or world side effects.
            return new AppliedTurn(outcome, words) { Practice = ApplyPracticeGrade(practice, practiceGrade, outcome.Request.Now.UnixSeconds) };
        }

        return new AppliedTurn(outcome, words);
    }

    // A recap is practice. Record the answer without moving an NPC, trading or granting extra phrase credit.
    private bool ApplyCheckAnswer(LessonCheck check, GuideTurn turn, long time)
    {
        if (!Lessons.AnswerCheck(check, turn))
        {
            return false;
        }

        if (turn.Uncertain)
        {
            LogVoice(VoiceEventKind.Uncertain, turn.Line);
        }

        RecordTurnLine(turn, time);
        return true;
    }

    // A turn the game took is a line in the learner's history (S19), numbered and stamped with its session and stored time. Read before the turn can end
    // a lesson's step: the unit is the step the line landed on.
    private void RecordTurnLine(GuideTurn turn, long storedTime)
    {
        var unit = Lessons.UnitFor(turn.Npc);
        Learner.Append(new InputEntry(
            Learner.NextId,
            Day,
            storedTime,
            SourceOf(turn.Input),
            turn.Line,
            turn.Npc,
            turn.Prompt,
            unit is null ? InputPlace.Dialogue : InputPlace.Lesson,
            unit,
            turn.Intent,
            turn.Taken,
            turn.Unsure,
            turn.Errors,
            turn.Words ?? []));
    }

    // How a line arrived, as the learner's record names it (S19).
    private static InputSource SourceOf(InputKind input) => input switch
    {
        InputKind.Spoken => InputSource.Voice,
        InputKind.Button => InputSource.Button,
        _ => InputSource.Typed,
    };

    /// <summary>Takes the arrow off the screen (the player closed the dialogue or asked for it to go).</summary>
    public void DismissPointer() => Pointer = null;

    /// <summary>
    /// Applies what the host events of a turn or an opening mean in the world: an item in the inventory, the arrow on the river. The game's
    /// words for the events are in <see cref="NpcHostEvents"/>; the derived class owns the world they act on. Called on the caller's thread.
    /// </summary>
    /// <param name="npc">The NPC's agent id.</param>
    /// <param name="hostEvents">The events, in the order they were raised.</param>
    /// <param name="how">How they came about: <c>request</c>, <c>offer</c> or <c>fail_forward</c> (for the log).</param>
    /// <param name="slots">The slots of the learner's line (village-plan V02: the place a direction names, the number of items asked for); empty for an opening.</param>
    protected virtual void ApplyHostEvents(string npc, IReadOnlyList<string> hostEvents, string how, IReadOnlyDictionary<string, string> slots)
    {
    }

    /// <summary>Records a diary plan extracted from an answer to <c>diary.plan</c> (DY04) and logs <see cref="WorldEvents.DiaryPlanMade"/> when one was extracted.</summary>
    /// <param name="grade">The graded answer to <c>diary.plan</c>.</param>
    public DiaryPlan? RecordDiaryPlan(CheckGrade grade)
    {
        ArgumentNullException.ThrowIfNull(grade);
        var plan = DiaryPlan.TrySetFromAnswer(grade, Data, Day);
        if (plan is not null)
        {
            var detail = plan.Target is null ? plan.Verb : $"{plan.Verb}, {plan.Target}";
            Log(new WorldEvent(Tick, StoredTime.UnixSeconds, WorldEvents.DiaryPlanMade, null, detail));
        }

        return plan;
    }

    /// <summary>Called when a logged event keeps yesterday's diary plan (DY04); the derived session grants the small stamina top-up and raises its toast.</summary>
    /// <param name="kept">The kept plan, Spanish toast and stamina reward.</param>
    protected virtual void OnDiaryPlanKept(DiaryPlanKeptResult kept)
    {
    }

    /// <summary>Appends a game event to <see cref="Events"/>.</summary>
    protected void Log(GameEvent gameEvent)
    {
        ArgumentNullException.ThrowIfNull(gameEvent);
        _events.Add(gameEvent);
        _ = Diary.Note(gameEvent); // the day log keeps what the diary asks about (DY01)
        if (DiaryKinds.Read(gameEvent) is { } tracked
            && DiaryPlan.OnEvent(Day, tracked.Kind, tracked.Noun, Data, Bundle.LanguageMorphology) is { } kept)
        {
            var detail = kept.Plan.Target is null ? kept.Plan.Verb : $"{kept.Plan.Verb}, {kept.Plan.Target}";
            _events.Add(new WorldEvent(Tick, StoredTime.UnixSeconds, WorldEvents.DiaryPlanKept, null, detail));
            OnDiaryPlanKept(kept);
        }
        if (gameEvent is VoiceEvent voice)
        {
            _voiceCounts[voice.Kind] = _voiceCounts.GetValueOrDefault(voice.Kind) + 1;
        }

        if (gameEvent is PhraseUse use)
        {
            _ = PhraseProgress.Apply(use, Credit); // the phrase progress is fed from the events, in the order they are logged (S8)
        }
        else if (gameEvent is WorldEvent world)
        {
            Tips.Offer(world);
            Lessons.OnEvent(world); // a lesson's do step waits for a world event (S16)
            OnWorldEvent(world);
        }
        else if (gameEvent is LessonEvent { Kind: LessonEventKind.StepDone, Outcome: StepOutcome.Done } step)
        {
            OnLessonStepCompleted(step); // issue #54: a successful answer can accept a job
        }
    }

    /// <summary>A learner completed a lesson step (issue #54): the 3D scene gives the order whose lesson tells it at this step (<c>lessonStep</c>). The base game has no orders.</summary>
    /// <param name="step">The lesson event.</param>
    protected virtual void OnLessonStepCompleted(LessonEvent step)
    {
    }

    /// <summary>
    /// The order of an NPC whose goods the player carries now (village-plan V03: an objective with <c>deliverTo</c> that is shown and not done), or
    /// <see langword="null"/>. The talk then opens with the NPC's thanks (<c>&lt;npc&gt;.delivered</c>). The 3D scene has the objectives; the base game has none.
    /// </summary>
    /// <param name="npc">The NPC the panel opens on.</param>
    protected virtual string? OrderReadyAt(string npc) => null;

    /// <summary>
    /// Whether an NPC has an order whose goods the player carries and that a lesson keeps back until its step (village-plan V13): the NPC then says why a purchase the coins
    /// do not cover waits (V21, <see cref="NpcHostEvents.CantPayWait"/>). The 3D scene has the objectives; the base game has none.
    /// </summary>
    /// <param name="npc">The NPC.</param>
    protected virtual bool OrderHeldAt(string npc) => false;

    /// <summary>
    /// The gifts the NPCs are not to give now (N06, <c>GiftRule.Key</c>): those given already today that no lesson step requires, or <see langword="null"/> for none. An NPC asked
    /// for one answers <c>&lt;npc&gt;.gift_used</c>. The 3D scene has the days; the base game has none.
    /// </summary>
    protected virtual IReadOnlySet<string>? ClosedGifts => null;

    /// <summary>
    /// The land's facts for the mayor's answer to a purchase (Y11), taken now for a turn's scene, or <see langword="null"/> for an NPC who sells no land (nothing of the turn reads them). The 3D scene
    /// has the land, the base game has none.
    /// </summary>
    /// <param name="npc">The NPC the line is said to.</param>
    protected virtual PlotFacts? PlotFactsFor(string npc) => null;

    /// <summary>
    /// The host event of the offer an NPC opens the talk with about the player's land (Y11: <c>&lt;npc&gt;.offer_stake</c> or <c>&lt;npc&gt;.offer_plot</c>), or <see langword="null"/> for none. The 3D scene
    /// knows the land; the base game has none.
    /// </summary>
    /// <param name="npc">The NPC the panel opens on.</param>
    protected virtual string? LandOfferAt(string npc) => null;

    /// <summary>The NPC thanked the player for an order (its opening was <c>&lt;npc&gt;.delivered</c>): the goods leave the inventory. The 3D scene does it.</summary>
    /// <param name="npc">The NPC.</param>
    /// <param name="order">The order's objective id (<see cref="OrderReadyAt"/>).</param>
    protected virtual void TakeOrder(string npc, string order)
    {
    }

    /// <summary>A world event was logged (after the tips and the lessons saw it): the 3D session counts it for its objectives (C07).</summary>
    /// <param name="world">The event.</param>
    protected virtual void OnWorldEvent(WorldEvent world)
    {
    }

}
