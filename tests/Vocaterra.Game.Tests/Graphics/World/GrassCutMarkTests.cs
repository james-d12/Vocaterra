using Vocaterra.Game.Core.Voxel;
using Vocaterra.Game.Graphics.World;

namespace Vocaterra.Game.Tests.Graphics.World;

/// <summary>
/// The decorative grass layer and the cut mark (G02): a top whose tuft the player cleared carries the mark in its state byte and the layer builds none there; a world with no states reads no marks; the one rule the
/// layer is drawn by is the rule the simulation is told (<see cref="GrassMesher.IsDrawn"/>), and the core's grass ground is the list the layer draws on.
/// </summary>
public sealed class GrassCutMarkTests
{
    private static readonly GrassBiomes Data = GrassBiomes.Shipped;

    private static GrassLayerOptions Options(float cap = 1f, Func<int, int, string?>? biomeAt = null) => new(cap, Data, biomeAt, null, LightBand.Day, false);

    // A chunk of grass at y 5 over dirt, in a real grid (so the mesher reads it as the game does: through a snapshot that copies the states).
    private static VoxelGrid Meadow()
    {
        var grid = new VoxelGrid(48, 48, 48);
        for (var x = 0; x < 16; x++)
        {
            for (var z = 0; z < 16; z++)
            {
                grid.SetBlock(x, 4, z, BlockId.Dirt);
                grid.SetBlock(x, 5, z, BlockId.Grass);
            }
        }

        return grid;
    }

    private static GrassMesh? Layer(VoxelGrid grid, float cap = 1f)
    {
        var snapshot = ChunkSnapshot.Capture(grid, new VoxelChunkCoord(0, 0, 0))!;
        return GrassMesher.Build(snapshot, 0, 0, 0, Options(cap));
    }

    private static int Tufts(GrassMesh? layer) => (layer?.Quads ?? 0) / 2;

    [Fact]
    public void Given_AGrassTopWithTheCutMark_When_TheLayerIsBuilt_Then_ItHoldsNoTuftThereAndEveryOtherTopKeepsItsOwn()
    {
        var grid = Meadow();
        var before = Layer(grid)!;
        Assert.Equal(256, Tufts(before)); // the unplaced weight is 1: a tuft on every one of the 256 columns

        grid.SetBlock(7, 5, 7, BlockId.Grass, BlockState.Grass.CutMark);
        grid.SetBlock(8, 5, 7, BlockId.Grass, BlockState.Grass.CutMark);
        var after = Layer(grid)!;

        Assert.Equal(254, Tufts(after));
        var vertices = after.Mesh.Vertices.ToArray();
        Assert.DoesNotContain(vertices, static v => (int)MathF.Floor(v.X) is 7 or 8 && (int)MathF.Floor(v.Z) == 7);
        Assert.Contains(vertices, static v => (int)MathF.Floor(v.X) == 6 && (int)MathF.Floor(v.Z) == 7); // the cell beside is untouched
    }

    [Fact]
    public void Given_TheCutMarkSetAndThenDroppedByANewBlock_When_TheLayerIsBuilt_Then_TheTuftIsBackOnlyOnNewGrass()
    {
        var grid = Meadow();
        grid.SetBlock(3, 5, 3, BlockId.Grass, BlockState.Grass.CutMark);
        Assert.Equal(255, Tufts(Layer(grid)));

        grid.SetBlock(3, 5, 3, BlockId.Grass); // written again with no state: the grass is new
        Assert.Equal(256, Tufts(Layer(grid)));
    }

    [Fact]
    public void Given_AChangeOfTheMarkAlone_When_TheChunkIsRead_Then_ItsVersionMovesSoTheLayerIsBuiltAgain()
    {
        var grid = Meadow();
        _ = grid.TryGetChunk(new VoxelChunkCoord(0, 0, 0), out var chunk);
        var version = chunk!.Version;

        Assert.True(grid.SetBlock(5, 5, 5, BlockId.Grass, BlockState.Grass.CutMark));

        Assert.NotEqual(version, chunk.Version); // the renderer's tracker meshes (and builds the grass layer of) a chunk whose version moved
    }

    [Fact]
    public void Given_ASourceThatHoldsNoStates_When_TheLayerIsBuilt_Then_NoMarkIsRead()
    {
        var map = new MapBlocks().Fill(0, 0, 0, 15, 4, 15, BlockId.Dirt).Fill(0, 5, 0, 15, 5, 15, BlockId.Grass);

        var layer = GrassMesher.Build(map, 0, 0, 0, Options())!;

        Assert.Equal(256, Tufts(layer));
    }

    [Fact]
    public void Given_ACap_When_TheLayerAndTheRuleAreAsked_Then_TheTuftsBuiltAreExactlyTheCellsTheRuleSays()
    {
        var map = new MapBlocks().Fill(0, 0, 0, 15, 4, 15, BlockId.Dirt).Fill(0, 5, 0, 15, 5, 15, BlockId.Grass);
        string? Biome(int x, int z) => x < 8 ? "plains" : z < 8 ? "taiga" : "desert"; // three weights in one chunk
        foreach (var cap in new[] { 0.4f, 0.7f, 1f })
        {
            var layer = GrassMesher.Build(map, 0, 0, 0, Options(cap, Biome))!;
            foreach (var slider in new[] { 0.1f, 0.3f, 0.5f, 0.8f, 1f })
            {
                var tiers = GrassMesher.TiersShown(slider);
                var drawn = Enumerable.Range(0, GrassMesher.Quadrants).Sum(q => layer.QuadsIn(q, tiers)) / 2;
                var rule = 0;
                for (var x = 0; x < 16; x++)
                {
                    for (var z = 0; z < 16; z++)
                    {
                        var weight = GrassMesher.WeightAt(Data, Biome, x, z);
                        rule += GrassMesher.IsDrawn(x, 5, z, weight, cap, slider) ? 1 : 0;
                    }
                }

                Assert.Equal(rule, drawn);
            }
        }
    }

    [Fact]
    public void Given_ASliderAtZeroOrACapOfZeroOrAWeightOfZero_When_TheRuleIsAsked_Then_NoTuftIsDrawn()
    {
        Assert.False(GrassMesher.IsDrawn(3, 5, 4, 1f, 1f, 0f));
        Assert.False(GrassMesher.IsDrawn(3, 5, 4, 1f, 0f, 1f));
        Assert.False(GrassMesher.IsDrawn(3, 5, 4, 0f, 1f, 1f));
    }

    [Fact]
    public void Given_TheCoresGrassGround_When_ComparedWithTheLayersTops_Then_TheyAreTheSameKinds()
    {
        foreach (var id in Enum.GetValues<BlockId>())
        {
            Assert.Equal(GrassGround.Contains(id), Data.IsTop(id));
        }
    }
}
