using Vocaterra.Game.Core.Event;
using Vocaterra.Game.Core.Items;
using Vocaterra.Game.Core.Items.Crafting;
using Vocaterra.Game.Core.Land;
using Vocaterra.Game.Core.Language.Words;
using Vocaterra.Game.Core.Save;
using Vocaterra.Game.Core.Session;
using Vocaterra.Game.Core.Simulation;
using Vocaterra.Game.Core.Tests.TestSupport;
using Vocaterra.Game.Core.Tests.World.Regions;
using Vocaterra.Game.Core.Voxel;
using static Vocaterra.Game.Core.Tests.Voxel.VoxelTestSupport;

namespace Vocaterra.Game.Core.Tests.Land;

/// <summary>
/// The table the player makes (K09, D-game-36 item 6): a <c>mesa</c> item crafted by hand from four <c>madera</c>, placed as a table block under the oak pieces' land rules, taken back as one item, a
/// workbench wherever it stands, and the scene's own tables never coming back.
/// </summary>
public sealed class TableTests
{
    private const ItemId Table = (ItemId)130;

    private static ItemId Wood => TestItems.Catalogue.Find("planks")!.Id; // K15: the table and the oak recipes cost tabla (the planks item)

    private static VoxelSession Meadow(out BlockPos cell)
    {
        var session = TestGame.NewSession(LandTestScene.Seed);
        _ = session.Simulation.GrantItems(Table, 4);
        var (x, z) = LandTestScene.NorthPlot;
        cell = LandTestScene.StandBeside(session, x + 5, z + 5);
        Assert.False(LandTestScene.RulesOf(session).IsProtected(cell.X, cell.Z));
        return session;
    }

    private static void PlaceAt(VoxelSession session, BlockPos cell) => session.Step([VoxelCommand.Place(Table, cell.X, cell.Y, cell.Z)]);

    [Fact]
    public void Given_TheCatalogue_When_TheTableIsRead_Then_ItIsItem130PlaceableAndTheMesaNamesItAndTheBlock()
    {
        var row = TestItems.Catalogue.Find("table")!;

        Assert.Equal(Table, row.Id);
        Assert.Equal(["placeable"], row.Tags);
        Assert.Equal("table", row.Icon);
        Assert.Equal(TestItems.Catalogue.Find("wood")!.MaxStack, row.MaxStack);
        var noun = TestGame.Nouns.ForLemma("mesa")!;
        Assert.Equal([Table], noun.Items);
        Assert.Equal([BlockId.Table], noun.Blocks);
        Assert.Equal(noun, TestGame.Nouns.ForItem(Table));
        Assert.Equal(BlockId.Table, BlockDefinition.PlacedBy(Table));
        Assert.Equal(Table, BlockDefinition.ItemFor(BlockId.Table));
    }

    [Fact]
    public void Given_FourPlanksAndNoTableInReach_When_TheTableIsCrafted_Then_ItIsMadeByHandAndThreePlanksAreNotEnough()
    {
        var session = Meadow(out _);
        var index = session.Recipes.IndexOf("mesa");
        Assert.True(index >= 0, "The crafting list has no row for mesa.");
        Assert.Null(session.Recipes.Entries[index].Station);
        Assert.False(session.Simulation.StationInReach(BlockId.Table));
        _ = session.Simulation.GrantItems(Wood, 3);
        Assert.NotEqual(CraftResult.Done, session.Simulation.CanCraft(index));

        _ = session.Simulation.GrantItems(Wood, 1);
        Assert.Contains(CraftingScreen.Rows(session.Simulation, session.Recipes), r => r.Index == index && r.CanMake);
        session.Step([VoxelCommand.Craft(index)]);

        Assert.Equal(1, session.Simulation.Inventory.Count(Table) - 4);
        Assert.Equal(0, session.Simulation.Inventory.Count(Wood));
    }

    [Fact]
    public void Given_AMeadowColumn_When_TheTableIsPlaced_Then_ItStandsAndOneItemIsUsed()
    {
        var session = Meadow(out var cell);

        PlaceAt(session, cell);

        Assert.Equal(BlockId.Table, session.Scene.Grid.GetBlock(cell.X, cell.Y, cell.Z));
        Assert.Equal(3, session.Simulation.Inventory.Count(Table));
        Assert.Empty(session.TakeHints());
    }

