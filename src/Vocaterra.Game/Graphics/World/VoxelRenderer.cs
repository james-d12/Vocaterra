using System.Globalization;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Vocaterra.Game.Core.Light;
using Vocaterra.Game.Core.Voxel;
using Vocaterra.Game.Core.Water;
using Vocaterra.Game.Core.Water.Currents;
using Vocaterra.Game.Diagnostics;
using Vocaterra.Game.Graphics.Blocks;
using Vocaterra.Game.Graphics.Colour;
using Vocaterra.Game.Graphics.Far;
using Vocaterra.Game.Graphics.Figures;
using Vocaterra.Game.Graphics.Gl;
using Vocaterra.Game.Graphics.Sky;
using Vocaterra.Game.Graphics.Weather;
using Vocaterra.Game.Streaming;

namespace Vocaterra.Game.Graphics.World;

/// <summary>What building the chunk meshes cost and produced, for the run's report.</summary>
/// <param name="Chunks">The chunks in the grid.</param>
/// <param name="Meshed">How many chunk meshes were built (a chunk is built again after an edit, or when it comes back into view).</param>
/// <param name="Vertices">The vertices now on the graphics card.</param>
/// <param name="Quads">The quads (faces) now on the graphics card.</param>
/// <param name="TotalMilliseconds">The time spent meshing and uploading, all builds together.</param>
/// <param name="LongestMilliseconds">The slowest single chunk build.</param>
/// <param name="InView">The chunks within the view distance that hold something (the ones that are meshed and drawn).</param>
/// <param name="Resident">The chunks that have a mesh on the card now.</param>
/// <param name="Pending">The chunks in view still waiting for their mesh.</param>
/// <param name="EmptySkipped">The chunks never meshed because they hold nothing but air (counted over the whole grid).</param>
/// <param name="BuriedSkipped">The chunks passed by because they are full of opaque blocks all round, so they have no face to draw.</param>
/// <param name="Released">The meshes let go because the chunk went out of view.</param>
public readonly record struct MeshStats(
    int Chunks,
    int Meshed,
    int Vertices,
    int Quads,
    double TotalMilliseconds,
    double LongestMilliseconds,
    int InView = 0,
    int Resident = 0,
    int Pending = 0,
    int EmptySkipped = 0,
    int BuriedSkipped = 0,
    int Released = 0)
{
    /// <summary>The average build time of a chunk in milliseconds.</summary>
    public double MeanMilliseconds => Meshed == 0 ? 0 : TotalMilliseconds / Meshed;

    /// <summary>A one-line summary.</summary>
    public string Summary() => string.Create(
        CultureInfo.InvariantCulture,
        $"{Chunks} chunks ({EmptySkipped} empty, {InView} in view, {Resident} meshed now, {Pending} pending, {BuriedSkipped} buried skipped), {Meshed} meshes built in {TotalMilliseconds:0.0} ms (mean {MeanMilliseconds:0.00} ms, longest {LongestMilliseconds:0.00} ms), {Quads} faces, {Vertices} vertices");
}

/// <summary>
/// Draws the sky, far terrain, figures and overlays, then the nearby chunks and water.
/// MonoGame draws the sky, figures and overlays. The GL terrain pass combines each
/// chunk's light data with the current sun and glow without remeshing at dusk or dawn.
/// </summary>
public sealed partial class VoxelRenderer : IDisposable, IChunkResidencyListener, IChunkMeshSink
{
    /// <summary>The colour of the day's haze at the horizon (<see cref="SkyPalette.Horizon"/>), which is the clear colour and the fog's at noon, so far land fades into the sky.</summary>
    public static readonly Color Sky = new(SkyPalette.Horizon.R, SkyPalette.Horizon.G, SkyPalette.Horizon.B);

    /// <summary>The colour of the evening haze (S15), which is the clear colour and the fog's at the middle of a dusk.</summary>
    public static readonly Color DuskSky = new(SkyPalette.DuskHorizon.R, SkyPalette.DuskHorizon.G, SkyPalette.DuskHorizon.B);

