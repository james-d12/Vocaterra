using Vocaterra.Game.Core.Event;
using Vocaterra.Game.Core.Save;
using Vocaterra.Game.Core.Simulation;
using Vocaterra.Game.Core.Sound;
using Vocaterra.Game.Core.Voxel;
using static Vocaterra.Game.Core.Tests.Voxel.VoxelTestSupport;

namespace Vocaterra.Game.Core.Tests.Simulation;

/// <summary>
/// The decorative tuft on a grass block is cleared by hand (G02): holding interact on a grass block the front-end draws a tuft on clears it in the tall grass's ticks, for nothing, marks the block (the state byte)
/// and leaves it standing; the next hold works on the block itself. The simulation cannot see the tufts, so the host gives it <see cref="VoxelSimulation.TuftAt"/>; with none the grass is as it was.
/// </summary>
public sealed class TuftClearingTests
{
    // In the flat scene the player stands at (32.5, 10, 32.5); the grass block is the ground two blocks north of him, at y 9, with air above.
    private static readonly BlockPos Grass = new(32, GroundTop, 30);

    private static VoxelSimulation OnGrass(Func<int, int, int, bool>? tuftAt = null, Action<VoxelGrid>? more = null)
    {
        var sim = FlatSim(g =>
        {
            g.SetBlock(Grass.X, Grass.Y, Grass.Z, BlockId.Grass);
            g.SetBlock(Grass.X + 1, Grass.Y, Grass.Z, BlockId.Grass);
            more?.Invoke(g);
        });
        sim.TuftAt = tuftAt;
        return sim;
    }

    private static VoxelCommand Interact(BlockPos cell) => VoxelCommand.Interact(cell.X, cell.Y, cell.Z);

    private static BlockId BlockAt(VoxelSimulation sim, BlockPos cell) => sim.Grid.GetBlock(cell.X, cell.Y, cell.Z);

    private static bool Cut(VoxelSimulation sim, BlockPos cell) => BlockState.Grass.IsCut(sim.Grid.GetState(cell.X, cell.Y, cell.Z));

    private static bool Always(int x, int y, int z) => true;

    [Fact]
    public void Given_ATuftOnGrass_When_InteractIsHeld_Then_ItIsClearedInFourTicksTheBlockStaysMarkedAndNothingIsDropped()
    {
        var sim = OnGrass(Always);
        Assert.Equal(BlockDefinition.PlantClearTicks, sim.GatherTicksAt(Grass));

        for (var tick = 1; tick < BlockDefinition.PlantClearTicks; tick++)
        {
            sim.Step([Interact(Grass)]);
            Assert.False(Cut(sim, Grass));
            Assert.Equal((tick, BlockDefinition.PlantClearTicks), (sim.Events.Single().Detail, sim.Events.Single().Amount)); // the bar's progress
        }

        sim.Step([Interact(Grass)]);

        Assert.Equal(BlockId.Grass, BlockAt(sim, Grass));
        Assert.True(Cut(sim, Grass));
        Assert.False(Cut(sim, Grass with { X = Grass.X + 1 })); // the next block's tuft is its own
        Assert.Equal([SimulationEventKind.GatherProgress, SimulationEventKind.TuftCleared], sim.Events.Select(static e => e.Kind));
        Assert.All(sim.Inventory.Slots, static s => Assert.True(s.IsEmpty));
        Assert.Null(sim.GatherTarget);
        Assert.False(sim.TuftCovers(Grass));
        Assert.Equal(0, sim.GatherTicksAt(Grass)); // plain grass gathers for nothing: only the cheat breaks it
    }

    [Fact]
    public void Given_ATuftBeingCleared_When_TheHoldIsLetGo_Then_TheProgressIsLostAndTheTuftStays()
    {
        var sim = OnGrass(Always);

        Run(sim, 2, Interact(Grass));
        sim.Step([]);
        sim.Step([Interact(Grass)]);

        Assert.False(Cut(sim, Grass));
        Assert.Equal(1, sim.Events.Single().Detail);
    }

    [Fact]
    public void Given_AClearedTuft_When_TheBreakAllCheatHoldsOnTheGrassAgain_Then_TheBlockIsDugInTheCheatsTicks()
    {
        var sim = OnGrass(Always);
        sim.BreakAll = true;
        Run(sim, BlockDefinition.PlantClearTicks, Interact(Grass));
        Assert.True(Cut(sim, Grass));

        Run(sim, VoxelSimulation.BreakAllTicks - 1, Interact(Grass));
        Assert.Equal(BlockId.Grass, BlockAt(sim, Grass));
        sim.Step([Interact(Grass)]);

        Assert.Equal(BlockId.Air, BlockAt(sim, Grass));
        Assert.Contains(sim.Events, static e => e.Kind == SimulationEventKind.BlockRemoved);
        Assert.All(sim.Inventory.Slots, static s => Assert.True(s.IsEmpty));
    }

