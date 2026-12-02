using Vocaterra.Game.Core.Atmosphere;
using Vocaterra.Game.Core.Event;
using Vocaterra.Game.Core.Mathematics;
using Vocaterra.Game.Core.Save;
using Vocaterra.Game.Core.Simulation;
using Vocaterra.Game.Core.Tests.TestSupport;
using Vocaterra.Game.Core.Tests.Voxel;
using Vocaterra.Game.Core.World;

namespace Vocaterra.Game.Core.Tests.Simulation;

/// <summary>The simulation's day clock (E01, <c>VoxelSimulation.Atmosphere.cs</c>): the phase event at each boundary and never otherwise, determinism, the state's round trip, and the digest of a clock nobody moved.</summary>
public sealed class AtmosphereSimulationTests
{
    // A short day for the tests: 24 s is 1 440 ticks, so an hour is 60 ticks. Starting at 3, dawn is at tick 60, day at 180, dusk at 1 020, night at 1 140 and the next dawn at 1 500.
    private static readonly DayData Short = new(24, 4, 6, 20, 22, 3, 7);

    private static Scene Route(ulong seed = 42) => VoxelTestSupport.BuildRoute(seed);

    private static List<SimulationEvent> PhaseEvents(VoxelSimulation sim, int ticks)
    {
        var found = new List<SimulationEvent>();
        for (var i = 0; i < ticks; i++)
        {
            sim.Step();
            found.AddRange(sim.Events.Where(static e => e.Kind == SimulationEventKind.DayPhaseChanged));
        }

        return found;
    }

    [Fact]
    public void ThePhaseEventIsRaisedOnceAtEachBoundaryAndNotOtherwise()
    {
        var sim = VoxelSimulation.Create(Route(), TestItems.Catalogue, Short);

        var events = PhaseEvents(sim, 1600);

        Assert.Equal([(60L, DayPhase.Dawn), (180L, DayPhase.Day), (1020L, DayPhase.Dusk), (1140L, DayPhase.Night), (1500L, DayPhase.Dawn)], events.Select(static e => (e.Tick, (DayPhase)e.Detail)).ToArray());
    }

    [Fact]
    public void ANewSimulationRaisesNoEventForTheStartingPhase()
    {
        var sim = VoxelSimulation.Create(Route(), TestItems.Catalogue, Short);

        Assert.Equal(DayPhase.Night, sim.Phase);
        sim.Step();

        Assert.DoesNotContain(sim.Events, static e => e.Kind == SimulationEventKind.DayPhaseChanged);
    }

    [Fact]
    public void ASimulationBuiltWithoutGameDataUsesTheDefaultValues()
    {
        var sim = VoxelSimulation.Create(Route(), TestItems.Catalogue);

        Assert.Equal(DayData.Default, sim.Clock.Data);
        Assert.Equal(8, sim.Clock.HourAt(sim.Tick), 6);
    }

    [Fact]
    public void AWakeUpAndAHeldHourRaiseNoPhaseEventAndTheClockRunsOnFromThem()
    {
        var sim = VoxelSimulation.Create(Route(), TestItems.Catalogue, Short);
        VoxelTestSupport.Run(sim, 100); // dawn

        sim.WakeUp();
        Assert.Equal(7, sim.Clock.HourAt(sim.Tick), 6);
        Assert.Empty(PhaseEvents(sim, 30)); // the jump to day is no boundary
        sim.FreezeClock(21.9);
        Assert.Empty(PhaseEvents(sim, 500));
        sim.UnfreezeClock();
        var events = PhaseEvents(sim, 20);

        Assert.Equal([DayPhase.Night], events.Select(static e => (DayPhase)e.Detail).ToArray());
    }

    [Fact]
    public void TwoSimulationsGivenTheSameCommandsHaveTheSameClockAndDigest()
    {
        var a = VoxelSimulation.Create(Route(), TestItems.Catalogue, Short);
        var b = VoxelSimulation.Create(Route(), TestItems.Catalogue, Short);
        foreach (var sim in new[] { a, b })
        {
            VoxelTestSupport.Run(sim, 200, VoxelCommand.Move(1, 0), VoxelCommand.Look(Angles.FromDegrees(80), 0));
            sim.WakeUp();
            VoxelTestSupport.Run(sim, 300, VoxelCommand.Move(0, 1));
        }

        Assert.Equal(a.Clock.State, b.Clock.State);
        Assert.Equal(a.Clock.HourAt(a.Tick), b.Clock.HourAt(b.Tick));
        Assert.Equal(a.ComputeStateDigest(), b.ComputeStateDigest());
    }