    /// <summary>Where the fog starts, as a fraction of where it is complete (<see cref="FogEndFor"/>): the near land is clear, and from a third of the way out the distance turns to haze.</summary>
    public const float FogStartFraction = 0.8f;

    /// <summary>
    /// The sampler of the block atlas: the picture is sampled by the nearest texel (crisp pixels up close, no blur between them) and blended between the two
    /// nearest mip levels with distance, each level made cell by cell (<see cref="BlockArt.MipLevel"/>), so a far face is smooth and in its own colours instead of a shimmer.
    /// </summary>
    public static readonly SamplerState AtlasSampler = new()
    {
        Filter = TextureFilter.PointMipLinear,
        AddressU = TextureAddressMode.Clamp,
        AddressV = TextureAddressMode.Clamp,
    };

    // A chunk mesh is drawn with 16-bit indices, so it holds at most 65 532 vertices (16 383 quads). A full chunk of cubes tops out at 12 288 quads.
    private const int MaxQuadsPerMesh = MeshPart.MaxQuads;

    // The longest a scripted run's Remesh with no budget waits for the workers, in milliseconds of the wall clock.
    private const double RemeshWaitLimitMilliseconds = 120_000;

    /// <summary>The most quads a chunk mesh holds (the size of the shared quad index buffers).</summary>
    public const int MaxQuadsPerChunkMesh = MaxQuadsPerMesh;

    private readonly GraphicsDevice _device;
    private readonly BlockAtlas _atlas;
    private readonly VoxelGrid _grid;
    private readonly BasicEffect _effect;
    private readonly AlphaTestEffect _solid;
    private readonly GlChunkPass _glPass;
    private GlCardTimer? _card;
    private GlCardTimer? _farCard;
    private readonly SkyRenderer _sky;
    private MeshOptions _meshOptions;
    private readonly Func<int, int, int, (int Temperature, int Humidity)>? _ground;
    private readonly GridBlockSource _source;
    private readonly ChunkVersionTracker _tracker;
    private ChunkViewSet _view;
    private readonly Dictionary<VoxelChunkCoord, ChunkGpu> _chunks = [];
    private readonly ChunkLightIndex _lights;
    private readonly short[] _scratchIndices = new short[4096 * 6];
    private VertexPositionColorTexture[] _scratchVertices = new VertexPositionColorTexture[4096];
    private readonly List<ChunkGpu> _visible = [];
    private IReadOnlyList<NpcFigure> _figures = [];
    private readonly MeshBuffer _figureBuffer = new();
    private SkyLook _look;
    private readonly SkyExposure? _skyExposure;
    private float _eyeSky = 1f;
    private PrecipitationState _precipitation = PrecipitationState.None;
    private readonly PrecipitationRenderer _rain;
    private readonly VillageAmbienceRenderer _villageAmbience;
    private GraphicsEffects _effects = GraphicsEffects.All;
    private SkyLook _rawLook;
    private Vector3 _sunLight = Vector3.One;
    private readonly HashSet<VoxelChunkCoord> _resident = [];
    private IReadOnlyList<VoxelChunkCoord> _wanted = [];
    private readonly ChunkMeshPipeline _pipeline;
    private PipelineCounters? _counters;
    private readonly List<VoxelChunkCoord> _greyScratch = [];
    private readonly GrassOrder _grassOrder;
    private long _meshVersion;
    private long _readinessVersion = -1;
    private int _meshed;
    private double _totalMilliseconds;
    private double _longestMilliseconds;
    private int _drawnChunks;
    private int _drawnPlantQuads;
    private int _buriedSkipped;
    private int _released;
    private int _pending;
    private readonly Dictionary<(int X, int Z), bool> _columnReady = [];
    private FarView? _far;
    private FarTerrainRenderer? _farRenderer;
    private float _farRange;
    private readonly GrassBiomes _grassBiomes = GrassBiomes.Shipped;
    private Func<int, int, string?>? _grassBiomeAt;
    private int _grassPercent;
    private bool _grassDirty;
    private bool _grassScanned;
    private Vector3 _grassScanEye;
    private int _drawnGrassQuads;
    private int _grassBuilt;
    private double _grassMilliseconds;
    private readonly List<VoxelChunkCoord> _grassScratch = [];

