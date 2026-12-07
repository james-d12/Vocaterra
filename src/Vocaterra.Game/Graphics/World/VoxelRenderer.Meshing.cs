using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Vocaterra.Game.Core.Language.Words;
using Vocaterra.Game.Core.Voxel;
using Vocaterra.Game.Diagnostics;
using Vocaterra.Game.Graphics.Far;
using Vocaterra.Game.Graphics.Figures;
using Vocaterra.Game.Graphics.Gl;
using Vocaterra.Game.Graphics.Sky;
using Vocaterra.Game.Streaming;

namespace Vocaterra.Game.Graphics.World;

public sealed partial class VoxelRenderer
{
    // Lets every mesh go and forgets the versions the tracker holds, so the next Remesh builds the view again, nearest first.
    private void ReleaseAllMeshes()
    {
        foreach (var coord in _resident.ToList())
        {
            _chunks[coord].Release();
        }

        _resident.Clear();
        _tracker.DiscardAll();
        _pipeline.Reset();
        _meshVersion++;
    }

    /// <summary>
    /// Where the fog is complete for a view distance: a little inside it, so the last chunks fade out before they are cut off. The weather's <paramref name="fog"/> (0 to 1, E05) brings it
    /// nearer, straight in the channel (<see cref="SkyWeather.FogReach"/>): at 0 it is the clear-weather distance, at 1 about a third of the view distance. The fog's start keeps its
    /// proportion to the end (<see cref="FogStartFraction"/>).
    /// </summary>
    /// <param name="viewDistance">The view distance in blocks.</param>
    /// <param name="fog">The weather's fog channel.</param>
    public static float FogEndFor(int viewDistance, float fog = 0f) => viewDistance * 0.94f * SkyWeather.FogReach(fog);

    /// <summary>The far plane of the camera for a view distance: past the fog's end and the last chunk's corner.</summary>
    public static float FarPlaneFor(int viewDistance) => viewDistance + (2f * VoxelChunk.Size);

    /// <summary>
    /// The far plane of the camera over a tall streamed world (B07): the chunks are drawn out to the view distance across whatever their height, so the farthest corner of a peak at the world's top
    /// stands a view distance away across and the world's height up or down, and the plane must be past it (a peak at 300 is not cut off while its foot is in view).
    /// </summary>
    /// <param name="viewDistance">The view distance in blocks, across.</param>
    /// <param name="worldHeight">The world's height in blocks (384 by default).</param>
    public static float FarPlaneFor(int viewDistance, int worldHeight)
    {
        var across = viewDistance + (2f * VoxelChunk.Size);
        return MathF.Sqrt((across * across) + ((float)worldHeight * worldHeight)) + VoxelChunk.Size;
    }

    /// <summary>The share of the fog's end where the haze starts when the far view is on (B07): the voxel land stays clear (at the high preset the haze starts at a kilometre, past the chunks) and the far land fades over almost all of its range, 30 percent at 5 km and 60 percent at 10 km of 16, to the sky's own colour at the end, so the far edge is no line.</summary>
    public const float FarFogStartFraction = 0.06f;

    /// <summary>
    /// Where the haze is complete when the far view reaches <paramref name="range"/> blocks (B07): the range itself in clear weather, so the far land fades into the sky colour as it ends, and the
    /// weather's fog brings it in cubically towards the voxel view's own fog end (a thick fog still hides the far view first).
    /// </summary>
    /// <param name="viewDistance">The voxel view distance.</param>
    /// <param name="range">The far view's range.</param>
    /// <param name="fog">The weather's fog channel.</param>
    public static float FarFogEnd(int viewDistance, int range, float fog = 0f)
    {
        var reach = SkyWeather.FogReach(fog);
        return FogEndFor(viewDistance, fog) + (Math.Max(0f, range - (viewDistance * 0.94f)) * reach * reach * reach);
    }

    private float FogEndNow(int viewDistance, float weather) => _farRange > 0 ? FarFogEnd(viewDistance, (int)_farRange, weather) : FogEndFor(viewDistance, weather);

    private float FogStartOf(float end) => end * (_farRange > 0 ? FarFogStartFraction : FogStartFraction);

