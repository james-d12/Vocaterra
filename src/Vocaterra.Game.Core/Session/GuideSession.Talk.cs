using System.Globalization;
using Vocaterra.Game.Core.Event;
using Vocaterra.Game.Core.Items;
using Vocaterra.Game.Core.Language.Phrases;
using Vocaterra.Game.Core.Language.Words;
using Vocaterra.Game.Core.Navigation;
using Vocaterra.Game.Core.Npc;
using Vocaterra.Nlp.Core.Verdicts;

namespace Vocaterra.Game.Core.Session;

public abstract partial class GuideSession
{
    /// <summary>
    /// The player opens the dialogue with the guide. When a word is due (<see cref="WordProgress.DueWords"/>, the most overdue first) and an
    /// example of it is in range, the guide points at the nearest example (the arrow, without the noun) and asks what it is; that is the
    /// returned <see cref="Review"/>. When no word is due, or no example is in range, nothing changes and the result is
    /// <see langword="null"/>. An earlier review left open is replaced. A due phrase (<see cref="PhraseProgress.DuePhrases"/>) is asked first, in
    /// context, as a <see cref="PhraseReview"/> (the result is then <see langword="null"/> too); the due word follows the next time.
    /// </summary>
    public GuideReview? BeginTalk()
    {
        EndReview();
        if (PendingTurns > 0)
        {
            return null; // the words and the guide's state are about to change: no review question until the pending turns are in
        }

        if (BeginPhraseReview())
        {
            return null; // a due phrase is asked first (the prototype is about phrases); the due word, if any, is asked the next time
        }

        foreach (var due in Words.DueWords(StoredTime.UnixSeconds, Credit))
        {
            var found = _liveFacts.NearestOfNoun(Viewpoint, due.Lemma);
            if (found is null)
            {
                continue;
            }

            Review = new GuideReview(due.Lemma, found.Cell, _npcs.ReviewQuestion());
            Pointer = new PointerMarker(due.Lemma, found.Cell, Quiz: true);
            return Review;
        }

        return null;
    }

    // Ask a due phrase in context (S8). The guide's request line is shown; the answer is graded unaided unless the card was shown again.
    private bool BeginPhraseReview()
    {
        foreach (var id in Deck.Due())
        {
            if (PhraseReviews.Create(id, Phrases, Bundle) is { } review)
            {
                PhraseReview = review;
                Log(new WorldEvent(Tick, StoredTime.UnixSeconds, WorldEvents.PhraseReviewAsked, NpcService.GuideAgent, review.PhraseId));
                return true;
            }
        }

        return false;
    }

    /// <summary>Drops the review question and its arrow (the dialogue closed, or the answer was understood).</summary>
    public void EndReview()
    {
        if (Review is not null && Pointer is { Quiz: true })
        {
            Pointer = null;
        }

        Review = null;
        PhraseReview = null;
        _retry = null;
    }