    [Fact]
    public void ASimulationRestoredAfterAWakeUpHasTheSameHourAndContinuesTheSameWay()
    {
        var sim = VoxelSimulation.Create(Route(), TestItems.Catalogue, Short);
        VoxelTestSupport.Run(sim, 250, VoxelCommand.Move(1, 0));
        sim.WakeUp();
        VoxelTestSupport.Run(sim, 40, VoxelCommand.Move(1, 0));
        var state = sim.CaptureState();

        var restored = VoxelSimulation.Create(Route(), TestItems.Catalogue, Short);
        VoxelGridDiff.Apply(restored.Grid, VoxelGridDiff.Capture(sim.Grid));
        restored.Restore(state);

        Assert.NotNull(state.Atmosphere);
        Assert.Equal(sim.Clock.HourAt(sim.Tick), restored.Clock.HourAt(restored.Tick));
        Assert.Equal(sim.ComputeStateDigest(), restored.ComputeStateDigest());
        var a = PhaseEvents(sim, 1500);
        var b = PhaseEvents(restored, 1500);
        Assert.Equal(a, b);
        Assert.NotEmpty(a);
        Assert.Equal(sim.ComputeStateDigest(), restored.ComputeStateDigest());
    }

    [Fact]
    public void AStateOfADefaultClockCarriesNoClockAndRestoringItGivesTheDefault()
    {
        var sim = VoxelSimulation.Create(Route(), TestItems.Catalogue);
        VoxelTestSupport.Run(sim, 30);

        Assert.Null(sim.CaptureState().Atmosphere);
        sim.WakeUp();
        var moved = sim.CaptureState();
        Assert.NotNull(moved.Atmosphere);
        sim.Restore(moved with { Atmosphere = null });
        Assert.True(sim.Clock.State.IsDefault);
    }

    [Fact]
    public void TheDigestOfAClockNobodyMovedIsTheDigestBeforeTheClockExisted()
    {
        // The digest is pinned for a fresh route and for the route after 120 ticks of walking: both were taken before the clock was added to the digest.
        var sim = VoxelSimulation.Create(Route(), TestItems.Catalogue);
        var fresh = sim.ComputeStateDigest();
        VoxelTestSupport.Run(sim, 120, VoxelCommand.Move(1, 0));

        Assert.Equal(PinnedFresh, fresh);
        Assert.Equal(PinnedAfterWalking, sim.ComputeStateDigest());
    }

    [Fact]
    public void AMovedOrHeldClockChangesTheDigestAndMovingItBackRestoresIt()
    {
        var sim = VoxelSimulation.Create(Route(), TestItems.Catalogue);
        var before = sim.ComputeStateDigest();

        sim.FreezeClock(12);
        var held = sim.ComputeStateDigest();
        sim.UnfreezeClock();
        sim.WakeUp(); // the tick is 0 and the start hour 8, so the wake at 7 is an offset
        var woken = sim.ComputeStateDigest();

        Assert.NotEqual(before, held);
        Assert.NotEqual(before, woken);
        Assert.NotEqual(held, woken);
        sim.Clock.Restore(null);
        sim.Weather.Restore(null); // E04: the wake rolled the morning's weather too
        Assert.Equal(before, sim.ComputeStateDigest());
    }

    private const string PinnedFresh = "30e1d675d97d4520ca583f09a5ab7a30010eb60902f59fdda4c7458814236c22"; // G04: re-pinned (the generator version is 6 and world.json holds the springs); I-merge: re-pinned on the merged tree (the biomes series moved the world, the inventory series the active slots: 30, I03b); B02d: re-pinned (the generator version is 5); B11b: re-pinned (the generator version is 3 and the header carries the new underground.json); B05: re-pinned, the state digest is the header and the changed chunks (the route as built has none); B08a: re-pinned on the merged tree (the pass through the east ring: its road, its cutting and the rockfall that closes it); Y08: re-pinned (the ledge lost its tent, chest, crate and ring; the inn got two-cell beds and a counter block); Y06m: re-pinned; the route's world now holds the settlement's inn, so the grid digest moved (the clock still adds nothing: the version 8 fixture's digest, taken before the merge, loads strictly); B11: re-pinned (underground.json joins the header's generation hash and the generator version is 2)

    private const string PinnedAfterWalking = "afb2c55f7a48caf3f18d6709eab43f72ad163f9023a100bc840ebd2134b55463"; // G04: re-pinned with the one above; I-merge: re-pinned with the one above; B02d: re-pinned with the one above; B11b: re-pinned with the one above; B05: re-pinned with the one above; B08a: re-pinned on the merged tree with the one above; Y08: re-pinned with the one above; Y06m: re-pinned with the one above; B11: re-pinned with the one above
}
