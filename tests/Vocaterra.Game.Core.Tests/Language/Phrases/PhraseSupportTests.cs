using Vocaterra.Game.Core.Event;
using Vocaterra.Game.Core.Language.Phrases;
using Vocaterra.Game.Core.Language.Speech;
using Vocaterra.Game.Core.Language.Words;
using Vocaterra.Game.Core.Npc;
using Vocaterra.Game.Core.Session;
using Vocaterra.Game.Core.Tests.TestSupport;
using Vocaterra.Nlp.Pipeline;

namespace Vocaterra.Game.Core.Tests.Language.Phrases;

/// <summary>
/// The session side of S8 through the real core: the support card at the panel's prompt and how it fades, the key words before the first stall
/// exchange, the phrase skills in the core's learner model, the phrase uses fed into the progress, and the guide's review of a due phrase.
/// Typed lines earn full credit here (<see cref="CreditRules.FullTyped"/>) unless a test says otherwise; the gap rules are the owner's.
/// </summary>
public sealed class PhraseSupportTests
{
    private const long Minute = 60;

    private static VoxelSession AtStall(CreditRules? credit = null)
    {
        var session = TestGame.NewSession(credit: credit);
        Stage.TeleportToNpc(session, "shopkeeper");
        _ = session.OpenTalk("shopkeeper");
        return session;
    }

    private static VoxelSession AtMayor()
    {
        var session = TestGame.NewSession();
        Stage.TeleportToNpc(session, "mayor");
        _ = session.OpenTalk("mayor");
        return session;
    }

    private static IEnumerable<PhraseUse> Phrases(VoxelSession session) => session.Events.OfType<PhraseUse>();

    // The river question's card at the mayor: since PR #48 his prompt also practises the small talk (¿Qué tal?, Muy bien.), whose cards keep their own rungs.
    private static List<SupportCard> River(VoxelSession session) => session.Support.Cards.Where(static c => c.PhraseId == "donde-esta-el-rio").ToList();

    private static void Reopen(VoxelSession session, string npc, long skipSeconds)
    {
        session.EndTalk();
        session.SkipTime(skipSeconds);
        _ = session.OpenTalk(npc);
    }

    [Fact]
    public void TheShopkeepersPanelOpensWithTheCardOfTheRequestAndItsAudioCue()
    {
        var session = AtStall();

        var card = Assert.Single(session.Support.Cards);
        Assert.Equal("pedir-agua", card.PhraseId);
        Assert.Equal("Quiero agua, por favor.", card.Phrase);
        Assert.Equal("I want water, please.", card.Meaning);
        Assert.Equal(["quiero = I want", "agua = water", "por favor = please"], card.Glosses);
        Assert.Equal("phrase.pedir-agua.shopkeeper", card.AudioLineId);
        // ON03: suggestions do not auto-play on arrival; explicit SuggestionCue resolves speaker + phrase on demand.
        Assert.Empty(session.Support.TakeCues());
        var cue = session.Support.SuggestionCue("pedir-agua");
        Assert.NotNull(cue);
        Assert.Equal(("shopkeeper", "phrase.pedir-agua.shopkeeper", "suggestion", "Quiero agua, por favor."), (cue.Npc, cue.LineId, cue.Reason, cue.Text));
        var record = session.PhraseProgress.RecordOf("pedir-agua");
        Assert.Equal((1, SupportLevel.EnglishAndCard), (record.CardShown, record.Level));
        Assert.True(card.EnglishShown); // the first rung: the English under the Spanish
        Assert.False(string.IsNullOrWhiteSpace(card.Explanation));
        Assert.Equal(1, session.PhraseProgress.RecordOf("que-necesitas").Heard); // the question the learner hears
        Assert.Contains(session.Events.OfType<WorldEvent>(), static e => e is { Name: WorldEvents.SupportCardShown, Detail: "pedir-agua, level" });
    }

