using Vocaterra.Game.Core.Event;
using Vocaterra.Game.Core.Items;
using Vocaterra.Game.Core.Mathematics;
using Vocaterra.Game.Core.Simulation;
using Vocaterra.Game.Core.Tests.TestSupport;
using Vocaterra.Game.Core.Voxel;
using static Vocaterra.Game.Core.Tests.Voxel.VoxelTestSupport;

namespace Vocaterra.Game.Core.Tests.Simulation;

/// <summary>
/// The undergrowth plants as real blocks (G01): the ray picks them, holding interact clears grass, fern and reeds for nothing and picks a flower into the bag, a block placed aiming at one takes its cell, the
/// plant items place the plants from creative mode (on ground only), and a plant goes when its ground is taken away. The player stands at (32.5, 10, 32.5) facing north; the ground's top is y 9.
/// </summary>
public sealed class PlantTests
{
    private const int U = 4096;

    private static readonly ItemId TallGrassItem = Item("tall-grass");
    private static readonly ItemId FernItem = Item("fern");
    private static readonly ItemId ReedsItem = Item("reeds");
    private static readonly ItemId YellowFlowerItem = Item("yellow-flower");
    private static readonly ItemId WhiteFlowerItem = Item("white-flower");

    // A plant on the ground two blocks north of the player.
    private static readonly BlockPos Tuft = new(32, GroundTop + 1, 30);

    public static TheoryData<BlockId> Cleared => new() { BlockId.TallGrass, BlockId.Fern, BlockId.Reeds };

    public static TheoryData<BlockId, int> Flowers => new() { { BlockId.YellowFlower, 135 }, { BlockId.WhiteFlower, 136 } };

    public static TheoryData<int, BlockId> Items => new()
    {
        { 132, BlockId.TallGrass },
        { 133, BlockId.Fern },
        { 134, BlockId.Reeds },
        { 135, BlockId.YellowFlower },
        { 136, BlockId.WhiteFlower },
    };

    private static ItemId Item(string name) => TestItems.Catalogue.Find(name)!.Id;

    private static VoxelSimulation WithPlant(BlockId plant, BlockPos? at = null) => FlatSim(g => g.SetBlock((at ?? Tuft).X, (at ?? Tuft).Y, (at ?? Tuft).Z, plant));

    private static VoxelCommand Interact(BlockPos cell) => VoxelCommand.Interact(cell.X, cell.Y, cell.Z);

    private static BlockId BlockAt(VoxelSimulation sim, BlockPos cell) => sim.Grid.GetBlock(cell.X, cell.Y, cell.Z);

    // The look command that puts the crosshair on a point of the world (in blocks).
    private static VoxelCommand LookAt(VoxelSimulation sim, double x, double y, double z)
    {
        var (dx, dy, dz) = (x - (sim.Player.EyeX / (double)U), y - (sim.Player.EyeY / (double)U), z - (sim.Player.EyeZ / (double)U));
        var yaw = (int)Math.Round(Math.Atan2(dx, -dz) * Angles.StepsPerTurn / (2 * Math.PI));
        var pitch = (int)Math.Round(Math.Atan2(dy, Math.Sqrt((dx * dx) + (dz * dz))) * Angles.StepsPerTurn / (2 * Math.PI));
        return VoxelCommand.Look(Angles.Wrap(yaw), Angles.ClampPitch(pitch));
    }

    [Theory]
    [InlineData(BlockId.TallGrass)]
    [InlineData(BlockId.Fern)]
    [InlineData(BlockId.Reeds)]
    [InlineData(BlockId.YellowFlower)]
    [InlineData(BlockId.WhiteFlower)]
    public void Given_APlantOnTheGround_When_TheCrosshairIsOnIt_Then_TheRayHitsThePlantAndTheInteractRayToo(BlockId plant)
    {
        var sim = WithPlant(plant);

        sim.Step([LookAt(sim, Tuft.X + 0.5, Tuft.Y + 0.4, Tuft.Z + 0.5)]);

        var hit = sim.Target;
        Assert.NotNull(hit);
        Assert.Equal((Tuft, plant), (hit.Value.Block, hit.Value.Id));
        Assert.Equal(Tuft, hit.Value.Adjacent);
        Assert.Equal(Tuft, sim.InteractTarget!.Value.Block);
        Assert.Equal(Tuft, LiveVoxelInput.GatherFor(hit)); // the front-end sends Interact for it
    }

