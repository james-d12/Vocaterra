using Vocaterra.Game.Core.Voxel;
using Vocaterra.Game.Graphics.Blocks;
using Vocaterra.Game.Graphics.Far;
using Vocaterra.Game.Graphics.World;
using Vocaterra.Game.Startup;

namespace Vocaterra.Game.Tests.Graphics.World;

/// <summary>K04: the mesher draws the oak pieces as their shapes, culls by cover and turns the log; the far view and the sky treat them as the plan says; the showcase writes every state.</summary>
public sealed class BuildingMeshTests
{
    /// <summary>A tiny world with states: the blocks and the state bytes put in it, air everywhere else.</summary>
    private sealed class StatedBlocks : IBlockSource
    {
        private readonly Dictionary<(int, int, int), (BlockId Id, byte State)> _cells = [];

        public bool HasStates => true;

        public StatedBlocks Set(int x, int y, int z, BlockId id, byte state = 0)
        {
            _cells[(x, y, z)] = (id, state);
            return this;
        }

        public BlockId Get(int x, int y, int z) => _cells.TryGetValue((x, y, z), out var cell) ? cell.Id : BlockId.Air;

        public byte GetState(int x, int y, int z) => _cells.TryGetValue((x, y, z), out var cell) ? cell.State : (byte)0;
    }

    // The four vertices of the quad lying in the south plane of the cell at (5, 5, 5), if there is exactly one.
    private static MeshVertex[] SouthQuad(ChunkMeshes meshes)
    {
        var vertices = meshes.Opaque.Vertices.ToArray();
        var quads = Enumerable.Range(0, vertices.Length / 4).Select(q => vertices.Skip(q * 4).Take(4).ToArray()).Where(quad => quad.All(v => Math.Abs(v.Z - 6f) < 1e-4f)).ToArray();
        return Assert.Single(quads);
    }

    private static ChunkMeshes Mesh(StatedBlocks blocks) => ChunkMesher.Build(blocks, 0, 0, 0);

    private static StatedBlocks Alone(BlockId id, byte state = 0) => new StatedBlocks().Set(5, 5, 5, id, state);

    // The quads whose four vertices all lie inside the picture of a cell.
    private static List<int> QuadsOf(ChunkMeshes meshes, BlockCell cell)
    {
        var (u0, v0, u1, v1) = BlockAtlasLayout.Uv(cell, false);
        var vertices = meshes.Opaque.Vertices;
        var found = new List<int>();
        for (var q = 0; q < vertices.Length / 4; q++)
        {
            var inside = true;
            for (var i = 0; i < 4; i++)
            {
                var v = vertices[(q * 4) + i];
                inside &= v.U >= Math.Min(u0, u1) - 1e-4f && v.U <= Math.Max(u0, u1) + 1e-4f && v.V >= v0 - 1e-4f && v.V <= v1 + 1e-4f;
            }

            if (inside)
            {
                found.Add(q);
            }
        }

        return found;
    }

    [Fact]
    public void Given_ABottomSlabAlone_When_Meshed_Then_ItIsSixQuads()
    {
        var meshes = Mesh(Alone(BlockId.OakSlab, BlockState.Slab.Pack(SlabKind.Bottom)));

        Assert.Equal(6, meshes.Opaque.FaceCount);
    }

