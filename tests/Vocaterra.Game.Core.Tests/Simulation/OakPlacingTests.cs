using Vocaterra.Game.Core.Event;
using Vocaterra.Game.Core.Items;
using Vocaterra.Game.Core.Mathematics;
using Vocaterra.Game.Core.Simulation;
using Vocaterra.Game.Core.Voxel;
using static Vocaterra.Game.Core.Tests.Voxel.VoxelTestSupport;

namespace Vocaterra.Game.Core.Tests.Simulation;

/// <summary>
/// Placing and taking back the oak pieces in a flat world (K06, building plan 3.5): the block each item makes, the state worked out from the player's yaw and the click, the refusals on the true shape,
/// the slab that becomes a double slab, the door's two cells and the pieces coming back as items. The player stands at (32.5, 10, 32.5) facing north; the ground's top is y 9.
/// </summary>
public sealed class OakPlacingTests
{
    private const ItemId Log = ItemId.Wood; // K15: madera places the log
    private const ItemId Stairs = (ItemId)124;
    private const ItemId Slab = (ItemId)125;
    private const ItemId Fence = (ItemId)126;
    private const ItemId Gate = (ItemId)127;
    private const ItemId Door = (ItemId)128;
    private const ItemId Trapdoor = (ItemId)129;

    private const int U = 4096;
    private const int Feet = GroundTop + 1; // the y of the player's feet cell

    private static readonly BlockPos Ahead = new(32, Feet, 30); // two blocks north of the player, on the ground

    public static TheoryData<ItemId, BlockId> Pieces => new()
    {
        { Log, BlockId.OakLog },
        { Stairs, BlockId.OakStairs },
        { Slab, BlockId.OakSlab },
        { Fence, BlockId.OakFence },
        { Gate, BlockId.OakFenceGate },
        { Door, BlockId.OakDoor },
        { Trapdoor, BlockId.OakTrapdoor },
    };

    // yaw, facing: the quadrants, and the four exact diagonals, which belong to the facing clockwise of them
    public static TheoryData<int, Facing> Yaws => new()
    {
        { 0, Facing.North }, { 300, Facing.North }, { 511, Facing.North }, { 512, Facing.East }, { 1024, Facing.East }, { 1535, Facing.East },
        { 1536, Facing.South }, { 2048, Facing.South }, { 2559, Facing.South }, { 2560, Facing.West }, { 3072, Facing.West }, { 3583, Facing.West },
        { 3584, Facing.North }, { 4095, Facing.North }, { -1, Facing.North }, { -512, Facing.North }, { -513, Facing.West },
    };

    private static VoxelSimulation Sim(Action<VoxelGrid>? customise = null, int each = 8)
    {
        var sim = FlatSim(customise);
        foreach (var item in new[] { Log, Stairs, Slab, Fence, Gate, Door, Trapdoor })
        {
            _ = sim.GrantItems(item, each);
        }

        return sim;
    }

    private static void Place(VoxelSimulation sim, ItemId item, BlockPos cell, int yaw = 0) => sim.Step([VoxelCommand.Look(yaw, 0), VoxelCommand.Place(item, cell.X, cell.Y, cell.Z)]);

    private static BlockId BlockAt(VoxelSimulation sim, BlockPos cell) => sim.Grid.GetBlock(cell.X, cell.Y, cell.Z);

    private static byte StateAt(VoxelSimulation sim, BlockPos cell) => sim.Grid.GetState(cell.X, cell.Y, cell.Z);

    // Looks at a point of the world (in blocks) from the player's eye; returns the look command.
    private static VoxelCommand LookAt(VoxelSimulation sim, double x, double y, double z)
    {
        var (dx, dy, dz) = (x - (sim.Player.EyeX / (double)U), y - (sim.Player.EyeY / (double)U), z - (sim.Player.EyeZ / (double)U));
        var yaw = (int)Math.Round(Math.Atan2(dx, -dz) * Angles.StepsPerTurn / (2 * Math.PI));
        var pitch = (int)Math.Round(Math.Atan2(dy, Math.Sqrt((dx * dx) + (dz * dz))) * Angles.StepsPerTurn / (2 * Math.PI));
        return VoxelCommand.Look(Angles.Wrap(yaw), Angles.ClampPitch(pitch));
    }

