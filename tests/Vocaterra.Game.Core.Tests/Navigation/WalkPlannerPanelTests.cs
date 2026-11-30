using Vocaterra.Game.Core.Navigation;
using Vocaterra.Game.Core.Voxel;
using static Vocaterra.Game.Core.Tests.Voxel.VoxelTestSupport;

namespace Vocaterra.Game.Core.Tests.Navigation;

/// <summary>K12: the walk planner lets a body past an open door, gate or trapdoor panel along the lane it leaves, and still treats a closed one and a fence as a wall.</summary>
public sealed class WalkPlannerPanelTests
{
    private const int Feet = GroundTop + 1;

    private static VoxelGrid Grid(BlockId id, byte state, bool tall = false)
    {
        var grid = FlatScene(g =>
        {
            g.SetBlock(32, Feet, 32, id, state);
            if (tall)
            {
                g.SetBlock(32, Feet + 1, 32, id, (byte)(state | 16));
            }
        }).Grid;
        return grid;
    }

    // A step from the south cell to the cell with the piece, and the way on from it.
    private static bool EntersAlongZ(VoxelGrid grid) => WalkPlanner.StepTo(grid, 32, Feet, 33, 32, 32) == Feet;

    private static bool EntersAlongX(VoxelGrid grid) => WalkPlanner.StepTo(grid, 31, Feet, 32, 32, 32) == Feet;

    [Fact]
    public void Given_AnOpenDoor_When_AWalkStepsAlongItsPanel_Then_ItPassesAndAClosedDoorBlocks()
    {
        var open = Grid(BlockId.OakDoor, BlockState.Door.Pack(Facing.North, true, false, false), tall: true);
        var closed = Grid(BlockId.OakDoor, BlockState.Door.Pack(Facing.North, false, false, false), tall: true);

        Assert.True(EntersAlongZ(open));
        Assert.False(EntersAlongX(open)); // across the panel
        Assert.False(EntersAlongZ(closed));
        Assert.True(open.BlocksBody(32, Feet, 32)); // the plain rule is unchanged
    }

    [Fact]
    public void Given_AnOpenHingeRightDoor_When_AWalkStepsAlongZ_Then_ItPasses()
    {
        Assert.True(EntersAlongZ(Grid(BlockId.OakDoor, BlockState.Door.Pack(Facing.North, true, true, false), tall: true)));
    }

    [Fact]
    public void Given_AnOpenGate_When_AWalkStepsIn_Then_ItPassesAndAClosedGateBlocks()
    {
        Assert.True(EntersAlongZ(Grid(BlockId.OakFenceGate, BlockState.Gate.Pack(Facing.North, true))));
        Assert.False(EntersAlongZ(Grid(BlockId.OakFenceGate, BlockState.Gate.Pack(Facing.North, false))));
        Assert.False(EntersAlongX(Grid(BlockId.OakFenceGate, BlockState.Gate.Pack(Facing.North, false))));
    }

    [Fact]
    public void Given_AnOpenTrapdoor_When_AWalkStepsAlongItsPanel_Then_ItPassesAndAClosedOneBlocks()
    {
        var open = Grid(BlockId.OakTrapdoor, BlockState.Trapdoor.Pack(Facing.North, false, true)); // the panel lies along x, against the south side
        Assert.True(EntersAlongX(open));
        Assert.False(EntersAlongZ(open));
        Assert.False(EntersAlongZ(Grid(BlockId.OakTrapdoor, BlockState.Trapdoor.Pack(Facing.North, false, false))));
        Assert.False(EntersAlongX(Grid(BlockId.OakTrapdoor, BlockState.Trapdoor.Pack(Facing.North, false, false))));
    }

    [Fact]
    public void Given_AFence_When_AWalkStepsIn_Then_ItBlocksFromEveryDirection()
    {
        var grid = FlatScene(g => g.SetBlock(32, Feet, 32, BlockId.Fence)).Grid;

        Assert.False(EntersAlongZ(grid));
        Assert.False(EntersAlongX(grid));
    }

    [Fact]
    public void Given_AnOpenDoorOnTheWay_When_APlanIsMade_Then_ItGoesStraightThrough()
    {
        var open = Grid(BlockId.OakDoor, BlockState.Door.Pack(Facing.North, true, false, false), tall: true);
        var closed = Grid(BlockId.OakDoor, BlockState.Door.Pack(Facing.North, false, false, false), tall: true);

        Assert.Equal([(32, 28)], WalkPlanner.Plan(open, new BlockPos(32, Feet, 36), 32, 28));
        Assert.True(WalkPlanner.Plan(closed, new BlockPos(32, Feet, 36), 32, 28)!.Count > 1);
    }
}