    private int MeshCap(QualityPreset preset) => _grid.IsStreamed ? preset.MaxMeshedChunks : int.MaxValue;

    /// <summary>Gives the renderer the voxel zone's stage counters (B43): it adds the chunks it meshes, uploads and draws for the first time, or nothing with <see langword="null"/>.</summary>
    /// <param name="counters">The counters, or <see langword="null"/>.</param>
    public void SetPipelineCounters(PipelineCounters? counters) => _counters = counters;

    /// <summary>Gives the sky's exposure the natural surface heights the residency's workers made (B44), so a mesh's sky tile needs no evaluation of the height model on the game thread.</summary>
    /// <param name="heights">The residency's store, or <see langword="null"/>.</param>
    public void SetNaturalHeights(ColumnNaturalHeights? heights) => _skyExposure?.SetNaturalHeights(heights);

    /// <summary>The sky tiles built from the workers' heights and the ones that evaluated the height model on the game thread (B44).</summary>
    internal (long FromHeights, long Computed) SkyTileSources => _skyExposure?.TileSources ?? (0, 0);

    /// <summary>
    /// Gives the renderer the far view to draw beyond the chunks (B07), or <see langword="null"/> for none (the bounded valley, or the far view off): the haze and the far plane follow its range. Call after
    /// <see cref="SetPreset"/> when the range changes.
    /// </summary>
    /// <param name="far">The far view, or <see langword="null"/>.</param>
    public void SetFarView(FarView? far)
    {
        _far = far;
        far?.SetNearReady((cx, cz) => _columnReady.TryGetValue((cx, cz), out var ready) && ready);
        far?.SetGreyKinds(_tracker.GreyKinds, FarTerrainRenderer.Release);
        var range = far is { Settings.Enabled: true } ? far.Settings.Range : 0;
        _farRenderer ??= far is null ? null : new FarTerrainRenderer(_device, far, _atlas.Texture);
        if (range != _farRange)
        {
            _farRange = range;
            SetAtmosphere(_look);
        }
    }

    // Which chunk columns the near zone has wholly drawn (every chunk the view wants in the column has its mesh, and there is one): the far view covers the others (B07e), so no column of the zone is sky or a floating slab while its chunks are made.
    private void RefreshColumnReadiness()
    {
        if (_readinessVersion == _meshVersion)
        {
            return; // no chunk got or lost a mesh and the wanted chunks are the same since the last frame
        }

        _readinessVersion = _meshVersion;
        _columnReady.Clear();
        foreach (var coord in _wanted)
        {
            var key = (coord.X, coord.Z);
            _columnReady[key] = (!_columnReady.TryGetValue(key, out var before) || before) && _tracker.HasMesh(coord);
        }
    }

    /// <summary>Whether the renderer draws a streamed world (its counts of chunks depend on how it was loaded).</summary>
    public bool IsStreamed => _grid.IsStreamed;

    /// <summary>The far view's range in blocks now (0: none).</summary>
    public int FarRange => (int)_farRange;

    /// <summary>
    /// Whether the far pass draws nothing this frame (its tiles are still uploaded, so they are there when it draws again): the fog is complete before the far land begins (under water, in lava, in the thickest weather), or the eye is buried
    /// (<see cref="BuriedEye"/>: deep under all the land round it, in a cave, where no way out to the far land is near).
    /// </summary>
    public bool FarHidden => _buried || (_far is { } far && _effect.FogEnd <= far.Settings.InnerFraction * Preset.ViewDistance);

    // The lowest surface of the land in the chunk columns round the eye (BuriedEye.Reach of them on each side): their sky tiles are the ones the meshes of the near chunks are made with, so they are there already.
    private static int LowestSurfaceAround(Vector3 eye, SkyExposure sky)
    {
        var (cx, cz) = ((int)MathF.Floor(eye.X) >> VoxelChunk.Shift, (int)MathF.Floor(eye.Z) >> VoxelChunk.Shift);
        var lowest = int.MaxValue;
        for (var dz = -BuriedEye.Reach; dz <= BuriedEye.Reach; dz++)
        {
            for (var dx = -BuriedEye.Reach; dx <= BuriedEye.Reach; dx++)
            {
                lowest = Math.Min(lowest, sky.Tile(cx + dx, cz + dz).Lowest);
            }
        }

        return lowest;
    }