    // Looks at a point, checks the crosshair is on the block face expected, and places the item in the cell in front of that face.
    private static BlockRayHit PlaceAimed(VoxelSimulation sim, ItemId item, double x, double y, double z, BlockFace expectedFace)
    {
        sim.Step([LookAt(sim, x, y, z)]);
        var hit = sim.Target ?? throw new InvalidOperationException($"nothing under the crosshair at {x},{y},{z}");
        Assert.Equal(expectedFace, hit.Face);
        sim.Step([VoxelCommand.Place(item, hit.Adjacent.X, hit.Adjacent.Y, hit.Adjacent.Z)]);
        return hit;
    }

    [Theory]
    [MemberData(nameof(Pieces))]
    public void Given_AnOakItem_When_ItIsPlaced_Then_ItsBlockStandsAndOneItemIsUsed(ItemId item, BlockId block)
    {
        var sim = Sim();

        Place(sim, item, Ahead);

        Assert.Equal(block, BlockAt(sim, Ahead));
        Assert.True(BlockState.IsValid(block, StateAt(sim, Ahead)));
        Assert.Equal(7, sim.Inventory.Count(item));
        Assert.Equal(block, BlockDefinition.PlacedBy(item));
        Assert.Equal(item, BlockDefinition.ItemFor(block));
        var placed = Assert.Single(sim.Events, static e => e.Kind == SimulationEventKind.BlockPlaced);
        Assert.Equal(((int)block, (int)item), (placed.Detail, placed.Amount));
    }

    [Fact]
    public void Given_WoodAndATorch_When_TheyArePlaced_Then_PlanksAndATorchStandAsBefore()
    {
        var sim = Sim();
        _ = sim.GrantItems(BlockDefinition.PlanksItem, 1);
        _ = sim.GrantItems(ItemId.Torch, 1);

        Place(sim, BlockDefinition.PlanksItem, Ahead);
        Place(sim, ItemId.Torch, Ahead with { X = 31 });

        Assert.Equal(BlockId.Planks, BlockAt(sim, Ahead));
        Assert.Equal(BlockId.Torch, BlockAt(sim, Ahead with { X = 31 }));
        Assert.Equal((byte)0, StateAt(sim, Ahead));
        Assert.All(Enum.GetValues<BlockId>().Where(static b => b != BlockId.Air), static b => Assert.Equal(BlockDefinition.IsOakPiece(b) || b == BlockId.Table, BlockDefinition.ItemFor(b) is not null));
    }

    [Theory]
    [MemberData(nameof(Yaws))]
    public void Given_AYaw_When_TheFacingIsAsked_Then_ItIsTheQuadrantAndADiagonalGoesClockwise(int yaw, Facing expected) =>
        Assert.Equal(expected, VoxelSimulation.FacingOf(yaw));

    [Theory]
    [MemberData(nameof(Yaws))]
    public void Given_APlayerFacingAQuadrant_When_StairsAreSet_Then_TheyClimbAwayFromThePlayer(int yaw, Facing expected)
    {
        var sim = Sim();

        Place(sim, Stairs, Ahead, yaw);

        Assert.Equal(BlockState.Stairs.Pack(expected, false), StateAt(sim, Ahead));
    }

    [Theory]
    [MemberData(nameof(Yaws))]
    public void Given_APlayerFacingAQuadrant_When_AGateAndATrapdoorAreSet_Then_BothFaceAwayFromThePlayer(int yaw, Facing expected)
    {
        var sim = Sim();
        var other = Ahead with { X = 34 };

        Place(sim, Gate, Ahead, yaw);
        Place(sim, Trapdoor, other, yaw);

        Assert.Equal(BlockState.Gate.Pack(expected, false), StateAt(sim, Ahead));
        Assert.Equal(BlockState.Trapdoor.Pack(expected, false, false), StateAt(sim, other));
    }

    [Theory]
    [InlineData(0, Facing.North)]
    [InlineData(1024, Facing.East)]
    [InlineData(2048, Facing.South)]
    [InlineData(3072, Facing.West)]
    [InlineData(512, Facing.East)]
    public void Given_APlayerFacingAQuadrant_When_ADoorIsSet_Then_BothCellsFaceTheYawWithTheUpperBitOnTheUpperOne(int yaw, Facing expected)
    {
        var sim = Sim();

        Place(sim, Door, Ahead, yaw);

        Assert.Equal(BlockState.Door.Pack(expected, false, false, false), StateAt(sim, Ahead));
        var up = Ahead with { Y = Ahead.Y + 1 };
        Assert.Equal(BlockId.OakDoor, BlockAt(sim, up));
        Assert.Equal(BlockState.Door.Pack(expected, false, false, true), StateAt(sim, up));
        Assert.Equal(7, sim.Inventory.Count(Door));
    }