    [Fact]
    public void Given_TheBreakAllCheatAndATuft_When_InteractIsHeld_Then_TheTuftGoesFirstInTheSameTicksAsWithoutIt()
    {
        var sim = OnGrass(Always);
        sim.BreakAll = true;

        Run(sim, BlockDefinition.PlantClearTicks - 1, Interact(Grass));
        Assert.False(Cut(sim, Grass));
        sim.Step([Interact(Grass)]);

        Assert.Equal(BlockId.Grass, BlockAt(sim, Grass));
        Assert.True(Cut(sim, Grass));
    }

    [Fact]
    public void Given_NoTuftPredicate_When_InteractIsHeldOnGrass_Then_NothingHappensAndTheCheatBreaksItAsBefore()
    {
        var sim = OnGrass();

        Run(sim, 60, Interact(Grass));
        Assert.Equal(BlockId.Grass, BlockAt(sim, Grass));
        Assert.False(Cut(sim, Grass));
        Assert.Empty(sim.Events);
        Assert.False(sim.TuftCovers(Grass));

        sim.BreakAll = true;
        Run(sim, VoxelSimulation.BreakAllTicks, Interact(Grass));
        Assert.Equal(BlockId.Air, BlockAt(sim, Grass));
    }

    [Fact]
    public void Given_APredicateThatDrawsNoTuft_When_InteractIsHeldOnGrass_Then_TheGrassIsNotMarked()
    {
        var sim = OnGrass(static (_, _, _) => false);

        Run(sim, 60, Interact(Grass));

        Assert.False(Cut(sim, Grass));
        Assert.Empty(sim.Events);
    }

    [Fact]
    public void Given_ATuftOnOneBlockOnly_When_TheOtherGrassIsHeld_Then_OnlyTheDrawnTuftIsCleared()
    {
        var other = Grass with { X = Grass.X + 1 };
        var sim = OnGrass((x, _, _) => x == Grass.X);

        Run(sim, 20, Interact(other));
        Assert.False(Cut(sim, other));
        Run(sim, BlockDefinition.PlantClearTicks, Interact(Grass));

        Assert.True(Cut(sim, Grass));
        Assert.False(Cut(sim, other));
    }

    [Fact]
    public void Given_ABlockOverTheGrass_When_InteractIsHeld_Then_NoTuftIsAskedFor()
    {
        var asked = 0;
        var sim = OnGrass((_, _, _) => ++asked > 0, g => g.SetBlock(Grass.X, Grass.Y + 1, Grass.Z, BlockId.TallGrass));

        Run(sim, 20, Interact(Grass));

        Assert.Equal(0, asked); // a plant over the grass is not a bare top: the layer draws none there
        Assert.False(sim.TuftCovers(Grass));
    }

    [Fact]
    public void Given_ANonGrassBlock_When_InteractIsHeld_Then_NoTuftIsAskedFor()
    {
        var asked = 0;
        var sim = OnGrass((_, _, _) => ++asked > 0);
        var stone = Grass with { X = Grass.X + 5 };

        Run(sim, 20, Interact(stone));

        Assert.Equal(0, asked);
        Assert.False(sim.TuftCovers(stone));
    }

    [Fact]
    public void Given_AMarkedTop_When_TheTuftIsAskedFor_Then_ThePredicateIsNotAskedAgain()
    {
        var asked = 0;
        var sim = OnGrass((_, _, _) => ++asked > 0);
        Run(sim, BlockDefinition.PlantClearTicks, Interact(Grass));
        var before = asked;

        Run(sim, 10, Interact(Grass));

        Assert.Equal(before, asked);
        Assert.True(Cut(sim, Grass));
    }

    [Fact]
    public void Given_AClearedTuft_When_TheGrassIsReplacedAndPlacedAgain_Then_ItHasNoMark()
    {
        var sim = OnGrass(Always);
        Run(sim, BlockDefinition.PlantClearTicks, Interact(Grass));
        Assert.True(Cut(sim, Grass));

        sim.Grid.SetBlock(Grass.X, Grass.Y, Grass.Z, BlockId.Dirt);
        Assert.Equal(0, sim.Grid.GetState(Grass.X, Grass.Y, Grass.Z));
        sim.Grid.SetBlock(Grass.X, Grass.Y, Grass.Z, BlockId.Grass);

        Assert.False(Cut(sim, Grass));
        Assert.True(sim.TuftCovers(Grass));
    }

    [Fact]
    public void Given_AClearedTuft_When_TheGridIsEditedByAPlainSetBlockOfGrass_Then_TheMarkIsDropped()
    {
        var sim = OnGrass(Always);
        Run(sim, BlockDefinition.PlantClearTicks, Interact(Grass));

        sim.Grid.SetBlock(Grass.X, Grass.Y, Grass.Z, BlockId.Grass); // the same block written with state 0

        Assert.False(Cut(sim, Grass));
    }