    /// <summary>How many far tiles the last <see cref="DrawWorld"/> drew.</summary>
    public int DrawnFarTiles => _farRenderer?.DrawnTiles ?? 0;

    /// <summary>Frees a far tile's buffer (the far view drops it).</summary>
    /// <param name="tile">The tile.</param>
    public static void ReleaseFarTile(FarTile tile) => FarTerrainRenderer.Release(tile);

    /// <summary>
    /// Sets the NPC figures that are drawn with the world. Their meshes are built each frame into one reused buffer (the figures idle, talk and turn: S15), so a frame
    /// allocates nothing for them.
    /// </summary>
    public void SetFigures(IReadOnlyList<NpcFigure> figures)
    {
        ArgumentNullException.ThrowIfNull(figures);
        _figures = figures;
    }

    /// <summary>How many quads the figures drew last frame (the NPCs and, in the shoulder view, the player).</summary>
    public int DrawnFigureQuads { get; private set; }

    /// <summary>What the mesh builds have cost so far.</summary>
    public MeshStats Stats
    {
        get
        {
            var vertices = 0;
            var quads = 0;
            foreach (var coord in _resident)
            {
                var chunk = _chunks[coord];
                vertices += (chunk.OpaqueQuads + chunk.AlphaQuads + chunk.PlantQuads + chunk.LitQuads + chunk.GlowQuads) * 4;
                quads += chunk.OpaqueQuads + chunk.AlphaQuads + chunk.PlantQuads + chunk.LitQuads + chunk.GlowQuads;
            }

            return new MeshStats(
                _grid.IsStreamed ? _grid.ResidentChunkCount : BoxChunks(_grid.Limits),
                _meshed,
                vertices,
                quads,
                _totalMilliseconds,
                _longestMilliseconds,
                _wanted.Count,
                _resident.Count,
                _pending,
                _view.EmptyChunks,
                _buriedSkipped,
                _released);
        }
    }

    /// <summary>How many undergrowth quads the last <see cref="DrawWorld"/> drew (the plants of the chunks near the eye).</summary>
    public int DrawnPlantQuads => _drawnPlantQuads;

    /// <summary>How many chunks the last <see cref="DrawWorld"/> drew (the rest were outside the view, outside the frustum or empty).</summary>
    public int DrawnChunks => _drawnChunks;

    /// <summary>How many chunks in view are still waiting for their mesh (zero when the picture is complete).</summary>
    public int PendingChunks => _pending;

    /// <summary>Whether every chunk in view within a few chunks of the eye (across, not up) has its mesh, and there is at least one: the near view is complete (B07b's probe of a move).</summary>
    /// <param name="eye">The eye in blocks.</param>
    /// <param name="chunks">The radius in chunks.</param>
    public bool IsMeshedAround(Vector3 eye, int chunks)
    {
        var centre = VoxelChunkCoord.FromBlock((int)MathF.Floor(eye.X), (int)MathF.Floor(eye.Y), (int)MathF.Floor(eye.Z));
        var any = false;
        foreach (var coord in _wanted)
        {
            if (Math.Abs(coord.X - centre.X) > chunks || Math.Abs(coord.Z - centre.Z) > chunks)
            {
                continue;
            }

            if (!_tracker.HasMesh(coord))
            {
                return false;
            }

            any = true;
        }

        return any;
    }

    /// <summary>
    /// Sets the block kinds drawn grey (the greyscale A/B, <see cref="GreyscaleWorld"/>): the chunks that hold a kind whose grey state changed are
    /// meshed again by the next <see cref="Remesh"/>; the other chunks keep their meshes.
    /// </summary>
    /// <param name="greyKinds">One bit per block kind (<see cref="ChunkMesher.KindBit"/>); 0 draws the whole world in colour.</param>
    public void SetGreyKinds(UInt128 greyKinds)
    {
        _greyScratch.Clear();
        if (_tracker.ChangeGreyKinds(greyKinds, _greyScratch))
        {
            // The meshes in flight were built with the old set: refused when they come back. The chunks that hold a kind whose state changed are built again in the background, the old meshes on screen until then.
            _pipeline.BumpEpoch();
            foreach (var coord in _greyScratch)
            {
                _pipeline.Invalidate(coord);
            }
        }

        _far?.SetGreyKinds(greyKinds, FarTerrainRenderer.Release); // the far land has the chunks' colours (B07)
    }