    [Fact]
    public void Given_ABottomSlabAlone_When_Meshed_Then_ItsSideShowsHalfOfThePlanksPicture()
    {
        var meshes = Mesh(Alone(BlockId.OakSlab, BlockState.Slab.Pack(SlabKind.Bottom)));
        var (u0, v0, u1, v1) = BlockAtlasLayout.Uv(BlockCell.Planks, false);
        var vertices = meshes.Opaque.Vertices;
        var southQuads = 0;
        for (var q = 0; q < vertices.Length / 4; q++)
        {
            var quad = vertices.Slice(q * 4, 4);
            if (quad.ToArray().All(v => Math.Abs(v.Z - 6f) < 1e-4f))
            {
                southQuads++;
                Assert.Equal((v1 - v0) / 2f, quad.ToArray().Max(v => v.V) - quad.ToArray().Min(v => v.V), 1e-4f); // half the cell high
                Assert.Equal(u1 - u0, quad.ToArray().Max(v => v.U) - quad.ToArray().Min(v => v.U), 1e-4f); // the whole width
                Assert.Equal(v1, quad.ToArray().Max(v => v.V), 1e-4f); // the lower half of the picture, from the foot of the cell
            }
        }

        Assert.Equal(1, southQuads);
    }

    [Fact]
    public void Given_ATopSlab_When_Meshed_Then_ItsSideShowsTheUpperHalfOfThePicture()
    {
        var meshes = Mesh(Alone(BlockId.OakSlab, BlockState.Slab.Pack(SlabKind.Top)));
        var (_, v0, _, v1) = BlockAtlasLayout.Uv(BlockCell.Planks, false);
        var side = SouthQuad(meshes);

        Assert.Equal(v0, side.Min(v => v.V), 1e-4f);
        Assert.Equal(v0 + ((v1 - v0) / 2f), side.Max(v => v.V), 1e-4f);
    }

    [Fact]
    public void Given_ASlabBesideStone_When_Meshed_Then_TheSlabHidesItsFaceAndTheStoneShowsItsOwn()
    {
        var blocks = Alone(BlockId.OakSlab, BlockState.Slab.Pack(SlabKind.Bottom)).Set(6, 5, 5, BlockId.Stone);

        var meshes = Mesh(blocks);

        // The slab's east face is behind the stone (5 quads); the stone's west face looks at a half block, whose cover is only partial, so it stays (6).
        Assert.Equal(5 + 6, meshes.Opaque.FaceCount);
    }

    [Fact]
    public void Given_AStoneBesideADoubleSlab_When_Meshed_Then_NoFaceIsDrawnBetweenThem()
    {
        var blocks = Alone(BlockId.OakSlab, BlockState.Slab.Pack(SlabKind.Double)).Set(6, 5, 5, BlockId.Stone);

        var meshes = Mesh(blocks);

        Assert.Equal(5 + 5, meshes.Opaque.FaceCount);
        Assert.Equal(5, QuadsOf(meshes, BlockCell.Planks).Count);
        Assert.Equal(5, QuadsOf(meshes, BlockCell.Stone).Count);
    }

    [Fact]
    public void Given_AStoneOnATopSlab_When_Meshed_Then_TheStonesFloorIsHiddenButNotOnABottomSlab()
    {
        var onTop = Mesh(Alone(BlockId.OakSlab, BlockState.Slab.Pack(SlabKind.Top)).Set(5, 6, 5, BlockId.Stone));
        var onBottom = Mesh(Alone(BlockId.OakSlab, BlockState.Slab.Pack(SlabKind.Bottom)).Set(5, 6, 5, BlockId.Stone));

        // A top slab's upper face is full cover, so the stone's down face goes (5) and the slab's up face is behind the stone (5); a bottom slab's upper face is inside its cell, so both show.
        Assert.Equal(5, QuadsOf(onTop, BlockCell.Stone).Count);
        Assert.Equal(6, QuadsOf(onBottom, BlockCell.Stone).Count);
    }

    [Theory]
    [InlineData(Facing.North, false)]
    [InlineData(Facing.East, false)]
    [InlineData(Facing.South, false)]
    [InlineData(Facing.West, false)]
    [InlineData(Facing.North, true)]
    [InlineData(Facing.East, true)]
    [InlineData(Facing.South, true)]
    [InlineData(Facing.West, true)]
    public void Given_StairsInAnyFacing_When_Meshed_Then_TheyAreElevenQuads(Facing facing, bool upsideDown)
    {
        // The lower half has its five outer faces and the part of its top the step does not cover (one quad: the open half); the step has its top, back and front and two sides, and its foot is the lower half's top.
        var meshes = Mesh(Alone(BlockId.OakStairs, BlockState.Stairs.Pack(facing, upsideDown)));

        Assert.Equal(11, meshes.Opaque.FaceCount);
    }

