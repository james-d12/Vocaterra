using Vocaterra.Game.Core.Event;
using Vocaterra.Game.Core.Items;
using Vocaterra.Game.Core.Mathematics;
using Vocaterra.Game.Core.Simulation;
using Vocaterra.Game.Core.Sound;
using Vocaterra.Game.Core.Voxel;
using static Vocaterra.Game.Core.Tests.Voxel.VoxelTestSupport;

namespace Vocaterra.Game.Core.Tests.Simulation;

/// <summary>
/// Opening and closing the oak door, fence gate and trapdoor (K07, building plan 3.6) in a flat world, through the simulation: commands in, grid out. The player stands at (32.5, 10, 32.5) facing north; the ground's top is y 9.
/// </summary>
public sealed class OakOpeningTests
{
    private const ItemId Gate = (ItemId)127;
    private const ItemId Door = (ItemId)128;
    private const ItemId Trapdoor = (ItemId)129;
    private const ItemId Slab = (ItemId)125;

    private const int U = 4096;
    private const int Feet = GroundTop + 1;

    private static readonly BlockPos Ahead = new(32, Feet, 30);

    public static TheoryData<ItemId, BlockId> Pieces => new()
    {
        { Gate, BlockId.OakFenceGate },
        { Door, BlockId.OakDoor },
        { Trapdoor, BlockId.OakTrapdoor },
    };

    private static VoxelSimulation Sim(Action<VoxelGrid>? customise = null)
    {
        var sim = FlatSim(customise);
        foreach (var item in new[] { Gate, Door, Trapdoor, Slab })
        {
            _ = sim.GrantItems(item, 8);
        }

        return sim;
    }

    private static void Place(VoxelSimulation sim, ItemId item, BlockPos cell, int yaw = 0) => sim.Step([VoxelCommand.Look(yaw, 0), VoxelCommand.Place(item, cell.X, cell.Y, cell.Z)]);

    private static void Toggle(VoxelSimulation sim, BlockPos cell) => sim.Step([VoxelCommand.Toggle(cell.X, cell.Y, cell.Z)]);

    private static BlockId BlockAt(VoxelSimulation sim, BlockPos cell) => sim.Grid.GetBlock(cell.X, cell.Y, cell.Z);

    private static byte StateAt(VoxelSimulation sim, BlockPos cell) => sim.Grid.GetState(cell.X, cell.Y, cell.Z);

    private static bool IsOpen(VoxelSimulation sim, BlockPos cell) => BlockAt(sim, cell) switch
    {
        BlockId.OakDoor => BlockState.Door.Open(StateAt(sim, cell)),
        BlockId.OakFenceGate => BlockState.Gate.Open(StateAt(sim, cell)),
        BlockId.OakTrapdoor => BlockState.Trapdoor.Open(StateAt(sim, cell)),
        _ => throw new InvalidOperationException("not an opening piece"),
    };

    // Puts the player's middle at a point in blocks (feet at the given layer), for a test that needs the body at an exact place.
    private static void Stand(VoxelSimulation sim, double x, int feetY, double z) => sim.Player.PlaceAt(sim.Grid, (int)(x * U), feetY * U, (int)(z * U));

    // Every block and state in the cube round the cell, except the cells named.
    private static List<(BlockId, byte)> Snapshot(VoxelSimulation sim, BlockPos centre, params BlockPos[] except)
    {
        var list = new List<(BlockId, byte)>();
        for (var dx = -2; dx <= 2; dx++)
        {
            for (var dy = -2; dy <= 3; dy++)
            {
                for (var dz = -2; dz <= 2; dz++)
                {
                    var at = new BlockPos(centre.X + dx, centre.Y + dy, centre.Z + dz);
                    if (!except.Contains(at))
                    {
                        list.Add((BlockAt(sim, at), StateAt(sim, at)));
                    }
                }
            }
        }

        return list;
    }

