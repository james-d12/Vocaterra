using Vocaterra.Game.Core.Event;
using Vocaterra.Game.Core.Language.Checks;
using Vocaterra.Game.Core.Language.Lessons;
using Vocaterra.Game.Core.Language.Phrases;
using Vocaterra.Game.Core.Language.Words;
using Vocaterra.Game.Core.Npc;
using Vocaterra.Nlp.Core.Audio;
using Vocaterra.Nlp.Language.Intent;

namespace Vocaterra.Game.Core.Session;

public abstract partial class GuideSession
{
    // Grade the reply in the context of the teacher's question before history, word
    // progress, the phrase log and the panel record it. Preserve uncertain speech.
    private GuideTurn AsClassAnswer(GuideTurn turn)
    {
        // A combined reply such as “Estoy bien, ¿y tú?” asks a question in free talk.
        // In a lesson asking how the player is, credit the answer before that question.
        if (turn is { Communicated: true, Uncertain: false, Intent: "ask_wellbeing" }
            && !IsHandOverTurn(turn) && Lessons.CurrentNpc == turn.Npc && Lessons.Focus is { } focus
            && Phrases.Find(focus.PhraseId) is { Intent: "state_wellbeing" } answerRow)
        {
            var line = PhraseSheet.Plain(turn.Line);
            if (answerRow.Texts.Any(text => line.StartsWith(PhraseSheet.Plain(text) + " ", StringComparison.Ordinal)))
            {
                return turn with { Intent = answerRow.Intent };
            }
        }

        // An NPC's usual trade prompt may have no way to accept a class invitation.
        if (turn.Communicated || turn.Uncertain || IsHandOverTurn(turn) || Lessons.OfferStandingAt(turn.Npc) is null)
        {
            return turn;
        }

        var answer = Data.Words.Classes.Read(turn.Line);
        if (answer is not (ClassAnswer.Yes or ClassAnswer.No))
        {
            return turn;
        }

        return turn with { Intent = answer == ClassAnswer.Yes ? "confirm" : "deny", Communicated = true, OffPromptIntent = null, Repair = null, RepairKind = null };
    }

