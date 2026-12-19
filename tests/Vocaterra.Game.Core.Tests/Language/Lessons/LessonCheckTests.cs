using Vocaterra.Game.Core.Event;
using Vocaterra.Game.Core.Items;
using Vocaterra.Game.Core.Language.Words;
using Vocaterra.Game.Core.Save;
using Vocaterra.Game.Core.Session;
using Vocaterra.Game.Core.Tests.TestSupport;

namespace Vocaterra.Game.Core.Tests.Language.Lessons;

public sealed class LessonCheckTests
{
    [Fact]
    public void SilenceWeakSpeechAndButtonsCannotCompleteASpokenCheck()
    {
        using var session = TestGame.NewSessionWithShippedLessons();
        var lesson = session.Lessons.Book.Find("first-words")!;
        SessionSkip.ToLesson(session, lesson.Id, lesson.Steps.Count - 1);
        _ = session.OpenTalk("guide");
        var runner = session.Lessons;
        var check = runner.CurrentCheck!;
        var model = check.Answers[0];
        foreach (var line in new[] { "", model })
        {
            var weak = check.Grade("guide", "digest", line, InputKind.Spoken, line.Length == 0 ? 1 : 0.2);
            Assert.True(weak.Uncertain);
            Assert.True(runner.AnswerCheck(check, weak));
            Assert.Equal(session.Locale.Ui("micFailed"), runner.View!.Hint);
            Assert.False(runner.Continue());
        }

        Assert.False(runner.AnswerCheck(check, check.Grade("guide", "digest", model, InputKind.Button)));
        Assert.False(runner.Continue());
        var answer = check.Grade("guide", "digest", "BIEN GRACIAS", InputKind.Spoken, 1);
        Assert.True(runner.AnswerCheck(check, answer));
        Assert.True(runner.Continue());
        Assert.False(runner.AnswerCheck(check, answer));
        Assert.False(runner.Continue());
    }

    [Fact]
    public void EveryLessonOpensInQaAtItsFirstStepAndAtItsFinalCheckWithTheRightSpeaker()
    {
        foreach (var lesson in TestGame.Data.Lessons.Lessons)
        {
            using var start = TestGame.NewSessionWithShippedLessons();
            SessionSkip.ToLesson(start, lesson.Id, 0);
            _ = start.OpenTalk(lesson.Npc);
            Assert.Equal(lesson.Steps[0].Id, start.Lessons.Current?.Id);
            Assert.True(start.Lessons.Engaged, lesson.Id);
            Assert.Throws<InvalidOperationException>(() => SessionSkip.ToLesson(start, lesson.Id, 0));

            using var session = TestGame.NewSessionWithShippedLessons();
            var runner = session.Lessons;
            var recap = lesson.Steps[^1];
            Assert.Equal(2, recap.Checks.Count);
            SessionSkip.ToLesson(session, lesson.Id, lesson.Steps.Count - 1);
            _ = session.OpenTalk(lesson.NpcOf(recap));
            Assert.True(runner.Engaged, lesson.Id);
            Assert.Equal(recap.Id, runner.Current?.Id);
            var before = runner.OutcomesOf(lesson.Id).Count;
            foreach (var check in recap.Checks)
            {
                Assert.Equal(check, runner.CurrentCheck);
                Assert.False(runner.View!.CanSkip);
                Assert.Empty(runner.View.RecapLines);
                Assert.Contains(check.Question, runner.View.English, StringComparison.Ordinal);
                Assert.False(runner.Pick(-1));
                Assert.False(runner.Pick(check.Options.Count));
                var wrong = (check.Correct + 1) % check.Options.Count;
                if (check.Spoken)
                {
                    Assert.Empty(runner.View.Options);
                    Assert.True(runner.View.WaitsOnTurn);
                    Assert.False(runner.Pick(check.Correct));
                    for (var miss = 0; miss < 3; miss++)
                    {
                        Assert.False(session.Say(check.Options[wrong]).AnswerAccepted);
                        Assert.Contains(check.Answers[0], runner.View.Hint, StringComparison.Ordinal);
                        Assert.False(runner.Continue());
                        Assert.False(runner.Skip());
                    }

                    Assert.True(session.Say(check.Answers[^1]).AnswerAccepted);
                    Assert.False(runner.View.WaitsOnTurn);
                    Assert.True(runner.View.CanContinue);
                }
                else
                {
                    Assert.True(runner.Pick(wrong));
                    Assert.Contains(check.Help, runner.View.Hint, StringComparison.Ordinal);
                    Assert.False(runner.Continue());
                    Assert.True(runner.Pick(check.Correct));
                    Assert.Contains(check.Options[check.Correct], runner.View.Hint, StringComparison.Ordinal);
                }

                Assert.False(runner.Pick(check.Correct));
                Assert.True(runner.Continue());
                Assert.Equal(before, runner.OutcomesOf(lesson.Id).Count);
                Assert.False(runner.IsDone(lesson.Id));
            }

            Assert.Null(runner.CurrentCheck);
            Assert.Equal(recap.English, runner.View!.English);
            Assert.False(runner.Skip());
            Assert.True(runner.Continue());
            Assert.True(runner.IsDone(lesson.Id));
        }
    }