    [Fact]
    public void Given_ADoorOnTheLeft_When_ASecondIsSetBesideIt_Then_ItsHingeIsOnTheRightSoTheyMakeADoubleDoor()
    {
        var sim = Sim();
        Place(sim, Door, Ahead); // facing north: the left is the west

        Place(sim, Door, Ahead with { X = 33 });
        Place(sim, Door, Ahead with { X = 35 }, yaw: 1024); // another door further east, facing east: nothing on its left (north)

        Assert.False(BlockState.Door.HingeRight(StateAt(sim, Ahead)));
        Assert.True(BlockState.Door.HingeRight(StateAt(sim, Ahead with { X = 33 })));
        Assert.True(BlockState.Door.HingeRight(StateAt(sim, new BlockPos(33, Feet + 1, 30))));
        Assert.False(BlockState.Door.HingeRight(StateAt(sim, Ahead with { X = 35 })));
    }

    [Fact]
    public void Given_ADoorWithItsLeftNeighbourFacingAnotherWay_When_ItIsSet_Then_ItsHingeStaysOnTheLeft()
    {
        var sim = Sim();
        Place(sim, Door, Ahead, yaw: 1024);

        Place(sim, Door, Ahead with { X = 33 }); // facing north; its left (west) holds a door that faces east

        Assert.False(BlockState.Door.HingeRight(StateAt(sim, Ahead with { X = 33 })));
    }

    [Theory]
    [MemberData(nameof(Yaws))]
    public void Given_AnyYaw_When_AnyPieceIsSet_Then_EveryStateWrittenIsValid(int yaw, Facing expected)
    {
        _ = expected;
        var sim = Sim();
        var x = 29;
        foreach (var item in new[] { Log, Stairs, Slab, Fence, Gate, Door, Trapdoor })
        {
            var cell = new BlockPos(x, Feet, 30);
            Place(sim, item, cell, yaw);
            var block = BlockAt(sim, cell);
            Assert.True(BlockDefinition.IsOakPiece(block));
            Assert.True(BlockState.IsValid(block, StateAt(sim, cell)), $"{block} state {StateAt(sim, cell)}");
            x += 1;
        }
    }

    [Fact]
    public void Given_AClickOnTheTopOfTheGround_When_PiecesAreSet_Then_StairsAndSlabsAreUprightAndTheLogStandsOnItsEnd()
    {
        var sim = Sim();

        PlaceAimed(sim, Stairs, 32.5, GroundTop + 1, 29.5, BlockFace.Up);
        PlaceAimed(sim, Slab, 33.5, GroundTop + 1, 29.5, BlockFace.Up);
        PlaceAimed(sim, Log, 34.5, GroundTop + 1, 29.5, BlockFace.Up);

        Assert.Equal(BlockState.Stairs.Pack(Facing.North, false), StateAt(sim, new BlockPos(32, Feet, 29)));
        Assert.Equal(BlockState.Slab.Pack(SlabKind.Bottom), StateAt(sim, new BlockPos(33, Feet, 29)));
        Assert.Equal(BlockState.Log.Pack(LogAxis.Y), StateAt(sim, new BlockPos(34, Feet, 29)));
    }

    [Fact]
    public void Given_ClicksOnTheSidesOfABlock_When_LogsAreSet_Then_TheAxisIsTheClickedFacesAxis()
    {
        var sim = Sim(g =>
        {
            g.SetBlock(32, Feet, 28, BlockId.Stone);
            g.SetBlock(31, Feet, 30, BlockId.Stone);
        });

        PlaceAimed(sim, Log, 32.5, Feet + 0.4, 29.0, BlockFace.South); // the south face: the log goes north to south
        var east = PlaceAimed(sim, Log, 32.0, Feet + 0.4, 30.5, BlockFace.East);

        Assert.Equal(BlockState.Log.Pack(LogAxis.Z), StateAt(sim, new BlockPos(32, Feet, 29)));
        Assert.Equal(BlockId.OakLog, BlockAt(sim, east.Adjacent));
        Assert.Equal(BlockState.Log.Pack(LogAxis.X), StateAt(sim, east.Adjacent));
    }

