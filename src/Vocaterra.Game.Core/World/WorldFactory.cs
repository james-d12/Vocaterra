using Vocaterra.Game.Core.Content;
using Vocaterra.Game.Core.Voxel;
using Vocaterra.Game.Core.World.Far;
using Vocaterra.Game.Core.World.Generation;
using Vocaterra.Game.Core.World.Generation.Procedural;
using Vocaterra.Game.Core.World.Layout;
using Vocaterra.Game.Core.World.Options;
using Vocaterra.Game.Core.World.Regions;
using Vocaterra.Game.Core.World.Streaming;

namespace Vocaterra.Game.Core.World;

/// <summary>
/// The composition root of the world (B06, biomes plan section 3.2): it replaces the game's direct call to <see cref="SceneBuilder.Build"/>. The valley is always built by the unchanged scene
/// builder and frozen into a region; what differs is the grid. <see cref="WorldMode.Bounded"/> returns the scene as it is today (one dense grid), with the world's place query and the region
/// template's digest added, which the state digest then starts with. <see cref="WorldMode.Streamed"/> returns the same scene on a sparse grid whose generator is the composite source: inside
/// the valley, block for block what the bounded grid holds; everywhere else, the procedural land eased into the valley's edge.
/// </summary>
public static class WorldFactory
{
    /// <summary>The name of the valley's region.</summary>
    public const string ValleyRegionId = "valley";

    /// <summary>Makes a world.</summary>
    /// <param name="data">The game's content.</param>
    /// <param name="seed">The world seed.</param>
    /// <param name="mode">The kind of grid.</param>
    /// <param name="layout">The valley's layout when it is not the bundle's own (the game's <c>--scene</c>), or <see langword="null"/>.</param>
    /// <param name="towns">Regions on procedural ground to add to the valley (B15), or <see langword="null"/> for none; only a streamed world can hold them. B16 reads them from <c>world.json</c>.</param>
    /// <param name="options">The terrain options (Q02: <see cref="TerrainOptionData.Create"/>), or <see langword="null"/> for the defaults; they are laid over <c>world.json</c>'s numbers for the whole world (the streamed and the bounded grid), and the scene carries them.</param>
    /// <returns>The scene: the valley's spawn, NPCs, points and labels on the grid of the mode, with <see cref="Scene.Places"/> and <see cref="Scene.TemplateDigest"/> set.</returns>
    /// <exception cref="ArgumentException">A bounded world was asked for towns, or the regions overlap, crowd each other or leave the world (<see cref="RegionCatalog.Validate"/>).</exception>
    public static Scene Create(GameData data, ulong seed, WorldMode mode, SceneLayout? layout = null, IReadOnlyList<ProceduralReliefRegion>? towns = null, WorldOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(data);
        var chosen = options ?? WorldOptions.Default;
        data = chosen.IsDefault ? data : data.WithWorldGen(data.TerrainOptions.Apply(data.WorldGen, chosen)); // Q02: the options are laid over the world's numbers once, here; the defaults leave the data as it is
        towns ??= [];
        if (towns.Count > 0 && mode == WorldMode.Bounded)
        {
            throw new ArgumentException("Only a streamed world can hold regions besides the valley.", nameof(towns));
        }

        if (towns.FirstOrDefault(town => town.Seed != seed) is { } foreign)
        {
            throw new ArgumentException($"The region '{foreign.Id}' was built for another seed ({foreign.Seed}), so its ground is not this world's ({seed}).", nameof(towns));
        }

        var built = SceneBuilder.Build(layout ?? data.Scene, seed, null, ValleyUnderground.Create(data.Underground, seed)); // B13: the valley's buried stone holds the underground
        var region = AuthoredReliefRegion.Freeze(ValleyRegionId, built, keepChunks: mode == WorldMode.Streamed, edgeBlurRadius: data.WorldGen.Blend.Smoothing.BlurRadius);
        var catalog = new RegionCatalog([region, .. towns]);
        if (towns.Count > 0)
        {
            var vertical = data.WorldGen.Vertical;
            var problems = catalog.Validate(WorldLimits.Symmetric(WorldLimits.DefaultHalfExtent, vertical.MinY, vertical.MaxY), data.WorldGen.Blend.Margin);
            if (problems.Count > 0)
            {
                throw new ArgumentException(string.Join(" ", problems), nameof(towns));
            }
        }

        var composition = Compose(data, seed, catalog);
        if (mode == WorldMode.Bounded)
        {
            return built.WithWorld(built.Grid, composition.Places, region.TemplateDigest, null, null, chosen);
        }

        var grid = StreamedGrid(data, composition.Source);
        grid.Barrier = new BodyBarrier(region.Bounds.MinX, region.Bounds.MinZ, region.Bounds.MaxX, region.Bounds.MaxZ); // B07: the valley's edge is a wall for the body while the pass is closed
        return built.WithWorld(grid, composition.Places, TemplateDigestOf(region, towns), composition.Source, composition.World, chosen, new ProceduralCurrents(composition.Procedural.World)); // G04: the valley river's current first, the procedural rivers' beyond it
    }

