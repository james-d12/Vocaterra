using Vocaterra.Game.Core.Language.Words;
using Vocaterra.Game.Core.Voxel;
using Vocaterra.Game.Core.Water;
using Vocaterra.Game.Core.Water.Currents;
using Vocaterra.Game.Graphics.Blocks;
using Vocaterra.Game.Graphics.Colour;
using Vocaterra.Game.Graphics.Water;

namespace Vocaterra.Game.Graphics.World;

/// <summary>Read access to the blocks of a world for the mesher; anything outside the world reads as air unless the source says otherwise.</summary>
public interface IBlockSource
{
    /// <summary>The block at the position.</summary>
    BlockId Get(int x, int y, int z);

    /// <summary>The state byte of the cell (K01, K04): what the oak blocks' shapes and the log's axis are read from; 0 unless the source holds states (<see cref="HasStates"/>).</summary>
    byte GetState(int x, int y, int z) => 0;

    /// <summary>Whether any cell the mesher reads may hold a state other than 0; while false the mesher does not read states at all, so a world with none (the scene) pays nothing for them.</summary>
    bool HasStates => false;

    /// <summary>The level of the water at the position (read only where <see cref="Get"/> says water); a source unless the source holds levels.</summary>
    WaterLevel GetWater(int x, int y, int z) => WaterLevel.Source;

    /// <summary>The way the water at the position runs (the surface's ripples follow it); zero for water that does not move.</summary>
    FlowVector FlowAt(int x, int y, int z) => FlowVector.Zero;
}

/// <summary>
/// The blocks of a <see cref="VoxelGrid"/> as a mesher source, read by peeking (<see cref="VoxelGrid.PeekBlock"/>, <see cref="VoxelGrid.TryGetChunk"/>): a chunk that is not resident reads as air and
/// nothing is generated or installed. The floor under the world (below <see cref="WorldLimits.MinY"/>) reads as stone so the underside of the
/// world is not meshed; the other three sides read as air, so the edge of the world shows its layers.
/// </summary>
/// <param name="Grid">The grid to read.</param>
/// <param name="Currents">The river's currents (still-looking source water in a river runs downstream), or <see langword="null"/> for none.</param>
public sealed record GridBlockSource(VoxelGrid Grid, IRiverCurrents? Currents = null) : IBlockSource
{
    private readonly PeekReader _peek = new(Grid);

    /// <inheritdoc />
    public BlockId Get(int x, int y, int z) => y < Grid.Limits.MinY ? BlockId.Stone : Grid.PeekBlock(x, y, z);

    /// <inheritdoc />
    public byte GetState(int x, int y, int z) => _peek.GetState(x, y, z);

    /// <inheritdoc />
    public bool HasStates => true;

    /// <inheritdoc />
    public WaterLevel GetWater(int x, int y, int z) => _peek.GetWater(x, y, z);

    /// <inheritdoc />
    public FlowVector FlowAt(int x, int y, int z)
    {
        var flow = FlowVector.At(_peek, x, y, z);
        if (flow.IsHorizontal || Currents is null || Grid.PeekBlock(x, y, z) != BlockId.Water || !_peek.GetWater(x, y, z).IsSource)
        {
            return flow;
        }

        return Currents.At(x, z);
    }

    // The grid as <see cref="FlowVector"/> reads it, without generating a chunk: the two reads it makes (a block, a level) peek.
    private sealed class PeekReader(VoxelGrid grid) : IVoxelReader
    {
        public WorldLimits Limits => grid.Limits;

        public bool InBounds(int x, int y, int z) => grid.InBounds(x, y, z);

        public BlockId GetBlock(int x, int y, int z) => grid.PeekBlock(x, y, z);

        public byte GetState(int x, int y, int z) =>
            grid.InBounds(x, y, z) && grid.TryGetChunk(VoxelChunkCoord.FromBlock(x, y, z), out var chunk)
                ? chunk.GetState(x & (VoxelChunk.Size - 1), y & (VoxelChunk.Size - 1), z & (VoxelChunk.Size - 1))
                : (byte)0;

        public WaterLevel GetWater(int x, int y, int z) =>
            grid.InBounds(x, y, z) && grid.TryGetChunk(VoxelChunkCoord.FromBlock(x, y, z), out var chunk)
                ? chunk.GetWater(x & (VoxelChunk.Size - 1), y & (VoxelChunk.Size - 1), z & (VoxelChunk.Size - 1))
                : WaterLevel.Source;

        public bool IsSolid(int x, int y, int z) => !InBounds(x, y, z) || BlockDefinition.IsSolid(GetBlock(x, y, z));

        public bool BlocksBody(int x, int y, int z) => BodyCollision.BlocksBody(this, x, y, z); // K03's shared rule, shapes included

        public bool CanStandOn(int x, int y, int z) => BodyCollision.CanStandOn(this, x, y, z);

        public int HighestBlock(int x, int z) => throw new NotSupportedException("The mesher does not ask for the highest block of a column.");
    }
}

/// <summary>How the renderer draws a block kind: a full cube, a liquid, or a small shape of its own.</summary>
public enum BlockShape
{
    /// <summary>Nothing is drawn (air).</summary>
    None,

    /// <summary>A full cube whose faces are culled against neighbours.</summary>
    Cube,

    /// <summary>A liquid cube (water): translucent, its surface a little below the top of the cell.</summary>
    Liquid,

    /// <summary>A bush: a smaller cube.</summary>
    Plant,

    /// <summary>A torch: a stick with a flame.</summary>
    Torch,

    /// <summary>An open door: a thin panel against the side of the doorway.</summary>
    Door,

    /// <summary>A fence: a post with rails to the fences next to it.</summary>
    Fence,

    /// <summary>Undergrowth (S14): two crossed quads through the cell, with cut-out pixels; tall grass, ferns, reeds and flowers.</summary>
    Cross,

    /// <summary>A solid wooden board fixed to a narrow post.</summary>
    Sign,

    /// <summary>A lantern (S15): a small glass box that glows (drawn without shading), and lights the faces near it.</summary>
    Lantern,

    /// <summary>A block drawn as the boxes of its <see cref="BlockShapes"/> shape (K04): the oak stairs, slab, fence, fence gate, door and trapdoor. Each box face is cropped from the block's picture, the faces two boxes share are left out, and a face on the cell's boundary is hidden by what covers it.</summary>
    Shaped,

    /// <summary>A pile of goods (S15): a low box on the floor of the cell, the stall's bread, apples or bottles. The bed and the bedroll (Y03) are piles of their own heights (<see cref="PileHeight"/>).</summary>
    Pile,
}

/// <summary>
/// What the mesher is asked to do besides the blocks: the quality's choices (S14).
/// </summary>
/// <param name="AmbientOcclusion">Whether every cube vertex is darkened by the solid blocks round it (per-vertex ambient occlusion).</param>
/// <param name="PlantKeepPercent">The percent of the undergrowth that is put in the plant mesh (a stable pick by position), 100 for all of it.</param>
/// <param name="Lights">The lanterns of the world (S15): the faces within <see cref="ChunkMesher.GlowRadius"/> blocks of one get a quad in the glow mesh (E02a, <see cref="ChunkMeshes.GlowMesh"/>); <see langword="null"/> for none.</param>
/// <param name="Band">The light band to bake (S15, E02): the sun's multiplier in the vertex colours, Day at full strength, Dusk lower and warmer, Night low and blue (<see cref="LightBands"/>). The glow mesh does not depend on it.</param>
/// <param name="Ground">The ground temperature and humidity at a block (x, y, z) (B22, <see cref="LandColours"/>): the grass and the oak leaves take their colour from them; <see langword="null"/> for the colour map's middle everywhere.</param>
/// <param name="Sky">The surface of the chunk column and the ring round it (B12): a cube face is darkened by how far under the open sky the cell in front of it is (<see cref="SkyDepthLight"/>); <see langword="null"/> for no darkening (the open ground, a bare test).</param>
/// <param name="Data">B17c: whether the light goes into the mesh as data (<see cref="LightData"/>, a second vertex stream the shader combines with the frame's sun and glow; the vertex colour is the material only, and there is no glow mesh and no band) or is baked into the vertex colours as it always was (the default: the effects' path, the fallback, and every test written before B17c). The same function of the same blocks either way.</param>
/// <param name="WaterTint">B22, B17c: whether the water's surface bakes the tint by depth into its colour (a baked mesh only: in a data mesh the shader tints by the depth the vertex carries, under the water shader's setting).</param>
public readonly record struct MeshOptions(bool AmbientOcclusion = true, int PlantKeepPercent = 100, IReadOnlyList<BlockPos>? Lights = null, LightBand Band = LightBand.Day, SkySurface? Sky = null, Func<int, int, int, (int Temperature, int Humidity)>? Ground = null, bool Data = false, bool WaterTint = true)
{
    /// <summary>The default: ambient occlusion on, every plant, no lanterns.</summary>
    public static MeshOptions Full => new(true, 100);
}

/// <summary>
/// The mesher: turns the blocks of one 16 x 16 x 16 chunk into quads. A face of a cube is emitted unless the block next to it is an opaque cube
/// (or the same kind of transparent block: leaves against leaves, water against water); so a single block gives 6 faces, two blocks side by side 10, a
/// block shut in on all sides none, and stone next to water shows its face to the water while the water does not show its face to the stone.
/// Water goes into the translucent mesh, the undergrowth into the plant mesh (which the renderer draws only near the eye), everything else into the
/// opaque one (leaves and bushes included: their pictures have cut-out pixels, which the renderer's alpha test drops). The light is in the vertex
/// colours (S14): each face is shaded by the sun (from the north-west and above: a sunlit face is warm and bright, a face away from it is darker and
/// bluer), and every cube vertex is darkened by its ambient occlusion (0 to 3 solid blocks among the three that touch the corner). The picture a face
/// takes comes from <see cref="BlockAtlasLayout"/>. Triangles run counter-clockwise seen from outside.
/// </summary>
public static class ChunkMesher
{
    private const int Size = VoxelChunk.Size;

    // The border of blocks read round the chunk (the neighbours a vertex's occlusion looks at).
    private const int Edge = Size + 2;

    /// <summary>The faces in a fixed order.</summary>
    private static readonly BlockFace[] Faces = [BlockFace.East, BlockFace.West, BlockFace.Up, BlockFace.Down, BlockFace.South, BlockFace.North];

    /// <summary>The direction towards the sun (a unit vector: north-west and high), the one the face shades and the sky's sun agree on.</summary>
    public static readonly (float X, float Y, float Z) SunDirection = (-0.5f, 0.72f, -0.48f);

    /// <summary>The colour multiplier of a face in full sun: the lit side is warm.</summary>
    public static readonly (float R, float G, float B) SunTint = (1.0f, 0.98f, 0.92f);

    /// <summary>The colour multiplier of a face turned away from the sun: the shaded side is blue (a blue sky fills the shadows).</summary>
    public static readonly (float R, float G, float B) ShadeTint = (0.68f, 0.74f, 0.84f);

    /// <summary>The colour multiplier of a face looking down.</summary>
    public static readonly (float R, float G, float B) BottomTint = (0.52f, 0.60f, 0.76f);

    // How much of the colour a vertex keeps by its ambient-occlusion level: 3 is an open corner (all of it), 0 a corner shut in by two sides.
    private static readonly float[] AoKeep = [0.50f, 0.66f, 0.82f, 1.0f];

    /// <summary>How much of its colour a corner keeps by its occlusion level (B17c: the shader's table too): 3 is an open corner, all of it; 0 a corner shut in by two sides.</summary>
    /// <param name="occlusion">The level, 0 to 3.</param>
    public static float AoKeepOf(int occlusion) => AoKeep[occlusion & 3];

    /// <summary>The unit normal of a block face.</summary>
    /// <param name="face">The face.</param>
    public static (float X, float Y, float Z) NormalOf(BlockFace face)
    {
        var (dx, dy, dz) = face.Normal();
        return (dx, dy, dz);
    }

    // The corners of each face, bottom left, bottom right, top right, top left seen from outside (as AddFace builds them), as offsets in the block.
    private static readonly int[][] FaceCorners =
    [
        [1, 0, 1, 1, 0, 0, 1, 1, 0, 1, 1, 1], // east
        [0, 0, 0, 0, 0, 1, 0, 1, 1, 0, 1, 0], // west
        [0, 1, 1, 1, 1, 1, 1, 1, 0, 0, 1, 0], // up
        [0, 0, 0, 1, 0, 0, 1, 0, 1, 0, 0, 1], // down
        [0, 0, 1, 1, 0, 1, 1, 1, 1, 0, 1, 1], // south
        [1, 0, 0, 0, 0, 0, 0, 1, 0, 1, 1, 0], // north
    ];

    private static readonly int[] FaceOrder = [0, 1, 2, 3, 4, 5]; // index into FaceCorners for Faces