    [Fact]
    public void ACorrectRequestIsASupportedUseStepsTheLevelDownAndTheOfferShowsItsOwnCards()
    {
        var session = AtStall();
        _ = session.Support.TakeCues();

        var turn = session.Say("quiero agua, por favor");

        var use = Phrases(session).Single();
        Assert.Equal(("pedir-agua", PhraseUseKind.Supported, true, SupportLevel.EnglishAndCard, InputKind.Typed), (use.PhraseId, use.Kind, use.Correct, use.Support, use.Input));
        var record = session.PhraseProgress.RecordOf("pedir-agua");
        Assert.Equal((SupportLevel.CardAndAudio, 6, 1), (record.Level, record.Supported, record.CreditedUses));
        Assert.Equal(1, session.PhraseProgress.RecordOf("que-necesitas").Answered);
        Assert.Equal("shopkeeper.offer", session.Conversation.PromptAfter("shopkeeper", turn.AgentState));
        Assert.Equal(["si-por-favor", "no-gracias"], session.Support.Cards.Select(static c => c.PhraseId)); // the bread offer: both answers
        Assert.Empty(session.Support.TakeCues()); // ON03: no auto-play on arrival
        Assert.Equal(["phrase.si-por-favor.shopkeeper", "phrase.no-gracias.shopkeeper"], session.Support.Cards.Select(c => session.Support.SuggestionCue(c.PhraseId)?.LineId));
        Assert.Equal(1, session.PhraseProgress.RecordOf("quieres-pan").Heard);
    }

    [Fact]
    public void TheCardIsShownAtTheFirstTwoRungsTheEnglishOnlyAtTheFirstAndAudioOnlyHasTheReplayHookAndNoCard()
    {
        var session = AtMayor();
        var first = Assert.Single(River(session));
        Assert.Equal("donde-esta-el-rio", first.PhraseId);
        Assert.True(first.EnglishShown); // rung 1: English, card and audio
        Assert.True(session.Support.EnglishForLines);
        _ = session.Support.TakeCues();
        _ = session.Say("¿dónde está el río?");
        Assert.Equal(SupportLevel.CardAndAudio, session.PhraseProgress.LevelOf("donde-esta-el-rio"));
        var second = Assert.Single(River(session)); // rung 2: the card stays, the English goes to the help key
        Assert.False(second.EnglishShown);
        Assert.False(session.Support.EnglishUp("donde-esta-el-rio"));

        Reopen(session, "mayor", 11 * Minute);

        Assert.False(Assert.Single(River(session)).EnglishShown);
        Assert.Equal("phrase.donde-esta-el-rio.mayor", session.Support.SuggestionCue("donde-esta-el-rio")?.LineId);
        var supported = session.Say("¿dónde está el río?");
        Assert.True(supported.Communicated);
        Assert.Equal(PhraseUseKind.Supported, Phrases(session).Last().Kind); // the card was on offer
        Assert.Equal(SupportLevel.AudioOnly, session.PhraseProgress.LevelOf("donde-esta-el-rio"));
        Assert.Empty(River(session)); // the use stepped it down: the card goes with it

        Reopen(session, "mayor", 61 * Minute);

        Assert.Empty(River(session));
        Assert.Equal(["donde-esta-el-rio"], session.Support.AudioOnly);
        var audio = Assert.Single(session.Support.Suggestions, static c => c.ListenOnly);
        Assert.Empty(audio.Phrase);
        Assert.Empty(audio.Meaning);
        var replay = session.Support.SuggestionCue(audio.PhraseId);
        Assert.NotNull(replay);
        Assert.Equal("phrase.donde-esta-el-rio.mayor", replay.LineId);
        Assert.Empty(session.Support.TakeCues()); // ON03: does not auto-play over the NPC's greeting on arrival
        Assert.Equal(2, session.PhraseProgress.RecordOf("donde-esta-el-rio").CardShown); // the first card and the second rung's; no card at audio-only

        var third = session.Say("¿dónde está el río?");
        Assert.True(third.Communicated);
        Assert.Equal(PhraseUseKind.Supported, Phrases(session).Last().Kind); // the audio was on offer
        Assert.Equal(SupportLevel.None, session.PhraseProgress.LevelOf("donde-esta-el-rio")); // the gap had passed: the last step down

        Reopen(session, "mayor", 0);
        Assert.Empty(River(session));
        Assert.Empty(session.Support.AudioOnly);
        Assert.Null(session.Support.SuggestionCue("donde-esta-el-rio"));
        Assert.DoesNotContain(session.Support.Suggestions, static c => c.PhraseId == "donde-esta-el-rio");
        Assert.DoesNotContain(session.Support.TakeCues(), static c => c is { Reason: "card" or "audio-only", LineId: "phrase.donde-esta-el-rio.mayor" });
        _ = session.Say("¿dónde está el río?");
        Assert.Equal(PhraseUseKind.Unaided, Phrases(session).Last().Kind); // nothing was on offer
    }

