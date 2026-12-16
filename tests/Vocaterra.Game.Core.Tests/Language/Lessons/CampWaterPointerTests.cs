using Vocaterra.Game.Core.Event;
using Vocaterra.Game.Core.Language.Lessons;
using Vocaterra.Game.Core.Session;
using Vocaterra.Game.Core.Tests.TestSupport;

namespace Vocaterra.Game.Core.Tests.Language.Lessons;

/// <summary>Luna asks for nearby supplies. The old trip to the well must not redirect the player.</summary>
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
    public void LunasRequestDoesNotRedirectThePlayerToTheVillageWell()
    {
        var session = AtGuide();
        Assert.DoesNotContain(session.Objective.Steps, static s => s.Key == "water");

        RunTo(session, "h14-camp");

        Assert.NotEqual("well", session.Pointer?.Point);
        Assert.DoesNotContain(session.Events.OfType<WorldEvent>(), static e => e.Name == WorldEvents.BeaconSet && e.Detail!.StartsWith("pozo ", StringComparison.Ordinal));
    }

    [Fact]
    public void ALearnerWhoHasTheWaterAlreadyIsNotSentBackToTheWell()
    {
        var session = AtGuide();
        _ = session.HostEvent(WorldEvents.BottleFilled);
        var before = session.Pointer;

        RunTo(session, "h14-camp");

        Assert.Equal(before, session.Pointer);
        Assert.NotEqual("well", session.Pointer?.Point);
    }

    [Fact]
    public void LessonOneExplainsTheHandoverBeforeLeavingForTheVillage()
    {
        var lesson = TestGame.Data.Lessons.Find("first-words")!;
        var ids = lesson.Steps.Select(static s => s.Id).ToList();
        var step = lesson.Steps.Single(static s => s.Id == "h14-camp");

        Assert.Equal(["h13-bye", "h14-camp", "h15-recap"], ids.Skip(ids.IndexOf("h14-camp") - 1).Take(3));
        Assert.Equal(LessonStepType.Explain, step.Type);
        Assert.Equal("Vamos al pueblo.", step.Line!.Text);
        Assert.Null(step.PointPlace);
        Assert.Null(step.PointWhile);
        Assert.Contains("Gather five wood and three wild fruit nearby", step.English, StringComparison.Ordinal);
    }
}