    // The valley's digest alone while the world has no town (so a world without one keeps its digest); with towns, the SHA-256 of the valley's and then each town's, in the order given.
    private static byte[] TemplateDigestOf(AuthoredReliefRegion valley, IReadOnlyList<ProceduralReliefRegion> towns)
    {
        if (towns.Count == 0)
        {
            return valley.TemplateDigest;
        }

        using var hash = System.Security.Cryptography.IncrementalHash.CreateHash(System.Security.Cryptography.HashAlgorithmName.SHA256);
        hash.AppendData(valley.TemplateDigest);
        foreach (var town in towns)
        {
            hash.AppendData(town.TemplateDigest);
        }

        return hash.GetHashAndReset();
    }

    /// <summary>The world's pure parts for some regions: the composite source and the place query, both over one blend and one seed.</summary>
    /// <param name="data">The game's content.</param>
    /// <param name="seed">The world seed.</param>
    /// <param name="regions">The regions (the tests' own as well as the valley).</param>
    /// <param name="strategies">The code strategies the biome rows may name, or <see langword="null"/> for the defaults.</param>
    internal static WorldComposition Compose(GameData data, ulong seed, RegionCatalog regions, StrategyRegistry? strategies = null)
    {
        var blend = new RegionBlend(regions, data.WorldGen.Blend, data.WorldGen.Vertical.SeaLevel);
        var procedural = new ProceduralChunkSource(data.WorldGen, data.Biomes, seed, strategies, 0, blend, data.Underground);
        var source = new CompositeChunkSource(regions, procedural);
        var streamed = new StreamedWorld(source, new SurfaceBands(procedural, regions), new FarTerrainSampler(procedural.World, regions), regions);
        return new WorldComposition(source, new WorldQuery(procedural.World, regions), procedural, streamed);
    }

    /// <summary>A streamed grid over the world's limits (x and z plus and minus 30 000, the data's vertical range) that generates what is read from a source.</summary>
    /// <param name="data">The game's content.</param>
    /// <param name="source">The source.</param>
    internal static VoxelGrid StreamedGrid(GameData data, IChunkSource source)
    {
        var vertical = data.WorldGen.Vertical;
        return new VoxelGrid(WorldLimits.Symmetric(WorldLimits.DefaultHalfExtent, vertical.MinY, vertical.MaxY), new ChunkSourceGenerator(source));
    }

    /// <summary>
    /// Installs a whole chunk column of a streamed grid from one window of the source (the cheap way, about 1.6 ms for 24 layers), skipping the chunks that are already resident.
    /// </summary>
    /// <param name="grid">The streamed grid.</param>
    /// <param name="source">The composite source.</param>
    /// <param name="chunkX">The chunk column.</param>
    /// <param name="chunkZ">The chunk row.</param>
    /// <returns>How many chunks were installed.</returns>
    internal static int InstallColumn(VoxelGrid grid, CompositeChunkSource source, int chunkX, int chunkZ)
    {
        ArgumentNullException.ThrowIfNull(grid);
        ArgumentNullException.ThrowIfNull(source);
        var installed = 0;
        foreach (var chunk in source.GenerateColumn(chunkX, chunkZ))
        {
            if (grid.Limits.Contains(chunk.Coord) && grid.InstallChunk(chunk.Coord, ChunkSourceGenerator.ContentOf(chunk)))
            {
                installed++;
            }
        }

        return installed;
    }

    /// <summary>Hands a grid what a pure source made, as installable content (<see langword="null"/> for air).</summary>
    private sealed class ChunkSourceGenerator(IChunkSource source) : IChunkGenerator
    {
        public ChunkContent? Generate(VoxelChunkCoord coord) => ContentOf(source.Generate(coord));

        public int? HighestPossibleLayer(int chunkX, int chunkZ) => source is CompositeChunkSource composite ? composite.HighestPossibleLayer(chunkX, chunkZ) : null;

        public static ChunkContent? ContentOf(ChunkData data) => GridResidency.ContentOf(data);
    }
}

/// <summary>The pure parts of one composed world (<see cref="WorldFactory.Compose"/>).</summary>
/// <param name="Source">The composite chunk source.</param>
/// <param name="Places">The place query.</param>
/// <param name="Procedural">The procedural half of the source, blended into the regions.</param>
/// <param name="World">The parts a host drives residency and the far view from.</param>
internal sealed record WorldComposition(CompositeChunkSource Source, WorldQuery Places, ProceduralChunkSource Procedural, StreamedWorld World);