    /// <summary>
    /// Builds the meshes the eye needs: the chunks in view whose mesh is missing or out of date, in-frustum ones first and nearest first, and lets go of the meshes of the chunks that went out of range. Returns how many meshes it put on
    /// the card. The blocks each chunk reads are copied on this thread and the meshes are built on the workers (<see cref="SetMeshPool"/>); this call takes back what they finished within the time budget (always at least one, so the
    /// view fills even on a slow frame), meshes a chunk that an edit just changed near the eye in the same call, so a block broken or placed shows in the frame, and hands the workers the next chunks (B21). With no workers the
    /// chunks are built here, as they were before. A chunk whose blocks changed after its snapshot is built again, never shown from the old blocks; the old mesh stays on screen until the new one replaces it. A mesh built in another light band than the
    /// look's (E02) is stale, not due: it stays on screen, drawn with its band's tint, until its replacement is built; the due chunks come first, then the stale ones.
    /// </summary>
    /// <param name="eye">The eye in blocks.</param>
    /// <param name="frustum">The camera's frustum, to build what is on screen first, or <see langword="null"/>.</param>
    /// <param name="budgetMilliseconds">The most time to spend on this thread, or <see langword="null"/> to build everything that is due and wait for it (a scripted run before its screenshot).</param>
    public int Remesh(Vector3 eye, BoundingFrustum? frustum = null, double? budgetMilliseconds = null)
    {
        var built = RemeshOnce(eye, frustum, budgetMilliseconds);
        if (budgetMilliseconds is not null)
        {
            return built;
        }

        // No budget: the view is made before the call returns. The workers take their time; this thread waits for them and takes what they finish.
        var waitStarted = MonotonicClock.Milliseconds();
        while ((_pipeline.Busy || (_grassPercent > 0 && _grassDirty)) && MonotonicClock.Milliseconds() - waitStarted < RemeshWaitLimitMilliseconds)
        {
            if (_pipeline.IsAsync)
            {
                Thread.Sleep(1);
            }

            built += RemeshOnce(eye, frustum, null);
        }

        return built;
    }

    private int RemeshOnce(Vector3 eye, BoundingFrustum? frustum, double? budgetMilliseconds)
    {
        UpdateEyeSky(eye);
        var wanted = _view.Update(eye.X, eye.Y, eye.Z);
        var started = MonotonicClock.Milliseconds();
        if (!ReferenceEquals(wanted, _wanted))
        {
            _wanted = wanted;
            ReleaseOutOfRange(eye);
            _pipeline.SetWanted(wanted);
            _meshVersion++;
        }

        // A light placed or removed (or a chunk that holds one coming or going) changes the glow of the chunks within its reach, whose blocks did not change: they are meshed again.
        var lights = _lights.TakeChanged();
        for (var i = 0; i < lights.Count; i++)
        {
            foreach (var reached in ChunkLightIndex.ChunksReachedBy(lights[i]))
            {
                _pipeline.Invalidate(reached);
            }
        }

        // A block placed or removed where it changes how far down the open sky reaches (B12) changes the darkening of the chunks under it: they are meshed again.
        if (_skyExposure is not null)
        {
            var dirty = _skyExposure.TakeDirty();
            for (var i = 0; i < dirty.Count; i++)
            {
                _pipeline.Invalidate(dirty[i]);
            }
        }

        var built = _pipeline.Frame(eye, frustum, budgetMilliseconds, started, this);
        _pending = _pipeline.Pending;
        UpdateGrass(eye, budgetMilliseconds, started);
        return built;
    }


    private static int BoxChunks(WorldLimits limits) => (limits.EndChunkX - limits.MinChunkX) * (limits.EndChunkY - limits.MinChunkY) * (limits.EndChunkZ - limits.MinChunkZ);