    [Fact]
    public void Given_TheUndersideOfABlock_When_StairsSlabsAndTrapdoorsAreSet_Then_TheyAreUpsideDownOrOnTop()
    {
        var sim = Sim(g =>
        {
            for (var x = 31; x <= 33; x++)
            {
                g.SetBlock(x, Feet + 2, 30, BlockId.Stone); // a ceiling two blocks above the ground, in front of the player
            }
        });

        PlaceAimed(sim, Stairs, 31.5, Feet + 2, 30.5, BlockFace.Down);
        PlaceAimed(sim, Slab, 32.5, Feet + 2, 30.5, BlockFace.Down);
        PlaceAimed(sim, Trapdoor, 33.5, Feet + 2, 30.5, BlockFace.Down);

        Assert.Equal(BlockState.Stairs.Pack(Facing.North, true), StateAt(sim, new BlockPos(31, Feet + 1, 30)));
        Assert.Equal(BlockState.Slab.Pack(SlabKind.Top), StateAt(sim, new BlockPos(32, Feet + 1, 30)));
        Assert.Equal(BlockState.Trapdoor.Pack(Facing.North, true, false), StateAt(sim, new BlockPos(33, Feet + 1, 30)));
    }

    [Theory]
    [InlineData(0.8, true)]
    [InlineData(0.55, true)]
    [InlineData(0.45, false)]
    [InlineData(0.2, false)]
    public void Given_TheSideOfABlock_When_AStairIsSetOnItsUpperOrLowerHalf_Then_ItIsUpsideDownOnlyOnTheUpperHalf(double height, bool upsideDown)
    {
        var wall = new BlockPos(32, Feet, 28);
        var sim = Sim(g => g.SetBlock(wall.X, wall.Y, wall.Z, BlockId.Stone));

        var hit = PlaceAimed(sim, Stairs, 32.5, Feet + height, 29.0, BlockFace.South);

        Assert.Equal(upsideDown, hit.HitY >= 2048);
        Assert.Equal(BlockState.Stairs.Pack(Facing.North, upsideDown), StateAt(sim, new BlockPos(32, Feet, 29)));
        _ = sim.Grid.GetBlock(32, Feet, 29);
    }

    [Fact]
    public void Given_TheSideOfABlock_When_ASlabIsSetOnItsUpperHalf_Then_ItIsATopSlab()
    {
        var sim = Sim(g => g.SetBlock(32, Feet, 28, BlockId.Stone));

        PlaceAimed(sim, Slab, 32.5, Feet + 0.8, 29.0, BlockFace.South);

        Assert.Equal(BlockState.Slab.Pack(SlabKind.Top), StateAt(sim, new BlockPos(32, Feet, 29)));
    }

    [Fact]
    public void Given_ABottomSlab_When_ASlabIsSetOnItsTop_Then_ItBecomesADoubleSlabAndOneSlabIsTaken()
    {
        var sim = Sim();
        PlaceAimed(sim, Slab, 32.5, GroundTop + 1, 29.5, BlockFace.Up);
        var slab = new BlockPos(32, Feet, 29);
        Assert.Equal(7, sim.Inventory.Count(Slab));

        var hit = PlaceAimed(sim, Slab, 32.5, Feet + 0.5, 29.5, BlockFace.Up);

        Assert.Equal(slab, hit.Block);
        Assert.Equal(slab, hit.Adjacent); // the face is inside the cell: the click was on the slab's open half
        Assert.Equal(BlockId.OakSlab, BlockAt(sim, slab));
        Assert.Equal(BlockState.Slab.Pack(SlabKind.Double), StateAt(sim, slab));
        Assert.Equal(6, sim.Inventory.Count(Slab));
        Assert.Equal(BlockId.Air, BlockAt(sim, slab with { Y = Feet + 1 }));
    }

    [Fact]
    public void Given_ADoubleSlab_When_AnotherSlabIsSetOnIt_Then_ItGoesAboveAndTheDoubleStays()
    {
        var sim = Sim();
        PlaceAimed(sim, Slab, 32.5, GroundTop + 1, 29.5, BlockFace.Up);
        PlaceAimed(sim, Slab, 32.5, Feet + 0.5, 29.5, BlockFace.Up);

        PlaceAimed(sim, Slab, 32.5, Feet + 1, 29.5, BlockFace.Up);

        Assert.Equal(BlockState.Slab.Pack(SlabKind.Double), StateAt(sim, new BlockPos(32, Feet, 29)));
        Assert.Equal(BlockState.Slab.Pack(SlabKind.Bottom), StateAt(sim, new BlockPos(32, Feet + 1, 29)));
        Assert.Equal(5, sim.Inventory.Count(Slab));
    }