    // Per kind flags, so the hot loops do not go through BlockDefinition.
    private const byte IsCube = 1;
    private const byte IsOpaque = 2;
    private const byte IsLeafKind = 4;
    private const byte IsShaped = 8; // K04: drawn as the boxes of its shape: a neighbour's cover decides whether a cube's face against it is hidden
    private const byte HasState = 16; // K04: the block reads a state byte, so the neighbourhood copies it
    private static readonly byte[] KindFlags = BuildKindFlags();

    private static byte[] BuildKindFlags()
    {
        var flags = new byte[BlockKinds.Capacity];
        foreach (var id in Enum.GetValues<BlockId>())
        {
            byte f = 0;
            if (BlockState.BitsOf(id) > 0)
            {
                f |= HasState;
            }

            if (ShapeOf(id) == BlockShape.Shaped)
            {
                f |= IsShaped;
            }

            if (ShapeOf(id) == BlockShape.Cube)
            {
                f |= IsCube;
                if (!BlockDefinition.Get(id).Transparent)
                {
                    f |= IsOpaque;
                }

                if (BlockDefinition.IsLeaves(id))
                {
                    f |= IsLeafKind;
                }
            }

            flags[(int)id] = f;
        }

        return flags;
    }

    /// <summary>How the renderer draws a block kind.</summary>
    public static BlockShape ShapeOf(BlockId id) => id switch
    {
        BlockId.Air => BlockShape.None,
        BlockId.Water => BlockShape.Liquid,
        BlockId.Bush or BlockId.BerryBush => BlockShape.Plant,
        BlockId.TallGrass or BlockId.Fern or BlockId.Reeds or BlockId.YellowFlower or BlockId.WhiteFlower => BlockShape.Cross,
        BlockId.Torch or BlockId.PostTorch => BlockShape.Torch,
        BlockId.Lantern => BlockShape.Lantern,
        BlockId.Sign or BlockId.SignTiendaA or BlockId.SignTiendaB or BlockId.SignRio or BlockId.SignMontanaA or BlockId.SignMontanaB => BlockShape.Sign,
        BlockId.Loaves or BlockId.Apples or BlockId.Bottles or BlockId.Bed or BlockId.Bedroll or BlockId.BedFoot or BlockId.BedrollFoot => BlockShape.Pile,
        BlockId.Wheat => BlockShape.Cross,
        BlockId.Door => BlockShape.Door,
        BlockId.Fence => BlockShape.Fence,
        BlockId.OakStairs or BlockId.OakSlab or BlockId.OakFence or BlockId.OakFenceGate or BlockId.OakDoor or BlockId.OakTrapdoor => BlockShape.Shaped, // K04: the boxes of BlockShapes (the log is a cube with an axis)
        _ => BlockShape.Cube,
    };

    /// <summary>Whether the block is a cube that hides whatever lies behind it: a full cube that is not transparent (leaves are).</summary>
    public static bool IsOpaqueCube(BlockId id) => (KindFlags[(int)id] & IsOpaque) != 0;

    private static bool IsCubeKind(BlockId id) => (KindFlags[(int)id] & IsCube) != 0;

    /// <summary>
    /// The share of sun a face gets, 0 to 1, in the Day band's light: the dot product of its normal with <see cref="SunDirection"/> over the sun's height, so the top is 1, the
    /// west and north faces (towards the sun) about two thirds, and the east, south and bottom faces 0.
    /// </summary>
    public static float SunShare(BlockFace face) => SunShare(face, LightBand.Day);

    /// <summary>
    /// The share of sun a face gets, 0 to 1, in a band's light (B22): the dot product of its normal with the band's own sun (<see cref="LightBands.SunDirectionOf"/>: the afternoon's by day, the east at dawn, the west at dusk) over the
    /// Day band's sun height, so a high sun lights the tops fully and a low one lights them less (the ground darkens as the sun goes down) while its own side is lit in full.
    /// </summary>
    public static float SunShare(BlockFace face, LightBand band)
    {
        var (dx, dy, dz) = face.Normal();
        return ShareOf(dx, dy, dz, band);
    }

    private static float ShareOf(float nx, float ny, float nz, LightBand band) => ShareAt(nx, ny, nz, LightBands.SunDirectionOf(band));

    /// <summary>The share of sun a surface whose normal is (<paramref name="nx"/>, <paramref name="ny"/>, <paramref name="nz"/>) gets from a sun in the given direction, 0 to 1 (B17c: the shader's share, with the sun a uniform).</summary>
    /// <param name="nx">The normal's east part.</param>
    /// <param name="ny">The normal's up part.</param>
    /// <param name="nz">The normal's south part.</param>
    /// <param name="sun">The unit vector towards the sun.</param>
    public static float ShareAt(float nx, float ny, float nz, (float X, float Y, float Z) sun)
    {
        var dot = (nx * sun.X) + (ny * sun.Y) + (nz * sun.Z);
        return Math.Clamp(dot / SunDirection.Y, 0f, 1f);
    }

    /// <summary>The tint a sun in the given direction gives a surface whose normal is (<paramref name="nx"/>, <paramref name="ny"/>, <paramref name="nz"/>) (B17c: what the shader computes for a face).</summary>
    /// <param name="nx">The normal's east part.</param>
    /// <param name="ny">The normal's up part.</param>
    /// <param name="nz">The normal's south part.</param>
    /// <param name="sun">The unit vector towards the sun.</param>
    public static (float R, float G, float B) SunTintAt(float nx, float ny, float nz, (float X, float Y, float Z) sun) =>
        ny < -0.5f ? BottomTint : Shaded(ShareAt(nx, ny, nz, sun));

    private static (float R, float G, float B) Shaded(float t) =>
        (ShadeTint.R + ((SunTint.R - ShadeTint.R) * t), ShadeTint.G + ((SunTint.G - ShadeTint.G) * t), ShadeTint.B + ((SunTint.B - ShadeTint.B) * t));

    // The tint of each face in each band, made once: [band][index of the face in Faces].
    private static readonly (float R, float G, float B)[][] FaceTints = BuildFaceTints();

    private static (float R, float G, float B)[][] BuildFaceTints()
    {
        var all = new (float R, float G, float B)[LightBands.Count][];
        foreach (var band in Enum.GetValues<LightBand>())
        {
            var row = new (float R, float G, float B)[6];
            for (var f = 0; f < Faces.Length; f++)
            {
                row[f] = Faces[f] == BlockFace.Down ? BottomTint : Shaded(SunShare(Faces[f], band));
            }

            all[(int)band] = row;
        }

        return all;
    }

    private static (float R, float G, float B) FaceTint(BlockFace face, LightBand band = LightBand.Day) => FaceTints[(int)band][Array.IndexOf(Faces, face)];

    /// <summary>The tint the sun gives a surface whose normal is (<paramref name="nx"/>, <paramref name="ny"/>, <paramref name="nz"/>) (a unit vector): the figures and the arm are shaded with the same table as the blocks (S15).</summary>
    public static (float R, float G, float B) SunTintFor(float nx, float ny, float nz) => SunTintFor(nx, ny, nz, LightBand.Day);

    /// <summary>The tint a band's sun gives a surface whose normal is (<paramref name="nx"/>, <paramref name="ny"/>, <paramref name="nz"/>) (B22).</summary>
    public static (float R, float G, float B) SunTintFor(float nx, float ny, float nz, LightBand band) =>
        ny < -0.5f ? BottomTint : Shaded(ShareOf(nx, ny, nz, band));

    /// <summary>The brightness of a face in the vertex colour (the red channel of its tint): 1.0 on top, less on the sides towards the sun, least underneath.</summary>
    public static float FaceShade(BlockFace face) => FaceTint(face).R;

    /// <summary>The brightness of a face in a band's light (B22).</summary>
    public static float FaceShade(BlockFace face, LightBand band) => FaceTint(face, band).R;

    /// <summary>Whether a cube of kind <paramref name="self"/> shows its face towards a neighbour of kind <paramref name="neighbour"/>.</summary>
    public static bool FaceVisible(BlockId self, BlockId neighbour)
    {
        if (neighbour == BlockId.Air)
        {
            return true;
        }

        if (IsOpaqueCube(neighbour))
        {
            return false;
        }

        // Liquid against liquid, leaves against leaves (of any tree): the faces between them would only be seen through the block.
        if (neighbour == self && BlockDefinition.Get(self).Transparent)
        {
            return false;
        }

        return !(BlockDefinition.IsLeaves(self) && BlockDefinition.IsLeaves(neighbour));
    }

    /// <summary>
    /// Whether a cube of kind <paramref name="self"/> shows its <paramref name="face"/> towards a neighbour of kind <paramref name="neighbour"/> in a state (K04): as <see cref="FaceVisible(BlockId, BlockId)"/>, and a face against a shaped block is hidden only
    /// when that block's cover toward it is <see cref="FaceCover.Full"/> (a double slab, the face of a bottom slab that lies on the floor, a closed trapdoor's flat side), never behind a half block's open side.
    /// </summary>
    /// <param name="self">The cube's kind.</param>
    /// <param name="neighbour">The neighbour's kind.</param>
    /// <param name="neighbourState">The neighbour's state byte.</param>
    /// <param name="face">The cube's face that looks at the neighbour.</param>
    public static bool FaceVisible(BlockId self, BlockId neighbour, byte neighbourState, BlockFace face) =>
        FaceVisible(self, neighbour) && !((KindFlags[(int)neighbour] & IsShaped) != 0 && BlockShapes.CoverOf(neighbour, neighbourState, Opposite(face)) == FaceCover.Full);

    private static BlockFace Opposite(BlockFace face) => (BlockFace)((int)face ^ 1); // the faces are numbered in pairs: east and west, up and down, south and north

    // The kinds that are not an opaque cube: a chunk holding one of them is never buried.
    private static readonly UInt128 NotOpaqueCubes = NonOpaqueKindMask();

    /// <summary>
    /// Whether a chunk is fully buried: all of its 4 096 blocks are opaque cubes and every neighbour block across its six faces is an opaque cube too, so
    /// its mesh would have no face at all. The renderer skips it without meshing. (A chunk at the edge of the world is never buried on the sides
    /// where the world ends, because beyond the edge reads as air.)
    /// </summary>
    public static bool IsBuried(IBlockSource blocks, VoxelChunk chunk)
    {
        ArgumentNullException.ThrowIfNull(chunk);
        return IsBuried(blocks, chunk.Coord, chunk.NonAirCount, chunk.KindMask);
    }

    /// <summary>The same test from what a snapshot holds of the chunk (B21): its coordinates, how many blocks are not air and the kinds it holds.</summary>
    /// <param name="blocks">The blocks round the chunk.</param>
    /// <param name="coord">The chunk's coordinates.</param>
    /// <param name="nonAirCount">How many of the chunk's blocks are not air.</param>
    /// <param name="kindMask">The kinds the chunk holds (<see cref="KindBit"/>).</param>
    public static bool IsBuried(IBlockSource blocks, VoxelChunkCoord coord, int nonAirCount, UInt128 kindMask)
    {
        ArgumentNullException.ThrowIfNull(blocks);
        if (nonAirCount != VoxelChunk.Volume || (kindMask & NotOpaqueCubes) != UInt128.Zero)
        {
            return false;
        }

        var x0 = coord.X * VoxelChunk.Size;
        var y0 = coord.Y * VoxelChunk.Size;
        var z0 = coord.Z * VoxelChunk.Size;
        const int N = VoxelChunk.Size;
        for (var a = 0; a < N; a++)
        {
            for (var b = 0; b < N; b++)
            {
                if (!IsOpaqueCube(blocks.Get(x0 - 1, y0 + a, z0 + b)) || !IsOpaqueCube(blocks.Get(x0 + N, y0 + a, z0 + b))
                    || !IsOpaqueCube(blocks.Get(x0 + a, y0 - 1, z0 + b)) || !IsOpaqueCube(blocks.Get(x0 + a, y0 + N, z0 + b))
                    || !IsOpaqueCube(blocks.Get(x0 + a, y0 + b, z0 - 1)) || !IsOpaqueCube(blocks.Get(x0 + a, y0 + b, z0 + N)))
                {
                    return false;
                }
            }
        }

        return true;
    }

    private static UInt128 NonOpaqueKindMask()
    {
        UInt128 mask = 0;
        foreach (var kind in Enum.GetValues<BlockId>())
        {
            if (!IsOpaqueCube(kind))
            {
                mask |= KindBit(kind);
            }
        }

        return mask;
    }

    /// <summary>The bit of a block kind in a kinds mask (one bit per <see cref="BlockId"/> value; every kind is below 128).</summary>
    public static UInt128 KindBit(BlockId id) => BlockKinds.Bit(id);

    /// <summary>Whether a block kind is drawn grey: its bit is set in the grey mask (the greyscale A/B, see <see cref="GreyscaleWorld"/>).</summary>
    public static bool IsGrey(BlockId id, UInt128 greyKinds) => (greyKinds & KindBit(id)) != UInt128.Zero;

