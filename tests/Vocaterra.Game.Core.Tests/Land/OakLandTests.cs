using Vocaterra.Game.Core.Event;
using Vocaterra.Game.Core.Items;
using Vocaterra.Game.Core.Land;
using Vocaterra.Game.Core.Session;
using Vocaterra.Game.Core.Simulation;
using Vocaterra.Game.Core.Tests.TestSupport;
using Vocaterra.Game.Core.Tests.World.Regions;
using Vocaterra.Game.Core.Voxel;

namespace Vocaterra.Game.Core.Tests.Land;

/// <summary>
/// The land rules on the oak pieces (K06; the owner, 2026-11-27: "building restrictions apply within the valley, but the procedural area is free build"): each piece is refused on a protected column
/// of the valley as planks are, allowed on an unprotected column of the valley and anywhere outside it in a streamed world, and comes back by the planks' rule widened to the open ground.
/// </summary>
public sealed class OakLandTests
{
    private static readonly ItemId[] Items = [ItemId.Wood, (ItemId)124, (ItemId)125, (ItemId)126, (ItemId)127, (ItemId)128, (ItemId)129];

    public static TheoryData<int, BlockId> Pieces => new()
    {
        { 0, BlockId.OakLog },
        { 124, BlockId.OakStairs },
        { 125, BlockId.OakSlab },
        { 126, BlockId.OakFence },
        { 127, BlockId.OakFenceGate },
        { 128, BlockId.OakDoor },
        { 129, BlockId.OakTrapdoor },
    };

    private static void Grant(VoxelSession session)
    {
        foreach (var item in Items)
        {
            _ = session.Simulation.GrantItems(item, 4);
        }
    }

    private static VoxelSession ValleySession()
    {
        var session = TestGame.NewSession(LandTestScene.Seed);
        Grant(session);
        return session;
    }

    private static void PlaceAt(VoxelSession session, ItemId item, BlockPos cell) => session.Step([VoxelCommand.Place(item, cell.X, cell.Y, cell.Z)]);

    private static BlockPos BesideVillage(VoxelSession session)
    {
        var (x, z) = LandTestScene.OpenColumn(session.Scene.Grid, 292, 218, 12, (cx, cz) => LandTestScene.RulesOf(session).ProtectionAt(cx, cz) == Protection.Village);
        return LandTestScene.StandBeside(session, x, z);
    }

    private static BlockPos InMeadow(VoxelSession session)
    {
        var (x, z) = LandTestScene.NorthPlot;
        var cell = LandTestScene.StandBeside(session, x + 5, z + 5);
        Assert.False(LandTestScene.RulesOf(session).IsProtected(cell.X, cell.Z));
        return cell;
    }

    // A column well outside the valley (x past its east edge) of a streamed world, with open ground and three clear cells above it: the player stands two blocks south of it.
    private static (VoxelSession Session, BlockPos Cell) OutsideTheValley()
    {
        var session = new VoxelSession(TestGame.Data, 42, 0, RegionTestWorld.StreamedScene());
        Grant(session);
        var (x, z) = LandTestScene.OpenColumn(session.Scene.Grid, 440, 208, 60, static (cx, _) => cx > 400);
        Assert.Equal(Protection.None, LandTestScene.RulesOf(session).ProtectionAt(x, z));
        return (session, LandTestScene.StandBeside(session, x, z));
    }

    [Theory]
    [MemberData(nameof(Pieces))]
    public void Given_ColumnsOfTheVillage_When_AnOakPieceIsPlaced_Then_ItIsRefusedWithTheVillageHintAndTheItemStays(int id, BlockId block)
    {
        _ = block;
        var session = ValleySession();
        var cell = BesideVillage(session);
        var item = (ItemId)id;

        PlaceAt(session, item, cell);

        Assert.Equal(BlockId.Air, session.Scene.Grid.GetBlock(cell.X, cell.Y, cell.Z));
        Assert.Equal(BlockId.Air, session.Scene.Grid.GetBlock(cell.X, cell.Y + 1, cell.Z));
        Assert.Equal(4, session.Simulation.Inventory.Count(item));
        var refusal = Assert.Single(session.Simulation.Events, static e => e.Kind == SimulationEventKind.PlaceRefused);
        Assert.Equal((cell.X, cell.Y, cell.Z, (int)Protection.Village), (refusal.X, refusal.Y, refusal.Z, refusal.Detail));
        Assert.Equal(["You cannot build in the village."], session.TakeHints());
    }

