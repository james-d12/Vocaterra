using Vocaterra.Game.Core.Event;
using Vocaterra.Game.Core.Items;
using Vocaterra.Game.Core.Npc;
using Vocaterra.Game.Core.Tests.TestSupport;

namespace Vocaterra.Game.Core.Tests.Session;

/// <summary>
/// An objective step that asks for items counts the items in the bag, not the pickups made (issue #32): five wood picked, two crafted into a torch, leave Luna's wood
/// at three of five (ON06: the opening's wood and fruit are counted early, and eating or spending one takes the step back). Once the objective is done its steps stand, whatever the bag holds after.
/// </summary>
[Trait(TestSpeed.Trait, TestSpeed.Slow)]
public sealed class HeldItemObjectiveTests
{
    [Fact]
    public void LunasWoodIsTheWoodInTheBagSoCraftingATorchTakesTheStepBack()
    {
        var session = TestGame.NewSessionWithShippedLessons();
        Assert.Equal(0, session.Simulation.GrantItems(ItemId.Wood, 6));
        session.Step([]);
        Assert.Equal("madera 5/5", session.Objective.Step("wood")!.Text);
        Assert.True(session.Objective.Step("wood")!.Done);

        Assert.True(session.Simulation.TakeItems(ItemId.Wood, 2)); // a torch crafted from two wood: four are left
        session.Step([]);

        Assert.Equal("madera 4/5", session.Objective.Step("wood")!.Text);
        Assert.False(session.Objective.Step("wood")!.Done);
        Assert.False(session.Objective.Complete);

        Assert.Equal(0, session.Simulation.GrantItems(ItemId.Wood, 1)); // one more cut: five again, and the step is done again
        session.Step([]);
        Assert.True(session.Objective.Step("wood")!.Done);
        Assert.Equal(["madera 5/5", "madera 5/5"], session.Events.OfType<WorldEvent>().Where(static e => e.Name == WorldEvents.ObjectiveStep).Select(static e => e.Detail));
    }

    [Fact]
    public void APickupEventCountsNoMoreThanTheBagHolds()
    {
        var session = TestGame.NewSessionWithShippedLessons();
        _ = session.HostEvent(WorldEvents.ItemPickedUp, "fruta"); // an event with no fruit in the bag

        Assert.Equal(0, session.Objective.Step("berry")!.Count);
        Assert.Equal(0, session.Simulation.GrantItems(ItemId.Berry, 2));
        _ = session.HostEvent(WorldEvents.ItemPickedUp, "fruta");
        Assert.Equal(2, session.Objective.Step("berry")!.Count);
    }

    [Fact]
    public void ADoneChecklistStandsWhenTheBagEmptiesAfterIt()
    {
        var session = TestGame.NewSession();
        Assert.Equal(0, session.Simulation.GrantItems(ItemId.Wood, 5));
        Assert.Equal(0, session.Simulation.GrantItems(ItemId.Berry, 3));
        Stage.TeleportToNpc(session, NpcService.GuideAgent);
        _ = session.OpenTalk(NpcService.GuideAgent); // Luna is met, and the supplies the player held already count
        session.EndTalk();
        Assert.True(session.HandOverToLuna()); // Luna takes the five wood and the three fruit: the bag is empty after it
        Assert.True(session.Objective.Complete);
        Assert.Equal(0, session.Simulation.Inventory.Count(ItemId.Wood));

        Assert.Equal(0, session.Simulation.GrantItems(ItemId.Wood, 1));
        Assert.True(session.Simulation.TakeItems(ItemId.Wood, 1)); // wood gathered and spent again after the checklist is done
        session.Step([]);

        Assert.True(session.Objective.Complete);
        Assert.Equal("Ayuda: madera 5/5 · frutas 3/3 · Luna 1/1", session.Objective.Summary);
    }

    [Fact]
    public void OnlyAStepThatCountsAPickupOfANounCountsTheBag()
    {
        var checklist = TestGame.Camp();
        Assert.Equal(["madera", "fruta", null], checklist.Spec.Steps.Select(static s => s.HeldNoun));

        var completed = checklist.Hold(static noun => noun == "madera" ? 7 : 0);
        Assert.Equal("madera 5/5", Assert.Single(completed).Text);
        Assert.Equal(7, checklist.Step("wood")!.Count);
        Assert.Empty(checklist.Hold(static _ => 0));
        Assert.Equal(0, checklist.Step("wood")!.Count);
    }
}