    [Fact]
    public void QaCanEnterEveryIntermediateStepWithoutACompetingOffer()
    {
        var failures = new List<string>();
        foreach (var lesson in TestGame.Data.Lessons.Lessons)
        {
            for (var index = 1; index < lesson.Steps.Count - 1; index++)
            {
                using var session = new VoxelSession(TestGame.BreadData, TestGame.Seed, GuideSession.DefaultStartedAt, TestGame.Route(), CreditRules.FullTyped);
                var step = lesson.Steps[index];
                SessionSkip.ToLesson(session, lesson.Id, index);
                _ = session.OpenTalk(lesson.NpcOf(step));
                if (step.Event == WorldEvents.OrderDelivered)
                {
                    Assert.Equal(step.Id, session.Lessons.Current?.Id);
                    Assert.NotNull(session.HandOverGoods());
                    Assert.NotEqual(step.Id, session.Lessons.Current?.Id);
                }
                else if (session.Lessons.Current?.Id != step.Id || !session.Lessons.Engaged)
                {
                    failures.Add($"{lesson.Id}/{step.Id} opened on {session.Lessons.Current?.Id}, engaged={session.Lessons.Engaged}");
                }
                else if (step.Event == WorldEvents.ItemGiven)
                {
                    _ = session.Say(step.At == "baker" ? "Quiero dos panes, por favor." : "Quiero pan, por favor.");
                    Assert.NotEqual(step.Id, session.Lessons.Current?.Id);
                }
                else if (step.Id == "c5-river")
                {
                    Assert.Equal(1, session.Simulation.Inventory.Count(ItemId.Bottle));
                }
            }
        }

        Assert.Empty(failures);
    }

    [Fact]
    public void SavedQuestionAndSummaryResumeWithoutRepeatingAnsweredChecks()
    {
        using var session = TestGame.NewSessionWithShippedLessons();
        var lesson = session.Lessons.Book.Find("first-class")!;
        SessionSkip.ToLesson(session, lesson.Id, lesson.Steps.Count - 1);
        _ = session.OpenTalk("guide");
        Assert.True(session.Say(session.Lessons.CurrentCheck!.Answers[0]).AnswerAccepted);
        Assert.True(session.Lessons.Continue());
        session.EndTalk();

        using var second = Reload(session);
        _ = second.OpenTalkForClass("guide");
        Assert.Equal(2, second.Lessons.View?.CheckNumber);
        Assert.False(second.Lessons.Continue());
        LessonDriver.AnswerChecks(second);
        second.EndTalk();

        using var summary = Reload(second);
        _ = summary.OpenTalkForClass("guide");
        Assert.Null(summary.Lessons.CurrentCheck);
        Assert.NotEmpty(summary.Lessons.View!.RecapLines);
        Assert.True(summary.Lessons.Continue());
        Assert.True(summary.Lessons.IsDone(lesson.Id));
    }

    [Fact]
    public void AJournalRequestForTheFirstClassSurvivesLoadingAtTheCottage()
    {
        using var session = TestGame.NewSessionWithShippedLessons();
        session.Lessons.CountAsCompleted("first-words", 1);
        session.MarkMet("guide");
        session.SkipToEnding();
        session.Day = 2;
        Assert.True(session.Lessons.RequestReplay("first-class"));
        using var loaded = Reload(session);
        _ = loaded.OpenTalk("guide");
        Assert.Equal("first-class", loaded.Lessons.View?.LessonId);
    }

    private static VoxelSession Reload(VoxelSession session) =>
        SaveGame.Load(SaveGame.Save(session), TestGame.Data, TestGame.Route, credit: CreditRules.FullTyped, bumpSession: false);
}