    // What follows an applied turn: the phrase it used, the voice event it was, and what its host events do in the world. Returns the turn as the player is to see
    // it: the same turn, or (S17) a copy marked as taken by the lesson, or with the guide's last line added because the learner asked for it again.
    private GuideTurn AfterTurn(GuideTurn turn, long tick, long time, PhraseReview? phraseReview, SupportSnapshot? support)
    {
        support ??= Support.Snapshot();
        var npc = turn.Npc;
        _lastRepair.TryGetValue(npc, out var previousRepair);
        if (!turn.Unsure)
        {
            _lastRepair[npc] = turn.RepairKind; // a line held back as unsure changed nothing: the offer of choices, if any, still stands
        }

        if (turn.HeardOpen)
        {
            // V31: the line was read from the open decode; the playtest counts these. Credited as typed (GuideTurn.CreditKind).
            Log(new VoiceEvent(tick, time, VoiceEventKind.HeardOpen, npc, turn.Line));
        }

        if (turn.Uncertain)
        {
            // D-game-9: an uncertain recognition is the microphone's trouble, not the language's: a voice event, no phrase use, no error.
            Log(new VoiceEvent(tick, time, VoiceEventKind.Uncertain, npc, turn.Line));
        }

        // A line said at the receiving prompt of an NPC that waits for an order's goods (issue #42) is the hand-over's, never a lesson step's answer.
        var handOverTurn = IsHandOverTurn(turn);

        // A lesson step that will count the answer as a miss for the person or the tense of its verb (S26, S27) does not credit the phrase: the learner did not say it.
        var formMiss = !handOverTurn && Lessons.IsFormMiss(turn);
        var retryAnswer = phraseReview is not null && ReferenceEquals(phraseReview, _retry) && turn.Communicated && !IsHelpRequest(turn);
        var recovered = false;
        // Z02c: a line with the other negation than the phrase it would credit («tengo agua» for «No tengo agua») is not a use of it, in free talk as in a step.
        if (turn.Taken && !formMiss && PhraseOf(turn, support) is { } phrase && Lessons.NegationAgrees(turn, phrase, turn.Prompt))
        {
            var kind = Classify(turn, phrase, previousRepair, phraseReview, support);
            var detail = PhraseSheet.DetailOf(turn.Slots);
            var correct = turn.Errors.Count == 0;
            IReadOnlyList<string>? inPlay = kind == PhraseUseKind.DontKnow ? (phraseReview is not null ? [phraseReview.PhraseId] : support.InPlay) : null;
            Log(new PhraseUse(tick, time, phrase, kind, npc, turn.Prompt, turn.Line, detail, turn.CreditKind, correct, PhraseProgress.LevelOf(phrase), inPlay));
            recovered = retryAnswer && correct && string.Equals(phrase, phraseReview?.PhraseId, StringComparison.Ordinal) && kind is PhraseUseKind.Unaided or PhraseUseKind.Supported;
            if (kind == PhraseUseKind.DontKnow)
            {
                RevealSupport(); // the NPC gave the model: its card is up and the next use counts as supported
                if (string.Equals(turn.Intent, "dont_know", StringComparison.Ordinal) && inPlay is not null)
                {
                    ScheduleSecondTry(npc, inPlay); // "no sé" (not "ayuda") queues its phrase for a second try in this session (X04, R02)
                }
            }
            else if (kind is PhraseUseKind.Supported or PhraseUseKind.Unaided or PhraseUseKind.Transfer)
            {
                Support.SpendHelp();
                if (correct && phraseReview is null)
                {
                    foreach (var row in Phrases.Rows.Where(row => string.Equals(row.Says, "hears", StringComparison.Ordinal) && string.Equals(row.Prompt, turn.Prompt, StringComparison.Ordinal)))
                    {
                        PhraseProgress.NoteAnswered(row.Id); // the learner understood the question and answered it
                    }
                }
            }
        }

        if (retryAnswer && phraseReview is { } answered)
        {
            // The answer to the second try (X04, R02): "recovered" when it was the same phrase said correctly, with or without the card. Its use was counted like any
            // review answer, so the spacing gap (D-game-6) still decides any credit.
            Log(new WorldEvent(tick, time, WorldEvents.SecondTryAnswered, npc, $"{answered.PhraseId}, {(recovered ? "recovered" : "not_yet")}"));
            _retry = null;
        }

        if (turn.FailForward && support.InPlay.Count > 0)
        {
            // Y14: the phrase the learner was asked for at that prompt (the first in play there: the NPC's focus, or the lesson step's phrase), none where the prompt asks for none.
            Log(new PhraseUse(tick, time, support.InPlay[0], PhraseUseKind.FailForward, npc, turn.Prompt, turn.Line, turn.Communicated ? turn.Intent : "no request"));
        }

        // During a replay, answering a practice prompt must not grant another gift
        // or change inventory. Conversations outside that lesson are still live.
        var practiceAnswer = !handOverTurn && Lessons.PractisingAgain && Lessons.UnitFor(npc) is not null;
        if (!practiceAnswer && turn.HostEvents.Count > 0)
        {
            ApplyHostEvents(npc, turn.HostEvents, turn.FailForward ? "fail_forward" : "request", NpcEffect.CountedSlots(turn.Slots, turn.Line, Data.Words));
        }

        if (!turn.Unsure && string.Equals(turn.AgentState, NpcHostEvents.OfferingState, StringComparison.Ordinal))
        {
            NoteOffer(npc); // W08: the answer to «¿cómo hago pan?» was the offer
        }

        if (!turn.Unsure && turn.Input == InputKind.Spoken)
        {
            _spokenTurns++;
        }
        else if (turn.Input == InputKind.Typed)
        {
            _typedTurns++;
        }

        // During an invitation, help should repeat the yes/no question slowly. Free-talk
        // help can otherwise tell the learner to ask for directions or buy something.
        var classHelp = !handOverTurn && turn.Communicated && !turn.Unsure && IsHelpRequest(turn) && Lessons.OfferStandingAt(npc) is not null;
        var slow = classHelp || turn.HostEvents.Contains(GuideEvents.RepeatSlow, StringComparer.Ordinal);
        var repeat = turn.Communicated && !turn.Unsure && (slow || turn.HostEvents.Contains(GuideEvents.Repeat, StringComparer.Ordinal));
        // Capture the line before advancing. The new step may itself ask the learner to listen to that line.
        string? last = null;
        if (repeat)
        {
            last = handOverTurn ? LastLineOf(npc) : Lessons.ListeningLineAt(npc) ?? LastLineOf(npc);
            Lessons.NoteRepeat(npc);
        }

        bool? accepted = null;
        var handled = classHelp || (!handOverTurn && (Lessons.OnTurn(turn, last, out accepted) || Lessons.OnClassTurn(turn, repeat)));
        var shown = handled || accepted.HasValue
            ? turn with { LessonHandled = handled, AnswerAccepted = accepted }
            : turn;
        if (repeat)
        {
            shown = shown with
            {
                SlowFollowUp = slow || (handled && Lessons.ReplayingListenLine),
                FollowUp = last is null ? turn.FollowUp : [.. turn.FollowUp ?? [], last],
            };
        }
        else
        {
            if (handled && formMiss)
            {
                // A miss for the person or the tense (S26, S27) shows no correction line of the core: its recast would echo the learner's own words with "¡Eso es!", against the lesson's retry.
                shown = shown with { Feedback = null };
            }

            if (!handled && shown.GuideLines.Count > 0)
            {
                _lastLine[npc] = shown.GuideLines[^1];
            }
        }

        var waited = HandOverOpen;
        shown = HandOverAfter(turn, shown); // issue #42: the line that hands an order over, or a miss at the NPC's receiving prompt
        LandOfferAfter(turn);
        if (!turn.Unsure && _landOffer == npc && RetryNote is { } landNote)
        {
            // A question asked mid-conversation has no opening panel to carry the free-stake explanation.
            shown = shown with { EnglishNotes = [.. shown.EnglishNotes, landNote] };
        }

        OrderOfferAfter(turn); // issue #54: «sí» to the NPC's offer gives the order, «no» puts it off until the next day (after the lesson's turn: a class offered now waits for the next line)
        if (_talkOpen && string.Equals(Support.Npc, npc, StringComparison.Ordinal) && !turn.Unsure)
        {
            // The prompt may have moved on (the bread offer, a hand-over done), and a level may have changed.
            RefreshSupport(npc, waited && !HandOverOpen && PendingTurns == 0 ? _npcs.PromptOf(npc) : _npcs.PromptAfter(npc, turn.AgentState));
        }

        return shown;
    }

