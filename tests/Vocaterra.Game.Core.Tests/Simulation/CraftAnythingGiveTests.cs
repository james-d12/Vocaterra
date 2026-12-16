using Vocaterra.Game.Core.Event;
using Vocaterra.Game.Core.Items;
using Vocaterra.Game.Core.Menu;
using Vocaterra.Game.Core.Save;
using Vocaterra.Game.Core.Simulation;
using Vocaterra.Game.Core.Sound;
using Vocaterra.Game.Core.Tests.Session;
using Vocaterra.Game.Core.Tests.TestSupport;
using Vocaterra.Game.Core.Voxel;
using static Vocaterra.Game.Core.Tests.Voxel.VoxelTestSupport;

namespace Vocaterra.Game.Core.Tests.Simulation;

/// <summary>J01: the craft-anything give: refused while the cheat is off, otherwise what fits goes in the bag free and raises the pickup event; and the setting that turns it on.</summary>
public sealed class CraftAnythingGiveTests
{
    private static readonly ItemId Wood = ItemId.Wood;
    private static readonly ItemId Torch = ItemId.Torch;

    private static VoxelSimulation Sim(bool cheat)
    {
        var sim = FlatSim();
        sim.CraftAnything = cheat;
        return sim;
    }

    private static int Held(VoxelSimulation sim, ItemId item) => sim.Inventory.Count(item);

    [Fact]
    public void Given_TheCheatOff_When_AGiveIsSent_Then_NothingChangesAndNothingIsRaised()
    {
        var sim = Sim(cheat: false);
        var before = Held(sim, Wood);

        sim.Step([VoxelCommand.Give(Wood, 5)]);

        Assert.Equal(before, Held(sim, Wood));
        Assert.DoesNotContain(sim.Events, static e => e.Kind == SimulationEventKind.ItemGiven);
        Assert.Equal(0, sim.Give(Wood, 5));
    }

    [Fact]
    public void Given_TheCheatOn_When_OneIsGiven_Then_OneGoesInFree()
    {
        var sim = Sim(cheat: true);
        var before = Held(sim, Torch);

        sim.Step([VoxelCommand.Give(Torch, 1)]);

        Assert.Equal(before + 1, Held(sim, Torch));
    }

    [Fact]
    public void Given_TheCheatOn_When_AStackIsGiven_Then_TheStackLimitGoesIn()
    {
        var sim = Sim(cheat: true);
        var limit = sim.Inventory.Items.Get(Wood).MaxStack;

        sim.Step([VoxelCommand.Give(Wood, limit)]);

        Assert.Equal(limit, Held(sim, Wood));
    }

    [Fact]
    public void Given_AGive_When_ItGoesIn_Then_TheItemGivenEventSaysWhatAndHowMany()
    {
        var sim = Sim(cheat: true);

        sim.Step([VoxelCommand.Give(Wood, 7)]);

        var pickup = Assert.Single(sim.Events, static e => e.Kind == SimulationEventKind.ItemGiven);
        Assert.Equal((int)Wood, pickup.Detail);
        Assert.Equal(7, pickup.Amount);
    }

    [Fact]
    public void Given_AFullBag_When_AnItemIsGiven_Then_NothingGoesInAndNoEventIsRaised()
    {
        var sim = Sim(cheat: true);
        FillBag(sim);

        var given = sim.Give(Torch, 1);

        Assert.Equal(0, given);
        sim.Step([VoxelCommand.Give(Torch, 5)]);
        Assert.Equal(0, Held(sim, Torch));
        Assert.DoesNotContain(sim.Events, static e => e.Kind == SimulationEventKind.ItemGiven);
    }

    [Fact]
    public void Given_ANearlyFullBag_When_AStackIsGiven_Then_OnlyWhatFitsGoesIn()
    {
        var sim = Sim(cheat: true);
        FillBag(sim);
        var limit = sim.Inventory.Items.Get(Wood).MaxStack;
        sim.Inventory.SetSlot(sim.Inventory.SlotCount - 1, new ItemStack(Wood, limit - 3)); // a slot with room for three more

        sim.Step([VoxelCommand.Give(Wood, limit)]);

        Assert.Equal(limit, Held(sim, Wood)); // limit - 3 held, 3 added, the rest dropped
        var pickup = Assert.Single(sim.Events, static e => e.Kind == SimulationEventKind.ItemGiven);
        Assert.Equal(3, pickup.Amount);
    }

    [Fact]
    public void Given_AnUnknownItemOrANonPositiveCount_When_Given_Then_NothingChanges()
    {
        var sim = Sim(cheat: true);

        Assert.Equal(0, sim.Give((ItemId)60000, 1));
        Assert.Equal(0, sim.Give(Wood, 0));
        Assert.Equal(0, sim.Give(Wood, -4));
        Assert.Equal(0, Held(sim, Wood));
    }