    // The blocks of the chunk and one layer round it, read once: the hot loops index this array instead of asking the source for each neighbour.
    private sealed class Neighbourhood : IBlockSource
    {
        private readonly BlockId[] _blocks = new BlockId[Edge * Edge * Edge];
        private readonly byte[] _levels = new byte[Edge * Edge * Edge]; // the encoded water level of the water cells (0, a source, elsewhere)
        private readonly byte[]? _states; // K04: the state of the cells whose block reads one (log, stairs, slab, gate, door, trapdoor), null while the source holds none

        public Neighbourhood(IBlockSource source, int x0, int y0, int z0)
        {
            var hasStates = source.HasStates;
            if (hasStates)
            {
                _states = new byte[Edge * Edge * Edge];
            }

            var i = 0;
            for (var y = -1; y <= Size; y++)
            {
                for (var z = -1; z <= Size; z++)
                {
                    for (var x = -1; x <= Size; x++)
                    {
                        var id = source.Get(x0 + x, y0 + y, z0 + z);
                        _blocks[i] = id;
                        if (id == BlockId.Water)
                        {
                            _levels[i] = source.GetWater(x0 + x, y0 + y, z0 + z).Encoded;
                        }
                        else if (hasStates && (KindFlags[(int)id] & HasState) != 0)
                        {
                            _states![i] = source.GetState(x0 + x, y0 + y, z0 + z);
                        }

                        i++;
                    }
                }
            }
        }

        // The block at a position relative to the chunk's corner, from -1 to 16 on every axis.
        public BlockId Get(int x, int y, int z) => _blocks[((((y + 1) * Edge) + (z + 1)) * Edge) + x + 1];

        // The state byte of the cell at a position relative to the chunk's corner (0 while the source holds none and for a block that reads none).
        public byte State(int x, int y, int z) => _states is null ? (byte)0 : _states[((((y + 1) * Edge) + (z + 1)) * Edge) + x + 1];

        // The level of the water cell at a position relative to the chunk's corner.
        public WaterLevel Level(int x, int y, int z) => WaterLevel.FromEncoded(_levels[((((y + 1) * Edge) + (z + 1)) * Edge) + x + 1]);
    }

    /// <summary>
    /// Meshes the chunk at chunk coordinates (<paramref name="chunkX"/>, <paramref name="chunkY"/>, <paramref name="chunkZ"/>). The blocks whose kind
    /// is in <paramref name="greyKinds"/> take their pictures from the grey copies of the atlas; with the default 0 every block is drawn in colour.
    /// The result says which kinds the chunk holds (<see cref="ChunkMeshes.Kinds"/>).
    /// </summary>
    public static ChunkMeshes Build(IBlockSource blocks, int chunkX, int chunkY, int chunkZ, UInt128 greyKinds = default, MeshOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(blocks);
        var settings = options ?? MeshOptions.Full;
        var opaque = new MeshBuffer();
        var alpha = new MeshBuffer();
        var plants = new MeshBuffer();
        var glowMesh = new MeshBuffer(); // the lanterns' light on the faces they reach (E02a): the cube faces again, drawn additively, whatever the band
        var lit = new MeshBuffer(); // the pieces that are their own light (a lantern's glass, a torch's flame): drawn with no light tint, so the day cycle never dims them (E02)
        var kinds = default(BlockKinds.Accumulator);
        var x0 = chunkX * Size;
        var y0 = chunkY * Size;
        var z0 = chunkZ * Size;
        var near = new Neighbourhood(blocks, x0, y0, z0);
        NearReader? shapeReader = null; // made when the first shaped block is met: the fence's arms read their neighbours through it
        var land = new ColumnTints(LandColours.Default, settings.Ground, x0, z0);
        var glow = Glow.For(settings, blocks, x0, y0, z0);
        var sky = settings.Sky is { } surface && surface.Highest >= y0 - 1 ? surface : null; // a chunk wholly above the ground's surface (one block of margin for the faces on its floor) has nothing to darken
        var data = settings.Data;
        var bakedSun = data ? (R: 1f, G: 1f, B: 1f) : LightBands.BakedSun(settings.Band); // the sun's multiplier of the band, in every colour that takes the sun's light (E02); a data mesh has the sun in the shader, and its colours are the materials
        var sunTint = ((byte)Math.Round(255f * bakedSun.R), (byte)Math.Round(255f * bakedSun.G), (byte)Math.Round(255f * bakedSun.B), (byte)255);
        var props = new PropFaces(opaque, glowMesh, glow, bakedSun, settings.Band, data);
        if (data)
        {
            lit.FixedLight = LightData.Open(LightFace.Fixed); // the self-lit pieces keep their finished colours: no hour dims them
        }

        for (var ly = 0; ly < Size; ly++)
        {
            for (var lz = 0; lz < Size; lz++)
            {
                for (var lx = 0; lx < Size; lx++)
                {
                    var id = near.Get(lx, ly, lz);
                    if (id == BlockId.Air)
                    {
                        continue;
                    }

                    kinds.Add(id);
                    var x = x0 + lx;
                    var y = y0 + ly;
                    var z = z0 + lz;
                    var grey = IsGrey(id, greyKinds);
                    switch (ShapeOf(id))
                    {
                        case BlockShape.Cube:
                            AddCube(opaque, glowMesh, near, id, lx, ly, lz, x, y, z, grey, settings.AmbientOcclusion, glow, bakedSun, sky, settings.Band, land, data);
                            break;
                        case BlockShape.Liquid:
                            AddLiquid(alpha, near, blocks, id, lx, ly, lz, x, y, z, grey, bakedSun, settings.Band, data, settings.WaterTint);
                            break;
                        case BlockShape.Cross:
                            AddCross(plants, id, x, y, z, grey, settings.PlantKeepPercent, bakedSun, land, data);
                            break;
                        case BlockShape.Plant:
                            AddAllFaces(opaque, x, y, z, new Box(x + 0.125f, y, z + 0.125f, x + 0.875f, y + 0.75f, z + 0.875f), id, null, grey, sunTint, false, settings.Band, data);
                            break;
                        case BlockShape.Torch:
                            AddAllFaces(opaque, x, y, z, new Box(x + 0.4375f, y, z + 0.4375f, x + 0.5625f, y + 0.625f, z + 0.5625f), BlockId.Torch, BlockCell.TorchStick, grey, sunTint, false, settings.Band, data);
                            AddAllFaces(lit, x, y, z, new Box(x + 0.375f, y + 0.625f, z + 0.375f, x + 0.625f, y + 0.8125f, z + 0.625f), BlockId.Torch, BlockCell.TorchFlame, grey, White);
                            break;
                        case BlockShape.Sign:
                            AddSign(props, near, id, lx, ly, lz, x, y, z, grey);
                            break;
                        case BlockShape.Lantern:
                            AddAllFaces(lit, x, y, z, LanternBox(near, lx, ly, lz, x, y, z), id, BlockCell.Lantern, grey, White, true);
                            break;
                        case BlockShape.Pile when id is BlockId.Bed or BlockId.BedFoot or BlockId.Bedroll or BlockId.BedrollFoot:
                            AddBed(opaque, near, id, lx, ly, lz, x, y, z, grey, sunTint, settings.Band, data);
                            break;
                        case BlockShape.Pile:
                            props.Box((x, y, z), new Box(x + 0.1f, y, z + 0.1f, x + 0.9f, y + PileHeight(id), z + 0.9f), id, null, grey);
                            break;
                        case BlockShape.Door:
                            AddDoor(props, near, lx, ly, lz, x, y, z, grey);
                            break;
                        case BlockShape.Fence:
                            AddFence(props, near, lx, ly, lz, x, y, z, grey);
                            break;
                        case BlockShape.Shaped:
                            AddShaped(opaque, glowMesh, near, shapeReader ??= new NearReader(near, x0, y0, z0), id, lx, ly, lz, x, y, z, grey, glow, bakedSun, sky, settings.Band, data);
                            break;
                        default:
                            break;
                    }
                }
            }
        }

        return new ChunkMeshes(opaque, alpha, kinds.Mask, plants, lit, glowMesh);
    }

    /// <summary>Appends one face of a box to a mesh, optionally moved and turned about the vertical axis (for the figures).</summary>
    /// <param name="buffer">The mesh to append to.</param>
    /// <param name="face">The face of the box.</param>
    /// <param name="box">The box in the frame of the block or figure.</param>
    /// <param name="origin">The block corner the texture coordinates are measured from (the box lies inside the block at this corner).</param>
    /// <param name="cell">The picture on the face.</param>
    /// <param name="tint">The colour multiplier before the face shade (white for a block).</param>
    /// <param name="turn">The turn and move applied to every vertex.</param>
    /// <param name="grey">Whether the picture is the cell's grey copy (a block drawn grey; figures and overlays are never grey).</param>
    /// <param name="unshaded">Whether the face takes no sun shading (the falling water shows its foam in full light).</param>
    /// <param name="data">B17c: the colour is the material only (the tint as given) and the face's shade goes in the light word (<see cref="LightData"/>) for the shader to apply; false bakes the shade into the colour as before.</param>
    public static void AddFace(MeshBuffer buffer, BlockFace face, in Box box, (float X, float Y, float Z) origin, BlockCell cell, (byte R, byte G, byte B, byte A) tint, Turn turn, bool grey = false, bool unshaded = false, LightBand band = LightBand.Day, bool data = false)
    {
        ArgumentNullException.ThrowIfNull(buffer);
        var (u0, v0, u1, v1) = BlockAtlasLayout.Uv(cell, grey);
        var (_, nz) = turn.Rotate(face.Normal().Dx, face.Normal().Dz);
        var faceTint = FaceTint(face, band);
        var spread = face is BlockFace.Up or BlockFace.Down ? 0f : nz * nz; // the figures turn, so a side's shade follows its direction after the turn
        float sr, sg, sb;
        if (unshaded)
        {
            sr = sg = sb = 1f;
        }
        else if (turn.IsIdentity)
        {
            (sr, sg, sb) = faceTint;
        }
        else
        {
            var shade = face switch
            {
                BlockFace.Up => 1.0f,
                BlockFace.Down => 0.55f,
                _ => 0.68f + (0.14f * spread),
            };
            sr = sg = sb = shade;
        }

        uint colour;
        uint word = 0;
        if (data)
        {
            colour = MeshVertex.Pack(tint.R, tint.G, tint.B, tint.A);
            word = unshaded ? LightData.Open(LightFace.Flat, 255)
                : turn.IsIdentity ? LightData.Open(LightData.CodeOf(face))
                : LightData.Open(LightFace.Flat, LightData.FromShare(sr)); // a turned piece (a bed) is shaded by its own grey, as it always was
        }
        else
        {
            colour = MeshVertex.Pack((byte)(tint.R * sr), (byte)(tint.G * sg), (byte)(tint.B * sb), tint.A);
        }

        void Quad(in MeshVertex a, in MeshVertex b, in MeshVertex c, in MeshVertex d)
        {
            if (data)
            {
                buffer.AddQuad(a, b, c, d, word, word, word, word);
            }
            else
            {
                buffer.AddQuad(a, b, c, d);
            }
        }

        QuadOf(face, box, origin, u0, v0, u1, v1, colour, turn, out var qa, out var qb, out var qc, out var qd);
        Quad(qa, qb, qc, qd);
    }

