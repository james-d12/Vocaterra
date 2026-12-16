using Vocaterra.Game.Core.Content;
using Vocaterra.Game.Core.Event;
using Vocaterra.Game.Core.Language.Speech;
using Vocaterra.Game.Core.Language.Words;
using Vocaterra.Game.Core.Npc;
using Vocaterra.Game.Core.Save;
using Vocaterra.Game.Core.Session;
using Vocaterra.Game.Core.Tests.TestSupport;
using Vocaterra.Nlp.Asr;
using Vocaterra.Nlp.Core.Audio;
using Vocaterra.Nlp.Core.Prompts;
using Vocaterra.Nlp.Core.Stages;

namespace Vocaterra.Game.Core.Tests.Npc;

/// <summary>
/// The innkeeper Rosa (Y06): she offers the room when the first talk opens, «sí» or asking for it takes it (the host event <c>innkeeper.room</c>, the kind
/// <c>grant_lodging</c>), «no sé» or two misses give it anyway (her <c>patience</c>, D-game-27), «No, gracias» leaves the offer open, and a later visit says
/// goodnight and grants nothing again. Every test drives a talk turn of the shipped bundle on the shipped scene.
/// </summary>
public sealed class InnkeeperTests
{
    private const string Offer = "innkeeper.offer";
    private const string Given = "innkeeper.given";

    private static VoxelSession AtTheCounter()
    {
        var session = TestGame.NewSession();
        Stage.TeleportToNpc(session, "innkeeper");
        return session;
    }

    // Z06c: Rosa's first talk asks the name before the offer; this is the session at her offer, the name answered.
    private static VoxelSession AtTheOffer()
    {
        var session = AtTheCounter();
        _ = session.OpenTalk("innkeeper");
        _ = session.Say("me llamo Sam");
        return session;
    }

    private static int Granted(VoxelSession session) => session.Events.OfType<WorldEvent>().Count(static e => e.Name == WorldEvents.LodgingGranted);

    [Fact]
    public void Given_TheFirstTalk_When_ItOpens_Then_RosaAsksTheNameThenOffersTheRoomAndGivesNothingYet()
    {
        var session = AtTheCounter();

        var opening = session.OpenTalk("innkeeper");

        Assert.True(opening.HostTurn);
        Assert.Equal(["¡Hola! Soy Rosa. ¿Cómo te llamas?"], opening.Lines);
        Assert.Equal("innkeeper.meet", opening.Prompt);
        Assert.False(session.LodgingGiven);

        var turn = session.Say("me llamo Sam");

        Assert.Equal("idle", turn.AgentState);
        Assert.Equal(["¡Mucho gusto! ¿Quieres una habitación?"], turn.Replies);
        Assert.Equal(Offer, session.Conversation.PromptOf("innkeeper"));
        Assert.False(session.LodgingGiven);
        Assert.Equal(0, Granted(session));
    }

    [Theory]
    [InlineData("sí")]
    [InlineData("sí, por favor")]
    [InlineData("Sí, quiero")]
    [InlineData("claro")]
    [InlineData("de acuerdo")]
    [InlineData("¡Hola, Rosa! Quiero una habitación, por favor.")]
    [InlineData("¿Hay habitaciones?")]
    [InlineData("Quiero una habitación, por favor.")]
    [InlineData("Una habitación, por favor.")]
    [InlineData("¿Hay una habitación?")]
    [InlineData("quiero una cama")]
    public void Given_TheOffer_When_ThePlayerAcceptsOrAsksForTheRoom_Then_LodgingIsGivenOnceAndTheAgentIsInTheGivenState(string line)
    {
        var session = AtTheOffer();

        var turn = session.Say(line);

        Assert.True(turn.Communicated);
        Assert.Equal("given", turn.AgentState);
        Assert.Contains("innkeeper.room", turn.HostEvents);
        Assert.True(session.LodgingGiven);
        Assert.Equal(1, Granted(session));
        Assert.Contains(turn.Replies, static r => r.Contains("gratis", StringComparison.Ordinal));
        Assert.Equal(Given, session.Conversation.PromptOf("innkeeper"));
    }