    [Fact]
    public void Given_ColumnsOfTheVillage_When_TheTableIsPlaced_Then_ItIsRefusedAndTheItemStays()
    {
        var session = TestGame.NewSession(LandTestScene.Seed);
        _ = session.Simulation.GrantItems(Table, 2);
        var (x, z) = LandTestScene.OpenColumn(session.Scene.Grid, 292, 218, 12, (cx, cz) => LandTestScene.RulesOf(session).ProtectionAt(cx, cz) == Protection.Village);
        var cell = LandTestScene.StandBeside(session, x, z);

        PlaceAt(session, cell);

        Assert.Equal(BlockId.Air, session.Scene.Grid.GetBlock(cell.X, cell.Y, cell.Z));
        Assert.Equal(2, session.Simulation.Inventory.Count(Table));
        Assert.Single(session.Simulation.Events, static e => e.Kind == SimulationEventKind.PlaceRefused);
        Assert.Equal(["You cannot build in the village."], session.TakeHints());
    }

    [Fact]
    public void Given_AColumnOutsideTheValley_When_TheTableIsPlacedAndHeldOn_Then_ItStandsAndComesBackAsOneItem()
    {
        var session = new VoxelSession(TestGame.Data, 42, 0, RegionTestWorld.StreamedScene());
        _ = session.Simulation.GrantItems(Table, 4);
        var (x, z) = LandTestScene.OpenColumn(session.Scene.Grid, 440, 208, 60, static (cx, _) => cx > 400);
        var cell = LandTestScene.StandBeside(session, x, z);

        PlaceAt(session, cell);
        Assert.Equal(BlockId.Table, session.Scene.Grid.GetBlock(cell.X, cell.Y, cell.Z));
        Assert.DoesNotContain(session.Simulation.Events, static e => e.Kind == SimulationEventKind.PlaceRefused);
        Assert.True(VoxelWalker.Gather(session, cell));

        Assert.Equal(BlockId.Air, session.Scene.Grid.GetBlock(cell.X, cell.Y, cell.Z));
        Assert.Equal(4, session.Simulation.Inventory.Count(Table));
    }

    [Fact]
    public void Given_AMeadowTableOnUnownedLand_When_ItIsHeldOn_Then_ItComesBackAsOneTable()
    {
        var session = Meadow(out var cell);
        PlaceAt(session, cell);
        Assert.False(session.IsOwned(cell.X, cell.Z));

        Assert.True(VoxelWalker.Gather(session, cell));

        Assert.Equal(BlockId.Air, session.Scene.Grid.GetBlock(cell.X, cell.Y, cell.Z));
        Assert.Equal(4, session.Simulation.Inventory.Count(Table));
        var picked = Assert.Single(session.Simulation.Events, static e => e.Kind == SimulationEventKind.ItemPickedUp);
        Assert.Equal(((int)Table, 1), (picked.Detail, picked.Amount));
    }

    [Fact]
    public void Given_TheScenesTables_When_OneIsHeldOn_Then_ItStaysAndNoHintIsSaidWhileAPlacedTableBesideItComesBack()
    {
        var session = TestGame.NewSession(LandTestScene.Seed);
        _ = session.Simulation.GrantItems(Table, 4);
        var tables = session.Scene.Template!.Of(BlockId.Table);
        Assert.NotEmpty(tables);
        var village = session.Scene.Point("village");

        foreach (var scene in tables)
        {
            session.Simulation.TeleportTo(new BlockPos(scene.X, scene.Y, scene.Z + 2));
            session.TakeHints();

            Assert.False(VoxelWalker.Gather(session, scene, maxTicks: 90));

            Assert.Equal(BlockId.Table, session.Scene.Grid.GetBlock(scene.X, scene.Y, scene.Z));
            Assert.Equal(4, session.Simulation.Inventory.Count(Table));
            Assert.Empty(session.TakeHints());
        }

        Assert.Contains(tables, t => Math.Abs(t.X - village.X) <= 12 && Math.Abs(t.Z - village.Z) <= 12); // ON06: the workbench beside Domingo's smithy is one of them
    }

