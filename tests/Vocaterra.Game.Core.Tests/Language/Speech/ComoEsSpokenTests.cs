using Vocaterra.Game.Core.Session;
using Vocaterra.Game.Core.Tests.Language.Lessons;
using Vocaterra.Game.Core.Tests.TestSupport;
using Xunit.Abstractions;

namespace Vocaterra.Game.Core.Tests.Language.Speech;

/// <summary>
/// The phrases ¿Cómo es? asks the learner to say (Z11, lesson 9), spoken: Kokoro says each at its step and Vosk hears it through the worker at the step's prompt (the round trip every content milestone
/// runs once). The new words must be heard: gusta, mucho, manzana, grande, roja. A word the recognizer cannot hear would fail here; it would go to the learner's hearing side or to a typed-only
/// variant. Skipped without the models.
/// </summary>
[Collection("speech models")]
public sealed class ComoEsSpokenTests(ITestOutputHelper output)
{
        private static readonly (string Step, string Spoken, string Intent, string MustHear)[] Said =
    [
        ("c2-like", "Me gusta la manzana.", "state_like", "gusta"),
        ("c2-much", "Me gusta mucho.", "state_like", "mucho"),
        ("c3-big", "La manzana es grande.", "describe", "grande"),
        ("c3-want", "Quiero una manzana roja, por favor.", "request_item", "roja"),
        ("c4-plan", "Voy a buscar agua.", "state_action", "agua"),
    ];

    [ModelFact(needsKokoro: true)]
    [Trait(TestSpeed.Trait, TestSpeed.Slow)]
    public void ComoEsPhrasesAreHeardWordForWordAtTheirSteps()
    {
        foreach (var (stepId, spoken, intent, mustHear) in Said)
        {
            using var session = ComoEsLessonTests.AtStep(stepId);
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
