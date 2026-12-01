using Vocaterra.Game.Core.Simulation;
using Vocaterra.Game.Core.Tests.TestSupport;
using Vocaterra.Game.Core.Tests.Voxel;
using Vocaterra.Game.Core.Voxel;

namespace Vocaterra.Game.Core.Tests.Simulation;

/// <summary>The falling leaves on a hand-built world: a felled tree's crown falls over a second or two, a tree with wood left keeps its crown, and a neighbour's crown stays.</summary>
public sealed class LeafDecayTests
{
    private const int Ground = VoxelTestSupport.GroundTop + 1;

    // The generated crowns (StandardTrees): the squared reach of each layer, from the top down, and where the top layer stands above the trunk's top.
    private static readonly int[] OakCrown = [1, 5, 10, 10, 5];
    private static readonly int[] SpruceCone = [0, 1, 2, 2, 5, 5, 5, 10, 10, 10];

    private sealed class World
    {
        private long _tick;

        public World()
        {
            Grid = VoxelTestSupport.FlatScene().Grid;
            Decay = new LeafDecay(Grid, () => _tick);
            Grid.AddListener(Decay);
        }

        public VoxelGrid Grid { get; }

        public LeafDecay Decay { get; }

        public void Run(int ticks)
        {
            for (var i = 0; i < ticks; i++)
            {
                _tick++;
                _ = Decay.Step(_tick);
            }
        }

        public int LeavesLeft() => Grid.BlocksOfKind(BlockId.Leaves).Count() + Grid.BlocksOfKind(BlockId.SpruceLeaves).Count();
    }

    // Plants a tree as the generator does, without the ragged rim (a full crown is the farthest from the trunk a leaf can be). Returns the trunk's top.
    private static int Plant(VoxelGrid grid, int x, int z, int length, BlockId trunk, BlockId leaves, int[] profile, int topOffset)
    {
        var top = Ground - 1 + length;
        for (var y = Ground; y <= top; y++)
        {
            grid.SetBlock(x, y, z, trunk);
        }

        for (var k = 0; k < profile.Length; k++)
        {
            var y = top + topOffset - k;
            var limit = profile[k];
            for (var dz = -3; dz <= 3; dz++)
            {
                for (var dx = -3; dx <= 3; dx++)
                {
                    if ((dx * dx) + (dz * dz) <= limit && grid.GetBlock(x + dx, y, z + dz) == BlockId.Air)
                    {
                        grid.SetBlock(x + dx, y, z + dz, leaves);
                    }
                }
            }
        }

        return top;
    }

    private static int PlantOak(VoxelGrid grid, int x, int z) => Plant(grid, x, z, 5, BlockId.Trunk, BlockId.Leaves, OakCrown, 3);

    private static void Fell(VoxelGrid grid, int x, int z, int top)
    {
        for (var y = Ground; y <= top; y++)
        {
            grid.SetBlock(x, y, z, BlockId.Air);
        }
    }

    [Fact]
    public void Given_TheGeneratedCrowns_When_TheyStand_Then_EveryLeafIsHeldUp()
    {
        var world = new World();
        _ = PlantOak(world.Grid, 20, 20);
        _ = Plant(world.Grid, 40, 40, 11, BlockId.SpruceTrunk, BlockId.SpruceLeaves, SpruceCone, 1);

        var leaves = world.Grid.BlocksOfKind(BlockId.Leaves).Concat(world.Grid.BlocksOfKind(BlockId.SpruceLeaves)).ToList();

        Assert.NotEmpty(leaves);
        Assert.All(leaves, leaf => Assert.True(world.Decay.IsHeld(leaf), $"the leaf at {leaf} is not held up"));
        Assert.Equal(0, world.Decay.Queue.Count); // planting is placing: nothing loosens
    }

    [Fact]
    public void Given_AFelledTree_When_TheDecayRuns_Then_TheCrownFallsLeafByLeafWithinTheSpread()
    {
        var world = new World();
        var top = PlantOak(world.Grid, 20, 20);
        var crown = world.LeavesLeft();

        Fell(world.Grid, 20, 20, top);
        Assert.Equal(crown, world.Decay.Queue.Count);

        world.Run(LeafDecay.MinDelay - 1);
        Assert.Equal(crown, world.LeavesLeft()); // nothing falls at once

        world.Run(LeafDecay.Spread / 2);
        var halfway = world.LeavesLeft();
        Assert.InRange(halfway, 1, crown - 1); // some have fallen and some still hang: the crown thins out

        world.Run((LeafDecay.Spread / 2) + LeafDecay.StepInterval);
        Assert.Equal(0, world.LeavesLeft());
        Assert.Equal(0, world.Decay.Queue.Count);
    }