    /// <summary>
    /// The player starts talking to an NPC (S6). The NPC opens with a core host turn when its state has one (the shopkeeper's "¿Qué necesitas?",
    /// the mayor's "Hola.", the guide's transfer offer), and with its prompt's text otherwise; the guide may instead open with her review
    /// question (<see cref="BeginTalk"/>, returned in <see cref="Review"/>). What the opening's host events mean in the world is applied here
    /// (the shopkeeper's second visit hands over the bottle). When the player carries the goods of the NPC's order (village-plan V03), the opening is its
    /// thanks instead: the goods are taken, its reward given and <see cref="WorldEvents.OrderDelivered"/> logged. Later typed and spoken lines go to this NPC until
    /// <see cref="EndTalk"/>.
    /// </summary>
    /// <param name="npc">The NPC's agent id.</param>
    /// <param name="teachKeyWords">
    /// Whether the front-end wants an NPC's key words taught first (S8): the first time the panel of an NPC with key words (<see cref="KeyWordsOf"/>; the
    /// shopkeeper's <c>agua</c> and <c>pan</c>) opens with this set, its opening waits while the word cards stand alone for <see cref="KeyWordTicks"/> (the
    /// returned opening has no lines; the real one arrives from <see cref="TakeOpening"/>). Headless callers leave it off and get the opening at once.
    /// </param>
    /// <returns>What the NPC says first.</returns>
    public NpcOpening OpenTalk(string npc, bool teachKeyWords = false)
    {
        ArgumentNullException.ThrowIfNull(npc);
        EndReview();
        RetryNote = null;
        CurrentNpc = npc;
        _talkOpen = true;
        _delayedOpening = null;
        _meetPending = !_met.Contains(npc); // Z06c: the first opening of an NPC the player has not met raises <npc>.meet
        _firstTalk = _meetPending;
        _met.Add(npc); // L01: a class opens on having met its teacher
        if (string.Equals(npc, NpcService.GuideAgent, StringComparison.Ordinal))
        {
            NoteGuideMet();
        }

        FlushSkills();
        if (teachKeyWords && PendingTurns == 0 && !_keyWordsTaught.Contains(npc) && KeyWordsOf(npc).Count > 0)
        {
            return BeginKeyWords(npc);
        }

        // A story delivery owns this opening. Don't consume a retry or queue a class on top of it.
        if (!_firstTalk && PendingTurns == 0 && !Lessons.Engaged && !PractisingAt(npc) && TryOpenDelivery(npc) is { } thanks)
        {
            var prompt = _npcs.PromptOf(npc);
            NoteNpcLine(npc, thanks);
            Log(new WorldEvent(Tick, StoredTime.UnixSeconds, WorldEvents.TalkOpened, npc));
            RefreshSupport(npc, prompt);
            return new NpcOpening(npc, prompt, [thanks], false, [], false, Delivered: true);
        }

        return OpenConversation(npc, logOpened: true);
    }

    // Both immediate and delayed openings must give the teacher a chance to offer or resume a lesson.
    private NpcOpening OpenConversation(string npc, bool logOpened)
    {
        var opening = OpenNow(npc, logOpened);
        if (HandOverOpen || _orderOffer is not null || _landOffer is not null)
        {
            _classAfterHandOver = Lessons.Active is not null; // Resume an existing lesson only. A new invitation can wait for the next visit.
        }
        else
        {
            Lessons.OnTalkOpened(npc); // a lesson attached to this NPC takes up where it stopped, or starts by itself when its file says so (S16)
        }
        OfferSecondTry(npc);
        return opening;
    }

    /// <summary>Completes a story delivery and returns the recipient's reply, or null for an ordinary visit.</summary>
    protected virtual string? TryOpenDelivery(string npc) => null;

    // The second try (X04, R02): at the talk with the NPC a "no sé" was said to, the phrase waiting for it is asked once, as the guide's review (the same request
    // line and answer rules as a due phrase). Not while a review is open, a turn is on the worker, or a lesson holds the conversation: a review would then take
    // the lesson's prompt (see RetryQueue). A phrase taken here is never queued again in this session.
    private void OfferSecondTry(string npc)
    {
        if (PhraseReview is not null || Review is not null || PendingTurns > 0 || Lessons.Engaged || HandOverOpen || _orderOffer is not null || _landOffer is not null
            || Lessons.OfferFor(npc) is not null || !Retries.Pending.Any(item => string.Equals(item.Npc, npc, StringComparison.Ordinal)))
        {
            return;
        }

        if (Retries.TakeFor(npc) is not { } item || PhraseReviews.Create(item.PhraseId, Phrases, Bundle) is not { } review)
        {
            return;
        }

        _retry = review;
        PhraseReview = review;
        RetryNote = Locale.Ui("retryAgain", ("english", Phrases.Find(item.PhraseId)?.English ?? item.PhraseId));
        Log(new WorldEvent(Tick, StoredTime.UnixSeconds, WorldEvents.SecondTryAsked, npc, review.PhraseId));
    }

