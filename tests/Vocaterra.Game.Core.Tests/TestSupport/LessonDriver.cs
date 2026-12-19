using System.Globalization;
using Vocaterra.Game.Core.Event;
using Vocaterra.Game.Core.Language.Lessons;
using Vocaterra.Game.Core.Npc;
using Vocaterra.Game.Core.Session;

namespace Vocaterra.Game.Core.Tests.TestSupport;

/// <summary>
/// Drives the shipped lesson the way a learner who does everything right would, step by step, for the tests of the whole lesson (S17): the runner's own calls
/// (<see cref="LessonRunner.Continue"/>, <see cref="LessonRunner.Pick"/>), a typed line for a repeat or answer step, and the world event a <c>do</c> step waits for.
/// </summary>
internal static class LessonDriver
{
    public static void SkipPractice(VoxelSession session)
    {
        while (session.Lessons.Engaged)
        {
            if (session.Lessons.Current is { Checks.Count: > 0 })
            {
                // A multi-speaker lesson can finish at another NPC. Answer there, then return to the caller's conversation.
                var original = session.CurrentNpc;
                if (session.Lessons.CurrentNpc is { } teacher && (!session.TalkOpen || original != teacher))
                {
                    session.EndTalk();
                    Stage.TeleportToNpc(session, teacher);
                    _ = session.OpenTalkForClass(teacher);
                }

                _ = DoStep(session);
                if (original != session.CurrentNpc)
                {
                    session.EndTalk();
                    Stage.TeleportToNpc(session, original);
                    _ = session.OpenTalk(original);
                }

                return;
            }

            Assert.True(session.Lessons.Skip());
        }
    }

    public static void AnswerChecks(VoxelSession session)
    {
        var runner = session.Lessons;
        while (runner.CurrentCheck is { } check)
        {
            if (check.Spoken)
            {
                Assert.True(session.Say(check.Answers[0]).AnswerAccepted);
            }
            else
            {
                Assert.True(runner.Pick(check.Correct));
            }

            Assert.True(runner.Continue());
        }
    }

    /// <summary>One step as the driver did it: the step's id and type, the line the learner sent (if any) and how the step ended.</summary>
    /// <param name="Id">The step's id.</param>
    /// <param name="Type">The wire name of its type.</param>
    /// <param name="Sent">What the learner typed, or <see langword="null"/>.</param>
    /// <param name="Outcome">How it ended.</param>
    /// <param name="Shown">The lines the guide showed for the turn (her reply, any repeat), in order.</param>
    public sealed record Done(string Id, string Type, string? Sent, StepOutcome Outcome, IReadOnlyList<string> Shown, GuideTurn? Turn = null);

    /// <summary>The line the learner types for a step: the phrase's Spanish for a repeat or answer step.</summary>
    /// <param name="session">The session.</param>
    /// <param name="step">The step.</param>
    public static string LineFor(VoxelSession session, LessonStep step) =>
        session.Phrases.Find(step.Phrase!)!.Spanish.TrimEnd('.');

    /// <summary>Does the step in progress the way a learner who gets it right would, and returns what happened.</summary>
    /// <param name="session">The session, with the panel open on the guide and the lesson engaged.</param>
    public static Done DoStep(VoxelSession session)
    {
        var runner = session.Lessons;
        if (runner.AtPause)
        {
            Assert.True(runner.Continue());
        }

        var step = runner.Current ?? throw new InvalidOperationException("No lesson step is in progress.");
        var lessonId = runner.Active!.Id;
        var before = runner.OutcomesOf(lessonId).Count;
        string? sent = null;
        IReadOnlyList<string> shown = [];
        GuideTurn? turn = null;
        AnswerChecks(session);
        switch (step.Type)
        {
            case LessonStepType.Listen:
                Assert.True(runner.Pick(step.Correct));
                Assert.True(runner.Continue());
                break;
            case LessonStepType.Repeat:
            case LessonStepType.Answer:
            case LessonStepType.Review: // the step as resolved to the candidate it asks (X06): its phrase is the one asked
                sent = LineFor(session, step);
                turn = session.Say(sent);
                shown = turn.GuideLines;
                break;
            case LessonStepType.Do:
                session.LogEvent(new WorldEvent(session.CurrentTick, session.StoredTime.UnixSeconds, step.Event!, null, step.Detail));
                break;
            default:
                Assert.True(runner.Continue());
                break;
        }

        if (runner.AtPause)
        {
            Assert.True(runner.Continue());
        }

        // The step ends; a review step after it that has nothing due is skipped at once (X06), so its outcome may follow.
        var outcomes = runner.OutcomesOf(lessonId);
        Assert.True(outcomes.Count > before, $"the step '{step.Id}' did not end");
        Assert.All(outcomes.Skip(before + 1), o => Assert.True(o.Outcome == StepOutcome.Skipped || runner.Book.Find(lessonId)!.Steps.Single(s => s.Id == o.StepId).Type == LessonStepType.Do && o.Outcome == StepOutcome.Done, $"{o.StepId} did not end by itself")); // a do step whose pickup the bag holds ends at once (V23a)
        return new Done(step.Id, LessonStepTypes.Of(step.Type), sent, outcomes[before].Outcome, shown, turn);
    }

    /// <summary>Does every step until the lesson is completed (or a limit is reached) and returns each step as it went.</summary>
    /// <param name="session">The session, with the panel open on the guide.</param>
    /// <param name="lessonId">The lesson to run.</param>
    public static IReadOnlyList<Done> CompleteAll(VoxelSession session, string lessonId = "first-words")
    {
        if (session.Lessons.StatusOf(lessonId) != LessonStatus.InProgress)
        {
            Assert.True(session.Lessons.Start(lessonId));
        }

        var steps = new List<Done>();
        for (var guard = 0; session.Lessons.StatusOf(lessonId) == LessonStatus.InProgress && guard < 200; guard++)
        {
            steps.Add(DoStep(session));
        }

        Assert.Equal(LessonStatus.Completed, session.Lessons.StatusOf(lessonId));
        Assert.True(steps.Count < 200, string.Create(CultureInfo.InvariantCulture, $"the lesson did not end after {steps.Count} steps"));
        return steps;
    }
}