    // The four corners of one face of a box, bottom left, bottom right, top right, top left seen from outside, with the picture (u0, v0 to u1, v1 of the atlas) cropped to the face's extent in the block at `origin`: a face
    // that covers half of the block's width shows half of the picture, not the whole picture squeezed (K04). Swapped u (or v) values mirror the picture.
    private static void QuadOf(BlockFace face, in Box box, (float X, float Y, float Z) origin, float u0, float v0, float u1, float v1, uint colour, Turn turn, out MeshVertex a, out MeshVertex b, out MeshVertex c, out MeshVertex d)
    {
        var (ox, oy, oz) = origin;
        MeshVertex V(float x, float y, float z, float fr, float fu)
        {
            var (rx, rz) = turn.Rotate(x, z);
            return new MeshVertex(rx + turn.X, y + turn.Y, rz + turn.Z, colour, u0 + ((u1 - u0) * Math.Clamp(fr, 0f, 1f)), v1 - ((v1 - v0) * Math.Clamp(fu, 0f, 1f)));
        }

        float fx0 = box.X0 - ox, fx1 = box.X1 - ox, fy0 = box.Y0 - oy, fy1 = box.Y1 - oy, fz0 = box.Z0 - oz, fz1 = box.Z1 - oz;
        switch (face)
        {
            case BlockFace.South:
                (a, b, c, d) = (V(box.X0, box.Y0, box.Z1, fx0, fy0), V(box.X1, box.Y0, box.Z1, fx1, fy0), V(box.X1, box.Y1, box.Z1, fx1, fy1), V(box.X0, box.Y1, box.Z1, fx0, fy1));
                break;
            case BlockFace.North:
                (a, b, c, d) = (V(box.X1, box.Y0, box.Z0, 1 - fx1, fy0), V(box.X0, box.Y0, box.Z0, 1 - fx0, fy0), V(box.X0, box.Y1, box.Z0, 1 - fx0, fy1), V(box.X1, box.Y1, box.Z0, 1 - fx1, fy1));
                break;
            case BlockFace.East:
                (a, b, c, d) = (V(box.X1, box.Y0, box.Z1, 1 - fz1, fy0), V(box.X1, box.Y0, box.Z0, 1 - fz0, fy0), V(box.X1, box.Y1, box.Z0, 1 - fz0, fy1), V(box.X1, box.Y1, box.Z1, 1 - fz1, fy1));
                break;
            case BlockFace.West:
                (a, b, c, d) = (V(box.X0, box.Y0, box.Z0, fz0, fy0), V(box.X0, box.Y0, box.Z1, fz1, fy0), V(box.X0, box.Y1, box.Z1, fz1, fy1), V(box.X0, box.Y1, box.Z0, fz0, fy1));
                break;
            case BlockFace.Up:
                (a, b, c, d) = (V(box.X0, box.Y1, box.Z1, fx0, 1 - fz1), V(box.X1, box.Y1, box.Z1, fx1, 1 - fz1), V(box.X1, box.Y1, box.Z0, fx1, 1 - fz0), V(box.X0, box.Y1, box.Z0, fx0, 1 - fz0));
                break;
            default:
                (a, b, c, d) = (V(box.X0, box.Y0, box.Z0, fx0, fz0), V(box.X1, box.Y0, box.Z0, fx1, fz0), V(box.X1, box.Y0, box.Z1, fx1, fz1), V(box.X0, box.Y0, box.Z1, fx0, fz1));
                break;
        }
    }

    // The colour of a cube vertex: the face's shade, the rock's tint, the ambient occlusion, the share of the sky's light that reaches it (B12) and the band's sun multiplier. The lanterns' glow is not in it (E02a): it is its own mesh.
    private static uint Light(BlockFace face, int ao, (float R, float G, float B) baseTint, (float R, float G, float B) sun, float skyShare, LightBand band)
    {
        var (r, g, b) = FaceTint(face, band);
        var keep = AoKeep[ao] * skyShare;
        return MeshVertex.Pack(
            (byte)Math.Min(255f, 255f * (r * keep * baseTint.R * sun.R)),
            (byte)Math.Min(255f, 255f * (g * keep * baseTint.G * sun.G)),
            (byte)Math.Min(255f, 255f * (b * keep * baseTint.B * sun.B)));
    }

    /// <summary>How far a lantern's light reaches, in blocks.</summary>
    public const float GlowRadius = 9f;

    /// <summary>What the sun's light is multiplied by at dusk (S15, deepened in B22): lower and a deep amber, so the ground reddens as the sky does.</summary>
    public static readonly (float R, float G, float B) DuskLight = (0.88f, 0.56f, 0.46f);

    /// <summary>What the sun's light is multiplied by at night (E02): low and blue, the light of a clear night sky (dark, but the ground and the figures can be seen).</summary>
    public static readonly (float R, float G, float B) NightLight = (0.28f, 0.36f, 0.58f);

    /// <summary>The colour a lantern adds to a face it lights, at full strength (a warm amber).</summary>
    public static readonly (float R, float G, float B) GlowColour = (0.95f, 0.55f, 0.20f);

    // The lanterns near one chunk, ready to light its vertices (S15). The light falls off with the square of the distance and is strongest on faces
    // that look at the lantern. The strength of the moment is not here (E02a): the renderer draws the glow mesh with it, so a mesh never depends on the hour.
    // Nothing here reads a clock or a random number: the same blocks give the same colours.
    private sealed class Glow
    {
        private readonly (float X, float Y, float Z, bool Torch)[] _lights;

        private Glow((float X, float Y, float Z, bool Torch)[] lights) => _lights = lights;

        public bool IsEmpty => _lights.Length == 0;

        public static Glow For(MeshOptions options, IBlockSource blocks, int x0, int y0, int z0)
        {
            if (options.Lights is not { Count: > 0 } all)
            {
                return new Glow([]);
            }

            List<(float X, float Y, float Z, bool Torch)>? near = null;
            foreach (var light in all)
            {
                if (light.X + 0.5f >= x0 - GlowRadius && light.X + 0.5f <= x0 + Size + GlowRadius
                    && light.Y + 0.5f >= y0 - GlowRadius && light.Y + 0.5f <= y0 + Size + GlowRadius
                    && light.Z + 0.5f >= z0 - GlowRadius && light.Z + 0.5f <= z0 + Size + GlowRadius)
                {
                    (near ??= []).Add((light.X + 0.5f, light.Y + 0.5f, light.Z + 0.5f, blocks.Get(light.X, light.Y, light.Z) == BlockId.Torch));
                }
            }

            return new Glow(near?.ToArray() ?? []);
        }

        // How much the lanterns light a corner of a face, from 0 (none in reach) to 1 (at full strength: the renderer scales it by the moment's strength).
        public float At(float vx, float vy, float vz, BlockFace face)
        {
            if (_lights.Length == 0)
            {
                return 0f;
            }

            var (nx, ny, nz) = face.Normal();
            var sum = 0f;
            foreach (var (lx, ly, lz, torch) in _lights)
            {
                float dx = lx - vx, dy = ly - vy, dz = lz - vz;
                var d2 = (dx * dx) + (dy * dy) + (dz * dz);
                if (d2 >= GlowRadius * GlowRadius)
                {
                    continue;
                }

                var d = MathF.Sqrt(d2);
                var fall = 1f - (d / GlowRadius);
                var facing = d < 0.01f ? 1f : Math.Clamp(((nx * dx) + (ny * dy) + (nz * dz)) / d, 0f, 1f);
                // A torch is a small light in a dark place and is meant to warm the floor and the walls out to six or eight blocks (B12): a gentler fall (the power 1.5, not the square) and a stronger
                // pull, with more of it on faces turned away. The lantern's and the lava's light is as it was.
                sum += torch
                    ? 2.6f * fall * MathF.Sqrt(fall) * (0.45f + (0.55f * facing))
                    : 1.6f * fall * fall * (0.3f + (0.7f * facing));
            }

            return Math.Min(sum, 1f);
        }
    }

    private static readonly (float R, float G, float B) NoTint = (1f, 1f, 1f);

    /// <summary>
    /// The tint of a rock block by its height (S14): the lower crags are warm and earthy, the middle ones neutral grey and the high ones cool and bright, so a
    /// mountain face has bands of colour, as in the brief's reference, and the same stone texture serves them all. Everything but stone is untinted.
    /// </summary>
    public static (float R, float G, float B) RockTint(BlockId id, int y)
    {
        if (id != BlockId.Stone)
        {
            return NoTint;
        }

        var t = Math.Clamp((y - 56) / 56f, 0f, 1f); // 0 at the foothills, 1 on the peaks
        return t < 0.5f
            ? (1.0f - (t * 0.1f), 0.90f + (t * 0.16f), 0.80f + (t * 0.34f)) // warm, towards neutral
            : (0.95f - ((t - 0.5f) * 0.06f), 0.98f, 0.97f + ((t - 0.5f) * 0.06f)); // neutral, towards cool
    }

    // Whether the block at the (relative) position shuts light out: any cube (leaves too, so a forest floor is dim under the crowns).
    private static int Occludes(Neighbourhood near, int x, int y, int z) => IsCubeKind(near.Get(x, y, z)) ? 1 : 0;

    // The share of the sky's light at a face's corner (B12): the mean over the open cells of the layer in front of the face that meet at the corner (the face's own front cell always counts, and a face whose front cell is open to the sky keeps the whole sun), so the dark comes on
    // smoothly across a face and a solid cell beside the corner (the foot of a bank, a wall) does not darken the open ground at its foot.
    private static float CornerSky(SkySurface sky, Neighbourhood near, int x0, int y0, int z0, int lx, int ly, int lz, int dx, int dy, int dz, int[] corners, int k)
    {
        int cx = corners[k * 3] == 1 ? 1 : -1, cy = corners[(k * 3) + 1] == 1 ? 1 : -1, cz = corners[(k * 3) + 2] == 1 ? 1 : -1;
        int fx = lx + dx, fy = ly + dy, fz = lz + dz;
        int t1x = 0, t1y = 0, t1z = 0, t2x = 0, t2y = 0, t2z = 0;
        if (dx != 0)
        {
            t1y = cy;
            t2z = cz;
        }
        else if (dy != 0)
        {
            t1x = cx;
            t2z = cz;
        }
        else
        {
            t1x = cx;
            t2y = cy;
        }

        var sum = sky.FactorAt(x0 + fx, y0 + fy, z0 + fz);
        if (sum >= 1f)
        {
            return 1f; // the cell in front of the face is open to the sky: the face is in the open, whatever the cells round the corner are
        }

        var count = 1;
        for (var c = 1; c < 4; c++)
        {
            int ox = fx + ((c & 1) * t1x) + ((c >> 1) * t2x), oy = fy + ((c & 1) * t1y) + ((c >> 1) * t2y), oz = fz + ((c & 1) * t1z) + ((c >> 1) * t2z);
            if (!IsCubeKind(near.Get(ox, oy, oz)))
            {
                sum += sky.FactorAt(x0 + ox, y0 + oy, z0 + oz);
                count++;
            }
        }

        return sum / count;
    }

    // The light word of a cube corner (B17c): the sky light (B12's share), the block light (the glow's reach at the corner), the occlusion and the face.
    private static uint CornerWord(Glow glow, in MeshVertex v, BlockFace face, float skyShare, int occlusion) =>
        LightData.Pack(LightData.FromShare(skyShare), glow.IsEmpty ? (byte)0 : LightData.FromShare(glow.At(v.X, v.Y, v.Z, face)), occlusion, LightData.CodeOf(face));

    // The material of a corner in a data mesh (B17c): the rock's or the biome's tint as the vertex colour, with no light in it (the shader multiplies it by the face's shade, the occlusion, the sky light and the sun's colour).
    private static uint Material((float R, float G, float B) tint) =>
        MeshVertex.Pack((byte)Math.Clamp((int)MathF.Round(255f * tint.R), 0, 255), (byte)Math.Clamp((int)MathF.Round(255f * tint.G), 0, 255), (byte)Math.Clamp((int)MathF.Round(255f * tint.B), 0, 255));

    // The picture of one face of an oak log lying along an axis (K04): the cut end on the two faces the axis runs through, the bark on the other four, turned a quarter when the log is not upright so the grain follows the axis.
    private static (BlockCell Cell, bool Turn) LogCell(BlockFace face, LogAxis axis)
    {
        var onAxis = axis switch
        {
            LogAxis.X => face is BlockFace.East or BlockFace.West,
            LogAxis.Y => face is BlockFace.Up or BlockFace.Down,
            _ => face is BlockFace.South or BlockFace.North,
        };
        if (onAxis)
        {
            return (BlockCell.TrunkEnd, false);
        }

        // The bark's grain runs up the picture. On the four faces round an upright log that is up the block; round an X or Z log it must run along the axis: the up and down faces of a Z log already do (their picture's up is north), the others turn.
        var turn = axis switch
        {
            LogAxis.X => true,
            LogAxis.Z => face is BlockFace.East or BlockFace.West,
            _ => false,
        };
        return (BlockCell.TrunkSide, turn);
    }