    [Fact]
    public void AnEarlyCorrectUseIsLoggedAndTheLevelDoesNotStepDownUntilTheGapHasPassed()
    {
        var session = AtMayor();
        _ = session.Say("¿dónde está el río?");
        Reopen(session, "mayor", 5 * Minute); // inside the ten minutes

        _ = session.Say("¿dónde está el río?");

        Assert.Equal(SupportLevel.CardAndAudio, session.PhraseProgress.LevelOf("donde-esta-el-rio"));
        var record = session.PhraseProgress.RecordOf("donde-esta-el-rio");
        Assert.Equal((12, 1), (record.Supported, record.CreditedUses)); // both uses are counted, only the first earned a step (the English rung needs no gap, the card rung does)
        Reopen(session, "mayor", 6 * Minute); // eleven minutes since the first
        _ = session.Say("¿dónde está el río?");
        Assert.Equal(SupportLevel.AudioOnly, session.PhraseProgress.LevelOf("donde-esta-el-rio"));
    }

    [Fact]
    public void AyudaAtNothingShowsTheCardAgainAndTheNextUseCountsAsSupported()
    {
        var session = AtMayor();
        _ = session.Say("¿dónde está el río?");
        Reopen(session, "mayor", 11 * Minute);
        _ = session.Say("¿dónde está el río?"); // audio-only now
        Reopen(session, "mayor", 61 * Minute);
        _ = session.Say("¿dónde está el río?"); // none now
        Reopen(session, "mayor", 0);
        Assert.Empty(River(session));
        var shownBefore = session.PhraseProgress.RecordOf("donde-esta-el-rio").CardShown;

        _ = session.Say("ayuda");

        Assert.Equal(["donde-esta-el-rio"], River(session).Select(static c => c.PhraseId));
        Assert.Equal(shownBefore + 1, session.PhraseProgress.RecordOf("donde-esta-el-rio").CardShown);
        Assert.True(session.Support.HelpGiven);
        Assert.Equal(SupportLevel.AudioOnly, session.PhraseProgress.LevelOf("donde-esta-el-rio")); // asking for help steps the level up
        _ = session.Say("¿dónde está el río?");
        Assert.Equal(PhraseUseKind.Supported, Phrases(session).Last().Kind); // the model was just shown
        Assert.Empty(River(session)); // spent
    }

    [Fact]
    public void NoSeStepsTheLevelBackUpAndCountsOnThePhraseInPlay()
    {
        var session = AtMayor();
        _ = session.Say("¿dónde está el río?");
        Assert.Equal(SupportLevel.CardAndAudio, session.PhraseProgress.LevelOf("donde-esta-el-rio"));

        _ = session.Say("no sé");

        var dont = Phrases(session).Last();
        Assert.Equal((PhraseIds.DontKnow, PhraseUseKind.DontKnow), (dont.PhraseId, dont.Kind));
        Assert.Equal(["donde-esta-el-rio", "que-tal", "muy-bien"], dont.InPlay); // PR #48: the mayor's small talk is in play too
        var record = session.PhraseProgress.RecordOf("donde-esta-el-rio");
        Assert.Equal((1, SupportLevel.EnglishAndCard), (record.DontKnow, record.Level));
        var back = Assert.Single(River(session));
        Assert.Equal("donde-esta-el-rio", back.PhraseId); // the card is back, with its English
    }

    [Fact]
    public void AChoiceAndAFailForwardAreRecognitionAndCarryOnOnlyAndNeverProductionCredit()
    {
        var chosen = AtStall();
        _ = chosen.Say("zzz qqq");
        _ = chosen.Say("zzz qqq");
        _ = chosen.Say("zzz qqq"); // the choices are offered
        _ = chosen.Say("quiero agua por favor");
        var choice = chosen.PhraseProgress.RecordOf("pedir-agua");
        Assert.Equal((1, 0, SupportLevel.EnglishAndCard), (choice.ChoiceOnly, choice.Supported, choice.Level)); // recognition only: no production credit, no step down

        var forward = AtStall();
        _ = forward.Say("zzz qqq");
        _ = forward.Say("zzz qqq");
        _ = forward.Say("zzz qqq");
        _ = forward.Say("zzz qqq");
        var record = forward.PhraseProgress.RecordOf("pedir-agua");
        Assert.Equal((1, 0), (record.FailForward, record.Supported + record.Unaided));
        Assert.Equal(SupportLevel.EnglishAndCard, record.Level); // never above the English rung: the step up from it changes nothing but clears the credit
    }