    // The learner said "no sé" to these phrases at this NPC: the first learner phrase the queue takes is asked again later (X04, R02).
    private void ScheduleSecondTry(string npc, IEnumerable<string> phrases)
    {
        foreach (var id in phrases)
        {
            if (Phrases.IsPractisable(id) && Retries.Schedule(id, npc))
            {
                return;
            }
        }
    }

    // Spell out the exchange before an exercise that actually trades inventory.
    internal string LessonTradeText(string npc, string? phrase, string text, bool practice)
    {
        if (phrase is null)
        {
            return text;
        }

        if (phrase == "quiero-pan-por-favor")
        {
            var loaf = Data.HostEvents.Of(npc, NpcHostEvents.Of(npc, "sell_bread"));
            return loaf.Kind == NpcEffectKind.Sell
                ? text + " " + Locale.Ui("lessonBreadPrice", ("price", loaf.Price.ToString(CultureInfo.InvariantCulture)),
                    ("balance", LiveInventory.Count(ItemId.Coin).ToString(CultureInfo.InvariantCulture)))
                : text;
        }

        if (Phrases.Find(phrase)?.Intent != "offer_item")
        {
            return text;
        }

        var sale = Data.HostEvents.Of(npc, NpcHostEvents.Of(npc, "buy_wood"));
        var count = LiveInventory.Count(ItemId.Wood);
        return sale.Kind == NpcEffectKind.Buy && count > 0
            ? text + " " + Locale.Ui(practice ? "lessonWoodPractice" : "lessonWoodSale",
                ("blocks", count.ToString(CultureInfo.InvariantCulture)),
                ("coins", sale.PriceOf(count).ToString(CultureInfo.InvariantCulture)))
            : text;
    }

    // ---- The lessons' hooks (S16): the runner is in LessonRunner.cs; these are the parts of the session it needs.

    /// <summary>
    /// Whether a teacher may offer a class at this talk (L01): nothing else holds the talk (a review, the second try, a turn on the worker) and the NPC does not wait
    /// on a yes or no of its own (the guide's transfer offer, the stall's bread), whose Sí the class would take.
    /// </summary>
    /// <param name="npc">The NPC's agent id.</param>
    internal bool MayOfferClass(string npc) =>
        PendingTurns == 0 && PhraseReview is null && Review is null && !Lessons.Engaged && !HandOverOpen
        && Bundle.Prompts.TryGetValue(_npcs.PromptOf(npc), out var prompt) && !prompt.AllowedIntentIds.Contains("confirm", StringComparer.Ordinal);

    /// <summary>Whether a conversation is open (Y07: the session's ending waits for it to close).</summary>
    public bool TalkOpen => _talkOpen;

    /// <summary>Whether the panel is open on this NPC (a talk is open and the NPC is the one the lines go to).</summary>
    internal bool TalkOpenOn(string npc) => _talkOpen && string.Equals(CurrentNpc, npc, StringComparison.Ordinal);

    /// <summary>Appends a game event to <see cref="Events"/> (the lesson runner and the tips log through it).</summary>
    internal void LogEvent(GameEvent gameEvent) => Log(gameEvent);

    /// <summary>How many uses of a speech button make its English go (the way the objective line drops a word's English once the word is known, D-game-13): three.</summary>
    public const int ButtonEnglishUses = 3;