    // The phrase a communicated turn used: the phrase in play on the prompt whose row has the turn's intent (the NPC's focus there, a lesson step's phrase, S16, or the
    // review's), else the row the prompt teaches for the intent, else the fixed mapping (PhraseSheet.PhraseFor). Of several in play with the intent (the fisher's two
    // directions), the one that names the place asked about (PhraseSheet.OfIntent); in free talk, where the NPC's focus is in play, one row of the intent that names
    // another place gives way to the row practised elsewhere that names it (V14: the mayor's river for the fisher's bakery, PhraseSheet.ByPlace). In free talk, a
    // line that is a phrase of a lesson the learner has begun or done (its Spanish or a variant, LineReading.PhraseSaid) is that phrase, at any NPC, before the fixed
    // mapping (V20: only the focus and the prompt's rows counted, so «Mañana compraré pan.» said to Luz after its lesson was no use of it).
    private string? PhraseOf(GuideTurn turn, SupportSnapshot support)
    {
        var inPlay = support.InPlay.Select(Phrases.Find).OfType<PhraseRow>().ToList();
        var freeTalk = support.InPlay.SequenceEqual(Support.FocusAt(turn.Prompt), StringComparer.Ordinal);
        if (turn.OffPromptIntent is not null)
        {
            // V27: a line the NPC understood off its prompt credits only a phrase of a lesson begun or done that it is; the intent it has elsewhere says no phrase of this prompt.
            return freeTalk ? LineReading.PhraseSaid(Data.Words, Phrases, turn.Line, Data.Npcs.Find(turn.Npc)?.Name, Lessons.Credits)?.Id : null;
        }

        if (freeTalk && Phrases.ByPlace(inPlay, turn.Intent, turn.Slots, Data.Npcs.Homes.Keys, out var placed))
        {
            return placed;
        }

        var said = freeTalk ? LineReading.PhraseSaid(Data.Words, Phrases, turn.Line, Data.Npcs.Find(turn.Npc)?.Name, Lessons.Credits)?.Id : null;
        return PhraseSheet.OfIntent(inPlay, turn.Intent, turn.Slots, Data.Nouns)
            ?? Phrases.PhraseFor(turn.Prompt, turn.Intent, turn.Slots, Data.Words.Noun("river"), freeTalk ? Data.Npcs.Homes.Keys : null, said);
    }