    /// <summary>Creates the renderer for a grid, a quality preset and the sky's look at the start. Nothing is meshed yet: the first <see cref="Remesh"/> builds what the eye can see.</summary>
    /// <param name="log">Where the rain says it has no style for a precipitation kind (once), or <see langword="null"/>.</param>
    /// <param name="groundClimate">The ground temperature and humidity at a block (<see cref="GroundClimate.Of"/>), which the grass and the oak leaves take their colour from (B22); <see langword="null"/> for the colour map's middle everywhere.</param>
    /// <param name="naturalSurface">The natural surface y of a block column (<c>IPlaceInfo.NaturalSurfaceAt</c>), from which the ground darkens with depth (B12, <see cref="SkyDepthLight"/>); <see langword="null"/> for no darkening.</param>
    /// <param name="biomeAt">The id of the biome of a block column (<c>IPlaceInfo.BiomeAt</c>), which sets how lush the decorative grass is there (B18); <see langword="null"/> where the world has no place query (the valley).</param>
    public VoxelRenderer(GraphicsDevice device, BlockAtlas atlas, GlChunkPass pass, VoxelGrid grid, QualityPreset preset, in SkyLook look, IRiverCurrents? currents = null, Action<string>? log = null, Func<int, int, int>? naturalSurface = null, Func<int, int, string?>? biomeAt = null, Func<int, int, int, (int Temperature, int Humidity)>? groundClimate = null)
    {
        ArgumentNullException.ThrowIfNull(preset);
        _device = device;
        _atlas = atlas;
        _glPass = pass ?? throw new ArgumentNullException(nameof(pass));
        _grid = grid;
        Preset = preset;
        _rawLook = look;
        _look = look;
        ClearColour = new Color(look.FogColour.R, look.FogColour.G, look.FogColour.B);
        var fogEnd0 = FogEndNow(preset.ViewDistance, look.Fog);
        DryFog = new FogParameters(ClearColour.R / 255f, ClearColour.G / 255f, ClearColour.B / 255f, FogStartOf(fogEnd0), fogEnd0);
        _source = new GridBlockSource(grid, currents);
        _tracker = new ChunkVersionTracker(grid);
        _view = new ChunkViewSet(grid, preset.ViewDistance, MeshCap(preset)) { ResidencyRebuildCalls = 8 };
        var fogEnd = fogEnd0;
        _effect = new BasicEffect(device)
        {
            TextureEnabled = true,
            VertexColorEnabled = true,
            LightingEnabled = false,
            FogEnabled = true,
            FogColor = ClearColour.ToVector3(),
            FogStart = FogStartOf(fogEnd),
            FogEnd = fogEnd,
            Texture = atlas.Texture,
        };
        _solid = new AlphaTestEffect(device)
        {
            VertexColorEnabled = true,
            FogEnabled = true,
            FogColor = ClearColour.ToVector3(),
            FogStart = FogStartOf(fogEnd),
            FogEnd = fogEnd,
            Texture = atlas.Texture,
            AlphaFunction = CompareFunction.Greater,
            ReferenceAlpha = 110,
        };
        _sky = new SkyRenderer(device, look);
        _rain = new PrecipitationRenderer(device, grid, log);
        _villageAmbience = new VillageAmbienceRenderer(device);
        _lights = new ChunkLightIndex(grid);
        _grassBiomeAt = biomeAt;
        _skyExposure = naturalSurface is null ? null : new SkyExposure(grid, naturalSurface);
        _ground = groundClimate;
        _meshOptions = BaseOptions(preset); // the lights near a chunk are put in when it is meshed (BuildChunk)
        grid.AddResidencyListener(_tracker);
        grid.AddResidencyListener(this);
        _pipeline = new ChunkMeshPipeline(grid, _tracker, OptionsFor, currents) { Band = LightBand.Day };
        _grassOrder = new GrassOrder(this);
        SetLightTints(look);
        for (var i = 0; i < _scratchIndices.Length / 6; i++)
        {
            WriteQuadIndices(_scratchIndices, i);
        }
    }