    // The mesh drawing state of a chunk, made when first asked for.
    private ChunkGpu GpuOf(VoxelChunkCoord coord)
    {
        if (!_chunks.TryGetValue(coord, out var gpu))
        {
            var origin = new Vector3(coord.X * VoxelChunk.Size, coord.Y * VoxelChunk.Size, coord.Z * VoxelChunk.Size);
            _chunks[coord] = gpu = new ChunkGpu(new BoundingBox(origin, origin + new Vector3(VoxelChunk.Size)));
        }

        return gpu;
    }

    /// <summary>A chunk was installed: nothing to do here, the view set sees it (the grid's residency version moved) and it is meshed when it is in view.</summary>
    /// <param name="coord">The chunk.</param>
    public void OnChunkInstalled(VoxelChunkCoord coord)
    {
    }

    /// <summary>A chunk was evicted: its mesh is let go with it.</summary>
    /// <param name="coord">The chunk.</param>
    public void OnChunkEvicted(VoxelChunkCoord coord)
    {
        if (_chunks.Remove(coord, out var gpu))
        {
            gpu.Release();
        }

        _resident.Remove(coord);
        _meshVersion++;
    }

    /// <inheritdoc />
    void IChunkMeshSink.Install(ChunkMeshResult result)
    {
        var coord = result.Coord;
        var gpu = GpuOf(coord);
        _meshVersion++;
        if (!gpu.MeshCounted)
        {
            gpu.MeshCounted = true;
            _counters?.Add(PipelineStage.Meshed, 1, result.FinishedAt);
        }

        if (result.Buried)
        {
            gpu.Release();
            _buriedSkipped++;
            _tracker.MarkMeshed(coord, result.Kinds, result.Band);
            _resident.Remove(coord);
            return;
        }

        // The new buffers go in place of the old in one step, so the chunk is never drawn without its mesh between two frames (an edit does not flicker).
        if (_glPass is { } glPass)
        {
            // Every part goes to the game's own buffers, and MonoGame gets none of them (B17a, B17b): on the game thread, as the pipeline hands them over.
            var glOpaque = UploadGl(glPass, result.Opaque);
            var glAlpha = UploadGl(glPass, result.Alpha);
            var glPlants = UploadGl(glPass, result.Plants);
            var glLit = UploadGl(glPass, result.Lit);
            gpu.ReleaseMeshes();
            (gpu.GlOpaque, gpu.OpaqueQuads) = (glOpaque, result.Opaque.Quads);
            (gpu.GlAlpha, gpu.AlphaQuads) = (glAlpha, result.Alpha.Quads);
            (gpu.GlPlants, gpu.PlantQuads) = (glPlants, result.Plants.Quads);
            (gpu.GlLit, gpu.LitQuads) = (glLit, result.Lit.Quads);
        }
        else
        {
            var (opaque, opaqueQuads) = Upload(result.Opaque);
            var (alpha, alphaQuads) = Upload(result.Alpha);
            var (plants, plantQuads) = Upload(result.Plants);
            var (lit, litQuads) = Upload(result.Lit);
            var (glow, glowQuads) = Upload(result.Glow);
            gpu.ReleaseMeshes();
            (gpu.Opaque, gpu.OpaqueQuads) = (opaque, opaqueQuads);
            (gpu.Alpha, gpu.AlphaQuads) = (alpha, alphaQuads);
            (gpu.Plants, gpu.PlantQuads) = (plants, plantQuads);
            (gpu.Lit, gpu.LitQuads) = (lit, litQuads);
            (gpu.Glow, gpu.GlowQuads) = (glow, glowQuads);
        }

        _tracker.MarkMeshed(coord, result.Kinds, result.Band);
        gpu.Band = result.Band;
        gpu.GrassBuilt = false; // the grass layer was made for the old blocks: built again, and the old one drawn until the new one comes
        if (gpu.HasMesh)
        {
            _resident.Add(coord);
            if (!gpu.UploadCounted)
            {
                gpu.UploadCounted = true;
                _counters?.Add(PipelineStage.GpuReady, 1, MonotonicClock.Milliseconds());
            }
        }
        else
        {
            _resident.Remove(coord);
        }

        _grassDirty = true;
        _meshed++;
        _totalMilliseconds += result.Milliseconds;
        _longestMilliseconds = Math.Max(_longestMilliseconds, result.Milliseconds);
    }