    private static bool IsHelpRequest(GuideTurn turn) =>
        string.Equals(turn.Intent, "dont_know", StringComparison.Ordinal) || string.Equals(turn.Intent, "ask_help", StringComparison.Ordinal);

    // The support cards and sounds for the prompt the NPC waits on; a card that newly appears counts as shown and, for the core's learner model, as a
    // phrase skill step (LearnerModel.StepSkills), deferred while a turn is on the worker.
    private void RefreshSupport(string npc, string prompt)
    {
        var inLesson = !HandOverOpen && Lessons.Engaged && string.Equals(npc, Lessons.CurrentNpc, StringComparison.Ordinal); // a hand-over waiting (issue #42) has the card
        if (inLesson && Lessons.Focus is null && !string.Equals(npc, NpcService.GuideAgent, StringComparison.Ordinal))
        {
            // A lesson step of the mayor's or the shopkeeper's that asks for no phrase (S26): the stall's and the mayor's own phrase cards stay down, as the guide's do (her
            // own prompt asks for none). The quiet prompt is one no row of the sheet uses.
            prompt = QuietPrompt;
        }

        var change = Support.Show(npc, prompt, PhraseReview?.PhraseId, inLesson ? Lessons.Focus : null);
        var focus = Support.InPlay;
        Support.FamiliarPhrase = !inLesson && !HandOverOpen && PhraseReview is null && focus.Count > 0
            ? PhraseProgress.DuePhrases(StoredTime.UnixSeconds, Credit).FirstOrDefault(due => focus.Contains(due.PhraseId, StringComparer.Ordinal))?.PhraseId
            : null;
        foreach (var id in change.NewCards)
        {
            CardAppeared(npc, id, "level");
        }

        foreach (var id in change.NewHears)
        {
            PhraseProgress.NoteHeard(id);
        }

        FlushSkills();
    }

    // Ayuda or "no sé": the card of the phrases in play goes up whatever their level.
    private void RevealSupport()
    {
        if (Support.Npc is not { } npc)
        {
            return;
        }

        foreach (var id in Support.Reveal())
        {
            CardAppeared(npc, id, "help");
        }

        FlushSkills();
    }

    private void CardAppeared(string npc, string phraseId, string how)
    {
        PhraseProgress.NoteCardShown(phraseId);
        _deferredSkills.Add((npc, NpcService.PhraseSkillPrefix + phraseId));
        Log(new WorldEvent(Tick, StoredTime.UnixSeconds, WorldEvents.SupportCardShown, npc, $"{phraseId}, {how}"));
    }

    // The learner-model steps of the cards shown. They change an NPC's context, which the worker rewrites at the end of a turn, so they wait until no
    // turn is on the worker (the next collect, or the next time a panel opens).
    private void FlushSkills()
    {
        if (_deferredSkills.Count == 0 || PendingTurns > 0)
        {
            return;
        }

        foreach (var (npc, skill) in _deferredSkills)
        {
            _npcs.StepSkills(npc, [skill], correct: true);
        }

        _deferredSkills.Clear();
    }