    /// <summary>
    /// Whether the English next to a speech button (<c>[R] Repetir (repeat)</c>) or the hold-to-talk hint is drawn now (S17, D-game-13). It is drawn while the learner is
    /// early: until the button has been used (or its phrase said) <see cref="ButtonEnglishUses"/> times; the hint until as many lines have been spoken, the typing
    /// button until as many typed. The English is on-screen help only: the buttons and the keys work the same with or without it (rule 8).
    /// </summary>
    /// <param name="button">One of <see cref="SpeechButtonKeys"/>.</param>
    public bool ButtonEnglishUp(string button)
    {
        ArgumentNullException.ThrowIfNull(button);
        var uses = button switch
        {
            SpeechButtonKeys.Repeat => _voiceCounts.GetValueOrDefault(VoiceEventKind.Replay) + PhraseUsesOf(PhraseIds.AgainPlease),
            SpeechButtonKeys.Slower => _voiceCounts.GetValueOrDefault(VoiceEventKind.Slower) + PhraseUsesOf(PhraseIds.SlowerPlease),
            SpeechButtonKeys.Help => _voiceCounts.GetValueOrDefault(VoiceEventKind.Hint) + PhraseUsesOf(PhraseIds.Help),
            SpeechButtonKeys.DontKnow => _voiceCounts.GetValueOrDefault(VoiceEventKind.NoSe) + PhraseUsesOf(PhraseIds.DontKnow),
            SpeechButtonKeys.Type => _voiceCounts.GetValueOrDefault(VoiceEventKind.TypeFallback) + _typedTurns,
            SpeechButtonKeys.Hold => _spokenTurns,
            _ => ButtonEnglishUses,
        };
        return uses < ButtonEnglishUses;
    }

    // The phrase's credited production in whole uses (a typed use at half credit counts half), rounded down.
    private int PhraseUsesOf(string phraseId)
    {
        var record = PhraseProgress.RecordOf(phraseId);
        return (int)Math.Floor(record.SupportedUses + record.UnaidedUses);
    }

    /// <summary>
    /// What the NPC said last, as one line (S17): the line "Otra vez, por favor" says again. It follows the NPC's opening, the line of a lesson step and the last line of
    /// each turn the lesson did not take.
    /// </summary>
    /// <param name="npc">The NPC's agent id.</param>
    public string? LastLineOf(string npc) => _lastLine.TryGetValue(npc, out var line) ? line : null;

    /// <summary>The NPC says a line (a lesson step's line, S17): it becomes the line a request to say it again repeats.</summary>
    internal void NoteNpcLine(string npc, string text) => _lastLine[npc] = text;

    /// <summary>A lesson step sends the beacon to the nearest block of a noun (S17, a <c>do</c> step with a <c>point</c>). The 3D scene does it; the base game has no beacon.</summary>
    internal virtual void LessonPointAt(string npc, string noun)
    {
    }

    /// <summary>
    /// A lesson step sends the beacon to a named place of the scene (village-plan V02, a <c>do</c> or <c>model</c> step with a <c>pointPlace</c>). The 3D scene does it.
    /// <paramref name="whileOpen"/> (Z06d, <c>pointWhile</c>) names an objective step, <c>objective.step</c>, that must still be open for it to do so.
    /// </summary>
    internal virtual void LessonPointAtPlace(string npc, string place, string? whileOpen = null)
    {
    }

    /// <summary>
    /// Whether an order (an objective with <c>deliverTo</c>, village-plan V03) has been delivered: a lesson's <c>do</c> step that waits for it ends at once, since the
    /// goods may be brought before the lesson asks for them (V11: walking up is enough). The 3D scene keeps the objectives.
    /// </summary>
    /// <param name="order">The order's objective id.</param>
    internal virtual bool OrderDelivered(string order) => false;

    /// <summary>
    /// Whether the order a lesson's step gives (<c>lessonStep</c>, issue #54) is already the player's or done (Z08): taken from its NPC's own offer before the lesson was open, or delivered.
    /// The step that would ask for it again is skipped, so a class never asks for an order the player has taken or finished. The 3D scene keeps the objectives.
    /// </summary>
    /// <param name="lesson">The lesson.</param>
    /// <param name="step">The step.</param>
    internal virtual bool OrderOfStepKnown(string lesson, string step) => false;

