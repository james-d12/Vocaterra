using Vocaterra.Game.Core.Event;
using Vocaterra.Game.Core.Language.Phrases;
using Vocaterra.Game.Core.Language.Words;
using Vocaterra.Game.Core.Session;
using Vocaterra.Game.Core.Tests.TestSupport;
using Xunit.Abstractions;

namespace Vocaterra.Game.Core.Tests.Language.Speech;

/// <summary>Speak a lesson's answer through Kokoro and Vosk at the actual teacher and prompt.</summary>
[Collection("speech models")]
public sealed class LessonQaSpokenTests(ITestOutputHelper output)
{
    [ModelFact(needsKokoro: true)]
    [Trait(TestSpeed.Trait, TestSpeed.Slow)]
    public void TheTeacherHearsTheWholeAnswerIncludingTheWordsBeingTaught()
    {
        var failures = new List<string>();
        ExpectAnswer(failures, "first-class", "q4-yes");
        ExpectAnswer(failures, "en-la-tienda", "s1-how", "Estoy bien, ¿y tú?");
        ExpectAnswer(failures, "el-pueblo", "r2-seek");
        ExpectAnswer(failures, "el-pueblo", "r9-going");
        // This review's second candidate uses a different prompt than the usual farewell.
        ExpectAnswer(failures, "como-es", "c6-review", due: "adios");
        Assert.True(failures.Count == 0, string.Join(Environment.NewLine, failures));
    }

    [ModelFact(needsKokoro: true)]
    [Trait(TestSpeed.Trait, TestSpeed.Slow)]
    public void TheSpokenRecapHearsBothAnswersWithoutAskingLunaToRepeatOrChangingHerConversation()
    {
        using var session = TestGame.NewSessionWithShippedLessons();
        var lesson = session.Lessons.Book.Find("first-words")!;
        SessionSkip.ToLesson(session, lesson.Id, lesson.Steps.Count - 1);
        _ = session.OpenTalk("guide");
        var before = session.Conversation.RecordCount;
        Assert.True(session.StartWorker().WaitUntilReady((int)HangGuard.Scale(60000)));
        foreach (var line in new[] { "Bien, gracias.", "Otra vez, por favor." })
        {
            _ = session.SubmitSpeak(line);
            var turn = Drain(session).Turn!;
            Assert.True(turn.AnswerAccepted, $"Expected '{line}', heard '{turn.Line}' at {turn.Confidence}");
            Assert.Equal(InputKind.Spoken, turn.Input);
            Assert.Empty(turn.HostEvents);
            Assert.Empty(turn.GuideLines);
            Assert.True(session.Lessons.Continue());
        }

        Assert.Equal(before, session.Conversation.RecordCount);
        Assert.Null(session.Lessons.CurrentCheck);
    }

    // Run explicitly with scripts/test.sh project Vocaterra.Game.Core.Tests --filter 'Category=Benchmark&FullyQualifiedName~LessonQaSpokenTests'.
    [ModelFact(needsKokoro: true)]
    [Trait(TestSpeed.Category, TestSpeed.Benchmark)]
    public void EveryLessonAcceptsItsSpokenModelsAtTheQaStartPoint()
    {
        var failures = new List<string>();
        foreach (var lesson in TestGame.Data.Lessons.Lessons)
        {
            foreach (var step in lesson.Steps.Where(static step => step.WaitsOnTurn))
            {
                ExpectAnswer(failures, lesson.Id, step.Id);
            }
        }

        Assert.True(failures.Count == 0, string.Join(Environment.NewLine, failures));
    }

    private void ExpectAnswer(List<string> failures, string lessonId, string stepId, string? model = null, string? due = null)
    {
        var lesson = TestGame.Data.Lessons.Find(lessonId)!;
        var index = lesson.Steps.ToList().FindIndex(step => step.Id == stepId);
        using var session = new VoxelSession(TestGame.BreadData, TestGame.Seed, GuideSession.DefaultStartedAt, TestGame.Route(), CreditRules.FullTyped);
        SessionSkip.ToLesson(session, lesson.Id, index);
        if (due is not null)
        {
            session.PhraseProgress.Restore([new PhraseRecord(due, SupportLevel.CardAndAudio, CreditedUses: 1, LastCreditedAt: 1, LastCreditedSession: 0)]);
        }

        _ = session.OpenTalk(lesson.NpcOf(lesson.Steps[index]));
        Assert.Equal(stepId, session.Lessons.Current?.Id);
        var current = session.Lessons.Current!;
        if (due is not null)
        {
            Assert.Equal(due, current.Phrase);
        }

        // The spoken example is a full answer. The single syllable “Sí” can be heard as “sé”.
        if (lessonId == "first-class" && stepId == "q4-yes")
        {
            model = "Sí, es agua.";
        }

        var spoken = model ?? session.Phrases.Find(current.Phrase!)!.Spanish;
        Assert.True(session.StartWorker().WaitUntilReady((int)HangGuard.Scale(60000)), HangGuard.Hung("the worker was not ready", 60000));
        _ = session.SubmitSpeak(spoken);
        var turn = Drain(session).Turn!;
        var completed = session.Lessons.OutcomesOf(lesson.Id).Contains((stepId, StepOutcome.Done));
        var detail = $"{lesson.Id}/{stepId} [{turn.Prompt}] said '{spoken}', heard '{turn.Line}' ({turn.Confidence:0.00}), {turn.Intent} [{string.Join(", ", turn.Errors.Select(static e => e.Tag))}], completed={completed}";
        output.WriteLine(detail);
        if (!turn.Communicated || turn.Errors.Count != 0 || turn.Prompt != current.Prompt || !completed || Words(turn.Line) != Words(spoken))
        {
            failures.Add(detail);
        }
    }

    private static string Words(string line) => new(line.ToLowerInvariant().Where(static c => !char.IsPunctuation(c)).ToArray());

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