    [Fact]
    public void Given_StairsFacingNorthAndEast_When_Meshed_Then_TheHighStepLiesOnTheFacingsSide()
    {
        var north = Mesh(Alone(BlockId.OakStairs, BlockState.Stairs.Pack(Facing.North, false))).Opaque.Vertices.ToArray();
        var east = Mesh(Alone(BlockId.OakStairs, BlockState.Stairs.Pack(Facing.East, false))).Opaque.Vertices.ToArray();

        // The high step's top lies at y 6 over the north half (z 5 to 5.5) or the east half (x 5.5 to 6).
        Assert.Contains(north, v => Math.Abs(v.Y - 6f) < 1e-4f && v.Z < 5.51f);
        Assert.DoesNotContain(north, v => Math.Abs(v.Y - 6f) < 1e-4f && v.Z > 5.51f);
        Assert.Contains(east, v => Math.Abs(v.Y - 6f) < 1e-4f && v.X > 5.49f);
        Assert.DoesNotContain(east, v => Math.Abs(v.Y - 6f) < 1e-4f && v.X < 5.49f);
    }

    [Theory]
    [InlineData(0, 6)]
    [InlineData(1, 18)]
    [InlineData(2, 32)]
    [InlineData(3, 44)]
    [InlineData(4, 58)]
    public void Given_AFenceWithArms_When_Meshed_Then_ItsQuadsAreThePostPlusTwoRailsAHalfPerArm(int arms, int quads)
    {
        // Each neighbour is a stone block, which a fence joins, so the arm's end face is hidden behind it. The post has six faces; each arm cuts the post's face towards it into five pieces (the rails leave holes in it, so +4) and adds two
        // rails of four faces (the one against the post and the one against the stone are not drawn, so +8). On the north and south arms the holes leave five pieces (+4), on the east and west arms seven (+6): 6, 18, 32, 44, 58.
        var blocks = Alone(BlockId.OakFence);
        (int X, int Z)[] steps = [(0, -1), (1, 0), (0, 1), (-1, 0)];
        for (var d = 0; d < arms; d++)
        {
            blocks.Set(5 + steps[d].X, 5, 5 + steps[d].Z, BlockId.Stone);
        }

        var meshes = Mesh(blocks);

        Assert.Equal(quads, QuadsOf(meshes, BlockCell.Planks).Count);
    }

    [Fact]
    public void Given_TwoFencesSideBySide_When_Meshed_Then_TheRailsMeetWithoutTheFacesBetweenThem()
    {
        var pair = Mesh(Alone(BlockId.OakFence).Set(6, 5, 5, BlockId.OakFence));

        // Each post has one arm (east or west: seven pieces on the post's face, so 5 + 7 = 12) and two rails of four faces (the end faces on the cell boundary meet the other rail's and are both left out): 2 * (12 + 8).
        Assert.Equal(40, pair.Opaque.FaceCount);
    }

    [Fact]
    public void Given_AnOakLog_When_MeshedOnEachAxis_Then_TheCutEndIsOnTheAxisFaces()
    {
        foreach (var axis in new[] { LogAxis.Y, LogAxis.X, LogAxis.Z })
        {
            var meshes = Mesh(Alone(BlockId.OakLog, BlockState.Log.Pack(axis)));

            Assert.Equal(6, meshes.Opaque.FaceCount);
            Assert.Equal(2, QuadsOf(meshes, BlockCell.TrunkEnd).Count);
            Assert.Equal(4, QuadsOf(meshes, BlockCell.TrunkSide).Count);
        }

        var lying = Mesh(Alone(BlockId.OakLog, BlockState.Log.Pack(LogAxis.X)));
        var x = lying.Opaque.Vertices.ToArray();
        var ends = QuadsOf(lying, BlockCell.TrunkEnd);
        Assert.All(ends, q => Assert.True(Enumerable.Range(0, 4).All(i => Math.Abs(x[(q * 4) + i].X - x[q * 4].X) < 1e-4f), "an X log's ends face east and west"));
    }