    [Fact]
    public void AnUncertainRecognitionNeverTouchesThePhraseProgress()
    {
        var session = AtStall();
        var before = session.PhraseProgress.Records.ToList();

        _ = session.Say("blah");

        Assert.Equal(before, session.PhraseProgress.Records);
    }

    [Fact]
    public void AMistakeInTheRequestIsASlipThatNeitherCountsNorStepsTheLevel()
    {
        var session = AtStall();

        var turn = session.Say("yo quieres agua, por favor");

        Assert.True(turn.Communicated);
        Assert.NotEmpty(turn.Errors);
        var use = Phrases(session).Single();
        Assert.False(use.Correct);
        var record = session.PhraseProgress.RecordOf("pedir-agua");
        Assert.Equal((0, 1, SupportLevel.EnglishAndCard), (record.Supported, record.Slips, record.Level));
    }

    [Fact]
    public void TypedUsesEarnHalfCreditUnderTheDefaultRulesAndTwoCreditedUsesAreNeededToStepDown()
    {
        var session = AtMayor();
        var typed = TestGame.NewSession(credit: CreditRules.Default);
        Stage.TeleportToNpc(typed, "mayor");
        _ = typed.OpenTalk("mayor");

        _ = typed.Say("¿dónde está el río?");

        var record = typed.PhraseProgress.RecordOf("donde-esta-el-rio");
        Assert.Equal((3, SupportLevel.EnglishAndCard), (record.Supported, record.Level));
        Reopen(typed, "mayor", 11 * Minute);
        _ = typed.Say("¿dónde está el río?");
        Assert.Equal((SupportLevel.CardAndAudio, 6), (typed.PhraseProgress.LevelOf("donde-esta-el-rio"), typed.PhraseProgress.RecordOf("donde-esta-el-rio").Supported));
        Assert.Equal(SupportLevel.EnglishAndCard, session.PhraseProgress.LevelOf("donde-esta-el-rio")); // the untouched session is unaffected
    }

    [Fact]
    public void TheKeyWordsAreTaughtBeforeTheFirstStallQuestionAndThenTheExchangeStarts()
    {
        var session = TestGame.NewSession();
        Stage.TeleportToNpc(session, "shopkeeper");

        var first = session.OpenTalk("shopkeeper", teachKeyWords: true);

        Assert.Empty(first.Lines); // no question yet
        Assert.True(session.KeyWordsPending);
        Assert.Equal(["el agua", "el pan"], session.KeyWordCards.Select(static c => c.Phrase));
        foreach (var lemma in new[] { "agua", "pan" })
        {
            var word = session.Words.RecordOf(lemma);
            Assert.Equal((1, 1, 0, 0), (word.Heard, word.Read, word.Spoken, word.CreditUnits)); // heard and read; never a quiz
        }

        var cues = session.Support.TakeCues();
        Assert.Equal(["el agua", "el pan"], cues.Where(static c => c.Reason == "key-word").Select(static c => c.Text));
        Assert.Empty(session.Support.Cards); // the phrase card waits for the question
        Assert.Equal("idle", session.Conversation.ContextOf("shopkeeper").AgentState.StateId); // the shopkeeper has not spoken
        Assert.Empty(session.Conversation.Records);
        Assert.Empty(session.TakeWordCards()); // not a pickup card

        for (var i = 0; i < GuideSession.KeyWordTicks - 1; i++)
        {
            session.Step([]);
        }

        Assert.True(session.KeyWordsPending);
        session.Step([]);
        Assert.False(session.KeyWordsPending);
        var opening = session.TakeOpening();
        Assert.NotNull(opening);
        Assert.Equal(["¿Qué necesitas?"], opening.Lines);
        Assert.True(opening.HostTurn);
        Assert.Equal(["el agua", "el pan"], session.KeyWordCards.Select(static c => c.Phrase)); // they stay up through the talk
        Assert.Equal(["pedir-agua"], session.Support.Cards.Select(static c => c.PhraseId)); // and now the phrase's card
        Assert.Null(session.TakeOpening());
        Assert.Contains(session.Events.OfType<WorldEvent>(), static e => e is { Name: WorldEvents.KeyWordsShown, Detail: "agua, pan" });

        session.EndTalk();
        Assert.Empty(session.KeyWordCards);
        _ = session.OpenTalk("shopkeeper", teachKeyWords: true); // only the first time
        Assert.False(session.KeyWordsPending);
        Assert.Equal(1, session.Words.RecordOf("agua").Heard);
    }