    [Theory]
    [MemberData(nameof(Pieces))]
    public void Given_EachOakPiece_When_ItIsToggledTwice_Then_ItOpensThenClosesAndOnlyTheOpenBitMoves(ItemId item, BlockId block)
    {
        var sim = Sim();
        Place(sim, item, Ahead);
        var closed = StateAt(sim, Ahead);
        Assert.Equal(block, BlockAt(sim, Ahead));
        Assert.False(IsOpen(sim, Ahead));
        var own = block == BlockId.OakDoor ? new[] { Ahead, Ahead with { Y = Feet + 1 } } : [Ahead];
        var around = Snapshot(sim, Ahead, own);

        Toggle(sim, Ahead);

        Assert.True(IsOpen(sim, Ahead));
        Assert.Equal(closed | (block == BlockId.OakTrapdoor ? 8 : 4), StateAt(sim, Ahead)); // the player stands south of a north-facing gate: it keeps its facing
        var toggled = Assert.Single(sim.Events, static e => e.Kind == SimulationEventKind.PieceToggled);
        Assert.Equal((Ahead.X, Ahead.Y, Ahead.Z, (int)block, 1), (toggled.X, toggled.Y, toggled.Z, toggled.Detail, toggled.Amount));
        Assert.Equal(around, Snapshot(sim, Ahead, own));

        Toggle(sim, Ahead);

        Assert.False(IsOpen(sim, Ahead));
        Assert.Equal(closed, StateAt(sim, Ahead));
        Assert.Equal(0, Assert.Single(sim.Events, static e => e.Kind == SimulationEventKind.PieceToggled).Amount);
        Assert.Equal(7, sim.Inventory.Count(item)); // toggling uses and gives nothing
        Assert.Equal(around, Snapshot(sim, Ahead, own));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Given_ADoor_When_EitherHalfIsToggled_Then_BothCellsFlipTogetherAndBackFromTheOtherHalf(bool lowerFirst)
    {
        var sim = Sim();
        Place(sim, Door, Ahead);
        var up = Ahead with { Y = Feet + 1 };
        var (first, second) = lowerFirst ? (Ahead, up) : (up, Ahead);

        Toggle(sim, first);

        Assert.True(BlockState.Door.Open(StateAt(sim, Ahead)));
        Assert.True(BlockState.Door.Open(StateAt(sim, up)));
        Assert.True(BlockState.Door.Upper(StateAt(sim, up)));
        Assert.False(BlockState.Door.Upper(StateAt(sim, Ahead)));

        Toggle(sim, second);

        Assert.False(BlockState.Door.Open(StateAt(sim, Ahead)));
        Assert.False(BlockState.Door.Open(StateAt(sim, up)));
    }

    [Fact]
    public void Given_AGatePlacedFromTheSouth_When_ItIsOpenedFromBothSides_Then_ItSwingsAwayFromWhereThePlayerStands()
    {
        // placed facing north (away from the player, who is in the south): from there it keeps its facing as it opens
        var south = Sim();
        Place(south, Gate, Ahead);
        Toggle(south, Ahead);
        Assert.Equal(BlockState.Gate.Pack(Facing.North, true), StateAt(south, Ahead));

        // with the player on the side its facing points to (north of it) the facing turns round
        var north = Sim();
        Place(north, Gate, Ahead);
        Stand(north, 32.5, Feet, 28.5);
        Toggle(north, Ahead);
        Assert.Equal(BlockState.Gate.Pack(Facing.South, true), StateAt(north, Ahead));

        // closing keeps the facing; from the north again (now the side opposite its facing) it opens without turning
        Toggle(north, Ahead);
        Assert.Equal(BlockState.Gate.Pack(Facing.South, false), StateAt(north, Ahead));
        Toggle(north, Ahead);
        Assert.Equal(BlockState.Gate.Pack(Facing.South, true), StateAt(north, Ahead));
    }

    [Theory]
    [InlineData(1024, 34.5, 30.5, Facing.West)] // placed facing east; the player east of it
    [InlineData(1024, 28.5, 30.5, Facing.East)] // the player west of it
    [InlineData(2048, 32.5, 32.5, Facing.North)] // placed facing south; the player south of it, on the side it points to
    [InlineData(2048, 32.5, 28.5, Facing.South)] // the player north of it
    public void Given_AGateFacingEastOrSouth_When_ItIsOpened_Then_TheFacingTurnsOnlyWhenThePlayerIsOnTheSideItPointsTo(int yaw, double playerX, double playerZ, Facing expected)
    {
        var sim = Sim();
        var cell = new BlockPos(32, Feet, 30);
        Stand(sim, 32.5, Feet, 32.5);
        Place(sim, Gate, cell, yaw);
        var placed = BlockState.Gate.FacingOf(StateAt(sim, cell));
        Assert.Equal(yaw == 1024 ? Facing.East : Facing.South, placed);
        Stand(sim, playerX, Feet, playerZ);

        Toggle(sim, cell);

        Assert.True(BlockState.Gate.Open(StateAt(sim, cell)));
        Assert.Equal(expected, BlockState.Gate.FacingOf(StateAt(sim, cell)));
    }

    [Fact]
    public void Given_AnOpenDoorAndAPlayerInItsDoorway_When_ItIsClosed_Then_ItIsRefusedAndNothingChanges()
    {
        var overlapped = 0;
        foreach (var yaw in new[] { 0, 2048 })
        {
            foreach (var z in new[] { 30.2, 30.8 })
            {
                var sim = Sim();
                Place(sim, Door, Ahead, yaw);
                Toggle(sim, Ahead);
                var up = Ahead with { Y = Feet + 1 };
                var open = (StateAt(sim, Ahead), StateAt(sim, up));
                Stand(sim, 32.5, Feet, z);
                var closed = BlockState.Door.Pack(BlockState.Door.FacingOf(open.Item1), false, BlockState.Door.HingeRight(open.Item1), false);
                if (!sim.OverlapsPlayer(Ahead, BlockId.OakDoor, closed))
                {
                    continue;
                }

                overlapped++;
                Toggle(sim, Ahead);

                Assert.Equal(open, (StateAt(sim, Ahead), StateAt(sim, up)));
                var refusal = Assert.Single(sim.Events);
                Assert.Equal(SimulationEventKind.ToggleRefused, refusal.Kind);
                Assert.Equal((int)ToggleRefusal.WouldTrapPlayer, refusal.Amount);
            }
        }

        Assert.True(overlapped >= 2, "the body must stand in the closed panel's place in at least two set-ups");
    }

    [Fact]
    public void Given_ATrapdoorOpenWithThePlayersFeetInItsCell_When_ItIsClosed_Then_ItIsRefused()
    {
        var cell = new BlockPos(32, GroundTop, 32);
        var sim = Sim(static g => g.SetBlock(32, GroundTop, 32, BlockId.Air));
        sim.Grid.SetBlock(cell.X, cell.Y, cell.Z, BlockId.OakTrapdoor, BlockState.Trapdoor.Pack(Facing.North, top: false, open: true));
        Stand(sim, 32.5, GroundTop, 32.5); // a closed bottom trapdoor's slab (3/16) would cut through her feet

        Toggle(sim, cell);

        Assert.True(IsOpen(sim, cell));
        Assert.Equal((int)ToggleRefusal.WouldTrapPlayer, Assert.Single(sim.Events, static e => e.Kind == SimulationEventKind.ToggleRefused).Amount);
    }

    [Fact]
    public void Given_APieceOutOfReach_When_ItIsToggled_Then_ItIsRefusedAndNothingChanges()
    {
        var sim = Sim();
        var far = new BlockPos(32, Feet, 20);
        sim.Grid.SetBlock(far.X, far.Y, far.Z, BlockId.OakFenceGate, BlockState.Gate.Pack(Facing.North, false));

        Toggle(sim, far);

        Assert.False(IsOpen(sim, far));
        Assert.Equal((int)ToggleRefusal.OutOfReach, Assert.Single(sim.Events).Amount);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Given_ADoorOrAGate_When_ThePlayerWalksAtItClosedOrOpen_Then_OnlyTheOpenOneLetsHerThrough(bool door)
    {
        float WalkNorth(bool open)
        {
            var sim = Sim();
            Place(sim, door ? Door : Gate, Ahead);
            if (open)
            {
                Toggle(sim, Ahead);
            }

            Run(sim, 120, VoxelCommand.Look(0, 0), VoxelCommand.MoveRelative(0, 1));
            return sim.Player.CenterZ / (float)U;
        }

        Assert.True(WalkNorth(open: false) > 30.4, "closed, it stops her at the cell's south side");
        Assert.True(WalkNorth(open: true) < 29, "open, she walks through its doorway");
    }

    [Fact]
    public void Given_ATrapdoorOverAHole_When_ItIsClosedOrOpen_Then_ThePlayerStandsOnItClosedAndFallsThroughOpen()
    {
        var cell = new BlockPos(32, GroundTop, 32);
        int FeetAfterSettling(bool open)
        {
            var sim = Sim(static g =>
            {
                g.SetBlock(32, GroundTop, 32, BlockId.Air);
                g.SetBlock(32, GroundTop - 1, 32, BlockId.Air);
                g.SetBlock(32, GroundTop - 2, 32, BlockId.Air);
            });
            sim.Grid.SetBlock(cell.X, cell.Y, cell.Z, BlockId.OakTrapdoor, BlockState.Trapdoor.Pack(Facing.North, top: false, open: open));
            Stand(sim, 32.5, Feet + 1, 32.5);
            Run(sim, 120);
            return sim.Player.MinY;
        }

        Assert.True(FeetAfterSettling(open: false) >= (GroundTop * U) + (3 * U / 16) - 8, "a closed bottom trapdoor holds her at the top of its slab");
        Assert.True(FeetAfterSettling(open: true) < (GroundTop - 1) * U, "an open one lets her fall through the cell");
    }

    [Fact]
    public void Given_ThePlayerStandingOnAClosedTrapdoor_When_ItIsOpened_Then_TheyDrop()
    {
        var cell = new BlockPos(32, GroundTop, 32);
        var sim = Sim(static g =>
        {
            g.SetBlock(32, GroundTop, 32, BlockId.Air);
            g.SetBlock(32, GroundTop - 1, 32, BlockId.Air);
        });
        sim.Grid.SetBlock(cell.X, cell.Y, cell.Z, BlockId.OakTrapdoor, BlockState.Trapdoor.Pack(Facing.North, top: false, open: false));
        Stand(sim, 32.5, Feet, 32.5);
        Run(sim, 40);
        var standing = sim.Player.MinY;

        Toggle(sim, cell);
        Run(sim, 60);

        Assert.True(IsOpen(sim, cell));
        Assert.True(sim.Player.MinY < standing - U);
    }

    [Fact]
    public void Given_ARightClickOnADoorWhileHoldingAPlaceableItem_When_TheFrameIsPlayed_Then_ItTogglesAndPlacesNothing()
    {
        var sim = Sim();
        Place(sim, Door, Ahead);
        var dy = (Feet + 0.5) - (sim.Player.EyeY / (double)U);
        var look = Math.Atan2(dy, sim.Player.EyeZ / (double)U - 30.5) * Angles.StepsPerTurn / (2 * Math.PI);
        sim.Step([VoxelCommand.Look(0, Angles.ClampPitch((int)Math.Round(look)))]);
        var target = sim.Target;
        Assert.Equal(BlockId.OakDoor, target?.Id);
        var stack = new ItemStack(Slab, 1);
        Assert.NotNull(LiveVoxelInput.PlacementFor(stack, target)); // the slab would have been placed...
        var toggle = LiveVoxelInput.ToggleFor(target);
        Assert.Equal(target!.Value.Block, toggle); // ...but the door is what the right click works on

        var live = new LiveVoxelInput();
        live.SetFrame(0, 0, false, null, null, null, toggle: toggle);
        var commands = new List<VoxelCommand>();
        live.Fill(commands);
        var slabs = sim.Inventory.Count(Slab);
        sim.Step(commands);

        Assert.Contains(VoxelCommand.Toggle(toggle!.Value.X, toggle.Value.Y, toggle.Value.Z), commands);
        Assert.DoesNotContain(commands, static c => c.Kind == VoxelCommandKind.Place);
        Assert.True(BlockState.Door.Open(StateAt(sim, Ahead)));
        Assert.Equal(slabs, sim.Inventory.Count(Slab));
        Assert.DoesNotContain(sim.Events, static e => e.Kind == SimulationEventKind.BlockPlaced);

        commands.Clear();
        live.Fill(commands); // the press is taken once
        Assert.Empty(commands);
    }

    [Theory]
    [InlineData(BlockId.Door)]
    [InlineData(BlockId.Fence)]
    [InlineData(BlockId.Planks)]
    [InlineData(BlockId.OakStairs)]
    public void Given_TheScenesOwnDoorOrFenceOrAnotherBlock_When_ItIsToggled_Then_NothingHappensAndNoRightClickToggleIsAsked(BlockId block)
    {
        var sim = Sim();
        sim.Grid.SetBlock(Ahead.X, Ahead.Y, Ahead.Z, block);
        var before = (BlockAt(sim, Ahead), StateAt(sim, Ahead));

        Toggle(sim, Ahead);

        Assert.Equal(before, (BlockAt(sim, Ahead), StateAt(sim, Ahead)));
        Assert.Empty(sim.Events);
        Assert.False(VoxelSimulation.IsOpenable(block));
    }

    [Fact]
    public void Given_ToggleEvents_When_TheyAreMapped_Then_OpeningAndClosingSoundAndARefusalIsSilent()
    {
        var mapper = new SoundEventMapper();
        static BlockId At(int x, int y, int z) => BlockId.Air;

        Assert.Equal([SoundCue.DoorOpen], mapper.ForSimulation(new SimulationEvent(SimulationEventKind.PieceToggled, 1, 1, 2, 3, (int)BlockId.OakDoor, 1), At));
        Assert.Equal([SoundCue.DoorClose], mapper.ForSimulation(new SimulationEvent(SimulationEventKind.PieceToggled, 1, 1, 2, 3, (int)BlockId.OakDoor, 0), At));
        Assert.Empty(mapper.ForSimulation(new SimulationEvent(SimulationEventKind.ToggleRefused, 1, 1, 2, 3, (int)BlockId.OakDoor, 2), At));
    }

    [Fact]
    public void Given_AnOpenAndAClosedGate_When_NpcPlanningAsksWhetherTheyBlock_Then_OnlyTheClosedOneDoes()
    {
        var sim = Sim();
        var gate = new BlockPos(30, Feet, 30);
        sim.Grid.SetBlock(gate.X, gate.Y, gate.Z, BlockId.OakFenceGate, BlockState.Gate.Pack(Facing.North, false));
        Assert.True(sim.Grid.BlocksBody(gate.X, gate.Y, gate.Z));

        Toggle(sim, gate);

        // BlocksBody is what the walk planner and the stand-off read: an open piece plans as free, a closed one as a wall. NPCs never toggle one themselves.
        Assert.False(sim.Grid.BlocksBody(gate.X, gate.Y, gate.Z));
    }
}