    /// <summary>Whether the talk open at this NPC is the player's first with them (Z11, a lesson step's <c>meeting</c>). It stays so until the talk ends, though a class always opens on having met its teacher (L01).</summary>
    /// <param name="npc">The NPC.</param>
    internal bool FirstTalkWith(string npc) => _firstTalk && _talkOpen && string.Equals(CurrentNpc, npc, StringComparison.Ordinal);

    /// <summary>
    /// Whether the bag already holds what a lesson's <c>do</c> step waits for a pickup of (V23a): at least <paramref name="needed"/> of the noun's items, so a learner who
    /// gathered the wood before the lesson asked for it is not sent to gather it again. The 3D scene has the bag.
    /// </summary>
    /// <param name="lemma">The noun the step waits to see picked up.</param>
    /// <param name="needed">How many the bag must hold.</param>
    internal virtual bool HoldsPickup(string lemma, int needed) => false;

    /// <summary>
    /// The player reached a beacon the front-end placed itself (the start, <c>--beacon</c>; <see cref="BeaconDirector"/>): logged as
    /// <see cref="WorldEvents.BeaconReached"/> with the point's name (village-plan V02). The session logs the arrival at its own arrow itself.
    /// </summary>
    /// <param name="point">The scene's name of the point.</param>
    public void NoteBeaconReached(string point)
    {
        ArgumentException.ThrowIfNullOrEmpty(point);
        Log(new WorldEvent(Tick, StoredTime.UnixSeconds, WorldEvents.BeaconReached, null, point));
    }

    /// <summary>The player opened the panel on the guide, or began her lesson: the 3D scene notes that the guide has been met (S17).</summary>
    protected virtual void NoteGuideMet()
    {
    }

    /// <summary>The panel's support follows the lesson step now in play (its card and audio, or none): called when a step begins or the lesson ends.</summary>
    internal void RefreshLessonSupport()
    {
        if (_talkOpen && Support.Npc is { } npc)
        {
            RefreshSupport(npc, _npcs.PromptOf(npc));
        }
    }

    /// <summary>The help path of a lesson step with a phrase: the card and the English go up whatever the rung (the help key shows the English at every rung).</summary>
    internal void RevealLessonSupport() => RevealSupport();

    /// <summary>"No sé" in a lesson step with a phrase: the phrase use ("no sé" with the step's phrase in play), as the button makes in an ordinary exchange.</summary>
    internal void LogLessonDontKnow(string npc, string prompt, string phraseId)
    {
        Log(new PhraseUse(Tick, StoredTime.UnixSeconds, PhraseIds.DontKnow, PhraseUseKind.DontKnow, npc, prompt, DontKnowLine, null, InputKind.Button, true, PhraseProgress.LevelOf(phraseId), [phraseId]));
        ScheduleSecondTry(npc, [phraseId]); // a lesson's "no sé" queues its phrase for a second try too (X04, R02)
    }

    // The first time the panel of an NPC with key words opens (the shopkeeper's agua and pan), they are taught before its question (brief step 4): their word cards
    // stand alone for KeyWordTicks, counted as heard and read (never a quiz), and the real opening follows (FinishKeyWords). The save keeps the NPCs they were taught
    // by (KeyWordsTaughtBy), so each NPC with key words teaches them once a game.
    private NpcOpening BeginKeyWords(string npc)
    {
        _keyWordsTaught.Add(npc);
        _keyWordsPending = true;
        _keyWordsStart = Tick;
        var cards = new List<WordCard>();
        foreach (var lemma in KeyWordsOf(npc))
        {
            if (Nouns.ForLemma(lemma) is not { } noun)
            {
                continue;
            }

            Words.MarkHeard(lemma);
            Words.MarkRead(lemma);
            CardedNouns.Add(lemma);
            cards.Add(new WordCard(lemma, noun.WithDefinite));
            Support.Enqueue(new AudioCue(npc, noun.WithDefinite, null, "key-word"));
        }

        _keyWordCards = cards;
        Log(new WorldEvent(Tick, StoredTime.UnixSeconds, WorldEvents.TalkOpened, npc, "key_words"));
        Log(new WorldEvent(Tick, StoredTime.UnixSeconds, WorldEvents.KeyWordsShown, npc, string.Join(", ", cards.Select(static c => c.Lemma))));
        return new NpcOpening(npc, _npcs.PromptOf(npc), [], false, [], false);
    }