    [Fact]
    public void Given_ABottomSlabBesideABlock_When_ASlabIsSetOnTheBlocksUpperHalfFace_Then_ThePlacedTopSlabMergesIntoADoubleSlab()
    {
        var slab = new BlockPos(32, Feet, 30);
        var sim = Sim(g =>
        {
            g.SetBlock(33, Feet, 30, BlockId.Stone);
            g.SetBlock(slab.X, slab.Y, slab.Z, BlockId.OakSlab, BlockState.Slab.Pack(SlabKind.Bottom));
        });

        var hit = PlaceAimed(sim, Slab, 33.0, Feet + 0.8, 30.5, BlockFace.West);

        Assert.Equal(slab, hit.Adjacent);
        Assert.Equal(BlockState.Slab.Pack(SlabKind.Double), StateAt(sim, slab));
        Assert.Equal(7, sim.Inventory.Count(Slab));
    }

    [Fact]
    public void Given_AStairsStep_When_ASlabIsSetInItsCell_Then_ItIsRefusedAsOccupied()
    {
        var sim = Sim(g => g.SetBlock(32, Feet, 30, BlockId.OakStairs, BlockState.Stairs.Pack(Facing.North, false)));

        Place(sim, Slab, new BlockPos(32, Feet, 30));

        Assert.Equal(BlockId.OakStairs, BlockAt(sim, new BlockPos(32, Feet, 30)));
        Assert.Equal(8, sim.Inventory.Count(Slab));
    }

    [Fact]
    public void Given_APlayerWhoseHeadIsInACell_When_ASlabIsSetThereAndATopTrapdoorToo_Then_TheSlabIsRefusedAndTheTrapdoorIsNot()
    {
        // the body is 1.8 blocks tall from the feet at y 10, so it reaches 11.8: a bottom slab in the head cell (y 11 to 11.5) is inside it, a top trapdoor (y 11.81 to 12) is not
        var head = new BlockPos(32, Feet + 1, 32);
        var sim = Sim(g => g.SetBlock(32, Feet + 2, 32, BlockId.Stone));
        sim.Step([VoxelCommand.Look(0, Angles.MaxPitch), VoxelCommand.Place(Slab, head.X, head.Y, head.Z)]);
        Assert.Equal(BlockId.Air, BlockAt(sim, head));
        Assert.Equal(8, sim.Inventory.Count(Slab));

        sim.Step([VoxelCommand.Look(0, Angles.MaxPitch)]);
        Assert.Equal(head, sim.Target?.Adjacent);
        sim.Step([VoxelCommand.Place(Trapdoor, head.X, head.Y, head.Z)]);

        Assert.Equal(BlockId.OakTrapdoor, BlockAt(sim, head));
        Assert.Equal(BlockState.Trapdoor.Pack(Facing.North, true, false), StateAt(sim, head));
    }

    [Fact]
    public void Given_ABlockInThePlayersFeetCell_When_ASlabOrAFullPieceIsSetThere_Then_ItIsRefused()
    {
        var feet = new BlockPos(32, Feet, 32);
        var sim = Sim();

        Place(sim, Slab, feet);
        Place(sim, Stairs, feet);
        Place(sim, Fence, feet);

        Assert.Equal(BlockId.Air, BlockAt(sim, feet));
        Assert.Equal(8, sim.Inventory.Count(Fence));
    }

    [Fact]
    public void Given_ACellBesideThePlayer_When_ATrapdoorAndAFenceAreSet_Then_BothStandForTheirShapesDoNotTouchTheBody()
    {
        var sim = Sim();

        Place(sim, Trapdoor, new BlockPos(33, Feet, 32));
        Place(sim, Fence, new BlockPos(31, Feet, 32));

        Assert.Equal(BlockId.OakTrapdoor, BlockAt(sim, new BlockPos(33, Feet, 32)));
        Assert.Equal(BlockId.OakFence, BlockAt(sim, new BlockPos(31, Feet, 32)));
    }

    [Fact]
    public void Given_ACellOutOfReachOrWithNoNeighbourOrNoItem_When_APieceIsSet_Then_NothingIsPlaced()
    {
        var sim = Sim();
        var far = new BlockPos(32, Feet, 20);
        var floating = new BlockPos(32, Feet + 3, 30);
        var empty = FlatSim();

        Place(sim, Stairs, far);
        Place(sim, Stairs, floating);
        Place(empty, Stairs, Ahead);

        Assert.Equal(BlockId.Air, BlockAt(sim, far));
        Assert.Equal(BlockId.Air, BlockAt(sim, floating));
        Assert.Equal(BlockId.Air, BlockAt(empty, Ahead));
    }

