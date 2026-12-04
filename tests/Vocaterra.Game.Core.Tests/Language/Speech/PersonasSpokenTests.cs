using Vocaterra.Game.Core.Session;
using Vocaterra.Game.Core.Tests.Language.Lessons;
using Vocaterra.Game.Core.Tests.TestSupport;
using Xunit.Abstractions;

namespace Vocaterra.Game.Core.Tests.Language.Speech;

/// <summary>
/// The phrases Personas asks the learner to say (Z11, lesson 8), spoken: Kokoro says each at its step and Vosk hears it through the worker at the step's prompt (the round trip every content milestone
/// runs once). The new words must be heard: queremos, tenemos, necesitamos, tengo que, hay. A word the recognizer cannot hear would fail here; it would go to the learner's hearing side or to a
/// typed-only variant. Skipped without the models.
/// </summary>
[Collection("speech models")]
public sealed class PersonasSpokenTests(ITestOutputHelper output)
{
        private static readonly (string Step, string Spoken, string Intent, string MustHear)[] Said =
    [
        ("p1-want", "Queremos pan y agua.", "state_want", "queremos"),
        ("p1-have", "Tenemos fruta.", "state_have", "tenemos"),
        ("p2-need", "Necesitamos monedas.", "state_want", "necesitamos"),
        ("p2-must", "Tengo que comprar pan.", "state_obligation", "comprar"),
        ("p4-hay", "¿Hay pan?", "ask_availability", "pan"),
    ];

    [ModelFact(needsKokoro: true)]
    [Trait(TestSpeed.Trait, TestSpeed.Slow)]
    public void PersonasPhrasesAreHeardWordForWordAtTheirSteps()
    {
        foreach (var (stepId, spoken, intent, mustHear) in Said)
        {
            using var session = PersonasLessonTests.AtStep(stepId);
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