    [Theory]
    [MemberData(nameof(Pieces))]
    public void Given_AnUnprotectedColumnOfTheValley_When_AnOakPieceIsPlaced_Then_ItStandsAndNothingIsSaid(int id, BlockId block)
    {
        var session = ValleySession();
        var cell = InMeadow(session);

        PlaceAt(session, (ItemId)id, cell);

        Assert.Equal(block, session.Scene.Grid.GetBlock(cell.X, cell.Y, cell.Z));
        Assert.Equal(3, session.Simulation.Inventory.Count((ItemId)id));
        Assert.Empty(session.TakeHints());
    }

    [Theory]
    [MemberData(nameof(Pieces))]
    public void Given_AColumnOutsideTheValleyInAStreamedWorld_When_AnOakPieceIsPlaced_Then_ItStandsAndNothingIsRefused(int id, BlockId block)
    {
        var (session, cell) = OutsideTheValley();

        PlaceAt(session, (ItemId)id, cell);

        Assert.Equal(block, session.Scene.Grid.GetBlock(cell.X, cell.Y, cell.Z));
        Assert.DoesNotContain(session.Simulation.Events, static e => e.Kind == SimulationEventKind.PlaceRefused);
        Assert.Empty(session.TakeHints());
    }

    [Fact]
    public void Given_AStreamedWorld_When_APieceIsPlacedInTheVillageAndOutsideTheValley_Then_OnlyTheVillageRefusesSoTheRulesAreLiveThere()
    {
        var (session, outside) = OutsideTheValley();
        var village = BesideVillage(session);

        PlaceAt(session, (ItemId)124, village);
        PlaceAt(session, (ItemId)124, LandTestScene.StandBeside(session, outside.X, outside.Z));

        Assert.Equal(BlockId.Air, session.Scene.Grid.GetBlock(village.X, village.Y, village.Z));
        Assert.Equal(BlockId.OakStairs, session.Scene.Grid.GetBlock(outside.X, outside.Y, outside.Z));
    }

    [Theory]
    [MemberData(nameof(Pieces))]
    public void Given_APieceOnAProtectedColumn_When_ItIsHeldOn_Then_ItStaysAndTheHintSaysWhy(int id, BlockId block)
    {
        var session = ValleySession();
        var cell = BesideVillage(session);
        session.Scene.Grid.SetBlock(cell.X, cell.Y, cell.Z, block, block == BlockId.OakDoor ? BlockState.Door.Pack(Facing.North, false, false, false) : (byte)0);
        if (block == BlockId.OakDoor)
        {
            session.Scene.Grid.SetBlock(cell.X, cell.Y + 1, cell.Z, block, BlockState.Door.Pack(Facing.North, false, false, true));
        }

        Assert.False(VoxelWalker.Gather(session, cell, maxTicks: 60));

        Assert.Equal(block, session.Scene.Grid.GetBlock(cell.X, cell.Y, cell.Z));
        Assert.Equal(4, session.Simulation.Inventory.Count((ItemId)id));
        Assert.NotEmpty(session.TakeHints());
    }

    [Theory]
    [MemberData(nameof(Pieces))]
    public void Given_APieceOnAnUnprotectedColumnOfTheValley_When_ItIsHeldOn_Then_ItComesBackWhoseverLandItIs(int id, BlockId block)
    {
        _ = block;
        var session = ValleySession();
        var cell = InMeadow(session);
        PlaceAt(session, (ItemId)id, cell);
        Assert.False(session.IsOwned(cell.X, cell.Z));

        Assert.True(VoxelWalker.Gather(session, cell));

        Assert.Equal(BlockId.Air, session.Scene.Grid.GetBlock(cell.X, cell.Y, cell.Z));
        Assert.Equal(4, session.Simulation.Inventory.Count((ItemId)id));
    }

