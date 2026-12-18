using Vocaterra.Game.Core.Event;
using Vocaterra.Game.Core.Items;
using Vocaterra.Game.Core.Language.Book;
using Vocaterra.Game.Core.Language.Lessons;
using Vocaterra.Game.Core.Language.Words;
using Vocaterra.Game.Core.Save;
using Vocaterra.Game.Core.Session;
using Vocaterra.Game.Core.Tests.TestSupport;

namespace Vocaterra.Game.Core.Tests.Language.Lessons;

public sealed class LessonReplayTests
{
    [Fact]
    public void EveryCompletedLessonCanBePractisedAgainWithoutBuyingCollectingOrTakingJobs()
    {
        using var session = new VoxelSession(TestGame.BreadData, TestGame.Seed, GuideSession.DefaultStartedAt, TestGame.Route(), CreditRules.FullTyped);
        var runner = session.Lessons;
        foreach (var lesson in runner.Book.Lessons)
        {
            runner.CountAsCompleted(lesson.Id, lesson.Session);
            session.MarkMet(lesson.Npc);
        }

        session.SkipToEnding();
        session.Day = 12;
        _ = session.Simulation.GrantItems(ItemId.Coin, 5);
        _ = session.Simulation.GrantItems(ItemId.Wood, 2);
        var inventory = session.Simulation.Inventory.Slots.ToArray();

        foreach (var lesson in runner.Book.Lessons)
        {
            var entries = BookPages.ListFor(session, BookPage.Lessons, BookRecordings.None);
            Assert.Contains(entries, entry => entry.Practise == lesson.Id);
            Assert.True(runner.RequestReplay(lesson.Id));
            Talk(session, lesson.Npc);
            Assert.Equal(lesson.Id, runner.Active?.Id);
            while (runner.Current is { } step)
            {
                Assert.True(runner.PractisingAgain);
                if (step.Type == LessonStepType.Do)
                {
                    Assert.Equal(WorldEvents.TalkOpened, step.Event);
                    Assert.NotEqual(session.CurrentNpc, step.At);
                    session.EndTalk();
                    Talk(session, step.At!);
                    Assert.NotEqual(step.Id, runner.Current?.Id);
                    continue;
                }

                Assert.Equal(runner.CurrentNpc, session.CurrentNpc);
                var result = LessonDriver.DoStep(session);
                Assert.True(result.Outcome == StepOutcome.Done, $"{lesson.Id}/{step.Id} ended {result.Outcome}");
                Assert.Equal(inventory, session.Simulation.Inventory.Slots);
            }

            Assert.False(runner.PractisingAgain);
            Assert.Equal(LessonStatus.Completed, runner.StatusOf(lesson.Id));
            Assert.Empty(session.GivenOrders);
            session.EndTalk();
        }
    }

    [Fact]
    public void PausedReplayResumesWithItsCurrentSpeakerAfterSavingMidWalkAndMidRecap()
    {
        using var session = TestGame.NewSessionWithShippedLessons();
        SessionSkip.Apply(session, 8);
        const string Lesson = "personas";
        Assert.True(session.Lessons.RequestReplay(Lesson));
        Talk(session, "mayor");
        while (session.Lessons.Current?.Type != LessonStepType.Do)
        {
            _ = LessonDriver.DoStep(session);
        }

        session.EndTalk();
        using var onRoad = Reload(session);
        Talk(onRoad, "shopkeeper");
        Assert.Equal("p4-how", onRoad.Lessons.Current?.Id);
        while (onRoad.Lessons.CurrentCheck is null)
        {
            _ = LessonDriver.DoStep(onRoad);
        }

        Assert.True(onRoad.Lessons.Pick(onRoad.Lessons.CurrentCheck.Correct));
        Assert.True(onRoad.Lessons.Continue());
        onRoad.EndTalk();
        Assert.True(onRoad.Lessons.RequestReplay(Lesson));
        Assert.Equal(Lesson, onRoad.Lessons.ReplayPending);
        Assert.Contains("Pablo", onRoad.Lessons.ReplayHud, StringComparison.Ordinal);
        using var resumed = Reload(onRoad);
        Talk(resumed, "shopkeeper");
        Assert.Equal(2, resumed.Lessons.View?.CheckNumber);
        Assert.Null(resumed.Lessons.ReplayPending);
        _ = LessonDriver.DoStep(resumed);
        Assert.Equal("ayer", resumed.Lessons.NextLesson?.Id);
    }

    private static VoxelSession Reload(VoxelSession session) =>
        SaveGame.Load(SaveGame.Save(session), TestGame.Data, TestGame.Route, credit: CreditRules.FullTyped, bumpSession: false);

    private static void Talk(VoxelSession session, string npc)
    {
        Stage.TeleportToNpc(session, npc);
        _ = session.OpenTalk(npc, teachKeyWords: true);
        session.FinishKeyWords();
        _ = session.TakeOpening();
    }
}