    [Fact]
    public void Given_APlantAndARayPassingBesideItsBox_When_TheRayIsCast_Then_ItGoesOnToTheGround()
    {
        var sim = WithPlant(BlockId.TallGrass);

        sim.Step([LookAt(sim, Tuft.X + 0.5, Tuft.Y, Tuft.Z + 0.95)]); // the near edge of the cell, outside the 3 to 13 sixteenths of the pick box

        Assert.Equal((new BlockPos(Tuft.X, GroundTop, Tuft.Z), BlockId.Stone), (sim.Target!.Value.Block, sim.Target.Value.Id));
    }

    [Theory]
    [InlineData(BlockId.Wheat)]
    [InlineData(BlockId.Loaves)]
    public void Given_DecorNobodyWorksOn_When_TheCrosshairIsOnIt_Then_TheRayLooksThroughIt(BlockId decor)
    {
        var sim = WithPlant(decor);

        sim.Step([LookAt(sim, Tuft.X + 0.5, Tuft.Y + 0.4, Tuft.Z + 0.5)]);

        Assert.Equal(BlockId.Stone, sim.Target!.Value.Id);
        Assert.Null(LiveVoxelInput.GatherFor(sim.Target));
    }

    [Theory]
    [MemberData(nameof(Cleared))]
    public void Given_GrassFernOrReeds_When_InteractIsHeld_Then_ItIsClearedInFourTicksAndNothingIsDropped(BlockId plant)
    {
        var sim = WithPlant(plant);
        Assert.Equal(BlockDefinition.PlantClearTicks, sim.GatherTicksOf(plant));

        for (var tick = 1; tick < BlockDefinition.PlantClearTicks; tick++)
        {
            sim.Step([Interact(Tuft)]);
            Assert.Equal(plant, BlockAt(sim, Tuft));
            Assert.Equal((tick, BlockDefinition.PlantClearTicks), (sim.Events.Single().Detail, sim.Events.Single().Amount)); // the bar's progress
        }

        sim.Step([Interact(Tuft)]);

        Assert.Equal(BlockId.Air, BlockAt(sim, Tuft));
        Assert.Equal([SimulationEventKind.GatherProgress, SimulationEventKind.BlockRemoved], sim.Events.Select(static e => e.Kind));
        Assert.Equal((int)plant, sim.Events.Single(static e => e.Kind == SimulationEventKind.BlockRemoved).Detail);
        Assert.All(sim.Inventory.Slots, static s => Assert.True(s.IsEmpty));
        Assert.Null(sim.GatherTarget);
    }

    [Theory]
    [MemberData(nameof(Flowers))]
    public void Given_AFlower_When_InteractIsHeld_Then_ItIsPickedIntoTheBag(BlockId flower, int item)
    {
        var sim = WithPlant(flower);
        Assert.Equal(BlockDefinition.FlowerPickTicks, sim.GatherTicksOf(flower));

        for (var tick = 1; tick < BlockDefinition.FlowerPickTicks; tick++)
        {
            sim.Step([Interact(Tuft)]);
            Assert.Equal(flower, BlockAt(sim, Tuft));
        }

        sim.Step([Interact(Tuft)]);

        Assert.Equal(BlockId.Air, BlockAt(sim, Tuft));
        Assert.Equal(1, sim.Inventory.Count((ItemId)item));
        Assert.Equal(
            [SimulationEventKind.GatherProgress, SimulationEventKind.BlockRemoved, SimulationEventKind.ItemPickedUp],
            sim.Events.Select(static e => e.Kind));
        var picked = sim.Events.Single(static e => e.Kind == SimulationEventKind.ItemPickedUp);
        Assert.Equal((item, 1), (picked.Detail, picked.Amount));
    }