    [Fact]
    public void Given_AnOccupiedCell_When_APieceIsSetThere_Then_ItIsRefused()
    {
        var sim = Sim(g => g.SetBlock(Ahead.X, Ahead.Y, Ahead.Z, BlockId.Stone));

        Place(sim, Stairs, Ahead);

        Assert.Equal(BlockId.Stone, BlockAt(sim, Ahead));
        Assert.Equal(8, sim.Inventory.Count(Stairs));
    }

    [Fact]
    public void Given_ACellWithABlockAboveIt_When_ADoorIsSet_Then_ItIsRefusedAndNothingIsUsed()
    {
        var sim = Sim(g => g.SetBlock(Ahead.X, Ahead.Y + 1, Ahead.Z, BlockId.Stone));

        Place(sim, Door, Ahead);

        Assert.Equal(BlockId.Air, BlockAt(sim, Ahead));
        Assert.Equal(8, sim.Inventory.Count(Door));
    }

    [Fact]
    public void Given_ACellWithNothingToStandOnBelow_When_ADoorIsSet_Then_ItIsRefusedAsItWouldFloat()
    {
        var sim = Sim(g => g.SetBlock(31, Feet + 1, 30, BlockId.Stone)); // a block beside the cell, but air under it

        Place(sim, Door, new BlockPos(32, Feet + 1, 30));

        Assert.Equal(BlockId.Air, BlockAt(sim, new BlockPos(32, Feet + 1, 30)));
        Assert.Equal(8, sim.Inventory.Count(Door));
    }

    [Fact]
    public void Given_APartialBlockBelow_When_ADoorIsSet_Then_OnlyAFullTopHoldsIt()
    {
        var sim = Sim(g =>
        {
            g.SetBlock(30, Feet, 30, BlockId.OakSlab, BlockState.Slab.Pack(SlabKind.Bottom));
            g.SetBlock(32, Feet, 30, BlockId.OakSlab, BlockState.Slab.Pack(SlabKind.Top));
            g.SetBlock(34, Feet, 30, BlockId.OakFence);
        });

        Place(sim, Door, new BlockPos(30, Feet + 1, 30));
        Place(sim, Door, new BlockPos(32, Feet + 1, 30));
        Place(sim, Door, new BlockPos(34, Feet + 1, 30));

        Assert.Equal(BlockId.Air, BlockAt(sim, new BlockPos(30, Feet + 1, 30)));
        Assert.Equal(BlockId.OakDoor, BlockAt(sim, new BlockPos(32, Feet + 1, 30)));
        Assert.Equal(BlockId.Air, BlockAt(sim, new BlockPos(34, Feet + 1, 30)));
    }

    [Fact]
    public void Given_ThePlayerBodyOnTheDoorsPanelSide_When_ADoorIsSetInTheirCell_Then_ItIsRefusedAndOtherwiseItIsNot()
    {
        var sim = Sim();
        var cell = new BlockPos(32, Feet, 32);
        Place(sim, Door, cell, yaw: 2048); // the centred player: the south-facing door's panel is on the north edge, clear of the body (z 32.2 to 32.8)
        Assert.Equal(BlockId.OakDoor, BlockAt(sim, cell));

        var near = Sim();
        while (near.Player.CenterZ >= (32 * U) + 1700)
        {
            near.Step([VoxelCommand.Look(0, 0), VoxelCommand.Move(0, -1)]); // walk north to the cell's north edge: the body now reaches into the panel's strip
        }

        Assert.InRange(near.Player.CenterZ, (32 * U) + 1000, (32 * U) + 1700);
        Place(near, Door, cell, yaw: 2048);
        Assert.Equal(BlockId.Air, BlockAt(near, cell));
        Assert.Equal(BlockId.Air, BlockAt(near, cell with { Y = Feet + 1 }));
        Assert.Equal(8, near.Inventory.Count(Door));
    }

    [Theory]
    [MemberData(nameof(Pieces))]
    public void Given_APlacedPiece_When_ItIsHeldOn_Then_ItComesBackAsItsItemAndTheCellIsAirWithNoState(ItemId item, BlockId block)
    {
        var sim = Sim();
        Place(sim, item, Ahead, yaw: 1024);
        Assert.Equal(block, BlockAt(sim, Ahead));

        Run(sim, VoxelSimulation.PlankTakeBackTicks, VoxelCommand.Interact(Ahead.X, Ahead.Y, Ahead.Z));

        Assert.Equal(BlockId.Air, BlockAt(sim, Ahead));
        Assert.Equal((byte)0, StateAt(sim, Ahead));
        Assert.Equal(8, sim.Inventory.Count(item));
        var picked = Assert.Single(sim.Events, static e => e.Kind == SimulationEventKind.ItemPickedUp);
        Assert.Equal(((int)item, 1), (picked.Detail, picked.Amount));
    }