    /// <summary>Sets the world-space chimney/hearth smoke emitters for subtle village ambience (ON05).</summary>
    public void SetSmokeSources(IReadOnlyList<Vector3> sources) => _villageAmbience.SetSources(sources);

    /// <summary>The lanterns and post torches of the world (S15): the places the glow comes from, kept current by the light index (<see cref="ChunkLightIndex"/>) as lights are placed, removed, installed or evicted.</summary>
    public IReadOnlyList<BlockPos> Lights => _lights.All;

    /// <summary>
    /// Gives the renderer the worker threads to build chunk meshes and grass layers on (B21): the streamed world's pool, or one of the bounded valley's own; <see langword="null"/> (the start) builds them on the game thread within the frame's
    /// budget, as before. The workers build from a snapshot of the blocks taken on the game thread (<see cref="ChunkSnapshot"/>) and the game thread puts the result on the card within the budget.
    /// </summary>
    /// <param name="pool">The pool, or <see langword="null"/>.</param>
    public void SetMeshPool(JobPool? pool) => _pipeline.Pool = pool;

    /// <summary>Whether chunk meshes are built on worker threads.</summary>
    public bool MeshesOnWorkers => _pipeline.IsAsync;

    /// <summary>What the meshing pipeline has done (jobs, results refused as stale, edits meshed in their own frame), for the stream stats line.</summary>
    public string MeshingSummary => string.Create(
        System.Globalization.CultureInfo.InvariantCulture,
        $"meshing: {(_pipeline.IsAsync ? "on workers" : "on the game thread")}, {_pipeline.Submitted} jobs, {_pipeline.Installed} installed, {_pipeline.Refused} refused as stale, {_pipeline.InlineEdits} edits meshed in their frame, {_pipeline.Pending} pending, worker time {_pipeline.BuildMilliseconds.Total:0} ms (longest {_pipeline.BuildMilliseconds.Longest:0.0})");

    /// <summary>How many chunks of the streamed grid a read on the game thread generated and installed (the residency driver makes them on the workers; this is what slipped past it).</summary>
    public long ChunksGeneratedByReads => _grid.ChunksGeneratedByReads;

    /// <summary>The pipeline that decides which chunks to mesh (tests read its counters).</summary>
    internal ChunkMeshPipeline Pipeline => _pipeline;

    // The mesh options of a chunk as they are now: the quality's, the band's, the lights near it and the sky over it (read on the game thread).
    private MeshOptions OptionsFor(VoxelChunkCoord coord) => _meshOptions with { Lights = _lights.Near(coord), Sky = _skyExposure?.Tile(coord.X, coord.Z) };

    /// <summary>The colour the target is cleared to and the fog's colour: the look's horizon colour (<see cref="SkyLook.FogColour"/>); the water's while the view is under water.</summary>
    public Color ClearColour { get; private set; }

    /// <summary>The fog above water (the look's haze colour, start and end for the preset): what <see cref="SetUnderwater"/> blends from.</summary>
    public FogParameters DryFog { get; private set; }

    /// <summary>How many vertices the rain sent in the last <see cref="DrawWorld"/> (E06; four to a drop, 0 when it does not rain or the eye is under water).</summary>
    public int DrawnRainVertices => _rain.DrawnVertices;

    /// <summary>
    /// Takes what falls this frame (E06), from the weather's channels: the precipitation pass of <see cref="DrawWorld"/> draws it after the water, with the quality's drop budget.
    /// </summary>
    /// <param name="state">The kind, the intensity and the wind.</param>
    public void SetPrecipitation(in PrecipitationState state) => _precipitation = state;