    [Fact]
    public void Given_AFullBag_When_AFlowerIsHeld_Then_ItStaysAndIsHeldBack()
    {
        var sim = WithPlant(BlockId.YellowFlower);
        for (var slot = 0; slot < sim.Inventory.SlotCount; slot++)
        {
            sim.Inventory.SetSlot(slot, new ItemStack(ItemId.Wood, 99));
        }

        Run(sim, 30, Interact(Tuft));

        Assert.Equal(BlockId.YellowFlower, BlockAt(sim, Tuft));
        Assert.Equal(0, sim.Inventory.Count(YellowFlowerItem));
        Assert.DoesNotContain(sim.Events, static e => e.Kind == SimulationEventKind.BlockRemoved);
    }

    [Fact]
    public void Given_GrassAimedAt_When_ABlockIsPlaced_Then_ItLandsInTheGrassCell()
    {
        var sim = WithPlant(BlockId.TallGrass);
        sim.Inventory.Add(ItemId.Wood, 1);
        sim.Step([LookAt(sim, Tuft.X + 0.5, Tuft.Y + 0.4, Tuft.Z + 0.5)]);

        var placement = LiveVoxelInput.PlacementFor(new ItemStack(ItemId.Wood, 1), sim.Target);
        Assert.Equal(Tuft, placement!.Value.At);
        sim.Step([VoxelCommand.Place(placement.Value.Item, placement.Value.At.X, placement.Value.At.Y, placement.Value.At.Z)]);

        Assert.Equal(BlockId.OakLog, BlockAt(sim, Tuft));
        Assert.Equal(0, sim.Inventory.Count(ItemId.Wood));
    }

    [Fact]
    public void Given_AGrassTuftAimedAtOnItsUpperSide_When_StairsArePlacedThere_Then_TheyStandTheRightWayUp()
    {
        // G01: the crosshair is on the blades, high on a side of the pick box; the click counts as the top of the ground under them, not as the upper half of a side face (which would turn the stairs over).
        var sim = WithPlant(BlockId.TallGrass);
        var stairs = (ItemId)124;
        _ = sim.GrantItems(stairs, 1);
        sim.Step([LookAt(sim, Tuft.X + 0.5, Tuft.Y + 0.7, Tuft.Z + 0.9)]);
        var hit = sim.Target!.Value;
        Assert.Equal((Tuft, BlockId.TallGrass), (hit.Block, hit.Id));
        Assert.True(hit.HitY >= U / 2); // high on the box

        sim.Step([VoxelCommand.Place(stairs, Tuft.X, Tuft.Y, Tuft.Z)]);

        Assert.Equal(BlockId.OakStairs, BlockAt(sim, Tuft));
        Assert.False(BlockState.Stairs.UpsideDown(sim.Grid.GetState(Tuft.X, Tuft.Y, Tuft.Z)));
    }

    [Theory]
    [MemberData(nameof(Items))]
    public void Given_APlantItem_When_ItIsPlacedOnTheGround_Then_ThePlantStandsAndOneItemIsUsed(int item, BlockId plant)
    {
        var sim = FlatSim(g => g.SetBlock(Tuft.X, Tuft.Y - 1, Tuft.Z, BlockId.Grass)); // G02: every plant stands on grass (the reeds on sand too)
        _ = sim.GrantItems((ItemId)item, 3);

        sim.Step([VoxelCommand.Place((ItemId)item, Tuft.X, Tuft.Y, Tuft.Z)]);

        Assert.Equal(plant, BlockAt(sim, Tuft));
        Assert.Equal(2, sim.Inventory.Count((ItemId)item));
        var placed = Assert.Single(sim.Events, static e => e.Kind == SimulationEventKind.BlockPlaced);
        Assert.Equal(((int)plant, item), (placed.Detail, placed.Amount));
    }

    [Theory]
    [MemberData(nameof(Items))]
    public void Given_APlantItem_When_ItIsPlacedInTheAir_Then_ItIsRefusedForWantOfGround(int item, BlockId plant)
    {
        var sim = FlatSim(g => g.SetBlock(Tuft.X + 1, Tuft.Y, Tuft.Z, BlockId.Stone)); // a block next to the cell, so only the missing ground refuses it
        _ = sim.GrantItems((ItemId)item, 1);
        var floating = new BlockPos(Tuft.X, Tuft.Y + 2, Tuft.Z);

        sim.Step([VoxelCommand.Place((ItemId)item, floating.X, floating.Y, floating.Z)]);

        Assert.Equal(BlockId.Air, BlockAt(sim, floating));
        Assert.Equal(1, sim.Inventory.Count((ItemId)item));
        var refused = Assert.Single(sim.Events, static e => e.Kind == SimulationEventKind.BuildRefused);
        Assert.Equal(((int)PlaceRefusal.NoRoom), refused.Amount);
        Assert.NotEqual(BlockId.Air, plant);
    }