    [Theory]
    [InlineData("quiero por favor")]
    [InlineData("quiero un por favor")]
    [InlineData("quiero hola por favor")]
    [InlineData("hola")]
    [InlineData("no, gracias")]
    [InlineData("no quiero una habitación")]
    [InlineData("quiero pan por favor")]
    [InlineData("¿Hay agua?")]
    [InlineData("ayuda")]
    public void RepeatingAPartialRequestOrUnrelatedTurnNeverTakesTheRoom(string line)
    {
        using var session = AtTheOffer();
        for (var attempt = 0; attempt < 3; attempt++)
        {
            var turn = session.Say(line);
            Assert.False(turn.FailForward);
            Assert.DoesNotContain("innkeeper.room", turn.HostEvents);
            Assert.False(session.LodgingGiven);
            Assert.Equal(Offer, session.Conversation.PromptOf("innkeeper"));
        }

        Assert.Equal(0, Granted(session));
        Assert.Contains("innkeeper.room", session.Say("sí, por favor").HostEvents);
        Assert.Equal(1, Granted(session));
    }

    [Theory]
    [InlineData("innkeeper.meet")]
    [InlineData(Offer)]
    [InlineData(Given)]
    public void EveryInnGrammarCanHearTheRoomAndBedPhrases(string promptId)
    {
        var bundle = TestGame.Bundle;
        var prompt = bundle.Prompts[promptId];
        var grammar = bundle.AnswerSets[prompt.AnswerSetId].GrammarPhrases(bundle.Language);
        foreach (var row in TestGame.Data.Phrases.PhrasesAt(Offer))
        {
            foreach (var phrase in row.Texts)
            {
                Assert.Contains(GrammarBuilder.NormalizePhrase(phrase), grammar);
            }
        }

        Assert.Contains("sí por favor", grammar);
        Assert.Contains("no gracias", grammar);
    }

    [Theory]
    [InlineData("quiero hola por favor", 0.89)]
    [InlineData("quiero un por favor", 0.94)]
    [InlineData("quiero por favor", 1.0)]
    [InlineData("quiero una habitación por favor", 0.2)]
    public void TheMisheardRequestGetsARetryWithoutGrantingTheRoomOrCreditingAGreeting(string heard, double confidence)
    {
        using var session = AtTheOffer();
        var words = heard.Split(' ').Select((w, i) => new AsrWord(w, i * 0.3, (i * 0.3) + 0.25, confidence)).ToList();
        var asr = new AsrResult(heard, [new AsrHypothesis(heard, 1.0)], words, 1.0, "test-model", RecognitionMode.Constrained);
        session.Conversation.AttachSpeech(new SpokenUtteranceEvaluator(TestGame.Bundle, new ScriptedWordRecognizer(asr)));
        var clip = PcmClip.FromSamples(new short[1600]);
        var scene = new GuideScene(TestGame.ViewpointOf(session));
        _ = session.Say("quiero por favor");
        for (var attempt = 0; attempt < 2; attempt++)
        {
            var turn = session.Conversation.SaySpoken("innkeeper", clip, scene, session.StoredTime, session.Simulation.ComputeStateDigest());
            Assert.False(turn.Communicated, $"Partial input was accepted as {turn.Intent} in {turn.AgentState}, events {string.Join(", ", turn.HostEvents)}");
            Assert.True(turn.Uncertain);
            Assert.False(turn.FailForward);
            Assert.DoesNotContain("innkeeper.room", turn.HostEvents);
            Assert.Equal(Offer, session.Conversation.PromptOf("innkeeper"));
        }
    }

    [Fact]
    public void Given_TheOffer_When_ThePlayerSaysNoSe_Then_TheRoomIsGivenAtOnce()
    {
        var session = AtTheOffer();

        var turn = session.Say("no sé");

        Assert.True(turn.FailForward);
        Assert.Equal("given", turn.AgentState);
        Assert.True(session.LodgingGiven);
        Assert.Equal(1, Granted(session));
    }