    [Fact]
    public void Given_ATreeCutAtTheFoot_When_WoodStillTouchesTheCrown_Then_NoLeafFalls()
    {
        var world = new World();
        _ = PlantOak(world.Grid, 20, 20);
        var crown = world.LeavesLeft();

        world.Grid.SetBlock(20, Ground, 20, BlockId.Air);
        world.Run(LeafDecay.MinDelay + LeafDecay.Spread + LeafDecay.StepInterval);

        Assert.Equal(crown, world.LeavesLeft());
    }

    [Fact]
    public void Given_TwoCrownsThatTouch_When_OneTreeIsFelled_Then_TheOtherKeepsItsLeaves()
    {
        var world = new World();
        var top = PlantOak(world.Grid, 20, 20);
        _ = PlantOak(world.Grid, 25, 20); // the crowns reach 3 each way, so they meet
        var neighbour = new BlockPos(25, top + 1, 20);

        Fell(world.Grid, 20, 20, top);
        world.Run(LeafDecay.MinDelay + LeafDecay.Spread + LeafDecay.StepInterval);

        Assert.Equal(BlockId.Leaves, world.Grid.GetBlock(25, top + 2, 20));
        Assert.Equal(BlockId.Leaves, world.Grid.GetBlock(22, top, 20)); // a leaf of the felled tree within reach of the other trunk is held by it
        Assert.Equal(BlockId.Air, world.Grid.GetBlock(18, top, 20)); // the far side falls
        Assert.True(world.Decay.IsHeld(neighbour));
    }

    [Fact]
    public void Given_LeavesWaitingToFall_When_WoodIsPutBackInTime_Then_TheyStay()
    {
        var world = new World();
        var top = PlantOak(world.Grid, 20, 20);
        var crown = world.LeavesLeft();

        Fell(world.Grid, 20, 20, top);
        world.Grid.SetBlock(20, top, 20, BlockId.OakLog, 0); // a log held in place at the trunk's top

        world.Run(LeafDecay.MinDelay + LeafDecay.Spread + LeafDecay.StepInterval);

        Assert.Equal(crown, world.LeavesLeft());
        Assert.Equal(0, world.Decay.Queue.Count);
    }

    [Fact]
    public void Given_ACellsDelay_When_ItIsAskedTwice_Then_ItIsTheSameAndOnAStepWithinTheSpread()
    {
        var cell = new BlockPos(7, 30, -4);

        var due = LeafDecay.DueFor(cell, 100);

        Assert.Equal(due, LeafDecay.DueFor(cell, 100));
        Assert.Equal(0, due % LeafDecay.StepInterval);
        Assert.InRange(due, 100 + LeafDecay.MinDelay, 100 + LeafDecay.MinDelay + LeafDecay.Spread + LeafDecay.StepInterval);
    }

    [Fact]
    public void Given_ASimulationWithLeavesWaiting_When_ItsStateIsSavedAndRestored_Then_TheyStillFall()
    {
        var simulation = GearItems.Sim();
        var top = PlantOak(simulation.Grid, 20, 20);
        Fell(simulation.Grid, 20, 20, top);
        var waiting = simulation.LeafDecay.Queue.Count;
        Assert.True(waiting > 0);

        var state = simulation.CaptureState();
        Assert.Equal(waiting, state.LeafDecay!.Count);
        var digest = simulation.ComputeStateDigest();
        simulation.LeafDecay.Queue.Clear();
        Assert.NotEqual(digest, simulation.ComputeStateDigest()); // the waiting leaves are part of the state

        simulation.Restore(state);
        Assert.Equal(digest, simulation.ComputeStateDigest());
        for (var i = 0; i < LeafDecay.MinDelay + LeafDecay.Spread + LeafDecay.StepInterval; i++)
        {
            simulation.Step();
        }

        Assert.Empty(simulation.Grid.BlocksOfKind(BlockId.Leaves));
    }
}