    [Fact]
    public void Given_APlantOnAPlant_When_AFlowerIsPlacedIntoItsCell_Then_TheFlowerTakesItsPlace()
    {
        var sim = FlatSim(g =>
        {
            g.SetBlock(Tuft.X, Tuft.Y - 1, Tuft.Z, BlockId.Grass);
            g.SetBlock(Tuft.X, Tuft.Y, Tuft.Z, BlockId.TallGrass);
        });
        _ = sim.GrantItems(WhiteFlowerItem, 1);

        sim.Step([VoxelCommand.Place(WhiteFlowerItem, Tuft.X, Tuft.Y, Tuft.Z)]);

        Assert.Equal(BlockId.WhiteFlower, BlockAt(sim, Tuft));
    }

    [Theory]
    [InlineData(BlockId.TallGrass)]
    [InlineData(BlockId.Fern)]
    [InlineData(BlockId.Reeds)]
    [InlineData(BlockId.YellowFlower)]
    [InlineData(BlockId.WhiteFlower)]
    [InlineData(BlockId.Wheat)]
    public void Given_APlant_When_TheBlockUnderItIsDug_Then_ThePlantGoesToo(BlockId plant)
    {
        var sim = WithPlant(plant);
        var ground = new BlockPos(Tuft.X, Tuft.Y - 1, Tuft.Z);
        sim.BreakAll = true;

        Run(sim, VoxelSimulation.BreakAllTicks, Interact(ground));

        Assert.Equal(BlockId.Air, BlockAt(sim, ground));
        Assert.Equal(BlockId.Air, BlockAt(sim, Tuft)); // not left hanging over the hole
        Assert.All(sim.Inventory.Slots, static s => Assert.True(s.IsEmpty)); // and nothing dropped
    }

    [Fact]
    public void Given_APlant_When_AnotherBlockUnderItChangesOrTheGroundIsReplacedBySolid_Then_ItStays()
    {
        var sim = WithPlant(BlockId.Fern);
        var ground = new BlockPos(Tuft.X, Tuft.Y - 1, Tuft.Z);

        sim.Grid.SetBlock(ground.X, ground.Y, ground.Z, BlockId.Dirt); // solid for solid
        sim.Grid.SetBlock(ground.X + 1, ground.Y, ground.Z, BlockId.Air); // the cell beside the ground
        sim.Grid.SetBlock(ground.X, ground.Y + 2, ground.Z, BlockId.Stone); // a block above

        Assert.Equal(BlockId.Fern, BlockAt(sim, Tuft));
    }

    [Theory]
    [MemberData(nameof(Items))]
    public void Given_ThePlantItems_When_TheTablesAreRead_Then_ThePlacedBlockIsTheirPlantAndNothingTakesItBack(int item, BlockId plant)
    {
        Assert.Equal(plant, BlockDefinition.PlacedBy((ItemId)item));
        Assert.Null(BlockDefinition.ItemFor(plant)); // a plant is cleared or picked, not taken back like an oak piece
        var definition = TestItems.Catalogue.Find((ItemId)item)!;
        Assert.Equal(BlockDefinition.Get(plant).Name, definition.Name);
        Assert.Equal(99, definition.MaxStack);
        Assert.True(definition.HasTag("placeable"));
        Assert.Equal(definition.Name, definition.Icon);
        Assert.Equal(BlockDefinition.Get(plant).Gatherable ? (ItemId?)(ItemId)item : null, BlockDefinition.Get(plant).Drop); // a flower picked is the flower item placed again
    }

    [Fact]
    public void Given_TheCatalogue_When_ThePlantItemsAreLooked_Then_TheyAreTheRowsFrom132()
    {
        Assert.Equal([TallGrassItem, FernItem, ReedsItem, YellowFlowerItem, WhiteFlowerItem], Enumerable.Range(132, 5).Select(static i => (ItemId)i));
    }
}