    [Fact]
    public void Given_ALyingLog_When_Meshed_Then_ItsBarkIsTurnedAndAnUprightLogsIsNot()
    {
        // The upright log's south face has the picture's top edge at the cell's top: v runs 1 to 0 up the face. A log lying along X has it turned: v changes along x.
        var up = SouthQuad(Mesh(Alone(BlockId.OakLog, BlockState.Log.Pack(LogAxis.Y))));
        var lie = SouthQuad(Mesh(Alone(BlockId.OakLog, BlockState.Log.Pack(LogAxis.X))));
        Assert.True(up.Where(v => v.Y > 5.5f).All(v => v.V < up.Where(w => w.Y < 5.5f).Min(w => w.V) + 1e-4f), "upright: v follows y");
        Assert.True(lie.GroupBy(v => v.Y).All(g => g.Select(v => v.V).Distinct().Count() > 1), "lying: v changes along x on one row");
        Assert.True(up.GroupBy(v => v.Y).All(g => g.Select(v => v.V).Distinct().Count() == 1), "upright: v is the same along a row");
    }

    [Fact]
    public void Given_AShapedBlockInAChunkOfCubes_When_TheChunkIsChecked_Then_ItIsNeverBuried()
    {
        var blocks = new StatedBlocks();
        for (var x = -1; x <= 16; x++)
        {
            for (var y = -1; y <= 16; y++)
            {
                for (var z = -1; z <= 16; z++)
                {
                    blocks.Set(x, y, z, BlockId.Stone);
                }
            }
        }

        Assert.True(ChunkMesher.IsBuried(blocks, new VoxelChunkCoord(0, 0, 0), VoxelChunk.Volume, ChunkMesher.KindBit(BlockId.Stone)));
        Assert.False(ChunkMesher.IsBuried(blocks, new VoxelChunkCoord(0, 0, 0), VoxelChunk.Volume, ChunkMesher.KindBit(BlockId.Stone) | ChunkMesher.KindBit(BlockId.OakSlab)));
    }

    [Fact]
    public void Given_TheOakBlocks_When_Asked_Then_NoneIsTransparentAndOnlyTheLogIsACube()
    {
        foreach (var id in new[] { BlockId.OakStairs, BlockId.OakSlab, BlockId.OakFence, BlockId.OakFenceGate, BlockId.OakDoor, BlockId.OakTrapdoor })
        {
            Assert.Equal(BlockShape.Shaped, ChunkMesher.ShapeOf(id));
            Assert.False(ChunkMesher.IsOpaqueCube(id));
        }

        Assert.Equal(BlockShape.Cube, ChunkMesher.ShapeOf(BlockId.OakLog));
        Assert.True(ChunkMesher.IsOpaqueCube(BlockId.OakLog));
    }

    [Fact]
    public void Given_ACubeAgainstShapedBlocks_When_FaceVisibleIsAsked_Then_OnlyAFullCoverHidesIt()
    {
        Assert.False(ChunkMesher.FaceVisible(BlockId.Stone, BlockId.OakSlab, BlockState.Slab.Pack(SlabKind.Double), BlockFace.East));
        Assert.True(ChunkMesher.FaceVisible(BlockId.Stone, BlockId.OakSlab, BlockState.Slab.Pack(SlabKind.Bottom), BlockFace.East)); // the slab's west side is half a face
        Assert.False(ChunkMesher.FaceVisible(BlockId.Stone, BlockId.OakSlab, BlockState.Slab.Pack(SlabKind.Bottom), BlockFace.Up)); // looking up at it from below: the stone's up face meets the slab's down face, a full one
        Assert.True(ChunkMesher.FaceVisible(BlockId.Stone, BlockId.OakFence, 0, BlockFace.East));
    }