    private static void AddCube(MeshBuffer buffer, MeshBuffer glowBuffer, Neighbourhood near, BlockId id, int lx, int ly, int lz, int x, int y, int z, bool grey, bool occlusion, Glow glow, (float R, float G, float B) sun, SkySurface? sky, LightBand band, ColumnTints land, bool data)
    {
        Span<int> ao = stackalloc int[4];
        Span<float> share = stackalloc float[4];
        var selfLit = BlockDefinition.IsLight(id); // lava is its own light: the dark does not take it
        var rock = RockTint(id, y);
        var plantTint = id == BlockId.Grass ? land.Grass(x, y, z) : id == BlockId.Leaves ? land.Leaves(x, y, z) : NoTint; // the biome's colour of grass and oak leaves (B22)
        for (var f = 0; f < Faces.Length; f++)
        {
            var face = Faces[f];
            var baseTint = id == BlockId.Leaves ? plantTint
                : id != BlockId.Grass ? rock
                : face == BlockFace.Up ? plantTint
                : face == BlockFace.Down ? NoTint
                : LandColours.Partly(plantTint, LandColours.SideShare);
            var (dx, dy, dz) = face.Normal();
            var beside = near.Get(lx + dx, ly + dy, lz + dz);
            if (!FaceVisible(id, beside)
                || ((KindFlags[(int)beside] & IsShaped) != 0 && BlockShapes.CoverOf(beside, near.State(lx + dx, ly + dy, lz + dz), Opposite(face)) == FaceCover.Full))
            {
                continue; // hidden by an opaque cube, or by a shaped block whose cover toward this face is full (K04)
            }

            var cell = BlockAtlasLayout.CellFor(id, face);
            var turnTexture = false;
            if (id == BlockId.OakLog)
            {
                (cell, turnTexture) = LogCell(face, BlockState.Log.Axis(near.State(lx, ly, lz)));
            }

            var (u0, v0, u1, v1) = BlockAtlasLayout.Uv(cell, grey);
            var corners = FaceCorners[FaceOrder[f]];
            for (var k = 0; k < 4; k++)
            {
                share[k] = sky is null || selfLit ? 1f : CornerSky(sky, near, x - lx, y - ly, z - lz, lx, ly, lz, dx, dy, dz, corners, k);
                if (!occlusion)
                {
                    ao[k] = 3;
                    continue;
                }

                // The two blocks beside the face's corner and the one diagonal to it, on the layer in front of the face.
                int cx = corners[(k * 3)] == 1 ? 1 : -1, cy = corners[(k * 3) + 1] == 1 ? 1 : -1, cz = corners[(k * 3) + 2] == 1 ? 1 : -1;
                int ax = dx == 0 ? cx : 0, ay = dy == 0 ? cy : 0, az = dz == 0 ? cz : 0; // the sides of the corner, on the axes that are not the normal
                int s1, s2, c;
                if (dx != 0)
                {
                    s1 = Occludes(near, lx + dx, ly + ay, lz);
                    s2 = Occludes(near, lx + dx, ly, lz + az);
                    c = Occludes(near, lx + dx, ly + ay, lz + az);
                }
                else if (dy != 0)
                {
                    s1 = Occludes(near, lx + ax, ly + dy, lz);
                    s2 = Occludes(near, lx, ly + dy, lz + az);
                    c = Occludes(near, lx + ax, ly + dy, lz + az);
                }
                else
                {
                    s1 = Occludes(near, lx + ax, ly, lz + dz);
                    s2 = Occludes(near, lx, ly + ay, lz + dz);
                    c = Occludes(near, lx + ax, ly + ay, lz + dz);
                }

                ao[k] = s1 == 1 && s2 == 1 ? 0 : 3 - (s1 + s2 + c);
            }

            var material = data ? Material(baseTint) : 0u;
            var bl = new MeshVertex(x + corners[0], y + corners[1], z + corners[2], data ? material : Light(face, ao[0], baseTint, sun, share[0], band), u0, v1);
            var br = new MeshVertex(x + corners[3], y + corners[4], z + corners[5], data ? material : Light(face, ao[1], baseTint, sun, share[1], band), u1, v1);
            var tr = new MeshVertex(x + corners[6], y + corners[7], z + corners[8], data ? material : Light(face, ao[2], baseTint, sun, share[2], band), u1, v0);
            var tl = new MeshVertex(x + corners[9], y + corners[10], z + corners[11], data ? material : Light(face, ao[3], baseTint, sun, share[3], band), u0, v0);
            if (turnTexture)
            {
                // A quarter turn of the picture (a log lying on its side): each corner takes the next one's texture coordinates, so the bark's grain runs along the log.
                (bl, br, tr, tl) = (bl with { U = u0, V = v0 }, br with { U = u0, V = v1 }, tr with { U = u1, V = v1 }, tl with { U = u1, V = v0 });
            }

            var flip = ao[0] + ao[2] > ao[1] + ao[3];
            if (data)
            {
                // Light as data (B17c): the corner's sky light (B12's darkening by depth), block light (the lanterns', torches' and lava's reach) and occlusion, and the face. B23 will fill the two channels with propagated light.
                var wbl = CornerWord(glow, bl, face, share[0], ao[0]);
                var wbr = CornerWord(glow, br, face, share[1], ao[1]);
                var wtr = CornerWord(glow, tr, face, share[2], ao[2]);
                var wtl = CornerWord(glow, tl, face, share[3], ao[3]);
                if (flip)
                {
                    buffer.AddQuad(br, tr, tl, bl, wbr, wtr, wtl, wbl); // the other diagonal, so the shade does not break along the darker corners
                }
                else
                {
                    buffer.AddQuad(bl, br, tr, tl, wbl, wbr, wtr, wtl);
                }

                continue;
            }

            if (flip)
            {
                buffer.AddQuad(br, tr, tl, bl); // the other diagonal, so the shade does not break along the darker corners
            }
            else
            {
                buffer.AddQuad(bl, br, tr, tl);
            }

            if (!glow.IsEmpty)
            {
                AddGlowQuad(glowBuffer, glow, face, flip, bl, br, tr, tl);
            }
        }
    }

    // Solid scenery uses the same corner lights as shaped building pieces, both in the shader and the fallback.
    private readonly struct PropFaces(MeshBuffer buffer, MeshBuffer glowBuffer, Glow glow, (float R, float G, float B) sun, LightBand band, bool data)
    {
        public void Box((int X, int Y, int Z) origin, in Box box, BlockId id, BlockCell? cell, bool grey)
        {
            foreach (var face in Faces)
            {
                Face(face, box, origin, cell ?? BlockAtlasLayout.CellFor(id, face), grey);
            }
        }

        public void Face(BlockFace face, in Box box, (int X, int Y, int Z) origin, BlockCell cell, bool grey)
        {
            var (u0, v0, u1, v1) = BlockAtlasLayout.Uv(cell, grey);
            var colour = data ? Material(NoTint) : Light(face, 3, NoTint, sun, 1f, band);
            QuadOf(face, box, origin, u0, v0, u1, v1, colour, Turn.None, out var bl, out var br, out var tr, out var tl);
            AddLitQuad(buffer, glowBuffer, glow, face, 1f, data, bl, br, tr, tl);
        }
    }

    private static void AddLitQuad(MeshBuffer buffer, MeshBuffer glowBuffer, Glow glow, BlockFace face, float share, bool data, in MeshVertex bl, in MeshVertex br, in MeshVertex tr, in MeshVertex tl)
    {
        if (data)
        {
            buffer.AddQuad(bl, br, tr, tl, CornerWord(glow, bl, face, share, 3), CornerWord(glow, br, face, share, 3), CornerWord(glow, tr, face, share, 3), CornerWord(glow, tl, face, share, 3));
            return;
        }

        buffer.AddQuad(bl, br, tr, tl);
        if (!glow.IsEmpty)
        {
            AddGlowQuad(glowBuffer, glow, face, false, bl, br, tr, tl);
        }
    }

    // The glow of a face: the very quad of the base mesh (the same four positions in the same order, so it covers the same pixels at the same depth and the glow pass cannot
    // fight with the face) with the glow at each corner as its colour and the same picture. Nothing is added for a face no lantern reaches.
    private static void AddGlowQuad(MeshBuffer glowBuffer, Glow glow, BlockFace face, bool flip, in MeshVertex bl, in MeshVertex br, in MeshVertex tr, in MeshVertex tl)
    {
        var gbl = bl with { Color = LanternGlow.VertexColour(glow.At(bl.X, bl.Y, bl.Z, face)) };
        var gbr = br with { Color = LanternGlow.VertexColour(glow.At(br.X, br.Y, br.Z, face)) };
        var gtr = tr with { Color = LanternGlow.VertexColour(glow.At(tr.X, tr.Y, tr.Z, face)) };
        var gtl = tl with { Color = LanternGlow.VertexColour(glow.At(tl.X, tl.Y, tl.Z, face)) };
        if (gbl.Color == LanternGlow.None && gbr.Color == LanternGlow.None && gtr.Color == LanternGlow.None && gtl.Color == LanternGlow.None)
        {
            return;
        }

        if (flip)
        {
            glowBuffer.AddQuad(gbr, gtr, gtl, gbl);
        }
        else
        {
            glowBuffer.AddQuad(gbl, gbr, gtr, gtl);
        }
    }

    // The blocks of water from a cell down to its bed (up to WaterDepthTint.CountDepth), counting the cell itself, for the tint of the surface by depth (B22).
    private static int ColumnDepth(Neighbourhood near, IBlockSource source, int lx, int ly, int lz, int x, int y, int z)
    {
        var depth = 1;
        for (var d = 1; d < WaterDepthTint.CountDepth; d++)
        {
            var below = ly - d >= -1 ? near.Get(lx, ly - d, lz) : source.Get(x, y - d, z);
            if (below != BlockId.Water)
            {
                break;
            }

            depth++;
        }

        return depth;
    }

    // The depth of the water under a block of water, counting the block itself (1 to 4: a bed one block down is 1).
    private static int WaterDepth(Neighbourhood near, IBlockSource source, int lx, int ly, int lz, int x, int y, int z)
    {
        var depth = 1;
        for (var d = 1; d < 4; d++)
        {
            var below = ly - d >= -1 ? near.Get(lx, ly - d, lz) : source.Get(x, y - d, z);
            if (below != BlockId.Water)
            {
                break;
            }

            depth++;
        }

        return depth;
    }

    private static void AddLiquid(MeshBuffer buffer, Neighbourhood near, IBlockSource source, BlockId id, int lx, int ly, int lz, int x, int y, int z, bool grey, (float R, float G, float B) sun, LightBand band, bool data, bool tinted)
    {
        var aboveIsWater = near.Get(lx, ly + 1, lz) == BlockId.Water;
        var level = near.Level(lx, ly, lz);
        var depth = WaterDepth(near, source, lx, ly, lz, x, y, z);
        var deep = depth > 1;
        Span<float> heights = stackalloc float[4]; // the surface at the four corners, in the order of the up face's corners
        var haveHeights = false;
        foreach (var face in Faces)
        {
            var (dx, dy, dz) = face.Normal();
            var neighbour = near.Get(lx + dx, ly + dy, lz + dz);
            if (neighbour == BlockId.Water || IsOpaqueCube(neighbour))
            {
                continue;
            }

            if (!haveHeights)
            {
                SurfaceHeights(near, lx, ly, lz, heights);
                haveHeights = true;
            }

            if (face == BlockFace.Up)
            {
                var flow = source.FlowAt(x, y, z);
                AddWaterSurface(buffer, near, source, lx, ly, lz, x, y, z, heights, depth, flow, grey, sun, data, tinted);
                continue;
            }

            if (face == BlockFace.Down)
            {
                AddWaterBottom(buffer, x, y, z, deep, grey, sun, band, data);
                continue;
            }

            // The side of a column of water that falls: the waterfall's sheet, with its own streaky picture.
            var falling = (aboveIsWater || level.Falling) && neighbour == BlockId.Air;
            AddWaterSide(buffer, face, x, y, z, heights, falling ? WaterTile.Falling : WaterTileLayout.For(deep, false), falling, grey, sun, band, data);
        }
    }

    // The height of the water's top at the four corners of the cell, in blocks above its floor (water-plan 4.8): each corner averages the four cells that meet there.
    // The order is that of the up face's corners: south-west, south-east, north-east, north-west.
    private static void SurfaceHeights(Neighbourhood near, int lx, int ly, int lz, Span<float> heights)
    {
        for (var k = 0; k < 4; k++)
        {
            int cx = FaceCorners[2][k * 3], cz = FaceCorners[2][(k * 3) + 2];
            var h = WaterCorners.Height(
                CornerOf(near, lx + cx - 1, ly, lz + cz - 1),
                CornerOf(near, lx + cx, ly, lz + cz - 1),
                CornerOf(near, lx + cx - 1, ly, lz + cz),
                CornerOf(near, lx + cx, ly, lz + cz));
            heights[k] = h / (float)WaterCorners.PerBlock;
        }
    }

    private static CornerCell CornerOf(Neighbourhood near, int x, int y, int z)
    {
        var block = near.Get(x, y, z);
        var above = near.Get(x, y + 1, z) == BlockId.Water;
        if (block == BlockId.Water)
        {
            return CornerCell.Water(near.Level(x, y, z), above);
        }

        return new CornerCell(IsCubeKind(block) ? CornerKind.Solid : CornerKind.Open, default, above);
    }

    // The index in the up face's corner order of the corner at (cx, cz), each 0 or 1.
    private static int CornerIndex(int cx, int cz) => cz == 1 ? cx : 3 - cx;

