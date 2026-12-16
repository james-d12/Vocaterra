using Vocaterra.Game.Core.Event;
using Vocaterra.Game.Core.Tests.TestSupport;

namespace Vocaterra.Game.Core.Tests.Session;

/// <summary>The opening checklist as plain values (<c>game/objectives/help-luna.json</c>, ON06): its steps, its line, and the world events its triggers count.</summary>
public sealed class ObjectiveTests
{
    private const string Nothing = "Ayuda: madera 0/5 · frutas 0/3 · Luna 0/1";

    private static WorldEvent Handover(string? npc = "guide") => new(0, 0, WorldEvents.LunaHandover, npc, null);

    [Fact]
    public void TheHelpLunaChecklistStartsWithNothingDone()
    {
        var objective = TestGame.Camp();

        Assert.Equal(Nothing, objective.Summary);
        Assert.Equal(new[] { "madera", "frutas", "Luna" }, objective.Steps.Select(static s => s.Label).ToArray());
        Assert.False(objective.Complete);
    }

    [Fact]
    public void WoodAndBerriesCountThePickupsAndCompleteOnce()
    {
        var objective = TestGame.Camp();

        Assert.Empty(objective.Record(WorldEvents.ItemPickedUp, "madera", 4));
        var completed = objective.Record(WorldEvents.ItemPickedUp, "madera", 1);
        Assert.Single(completed);
        Assert.Equal("madera", completed[0].Label);
        Assert.Empty(objective.Record(WorldEvents.ItemPickedUp, "madera", 2));

        // The step shows its target at most, and passing it does not complete it again.
        Assert.Equal("madera 5/5", objective.Step("wood")!.Text);
        Assert.Equal("Ayuda: madera 5/5 · frutas 0/3 · Luna 0/1", objective.Summary);
        Assert.Empty(objective.Record(WorldEvents.ItemPickedUp, "fruta", 2));
        Assert.Single(objective.Record(WorldEvents.ItemPickedUp, "fruta", 1));
    }

    [Fact]
    public void AnItemThatIsNoStepOrAPickupOfNoneDoesNotMoveTheChecklist()
    {
        var objective = TestGame.Camp();

        Assert.Empty(objective.Record(WorldEvents.ItemPickedUp, "antorcha", 1));
        Assert.Empty(objective.Record(WorldEvents.ItemPickedUp, "fruta", 0));
        Assert.Equal(Nothing, objective.Summary);
    }

    [Fact]
    public void TheHandoverCountsOnlyWhenLunaTakesTheSupplies()
    {
        var objective = TestGame.Camp();

        Assert.Empty(objective.Record(WorldEvents.TorchAtRing, "camp.fire")); // a camp's fire is no part of the opening any more
        Assert.Empty(objective.Record(Handover("mar"))); // only the guide's handover is Luna's
        Assert.Equal(0, objective.Step("handover")!.Count);

        var completed = objective.Record(Handover());
        Assert.Single(completed);
        Assert.Equal("Luna", completed[0].Label);
        Assert.Equal("Luna 1/1", objective.Step("handover")!.Text);
    }

    [Fact]
    public void TheWaterAndTheTorchAreNoStepsOfTheOpeningAnyMore()
    {
        var objective = TestGame.Camp();

        Assert.Null(objective.Step("water"));
        Assert.Null(objective.Step("torch"));
        Assert.Empty(objective.Record(WorldEvents.BottleFilled));
        Assert.Empty(objective.Record(WorldEvents.ItemGiven, "botella"));
        Assert.Equal(Nothing, objective.Summary);
    }

    [Fact]
    public void TheChecklistIsCompleteWhenEveryStepIs()
    {
        var objective = TestGame.Camp();
        objective.Record(WorldEvents.ItemPickedUp, "madera", 5);
        objective.Record(WorldEvents.ItemPickedUp, "fruta", 3);

        Assert.False(objective.Complete);
        Assert.Equal("Ayuda: madera 5/5 · frutas 3/3 · Luna 0/1", objective.Summary);

        objective.Record(Handover());

        Assert.True(objective.Complete);
        Assert.Equal("Ayuda: madera 5/5 · frutas 3/3 · Luna 1/1", objective.Summary);
    }
}
