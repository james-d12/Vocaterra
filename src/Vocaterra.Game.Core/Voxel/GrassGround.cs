namespace Vocaterra.Game.Core.Voxel;

/// <summary>
/// The block kinds that count as grass ground (G02): the tops the world generates grass, ferns and flowers on (every biome row's <c>top</c> that carries undergrowth, and the scene's meadows), which are also the
/// tops the decorative grass layer draws its tufts on (<c>GrassBiomes.json</c>; a test holds the two lists equal). One list, so the placing rule, the tuft rule and the world agree on what grass ground is.
/// </summary>
public static class GrassGround
{
    private static readonly BlockId[] Table = [BlockId.Grass];

    /// <summary>Every kind of grass ground.</summary>
    public static IReadOnlyList<BlockId> Kinds => Table;

    /// <summary>Whether blocks of kind <paramref name="id"/> are grass ground.</summary>
    /// <param name="id">The block kind.</param>
    public static bool Contains(BlockId id) => Array.IndexOf(Table, id) >= 0;
}
