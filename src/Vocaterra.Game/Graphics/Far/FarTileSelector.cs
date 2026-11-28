namespace Vocaterra.Game.Graphics.Far;

/// <summary>
/// Which far-view tiles are drawn from where the eye stands (B07): a quadtree over the top level's tiles. A tile beyond the range, or wholly inside the inner radius where the voxel chunks stand,
/// is left out; a tile above level 0 that is nearer than <see cref="FarViewSettings.SplitDistance"/> of its level is replaced by its four children; the rest are leaves. The leaves cover the ground
/// between the inner radius and the range exactly once, so there is no gap and no overlap between levels, and the choice depends on the eye's place alone (the tiles are cached by key, so walking
/// only builds the tiles that newly become leaves). Pure, with no graphics type.
/// </summary>
public static class FarTileSelector
{
    /// <summary>
    /// B52: a tile that was split in the previous selection stays split until its nearest distance is beyond this multiple of its <see cref="FarViewSettings.SplitDistance"/> (it splits at 1 times it): an eye that
    /// moves back and forth inside the band, a few blocks at a time, no longer merges and splits the same tiles on every crossing, and each flip was a tile build and a stand-in. The band is 15 per cent of the split distance.
    /// </summary>
    public const double MergeFactor = 1.15;

    /// <summary>The leaves, nearest first (ties by level, row, column).</summary>
    /// <param name="settings">The far view's settings.</param>
    /// <param name="eyeX">The eye's x.</param>
    /// <param name="eyeZ">The eye's z.</param>
    /// <param name="voxelViewDistance">The voxel zone's radius in blocks: the inner radius is <see cref="FarViewSettings.InnerFraction"/> of it.</param>
    /// <param name="includeInner">Whether the tiles wholly inside the inner radius are leaves too (the far view then fills a part of the voxel zone until its chunks are drawn, and filters them itself).</param>
    /// <param name="previous">B52: the leaves of the previous selection of the same settings, or <see langword="null"/> (the first selection, a jump of the eye, a change of settings: the choice then depends on the eye alone). A tile that was split in it stays split up to <see cref="MergeFactor"/> times its split distance; the leaves still cover the ground exactly once.</param>
    /// <param name="reachScale">What the range is multiplied by (1 or more): the fog is planar and the choice radial, so a tile at the screen's side needs a reach of range over the cosine of its angle to end in full fog.</param>
    public static IReadOnlyList<FarTileKey> Select(FarViewSettings settings, double eyeX, double eyeZ, int voxelViewDistance, bool includeInner = false, double reachScale = 1.0, IReadOnlyList<FarTileKey>? previous = null)
    {
        ArgumentNullException.ThrowIfNull(settings);
        var leaves = new List<(double Distance, FarTileKey Key)>();
        if (!settings.Enabled)
        {
            return [];
        }

        var wasSplit = SplitSet(previous);
        var inner = includeInner ? -1 : settings.InnerFraction * voxelViewDistance;
        var reach = settings.Range * Math.Max(1.0, reachScale);
        var top = settings.TopLevel;
        var size = settings.SizeOf(top);
        var x0 = (int)Math.Floor((eyeX - reach) / size);
        var x1 = (int)Math.Floor((eyeX + reach) / size);
        var z0 = (int)Math.Floor((eyeZ - reach) / size);
        var z1 = (int)Math.Floor((eyeZ + reach) / size);
        for (var tz = z0; tz <= z1; tz++)
        {
            for (var tx = x0; tx <= x1; tx++)
            {
                Visit(settings, new FarTileKey(top, tx, tz), eyeX, eyeZ, inner, reach, voxelViewDistance, wasSplit, leaves);
            }
        }

        leaves.Sort(static (a, b) => a.Distance != b.Distance ? a.Distance.CompareTo(b.Distance)
            : a.Key.Level != b.Key.Level ? a.Key.Level.CompareTo(b.Key.Level)
            : a.Key.Tz != b.Key.Tz ? a.Key.Tz.CompareTo(b.Key.Tz) : a.Key.Tx.CompareTo(b.Key.Tx));
        return [.. leaves.Select(static l => l.Key)];
    }

    private static void Visit(FarViewSettings settings, FarTileKey key, double x, double z, double inner, double reach, int voxel, HashSet<FarTileKey>? wasSplit, List<(double, FarTileKey)> leaves)
    {
        var nearest = key.NearestDistance(settings, x, z);
        if (nearest > reach || key.FarthestDistance(settings, x, z) < inner)
        {
            return;
        }

        if (key.Level > 0 && nearest < settings.SplitDistance(key.Level, voxel) * (wasSplit is not null && wasSplit.Contains(key) ? MergeFactor : 1.0))
        {
            foreach (var child in key.Children())
            {
                Visit(settings, child, x, z, inner, reach, voxel, wasSplit, leaves);
            }

            return;
        }

        leaves.Add((nearest, key));
    }

    // Every ancestor of a previous leaf: the tiles that were split.
    private static HashSet<FarTileKey>? SplitSet(IReadOnlyList<FarTileKey>? previous)
    {
        if (previous is null || previous.Count == 0)
        {
            return null;
        }

        var set = new HashSet<FarTileKey>();
        foreach (var leaf in previous)
        {
            var key = leaf;
            for (var i = 0; i < 32; i++)
            {
                key = key.GetParent();
                if (!set.Add(key))
                {
                    break;
                }
            }
        }

        return set;
    }
}