    /// <inheritdoc />
    void IChunkMeshSink.InstallGrass(ChunkMeshResult result)
    {
        if (_grassPercent == 0)
        {
            return; // the slider went to 0 while the layer was being made
        }

        if (!_chunks.TryGetValue(result.Coord, out var gpu) || result.Band != gpu.Band)
        {
            _grassDirty = true; // the chunk's mesh was built again in another band meanwhile: the layer is made for that one
            return;
        }

        gpu.ReleaseGrass();
        gpu.GrassBuilt = true;
        if (result.GrassStart is { } start && result.GrassCumulative is { } cumulative)
        {
            if (_glPass is { } glPass)
            {
                gpu.GlGrass = UploadGl(glPass, result.GrassMesh);
                gpu.GrassQuads = gpu.GlGrass is null ? 0 : result.GrassMesh.Quads;
            }
            else
            {
                var (buffer, quads) = Upload(result.GrassMesh);
                gpu.Grass = buffer;
                gpu.GrassQuads = quads;
            }

            gpu.GrassStart = start;
            gpu.GrassCumulative = cumulative;
        }

        _grassBuilt++;
        _grassMilliseconds += result.Milliseconds;
    }

    /// <inheritdoc />
    void IChunkMeshSink.GrassRefused(VoxelChunkCoord coord) => _grassDirty = true;

    /// <inheritdoc />
    void IChunkMeshSink.Release(VoxelChunkCoord coord)
    {
        if (_chunks.TryGetValue(coord, out var gpu))
        {
            gpu.Release();
        }

        _tracker.Discard(coord);
        _resident.Remove(coord);
        _meshVersion++;
    }

    // A chunk that has a mesh but is beyond the keep distance of the eye lets it go (and is due again if the eye comes back).
    private void ReleaseOutOfRange(Vector3 eye)
    {
        var keep = (long)_view.KeepDistance * _view.KeepDistance;
        List<VoxelChunkCoord>? let = null;
        foreach (var c in _resident)
        {
            // A streamed world keeps what is within the view across, whatever the height (the surface band decides the layers); a bounded one measures in three dimensions as it always did.
            var distance = _grid.IsStreamed ? ChunkViewSet.AcrossDistanceSquared(eye.X, eye.Z, c.X, c.Z) : ChunkViewSet.DistanceSquared(eye.X, eye.Y, eye.Z, c.X, c.Y, c.Z);
            if (distance > keep)
            {
                (let ??= []).Add(c);
            }
        }

        if (let is null)
        {
            return;
        }

        foreach (var c in let)
        {
            _chunks[c].Release();
            _tracker.Discard(c);
            _pipeline.Forget(c);
            _resident.Remove(c);
            _released++;
        }
    }

    private static IndexBuffer BuildIndexBuffer(GraphicsDevice device, int quads)
    {
        var indices = new ushort[quads * 6];
        for (var q = 0; q < quads; q++)
        {
            var v = (ushort)(q * 4);
            var i = q * 6;
            indices[i] = v;
            indices[i + 1] = (ushort)(v + 1);
            indices[i + 2] = (ushort)(v + 2);
            indices[i + 3] = v;
            indices[i + 4] = (ushort)(v + 2);
            indices[i + 5] = (ushort)(v + 3);
        }

        var buffer = new IndexBuffer(device, IndexElementSize.SixteenBits, indices.Length, BufferUsage.WriteOnly);
        buffer.SetData(indices);
        return buffer;
    }

    private static void WriteQuadIndices(short[] indices, int quad)
    {
        var v = (short)(quad * 4);
        var i = quad * 6;
        indices[i] = v;
        indices[i + 1] = (short)(v + 1);
        indices[i + 2] = (short)(v + 2);
        indices[i + 3] = v;
        indices[i + 4] = (short)(v + 2);
        indices[i + 5] = (short)(v + 3);
    }

    private (VertexBuffer? Buffer, int Quads) Upload(MeshPart part)
    {
        if (part.Quads == 0 || part.Vertices is null)
        {
            return (null, 0);
        }

        var buffer = new VertexBuffer(_device, VertexPositionColorTexture.VertexDeclaration, part.Quads * 4, BufferUsage.WriteOnly);
        buffer.SetData(part.Vertices, 0, part.Quads * 4);
        return (buffer, part.Quads);
    }

