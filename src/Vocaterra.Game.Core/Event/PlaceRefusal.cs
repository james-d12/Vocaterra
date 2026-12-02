namespace Vocaterra.Game.Core.Event;

/// <summary>Why a placement of a building block was refused and changed nothing (K08), the <see cref="SimulationEvent.Amount"/> of <see cref="SimulationEventKind.BuildRefused"/>.</summary>
public enum PlaceRefusal
{
    /// <summary>The cell is out of the player's reach (or outside the world).</summary>
    OutOfReach = 1,

    /// <summary>The item makes no block (it is not a placeable item).</summary>
    NoBlock = 2,

    /// <summary>The player holds none of the item.</summary>
    NoItem = 3,

    /// <summary>The cell holds a block that is not air or decor; the block is read from the grid at the cell.</summary>
    Occupied = 4,

    /// <summary>No block lies next to the cell to place against.</summary>
    NoNeighbour = 5,

    /// <summary>A door needs air above the cell and a block under it; a plant (G01) needs a solid block under it (<c>PlacementRequirement.SolidBelow</c>).</summary>
    NoRoom = 6,

    /// <summary>The block's true shape would overlap the player's box.</summary>
    Overlaps = 7,

    /// <summary>The block under the cell is solid but not a kind this block may stand on (G02: a plant that grows on grass only, <c>BlockRequirements</c>).</summary>
    WrongGround = 8,
}