    // How a phrase was used (D-game-10): the rules are in GameEvents.cs and the remarks of this type.
    private PhraseUseKind Classify(GuideTurn turn, string phrase, RepairKind? previousRepair, PhraseReview? phraseReview, SupportSnapshot support)
    {
        if (string.Equals(turn.Intent, "dont_know", StringComparison.Ordinal) || string.Equals(turn.Intent, "ask_help", StringComparison.Ordinal))
        {
            return PhraseUseKind.DontKnow;
        }

        if (turn.Choice || previousRepair == RepairKind.OfferChoices)
        {
            return PhraseUseKind.Choice;
        }

        if (phraseReview is not null && Data.Npcs.FocusAt(phraseReview.Prompt).Contains(phrase, StringComparer.Ordinal))
        {
            // The guide's review of a due phrase (S8): no card is shown, so the answer is unaided unless help was asked for first.
            return support.Scaffolded.Count > 0 ? PhraseUseKind.Supported : PhraseUseKind.Unaided;
        }

        if (ObjectiveComplete && Data.Npcs.HomeOf(phrase) is not null && !Data.Npcs.IsHomeOf(turn.Npc, phrase))
        {
            // Said away from every NPC whose prompt practises it (the smith's and the farmer's "¿Cómo te llamas?" is at home with both, V12b).
            return PhraseUseKind.Transfer;
        }

        // Supported while the help is on offer (the card, the audio, or the model just shown after Ayuda or "no sé"), unaided once it has faded to nothing.
        return support.Scaffolded.Contains(phrase, StringComparer.Ordinal) ? PhraseUseKind.Supported : PhraseUseKind.Unaided;
    }

    private TurnRequest Submit(TurnSource source, string? text, PcmClip? clip, string? wavPath, GuideCell? cursor, CheckItem? check = null, string? diaryPrompt = null, PracticeRequest? practice = null)
    {
        var worker = _worker ?? throw new InvalidOperationException("The turn worker is not started (StartWorker).");
        var review = check is null && diaryPrompt is null && practice is null ? Review : null;
        var request = new TurnRequest(
            _nextTurnId++,
            source,
            text,
            clip,
            wavPath,
            Scene(cursor, review),
            StoredTime,
            StateDigest(),
            review,
            Tick,
            CurrentNpc,
            check is null && diaryPrompt is null && practice is null ? PhraseReview : null,
            check is null && diaryPrompt is null && practice is null ? Support.Snapshot() : null,
            check,
            diaryPrompt,
            practice)
        {
            Recap = check is null && diaryPrompt is null && practice is null && source is not (TurnSource.Hear or TurnSource.HearSpeak)
                ? Lessons.SpokenCheck : null,
        };
        worker.Submit(request);
        return request;
    }

    // The moment of a turn as plain values: copies of the world around the player and of the inventory, so the worker never reads what the
    // simulation keeps changing.
    private GuideScene Scene(GuideCell? cursor, GuideReview? review)
    {
        var facts = SnapshotFacts();
        var inventory = LiveInventory.Copy();
        return review is null
            ? new GuideScene(Viewpoint, cursor, Pointer is not null, Inventory: inventory, Facts: facts, PromptOverride: PhraseReview?.Prompt ?? LessonPrompt, Credited: Lessons.CreditedPhrases, OrderHeld: OrderHeldAt(CurrentNpc), ClosedGifts: ClosedGifts, Grant: TeachingNpc is null ? null : PlanGrant(), Offer: BakeOfferOf(CurrentNpc, asked: true), WeatherKey: WeatherKey, Land: PlotFactsFor(CurrentNpc), LessonHolds: Lessons.ShopHeldAt(CurrentNpc), Trade: HandOverOpen ? null : Lessons.TradeAt(CurrentNpc))
            : new GuideScene(Viewpoint, review.Target, Pointer is not null, Review: true, Inventory: inventory, Facts: facts, WeatherKey: WeatherKey);
    }
}
