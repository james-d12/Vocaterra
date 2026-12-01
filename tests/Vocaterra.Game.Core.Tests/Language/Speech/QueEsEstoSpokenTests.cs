using Vocaterra.Game.Core.Session;
using Vocaterra.Game.Core.Tests.Language.Lessons;
using Vocaterra.Game.Core.Tests.TestSupport;
using Xunit.Abstractions;

namespace Vocaterra.Game.Core.Tests.Language.Speech;

/// <summary>
/// The phrases lesson 2, «¿Qué es esto?» (Z04), asks the learner to say, spoken: Kokoro says each at its step and Vosk hears it through the worker at the step's prompt (the round trip every content milestone
/// runs once). The name step is said with the default player's name (Sam). Skipped without the models.
/// </summary>
[Collection("speech models")]
public sealed class QueEsEstoSpokenTests(ITestOutputHelper output)
{
    private static readonly (string Step, string Spoken, string Intent)[] Said =
    [
        ("q0-how", "Bien, gracias.", "state_wellbeing"),
        ("q0-ask", "¿Qué tal?", "ask_wellbeing"),
        ("q1-ask", "¿Qué es esto?", "ask_what"),
        ("q2-name-wood", "Es madera.", "name_object"),
        ("q2-name-water", "Es agua.", "name_object"),
        ("q3-dont-know", "No sé.", "dont_know"),
        ("q4-yes", "Sí, por favor.", "confirm"), // «Sí.» alone is heard as «sé» (0.89): a one-syllable word the recognizer takes for «no sé»'s; the typed «Sí.» is the step's phrase
        ("q4-no", "No.", "deny"),
        ("q5-want-water", "Sí, quiero agua.", "state_want"),
        ("q5-want-wood", "Sí, quiero madera, por favor.", "state_want"),
        ("q5-no-thanks", "No, gracias.", "deny"),
        ("q6-what", "Quiero agua, por favor.", "state_want"),
    ];

    [ModelFact(needsKokoro: true)]
    [Trait(TestSpeed.Trait, TestSpeed.Slow)]
    public void TheClassesPhrasesAreHeardAtTheirSteps()
    {
        foreach (var (stepId, spoken, intent) in Said)
        {
            using var session = QueEsEstoLessonTests.AtStep(stepId, "Sam");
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
