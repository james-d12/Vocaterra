using Vocaterra.Game.Core.Voxel;

namespace Vocaterra.Game.Core.Simulation;

/// <summary>
/// Plants do not hang in the air (G01). When a block that was solid stops being solid (dug, gathered, broken, or replaced by something a body walks through), a rooted plant
/// (<see cref="BlockDefinition.IsRooted"/>: tall grass, fern, reeds, the flowers and wheat) standing on it turns to air at once and drops nothing. Like <see cref="LeafDecay"/> it is a
/// <see cref="IBlockChangeListener"/> of the grid; it keeps no state, reads no clock and draws no random numbers, so it adds nothing to a save or to the digest. The scene's builds fill columns
/// and raise no change, so a generated world is untouched. What keeps a plant standing is only that the block under it is solid (G02: the same <c>PlacementRequirement.SolidBelow</c> the placing asks of every
/// plant), not that it is the plant's own kind of ground: a flower placed on grass stays when the ground is tilled, or turned to a path, and goes only when nothing solid is left under it.
/// </summary>
public sealed class PlantSupport : IBlockChangeListener
{
    private readonly VoxelGrid _grid;

    /// <summary>Creates the rule over a grid. The caller registers it with the grid's listeners.</summary>
    /// <param name="grid">The world.</param>
    public PlantSupport(VoxelGrid grid)
    {
        ArgumentNullException.ThrowIfNull(grid);
        _grid = grid;
    }

    /// <inheritdoc />
    public void OnBlockChanged(BlockChange change)
    {
        if (change.OldBlock == change.NewBlock || !BlockDefinition.IsSolid(change.OldBlock) || BlockDefinition.IsSolid(change.NewBlock))
        {
            return; // only a block that was solid and no longer is can take a plant's ground away (a change of state alone keeps the block)
        }

        var (x, y, z) = (change.Position.X, change.Position.Y + 1, change.Position.Z);
        if (_grid.InBounds(x, y, z) && BlockDefinition.IsRooted(_grid.GetBlock(x, y, z)))
        {
            _ = _grid.SetBlock(x, y, z, BlockId.Air);
        }
    }
}
