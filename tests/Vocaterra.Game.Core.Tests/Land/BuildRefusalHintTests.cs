using Vocaterra.Game.Core.Items;
using Vocaterra.Game.Core.Session;
using Vocaterra.Game.Core.Simulation;
using Vocaterra.Game.Core.Tests.TestSupport;
using Vocaterra.Game.Core.Voxel;

namespace Vocaterra.Game.Core.Tests.Land;

/// <summary>A refused placement or toggle says why on the hint line (K13), once for a repeated press, and a successful one says nothing.</summary>
public sealed class BuildRefusalHintTests
{
    private const ItemId Log = ItemId.Wood; // K15: madera places the log
    private const ItemId Door = (ItemId)128;

    private static (VoxelSession Session, BlockPos Cell) Meadow()
    {
        var session = TestGame.NewSession(LandTestScene.Seed);
        _ = session.Simulation.GrantItems(Log, 8);
        _ = session.Simulation.GrantItems(Door, 4);
        var (x, z) = LandTestScene.NorthPlot;
        var cell = LandTestScene.StandBeside(session, x + 5, z + 5);
        _ = session.TakeHints();
        return (session, cell);
    }

    private static void Place(VoxelSession session, ItemId item, BlockPos cell) => session.Step([VoxelCommand.Place(item, cell.X, cell.Y, cell.Z)]);

    private static void Toggle(VoxelSession session, BlockPos cell) => session.Step([VoxelCommand.Toggle(cell.X, cell.Y, cell.Z)]);

    private static string Text(string key) => TestGame.Locale.Ui(key);

    [Fact]
    public void Given_ACellOutOfReach_When_APieceIsPlaced_Then_TheFarHintShows()
    {
        var (session, cell) = Meadow();

        Place(session, Log, cell with { X = cell.X + 40 });

        Assert.Equal(["Too far away. Move closer."], session.TakeHints());
    }

    [Fact]
    public void Given_AFilledCell_When_APieceIsPlacedThere_Then_TheOccupiedHintShows()
    {
        var (session, cell) = Meadow();
        Place(session, Log, cell);
        Assert.Empty(session.TakeHints());

        Place(session, Log, cell);

        Assert.Equal([Text("buildOccupied")], session.TakeHints());
    }

    [Fact]
    public void Given_ACellWithNothingNextToIt_When_APieceIsPlaced_Then_TheNeighbourHintShows()
    {
        var (session, cell) = Meadow();

        Place(session, Log, cell with { Y = cell.Y + 3 });

        Assert.Equal([Text("buildNoNeighbour")], session.TakeHints());
    }

    [Fact]
    public void Given_ADoorCellWithABlockAbove_When_ADoorIsPlaced_Then_TheNoRoomHintShows()
    {
        var (session, cell) = Meadow();
        var next = cell with { X = cell.X + 1 };
        Place(session, Log, cell);
        Place(session, Log, cell with { Y = cell.Y + 1 });
        Place(session, Log, next with { Y = next.Y + 1 });
        Assert.Empty(session.TakeHints());

        Place(session, Door, next);

        Assert.Equal([Text("buildNoRoom")], session.TakeHints());
    }

    [Fact]
    public void Given_APlantAndGroundThatIsNotGrass_When_ThePlantIsPlaced_Then_TheWrongGroundHintShows()
    {
        var (session, cell) = Meadow();
        var grid = session.Scene.Grid;
        grid.SetBlock(cell.X, cell.Y - 1, cell.Z, BlockId.Dirt);
        var tallGrass = (ItemId)132;
        _ = session.Simulation.GrantItems(tallGrass, 1);
        var before = grid.GetBlock(cell.X, cell.Y, cell.Z); // the meadow may have its own plant in the cell
        _ = session.TakeHints();

        Place(session, tallGrass, cell);

        Assert.Equal([Text("buildWrongGround")], session.TakeHints());
        Assert.Equal(before, grid.GetBlock(cell.X, cell.Y, cell.Z));
        Assert.Equal("That plant will not grow there. Try a block of grass.", Text("buildWrongGround"));
    }

    [Fact]
    public void Given_ThePlayersOwnCell_When_APieceIsPlacedThere_Then_TheStandingInTheWayHintShows()
    {
        var (session, _) = Meadow();

        Place(session, Log, session.Simulation.Player.FeetBlock);

        Assert.Equal([Text("buildOverlaps")], session.TakeHints());
    }

    [Fact]
    public void Given_AGoodCell_When_APieceIsPlacedAndToggled_Then_NoHintShows()
    {
        var (session, cell) = Meadow();

        Place(session, Door, cell);
        Toggle(session, cell);
        Toggle(session, cell);

        Assert.Equal(BlockId.OakDoor, session.Scene.Grid.GetBlock(cell.X, cell.Y, cell.Z));
        Assert.Empty(session.TakeHints());
    }

    [Fact]
    public void Given_ATrapdoorOutOfReach_When_ItIsToggled_Then_TheFarHintShows()
    {
        var (session, cell) = Meadow();
        var far = cell with { X = cell.X + 40 };
        session.Scene.Grid.SetBlock(far.X, far.Y, far.Z, BlockId.OakTrapdoor, BlockState.Trapdoor.Pack(Facing.North, top: false, open: false));

        Toggle(session, far);

        Assert.Equal([Text("toggleFar")], session.TakeHints());
    }

    [Fact]
    public void Given_AnOpenTrapdoorAtThePlayersFeet_When_ItIsClosed_Then_TheShutInHintShows()
    {
        var (session, _) = Meadow();
        var feet = session.Simulation.Player.FeetBlock;
        session.Scene.Grid.SetBlock(feet.X, feet.Y, feet.Z, BlockId.OakTrapdoor, BlockState.Trapdoor.Pack(Facing.North, top: false, open: true));

        Toggle(session, feet);

        Assert.Equal(["That would shut you in."], session.TakeHints());
    }

    [Fact]
    public void Given_ARepeatedRefusal_When_ItHappensWithinTheQuietTime_Then_TheHintShowsOnceAndAgainAfterwards()
    {
        var (session, cell) = Meadow();
        var far = cell with { X = cell.X + 40 };

        for (var i = 0; i < 5; i++)
        {
            Place(session, Log, far);
        }

        Assert.Single(session.TakeHints());
        for (var i = 0; i < VoxelSession.BuildHintQuietTicks; i++)
        {
            session.Step([]);
        }

        Place(session, Log, far);
        Assert.Single(session.TakeHints());
    }

    [Fact]
    public void Given_AnotherRefusal_When_ItFollowsAtOnce_Then_ItsOwnHintShows()
    {
        var (session, cell) = Meadow();

        Place(session, Log, cell with { X = cell.X + 40 });
        Place(session, Log, cell with { Y = cell.Y + 3 });

        Assert.Equal(["Too far away. Move closer.", Text("buildNoNeighbour")], session.TakeHints());
    }
}