    /// <summary>The look the renderer draws in now (<see cref="SetAtmosphere"/>).</summary>
    public SkyLook Look => _look;

    private float _underwaterAmount;
    private float _moltenAmount;

    // Whether the eye is buried: well under the lowest surface of the land round it (BuriedEye), so no way out to the far land is near and the far pass is not drawn.
    private bool _buried;

    private PlayerLightData? _playerLightData;
    private double _playerLightStat;
    private Vector3 _playerLightAt;

    /// <summary>
    /// Sets the light round the player for the frames that follow (I05b): the light's numbers, the sheet's sum of <c>light</c> and where the light is (the player's eye). It is drawn through the program only (<see cref="LightFrame"/>), at night or
    /// underground; nothing is rebuilt and the world's light is untouched. A stat of 0 (nothing worn gives light) turns it off.
    /// </summary>
    /// <param name="data">The light's numbers (<c>game/light.json</c>).</param>
    /// <param name="lightStat">The stat sheet's sum of <c>light</c>.</param>
    /// <param name="position">The light's position in blocks.</param>
    public void SetPlayerLight(PlayerLightData data, double lightStat, Vector3 position)
    {
        _playerLightData = data;
        _playerLightStat = lightStat;
        _playerLightAt = position;
    }

    /// <summary>The light round the player as it is drawn this frame (I05b): the stat and the data turned into a reach and a strength by the daylight at the eye (<see cref="PlayerLightGlow.Daylight"/>); <see cref="PlayerLight.Off"/> when nothing is worn or it is day.</summary>
    public PlayerLight ActivePlayerLight => _playerLightData is { } data ? PlayerLight.Of(data, _playerLightStat, PlayerLightGlow.Daylight(WaterLight, _eyeSky)) : PlayerLight.Off;

    /// <summary>The share of the sky's light at the eye, 0 to 1 (B12, <see cref="SkyDepthLight"/>): 1 in the open, the cave minimum deep under the ground. 1 when the renderer has no height model.</summary>
    public float EyeSky => _eyeSky;

    /// <summary>How strongly the lights glow now (B12): the look's strength in the open, and at the most underground, where no daylight outshines a lantern, a torch or lava.</summary>
    public float GlowStrength => _look.LanternStrength + ((1f - _look.LanternStrength) * (1f - _eyeSky));

    /// <summary>
    /// How much of the water's own colour the light of the moment leaves, 0 to 1 (E02): the luminance of the look's sun light, 1 at noon, about 0.7 at dusk and 0.36 at night. The water's
    /// colour and fog still win under water, as before, but they are dimmed by this, so the water is dark at night and not a bright blue under a dark world.
    /// </summary>
    public float WaterLight { get; private set; } = 1f;

    /// <summary>
    /// Sets how far under water the view is (H05): the fog, the clear colour and the sky blend from the dry ones to the water's by <paramref name="amount"/>
    /// (<see cref="UnderwaterFog.Blend"/>). At 0 everything is exactly as above water. The renderer only applies the numbers; the rule is in Core.
    /// </summary>
    /// <param name="amount">How far under water, 0 to 1.</param>
    public void SetUnderwater(float amount)
    {
        if (amount == _underwaterAmount)
        {
            return;
        }

        _underwaterAmount = amount;
        ApplyFogState();
    }

    /// <summary>
    /// Sets how far in lava the view is: the fog, the clear colour and the sky blend from the ones round the eye to the lava's by <paramref name="amount"/> (<see cref="LavaFog.Blend"/>), over the water's. Lava is an opaque cube, so with the eye
    /// inside it nothing near is drawn: without its fog the view went through the rock to the caves and the land above. At 0 everything is as it was.
    /// </summary>
    /// <param name="amount">How far in lava, 0 to 1.</param>
    public void SetMolten(float amount)
    {
        if (amount == _moltenAmount)
        {
            return;
        }

        _moltenAmount = amount;
        ApplyFogState();
    }

