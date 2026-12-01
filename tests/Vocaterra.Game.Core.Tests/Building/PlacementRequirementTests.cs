using Vocaterra.Game.Core.Building;
using Vocaterra.Game.Core.Event;
using Vocaterra.Game.Core.Items;
using Vocaterra.Game.Core.Simulation;
using Vocaterra.Game.Core.Tests.TestSupport;
using Vocaterra.Game.Core.Voxel;
using static Vocaterra.Game.Core.Tests.Voxel.VoxelTestSupport;

namespace Vocaterra.Game.Core.Tests.Building;

/// <summary>
/// The placement requirements (G02): the small rules (solid below, on top of given kinds, all of several), the registry that gives each block its rule, the plants' ground (grass and flowers on grass, reeds on a bank),
/// and the simulation asking the registry for every block it places. The ground of the flat scene is stone to y 9; the cell above it is y 10, two blocks north of the player.
/// </summary>
public sealed class PlacementRequirementTests
{
    private static readonly BlockPos Cell = new(32, GroundTop + 1, 30);

    private static readonly BlockId[] GrassPlants = [BlockId.TallGrass, BlockId.Fern, BlockId.YellowFlower, BlockId.WhiteFlower];

    private static VoxelGrid GridWith(BlockId below)
    {
        var grid = new VoxelGrid(16, 16, 16);
        grid.SetBlock(Cell.X % 8, 3, Cell.Z % 8, below);
        return grid;
    }

    private static BlockPos Above => new(Cell.X % 8, 4, Cell.Z % 8);

    public static TheoryData<BlockId, BlockId> GrassPlantOnWrongGround
    {
        get
        {
            var data = new TheoryData<BlockId, BlockId>();
            foreach (var plant in GrassPlants)
            {
                foreach (var ground in new[] { BlockId.Dirt, BlockId.Stone, BlockId.Sand, BlockId.Path, BlockId.Farmland, BlockId.Gravel, BlockId.Snow, BlockId.Planks })
                {
                    data.Add(plant, ground);
                }
            }

            return data;
        }
    }

    // The sim, with the ground block of the cell's column set to what the test says.
    private static VoxelSimulation WithGround(BlockId ground) => FlatSim(g => g.SetBlock(Cell.X, GroundTop, Cell.Z, ground));

    private static PlaceRefusal? Place(VoxelSimulation sim, ItemId item, BlockPos cell)
    {
        _ = sim.GrantItems(item, 1);
        sim.Step([VoxelCommand.Place(item, cell.X, cell.Y, cell.Z)]);
        return sim.Events.Where(static e => e.Kind == SimulationEventKind.BuildRefused).Select(static e => (PlaceRefusal?)e.Amount).FirstOrDefault();
    }

    private static ItemId ItemOf(BlockId block) => TestItems.Catalogue.Find(BlockDefinition.Get(block).Name)!.Id;

    [Fact]
    public void Given_NoRequirement_When_Checked_Then_EveryCellDoes()
    {
        Assert.Null(PlacementRequirement.None.Check(GridWith(BlockId.Air), Above));
    }

    [Theory]
    [InlineData(BlockId.Stone, true)]
    [InlineData(BlockId.Grass, true)]
    [InlineData(BlockId.Air, false)]
    [InlineData(BlockId.Water, false)]
    [InlineData(BlockId.Torch, false)]
    [InlineData(BlockId.TallGrass, false)]
    public void Given_SolidBelow_When_Checked_Then_OnlyASolidBlockUnderTheCellDoes(BlockId below, bool allowed)
    {
        var refusal = PlacementRequirement.SolidBelow.Check(GridWith(below), Above);

        Assert.Equal(allowed ? null : PlaceRefusal.NoRoom, refusal);
    }

    [Fact]
    public void Given_SolidBelow_When_TheCellIsOnTheFloorOfTheWorld_Then_ItIsRefused()
    {
        Assert.Equal(PlaceRefusal.NoRoom, PlacementRequirement.SolidBelow.Check(GridWith(BlockId.Stone), new BlockPos(0, 0, 0)));
    }

