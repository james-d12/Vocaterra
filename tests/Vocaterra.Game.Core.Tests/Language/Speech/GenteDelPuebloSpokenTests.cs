using Vocaterra.Game.Core.Session;
using Vocaterra.Game.Core.Tests.Language.Lessons;
using Vocaterra.Game.Core.Tests.TestSupport;
using Xunit.Abstractions;

namespace Vocaterra.Game.Core.Tests.Language.Speech;

/// <summary>
/// The phrases Gente del pueblo asks the learner to say (Z10, lesson 7), spoken: Kokoro says each at its step and Vosk hears it through the worker at the step's prompt (the round trip every
/// content milestone runs once). The new words must be heard: llamo, herrero, quiere (the third person next to quiero), llamas, hacha. A word the recognizer cannot hear would fail here; it would
/// go to the learner's hearing side or to a typed-only variant. Skipped without the models.
/// </summary>
[Collection("speech models")]
public sealed class GenteDelPuebloSpokenTests(ITestOutputHelper output)
{
    private static readonly (string Step, string Spoken, string Intent, string MustHear)[] Said =
    [
        ("g1-name", "Me llamo Mateo.", "ask_name", "llamo"),
        ("g2-who", "Es el herrero.", "name_object", "herrero"),
        ("g3-what", "Domingo quiere madera.", "state_want", "quiere"),
        ("g4-name", "¿Cómo te llamas?", "ask_name", "llamas"),
        ("g4-nice", "Mucho gusto.", "greet", "gusto"),
        ("g5-want", "Quiero el hacha, por favor.", "state_want", "hacha"),
        ("g5-order", "Sí, por favor.", "confirm", "favor"),
        ("g5-plan", "Voy a buscar madera.", "state_action", "madera"),
        ("g6-thanks", "Gracias.", "thank", "gracias"),
        ("g6-bye", "Adiós.", "farewell", "adiós"),
    ];

    [ModelFact(needsKokoro: true)]
    [Trait(TestSpeed.Trait, TestSpeed.Slow)]
    public void GenteDelPueblosPhrasesAreHeardWordForWordAtTheirSteps()
    {
        foreach (var (stepId, spoken, intent, mustHear) in Said)
        {
            using var session = GenteDelPuebloLessonTests.AtStep(stepId);
            Assert.True(session.StartWorker().WaitUntilReady((int)HangGuard.Scale(60000)), HangGuard.Hung("the worker was not ready", 60000));

            _ = session.SubmitSpeak(spoken);
            var turn = Drain(session).Turn!;

            output.WriteLine($"{stepId}: said '{spoken}', heard '{turn.Line}' ({turn.Confidence:0.00}) -> {turn.Intent}, errors [{string.Join(", ", turn.Errors.Select(static e => e.Tag))}]");
            Assert.Equal(intent, turn.Intent);
            Assert.True(turn.Communicated, stepId);
            Assert.Empty(turn.Errors);
            Assert.Contains(mustHear, turn.Line, StringComparison.OrdinalIgnoreCase);
            Assert.NotEqual(stepId, session.Lessons.Current?.Id); // the step is done
        }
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
