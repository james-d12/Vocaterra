using Vocaterra.Game.Core.Voxel;

namespace Vocaterra.Game.Core.Building;

/// <summary>
/// What each block needs where it is placed (G02): the one table the placing code asks for every block it places (<c>VoxelSimulation.TryPlace</c>). A block with no line needs nothing, except that any rooted
/// plant (<see cref="BlockDefinition.IsRooted"/>) needs a solid block under it, as the plants did before the table. A future block that needs a condition adds one line to <see cref="For"/>.
/// </summary>
public static class BlockRequirements
{
    // Tall grass, fern and the flowers grow on grass only (the ground the world sows them on; GrassGround is the one list of it).
    private static readonly IPlacementRequirement OnGrass = PlacementRequirement.AllOf(PlacementRequirement.SolidBelow, PlacementRequirement.OnTopOf([.. GrassGround.Kinds]));

    // Reeds stand on a bank: the ground the scene's builder sows them on, grass or sand within two columns of the water (the near-water part is the builder's own, a player may put them anywhere on such ground).
    private static readonly IPlacementRequirement OnBank = PlacementRequirement.AllOf(PlacementRequirement.SolidBelow, PlacementRequirement.OnTopOf([.. GrassGround.Kinds, BlockId.Sand]));

    /// <summary>The rule for placing <paramref name="id"/>: <see cref="PlacementRequirement.None"/> for a block that needs nothing.</summary>
    /// <param name="id">The block kind.</param>
    public static IPlacementRequirement For(BlockId id) => id switch
    {
        BlockId.TallGrass or BlockId.Fern or BlockId.YellowFlower or BlockId.WhiteFlower => OnGrass,
        BlockId.Reeds => OnBank,
        _ => BlockDefinition.IsRooted(id) ? PlacementRequirement.SolidBelow : PlacementRequirement.None,
    };
}