    [Fact]
    public void Given_TheStatesInAGrid_When_MeshedThroughASnapshot_Then_TheyReachTheMesher()
    {
        var grid = new VoxelGrid(48, 48, 48);
        grid.SetBlock(20, 20, 20, BlockId.OakSlab, BlockState.Slab.Pack(SlabKind.Top));
        var snapshot = ChunkSnapshot.Capture(grid, new VoxelChunkCoord(1, 1, 1))!;
        var meshes = ChunkMesher.Build(snapshot, 1, 1, 1);
        var viaGrid = ChunkMesher.Build(new GridBlockSource(grid), 1, 1, 1);

        Assert.Equal(6, meshes.Opaque.FaceCount);
        Assert.All(meshes.Opaque.Vertices.ToArray(), v => Assert.InRange(v.Y, 20.5f - 1e-4f, 21f + 1e-4f));
        Assert.Equal(meshes.Opaque.Vertices.ToArray(), viaGrid.Opaque.Vertices.ToArray());
    }

    [Fact]
    public void Given_TheFarView_When_ItReadsTheOakBlocks_Then_SlabsAndStairsAreFullPlanksTheLogIsATrunkAndTheThinOnesAreLeftOut()
    {
        Assert.Equal(BlockId.Planks, FarTileMesher.FarKind(BlockId.OakSlab));
        Assert.Equal(BlockId.Planks, FarTileMesher.FarKind(BlockId.OakStairs));
        Assert.Equal(BlockId.Trunk, FarTileMesher.FarKind(BlockId.OakLog));
        Assert.Equal(BlockId.Air, FarTileMesher.FarKind(BlockId.OakFence));
        Assert.Equal(BlockId.Air, FarTileMesher.FarKind(BlockId.OakFenceGate));
        Assert.Equal(BlockId.Air, FarTileMesher.FarKind(BlockId.OakDoor));
        Assert.Equal(BlockId.Air, FarTileMesher.FarKind(BlockId.OakTrapdoor));
        Assert.Equal(BlockId.Stone, FarTileMesher.FarKind(BlockId.Stone));
        Assert.Equal(BlockId.Water, FarTileMesher.FarKind(BlockId.Water));
    }

    [Fact]
    public void Given_TheOakBlocks_When_TheSkyIsAsked_Then_SlabsStairsFencesAndClosedTrapdoorsStopItAndDoorsAndOpenTrapdoorsDoNot()
    {
        Assert.True(SkyExposure.StopsSky(BlockId.OakSlab, 0));
        Assert.True(SkyExposure.StopsSky(BlockId.OakStairs, 0));
        Assert.True(SkyExposure.StopsSky(BlockId.OakFence, 0));
        Assert.True(SkyExposure.StopsSky(BlockId.OakFenceGate, 0));
        Assert.True(SkyExposure.StopsSky(BlockId.OakLog, 0));
        Assert.True(SkyExposure.StopsSky(BlockId.OakTrapdoor, BlockState.Trapdoor.Pack(Facing.North, false, false)));
        Assert.False(SkyExposure.StopsSky(BlockId.OakTrapdoor, BlockState.Trapdoor.Pack(Facing.North, false, true)));
        Assert.False(SkyExposure.StopsSky(BlockId.OakDoor, 0));
        Assert.True(SkyExposure.StopsSky(BlockId.Stone, 0));
        Assert.False(SkyExposure.StopsSky(BlockId.Leaves, 0));
    }

