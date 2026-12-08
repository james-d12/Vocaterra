using Vocaterra.Game.Core.Language.Speech;
using Vocaterra.Game.Core.Language.Words;
using Vocaterra.Game.Core.Npc;
using Vocaterra.Game.Core.Session;
using Vocaterra.Game.Core.Tests.TestSupport;
using Vocaterra.Game.Core.Worlds;
using Vocaterra.Nlp.Core.Audio;
using Vocaterra.Nlp.Core.Prompts;
using Vocaterra.Nlp.Core.Stages;
namespace Vocaterra.Game.Core.Tests.Language.Speech;

/// <summary>
/// Z02b, the player's name to the recognizer: a spoken turn at a prompt that allows <c>ask_name</c> gives the recognizer a grammar holding «me llamo {player}» and
/// «soy {player}»; a turn at a prompt that does not allow it gives none; the free-talk open decode gets no grammar at all. A recognizer scripted by mode stands in for Vosk,
/// which the model tests cover, so the name's round trip here is the grammar's contents and the line the scripted recognizer hears.
/// </summary>
[Collection("speech models")]
public sealed class NameHostPhrasesTests
{
    private static readonly PcmClip Clip = PcmClip.FromSamples(new short[1600]);

    // Hears one line at a constrained request and another at an open one; keeps every request it was given.
    private sealed class Hears(string constrained, string open) : IWordRecognizer
    {
        public List<RecognitionRequest> Requests { get; } = [];

        public string ModelHash => "test-model";

        public AsrResult Recognize(PcmClip clip, RecognitionRequest request)
        {
            Requests.Add(request);
            var line = request.Mode == RecognitionMode.Constrained ? constrained : open;
            var words = line.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select((w, i) => new AsrWord(w, i * 0.3, (i * 0.3) + 0.25, 0.9)).ToList();
            return new AsrResult(line, [new AsrHypothesis(line, 1.0)], words, 1.0, ModelHash, request.Mode);
        }
    }

    private static VoxelSession AtNpc(string npc, IWordRecognizer recognizer, string? player = null)
    {
        var data = player is null ? TestGame.Data : TestGame.Data.ForPlayer(player);
        var session = new VoxelSession(data, TestGame.Seed, GuideSession.DefaultStartedAt, TestGame.Route(), CreditRules.FullTyped, TestGame.NoLessons);
        _ = session.TakeOrders(); // the orders are taken: this test is not about their offer (issue #54)
        Stage.TeleportToNpc(session, npc);
        _ = session.OpenTalk(npc);
        session.Conversation.AttachSpeech(new SpokenUtteranceEvaluator(TestGame.Bundle, recognizer));
        return session;
    }

    private static GuideTurn Speak(VoxelSession session, string npc, GuideScene? scene = null) =>
        session.Conversation.SaySpoken(npc, Clip, scene ?? new GuideScene(TestGame.ViewpointOf(session)), session.StoredTime, session.Simulation.ComputeStateDigest());

    private static RecognitionRequest Constrained(Hears recognizer) => recognizer.Requests.Single(static r => r.Mode == RecognitionMode.Constrained);

    [Theory]
    [InlineData("Sam")]
    [InlineData("Ana")]
    public void ATurnAtAPromptThatAllowsAskNameGivesTheRecognizerTheNameInItsGrammar(string player)
    {
        var recognizer = new Hears("me llamo " + player.ToLowerInvariant(), string.Empty);
        using var session = AtNpc("smith", recognizer, player);

        var turn = Speak(session, "smith");

        Assert.Contains("ask_name", TestGame.Bundle.Prompts["smith.open"].AllowedIntentIds);
        var grammar = Constrained(recognizer).GrammarPhrases;
        Assert.Contains("me llamo " + player.ToLowerInvariant(), grammar);
        Assert.Contains("soy " + player.ToLowerInvariant(), grammar);
        Assert.Equal("ask_name", turn.Intent); // the name the recognizer heard is read as the introduction it is
    }

    [Fact]
    public void ATurnAtAPromptThatDoesNotAllowAskNameGivesTheRecognizerNoName()
    {
        var prompt = TestGame.Bundle.Prompts["smith.receive"]; // Z06d: every free-talk prompt allows ask_name; the order's receiving prompt does not
        Assert.DoesNotContain("ask_name", prompt.AllowedIntentIds);
        var recognizer = new Hears("quiero pan", string.Empty);
        using var session = AtNpc("smith", recognizer);

        _ = Speak(session, "smith", new GuideScene(TestGame.ViewpointOf(session)) { PromptOverride = "smith.receive" });

        var grammar = Constrained(recognizer).GrammarPhrases;
        Assert.DoesNotContain("me llamo sam", grammar);
        Assert.DoesNotContain("soy sam", grammar);
    }

    [Fact]
    public void TheFreeTalkOpenDecodeHasNoGrammarAndTheNameStaysOutOfIt()
    {
        const string line = "mañana voy a comprar pan";
        var recognizer = new Hears(string.Empty, line);
        using var session = AtNpc("smith", recognizer);

        var turn = Speak(session, "smith");

        Assert.True(turn.HeardOpen);
        Assert.Empty(recognizer.Requests.Single(static r => r.Mode == RecognitionMode.Open).GrammarPhrases);
    }

    [Fact]
    public void TheHostPhrasesAreBuiltOnceAndOnlyAtAPromptThatAllowsAskName()
    {
        var smith = TestGame.Bundle.Prompts["smith.open"];
        Assert.Equal(["me llamo Sam", "soy Sam"], SpokenUtteranceEvaluator.HostPhrasesFor(smith, PlayerNames.Default));
        Assert.Equal(["me llamo Ana", "soy Ana"], SpokenUtteranceEvaluator.HostPhrasesFor(smith, "Ana"));
        Assert.Empty(SpokenUtteranceEvaluator.HostPhrasesFor(TestGame.Bundle.Prompts["smith.receive"], PlayerNames.Default));
    }
}
