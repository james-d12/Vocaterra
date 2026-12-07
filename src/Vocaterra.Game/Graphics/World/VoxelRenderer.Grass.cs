using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Vocaterra.Game.Core.Voxel;
using Vocaterra.Game.Diagnostics;

namespace Vocaterra.Game.Graphics.World;

public sealed partial class VoxelRenderer
{
    /// <summary>The decorative grass's density in percent (0 draws nothing extra).</summary>
    public int GrassPercent => _grassPercent;

    /// <summary>
    /// Whether the grass layer draws a tuft on the top of the grass block at (x, y, z) now (G02): the rule the layer is built and drawn by (<see cref="GrassMesher.IsDrawn"/>) at the quality's cap and the slider's
    /// share, with the biome read as the layer reads it. Close to the eye the distance does not thin the layer, so this is what the player sees. The game installs it as the simulation's
    /// <c>VoxelSimulation.TuftAt</c>, which asks it only for a grass block with open air over it. Always false while the slider is 0.
    /// </summary>
    /// <param name="x">The block's x.</param>
    /// <param name="y">The block's y.</param>
    /// <param name="z">The block's z.</param>
    public bool TuftDrawnAt(int x, int y, int z) =>
        _grassPercent > 0 && GrassMesher.IsDrawn(x, y, z, GrassMesher.WeightAt(_grassBiomes, _grassBiomeAt, x, z), Preset.GrassCapPercent / 100f, _grassPercent / 100f);

    /// <summary>How many quads of decorative grass the last <see cref="DrawWorld"/> drew.</summary>
    public int DrawnGrassQuads => _drawnGrassQuads;

    /// <summary>How many chunks' grass layers were built so far, and the time they took in milliseconds (a build is apart from the chunk's own mesh).</summary>
    public (int Built, double Milliseconds) GrassBuilds => (_grassBuilt, _grassMilliseconds);

    /// <summary>How many quads of grass the chunks near the eye hold right now (what is built, drawn or not).</summary>
    public int GrassQuadsBuilt
    {
        get
        {
            var quads = 0;
            foreach (var chunk in _chunks.Values)
            {
                quads += chunk.GrassQuads;
            }

            return quads;
        }
    }

    // Lets every chunk's grass layer go (the setting went to 0, or the quality's cap changed); the next scan builds them again if they are wanted.
    private void ReleaseAllGrass()
    {
        foreach (var chunk in _chunks.Values)
        {
            chunk.ReleaseGrass();
        }

        _grassDirty = true;
    }

    // Builds the grass layers of the chunks within reach of the eye that have none yet, nearest first, and lets go of the layers of the chunks well beyond it. Chunks come and go with the eye, so the scan runs when the
    // eye has moved a few blocks, a chunk was meshed again or a layer is still due; the budget bounds a frame's work like the chunk meshes' (always one build, so the view fills).
    private void UpdateGrass(Vector3 eye, double? budgetMilliseconds, double started)
    {
        if (_grassPercent == 0)
        {
            return;
        }

        if (!_grassDirty && _grassScanned && Vector3.DistanceSquared(eye, _grassScanEye) < 16f)
        {
            return;
        }

        _grassScanned = true;
        _grassScanEye = eye;
        var reach = Preset.GrassDistance + VoxelChunk.Size + (VoxelChunk.Size / 2);
        var reachSquared = (float)reach * reach;
        var keepSquared = (float)(reach + (2 * VoxelChunk.Size)) * (reach + (2 * VoxelChunk.Size));
        var due = _grassScratch;
        due.Clear();
        foreach (var coord in _resident)
        {
            var gpu = _chunks[coord];
            var distance = Vector3.DistanceSquared(gpu.Centre, eye);
            if (gpu.GrassBuilt)
            {
                if (distance > keepSquared)
                {
                    gpu.ReleaseGrass();
                }
            }
            else if (distance <= reachSquared)
            {
                due.Add(coord);
            }
            else if (gpu.Grass is not null && distance > keepSquared)
            {
                gpu.ReleaseGrass(); // the old layer a remesh left on screen until its new one came, and the chunk is out of reach: let it go
            }
        }

        _grassOrder.Eye = eye;
        due.Sort(_grassOrder);
        var submitted = 0;
        var waiting = false;
        foreach (var coord in due)
        {
            if (budgetMilliseconds is { } budget && submitted > 0 && MonotonicClock.Milliseconds() - started >= budget)
            {
                waiting = true;
                break;
            }

            if (_pipeline.IsGrassFlying(coord))
            {
                continue; // its layer is on its way
            }

            if (!SubmitGrass(coord, _chunks[coord]))
            {
                waiting = true; // the workers have all they can take: the next frame goes on
                break;
            }

            submitted++;
        }

        _grassDirty = waiting; // chunks are still waiting: the next frame goes on
        due.Clear();
    }

