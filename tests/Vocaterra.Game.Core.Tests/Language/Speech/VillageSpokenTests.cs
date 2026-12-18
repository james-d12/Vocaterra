using Vocaterra.Game.Core.Session;
using Vocaterra.Game.Core.Tests.Language.Lessons;
using Vocaterra.Game.Core.Tests.TestSupport;
using Xunit.Abstractions;

namespace Vocaterra.Game.Core.Tests.Language.Speech;

/// <summary>
/// The phrases El pueblo asks the learner to say (village-plan V10), spoken: Kokoro says each at its step and Vosk hears it through the worker at the step's prompt
/// (the round trip every content milestone runs once, village-plan section 4). A word the recognizer cannot hear would fail here; it would go to the learner's hearing
/// side or to a typed-only variant. Skipped without the models.
/// </summary>
[Collection("speech models")]
public sealed class VillageSpokenTests(ITestOutputHelper output)
{
    private static readonly (string Step, string Spoken, string Intent)[] Said =
    [
        ("r2-seek", "Necesito monedas, pero no tengo.", "state_want"),
        ("r3-buy", "Sí, quiero comprar pan.", "state_want"),
        ("r4-order", "Sí, por favor.", "confirm"),
        ("r6-where", "¿Dónde está la panadería?", "ask_directions"),
        ("r8-right", "Gracias.", "thank"),
        ("r9-going", "Voy a la panadería del pueblo.", "state_action"),
        ("r10-plan", "Voy a comprar pan.", "state_action"),
        ("r11-bye", "Adiós.", "farewell"),
    ];

    [ModelFact(needsKokoro: true)]
    [Trait(TestSpeed.Trait, TestSpeed.Slow)]
    public void ElPueblosPhrasesAreHeardAtTheirSteps()
    {
        foreach (var (stepId, spoken, intent) in Said)
        {
            using var session = ElPuebloLessonTests.AtStep(stepId);
            Assert.True(session.StartWorker().WaitUntilReady((int)HangGuard.Scale(60000)), HangGuard.Hung("the worker was not ready", 60000));

            _ = session.SubmitSpeak(spoken);
            var turn = Drain(session).Turn!;

            output.WriteLine($"{stepId}: said '{spoken}', heard '{turn.Line}' ({turn.Confidence:0.00}) -> {turn.Intent}, errors [{string.Join(", ", turn.Errors.Select(static e => e.Tag))}]");
            Assert.Equal(intent, turn.Intent);
            Assert.True(turn.Communicated, stepId);
            Assert.Empty(turn.Errors);
            Assert.NotEqual(stepId, session.Lessons.Current?.Id); // the step is done
        }
    }

    [ModelFact(needsKokoro: true)]
    [Trait(TestSpeed.Trait, TestSpeed.Slow)]
    public void RosaHearsTheFullRequestAtHerOfferAndAfterTheRoomIsGiven()
    {
        using var session = TestGame.NewSession();
        Assert.True(session.StartWorker().WaitUntilReady((int)HangGuard.Scale(60000)), HangGuard.Hung("the worker was not ready", 60000));
        Stage.TeleportToNpc(session, "innkeeper");
        _ = session.OpenTalk("innkeeper");
        _ = session.Say("me llamo Sam");
        foreach (var prompt in new[] { "innkeeper.offer", "innkeeper.given" })
        {
            const string line = "quiero una habitación por favor";
            _ = session.SubmitSpeak(line);
            var turn = Drain(session).Turn!;
            output.WriteLine($"{prompt} heard '{turn.Line}' ({turn.Confidence:0.00}) -> {turn.Intent}");
            Assert.Equal(prompt, turn.Prompt);
            Assert.Equal(line, turn.Line);
            Assert.Equal("request_item", turn.Intent);
            Assert.Equal("habitación", turn.Slots["item"]);
            Assert.True(turn.Communicated);
            Assert.False(turn.FailForward);
            Assert.True(session.LodgingGiven);
            Assert.Equal(prompt == "innkeeper.offer", turn.HostEvents.Contains("innkeeper.room"));
        }
    }

    [ModelFact(needsKokoro: true)]
    [Trait(TestSpeed.Trait, TestSpeed.Slow)]
    public void ShortLessonRequestsAreHeardAtTheirLivePrompts()
    {
        foreach (var id in new[] { "una-botella", "tres-frutas", "un-pan", "vendo-madera", "diez-monedas" })
        {
            using var session = TestGame.NewSessionWithShippedLessons();
            Stage.CountBookBefore(session, id);
            var lesson = session.Lessons.Book.Find(id)!;
            Stage.TeleportToNpc(session, lesson.Npc);
            _ = session.OpenTalk(lesson.Npc);
            _ = session.Say("Sí.");
            Assert.Equal(id, session.Lessons.Active?.Id);
            Assert.True(session.StartWorker().WaitUntilReady((int)HangGuard.Scale(60000)));
            while (session.Lessons.Current is { } step)
            {
                if (!step.WaitsOnTurn)
                {
                    _ = LessonDriver.DoStep(session);
                    continue;
                }

                var phrase = session.Phrases.Find(step.Phrase!)!;
                _ = session.SubmitSpeak(phrase.Spanish);
                var turn = Drain(session).Turn!;
                output.WriteLine($"{id}/{step.Id}: {phrase.Spanish} -> {turn.Line} ({turn.Intent})");
                Assert.True(turn.Communicated, $"{id}/{step.Id} heard {turn.Line}");
                Assert.NotEqual(step.Id, session.Lessons.Current?.Id);
            }
        }
    }

    [ModelFact(needsKokoro: true)]
    [Trait(TestSpeed.Trait, TestSpeed.Slow)]
    public void AskingAboutThePlotAloudOffersOnlyTheFreeStake()
    {
        using var session = TestGame.NewSessionWithShippedLessons();
        Stage.TeleportToNpc(session, "mayor");
        _ = session.OpenTalk("mayor");
        Assert.False(session.LandOffered);
        Assert.True(session.StartWorker().WaitUntilReady((int)HangGuard.Scale(60000)));
        _ = session.SubmitSpeak("¿Cuánto cuesta el terreno?");
        var turn = Drain(session).Turn!;
        Assert.True(session.LandOffered, $"Heard {turn.Line} as {turn.Intent}");
        Assert.Contains("free", Assert.Single(turn.EnglishNotes), StringComparison.Ordinal);
        Assert.Null(session.OwnedPlot);
    }

    private static AppliedTurn Drain(VoxelSession session)
    {
        var deadline = HangGuard.DeadlineAfter(120000);
        while (true)
        {
            if (session.Collect().FirstOrDefault() is { } applied)
            {
                return applied;
            }

            Assert.False(HangGuard.Passed(deadline), HangGuard.Hung("The turn did not come back", 120_000));
            Thread.Sleep(5);
        }
    }
}