    // The fog round the eye is that of water or lava (the view is veiled: no sky, no fog by height, no rain) by the larger of the two amounts.
    private float Veiled => Math.Max(_underwaterAmount, _moltenAmount);

    /// <summary>
    /// Updates the shader's sunlight, sky and fog for the current atmosphere.
    /// </summary>
    /// <param name="look">The look at this moment of the cycle.</param>
    public void SetAtmosphere(in SkyLook look)
    {
        _rawLook = look;
        _look = SunModel.Adjusted(look, _effects.SunFollowsHour); // with the sun not following the hour the dusk's light is the older, lighter one (B17c)
        SetLightTints(_look);
        var fogEnd = FogEndNow(Preset.ViewDistance, _look.Fog); // the weather's fog brings the distances in (E05); the view distance and the preset set the clear-weather ones
        DryFog = new FogParameters(_look.FogColour.R / 255f, _look.FogColour.G / 255f, _look.FogColour.B / 255f, FogStartOf(fogEnd), fogEnd);
        _sky.SetLook(_look);
        ApplyFogState();
    }

    // The share of the sky's light at the eye (B12): the fog, the haze and the clear colour darken with it, so the bright horizon does not show through a cave's far end as a sky, and the lights glow at full.
    private void UpdateEyeSky(Vector3 eye)
    {
        if (_skyExposure is null)
        {
            return;
        }

        _buried = BuriedEye.Next(_buried, (int)MathF.Floor(eye.Y), LowestSurfaceAround(eye, _skyExposure));

        var share = _skyExposure.FactorAt(eye.X, eye.Y, eye.Z);
        if (MathF.Abs(share - _eyeSky) < 0.002f)
        {
            return;
        }

        _eyeSky = share;
        ApplyFogState();
    }

    private void SetLightTints(in SkyLook look)
    {
        _sunLight = new Vector3(look.SunLight.R, look.SunLight.G, look.SunLight.B);
        WaterLight = Math.Clamp((0.3f * look.SunLight.R) + (0.59f * look.SunLight.G) + (0.11f * look.SunLight.B), 0f, 1f);
    }

    // The dry fog blended with the water's by the amount under water, then with the lava's by the amount in lava, applied to both effects, the clear colour and the sky's haze.
    private void ApplyFogState()
    {
        var fog = UnderwaterFog.Blend(DryFog, _underwaterAmount);
        var t = Math.Clamp(_underwaterAmount, 0f, 1f);
        var dim = (WaterLight - 1f) * t; // the water's share of the blend, dimmed by the light: dry * (1 - t) + water * t becomes dry * (1 - t) + water * light * t
        var colour = new Vector3(fog.Red + (dim * UnderwaterFog.WaterRed), fog.Green + (dim * UnderwaterFog.WaterGreen), fog.Blue + (dim * UnderwaterFog.WaterBlue)) * _eyeSky;
        var molten = Math.Clamp(_moltenAmount, 0f, 1f);
        if (molten > 0f)
        {
            fog = LavaFog.Blend(fog, molten);
            colour = Vector3.Lerp(colour, new Vector3(LavaFog.LavaRed, LavaFog.LavaGreen, LavaFog.LavaBlue), molten); // the lava glows: neither the day's light nor the cave's dark takes its colour
        }

        ClearColour = Veiled <= 0f ? new Color(new Vector3(_look.FogColour.R, _look.FogColour.G, _look.FogColour.B) / 255f * _eyeSky) : new Color(colour);
        ApplyFog(_effect, colour, fog);
        ApplyFog(_solid, colour, fog);
        _sky.SetHaze(ClearColour, Veiled);
    }

    private static void ApplyFog(IEffectFog effect, Vector3 colour, FogParameters fog)
    {
        effect.FogColor = colour;
        effect.FogStart = fog.Start;
        effect.FogEnd = fog.End;
    }

    /// <summary>The quality preset in force: the one the renderer was made with, or the last <see cref="SetPreset"/> gave.</summary>
    public QualityPreset Preset { get; private set; }