    [Fact]
    public void Given_TheDoorAndTrapdoorCells_When_TheAtlasIsMade_Then_TheyAreWorldCellsThatDifferFromPlanks()
    {
        foreach (var cell in new[] { BlockCell.OakDoorLower, BlockCell.OakDoorUpper, BlockCell.OakTrapdoor })
        {
            var (column, row) = ((int)cell % BlockAtlasLayout.Columns, (int)cell / BlockAtlasLayout.Columns);
            Assert.False(BlockAtlasLayout.IsUiOnly(column, row), cell.ToString());
            Assert.NotEqual(BlockArt.Pixels(BlockCell.Planks), BlockArt.Pixels(cell));
        }

        Assert.NotEqual(BlockArt.Pixels(BlockCell.OakDoorLower), BlockArt.Pixels(BlockCell.OakDoorUpper));
        Assert.Equal(BlockCell.OakDoorLower, BlockAtlasLayout.CellFor(BlockId.OakDoor, BlockFace.East));
        Assert.Equal(BlockCell.OakTrapdoor, BlockAtlasLayout.CellFor(BlockId.OakTrapdoor, BlockFace.Up));
    }

    [Fact]
    public void Given_TheBuildingShowcase_When_Placed_Then_EveryPieceReadsBackWithItsState()
    {
        var grid = new VoxelGrid(112, 48, 48);
        for (var x = 0; x < 112; x++)
        {
            for (var z = 0; z < 48; z++)
            {
                for (var y = 0; y < 10; y++)
                {
                    grid.SetBlock(x, y, z, BlockId.Stone);
                }
            }
        }

        var floor = BuildingShowcase.Place(grid, grid.HighestBlock, 8, 12);

        Assert.Equal(9, floor);
        Assert.Equal(BlockId.Grass, grid.GetBlock(8, floor, 12));
        foreach (var piece in BuildingShowcase.Pieces)
        {
            var (x, y, z) = (8 + piece.Dx, floor + 1 + piece.Dy, 12 + piece.Dz);
            Assert.Equal(piece.Block, grid.GetBlock(x, y, z));
            Assert.Equal(piece.State, grid.GetState(x, y, z));
        }

        // Every oak block and every state the plan names is in it: the three log axes, the eight stairs, the three slabs, the open and closed gate, the eight door cells and the four trapdoors.
        var pieces = BuildingShowcase.Pieces;
        Assert.Equal(3, pieces.Count(p => p.Block == BlockId.OakLog));
        Assert.Equal(8, pieces.Where(p => p.Block == BlockId.OakStairs).Select(p => p.State).Distinct().Count());
        Assert.Equal(3, pieces.Where(p => p.Block == BlockId.OakSlab).Select(p => p.State).Distinct().Count());
        Assert.Equal(2, pieces.Count(p => p.Block == BlockId.OakFenceGate));
        Assert.Equal(8, pieces.Count(p => p.Block == BlockId.OakDoor));
        Assert.Equal(4, pieces.Where(p => p.Block == BlockId.OakTrapdoor).Select(p => p.State).Distinct().Count());
        Assert.All(pieces.Where(p => p.Block != BlockId.Stone), p => Assert.True(BlockState.IsValid(p.Block, p.State), $"{p.Block} {p.State}"));
    }

    [Fact]
    public void Given_ShowcaseOptions_When_Parsed_Then_TheNameAndTheColumnAreRead()
    {
        Assert.True(LaunchOptions.TryParse(["--showcase", "building"], out var plain, out _));
        Assert.Equal("building", plain.Showcase);
        Assert.Null(plain.ShowcaseAt);

        Assert.True(LaunchOptions.TryParse(["--showcase", "building@230,-12"], out var placed, out _));
        Assert.Equal((230, -12), placed.ShowcaseAt);

        Assert.False(LaunchOptions.TryParse(["--showcase", "castle"], out _, out var error));
        Assert.Contains("building", error);
        Assert.True(LaunchOptions.TryParse(["--screenshot", "x.png"], out var none, out _));
        Assert.Null(none.Showcase);
    }
}
