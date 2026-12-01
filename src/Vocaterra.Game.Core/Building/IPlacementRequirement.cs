using Vocaterra.Game.Core.Event;
using Vocaterra.Game.Core.Voxel;

namespace Vocaterra.Game.Core.Building;

/// <summary>
/// One condition a block's placing must meet (G02): where it may stand, judged from the world around the cell it is placed in. A rule only reads the world and answers; it never changes anything, keeps no
/// state and reads no clock, so the same world gives the same answer in every run. The rules a block carries are looked up in <see cref="BlockRequirements"/>; <see cref="PlacementRequirement"/> builds them.
/// </summary>
public interface IPlacementRequirement
{
    /// <summary>Whether the block may be placed in the cell.</summary>
    /// <param name="grid">The world.</param>
    /// <param name="cell">The cell the block would go in (empty, or holding undergrowth that the block replaces).</param>
    /// <returns><see langword="null"/> when the cell does; otherwise the reason it is refused, which the player is told.</returns>
    PlaceRefusal? Check(IVoxelReader grid, BlockPos cell);
}