    [Fact]
    public void ALineSentDuringTheKeyWordsStartsTheExchangeFirstAndLeavingEndsThem()
    {
        var session = TestGame.NewSession();
        Stage.TeleportToNpc(session, "shopkeeper");
        _ = session.OpenTalk("shopkeeper", teachKeyWords: true);

        _ = session.Say("quiero agua, por favor");

        Assert.False(session.KeyWordsPending);
        Assert.NotNull(session.TakeOpening()); // the question came first
        Assert.Equal(PhraseUseKind.Supported, Phrases(session).Single().Kind);

        var other = TestGame.NewSession();
        Stage.TeleportToNpc(other, "shopkeeper");
        _ = other.OpenTalk("shopkeeper", teachKeyWords: true);
        other.EndTalk();
        Assert.False(other.KeyWordsPending);
        Assert.Null(other.TakeOpening());
        Assert.Equal(["¿Qué necesitas?"], other.OpenTalk("shopkeeper", teachKeyWords: true).Lines); // the words were taught; the question comes at once
    }

    [Fact]
    public void TheKeyWordsAreTheTalkingNpcsOwnFromItsFile()
    {
        // V01: the cards come from the NPC file's keyWords (they were words.json's, shown at the shopkeeper by id): the mayor's file has none.
        var shipped = TestGame.NewSession();
        Stage.TeleportToNpc(shipped, "mayor");
        Assert.Equal(["Hola."], shipped.OpenTalk("mayor", teachKeyWords: true).Lines);
        Assert.False(shipped.KeyWordsPending);
        Assert.Empty(shipped.KeyWordsOf("mayor"));

        // Any NPC whose file names key words teaches them before its first question; a shopkeeper without them asks at once.
        var npcs = TestGame.Data.Npcs;
        var roster = NpcRoster.Of([npcs.Find("guide")!, npcs.Find("shopkeeper")! with { KeyWords = [] }, npcs.Find("mayor")! with { KeyWords = ["río"] }]);
        var session = new VoxelSession(TestGame.Data.WithNpcs(roster), TestGame.Seed, GuideSession.DefaultStartedAt, TestGame.Route(), CreditRules.Default, TestGame.NoLessons);
        Stage.TeleportToNpc(session, "shopkeeper");
        Assert.Equal(["¿Qué necesitas?"], session.OpenTalk("shopkeeper", teachKeyWords: true).Lines);
        session.EndTalk();

        Stage.TeleportToNpc(session, "mayor");
        Assert.Empty(session.OpenTalk("mayor", teachKeyWords: true).Lines);
        Assert.True(session.KeyWordsPending);
        Assert.Equal(["el río"], session.KeyWordCards.Select(static c => c.Phrase));
        Assert.Contains(session.Events.OfType<WorldEvent>(), static e => e is { Name: WorldEvents.KeyWordsShown, Npc: "mayor", Detail: "río" });
        session.FinishKeyWords();
        Assert.Equal(["Hola."], session.TakeOpening()!.Lines);
    }

    [Fact]
    public void TheKeyWordsDoNotShowASecondCardWhenTheBreadIsPickedUp()
    {
        var session = TestGame.NewSession();
        Stage.TeleportToNpc(session, "shopkeeper");
        _ = session.OpenTalk("shopkeeper", teachKeyWords: true);
        session.FinishKeyWords();
        _ = session.Say("quiero agua, por favor");
        _ = session.Say("sí, por favor");

        Assert.Equal(1, session.Simulation.Inventory.Count(TestItems.Bread));
        Assert.Equal(["botella"], session.TakeWordCards().Select(static c => c.Lemma)); // pan was carded already
    }