    [Fact]
    public void Given_ASceneTableAndAPlacedOneInAFlatWorldWithNoRules_When_BothAreHeldOn_Then_OnlyThePlacedOneComesBack()
    {
        var sceneCell = new BlockPos(32, GroundTop + 1, 30);
        var sim = FlatSim(g => g.SetBlock(sceneCell.X, sceneCell.Y, sceneCell.Z, BlockId.Table));
        _ = sim.GrantItems(Table, 1);
        var placed = new BlockPos(34, GroundTop + 1, 30);
        sim.Step([VoxelCommand.Place(Table, placed.X, placed.Y, placed.Z)]);
        Assert.Equal(BlockId.Table, sim.Grid.GetBlock(placed.X, placed.Y, placed.Z));

        for (var i = 0; i < VoxelSimulation.PlankTakeBackTicks + 5; i++)
        {
            sim.Step([VoxelCommand.Interact(sceneCell.X, sceneCell.Y, sceneCell.Z)]);
        }

        Assert.Equal(BlockId.Table, sim.Grid.GetBlock(sceneCell.X, sceneCell.Y, sceneCell.Z));
        for (var i = 0; i < VoxelSimulation.PlankTakeBackTicks; i++)
        {
            sim.Step([VoxelCommand.Interact(placed.X, placed.Y, placed.Z)]);
        }

        Assert.Equal(BlockId.Air, sim.Grid.GetBlock(placed.X, placed.Y, placed.Z));
        Assert.Equal(1, sim.Inventory.Count(Table));
    }

    [Fact]
    public void Given_ATableUnderTheCrosshair_When_TheInteractButtonIsAsked_Then_ItWorksOnIt()
    {
        var hit = new BlockRayHit(new BlockPos(1, 1, 1), BlockId.Table, BlockFace.Up, new BlockPos(1, 2, 1), 3000);

        Assert.Equal(hit.Block, LiveVoxelInput.GatherFor(hit));
    }

    [Fact]
    public void Given_OnlyAPlacedTableInReachFarFromTheCamp_When_AMesaRecipeIsCrafted_Then_ItCraftsAndWithoutTheTableItDoesNot()
    {
        var session = Meadow(out var cell);
        var index = session.Recipes.IndexOf("escalera");
        Assert.Equal("mesa", session.Recipes.Entries[index].Station!.Lemma);
        _ = session.Simulation.GrantItems(Wood, 12);
        Assert.False(session.Simulation.StationInReach(BlockId.Table));
        Assert.NotEqual(CraftResult.Done, session.Simulation.CanCraft(index));

        PlaceAt(session, cell);
        Assert.True(session.Simulation.StationInReach(BlockId.Table));
        Assert.Equal(CraftResult.Done, session.Simulation.CanCraft(index));
        session.Step([VoxelCommand.Craft(index)]);
        Assert.Equal(4, session.Simulation.Inventory.Count((ItemId)124));

        Assert.True(VoxelWalker.Gather(session, cell)); // taken back: no table, no stairs
        Assert.NotEqual(CraftResult.Done, session.Simulation.CanCraft(index));
    }

    [Fact]
    public void Given_APlacedTable_When_TheGameIsSavedAndLoaded_Then_ItStandsAgain()
    {
        var session = Meadow(out var cell);
        PlaceAt(session, cell);
        Assert.Equal(BlockId.Table, session.Scene.Grid.GetBlock(cell.X, cell.Y, cell.Z));

        var loaded = SaveGame.Load(SaveGame.Save(session), TestGame.Data, static seed => TestGame.Route(seed), credit: CreditRules.FullTyped, bumpSession: false);

        Assert.Equal(BlockId.Table, loaded.Scene.Grid.GetBlock(cell.X, cell.Y, cell.Z));
        Assert.Equal(session.Scene.Grid.ComputeDigestHex(), loaded.Scene.Grid.ComputeDigestHex());
        Assert.True(loaded.Simulation.StationInReach(BlockId.Table));
    }
}