    [Fact]
    public void Given_TheSameCommands_When_TwoRunsAreMade_Then_TheInventoriesAreTheSame()
    {
        static string Run()
        {
            var sim = Sim(cheat: true);
            sim.Step([VoxelCommand.Give(Wood, 10)]);
            sim.Step([VoxelCommand.Give(Torch, 1), VoxelCommand.Give(Wood, 99)]);
            sim.Step([]);
            return string.Join(';', sim.Inventory.Slots.Select(static s => $"{(int)s.Item}x{s.Count}w{s.Wear}"));
        }

        Assert.Equal(Run(), Run());
    }

    [Fact]
    public void Given_TheSetting_When_Used_Then_ItIsOffByDefaultKeptInTheSettingsFileAndRightAfterBreakAll()
    {
        var settings = new PlayerSettings();
        Assert.False(settings.CraftAnything);
        Assert.False(settings.ToSave().CraftAnythingCheat);
        Assert.DoesNotContain("craftAnything", System.Text.Json.JsonSerializer.Serialize(settings.ToSave()), StringComparison.OrdinalIgnoreCase);

        settings.Set(SettingId.CraftAnything, 1);

        Assert.True(settings.CraftAnything);
        var saved = settings.ToSave();
        Assert.True(saved.CraftAnythingCheat);
        var text = SettingsFile.Serialize(saved);
        Assert.Contains("craftAnythingCheat", text, StringComparison.OrdinalIgnoreCase);
        Assert.True(PlayerSettings.Resolve(SettingsFile.Parse(text)).CraftAnything);
        Assert.DoesNotContain("craftAnything", SettingsFile.Serialize(new PlayerSettings().ToSave()), StringComparison.OrdinalIgnoreCase);
        var ids = MenuRows.Settings(settings, null).Select(static r => r.Id).ToList();
        Assert.Equal(ids.IndexOf(nameof(SettingId.BreakAll)) + 1, ids.IndexOf(nameof(SettingId.CraftAnything)));
        Assert.Equal("Craft anything", TestGame.Locale.Ui(PlayerSettings.Spec(SettingId.CraftAnything).LabelKey));
    }

    [Fact]
    public void Given_AFirstGiveOfAnUnseenItem_When_TheSessionStepsIt_Then_NoWordIsMarkedAndNoCardIsQueuedButTheLogAndTheSoundSeeAPickup()
    {
        var session = TestGame.NewSession();
        session.Simulation.CraftAnything = true;
        var lemma = TestGame.Nouns.ForItem(Wood)!.Lemma;
        var before = session.Words.RecordOf(lemma);
        var carded = session.CardedLemmas();
        _ = session.TakeWordCards();

        session.Step([VoxelCommand.Give(Wood, 3)]);

        Assert.Equal(3, session.Simulation.Inventory.Count(Wood));
        Assert.Equal(before, session.Words.RecordOf(lemma)); // not heard, not read
        Assert.Empty(session.TakeWordCards());
        Assert.Equal(carded, session.CardedLemmas());
        Assert.Contains(new SoundEventMapper().ForSimulation(Assert.Single(session.Simulation.Events), static (_, _, _) => BlockId.Air), static cue => cue == SoundCue.PickUp);
    }

    [Fact]
    public void Given_AGatheredPickupOfTheSameItem_When_TheSessionStepsIt_Then_ItStillTeachesTheWord()
    {
        var session = TestGame.NewSession();
        var lemma = TestGame.Nouns.ForItem(Wood)!.Lemma;
        var before = session.Words.RecordOf(lemma);
        var camp = session.Scene.Point("forest.clearing");
        Assert.True(VoxelWalker.WalkTo(session, cell => Math.Sqrt(Math.Pow(cell.X - camp.X, 2) + Math.Pow(cell.Y - camp.Y - 1, 2) + Math.Pow(cell.Z - camp.Z, 2)) <= 3.0));
        var trunk = CampObjectiveTests.FindTrunk(session.Scene.Grid, session.Simulation.Player.FeetBlock, out var stand);
        Assert.True(trunk is not null && stand is not null);
        Assert.True(VoxelWalker.WalkTo(session, cell => cell == stand!.Value));
        Assert.True(VoxelWalker.Gather(session, trunk!.Value));

        var cards = session.TakeWordCards();

        Assert.Contains(cards, c => c.Lemma == lemma);
        Assert.NotEqual(before, session.Words.RecordOf(lemma));
    }

    private static void FillBag(VoxelSimulation sim)
    {
        var filler = TestItems.Catalogue.All.First(static d => d.Id != Wood && d.Id != Torch && d.MaxStack > 1 && d.Durability is null);
        for (var i = 0; i < sim.Inventory.SlotCount; i++)
        {
            sim.Inventory.SetSlot(i, new ItemStack(filler.Id, filler.MaxStack));
        }
    }
}