    [Theory]
    [InlineData(BlockId.Grass, true)]
    [InlineData(BlockId.Sand, true)]
    [InlineData(BlockId.Dirt, false)]
    [InlineData(BlockId.Stone, false)]
    [InlineData(BlockId.Air, false)]
    public void Given_OnTopOfGrassAndSand_When_Checked_Then_OnlyThoseKindsDo(BlockId below, bool allowed)
    {
        var refusal = PlacementRequirement.OnTopOf(BlockId.Grass, BlockId.Sand).Check(GridWith(below), Above);

        Assert.Equal(allowed ? null : PlaceRefusal.WrongGround, refusal);
    }

    [Fact]
    public void Given_SeveralRules_When_AllOfIsChecked_Then_TheFirstThatFailsDecidesTheRefusal()
    {
        var rule = PlacementRequirement.AllOf(PlacementRequirement.SolidBelow, PlacementRequirement.OnTopOf(BlockId.Grass));

        Assert.Null(rule.Check(GridWith(BlockId.Grass), Above));
        Assert.Equal(PlaceRefusal.WrongGround, rule.Check(GridWith(BlockId.Stone), Above)); // solid, but not grass
        Assert.Equal(PlaceRefusal.NoRoom, rule.Check(GridWith(BlockId.Air), Above)); // nothing under it at all: the first rule says so
        Assert.Null(PlacementRequirement.AllOf().Check(GridWith(BlockId.Air), Above)); // no rule asks nothing
    }

    [Fact]
    public void Given_ACustomRule_When_ItIsUsed_Then_AnyRuleThatImplementsTheInterfaceComposes()
    {
        var rule = PlacementRequirement.AllOf(new NeverRule(), PlacementRequirement.None);

        Assert.Equal(PlaceRefusal.Occupied, rule.Check(GridWith(BlockId.Grass), Above));
    }

    private sealed class NeverRule : IPlacementRequirement
    {
        public PlaceRefusal? Check(IVoxelReader grid, BlockPos cell) => PlaceRefusal.Occupied;
    }

    [Fact]
    public void Given_TheGrassGround_When_ItIsListed_Then_ItIsTheKindsTheWorldSowsAndTheLayerDrawsOn()
    {
        // The scene sows grass, ferns and flowers on its grass top only, and the biome rows' undergrowth is sown on grass tops (sand rows have none): one kind.
        Assert.Equal([BlockId.Grass], GrassGround.Kinds);
        Assert.True(GrassGround.Contains(BlockId.Grass));
        Assert.All(Enum.GetValues<BlockId>().Where(static id => id != BlockId.Grass), static id => Assert.False(GrassGround.Contains(id)));
    }

    [Fact]
    public void Given_TheRegistry_When_AskedForEveryBlock_Then_OnlyThePlantsCarryARule()
    {
        foreach (var id in Enum.GetValues<BlockId>())
        {
            var rule = BlockRequirements.For(id);
            Assert.NotNull(rule);
            if (!BlockDefinition.IsRooted(id))
            {
                Assert.Same(PlacementRequirement.None, rule);
            }
            else
            {
                Assert.NotSame(PlacementRequirement.None, rule);
                Assert.Equal(PlaceRefusal.NoRoom, rule.Check(GridWith(BlockId.Air), Above)); // every plant, wheat too, needs a block under it
            }
        }
    }

    [Theory]
    [InlineData(BlockId.TallGrass)]
    [InlineData(BlockId.Fern)]
    [InlineData(BlockId.YellowFlower)]
    [InlineData(BlockId.WhiteFlower)]
    public void Given_GrassFernOrAFlower_When_PlacedOnGrass_Then_ItStandsAndAnItemIsUsed(BlockId plant)
    {
        var sim = WithGround(BlockId.Grass);

        Assert.Null(Place(sim, ItemOf(plant), Cell));

        Assert.Equal(plant, sim.Grid.GetBlock(Cell.X, Cell.Y, Cell.Z));
        Assert.Equal(0, sim.Inventory.Count(ItemOf(plant)));
    }