    [Fact]
    public void Given_ADoubleSlab_When_ItIsTakenBack_Then_BothSlabsReturn()
    {
        var sim = Sim(g => g.SetBlock(Ahead.X, Ahead.Y, Ahead.Z, BlockId.OakSlab, BlockState.Slab.Pack(SlabKind.Double)));

        Run(sim, VoxelSimulation.PlankTakeBackTicks, VoxelCommand.Interact(Ahead.X, Ahead.Y, Ahead.Z));

        Assert.Equal(BlockId.Air, BlockAt(sim, Ahead));
        Assert.Equal(10, sim.Inventory.Count(Slab));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Given_ADoor_When_EitherHalfIsTakenBack_Then_BothCellsGoAndOneDoorReturns(bool upper)
    {
        var sim = Sim();
        Place(sim, Door, Ahead);
        var half = upper ? Ahead with { Y = Ahead.Y + 1 } : Ahead;

        Run(sim, VoxelSimulation.PlankTakeBackTicks, VoxelCommand.Interact(half.X, half.Y, half.Z));

        Assert.Equal(BlockId.Air, BlockAt(sim, Ahead));
        Assert.Equal(BlockId.Air, BlockAt(sim, Ahead with { Y = Ahead.Y + 1 }));
        Assert.Equal((byte)0, StateAt(sim, Ahead with { Y = Ahead.Y + 1 }));
        Assert.Equal(8, sim.Inventory.Count(Door));
    }

    [Fact]
    public void Given_ADoorOnATrunk_When_TheTrunkIsGathered_Then_TheDoorGoesWithItAndReturnsToTheBag()
    {
        var trunk = new BlockPos(32, Feet, 30);
        var sim = Sim(g => g.SetBlock(trunk.X, trunk.Y, trunk.Z, BlockId.Trunk));
        Place(sim, Door, trunk with { Y = Feet + 1 });
        var doorCell = trunk with { Y = Feet + 1 };
        Assert.Equal(BlockId.OakDoor, BlockAt(sim, doorCell));
        Assert.Equal(7, sim.Inventory.Count(Door));

        Run(sim, BlockDefinition.TrunkGatherTicks, VoxelCommand.Interact(trunk.X, trunk.Y, trunk.Z));

        Assert.Equal(BlockId.Air, BlockAt(sim, trunk));
        Assert.Equal(BlockId.Air, BlockAt(sim, doorCell));
        Assert.Equal(BlockId.Air, BlockAt(sim, doorCell with { Y = Feet + 2 }));
        Assert.Equal(8, sim.Inventory.Count(Door));
        Assert.Equal(9, sim.Inventory.Count(ItemId.Wood)); // the trunk gives one madera on top of the logs in the bag
    }

    [Fact]
    public void Given_ADoorOnAPlacedBlockUnderTheBreakAllCheat_When_TheBlockIsBroken_Then_TheDoorReturns()
    {
        var floor = new BlockPos(32, Feet, 30);
        var sim = Sim(g => g.SetBlock(floor.X, floor.Y, floor.Z, BlockId.Stone));
        sim.BreakAll = true;
        Place(sim, Door, floor with { Y = Feet + 1 });

        Run(sim, VoxelSimulation.BreakAllTicks, VoxelCommand.Interact(floor.X, floor.Y, floor.Z));

        Assert.Equal(BlockId.Air, BlockAt(sim, floor));
        Assert.Equal(BlockId.Air, BlockAt(sim, floor with { Y = Feet + 1 }));
        Assert.Equal(8, sim.Inventory.Count(Door));
    }

    [Fact]
    public void Given_ADoorOnAFullBlockBesideABrokenNeighbour_When_TheNeighbourGoes_Then_TheDoorStays()
    {
        var floor = new BlockPos(32, Feet, 30);
        var sim = Sim(g =>
        {
            g.SetBlock(floor.X, floor.Y, floor.Z, BlockId.Stone);
            g.SetBlock(31, Feet, 30, BlockId.Trunk);
        });
        Place(sim, Door, floor with { Y = Feet + 1 });

        Run(sim, BlockDefinition.TrunkGatherTicks, VoxelCommand.Interact(31, Feet, 30));

        Assert.Equal(BlockId.OakDoor, BlockAt(sim, floor with { Y = Feet + 1 }));
        Assert.Equal(7, sim.Inventory.Count(Door));
    }

    [Fact]
    public void Given_ASmallStair_When_StairsAreSetOnAndBesideARiser_Then_TheyClimbNorthOneStepAtATime()
    {
        // a scripted build from a test world: a stone riser two blocks high, a stair in front of it at ground level and one on top of the first riser block
        var sim = Sim(g =>
        {
            g.SetBlock(32, Feet, 28, BlockId.Stone);
            g.SetBlock(32, Feet + 1, 27, BlockId.Stone);
        });

        Place(sim, Stairs, new BlockPos(32, Feet, 29));
        Place(sim, Stairs, new BlockPos(32, Feet + 1, 28));

        Assert.Equal(BlockState.Stairs.Pack(Facing.North, false), StateAt(sim, new BlockPos(32, Feet, 29)));
        Assert.Equal(BlockState.Stairs.Pack(Facing.North, false), StateAt(sim, new BlockPos(32, Feet + 1, 28)));
        Assert.Equal(6, sim.Inventory.Count(Stairs));
    }

    [Fact]
    public void Given_ASlabFloorAndADoorInAWall_When_TheyAreBuiltFromTheBag_Then_TheGridHoldsTheHouse()
    {
        var sim = Sim(g =>
        {
            for (var x = 30; x <= 34; x++)
            {
                g.SetBlock(x, Feet, 28, BlockId.Stone); // a wall of stone along the north
                g.SetBlock(x, Feet + 1, 28, BlockId.Stone);
            }

            g.SetBlock(32, Feet, 28, BlockId.Air);
            g.SetBlock(32, Feet + 1, 28, BlockId.Air);
        });

        for (var x = 30; x <= 34; x++)
        {
            Place(sim, Slab, new BlockPos(x, Feet, 29)); // a floor of bottom slabs in the row in front of the wall
        }

        Place(sim, Door, new BlockPos(32, Feet, 28));

        for (var x = 30; x <= 34; x++)
        {
            Assert.Equal((BlockId.OakSlab, BlockState.Slab.Pack(SlabKind.Bottom)), (BlockAt(sim, new BlockPos(x, Feet, 29)), StateAt(sim, new BlockPos(x, Feet, 29))));
        }

        Assert.Equal(BlockId.OakDoor, BlockAt(sim, new BlockPos(32, Feet, 28)));
        Assert.Equal(BlockId.OakDoor, BlockAt(sim, new BlockPos(32, Feet + 1, 28)));
        Assert.Equal(3, sim.Inventory.Count(Slab));
        Assert.Equal(7, sim.Inventory.Count(Door));
    }

    [Fact]
    public void Given_AFenceAndAGate_When_TheyAreSetInARow_Then_TheGateStandsAcrossTheLineOfSight()
    {
        var sim = Sim();

        Place(sim, Fence, new BlockPos(31, Feet, 30));
        Place(sim, Gate, new BlockPos(32, Feet, 30));
        Place(sim, Fence, new BlockPos(33, Feet, 30));

        Assert.Equal([BlockId.OakFence, BlockId.OakFenceGate, BlockId.OakFence], Enumerable.Range(31, 3).Select(x => BlockAt(sim, new BlockPos(x, Feet, 30))));
        Assert.Equal(BlockState.Gate.Pack(Facing.North, false), StateAt(sim, new BlockPos(32, Feet, 30)));
        Assert.Equal((byte)0, StateAt(sim, new BlockPos(31, Feet, 30)));
    }

    [Fact]
    public void Given_APlacedPieceOfEachKind_When_ItsPlacementIsRepeatedWithTheSameInputs_Then_TheGridDigestIsTheSame()
    {
        string Build()
        {
            var sim = Sim();
            var n = 0;
            foreach (var yaw in new[] { 0, 512, 1500, 3000 })
            {
                foreach (var item in new[] { Log, Stairs, Slab, Gate, Trapdoor, Door })
                {
                    Place(sim, item, new BlockPos(29 + (n % 8), Feet, 30 - (n / 8)), yaw);
                    n++;
                }
            }

            return sim.Grid.ComputeDigestHex();
        }

        Assert.Equal(Build(), Build());
    }
}