    [Theory]
    [MemberData(nameof(Pieces))]
    public void Given_APieceOutsideTheValley_When_ItIsHeldOn_Then_ItComesBack(int id, BlockId block)
    {
        _ = block;
        var (session, cell) = OutsideTheValley();
        PlaceAt(session, (ItemId)id, cell);

        Assert.True(VoxelWalker.Gather(session, cell));

        Assert.Equal(BlockId.Air, session.Scene.Grid.GetBlock(cell.X, cell.Y, cell.Z));
        Assert.Equal(4, session.Simulation.Inventory.Count((ItemId)id));
    }

    [Fact]
    public void Given_AnOakPieceAndAPlankOnTheSameMeadowColumn_When_TheyAreHeldOn_Then_OnlyTheOakPieceComesBackSincePlanksNeedOwnedLand()
    {
        var session = ValleySession();
        _ = session.Simulation.GrantItems(BlockDefinition.PlanksItem, 1);
        var cell = InMeadow(session);
        var beside = cell with { X = cell.X + 1 };
        PlaceAt(session, (ItemId)124, cell);
        PlaceAt(session, BlockDefinition.PlanksItem, beside);

        Assert.True(VoxelWalker.Gather(session, cell));
        Assert.False(VoxelWalker.Gather(session, beside, maxTicks: 40));

        Assert.Equal(BlockId.Air, session.Scene.Grid.GetBlock(cell.X, cell.Y, cell.Z));
        Assert.Equal(BlockId.Planks, session.Scene.Grid.GetBlock(beside.X, beside.Y, beside.Z));
    }

    [Fact]
    public void Given_AnOakPieceUnderTheCrosshair_When_TheInteractButtonIsAsked_Then_ItWorksOnIt()
    {
        foreach (var block in Enum.GetValues<BlockId>().Where(BlockDefinition.IsOakPiece))
        {
            var hit = new BlockRayHit(new BlockPos(5, 11, 5), block, BlockFace.South, new BlockPos(5, 11, 6), 3000);

            Assert.Equal(new BlockPos(5, 11, 5), LiveVoxelInput.GatherFor(hit));
        }
    }

    [Theory]
    [InlineData(127, BlockId.OakFenceGate)]
    [InlineData(128, BlockId.OakDoor)]
    [InlineData(129, BlockId.OakTrapdoor)]
    public void Given_AnOakPieceOnAProtectedColumnOfTheVillage_When_ItIsOpenedAndClosed_Then_NoLandRuleStopsIt(int id, BlockId block)
    {
        _ = id;
        var session = ValleySession();
        var cell = BesideVillage(session);
        var grid = session.Scene.Grid;
        Assert.NotEqual(Protection.None, LandTestScene.RulesOf(session).ProtectionAt(cell.X, cell.Z));
        grid.SetBlock(cell.X, cell.Y, cell.Z, block, block == BlockId.OakDoor ? BlockState.Door.Pack(Facing.North, false, false, false) : (byte)0);
        if (block == BlockId.OakDoor)
        {
            grid.SetBlock(cell.X, cell.Y + 1, cell.Z, block, BlockState.Door.Pack(Facing.North, false, false, true));
        }

        session.Step([VoxelCommand.Toggle(cell.X, cell.Y, cell.Z)]);

        var toggled = Assert.Single(session.Simulation.Events, static e => e.Kind == SimulationEventKind.PieceToggled);
        Assert.Equal(1, toggled.Amount);
        Assert.DoesNotContain(session.Simulation.Events, static e => e.Kind is SimulationEventKind.PlaceRefused or SimulationEventKind.ToggleRefused);
        Assert.NotEqual(0, grid.GetState(cell.X, cell.Y, cell.Z) & (block == BlockId.OakTrapdoor ? 8 : 4));

        session.Step([VoxelCommand.Toggle(cell.X, cell.Y, cell.Z)]);

        Assert.Equal(0, Assert.Single(session.Simulation.Events, static e => e.Kind == SimulationEventKind.PieceToggled).Amount);
        Assert.Empty(session.TakeHints());
    }
}