    // The water's top face: the picture by depth (pale and clear over the shallow bed, deeper blue over deep water), turned so its ripples run downstream, and the
    // transparency of each corner, clearer where a solid block touches it, so the bed shows through and the shore reads lighter.
    private static void AddWaterSurface(MeshBuffer buffer, Neighbourhood near, IBlockSource source, int lx, int ly, int lz, int x, int y, int z, ReadOnlySpan<float> heights, int depth, FlowVector flow, bool grey, (float R, float G, float B) sun, bool data, bool tinted)
    {
        var tile = WaterTileLayout.For(depth > 1, flow.IsHorizontal);
        var corners = FaceCorners[2];
        Span<MeshVertex> v = stackalloc MeshVertex[4];
        Span<uint> words = stackalloc uint[4];
        Span<int> around = stackalloc int[9]; // the depth of the 3 x 3 cells round this one (row z, column x; 0 for land), for the tint by depth (B22)
        for (var dz = -1; dz <= 1; dz++)
        {
            for (var dx = -1; dx <= 1; dx++)
            {
                around[((dz + 1) * 3) + dx + 1] = dx == 0 && dz == 0 ? ColumnDepth(near, source, lx, ly, lz, x, y, z) : near.Get(lx + dx, ly, lz + dz) == BlockId.Water ? ColumnDepth(near, source, lx + dx, ly, lz + dz, x + dx, y, z + dz) : 0;
            }
        }

        for (var k = 0; k < 4; k++)
        {
            int cx = corners[k * 3] == 1 ? 1 : -1, cz = corners[(k * 3) + 2] == 1 ? 1 : -1;
            var land = 0;
            for (var j = 0; j < 3; j++)
            {
                var ox = j == 1 ? 0 : cx;
                var oz = j == 0 ? 0 : cz;
                if (IsCubeKind(near.Get(lx + ox, ly, lz + oz)))
                {
                    land++;
                }
            }

            var clarity = Math.Min(3, land + (depth <= 1 ? 1 : 0));
            var alpha = (byte)(depth > 2 ? 250 - (land * 26) : depth == 2 ? 240 - (land * 34) : 215 - (clarity * 30));
            var (p, q) = WaterTileLayout.Along(cx * 0.5f, cz * 0.5f, flow.X, flow.Z);
            if (!flow.IsHorizontal)
            {
                (p, q) = WaterTileLayout.Vary(BlockArtNature.Mix((uint)x, (uint)y, (uint)z + 0x77), p, q); // still water: a different turn in each block
            }

            var (u, w) = WaterTileLayout.Uv(tile, grey, p, q);
            var cornerDepth = WaterDepthTint.CornerDepth(around[4], around[4 + cx], around[4 + (3 * cz)], around[4 + cx + (3 * cz)]);
            var tint = tinted ? WaterDepthTint.At(cornerDepth) : (R: 1f, G: 1f, B: 1f);
            if (data)
            {
                // The water shader tints by the depth the corner carries (a byte for 0 to 8 blocks), and moves the surface: the colour is the transparency alone.
                words[k] = LightData.Pack(LightData.Full, 0, 3, LightFace.Flat, LightData.FromShare(cornerDepth / WaterDepthTint.CountDepth), LightData.WaveFlag);
                v[k] = new MeshVertex(x + corners[k * 3], y + heights[k], z + corners[(k * 3) + 2], MeshVertex.Pack(255, 255, 255, alpha), u, w);
                continue;
            }

            v[k] = new MeshVertex(x + corners[k * 3], y + heights[k], z + corners[(k * 3) + 2], MeshVertex.Pack((byte)(255 * sun.R * tint.R), (byte)(255 * sun.G * tint.G), (byte)(255 * sun.B * tint.B), alpha), u, w);
        }

        if (data)
        {
            buffer.AddQuad(v[0], v[1], v[2], v[3], words[0], words[1], words[2], words[3]);
            buffer.AddQuad(v[2], v[1], v[0], v[3], words[2], words[1], words[0], words[3]); // H05: from below, on the same corners
            return;
        }

        buffer.AddQuad(v[0], v[1], v[2], v[3]);

        // H05: the same surface seen from below, on the same four corners (H09: they move together). The water pass culls back faces, so without this quad the top
        // face is invisible from under the water and the world above (leaves, undergrowth, far terrain) shows through it as white speckles. It starts at the third
        // corner so both quads split along the same diagonal.
        buffer.AddQuad(v[2], v[1], v[0], v[3]);
    }

    // The underside of a water cell that has air (or a plant) below it: flat, at the floor of the cell.
    private static void AddWaterBottom(MeshBuffer buffer, int x, int y, int z, bool deep, bool grey, (float R, float G, float B) sun, LightBand band, bool data)
    {
        var tile = WaterTileLayout.For(deep, false);
        var corners = FaceCorners[3];
        var (r, g, b) = FaceTint(BlockFace.Down, band);
        var colour = data ? MeshVertex.Pack(255, 255, 255, 235) : MeshVertex.Pack((byte)(255 * r * sun.R), (byte)(255 * g * sun.G), (byte)(255 * b * sun.B), 235);
        MeshVertex V(int k)
        {
            var (u, w) = WaterTileLayout.Uv(tile, grey, corners[k * 3], corners[(k * 3) + 2]);
            return new MeshVertex(x + corners[k * 3], y, z + corners[(k * 3) + 2], colour, u, w);
        }

        if (data)
        {
            var word = LightData.Open(LightFace.Down);
            buffer.AddQuad(V(0), V(1), V(2), V(3), word, word, word, word);
            return;
        }

        buffer.AddQuad(V(0), V(1), V(2), V(3));
    }

    // A side of a water cell that borders air: the bottom edge is the floor of the cell, the top edge follows the surface's corners so the sides close the
    // surface at any slope. The picture hangs from the cell's top, so it is continuous down a column; the sheet of a waterfall takes no shading.
    private static void AddWaterSide(MeshBuffer buffer, BlockFace face, int x, int y, int z, ReadOnlySpan<float> heights, WaterTile tile, bool sheet, bool grey, (float R, float G, float B) sun, LightBand band, bool data)
    {
        var corners = FaceCorners[Array.IndexOf(Faces, face)];
        var topRight = heights[CornerIndex(corners[6], corners[8])];
        var topLeft = heights[CornerIndex(corners[9], corners[11])];
        uint colour;
        uint word = 0;
        if (data)
        {
            colour = MeshVertex.Pack(255, 255, 255, (byte)(sheet ? 255 : 235));
            word = sheet ? LightData.Open(LightFace.Flat) : LightData.Open(LightData.CodeOf(face)); // the sheet takes no face shading, but the sun's light all the same (the water pass reads a flat word's extra byte as a depth: none)
        }
        else if (sheet)
        {
            colour = MeshVertex.Pack((byte)(255 * sun.R), (byte)(255 * sun.G), (byte)(255 * sun.B), 255); // no face shading, but the sun's light of the band all the same
        }
        else
        {
            var (r, g, b) = FaceTint(face, band);
            colour = MeshVertex.Pack((byte)(255 * r * sun.R), (byte)(255 * g * sun.G), (byte)(255 * b * sun.B), 235);
        }

        MeshVertex V(int k, float height, float p, float down)
        {
            var (u, w) = WaterTileLayout.Uv(tile, grey, p, down);
            return new MeshVertex(x + corners[k * 3], y + height, z + corners[(k * 3) + 2], colour, u, w);
        }

        if (data)
        {
            var moving = LightData.Pack(LightData.Sky(word), 0, 3, LightData.Face(word), 0, LightData.WaveFlag); // the top edge follows the moving surface, the bottom edge stays
            buffer.AddQuad(V(0, 0f, 0f, 1f), V(1, 0f, 1f, 1f), V(2, topRight, 1f, 1f - topRight), V(3, topLeft, 0f, 1f - topLeft), word, word, moving, moving);
            return;
        }

        buffer.AddQuad(V(0, 0f, 0f, 1f), V(1, 0f, 1f, 1f), V(2, topRight, 1f, 1f - topRight), V(3, topLeft, 0f, 1f - topLeft));
    }


    // Undergrowth: two quads crossing on the diagonals of the cell, a little off centre, a little different in height from plant to plant (a stable
    // pick from the position), brighter at the tip than at the root, in the sun's light of the mesh's band. Drawn with no back-face culling, so one quad of each pair is enough.
    private static void AddCross(MeshBuffer buffer, BlockId id, int x, int y, int z, bool grey, int keepPercent, (float R, float G, float B) sun, ColumnTints land, bool data)
    {
        var h = BlockArtNature.Mix((uint)x, (uint)y, (uint)z + 0x5151);
        if (keepPercent < 100 && (h >> 24) % 100 >= (uint)keepPercent)
        {
            return;
        }

        var cell = BlockAtlasLayout.CellFor(id, BlockFace.North);
        var (u0, v0, u1, v1) = BlockAtlasLayout.Uv(cell, grey);
        var jitterX = (((h & 15) / 15f) - 0.5f) * 0.28f;
        var jitterZ = ((((h >> 4) & 15) / 15f) - 0.5f) * 0.28f;
        var height = id switch
        {
            BlockId.Reeds => 1.0f,
            BlockId.Fern => 0.62f + ((((h >> 8) & 7) / 7f) * 0.2f),
            BlockId.TallGrass => 0.7f + ((((h >> 8) & 7) / 7f) * 0.3f),
            BlockId.Wheat => 0.82f + ((((h >> 8) & 7) / 7f) * 0.14f),
            _ => 0.42f + ((((h >> 8) & 7) / 7f) * 0.14f), // flowers stay low: the eye of a player on a ledge looks over them
        };
        var half = id == BlockId.Fern ? 0.62f : 0.5f;
        var cx = x + 0.5f + jitterX;
        var cz = z + 0.5f + jitterZ;
        // The sun's multiplier of the band is in the plants' colours as it is in the faces' (E02), so the tint of the band brings them to the light of the moment too.
        // and so is the biome's grass colour, on the plants that are grass (B22: the art of the tall grass and the fern is the pale end of the green, like the grass block's).
        var tint = id is BlockId.TallGrass or BlockId.Fern ? land.Grass(x, y, z) : NoTint;
        var root = MeshVertex.Pack((byte)(184 * sun.R * tint.R), (byte)(206 * sun.G * tint.G), (byte)(196 * sun.B * tint.B));
        var tip = MeshVertex.Pack((byte)(255 * sun.R * tint.R), (byte)(252 * sun.G * tint.G), (byte)(240 * sun.B * tint.B));
        for (var plane = 0; plane < 2; plane++)
        {
            float ax = plane == 0 ? -half : half;
            float az = -half;
            float bx = -ax;
            float bz = half;
            var a = new MeshVertex(cx + ax, y, cz + az, root, u0, v1);
            var b = new MeshVertex(cx + bx, y, cz + bz, root, u1, v1);
            var c = new MeshVertex(cx + bx, y + height, cz + bz, tip, u1, v0);
            var d = new MeshVertex(cx + ax, y + height, cz + az, tip, u0, v0);
            if (data)
            {
                var rootWord = LightData.Open(LightFace.Flat, 255); // the sun's colour alone, as the plants were always lit
                var tipWord = LightData.Pack(LightData.Full, 0, 3, LightFace.Flat, 255, LightData.SwayFlag); // ON05: top tips sway gently
                buffer.AddQuad(a, b, c, d, rootWord, rootWord, tipWord, tipWord);
            }
            else
            {
                buffer.AddQuad(a, b, c, d);
            }
        }
    }

    private static void AddAllFaces(MeshBuffer buffer, int x, int y, int z, in Box box, BlockId id, BlockCell? cell, bool grey, (byte R, byte G, byte B, byte A) tint, bool unshaded = false, LightBand band = LightBand.Day, bool data = false)
    {
        foreach (var face in Faces)
        {
            AddFace(buffer, face, box, (x, y, z), cell ?? BlockAtlasLayout.CellFor(id, face), tint, Turn.None, grey, unshaded, band, data);
        }
    }

    /// <summary>
    /// The height of a pile's box in blocks. The goods of the stall are 0.42 high. A bed's mattress is 0.55 (see <see cref="BedMattressTop"/>), and a
    /// bedroll's mat 0.2 (<see cref="BedrollMatTop"/>; Y08).
    /// </summary>
    public static float PileHeight(BlockId id) => id switch
    {
        BlockId.Bed or BlockId.BedFoot => BedMattressTop,
        BlockId.Bedroll or BlockId.BedrollFoot => BedrollMatTop,
        _ => 0.42f,
    };

    /// <summary>The height of a bed's mattress top in blocks (Y08): a player is 1.8 high, and a mattress at about a third of that reads as a bed.</summary>
    public const float BedMattressTop = 0.55f;

    /// <summary>The height of a bed's headboard in blocks (Y08): it stands over the mattress at the head end, down to the floor.</summary>
    public const float BedHeadboardHeight = 1.0f;

    /// <summary>The height of a bed's footboard in blocks (Y08): lower than the headboard, so the bed reads as one with a head.</summary>
    public const float BedFootboardHeight = 0.7f;

    /// <summary>The height of a bedroll's mat in blocks (Y08): lower than a bed and with no board.</summary>
    public const float BedrollMatTop = 0.2f;

    /// <summary>The height of the pillow's top over the floor, on a bed (Y08).</summary>
    public const float BedPillowTop = 0.67f;

    /// <summary>The height of the rolled pillow's top over the floor, on a bedroll (Y08).</summary>
    public const float BedrollPillowTop = 0.3f;

    private static readonly (byte R, byte G, byte B, byte A) PillowTint = (252, 248, 238, 255);