    /// <summary>
    /// Changes the quality preset while the game runs (the menu): the view distance, the fog, the undergrowth and the corner shading follow. When the undergrowth or the corner
    /// shading change, every mesh is let go, so the next <see cref="Remesh"/> builds the view again with the new options (nearest first); a new distance alone keeps the meshes
    /// (the chunks past the new distance go in the next <see cref="Remesh"/>, the new ones come in nearest first). The sky takes the cloud setting at its next draw.
    /// </summary>
    /// <param name="preset">The new preset.</param>
    public void SetPreset(QualityPreset preset)
    {
        ArgumentNullException.ThrowIfNull(preset);
        if (preset == Preset)
        {
            return;
        }

        var remesh = preset.AmbientOcclusion != Preset.AmbientOcclusion || preset.PlantKeepPercent != Preset.PlantKeepPercent;
        var regrow = preset.GrassCapPercent != Preset.GrassCapPercent;
        Preset = preset;
        if (regrow)
        {
            ReleaseAllGrass(); // the layer holds the tufts up to the quality's cap: built again, near the eye, by the next Remesh
        }

        var fogEnd = FogEndNow(preset.ViewDistance, _look.Fog);
        DryFog = new FogParameters(DryFog.Red, DryFog.Green, DryFog.Blue, FogStartOf(fogEnd), fogEnd);
        _view.Detach();
        _view = new ChunkViewSet(_grid, preset.ViewDistance, MeshCap(preset)) { ResidencyRebuildCalls = 8 };
        _meshOptions = BaseOptions(preset);
        if (remesh)
        {
            ReleaseAllMeshes(); // the corners and the undergrowth are in the meshes: build them again
        }

        _wanted = [];
        _pipeline.SetWanted(_wanted);
        ApplyFogState(); // the fog of the new distance
    }

    /// <summary>
    /// The decorative grass's density, 0 to 100 percent (B18, the settings page's Grass slider). Moving it between two values above 0 builds nothing again: each chunk's grass layer holds the tufts up to the quality's cap
    /// in the order of their density rank, and the slider only chooses how many tiers of it are drawn. From 0 the layers are built near the eye by the next <see cref="Remesh"/>; to 0 they are let go and nothing extra is drawn.
    /// </summary>
    /// <param name="percent">The density in percent.</param>
    public void SetGrass(int percent)
    {
        percent = Math.Clamp(percent, 0, 100);
        if (percent == _grassPercent)
        {
            return;
        }

        var wasOff = _grassPercent == 0;
        _grassPercent = percent;
        if (percent == 0)
        {
            ReleaseAllGrass();
        }
        else if (wasOff)
        {
            _grassDirty = true;
        }
    }

    private MeshOptions BaseOptions(QualityPreset preset) =>
        new(preset.AmbientOcclusion, preset.PlantKeepPercent, Ground: _effects.ClimateColours ? _ground : null, Data: true);

    /// <summary>The graphics effects now in force (B17c).</summary>
    public GraphicsEffects Effects => _effects;

    /// <summary>
    /// Only climate colours change mesh materials. The other settings update shader uniforms.
    /// </summary>
    /// <param name="effects">The effects.</param>
    public void SetEffects(GraphicsEffects effects)
    {
        ArgumentNullException.ThrowIfNull(effects);
        if (effects == _effects)
        {
            return;
        }

        var was = _effects;
        _effects = effects;
        _meshOptions = BaseOptions(Preset);
        var remesh = effects.ClimateColours != was.ClimateColours;
        if (effects.SunFollowsHour != was.SunFollowsHour)
        {
            SetAtmosphere(_rawLook);
        }

        if (remesh)
        {
            ReleaseAllMeshes();
            ReleaseAllGrass();
        }
    }