    /// <summary>
    /// Ends the key-word cards standing alone and runs the NPC's real opening now (the player pressed a key, or sent a line, before the
    /// time was up). Does nothing when the key words are not pending. The opening is then waiting in <see cref="TakeOpening"/>.
    /// </summary>
    public void FinishKeyWords()
    {
        if (!_keyWordsPending)
        {
            return;
        }

        _keyWordsPending = false;
        _delayedOpening = OpenConversation(CurrentNpc, logOpened: false);
    }

    /// <summary>The NPC's opening that followed the key-word cards (the shopkeeper's question), once; <see langword="null"/> when there is none waiting.</summary>
    public NpcOpening? TakeOpening()
    {
        var opening = _delayedOpening;
        _delayedOpening = null;
        return opening;
    }

    /// <summary>Counts the key-word cards' time in ticks of the game: the derived class calls it from its <c>Step</c>; after <see cref="KeyWordTicks"/> the opening follows.</summary>
    protected void AdvanceKeyWords()
    {
        if (_keyWordsPending && Tick - _keyWordsStart >= KeyWordTicks)
        {
            FinishKeyWords();
        }
    }

    // A visit to practise a completed lesson should leave the player's goods for the next ordinary visit.
    private bool PractisingAt(string npc) => Lessons.PractisingAgain && Lessons.OwnsConversation(npc);

