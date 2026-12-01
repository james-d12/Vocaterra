using Vocaterra.Game.Core.Session;
using Vocaterra.Game.Core.Tests.Language.Lessons;
using Vocaterra.Game.Core.Tests.TestSupport;
using Xunit.Abstractions;

namespace Vocaterra.Game.Core.Tests.Language.Speech;

/// <summary>
/// The phrases lesson 3, «Tengo y necesito» (Z04), asks the learner to say, spoken: Kokoro says each at its step and Vosk hears it through the worker at the step's prompt, with the negation the phrase has
/// (the transcript has no punctuation: «No, no tengo agua.» is heard as «no no tengo agua»). Skipped without the models.
/// </summary>
[Collection("speech models")]
public sealed class TengoNecesitoSpokenTests(ITestOutputHelper output)
{
    private static readonly (string Step, string Spoken, string Intent, bool Negated)[] Said =
    [
        ("t0-what", "Es madera.", "name_object", false),
        ("t0-want", "Quiero madera, por favor.", "state_want", false),
        ("t1-have-wood", "Sí, tengo madera.", "state_have", false),
        ("t1-no-water", "No tengo agua.", "state_have", true),
        ("t2-chain-1", "Tengo madera.", "state_have", false),
        ("t2-chain-2", "Tengo madera y fruta.", "state_have", false),
        ("t2-chain-3", "Tengo madera y fruta, pero no tengo agua.", "state_have", true),
        ("t3-need", "Necesito agua.", "state_want", false),
        ("t3-need-wood", "No, gracias.", "deny", false),
        ("t4-ask", "¿Tienes agua?", "state_have", false),
        ("t4-slower", "Más despacio, por favor.", "ask_slower", false),
        ("t5-build", "Necesito agua, pero no tengo agua.", "state_want", true),
        ("t5-thanks", "Gracias.", "thank", false),
    ];

    [ModelFact(needsKokoro: true)]
    [Trait(TestSpeed.Trait, TestSpeed.Slow)]
    public void TheClassesPhrasesAreHeardAtTheirSteps()
    {
        foreach (var (stepId, spoken, intent, negated) in Said)
        {
            using var session = TengoNecesitoLessonTests.AtStep(stepId, "Sam");
            Assert.True(session.StartWorker().WaitUntilReady((int)HangGuard.Scale(60000)), HangGuard.Hung("the worker was not ready", 60000));

            _ = session.SubmitSpeak(spoken);
            var turn = Drain(session).Turn!;

            output.WriteLine($"{stepId}: said '{spoken}', heard '{turn.Line}' ({turn.Confidence:0.00}) -> {turn.Intent}{(turn.Negated ? " (negated)" : string.Empty)}, errors [{string.Join(", ", turn.Errors.Select(static e => e.Tag))}]");
            Assert.Equal(intent, turn.Intent);
            Assert.Equal(negated, turn.Negated);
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