    /// <summary>Gives the renderer a timer for the card's time round the chunk passes (B17b, <c>--stream-stats</c>); <see langword="null"/> for none. The renderer disposes it with itself.</summary>
    /// <param name="timer">The timer, or <see langword="null"/>.</param>
    public void SetCardTimer(GlCardTimer? timer)
    {
        _card?.Dispose();
        _card = timer;
    }

    /// <summary>Gives the renderer a second timer for the card's time round the far view's pass (B47, <c>--stream-stats</c>); <see langword="null"/> for none. The renderer disposes it with itself.</summary>
    /// <param name="timer">The timer, or <see langword="null"/>.</param>
    public void SetFarCardTimer(GlCardTimer? timer)
    {
        _farCard?.Dispose();
        _farCard = timer;
    }

    /// <summary>The processor time each frame spent on the far view's pass (B47: the uploads, the choice of the visible tiles and the draw calls, through the terrain program), for the comparison of the two paths.</summary>
    public Vocaterra.Game.Core.Reporting.BusyFrameStats FarPassTimes { get; } = new();

    /// <summary>The card's time each frame spent on the far view's pass, from a GL timer query (B47), or <see langword="null"/> when there is no timer.</summary>
    public Vocaterra.Game.Core.Reporting.BusyFrameStats? FarCardTimes => _farCard?.Times;

    /// <summary>CPU time spent submitting the chunk draws, excluding figures.</summary>
    public Vocaterra.Game.Core.Reporting.BusyFrameStats ChunkPassTimes { get; } = new();

    /// <summary>The card's time each frame spent on the chunk passes, from a GL timer query (B17b), or <see langword="null"/> when there is no timer.</summary>
    public Vocaterra.Game.Core.Reporting.BusyFrameStats? CardTimes => _card?.Times;

    /// <summary>The game's own GLSL pass.</summary>
    public GlChunkPass GlPass => _glPass;


    /// <inheritdoc />
    public void Dispose()
    {
        _grid.RemoveResidencyListener(_tracker);
        _grid.RemoveResidencyListener(this);
        _view.Detach();
        _pipeline.Dispose();
        _far?.Clear(FarTerrainRenderer.Release); // the far tiles' GPU buffers are freed with the device still alive, not left to finalizers that run after it is gone (a native crash at exit)
        _lights.Detach();
        foreach (var chunk in _chunks.Values)
        {
            chunk.Release();
        }

        _card?.Dispose();
        _farCard?.Dispose();
        _glPass.Dispose();
        _effect.Dispose();
        _solid.Dispose();
        _sky.Dispose();
        _rain.Dispose();
        _villageAmbience.Dispose();
    }

}

/// <summary>Where the player's own figure stands, for the behind-the-shoulder view (S15).</summary>
/// <param name="X">The middle of the feet, east, in blocks.</param>
/// <param name="Y">The feet, up.</param>
/// <param name="Z">The middle of the feet, south.</param>
/// <param name="YawRadians">The facing (0 north, a quarter turn east).</param>
/// <param name="PitchRadians">The look up (positive) or down.</param>
/// <param name="WalkPhase">The stride, which grows with the distance walked.</param>
/// <param name="Moving">Whether the player is walking.</param>
public readonly record struct PlayerAvatar(float X, float Y, float Z, float YawRadians, float PitchRadians, float WalkPhase, bool Moving, PlayerGear? Gear = null);

/// <summary>What the first-person arm is doing and holding this frame (S15).</summary>
/// <param name="Held">The model of the selected item.</param>
/// <param name="Motion">The sway and the swing.</param>
/// <param name="Light">The scene's light on the arm (<see cref="ArmLight"/>).</param>
/// <param name="Sleeve">The sleeve colour the worn gear gives (I09), or <see langword="null"/> for the player's plain sleeve.</param>
/// <param name="OffHand">What the left hand holds (I09), or <see langword="null"/> for no second arm.</param>
public readonly record struct ArmFrame(HeldChoice Held, ArmMotion Motion, (float R, float G, float B) Light, (byte R, byte G, byte B)? Sleeve = null, HeldChoice? OffHand = null);
