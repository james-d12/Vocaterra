using Vocaterra.Game.Core.Event;
using Vocaterra.Game.Core.Voxel;

namespace Vocaterra.Game.Core.Building;

/// <summary>
/// The building blocks of placement rules (G02): the rules a block may be given, and the ways to put them together. A new kind of rule is one more small class here; a block that needs one is one line in
/// <see cref="BlockRequirements"/>.
/// </summary>
public static class PlacementRequirement
{
    /// <summary>The rule that asks nothing: every cell does.</summary>
    public static IPlacementRequirement None { get; } = new NoRequirement();

    /// <summary>The block under the cell must be solid, so the block does not hang in the air. Refused with <see cref="PlaceRefusal.NoRoom"/>.</summary>
    public static IPlacementRequirement SolidBelow { get; } = new SolidBelowRequirement();

    /// <summary>The block under the cell must be one of <paramref name="grounds"/>. Refused with <see cref="PlaceRefusal.WrongGround"/>; the world's edge and the air count as none of them.</summary>
    /// <param name="grounds">The kinds that are allowed under the block.</param>
    public static IPlacementRequirement OnTopOf(params BlockId[] grounds) => new OnTopOfRequirement([.. grounds]);

    /// <summary>Every rule must hold; the first that does not decides the refusal, in the order given.</summary>
    /// <param name="rules">The rules.</param>
    public static IPlacementRequirement AllOf(params IPlacementRequirement[] rules) => new AllOfRequirement([.. rules]);

    private sealed class NoRequirement : IPlacementRequirement
    {
        public PlaceRefusal? Check(IVoxelReader grid, BlockPos cell) => null;
    }

    private sealed class SolidBelowRequirement : IPlacementRequirement
    {
        public PlaceRefusal? Check(IVoxelReader grid, BlockPos cell) =>
            grid.InBounds(cell.X, cell.Y - 1, cell.Z) && BlockDefinition.IsSolid(grid.GetBlock(cell.X, cell.Y - 1, cell.Z)) ? null : PlaceRefusal.NoRoom;
    }

    private sealed class OnTopOfRequirement(BlockId[] grounds) : IPlacementRequirement
    {
        public PlaceRefusal? Check(IVoxelReader grid, BlockPos cell) =>
            grid.InBounds(cell.X, cell.Y - 1, cell.Z) && Array.IndexOf(grounds, grid.GetBlock(cell.X, cell.Y - 1, cell.Z)) >= 0 ? null : PlaceRefusal.WrongGround;
    }

    private sealed class AllOfRequirement(IPlacementRequirement[] rules) : IPlacementRequirement
    {
        public PlaceRefusal? Check(IVoxelReader grid, BlockPos cell)
        {
            foreach (var rule in rules)
            {
                if (rule.Check(grid, cell) is { } refusal)
                {
                    return refusal;
                }
            }

            return null;
        }
    }
}