    [Fact]
    public void Given_ATuftOnGrass_When_TheTargetIsAskedFor_Then_TheGatherReachesTheGrassOnlyWithTheTuftRule()
    {
        var sim = OnGrass(Always);
        var hit = new BlockRayHit(Grass, BlockId.Grass, BlockFace.Up, Grass with { Y = Grass.Y + 1 }, 0);

        Assert.Null(LiveVoxelInput.GatherFor(hit));
        Assert.Equal(Grass, LiveVoxelInput.GatherFor(hit, tuftCovers: sim.TuftCovers));
        Run(sim, BlockDefinition.PlantClearTicks, Interact(Grass));
        Assert.Null(LiveVoxelInput.GatherFor(hit, tuftCovers: sim.TuftCovers)); // cleared: the grass is plain ground again
    }

    [Fact]
    public void Given_TheClearingOfATuft_When_ItsEventIsMapped_Then_APlantBreakSoundPlays()
    {
        var sim = OnGrass(Always);
        Run(sim, BlockDefinition.PlantClearTicks, Interact(Grass));
        var cleared = sim.Events.Single(static e => e.Kind == SimulationEventKind.TuftCleared);

        var cues = new SoundEventMapper().ForSimulation(cleared, (x, y, z) => sim.Grid.GetBlock(x, y, z));

        Assert.Equal([SoundCue.BreakLeaf], cues);
    }

    [Fact]
    public void Given_AClearedTuft_When_TheWorldIsSavedAndAppliedToAFreshBuild_Then_TheMarkIsStillThere()
    {
        var sim = OnGrass(Always);
        Run(sim, BlockDefinition.PlantClearTicks, Interact(Grass));
        var edits = VoxelGridDiff.Capture(sim.Grid);
        Assert.NotEmpty(edits);

        var fresh = OnGrass();
        VoxelGridDiff.Apply(fresh.Grid, edits);

        Assert.Equal(BlockId.Grass, BlockAt(fresh, Grass));
        Assert.True(Cut(fresh, Grass));
        Assert.False(Cut(fresh, Grass with { X = Grass.X + 1 }));
        Assert.Equal(sim.Grid.ComputeDigest(), fresh.Grid.ComputeDigest()); // the world part of the save digest sees the mark
    }

    [Fact]
    public void Given_AMarkOnGrass_When_AStateIsCheckedForTheBlock_Then_OnlyTheCutBitIsValid()
    {
        Assert.True(BlockState.IsValid(BlockId.Grass, 0));
        Assert.True(BlockState.IsValid(BlockId.Grass, BlockState.Grass.CutMark));
        Assert.False(BlockState.IsValid(BlockId.Grass, 2));
        Assert.False(BlockState.IsValid(BlockId.Dirt, BlockState.Grass.CutMark));
        Assert.Equal([(byte)0, BlockState.Grass.CutMark], BlockState.ValidStates(BlockId.Grass));
    }

    [Fact]
    public void Given_ACutMarkInASaveAppliedToAnotherBundle_When_ItIsWrittenByCell_Then_ItIsKept()
    {
        var sim = OnGrass();

        VoxelGridDiff.SetCell(sim.Grid, Grass.X, Grass.Y, Grass.Z, BlockId.Grass, BlockState.Grass.CutMark);

        Assert.True(Cut(sim, Grass));
    }

    [Theory]
    [InlineData(BlockId.WhiteFlower, true)]
    [InlineData(BlockId.YellowFlower, true)]
    [InlineData(BlockId.TallGrass, false)]
    [InlineData(BlockId.Fern, false)]
    public void Given_UndergrowthOnGrass_When_ItIsRemoved_Then_TheGrassBelowIsMarkedCutSoNoDecorativeTuftAppears(BlockId plant, bool dropsItem)
    {
        var above = Grass with { Y = Grass.Y + 1 };
        var sim = OnGrass(Always, g => g.SetBlock(above.X, above.Y, above.Z, plant));
        var ticks = BlockDefinition.Get(plant).GatherTicks;

        Run(sim, ticks, Interact(above));

        Assert.Equal(BlockId.Air, BlockAt(sim, above));
        Assert.Equal(BlockId.Grass, BlockAt(sim, Grass));
        Assert.True(Cut(sim, Grass));
        Assert.False(sim.TuftCovers(Grass));
        if (dropsItem)
        {
            var drop = BlockDefinition.Get(plant).Drop!.Value;
            Assert.Equal(1, sim.Inventory.Count(drop));
        }
        else
        {
            Assert.All(sim.Inventory.Slots, static s => Assert.True(s.IsEmpty));
        }
    }
}