    private static readonly (byte R, byte G, byte B, byte A) RolledPillowTint = (214, 196, 140, 255);

    // A colour of its own under the band's light: the colour times the sun tint the rest of the piece is baked with, so a pillow darkens at night as the mattress does.
    private static (byte R, byte G, byte B, byte A) Lit((byte R, byte G, byte B, byte A) colour, (byte R, byte G, byte B, byte A) light) =>
        ((byte)((colour.R * light.R + 127) / 255), (byte)((colour.G * light.G + 127) / 255), (byte)((colour.B * light.B + 127) / 255), colour.A);

    /// <summary>
    /// A bed or a bedroll (Y08): two cells long, a head cell (<see cref="BlockId.Bed"/>, <see cref="BlockId.Bedroll"/>) and a foot cell beside it
    /// (<see cref="BlockId.BedFoot"/>, <see cref="BlockId.BedrollFoot"/>), each meshed as its half of one piece: a mattress over both cells with no
    /// seam between them, a pillow and a headboard at the head end, a lower footboard at the foot end and, for a bed, a frame under the mattress
    /// so it stands off the floor. The foot cell lies in the direction the head cell finds it; a head with no foot beside it is a short bed with its
    /// head against a wall beside the cell (north, west, east, then south) and a footboard of its own; a foot with no head beside it lies with its
    /// foot to the south, its head end open.
    /// </summary>
    private static void AddBed(MeshBuffer buffer, Neighbourhood near, BlockId id, int lx, int ly, int lz, int x, int y, int z, bool grey, (byte R, byte G, byte B, byte A) tint, LightBand band, bool data)
    {
        var isHead = id is BlockId.Bed or BlockId.Bedroll;
        var isRoll = id is BlockId.Bedroll or BlockId.BedrollFoot;
        var partner = isHead ? (isRoll ? BlockId.BedrollFoot : BlockId.BedFoot) : (isRoll ? BlockId.Bedroll : BlockId.Bed);
        (int Dx, int Dz)? partnerSide = null;
        foreach (var (dx, dz) in new[] { (0, 1), (-1, 0), (1, 0), (0, -1) }) // south, west, east, north
        {
            if (near.Get(lx + dx, ly, lz + dz) == partner)
            {
                partnerSide = (dx, dz);
                break;
            }
        }

        // The turn about the cell's centre that brings the head to the north edge's place: 0 head north, 90 head east, 180 head south, 270 head west.
        int turnDegrees;
        if (partnerSide is { } p)
        {
            // From the head cell the foot lies opposite the head; from the foot cell the head lies at the head's end.
            var (hx, hz) = isHead ? (-p.Dx, -p.Dz) : (p.Dx, p.Dz);
            turnDegrees = hz < 0 ? 0 : hx > 0 ? 90 : hz > 0 ? 180 : 270;
        }
        else if (isHead)
        {
            turnDegrees = IsOpaqueCube(near.Get(lx, ly, lz - 1)) ? 0
                : IsOpaqueCube(near.Get(lx - 1, ly, lz)) ? 270
                : IsOpaqueCube(near.Get(lx + 1, ly, lz)) ? 90
                : IsOpaqueCube(near.Get(lx, ly, lz + 1)) ? 180
                : 0;
        }
        else
        {
            turnDegrees = 0;
        }

        var turn = Turn.None;
        if (turnDegrees != 0)
        {
            var yaw = turnDegrees * MathF.PI / 180f;
            var (rx, rz) = new Turn(yaw, 0, 0, 0).Rotate(x + 0.5f, z + 0.5f);
            turn = new Turn(yaw, x + 0.5f - rx, 0, z + 0.5f - rz);
        }

        // In the frame before the turn the head end is the north edge (low z), the foot end the south edge.
        var joinsHeadward = !isHead && partnerSide is not null; // a foot cell with its head beside it: its north face is the seam
        var joinsFootward = isHead && partnerSide is not null; // a head cell with its foot beside it: its south face is the seam
        var topCell = id switch
        {
            BlockId.Bed => BlockCell.Bed,
            BlockId.BedFoot => BlockCell.BedFoot,
            BlockId.Bedroll => BlockCell.Bedroll,
            _ => BlockCell.BedrollFoot,
        };
        var sideCell = isRoll ? BlockCell.BedrollFoot : BlockCell.BedSide;

        void Piece(Box box, BlockCell? cell, bool skipNorth = false, bool skipSouth = false, (byte R, byte G, byte B, byte A)? tinted = null)
        {
            foreach (var face in Faces)
            {
                if ((skipNorth && face == BlockFace.North) || (skipSouth && face == BlockFace.South))
                {
                    continue;
                }

                var c = cell ?? (face == BlockFace.Up ? topCell : sideCell);
                AddFace(buffer, face, box, (x, y, z), c, tinted ?? tint, turn, grey, false, band, data);
            }
        }

        if (isRoll)
        {
            // The mat: the whole cell wide but a little off the edges, flush at the seam; the head half has the rolled pillow on it.
            var north = joinsHeadward ? z : z + 0.06f;
            var south = joinsFootward ? z + 1 : z + 0.94f;
            Piece(new Box(x + 0.1f, y, north, x + 0.9f, y + BedrollMatTop, south), null, skipNorth: joinsHeadward, skipSouth: joinsFootward);
            if (isHead)
            {
                Piece(new Box(x + 0.2f, y + BedrollMatTop, z + 0.12f, x + 0.8f, y + BedrollPillowTop, z + 0.42f), BlockCell.Cloth, tinted: Lit(RolledPillowTint, tint));
            }

            return;
        }

        // A bed. The mattress and the frame under it run flush through the seam; the boards stand at the two ends.
        var headEdge = isHead ? z + 0.14f : z; // the head half starts behind the headboard; a lone foot's head end is open
        var footEdge = isHead ? (joinsFootward ? z + 1 : z + 0.92f) : z + 0.92f;
        Piece(new Box(x + 0.08f, y + 0.3f, headEdge, x + 0.92f, y + BedMattressTop, footEdge), null, skipNorth: joinsHeadward, skipSouth: joinsFootward);
        Piece(new Box(x + 0.05f, y + 0.2f, headEdge, x + 0.95f, y + 0.3f, footEdge), BlockCell.Planks, skipNorth: joinsHeadward, skipSouth: joinsFootward); // the frame
        if (isHead)
        {
            Piece(new Box(x + 0.03f, y, z + 0.03f, x + 0.97f, y + BedHeadboardHeight, z + 0.14f), BlockCell.Planks);
            Piece(new Box(x + 0.18f, y + BedMattressTop, z + 0.2f, x + 0.82f, y + BedPillowTop, z + 0.58f), BlockCell.Cloth, tinted: Lit(PillowTint, tint));
        }

        if (!isHead || !joinsFootward)
        {
            Piece(new Box(x + 0.03f, y, z + 0.92f, x + 0.97f, y + BedFootboardHeight, z + 0.99f), BlockCell.Planks);
        }
    }

    /// <summary>The crosshair frame follows the visible board, open door or lantern. Other blocks use the full cell.</summary>
    public static Box TargetBox(IBlockSource blocks, BlockPos pos)
    {
        ArgumentNullException.ThrowIfNull(blocks);
        var (x, y, z) = (pos.X, pos.Y, pos.Z);
        var id = blocks.Get(x, y, z);
        return ShapeOf(id) switch
        {
            BlockShape.Door => DoorBox(blocks, x, y, z, x, y, z, out _),
            BlockShape.Sign => BoardBox(x, y, z, FacesWest(blocks, id, x, y, z)),
            BlockShape.Lantern => LanternBox(blocks, x, y, z, x, y, z),
            _ => new Box(x, y, z, x + 1, y + 1, z + 1),
        };
    }

    // The glass meets the top of a street post, or hangs flush against the ceiling indoors.
    private static Box LanternBox(IBlockSource near, int lx, int ly, int lz, int x, int y, int z)
    {
        var hanging = IsOpaqueCube(near.Get(lx, ly + 1, lz)) && near.Get(lx, ly - 1, lz) != BlockId.Fence;
        var baseY = hanging ? y + 0.375f : y;
        return new Box(x + 0.3125f, baseY, z + 0.3125f, x + 0.6875f, baseY + 0.625f, z + 0.6875f);
    }

    // The boards run from the post towards the reader's right. A lone house sign follows the wall behind it.
    private static bool FacesWest(IBlockSource near, BlockId id, int x, int y, int z) =>
        ShapeOf(near.Get(x, y, z + 1)) == BlockShape.Sign || ShapeOf(near.Get(x, y, z - 1)) == BlockShape.Sign
        || (id == BlockId.Sign && near.Get(x + 1, y, z) is BlockId.Wall or BlockId.Timber);

    // Match the ten painted rows of the atlas and put the board against the post.
    private static Box BoardBox(int x, int y, int z, bool westFacing) => westFacing
        ? new Box(x + 0.25f, y + 0.1875f, z, x + 0.375f, y + 0.8125f, z + 1)
        : new Box(x, y + 0.1875f, z + 0.625f, x + 1, y + 0.8125f, z + 0.75f);

    private static void AddSign(in PropFaces props, Neighbourhood near, BlockId id, int lx, int ly, int lz, int x, int y, int z, bool grey)
    {
        if (id == BlockId.Sign)
        {
            var post = new Box(x + 0.375f, y, z + 0.375f, x + 0.625f, y + 1, z + 0.625f);
            props.Box((x, y, z), post, id, BlockCell.TimberSide, grey);
        }

        var westFacing = FacesWest(near, id, lx, ly, lz);
        var board = BoardBox(x, y, z, westFacing);
        var front = westFacing ? BlockFace.West : BlockFace.South;
        foreach (var face in Faces)
        {
            // The cutout lettering belongs on the front only. End grain and edges are solid.
            var cell = face == front && id != BlockId.Sign ? BlockAtlasLayout.CellFor(id, face)
                : face == front || face == Opposite(front) ? BlockCell.SignBlank : BlockCell.Planks;
            props.Face(face, board, (x, y, z), cell, grey);
        }
    }

    private static Box DoorBox(IBlockSource near, int lx, int ly, int lz, int x, int y, int z, out bool upper)
    {
        // Windows can remove both jambs at eye height. Use the bottom row for both halves, even across chunks.
        upper = near.Get(lx, ly - 1, lz) == BlockId.Door;
        var sill = upper ? ly - 1 : ly;
        var wallRunsEastWest = IsOpaqueCube(near.Get(lx - 1, sill, lz)) || IsOpaqueCube(near.Get(lx + 1, sill, lz));
        return wallRunsEastWest
            ? new Box(x, y, z, x + 0.1875f, y + 1, z + 1)
            : new Box(x, y, z, x + 1, y + 1, z + 0.1875f);
    }

    private static void AddDoor(in PropFaces props, Neighbourhood near, int lx, int ly, int lz, int x, int y, int z, bool grey)
    {
        var box = DoorBox(near, lx, ly, lz, x, y, z, out var upper);
        props.Box((x, y, z), box, BlockId.Door, upper ? BlockCell.OakDoorUpper : BlockCell.OakDoorLower, grey);
    }

