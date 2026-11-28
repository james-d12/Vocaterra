namespace Vocaterra.Game.Core.Voxel;

/// <summary>
/// A public way for a developer option to write a block and its state into a grid (K04: the building showcase of <c>--showcase</c>), since the grid's own writer is internal to the simulation. It is a plain edit, as any other write of the simulation:
/// it does not check the land rules, the reach or the bag, so nothing in play may call it.
/// </summary>
public static class DeveloperEdits
{
    /// <summary>Writes a block and its state at a cell; returns whether the world changed.</summary>
    /// <param name="grid">The grid.</param>
    /// <param name="x">The cell's x.</param>
    /// <param name="y">The cell's y.</param>
    /// <param name="z">The cell's z.</param>
    /// <param name="block">The block.</param>
    /// <param name="state">Its state byte.</param>
    public static bool SetBlock(VoxelGrid grid, int x, int y, int z, BlockId block, byte state = 0)
    {
        ArgumentNullException.ThrowIfNull(grid);
        return ((IVoxelWriter)grid).SetBlock(x, y, z, block, state);
    }
}
