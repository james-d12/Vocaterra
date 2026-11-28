using Vocaterra.Game.Core.Event;
using Vocaterra.Game.Core.Items;
using Vocaterra.Game.Core.Mathematics;
using Vocaterra.Game.Core.Physics;
using Vocaterra.Game.Core.Voxel;

namespace Vocaterra.Game.Core.Simulation;

// Placing and taking back the oak pieces (K06, building plan 3.5): the state a placed block gets is worked out here from the player's yaw and the target ray's hit, never from the
// command (it stays Place(item, x, y, z)), so a scripted run is deterministic.
public sealed partial class VoxelSimulation
{
    private const int UpperHalf = VoxelPhysics.UnitsPerBlock / 2;

    // What a placement answers: the face of the block that was clicked, the height of the hit in that block's cell (1/4096 block), whether the click is on the cell's own open part
    // (a slab's top: the ray's Adjacent is its Block) and whether it came from the real target ray at all.
    private readonly record struct Click(BlockFace Face, int HitY, bool Own, bool Aimed)
    {
        // The click is on the underside of a block or the upper half of a side face (a stair or a slab then goes upside down or on top).
        public bool Upper => Face == BlockFace.Down || (Face != BlockFace.Up && HitY >= UpperHalf);
    }

    /// <summary>
    /// The facing of a yaw (K06): the quadrant the player looks along, north for yaw 0, east for 1 024. The four exact diagonals (yaw 512, 1 536, 2 560 and 3 584) belong to the facing
    /// clockwise of them (512 is east), a rule a test pins.
    /// </summary>
    /// <param name="yaw">The yaw in <see cref="Angles"/> steps.</param>
    public static Facing FacingOf(int yaw) => (Facing)(((Angles.Wrap(yaw) + (Angles.QuarterTurn / 2)) >> 10) & 3);

    // The click for a placement at the cell: the target ray's own hit when it ends at this cell; otherwise (a scripted placement, a cell not aimed at) the click a player would make
    // on the first block next to the cell, the one below first, as the middle of the lower half of a side.
    private Click ClickFor(BlockPos cell)
    {
        if (Target is { } hit && hit.Adjacent == cell)
        {
            return new Click(hit.Face, hit.HitY, hit.Block == cell, true);
        }

        foreach (var face in new[] { BlockFace.Down, BlockFace.North, BlockFace.East, BlockFace.South, BlockFace.West, BlockFace.Up })
        {
            var next = cell.Offset(face);
            var around = Grid.GetBlock(next.X, next.Y, next.Z);
            if (around != BlockId.Air && !BlockDefinition.IsDecor(around))
            {
                var clicked = face switch
                {
                    BlockFace.Down => BlockFace.Up,
                    BlockFace.Up => BlockFace.Down,
                    BlockFace.North => BlockFace.South,
                    BlockFace.South => BlockFace.North,
                    BlockFace.East => BlockFace.West,
                    _ => BlockFace.East,
                };
                return new Click(clicked, UpperHalf / 2, false, false);
            }
        }

        return new Click(BlockFace.Up, 0, false, false);
    }

    // Whether a slab placed at a cell that holds a slab of this kind makes a double slab: the click must go to the half that is open (the top of a bottom slab, the underside of a top one,
    // or a click that would put the new slab in that half). A scripted placement with nothing aimed at merges.
    private static bool MergesSlab(Click click, SlabKind kind)
    {
        if (kind == SlabKind.Double)
        {
            return false;
        }

        if (!click.Aimed)
        {
            return true;
        }

        return click.Own
            ? click.Face == (kind == SlabKind.Bottom ? BlockFace.Up : BlockFace.Down)
            : click.Upper == (kind == SlabKind.Bottom);
    }

    // The state the oak block gets at a placement, from the player's facing and the click.
    private static byte StateOnPlacing(BlockId block, Facing facing, Click click) => block switch
    {
        BlockId.OakLog => BlockState.Log.Pack(click.Face switch { BlockFace.Up or BlockFace.Down => LogAxis.Y, BlockFace.East or BlockFace.West => LogAxis.X, _ => LogAxis.Z }),
        BlockId.OakStairs => BlockState.Stairs.Pack(facing, click.Upper),
        BlockId.OakSlab => BlockState.Slab.Pack(click.Upper ? SlabKind.Top : SlabKind.Bottom),
        BlockId.OakFenceGate => BlockState.Gate.Pack(facing, false),
        BlockId.OakTrapdoor => BlockState.Trapdoor.Pack(facing, click.Upper, false),
        _ => 0,
    };

    // Whether a door can stand on the cell: a block a body stands on, or a shaped block whose top is covered in full (a top slab, a double slab, stairs upside down).
    private bool SupportsDoor(int x, int y, int z)
    {
        if (Grid.CanStandOn(x, y, z))
        {
            return true;
        }

        var id = Grid.GetBlock(x, y, z);
        return BlockShapes.HasShape(id) && BlockShapes.CoverOf(id, Grid.GetState(x, y, z), BlockFace.Up) == FaceCover.Full;
    }