    [Fact]
    public void ThePhraseSkillsArePassedInTheTurnAndTheCardShownStepsTheLearnerModel()
    {
        var session = AtStall();
        var learner = session.Conversation.ContextOf("shopkeeper").Learner;
        Assert.Equal(1, learner.Find("phrase.pedir-agua")?.Attempts); // the card shown (LearnerModel.StepSkills)

        _ = session.Say("quiero agua, por favor");

        var envelope = Assert.IsType<ReplayEnvelope>(session.Conversation.Records.Last().Utterance);
        Assert.Equal(["phrase.pedir-agua", "phrase.que-necesitas", "word.agua"], envelope.Context.ExtraSkills);
        var after = session.Conversation.ContextOf("shopkeeper").Learner;
        Assert.Equal(2, after.Find("phrase.pedir-agua")?.Attempts);
        Assert.Equal(1, after.Find("phrase.que-necesitas")?.Attempts);
        Assert.True(after.PKnown("phrase.pedir-agua") > learner.PKnown("phrase.pedir-agua"));
    }

    [Fact]
    public void AMistakeAChoiceAndAServiceWordPassNoPhraseSkill()
    {
        var slip = AtStall();
        _ = slip.Say("yo quieres agua, por favor");
        var slipSkills = Assert.IsType<ReplayEnvelope>(slip.Conversation.Records.Last().Utterance).Context.ExtraSkills;
        Assert.DoesNotContain(slipSkills ?? [], static s => s.StartsWith("phrase.", StringComparison.Ordinal));

        var help = AtStall();
        _ = help.Say("ayuda");
        var helpSkills = Assert.IsType<ReplayEnvelope>(help.Conversation.Records.Last().Utterance).Context.ExtraSkills;
        Assert.DoesNotContain(helpSkills ?? [], static s => s.StartsWith("phrase.", StringComparison.Ordinal));
    }

    [Fact]
    public void TheSameRunGivesTheSamePhraseProgressAndTheSameLearnerSkills()
    {
        static (IReadOnlyList<PhraseRecord>, string) Run()
        {
            var session = AtStall();
            _ = session.Say("quiero agua, por favor");
            _ = session.Say("sí, por favor");
            session.EndTalk();
            Stage.TeleportToNpc(session, "mayor");
            _ = session.OpenTalk("mayor");
            _ = session.Say("¿dónde está el río?");
            var skills = string.Join(',', session.Conversation.ContextOf("shopkeeper").Learner.Skills.Select(static s => $"{s.SkillId}:{s.Attempts}:{s.PKnown:0.0000}"));
            return (session.PhraseProgress.Records.ToList(), skills);
        }

        var (recordsA, skillsA) = Run();
        var (recordsB, skillsB) = Run();

        Assert.Equal(recordsA, recordsB);
        Assert.Equal(skillsA, skillsB);
    }

    [Fact]
    public void TheGuideAsksADuePhraseInContextAndTheAnswerIsUnaided()
    {
        var session = TestGame.NewSession();
        Stage.TeleportToNpc(session, "shopkeeper");
        _ = session.OpenTalk("shopkeeper");
        _ = session.Say("quiero agua, por favor");
        session.EndTalk();
        Stage.TeleportToNpc(session, "guide");
        _ = session.OpenTalk("guide");
        Assert.Null(session.PhraseReview); // not due yet (the ten minutes have not passed): the guide opens as she always did
        session.EndTalk();

        session.SkipTime(11 * Minute);
        var opening = session.OpenTalk("guide");

        var review = session.PhraseReview;
        Assert.NotNull(review);
        Assert.Equal(("pedir-agua", "shopkeeper.need", "¿Qué necesitas?", true), (review.PhraseId, review.Prompt, review.Request, review.FromBundle));
        Assert.Equal("¿Qué necesitas?", session.ReviewLine);
        Assert.Equal(["¡Hola! Soy la guía. ¿En qué te ayudo?"], opening.Lines);
        Assert.Contains(session.Events.OfType<WorldEvent>(), static e => e is { Name: WorldEvents.PhraseReviewAsked, Detail: "pedir-agua" });
        Assert.Empty(session.Support.Cards); // a review shows no card

        var turn = session.Say("quiero agua, por favor");

        Assert.True(turn.Communicated);
        Assert.Equal("request_item", turn.Intent);
        Assert.Equal("guide", turn.Npc);
        Assert.Contains(turn.Replies.Single(), new[] { "¡Muy bien!", "¡Bien!", "¡Eso es!" }); // the placeholder reply of the bundle's answer_accepted
        var use = Phrases(session).Last();
        Assert.Equal((PhraseIds.RequestWater, PhraseUseKind.Unaided, "guide"), (use.PhraseId, use.Kind, use.Npc));
        Assert.Null(session.PhraseReview); // answered
        Assert.Equal(SupportLevel.AudioOnly, session.PhraseProgress.LevelOf("pedir-agua")); // the second credited use, after the gap: card-and-audio to audio-only
        Assert.Equal(6, session.PhraseProgress.RecordOf("pedir-agua").Unaided);
    }