    // Hands a chunk's grass layer to the workers (the biomes of its sixteen 4 x 4 blocks and the sky's tile are read here, on the game thread); a chunk with no block that carries grass has none to build. Returns false when the job was not taken.
    private bool SubmitGrass(VoxelChunkCoord coord, ChunkGpu gpu)
    {
        if (!_grid.TryGetChunk(coord, out var chunk) || (chunk.KindMask & _grassBiomes.TopMask) == UInt128.Zero)
        {
            gpu.ReleaseGrass();
            gpu.GrassBuilt = true; // not resident, or no block that carries grass
            return true;
        }

        Func<int, int, string?>? biomeAt = null;
        if (_grassBiomeAt is { } lookup)
        {
            var (x0, z0) = (coord.X * VoxelChunk.Size, coord.Z * VoxelChunk.Size);
            var ids = new string?[16];
            for (var cell = 0; cell < ids.Length; cell++)
            {
                ids[cell] = lookup(x0 + ((cell & 3) << 2) + 2, z0 + ((cell >> 2) << 2) + 2);
            }

            biomeAt = (x, z) => ids[((((z - z0) >> 2) << 2) + ((x - x0) >> 2))];
        }

        var options = new GrassLayerOptions(Preset.GrassCapPercent / 100f, _grassBiomes, biomeAt, _skyExposure?.Tile(coord.X, coord.Z), gpu.Band, ChunkMesher.IsGrey(BlockId.Grass, _tracker.GreyKinds), _effects.ClimateColours ? _ground : null, _glPass is not null);
        return _pipeline.SubmitGrass(coord, options, this);
    }

    // The grass of a chunk, drawn quadrant by quadrant: the slider's share of the density rank tiers, thinned by the distance from the eye of the quadrant's middle, so the layer thins out over its outer half with no
    // edge to see: a tuft at a time goes, a quadrant at a time (8 blocks), never a whole chunk. No allocation.
    private void DrawGrass(ChunkGpu chunk, Vector3 eye, float reach, float slider)
    {
        var buffer = chunk.Grass;
        var glBuffer = chunk.GlGrass;
        if ((buffer is null && glBuffer is null) || chunk.GrassStart is not { } start || chunk.GrassCumulative is not { } cumulative)
        {
            return;
        }

        var origin = chunk.Box.Min;
        var dy = eye.Y - chunk.Centre.Y;
        for (var q = 0; q < GrassMesher.Quadrants; q++)
        {
            var dx = eye.X - (origin.X + ((q & 1) == 0 ? VoxelChunk.Size / 4f : 3f * VoxelChunk.Size / 4f));
            var dz = eye.Z - (origin.Z + ((q & 2) == 0 ? VoxelChunk.Size / 4f : 3f * VoxelChunk.Size / 4f));
            var distance = MathF.Sqrt((dx * dx) + (dy * dy) + (dz * dz));
            var share = Math.Clamp((reach - distance) / (reach * 0.5f), 0f, 1f) * slider;
            var tiers = (int)((share * GrassMesher.Tiers) + 0.5f);
            if (tiers <= 0)
            {
                continue;
            }

            var quads = cumulative[(q * (GrassMesher.Tiers + 1)) + Math.Min(tiers, GrassMesher.Tiers)];
            if (quads == 0)
            {
                continue;
            }

            if (glBuffer is not null)
            {
                _glPass!.Draw(glBuffer, start[q], quads); // the quadrant's quads, from its first one (a base vertex)
            }
            else
            {
                _device.SetVertexBuffer(buffer);
                _device.DrawIndexedPrimitives(PrimitiveType.TriangleList, start[q] * 4, 0, quads * 2);
            }

            _drawnGrassQuads += quads;
        }
    }


    // Nearest to the eye first (the grass scan sorts with this one object, so a scan makes no closure).
    private sealed class GrassOrder(VoxelRenderer owner) : IComparer<VoxelChunkCoord>
    {
        public Vector3 Eye { get; set; }

        public int Compare(VoxelChunkCoord a, VoxelChunkCoord b)
        {
            var da = Vector3.DistanceSquared(owner._chunks[a].Centre, Eye);
            var db = Vector3.DistanceSquared(owner._chunks[b].Centre, Eye);
            return da != db ? da.CompareTo(db) : a.Y != b.Y ? a.Y.CompareTo(b.Y) : a.Z != b.Z ? a.Z.CompareTo(b.Z) : a.X.CompareTo(b.X);
        }
    }

}
