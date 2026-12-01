using Vocaterra.Game.Core.Session;
using Vocaterra.Game.Core.Tests.Language.Lessons;
using Vocaterra.Game.Core.Tests.TestSupport;
using Xunit.Abstractions;

namespace Vocaterra.Game.Core.Tests.Language.Speech;

/// <summary>
/// The phrases lesson 1, «Hola» (Z03), asks the learner to say, spoken: Kokoro says each at its step and Vosk hears it through the worker at the step's prompt (the round
/// trip every content milestone runs once). The name steps are said with the default player's name (Sam), which the model knows and the game adds to the grammar (Z02b).
/// Skipped without the models.
/// </summary>
[Collection("speech models")]
public sealed class HolaSpokenTests(ITestOutputHelper output)
{
    private static readonly (string Step, string Spoken, string Intent)[] Said =
    [
        ("h3-say-hello", "Hola.", "greet"),
        ("h5-your-name", "Me llamo Sam.", "ask_name"),
        ("h7-how", "Bien, gracias.", "state_wellbeing"),
        ("h8-ask-how", "¿Qué tal?", "ask_wellbeing"),
        ("h11-again", "Otra vez, por favor.", "ask_repeat"),
        ("h14-introduce", "Hola, me llamo Sam.", "ask_name"),
        ("h15-bye", "Adiós.", "farewell"),
    ];

    [ModelFact(needsKokoro: true)]
    [Trait(TestSpeed.Trait, TestSpeed.Slow)]
    public void HolasPhrasesAreHeardAtTheirSteps()
    {
        foreach (var (stepId, spoken, intent) in Said)
        {
            using var session = HolaLessonTests.AtStep(stepId, "Sam");
            Assert.True(session.StartWorker().WaitUntilReady((int)HangGuard.Scale(60000)), HangGuard.Hung("the worker was not ready", 60000));

            _ = session.SubmitSpeak(spoken);
            var turn = Drain(session).Turn!;

            output.WriteLine($"{stepId}: said '{spoken}', heard '{turn.Line}' ({turn.Confidence:0.00}) -> {turn.Intent}, errors [{string.Join(", ", turn.Errors.Select(static e => e.Tag))}]");
            Assert.Equal(intent, turn.Intent);
            Assert.True(turn.Communicated, stepId);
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