    private static bool IsAirOrDecor(BlockId id) => id == BlockId.Air || BlockDefinition.IsDecor(id);

    /// <summary>
    /// Places one <paramref name="item"/> as a block in the cell when the item makes a block, the player has one, the cell is empty (or holds a slab with its other half open and the item is a slab) in
    /// reach with a block (of any kind) next to it, and the block's true shape does not overlap the player's box. The state of an oak piece comes from the player's yaw and the click
    /// (<see cref="ClickFor"/>); a door needs air above and something to stand on below and fills both cells. One item is used up.
    /// </summary>
    private void TryPlace(ItemId item, BlockPos cell)
    {
        if (!Grid.InBounds(cell.X, cell.Y, cell.Z)
            || !InReach(cell)
            || BlockDefinition.PlacedBy(item) is not { } placed
            || Inventory.Count(item) < 1)
        {
            return;
        }

        var here = Grid.GetBlock(cell.X, cell.Y, cell.Z);
        var facing = FacingOf(Player.Yaw);
        var click = BlockDefinition.IsOakPiece(placed) ? ClickFor(cell) : default;
        byte state;
        byte upperState = 0;
        BlockPos? upper = null;
        if (placed == BlockId.OakSlab && here == BlockId.OakSlab)
        {
            if (!MergesSlab(click, BlockState.Slab.Kind(Grid.GetState(cell.X, cell.Y, cell.Z))))
            {
                return;
            }

            state = BlockState.Slab.Pack(SlabKind.Double);
        }
        else if (!IsEmptyOrDecor(here) || !HasNeighbour(cell))
        {
            return;
        }
        else if (placed == BlockId.OakDoor)
        {
            var above = new BlockPos(cell.X, cell.Y + 1, cell.Z);
            if (!Grid.InBounds(above.X, above.Y, above.Z) || !IsAirOrDecor(Grid.GetBlock(above.X, above.Y, above.Z)) || !SupportsDoor(cell.X, cell.Y - 1, cell.Z))
            {
                return;
            }

            var (dx, dz) = facing.Left().Step();
            var left = new BlockPos(cell.X + dx, cell.Y, cell.Z + dz);
            var hingeRight = Grid.GetBlock(left.X, left.Y, left.Z) == BlockId.OakDoor
                && BlockState.Door.FacingOf(Grid.GetState(left.X, left.Y, left.Z)) == facing
                && !BlockState.Door.Upper(Grid.GetState(left.X, left.Y, left.Z));
            state = BlockState.Door.Pack(facing, false, hingeRight, false);
            upperState = BlockState.Door.Pack(facing, false, hingeRight, true);
            upper = above;
        }
        else
        {
            state = StateOnPlacing(placed, facing, click);
        }

        if (OverlapsPlayer(cell, placed, state) || (upper is { } top && OverlapsPlayer(top, placed, upperState)))
        {
            return;
        }

        if (PlaceRefusedByLand(placed, cell))
        {
            return; // Y09: not on the village, the roads or Luna's camp (a torch is always allowed); K06: the same for the oak pieces, and nothing outside the valley
        }

        Grid.SetBlock(cell.X, cell.Y, cell.Z, placed, state);
        if (upper is { } up)
        {
            Grid.SetBlock(up.X, up.Y, up.Z, placed, upperState);
        }

        Inventory.Remove(item, 1);
        _events.Add(new SimulationEvent(SimulationEventKind.BlockPlaced, Tick, cell.X, cell.Y, cell.Z, (int)placed, (int)item));
    }

    // A door that is taken back loses its other cell as well (either half is the door).
    private void RemoveDoorPartner(BlockPos cell, BlockId id, byte state)
    {
        if (id != BlockId.OakDoor)
        {
            return;
        }

        var y = cell.Y + (BlockState.Door.Upper(state) ? -1 : 1);
        if (Grid.GetBlock(cell.X, y, cell.Z) == BlockId.OakDoor)
        {
            _ = Grid.SetBlock(cell.X, y, cell.Z, BlockId.Air);
        }
    }

    // A door cannot float: when the block under it goes, the door goes and comes back to the bag.
    private void ReleaseDoorAbove(BlockPos cell)
    {
        var (x, y, z) = (cell.X, cell.Y + 1, cell.Z);
        if (Grid.GetBlock(x, y, z) != BlockId.OakDoor || BlockState.Door.Upper(Grid.GetState(x, y, z)) || SupportsDoor(cell.X, cell.Y, cell.Z))
        {
            return;
        }

        _ = Grid.SetBlock(x, y, z, BlockId.Air);
        _ = Grid.SetBlock(x, y + 1, z, BlockId.Air);
        var door = BlockDefinition.ItemFor(BlockId.OakDoor)!.Value;
        _ = Inventory.Add(door, 1);
        _events.Add(new SimulationEvent(SimulationEventKind.BlockRemoved, Tick, x, y, z, (int)BlockId.OakDoor));
        _events.Add(new SimulationEvent(SimulationEventKind.ItemPickedUp, Tick, x, y, z, (int)door, 1));
    }
}