    private static GlChunkBuffer? UploadGl(GlChunkPass pass, MeshPart part) => part.Quads == 0 || part.Vertices is null ? null : pass.Upload(part.Vertices, part.Lights, part.Quads);

    private void DrawChunk(VertexBuffer? buffer, int quads)
    {
        if (buffer is null)
        {
            return;
        }

        _device.SetVertexBuffer(buffer);
        _device.DrawIndexedPrimitives(PrimitiveType.TriangleList, 0, 0, quads * 2);
    }

    // A small mesh built this frame (a figure, the highlight, the beacon), drawn from user arrays.
    private void DrawDynamic(MeshBuffer mesh)
    {
        var count = mesh.VertexCount;
        if (count == 0 || count > 4096)
        {
            return;
        }

        if (_scratchVertices.Length < count)
        {
            _scratchVertices = new VertexPositionColorTexture[count];
        }

        var source = mesh.Vertices;
        for (var i = 0; i < count; i++)
        {
            var v = source[i];
            _scratchVertices[i] = new VertexPositionColorTexture(new Vector3(v.X, v.Y, v.Z), new Color(v.Color), new Vector2(v.U, v.V));
        }

        _device.DrawUserIndexedPrimitives(PrimitiveType.TriangleList, _scratchVertices, 0, count, _scratchIndices, 0, count / 2);
        _device.Indices = _indices; // the user-array draw leaves no index buffer bound; the chunk draws set it again
    }


    private sealed class ChunkGpu(BoundingBox box)
    {
        public VertexBuffer? Opaque;
        public GlChunkBuffer? GlOpaque;
        public GlChunkBuffer? GlAlpha;
        public GlChunkBuffer? GlPlants;
        public GlChunkBuffer? GlLit;
        public GlChunkBuffer? GlGrass;
        public bool HasOpaque => Opaque is not null || GlOpaque is not null;
        public bool HasMesh => HasOpaque || Alpha is not null || Plants is not null || Lit is not null || GlAlpha is not null || GlPlants is not null || GlLit is not null;
        public int OpaqueQuads;
        public VertexBuffer? Alpha;
        public int AlphaQuads;
        public VertexBuffer? Plants;
        public int PlantQuads;
        public VertexBuffer? Lit;
        public int LitQuads;
        public VertexBuffer? Glow;
        public int GlowQuads;
        public VertexBuffer? Grass;
        public int GrassQuads;
        public int[]? GrassStart;
        public int[]? GrassCumulative;
        public bool GrassBuilt;
        public bool MeshCounted; // the B43 stage counters have counted this chunk's first mesh, upload and draw
        public bool UploadCounted;
        public bool SeenCounted;
        public LightBand Band;
        public BoundingBox Box { get; } = box;
        public Vector3 Centre { get; } = (box.Min + box.Max) / 2f;

        public bool Visible(BoundingFrustum frustum) => HasMesh && frustum.Intersects(Box);

        public void ReleaseGrass()
        {
            Grass?.Dispose();
            Grass = null;
            GlGrass?.Dispose();
            GlGrass = null;
            GrassQuads = 0;
            GrassStart = null;
            GrassCumulative = null;
            GrassBuilt = false;
        }

        public void Release()
        {
            ReleaseGrass();
            ReleaseMeshes();
        }

        public void ReleaseMeshes()
        {
            GlOpaque?.Dispose();
            GlAlpha?.Dispose();
            GlPlants?.Dispose();
            GlLit?.Dispose();
            GlOpaque = GlAlpha = GlPlants = GlLit = null;
            Opaque?.Dispose();
            Alpha?.Dispose();
            Plants?.Dispose();
            Lit?.Dispose();
            Glow?.Dispose();
            Opaque = null;
            Alpha = null;
            Plants = null;
            Lit = null;
            Glow = null;
            OpaqueQuads = 0;
            AlphaQuads = 0;
            PlantQuads = 0;
            LitQuads = 0;
            GlowQuads = 0;
        }
    }
}