    [Fact]
    public void Given_TheOffer_When_ThePlayerSaysNoSe_Then_TheFailForwardIsCreditedToTheRoomPhraseNotToTheWaterPhrase()
    {
        var session = AtTheOffer();

        _ = session.Say("no sé");

        var forward = Assert.Single(session.Events.OfType<PhraseUse>(), static u => u.Kind == PhraseUseKind.FailForward);
        Assert.Equal("quiero-una-habitacion", forward.PhraseId);
        Assert.DoesNotContain(session.Events.OfType<PhraseUse>(), static u => u.PhraseId == "pedir-agua");
    }

    [Fact]
    public void Given_TheOffer_When_TheLearnerMissesTwice_Then_PatienceGivesTheRoomAnyway()
    {
        var session = AtTheOffer();

        var first = session.Say("zzz qqq");
        Assert.False(first.FailForward);
        Assert.False(session.LodgingGiven);

        var second = session.Say("azul");

        Assert.True(second.FailForward);
        Assert.Contains(second.FollowUp!, static line => line.Contains("Tu cama", StringComparison.Ordinal));
        Assert.True(session.LodgingGiven);
        Assert.Equal(1, Granted(session));
        Assert.Equal("given", second.AgentState);
        Assert.Equal(new NpcPatienceRule(2, 1, "innkeeper.give", Offer, true), TestGame.Data.Npcs.Find("innkeeper")!.Patience);
    }

    [Fact]
    public void Given_ANoThanks_When_TheTalkEndsAndOpensAgain_Then_TheOfferIsStillOpenAndYesTakesIt()
    {
        var session = AtTheOffer();

        var turn = session.Say("No, gracias.");

        Assert.Equal("idle", turn.AgentState);
        Assert.False(session.LodgingGiven);
        session.EndTalk();

        var again = session.OpenTalk("innkeeper");
        Assert.False(again.HostTurn); // the second talk opens with the prompt's own text
        Assert.Equal(["¿Quieres una habitación?"], again.Lines);
        Assert.Equal(Offer, again.Prompt);

        _ = session.Say("sí");
        Assert.True(session.LodgingGiven);
        Assert.Equal(1, Granted(session));
    }

    [Fact]
    public void Given_TheRoomGiven_When_ThePlayerComesBackAndSaysYesAgain_Then_RosaSaysGoodnightAndNothingIsGrantedTwice()
    {
        var session = AtTheOffer();
        _ = session.Say("sí");
        session.EndTalk();

        var again = session.OpenTalk("innkeeper");
        Assert.Equal(["Buenas noches."], again.Lines);
        Assert.Equal(Given, again.Prompt);
        var turn = session.Say("sí");
        var greeting = session.Say("buenas noches");

        Assert.DoesNotContain("innkeeper.room", turn.HostEvents);
        Assert.DoesNotContain("innkeeper.room", greeting.HostEvents);
        Assert.Equal("given", greeting.AgentState);
        Assert.Equal(1, Granted(session));
        Assert.True(session.LodgingGiven);
    }

    [Fact]
    public void Given_TheRoomGiven_When_TheGameIsSavedAndLoaded_Then_LodgingAndRosasStateSurvive()
    {
        var session = AtTheOffer();
        _ = session.Say("sí");
        session.EndTalk();

        var loaded = SaveGame.Load(SaveGame.Save(session), TestGame.Data, TestGame.Route, credit: CreditRules.FullTyped, bumpSession: false);

        Assert.True(loaded.LodgingGiven);
        Assert.Equal(Given, loaded.Conversation.PromptOf("innkeeper"));
    }

    [Fact]
    public void Given_TheShippedBundle_When_ItIsValidated_Then_NoProblemNamesTheInnkeeper()
    {
        var problems = GameDataValidator.Validate(TestGame.Data);

        Assert.DoesNotContain(problems, static p => p.Contains("innkeeper", StringComparison.Ordinal) || p.Contains("innkeeper.offer", StringComparison.Ordinal) || p.Contains("innkeeper.given", StringComparison.Ordinal));
        var npc = TestGame.Data.Npcs.Find("innkeeper")!;
        Assert.Equal("Posadera", npc.Label);
        Assert.Equal(NpcEffectKind.GrantLodging, TestGame.Data.HostEvents.Of("innkeeper", "innkeeper.room").Kind);
        Assert.Equal("innkeeper", TestGame.Data.Npcs.Ids[^1]);
    }
}