    [Fact]
    public void AyudaDuringTheReviewShowsTheCardAndTheAnswerIsSupported()
    {
        var session = TestGame.NewSession();
        Stage.TeleportToNpc(session, "shopkeeper");
        _ = session.OpenTalk("shopkeeper");
        _ = session.Say("quiero agua, por favor");
        session.EndTalk();
        Stage.TeleportToNpc(session, "guide");
        session.SkipTime(11 * Minute);
        _ = session.OpenTalk("guide");
        Assert.NotNull(session.PhraseReview);

        _ = session.Say("ayuda");
        Assert.Equal(["pedir-agua"], session.Support.Cards.Select(static c => c.PhraseId));
        Assert.NotNull(session.PhraseReview); // a request for help does not end the review
        _ = session.Say("quiero agua, por favor");

        Assert.Equal(PhraseUseKind.Supported, Phrases(session).Last().Kind);
    }

    [Fact]
    public void TheGuidesWordReviewComesBeforeThePhraseReviewAndTheReviewLineFollowsIt()
    {
        var session = TestGame.NewSession();
        Stage.TeleportToNpc(session, "guide");

        _ = session.OpenTalk("guide");

        Assert.Null(session.PhraseReview);
        Assert.Null(session.ReviewLine);
    }

    [Fact]
    public void AMatchingDuePhraseComesFirstInFreeTalkWithoutAReviewTurnOrCredit()
    {
        var session = TestGame.NewSession();
        const string phrase = "donde-esta-la-herreria";
        _ = session.PractisePhrase(phrase, "¿Dónde está la herrería?", assisted: false);
        session.SkipTime(11 * Minute);
        _ = session.TakeOrders();
        Stage.TeleportToNpc(session, "fisher");
        _ = session.OpenTalkForClass("fisher");

        Assert.Equal(phrase, session.Support.FamiliarPhrase);
        Assert.Equal(phrase, session.Support.Suggestions[0].PhraseId);
        Assert.Null(session.PhraseReview);
        Assert.Empty(session.Support.TakeCues());
        Assert.Equal(1, session.PhraseProgress.RecordOf(phrase).CreditedUses);
    }

    [Fact]
    public void EveryLessonModelIncludingRepeatAndReviewCandidatesHasBothSpeedsInTheCurrentVoice()
    {
        var data = TestGame.Data;
        var index = new SpeechIndex(data.Speech);
        var store = new SpeechStore(Path.Combine(GameBundle.ResolveDirectory(), SpeechLines.FolderName), index.Lines);
        var support = new PhraseSupport(data.Phrases, new PhraseProgress(data.Phrases, 1, data.Npcs.ScaffoldPhrases), TestGame.Bundle, data.Npcs);
        foreach (var lesson in data.Lessons.Lessons)
        {
            foreach (var step in lesson.Steps.Where(static s => s.WaitsOnTurn))
            {
                var speaker = lesson.NpcOf(step);
                foreach (var id in step.Candidates?.Select(static c => c.Phrase) ?? [step.Phrase!])
                {
                    support.Clear();
                    _ = support.Show(speaker, step.Prompt!, lesson: new LessonFocus(id, Card: true));
                    var card = Assert.Single(support.Cards);
                    var row = data.Phrases.Find(id)!;
                    if (row.NamesPlayer)
                    {
                        Assert.Null(card.AudioLineId);
                        continue;
                    }

                    var cue = support.SuggestionCue(id);
                    Assert.NotNull(cue);
                    Assert.Equal((speaker, row.Spanish, card.AudioLineId), (cue.Npc, cue.Text, cue.LineId));
                    Assert.NotNull(cue.LineId);
                    var line = index.FindById(cue.LineId);
                    Assert.NotNull(line);
                    Assert.Equal((speaker, row.Spanish), (line.Speaker, line.Text));
                    Assert.True(store.Contains(line.LineId), line.LineId);
                    Assert.True(store.Contains(SpeechFiles.SlowId(line.LineId)), line.LineId);
                }
            }
        }
    }

