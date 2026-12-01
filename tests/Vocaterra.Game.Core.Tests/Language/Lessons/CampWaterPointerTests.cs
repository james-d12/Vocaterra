using Vocaterra.Game.Core.Event;
using Vocaterra.Game.Core.Language.Lessons;
using Vocaterra.Game.Core.Session;
using Vocaterra.Game.Core.Tests.TestSupport;

namespace Vocaterra.Game.Core.Tests.Language.Lessons;

/// <summary>Z06d: at the end of lesson 1 Luna says «Hay agua en el pueblo.» and, while the camp's water step is open, the arrow goes to the village's water (the well); the camp done, it is the inn's again.</summary>
public sealed class CampWaterPointerTests
{
    private static VoxelSession AtGuide()
    {
        var session = TestGame.NewSessionWithShippedLessons();
        Stage.TeleportToNpc(session, "guide");
        _ = session.OpenTalkForClass("guide");
        return session;
    }

    private static void RunTo(VoxelSession session, string stepId)
    {
        for (var guard = 0; session.Lessons.Current is { } step && step.Id != stepId && guard < 50; guard++)
        {
            _ = LessonDriver.DoStep(session);
        }

        Assert.Equal(stepId, session.Lessons.Current?.Id);
    }

    [Fact]
    public void WhileTheWaterIsOpenLunasLineSendsTheArrowToTheWell()
    {
        var session = AtGuide();
        Assert.False(session.Objective.Steps.Single(static s => s.Key == "water").Done);

        RunTo(session, "h12b-village");

        Assert.Equal("pozo", session.Pointer!.Place);
        Assert.Equal("well", session.Pointer.Point);
        Assert.Equal(session.Scene.Point("well"), session.Pointer.Target.ToBlock());
        Assert.Contains(session.Events.OfType<WorldEvent>(), static e => e.Name == WorldEvents.BeaconSet && e.Detail!.StartsWith("pozo ", StringComparison.Ordinal));
    }

    [Fact]
    public void ALearnerWhoHasTheWaterAlreadyIsNotSentBackToTheWell()
    {
        var session = AtGuide();
        _ = session.HostEvent(WorldEvents.BottleFilled);
        var before = session.Pointer;

        RunTo(session, "h12b-village");

        Assert.Equal(before, session.Pointer);
        Assert.NotEqual("well", session.Pointer?.Point);
    }

    [Fact]
    public void LessonOneHasLunaSayThereIsWaterInTheVillageAfterTheCampQuizAndBeforeTheGoodbye()
    {
        var lesson = TestGame.Data.Lessons.Find("first-words")!;
        var ids = lesson.Steps.Select(static s => s.Id).ToList();
        var step = lesson.Steps.Single(static s => s.Id == "h12b-village");

        Assert.Equal(["h12-task", "h12b-village", "h13-bye"], ids.Skip(ids.IndexOf("h12b-village") - 1).Take(3));
        Assert.Equal(LessonStepType.Model, step.Type);
        Assert.Equal("Hay agua en el pueblo.", step.Line!.Text);
        Assert.Equal("There is water in the village (el pueblo).", step.Translation);
        Assert.Equal(("well", "camp.water"), (step.PointPlace, step.PointWhile));
        Assert.DoesNotContain("Water is in the village.", lesson.Steps.Single(static s => s.Id == "h14-camp").English, StringComparison.Ordinal);
    }
}