    [Theory]
    [MemberData(nameof(GrassPlantOnWrongGround))]
    public void Given_GrassFernOrAFlower_When_PlacedOnAnyOtherGround_Then_ItIsRefusedAsTheWrongGround(BlockId plant, BlockId ground)
    {
        var sim = WithGround(ground);

        var refusal = Place(sim, ItemOf(plant), Cell);

        Assert.Equal(PlaceRefusal.WrongGround, refusal);
        Assert.Equal(BlockId.Air, sim.Grid.GetBlock(Cell.X, Cell.Y, Cell.Z));
        Assert.Equal(1, sim.Inventory.Count(ItemOf(plant))); // nothing used up
    }

    [Theory]
    [InlineData(BlockId.Grass)]
    [InlineData(BlockId.Sand)]
    public void Given_Reeds_When_PlacedOnGrassOrSand_Then_TheyStand(BlockId ground)
    {
        var sim = WithGround(ground);

        Assert.Null(Place(sim, ItemOf(BlockId.Reeds), Cell));

        Assert.Equal(BlockId.Reeds, sim.Grid.GetBlock(Cell.X, Cell.Y, Cell.Z));
    }

    [Theory]
    [InlineData(BlockId.Dirt)]
    [InlineData(BlockId.Stone)]
    [InlineData(BlockId.Path)]
    [InlineData(BlockId.Gravel)]
    [InlineData(BlockId.Planks)]
    public void Given_Reeds_When_PlacedOnAnyOtherGround_Then_TheyAreRefusedAsTheWrongGround(BlockId ground)
    {
        var sim = WithGround(ground);

        Assert.Equal(PlaceRefusal.WrongGround, Place(sim, ItemOf(BlockId.Reeds), Cell));
        Assert.Equal(BlockId.Air, sim.Grid.GetBlock(Cell.X, Cell.Y, Cell.Z));
    }

    [Theory]
    [InlineData(BlockId.TallGrass)]
    [InlineData(BlockId.Reeds)]
    [InlineData(BlockId.WhiteFlower)]
    public void Given_APlant_When_PlacedInTheAirOverNothing_Then_ItIsRefusedForWantOfAGroundBlockNotForItsKind(BlockId plant)
    {
        var sim = FlatSim(g => g.SetBlock(Cell.X + 1, Cell.Y, Cell.Z, BlockId.Stone)); // a block beside the cell, so only the missing ground refuses it
        var floating = Cell with { Y = Cell.Y + 2 };

        Assert.Equal(PlaceRefusal.NoRoom, Place(sim, ItemOf(plant), floating));
    }

    [Fact]
    public void Given_AGrassPlantAlreadyThere_When_AnotherIsPlacedIntoItsCellOnGrass_Then_ItTakesThePlace()
    {
        var sim = FlatSim(g =>
        {
            g.SetBlock(Cell.X, GroundTop, Cell.Z, BlockId.Grass);
            g.SetBlock(Cell.X, Cell.Y, Cell.Z, BlockId.TallGrass);
        });

        Assert.Null(Place(sim, ItemOf(BlockId.WhiteFlower), Cell));

        Assert.Equal(BlockId.WhiteFlower, sim.Grid.GetBlock(Cell.X, Cell.Y, Cell.Z));
    }

    [Theory]
    [InlineData(BlockId.Grass)]
    [InlineData(BlockId.Dirt)]
    [InlineData(BlockId.Stone)]
    [InlineData(BlockId.Sand)]
    public void Given_EveryPlaceableItem_When_PlacedOnEachGround_Then_TheRegistrysAnswerDecidesItsPlants(BlockId ground)
    {
        // The registry is consulted for every block that is placed: a block it refuses is refused with its reason, a block it lets through never gets one of its reasons.
        var plantReasons = new[] { PlaceRefusal.NoRoom, PlaceRefusal.WrongGround };
        foreach (var item in TestItems.Catalogue.All.Select(static i => i.Id).Where(static id => BlockDefinition.PlacedBy(id) is not null))
        {
            var block = BlockDefinition.PlacedBy(item)!.Value;
            var sim = WithGround(ground);

            var refusal = Place(sim, item, Cell);

            var expected = BlockRequirements.For(block).Check(sim.Grid, Cell);
            if (expected is { } reason)
            {
                Assert.True(refusal == reason, $"{block} on {ground}: {refusal} is not {reason}");
            }
            else
            {
                Assert.True(refusal is null || !plantReasons.Contains(refusal.Value), $"{block} on {ground} was refused as {refusal}");
            }
        }
    }
}