    private static void AddFence(in PropFaces props, Neighbourhood near, int lx, int ly, int lz, int x, int y, int z, bool grey)
    {
        props.Box((x, y, z), new Box(x + 0.375f, y, z + 0.375f, x + 0.625f, y + 1, z + 0.625f), BlockId.Fence, null, grey);
        foreach (var (dx, dz) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
        {
            if (near.Get(lx + dx, ly, lz + dz) != BlockId.Fence)
            {
                continue;
            }

            foreach (var (low, high) in new[] { (0.25f, 0.4375f), (0.625f, 0.8125f) })
            {
                var box = dx != 0
                    ? new Box(dx > 0 ? x + 0.625f : x, y + low, z + 0.4375f, dx > 0 ? x + 1 : x + 0.375f, y + high, z + 0.5625f)
                    : new Box(x + 0.4375f, y + low, dz > 0 ? z + 0.625f : z, x + 0.5625f, y + high, dz > 0 ? z + 1 : z + 0.375f);
                props.Box((x, y, z), box, BlockId.Fence, null, grey);
            }
        }
    }

    // ---------------------------------------------------------------- shaped blocks (K04)

    // A rectangle on the plane of a box face, in sixteenths: A and B are the face's two axes (east and west faces: y, z; up and down: x, z; south and north: x, y), the same pair VoxelShape.CoverOf marks.
    private readonly record struct Rect(int A0, int A1, int B0, int B1);

    private static (int P, Rect Rect) FaceRect(in ShapeBox box, BlockFace face) => face switch
    {
        BlockFace.East => (box.MaxX, new Rect(box.MinY, box.MaxY, box.MinZ, box.MaxZ)),
        BlockFace.West => (box.MinX, new Rect(box.MinY, box.MaxY, box.MinZ, box.MaxZ)),
        BlockFace.Up => (box.MaxY, new Rect(box.MinX, box.MaxX, box.MinZ, box.MaxZ)),
        BlockFace.Down => (box.MinY, new Rect(box.MinX, box.MaxX, box.MinZ, box.MaxZ)),
        BlockFace.South => (box.MaxZ, new Rect(box.MinX, box.MaxX, box.MinY, box.MaxY)),
        _ => (box.MinZ, new Rect(box.MinX, box.MaxX, box.MinY, box.MaxY)),
    };

    private static bool IsEmpty(Rect r) => r.A1 <= r.A0 || r.B1 <= r.B0;

    // Takes the rectangle `cut` out of every rectangle of `rects[..count]`, leaving at most four pieces for each, and returns the new count. A rectangle is left whole when the list has no room for its pieces (it is then drawn, never lost).
    private static int Subtract(Span<Rect> rects, int count, Rect cut)
    {
        if (IsEmpty(cut))
        {
            return count;
        }

        var n = count;
        for (var i = 0; i < n; i++)
        {
            var r = rects[i];
            if (cut.A0 >= r.A1 || cut.A1 <= r.A0 || cut.B0 >= r.B1 || cut.B1 <= r.B0 || n + 3 > rects.Length)
            {
                continue;
            }

            rects[i] = rects[--n];
            i--;
            var (a0, a1) = (Math.Max(r.A0, cut.A0), Math.Min(r.A1, cut.A1));
            if (r.A0 < cut.A0)
            {
                rects[n++] = new Rect(r.A0, cut.A0, r.B0, r.B1);
            }

            if (r.A1 > cut.A1)
            {
                rects[n++] = new Rect(cut.A1, r.A1, r.B0, r.B1);
            }

            if (r.B0 < cut.B0)
            {
                rects[n++] = new Rect(a0, a1, r.B0, cut.B0);
            }

            if (r.B1 > cut.B1)
            {
                rects[n++] = new Rect(a0, a1, cut.B1, r.B1);
            }
        }

        return n;
    }

    private static Box FaceBox(BlockFace face, int p, Rect r, int x, int y, int z)
    {
        const float K = 1f / 16f;
        var plane = p * K;
        return face switch
        {
            BlockFace.East or BlockFace.West => new Box(x + plane, y + (r.A0 * K), z + (r.B0 * K), x + plane, y + (r.A1 * K), z + (r.B1 * K)),
            BlockFace.Up or BlockFace.Down => new Box(x + (r.A0 * K), y + plane, z + (r.B0 * K), x + (r.A1 * K), y + plane, z + (r.B1 * K)),
            _ => new Box(x + (r.A0 * K), y + (r.B0 * K), z + plane, x + (r.A1 * K), y + (r.B1 * K), z + plane),
        };
    }

    // Whether the door's picture is mirrored on this face (K04): the handle sits at the picture's right edge, and must lie at the end of the panel away from the hinge, seen from both sides of the door.
    private static bool DoorMirrored(byte state, BlockFace face)
    {
        var facing = (int)BlockState.Door.FacingOf(state);
        var (hx, hz) = BlockState.Door.Open(state)
            ? ((Facing)((facing + 2) & 3)).Step() // an open door's hinge end is the end nearer the player
            : ((Facing)((facing + (BlockState.Door.HingeRight(state) ? 1 : 3)) & 3)).Step(); // a closed one's is the side the hinge is on
        var (ux, uz) = face switch
        {
            BlockFace.South => (1, 0),
            BlockFace.North => (-1, 0),
            BlockFace.East => (0, -1),
            BlockFace.West => (0, 1),
            _ => (0, 0),
        };
        return (hx * ux) + (hz * uz) > 0; // the handle is at the picture's high-u end: mirror when the hinge lies that way
    }

    // Draws the boxes of a shaped block (K04): each face of each box, its picture cropped to the face's extent in the cell, minus what another box of the same shape covers on the same plane and, on the cell's boundary, what the
    // neighbour's boxes (or an opaque cube) cover. A face partly covered is drawn as the rectangles that remain. The light is the cell's own (its sky share, no corner occlusion, the lanterns' glow at each corner).
    private static void AddShaped(MeshBuffer buffer, MeshBuffer glowBuffer, Neighbourhood near, NearReader reader, BlockId id, int lx, int ly, int lz, int x, int y, int z, bool grey, Glow glow, (float R, float G, float B) sun, SkySurface? sky, LightBand band, bool data)
    {
        var state = near.State(lx, ly, lz);
        var shape = BlockShapes.Of(id, state, reader, x, y, z);
        var boxes = shape.Drawn;
        var cell = id switch
        {
            BlockId.OakDoor => BlockState.Door.Upper(state) ? BlockCell.OakDoorUpper : BlockCell.OakDoorLower,
            BlockId.OakTrapdoor => BlockCell.OakTrapdoor,
            _ => BlockCell.Planks,
        };
        var (u0, v0, u1, v1) = BlockAtlasLayout.Uv(cell, grey);
        var share = sky is null ? 1f : sky.FactorAt(x, y, z);
        var material = data ? Material(NoTint) : 0u;
        Span<Rect> pieces = stackalloc Rect[48];
        for (var i = 0; i < boxes.Length; i++)
        {
            var box = boxes[i];
            if (box.Volume <= 0)
            {
                continue;
            }

            foreach (var face in Faces)
            {
                var (plane, whole) = FaceRect(box, face);
                if (IsEmpty(whole))
                {
                    continue;
                }

                pieces[0] = whole;
                var count = 1;
                var opposite = Opposite(face);
                for (var j = 0; j < boxes.Length && count > 0; j++)
                {
                    if (j != i)
                    {
                        var (other, cover) = FaceRect(boxes[j], opposite);
                        if (other == plane)
                        {
                            count = Subtract(pieces, count, cover);
                        }
                    }
                }

                var positive = face is BlockFace.East or BlockFace.Up or BlockFace.South;
                if (count > 0 && plane == (positive ? 16 : 0))
                {
                    var (dx, dy, dz) = face.Normal();
                    var beside = near.Get(lx + dx, ly + dy, lz + dz);
                    if (IsOpaqueCube(beside))
                    {
                        count = 0;
                    }
                    else if ((KindFlags[(int)beside] & IsShaped) != 0)
                    {
                        var next = BlockShapes.Of(beside, near.State(lx + dx, ly + dy, lz + dz), reader, x + dx, y + dy, z + dz).Drawn;
                        for (var j = 0; j < next.Length && count > 0; j++)
                        {
                            var (other, cover) = FaceRect(next[j], opposite);
                            if (other == (positive ? 0 : 16))
                            {
                                count = Subtract(pieces, count, cover);
                            }
                        }
                    }
                }

                if (count == 0)
                {
                    continue;
                }

                var mirror = id == BlockId.OakDoor && DoorMirrored(state, face);
                var colour = data ? material : Light(face, 3, NoTint, sun, share, band);
                for (var k = 0; k < count; k++)
                {
                    QuadOf(face, FaceBox(face, plane, pieces[k], x, y, z), (x, y, z), mirror ? u1 : u0, v0, mirror ? u0 : u1, v1, colour, Turn.None, out var bl, out var br, out var tr, out var tl);
                    AddLitQuad(buffer, glowBuffer, glow, face, share, data, bl, br, tr, tl);
                }
            }
        }
    }

    // The neighbourhood as a voxel reader, for the shapes that read their neighbours (the fence's arms): the blocks and states of the chunk and the layer round it, air beyond.
    private sealed class NearReader(Neighbourhood near, int x0, int y0, int z0) : IVoxelReader
    {
        public WorldLimits Limits => throw new NotSupportedException("The mesher's neighbourhood has no limits to read.");

        public bool InBounds(int x, int y, int z) => throw new NotSupportedException("A shape does not ask where the world ends.");

        public BlockId GetBlock(int x, int y, int z) => Inside(x - x0, y - y0, z - z0) ? near.Get(x - x0, y - y0, z - z0) : BlockId.Air;

        public byte GetState(int x, int y, int z) => Inside(x - x0, y - y0, z - z0) ? near.State(x - x0, y - y0, z - z0) : (byte)0;

        public WaterLevel GetWater(int x, int y, int z) => throw new NotSupportedException("A shape does not ask for water.");

        public bool IsSolid(int x, int y, int z) => throw new NotSupportedException("A shape does not ask whether a cell is solid.");

        public bool BlocksBody(int x, int y, int z) => throw new NotSupportedException("A shape does not ask whether a cell blocks a body.");

        public bool CanStandOn(int x, int y, int z) => throw new NotSupportedException("A shape does not ask where a body can stand.");

        public int HighestBlock(int x, int z) => throw new NotSupportedException("A shape does not ask for the highest block of a column.");

        private static bool Inside(int lx, int ly, int lz) => (uint)(lx + 1) < Edge && (uint)(ly + 1) < Edge && (uint)(lz + 1) < Edge;
    }

    private static readonly (byte R, byte G, byte B, byte A) White = (255, 255, 255, 255);
}

/// <summary>An axis-aligned box: minimum and maximum corner in blocks.</summary>
/// <param name="X0">The west edge.</param>
/// <param name="Y0">The bottom.</param>
/// <param name="Z0">The north edge.</param>
/// <param name="X1">The east edge.</param>
/// <param name="Y1">The top.</param>
/// <param name="Z1">The south edge.</param>
public readonly record struct Box(float X0, float Y0, float Z0, float X1, float Y1, float Z1);

/// <summary>A turn about the vertical axis (clockwise seen from above, as a yaw) followed by a move, applied to the vertices of a figure.</summary>
public readonly struct Turn
{
    private readonly float _sin;
    private readonly float _cos;

    /// <summary>Creates the turn: a yaw in radians and the move that follows it.</summary>
    public Turn(float yawRadians, float x, float y, float z)
    {
        _sin = MathF.Sin(yawRadians);
        _cos = MathF.Cos(yawRadians);
        X = x;
        Y = y;
        Z = z;
        IsIdentity = false;
    }

    private Turn(float sin, float cos)
    {
        _sin = sin;
        _cos = cos;
        X = 0;
        Y = 0;
        Z = 0;
        IsIdentity = true;
    }

    /// <summary>No turn and no move.</summary>
    public static Turn None { get; } = new(0f, 1f);

    /// <summary>The east move.</summary>
    public float X { get; }

    /// <summary>The up move.</summary>
    public float Y { get; }

    /// <summary>The south move.</summary>
    public float Z { get; }

    /// <summary>Whether this is <see cref="None"/>.</summary>
    public bool IsIdentity { get; }

    /// <summary>Turns a horizontal point (east, south) clockwise seen from above.</summary>
    public (float X, float Z) Rotate(float x, float z) => IsIdentity ? (x, z) : ((x * _cos) - (z * _sin), (x * _sin) + (z * _cos));
}

/// <summary>The meshes of a chunk: the opaque faces, the translucent ones (water) and the undergrowth.</summary>
/// <param name="Opaque">The opaque quads (drawn first, with depth writes; leaves and bushes are in it, their cut-out pixels dropped by the alpha test).</param>
/// <param name="Alpha">The translucent quads (drawn after, back to front by chunk, without depth writes).</param>
/// <param name="Kinds">The block kinds the chunk holds (<see cref="ChunkMesher.KindBit"/>): a change in the grey set of one of them makes the chunk due.</param>
/// <param name="Plants">The crossed quads of the undergrowth (drawn without culling, only near the eye), or <see langword="null"/> when there are none.</param>
/// <param name="Lit">The self-lit pieces (E02): a lantern's glass and a torch's flame, which the renderer draws with no light tint (drawn with the opaque pass), or <see langword="null"/> when there are none.</param>
/// <param name="Glow">The lanterns' light on the faces they reach (E02a): the same quads as the opaque mesh's, in the same order, with the glow at each corner as the colour; the renderer draws it additively over the opaque pass with the strength of the moment (<see cref="LanternGlow"/>), or <see langword="null"/> when no lantern reaches the chunk.</param>
public sealed record ChunkMeshes(MeshBuffer Opaque, MeshBuffer Alpha, UInt128 Kinds = default, MeshBuffer? Plants = null, MeshBuffer? Lit = null, MeshBuffer? Glow = null)
{
    /// <summary>The glow quads (empty when no lantern reaches the chunk).</summary>
    public MeshBuffer GlowMesh { get; } = Glow ?? new MeshBuffer();

    /// <summary>The self-lit quads (empty when the chunk has none).</summary>
    public MeshBuffer LitMesh { get; } = Lit ?? new MeshBuffer();

    /// <summary>The undergrowth's quads (empty when the chunk has none).</summary>
    public MeshBuffer PlantMesh { get; } = Plants ?? new MeshBuffer();

    /// <summary>The number of quads in all the meshes.</summary>
    public int FaceCount => Opaque.FaceCount + Alpha.FaceCount + PlantMesh.FaceCount + LitMesh.FaceCount + GlowMesh.FaceCount;
}