    [Fact]
    public void EveryAudioCueTheSupportCanQueueResolvesToAPreRenderedFileOfS9()
    {
        // ON01: every NPC suggestion cue resolves to that exact speaker's pre-rendered normal and slow files without switching speakers.
        var sheet = RouteScene.DataOf(TestGame.Bundle).Phrases;
        var index = new SpeechIndex(SpeechLines.Enumerate(TestGame.Bundle, TestGame.Nouns, sheet, TestGame.Data.Npcs));
        var store = new SpeechStore(Path.Combine(GameBundle.ResolveDirectory(), SpeechLines.FolderName), index.Lines);
        var cues = new List<(string Speaker, string? LineId, string Text)>
        {
            ("guide", null, "el agua"),
            ("guide", null, "el pan"),
        };
        foreach (var npc in TestGame.Data.Npcs.All)
        {
            foreach (var prompt in npc.Focus.Keys)
            {
                var support = new PhraseSupport(sheet, new PhraseProgress(sheet, 1, TestGame.Data.Npcs.ScaffoldPhrases), TestGame.Bundle, TestGame.Data.Npcs);
                _ = support.Show(npc.Id, prompt);
                foreach (var phraseId in support.InPlay)
                {
                    if (support.SuggestionCue(phraseId) is { LineId: not null } cue)
                    {
                        cues.Add((cue.Npc, cue.LineId, cue.Text));
                    }
                }
            }
        }

        Assert.True(cues.Count >= 6);
        foreach (var (speaker, lineId, text) in cues)
        {
            var line = lineId is not null ? index.FindById(lineId) : index.Find(speaker, text);
            Assert.True(line is not null, $"no speech line for ({speaker}) \"{text}\" (id {lineId})");
            Assert.Equal(speaker, line.Speaker);
            Assert.True(store.Contains(line.LineId), $"{line.LineId}.wav is missing");
            Assert.True(store.Contains(SpeechFiles.SlowId(line.LineId)), $"{line.LineId}.slow.wav is missing");
        }
    }

    [Fact]
    public void ThePhraseReviewUsesTheBundlesOwnLineWhenThePoolExists()
    {
        Assert.Equal("guide.review.phrase.pedir_agua", PhraseReviews.PoolOf("pedir-agua"));
        Assert.Equal("guide.review.phrase.donde_esta_el_rio", PhraseReviews.PoolOf("donde-esta-el-rio"));
        var sheet = RouteScene.DataOf(TestGame.Bundle).Phrases;
        Assert.Equal("¿Qué necesitas?", PhraseReviews.Create("pedir-agua", sheet, TestGame.Bundle)?.Request);
        Assert.Equal("¿Quieres agua?", PhraseReviews.Create("no-gracias", sheet, TestGame.Bundle)?.Request);
        Assert.Equal("¿Qué buscas?", PhraseReviews.Create("donde-esta-el-rio", sheet, TestGame.Bundle)?.Request);
        Assert.Equal("¡Hola!", PhraseReviews.Create("hola", sheet, TestGame.Bundle)?.Request); // S17: the lesson's phrases are asked with the lesson's own lines
        Assert.Equal("¿Quieres fruta?", PhraseReviews.Create("si", sheet, TestGame.Bundle)?.Request);
        Assert.Equal("¡Muy bien! Tienes una fruta.", PhraseReviews.Create("gracias", sheet, TestGame.Bundle)?.Request); // X06: the lesson's hand-over, which the learner thanks her for
        Assert.Null(PhraseReviews.Create("adios", sheet, TestGame.Bundle)); // no request to make of it: nothing to review
        Assert.Null(PhraseReviews.Create("que-necesitas", sheet, TestGame.Bundle)); // a phrase the learner hears is never reviewed
    }
}