    private NpcOpening OpenNow(string npc, bool logOpened)
    {
        var firstMeeting = _meetPending; // Z06c: raised once, on the first opening after the first OpenTalk
        _meetPending = false;
        NpcOpening opening;
        string? order = null;
        if (PendingTurns > 0)
        {
            // A turn is still on the worker (the player closed the panel while it thought): the NPC's state is about to change, so no host turn now.
            opening = new NpcOpening(npc, _npcs.PromptOf(npc), [_npcs.PromptTextOf(npc)], false, [], false);
        }
        else
        {
            CompleteTeachEnd(npc); // a teacher a load left in its teaching state comes out of it before the talk (W08)
            order = PractisingAt(npc) ? null : OrderReadyAt(npc);
            var asked = order is null ? null : BeginHandOver(npc, order); // issue #42: the learner says what they hand over; «no sé» or two misses hand it over anyway
            if (asked is not null)
            {
                order = null;
                opening = asked;
            }
            else
            {
                EndStaleHandOver(npc);
                EndStaleOrderOffer(npc);
                EndStaleLandOffer(npc);
                var orderOffer = order is null ? OrderOfferOf(npc) : null; // issue #54: an order not yet given is offered when the talk opens, and taken with «sí»
                var landOffer = order is null && orderOffer is null ? LandOfferOf(npc) : null; // Y11: the mayor offers the stake, or the plot once it is marked
                var offer = orderOffer?.HostEvent ?? landOffer ?? (order is null ? BakeOfferOf(npc, asked: false) : null); // W08: the teacher's offer to bake opens the talk, once a day until the learner has baked
                // When the lesson needs a bottle, Pablo can still supply it on a return visit.
                var teaching = (Lessons.OwnsConversation(npc) && Lessons.Current?.Event != WorldEvents.BottleFilled) || Lessons.OfferFor(npc) is not null;
                opening = _npcs.Open(npc, ObjectiveComplete, StoredTime, StateDigest(), order is null ? null : NpcHostEvents.Of(npc, NpcHostEvents.Delivered), offer, firstMeeting, lesson: teaching);
                if (orderOffer is { } made && string.Equals(_npcs.StateOf(npc), NpcHostEvents.OrderOfferState, StringComparison.Ordinal))
                {
                    NoteOrderOffer(npc, made.Order);
                }
                else if (landOffer is not null && IsLandOfferState(_npcs.StateOf(npc)))
                {
                    NoteLandOffer(npc);
                }
                else if (offer is not null)
                {
                    NoteOffer(npc);
                }
            }

            // The question for the goods (issue #42) is said even while a lesson holds the talk, as the walk-up's thanks were: the answer is the learner's next line.
            if (asked is null && string.Equals(npc, NpcService.GuideAgent, StringComparison.Ordinal) && !opening.HostTurn
                && !string.Equals(_npcs.GuideState.StateId, "offering", StringComparison.Ordinal))
            {
                if (Lessons.OwnsConversation(npc))
                {
                    opening = opening with { Lines = [] }; // her lesson speaks first (S17): no "¿En qué te ayudo?" before the first step
                }
                else if (Lessons.OfferFor(npc) is null)
                {
                    // A due review would take the first answer and prevent Luna from offering today's class.
                    _ = BeginTalk();
                }
            }
            else if (asked is null && !string.Equals(npc, NpcService.GuideAgent, StringComparison.Ordinal) && Lessons.OwnsConversation(npc) && !opening.Delivered)
            {
                opening = opening with { Lines = [] }; // the mayor's or the shopkeeper's lesson speaks first (S26): the host turn's state change stays, its line is not said
            }
        }

        var delivered = opening.Delivered ? order : null;

        if (opening.Lines.Count > 0)
        {
            _lastLine[npc] = opening.Lines[^1];
        }

        if (logOpened)
        {
            Log(new WorldEvent(Tick, StoredTime.UnixSeconds, WorldEvents.TalkOpened, npc, opening.HostTurn ? "host_turn" : null));
        }

        if (delivered is not null)
        {
            TakeOrder(npc, delivered); // the goods go before the reward comes in
        }

        if (opening.HostEvents.Count > 0)
        {
            ApplyHostEvents(npc, opening.HostEvents, opening.FailForward ? "fail_forward" : delivered is not null ? "order" : "offer", SlotMap.Empty);
            if (opening.FailForward)
            {
                Log(new PhraseUse(Tick, StoredTime.UnixSeconds, PhraseIds.RequestWater, PhraseUseKind.FailForward, npc, NpcService.StallNeedPrompt, string.Empty, "second visit"));
            }
        }

        if (delivered is not null)
        {
            Log(new WorldEvent(Tick, StoredTime.UnixSeconds, WorldEvents.OrderDelivered, npc, delivered)); // the order's one step waits for it
        }

        if (opening.HostTurn && opening.HostEvents.Contains(NpcHostEvents.GuideOffered, StringComparer.Ordinal))
        {
            Log(new WorldEvent(Tick, StoredTime.UnixSeconds, WorldEvents.TransferOffered, npc, Bundle.Prompts[NpcService.GuideOfferPrompt].Text));
        }

        RefreshSupport(npc, opening.Prompt);
        return opening;
    }

    /// <summary>The panel closed: later lines go to the guide again (the default), and the end of the talk is logged.</summary>
    public void EndTalk()
    {
        Log(new WorldEvent(Tick, StoredTime.UnixSeconds, WorldEvents.TalkClosed, CurrentNpc));
        EndReview();
        Lessons.OnTalkClosed();
        _talkOpen = false;
        _firstTalk = false;
        _keyWordsPending = false;
        _keyWordCards = [];
        _delayedOpening = null;
        _handOver = null; // the next talk asks again
        _classAfterHandOver = false;
        _orderOffer = null; // issue #54: an offer left unanswered is made again at the next talk
        _landOffer = null; // Y11: so is the mayor's
        Support.Clear();
        CurrentNpc = NpcService.GuideAgent;
    }

}
