using Vocaterra.Game.Core.Mathematics;
using Vocaterra.Game.Core.Physics;
using Vocaterra.Game.Core.Simulation;
using Vocaterra.Game.Core.Tests.TestSupport;
using Vocaterra.Game.Core.Tests.Voxel;
using Vocaterra.Game.Core.Voxel;
using Vocaterra.Game.Core.World;
using Vocaterra.Game.Core.World.Generation;
using Vocaterra.Game.Core.World.Layout;
using Xunit.Abstractions;

namespace Vocaterra.Game.Core.Tests.World.Generation;

/// <summary>The generated world (S13): the seed-42 golden (built and timed in <see cref="SceneBuildTimeTests"/>), determinism, the promises of the layout (the heights, the sites, the river, the trail) and the forest.</summary>
[Trait(TestSpeed.Trait, TestSpeed.Slow)]
public sealed class SceneTests(ITestOutputHelper output)
{
    private const ulong Seed = 42;

    /// <summary>The world digest of the bundle's route at seed 42 (its timing test is <see cref="SceneBuildTimeTests"/>).</summary>
    internal const string GoldenDigest = "069ac1bd879adf2a07ee5fcf4e0fb55b839d7cb051d6994c88ef97a90e34bb8e"; // ON05-06: inn path, solid door frames, level village street, ceiling lanterns, wild fruit, trail graded between the ledge and clearing edges. B20: no snow on the valley's ring (the snow rule and the snowLine field are gone: the tops that were snow are bare stone, as the rock line lays it); B11b: the strata of underground.json have more pockets (gravel, sand, dirt, larger granite and limestone, basalt in the slate), laid into the valley's buried stone only (the valley's surface is as it was); B08c: the pass road is one road (the gate at 318, five wide, a block up every second column to the rise at 332, no riser, and the surface of a path keeps its own height across a site's blend); B13: the strata, ores and caves of underground.json laid into the valley's buried stone (at least 8 blocks from any air, 16 from any water, clear of the sites, paths, props, village, pass and rockfall; the surface is as it was; the build is ValleyBuild.Build, the plain-stone valley is ValleyBuild.Bare); B08a: the pass through the east ring (a road of path blocks from the village to the east edge, cut through the ring as a graded cutting, the sites paso.gate, paso.rise, paso.foot, paso and paso.edge, and the rockfall heap with its rubble that closes it); Y08: the mountain ledge bare (no tent, chest, crate or ring), the inn's two-cell beds and its counter block; Y04: the inn and its inside, house3 moved to the south-east corner, the two meadows cleared of trees;  village-plan V04: the village grows; V10: the well's rim one block high; H07a: the falls, the rapids and the river mouth built at rest; H12: the banks a step over the shallow bed

    private const int Units = VoxelTestSupport.Units;

    [Fact]
    public void TheSceneIsBuiltFromAFixedChunkGrid()
    {
        var grid = VoxelTestSupport.BuildRoute(Seed).Grid;
        Assert.Equal((384, 128, 384), (grid.SizeX, grid.SizeY, grid.SizeZ));
        Assert.Equal((24, 8, 24), (grid.ChunksX, grid.ChunksY, grid.ChunksZ));
        Assert.Equal(4608, grid.Chunks.Count);
    }

    [Fact]
    public void TheValleysBuildLaysNoSnowBlockAnywhere()
    {
        // B20: the hand-made valley has no snow on its ring (the generated land round it has its own snow line).
        var grid = VoxelTestSupport.BuildRoute(Seed).Grid;
        var snow = 0;
        for (var x = 0; x < grid.SizeX; x++)
        {
            for (var z = 0; z < grid.SizeZ; z++)
            {
                for (var y = 0; y < grid.SizeY; y++)
                {
                    if (grid.PeekBlock(x, y, z) == BlockId.Snow)
                    {
                        snow++;
                    }
                }
            }
        }

        Assert.Equal(0, snow);
    }

    [Fact]
    public void TheSceneBuildsIdenticallyTwice()
    {
        // Two builds, not the test process's copies of one (VoxelTestSupport.BuildRoute): this is the builder's own determinism.
        var a = ValleyBuild.Build(VoxelTestSupport.RouteDraft, Seed);
        var b = ValleyBuild.Build(VoxelTestSupport.RouteDraft, Seed);
        Assert.Equal(a.Grid.ComputeDigestHex(), b.Grid.ComputeDigestHex());
        Assert.Equal(a.Spawn, b.Spawn);
        Assert.Equal(a.Npcs, b.Npcs);
        Assert.Equal(a.Points.Select(p => (p.Key, p.Value)), b.Points.Select(p => (p.Key, p.Value)));
        Assert.Equal(a.TreeCount, b.TreeCount);
    }

    [Fact]
    public void TheTestsCopyOfTheRouteIsAFreshBuildAndItsEditsStayInIt()
    {
        var fresh = ValleyBuild.Build(VoxelTestSupport.RouteDraft, Seed);
        var copy = VoxelTestSupport.BuildRoute(Seed);
        Assert.Equal(GoldenDigest, copy.Grid.ComputeDigestHex());
        Assert.Equal(fresh.Grid.ComputeDigestHex(), copy.Grid.ComputeDigestHex());
        Assert.Equal(fresh.Grid.EditCount, copy.Grid.EditCount);
        Assert.Equal(fresh.Grid.Chunks.Select(static c => c.Version), copy.Grid.Chunks.Select(static c => c.Version));
        Assert.Equal((fresh.Name, fresh.Seed, fresh.Spawn, fresh.TreeCount, fresh.PlantCount, fresh.WaterLevel), (copy.Name, copy.Seed, copy.Spawn, copy.TreeCount, copy.PlantCount, copy.WaterLevel));
        Assert.Equal(fresh.Npcs, copy.Npcs);
        Assert.Equal(fresh.Points.Select(p => (p.Key, p.Value)), copy.Points.Select(p => (p.Key, p.Value)));

        // A block placed in the copy is in no other copy, and Scene.Clone gives the same separation for any scene.
        var feet = copy.Spawn.Feet;
        Assert.True(copy.Grid.SetBlock(feet.X, feet.Y, feet.Z, BlockId.Stone));
        Assert.NotEqual(fresh.Grid.ComputeDigestHex(), copy.Grid.ComputeDigestHex());
        Assert.Equal(GoldenDigest, VoxelTestSupport.BuildRoute(Seed).Grid.ComputeDigestHex());
        var clone = fresh.Clone();
        Assert.True(clone.Grid.SetBlock(feet.X, feet.Y, feet.Z, BlockId.Stone));
        Assert.Equal(GoldenDigest, fresh.Grid.ComputeDigestHex());
        Assert.Equal(copy.Grid.ComputeDigestHex(), clone.Grid.ComputeDigestHex());
    }

    [Theory]
    [InlineData(7UL)]
    [InlineData(123456789UL)]
    public void AnotherSeedChangesTheLandAndNeverMovesASite(ulong seed)
    {
        var a = VoxelTestSupport.BuildRoute(Seed);
        var b = VoxelTestSupport.BuildRoute(seed);
        Assert.NotEqual(a.Grid.ComputeDigestHex(), b.Grid.ComputeDigestHex());
        Assert.NotEqual(a.TreeCount, b.TreeCount);

        // Every site, every named point, the NPCs and the spawn are where they were (and as high).
        Assert.Equal(a.Spawn, b.Spawn);
        Assert.Equal(a.Npcs, b.Npcs);
        Assert.Equal(a.Points.Select(p => (p.Key, p.Value)), b.Points.Select(p => (p.Key, p.Value)));

        // The level ground of the camps and the village, and everything built on it, is the same block for block.
        foreach (var name in new[] { "camp.player", "camp.ledge", "forest.clearing", "village" })
        {
            var site = VoxelTestSupport.RouteDraft.Site(name)!;
            for (var z = site.Z - site.Radius; z <= site.Z + site.Radius; z++)
            {
                for (var x = site.X - site.Radius; x <= site.X + site.Radius; x++)
                {
                    if (((x - site.X) * (x - site.X)) + ((z - site.Z) * (z - site.Z)) > site.Radius * site.Radius)
                    {
                        continue;
                    }

                    for (var y = (site.Y ?? 30) - 3; y <= (site.Y ?? 30) + 12; y++)
                    {
                        // The undergrowth on a site's meadow is the seed's (S14): it is not part of the site, which is the level ground and what is built on it.
                        var one = a.Grid.GetBlock(x, y, z);
                        var other = b.Grid.GetBlock(x, y, z);
                        Assert.True(one == other || (BlockDefinition.IsDecor(one) || one == BlockId.Air) && (BlockDefinition.IsDecor(other) || other == BlockId.Air), $"{name}: ({x}, {y}, {z}) differs between seed 42 and seed {seed}");
                    }
                }
            }
        }

        // The land elsewhere does change.
        var differing = 0;
        for (var z = 0; z < a.Grid.SizeZ; z += 3)
        {
            for (var x = 0; x < a.Grid.SizeX; x += 3)
            {
                if (a.Grid.HighestBlock(x, z) != b.Grid.HighestBlock(x, z))
                {
                    differing++;
                }
            }
        }

        Assert.True(differing > 2000, $"only {differing} sampled columns differ: two seeds should shape different hills and forests");
    }

    [Fact]
    public void TheMountainsHaveTheHeightsOfTheBrief()
    {
        var scene = VoxelTestSupport.BuildRoute(Seed);
        var grid = scene.Grid;
        var highest = 0;
        var stoneTops = 0;
        for (var z = 0; z < grid.SizeZ; z++)
        {
            for (var x = 0; x < grid.SizeX; x++)
            {
                if (grid.GetBlock(x, grid.HighestBlock(x, z), z) == BlockId.Water)
                {
                    continue; // the bed of the pond above the falls is sand, under water
                }

                var y = Ground(grid, x, z);
                highest = Math.Max(highest, y);
                var top = grid.GetBlock(x, y, z);
                if (y >= 86)
                {
                    stoneTops++;
                    Assert.True(top == BlockId.Stone, $"the ground at ({x}, {y}, {z}) is {top}, not bare stone");
                }
            }
        }

        output.WriteLine($"highest ground {highest}, columns of bare rock above 85: {stoneTops}");
        Assert.InRange(highest, 110, 125);
        Assert.True(stoneTops > 5000, "there are high rock faces");
    }

    [Fact]
    public void TheCampsAndTheVillageStandAtTheHeightsOfTheBrief()
    {
        var scene = VoxelTestSupport.BuildRoute(Seed);
        Assert.InRange(scene.Point("camp.player").Y, 65, 75);
        Assert.InRange(scene.Point("forest.clearing").Y, 30, 50); // ON06: Luna's clearing is where the old guide's camp stood
        Assert.InRange(scene.Point("village").Y, 30, 40);
        Assert.Equal(scene.Point("camp.player").Y + 1, scene.Spawn.Feet.Y);

        // The valley floor (the meadow round the village, Luna's clearing, her cottage and Mar's house) is at 30 to 45.
        foreach (var name in new[] { "forest.clearing", "village", "stall", "workbench", "signpost", "luna.cottage", "mar.house" })
        {
            Assert.InRange(scene.Point(name).Y, 30, 45);
        }

        // The spawn faces south-east, over the valley.
        Assert.Equal(Angles.FromDegrees(135), scene.Spawn.Yaw);
        Assert.Equal(scene.Point("camp.player").X, scene.Spawn.Feet.X);
        Assert.Equal(scene.Point("camp.player").Z, scene.Spawn.Feet.Z);
    }

    [Fact]
    public void TheNamedSitesAndNpcsSitWhereTheLayoutSaysTheyDo()
    {
        var scene = VoxelTestSupport.BuildRoute(Seed);
        var grid = scene.Grid;
        foreach (var name in new[] { "camp.player", "camp.ledge", "forest.clearing", "village", "stall", "river", "bridge", "lake", "waterfall", "trail", "workbench", "signpost", "house1", "house2", "house3", "bed.inn", "npc.innkeeper", "cottage.luna", "mar.house", "luna.cottage" })
        {
            Assert.True(scene.Points.ContainsKey(name), $"missing point {name}");
        }

        // ON05: every resident has a bed point, and ON06: the guide's camp (its point, its alias and its ring) is gone.
        foreach (var name in new[] { "bed.luna", "bed.mar", "bed.baker", "bed.smith", "bed.farmer", "bed.mayor", "bed.shopkeeper", "bed.innkeeper" })
        {
            Assert.True(scene.Points.ContainsKey(name), $"missing point {name}");
        }

        Assert.Contains(grid.GetBlock(scene.Point("forest.clearing").X, scene.Point("forest.clearing").Y, scene.Point("forest.clearing").Z), new[] { BlockId.Grass, BlockId.Path }); // the road starts at Luna's clearing
        Assert.Equal(BlockId.Water, grid.GetBlock(scene.Point("river").X, scene.Point("river").Y, scene.Point("river").Z));
        Assert.Equal(BlockId.Water, grid.GetBlock(scene.Point("lake").X, scene.Point("lake").Y, scene.Point("lake").Z));
        Assert.Equal(BlockId.Water, grid.GetBlock(scene.Point("waterfall").X, scene.Point("waterfall").Y, scene.Point("waterfall").Z));
        Assert.Equal(BlockId.Water, grid.GetBlock(scene.Point("bridge").X, scene.Point("bridge").Y, scene.Point("bridge").Z));
        Assert.Equal(BlockId.Bridge, grid.GetBlock(scene.Point("bridge").X, scene.Point("bridge").Y + 3, scene.Point("bridge").Z));
        Assert.Equal(BlockId.Path, grid.GetBlock(scene.Point("trail").X, scene.Point("trail").Y, scene.Point("trail").Z));
        Assert.Equal(BlockId.Stall, grid.GetBlock(scene.Point("stall").X, scene.Point("stall").Y + 1, scene.Point("stall").Z));
        Assert.Equal(BlockId.Table, grid.GetBlock(scene.Point("workbench").X, scene.Point("workbench").Y + 1, scene.Point("workbench").Z));
        Assert.Equal(BlockId.Sign, grid.GetBlock(scene.Point("signpost").X, scene.Point("signpost").Y + 3, scene.Point("signpost").Z));

        // Y08: the mountain's points (the ring, the tent, the chest) are gone; ON06: so are the guide's camp, its ring and its chest, and nothing stands in Luna's clearing.
        foreach (var gone in new[] { "firering.player", "tent", "chest.player", "firering", "chest.guide", "pergola", "camp.guide", "camp" })
        {
            Assert.False(scene.Points.ContainsKey(gone), $"{gone} is still a point");
        }

        // ON06: the workbench stands in the village now (crafting is introduced later, ON07).
        Assert.InRange(Distance(scene.Point("workbench"), scene.Point("village")), 1, 20);
        Assert.InRange(Distance(scene.Point("stall"), scene.Point("village")), 1, 20);

        Assert.Equal(["guide", "shopkeeper", "mayor", "fisher", "baker", "smith", "farmer", "innkeeper"], scene.Npcs.Select(n => n.Name)); // V10: the fisher stands at npc.fisher, facing the river
        Assert.Equal(scene.Point("npc.fisher"), scene.Npcs.Single(static n => n.Name == "fisher").Feet with { Y = scene.Point("npc.fisher").Y });
        Assert.Equal(scene.Point("npc.baker"), scene.Npcs.Single(static n => n.Name == "baker").Feet with { Y = scene.Point("npc.baker").Y }); // V11: the baker at npc.baker
        Assert.Equal(scene.Point("npc.smith"), scene.Npcs.Single(static n => n.Name == "smith").Feet with { Y = scene.Point("npc.smith").Y }); // V12: the smith at npc.smith
        Assert.Equal(scene.Point("npc.farmer"), scene.Npcs.Single(static n => n.Name == "farmer").Feet with { Y = scene.Point("npc.farmer").Y }); // and the farmer at npc.farmer
        Assert.Equal(scene.Point("npc.innkeeper"), scene.Npcs.Single(static n => n.Name == "innkeeper").Feet with { Y = scene.Point("npc.innkeeper").Y }); // Y06: the innkeeper behind the inn's counter at npc.innkeeper
        Assert.InRange(Distance(scene.Npc("guide").Feet, scene.Point("forest.clearing")), 0, 3); // Luna waits in the middle of her clearing, in sight of the trail
        Assert.InRange(Distance(scene.Npc("shopkeeper").Feet, scene.Point("village")), 0, 20);
        Assert.InRange(Distance(scene.Npc("mayor").Feet, scene.Point("village")), 0, 20);
        var places = scene.Npcs.Select(n => n.Feet).Append(scene.Spawn.Feet);
        foreach (var feet in places)
        {
            Assert.False(grid.IsSolid(feet.X, feet.Y, feet.Z));
            Assert.False(grid.IsSolid(feet.X, feet.Y + 1, feet.Z));
            Assert.True(grid.IsSolid(feet.X, feet.Y - 1, feet.Z));
        }

        var counts = CountBlocks(grid);
        Assert.True(counts[BlockId.BerryBush] >= 20, "the wild clusters (ON05) leave plenty of fruit to find"); // no fixed bushes stand at the guide's camp any more (ON06)
        // ON05: the floors, doors and signs follow the layout: every house has its floor (width x depth, 5 x 5 unless it says) and a two-block doorway, and the stamps add their planks (the bakery's stair and upper floor).
        var layout = VoxelTestSupport.RouteDraft;
        var houses = layout.Props.Where(static p => p.Type == "house").ToList();
        var stampPlanks = layout.Props.Where(static p => p.Type == "stamp").Sum(p => layout.Stamps[p.Stamp!].Layers.Sum(layer => layer.Sum(row => row.Count(c => layout.Stamps[p.Stamp!].Legend.TryGetValue(c, out var block) && block == BlockId.Planks))));
        Assert.Equal(10, houses.Count); // Pablo's, León's, Tomás's and the south-east house, the inn and Rosa's rooms, the bakery, the smithy, Luna's cottage and Mar's house (ON05)
        Assert.Equal(houses.Sum(static h => (h.Width > 0 ? h.Width : 5) * (h.Depth > 0 ? h.Depth : 5)) + stampPlanks, counts[BlockId.Planks]);
        Assert.Equal(houses.Count * 2, counts[BlockId.Door]); // a two-block doorway each
        Assert.Equal(3, counts[BlockId.Stall]); // the counter
        Assert.Equal(3 + layout.Props.Count(static p => p.Type == "block" && p.Block == BlockId.Sign), counts[BlockId.Sign]); // the post column of the signpost's three boards, and the shop signs of ON05
        Assert.Equal(5, counts[BlockId.SignTiendaA] + counts[BlockId.SignTiendaB] + counts[BlockId.SignRio] + counts[BlockId.SignMontanaA] + counts[BlockId.SignMontanaB]); // the names: two, one and two cells
        Assert.Equal(8, counts[BlockId.FireRing]); // one ring of eight stones, the smith's forge (V04; Y08 took the mountain ring and ON06 the guide's)
        Assert.True(TrunkBlocks(grid) > 10_000, "a dense forest has many trunk blocks");
    }

    [Fact]
    public void TheVillagesNewBuildingsStandOnItsLevelGroundInsideTheClearingAndOnNoOtherBuilding()
    {
        // village-plan V04: the levelled disc grows from 20 to 24 (its slope ends at 32, inside the clearing's 36); the bakery and its oven, the smithy and its
        // forge and the well stand on it, each on flat ground, on no column of the houses, the stall, the fences, the field, the tower or one another.
        var layout = VoxelTestSupport.RouteDraft;
        var scene = VoxelTestSupport.BuildRoute(Seed);
        var village = layout.Site("village")!;
        Assert.Equal((24, 8), (village.Radius, village.Blend));
        var clearing = layout.Trees.ClearingList.Single(static c => c.Site == "village");
        Assert.True(village.Radius + village.Blend <= clearing.Radius, "the slope of the levelled ground ends inside the clearing");

        var level = scene.Point("village").Y;
        var added = new[] { "bakery", "oven", "smithy", "forge", "well", "house.shopkeeper", "inn.quarters" }; // ON05 adds Pablo's house and Rosa's rooms
        var before = new[] { "house1", "house2", "house3", "stall", "tower", "field", "inn" };
        var footprints = layout.Props
            .Where(p => p.Type is "house" or "stall" or "stamp" or "fire_ring" or "field" or "fence_line"
                && ((p.X - village.X) * (p.X - village.X)) + ((p.Z - village.Z) * (p.Z - village.Z)) <= 32 * 32)
            .Select(p => (Name: p.Name ?? $"{p.Type} at ({p.X}, {p.Z})", Columns: Footprint(p, layout).ToHashSet()))
            .ToList();
        var fences = footprints.Where(static f => f.Name.StartsWith("fence_line", StringComparison.Ordinal)).ToList();
        Assert.Single(fences); // the village has one fence line left: ON05 moved the inn's rooms where the second stood
        foreach (var name in added)
        {
            var columns = footprints.Single(f => f.Name == name).Columns;
            foreach (var (x, z) in columns)
            {
                // On the level ground, so on flat ground: the floor or the ground of every column is at the village's height.
                Assert.True(((x - village.X) * (x - village.X)) + ((z - village.Z) * (z - village.Z)) <= village.Radius * village.Radius, $"{name}: ({x}, {z}) is off the levelled ground");
                Assert.True(scene.Grid.IsSolid(x, level, z) && scene.Grid.IsSolid(x, level - 1, z), $"{name}: ({x}, {z}) has no ground at the village's level {level}");
            }

            Assert.Equal(level, scene.Point(name).Y);
            foreach (var other in footprints.Where(f => f.Name != name && (before.Contains(f.Name) || added.Contains(f.Name))).Concat(fences))
            {
                Assert.False(columns.Overlaps(other.Columns), $"{name} stands on a column of {other.Name}");
            }
        }
    }

    [Fact]
    public void TheNewPeoplesStandPointsAreClearGroundAPlayerCanWalkTo()
    {
        // village-plan V04 adds the places where the fisher, the baker, the smith and the farmer will stand (their placements come with their lessons, V10 to
        // V12): each is dry ground with room for the feet and the head, as a placement needs, and the player can walk there from the village square.
        var scene = VoxelTestSupport.BuildRoute(Seed);
        var grid = scene.Grid;
        var village = scene.Point("village");
        var start = new BlockPos(village.X, village.Y + 1, village.Z);
        foreach (var name in new[] { "npc.baker", "npc.smith", "npc.farmer", "npc.fisher" })
        {
            var point = scene.Point(name);
            Assert.True(grid.IsSolid(point.X, point.Y, point.Z), $"{name}: no ground at {point}");
            Assert.NotEqual(BlockId.Water, grid.GetBlock(point.X, point.Y + 1, point.Z));
            Assert.False(grid.IsSolid(point.X, point.Y + 1, point.Z), $"{name}: the feet's cell is taken");
            Assert.False(grid.IsSolid(point.X, point.Y + 2, point.Z), $"{name}: the head's cell is taken");
            Assert.NotNull(WalkPath(grid, start, new BlockPos(point.X, point.Y + 1, point.Z)));
        }

        Assert.InRange(Distance(scene.Point("npc.fisher"), scene.Point("bridge.east")), 2, 5); // on the bridge's east landing
        foreach (var name in new[] { "npc.baker", "npc.smith", "npc.farmer" })
        {
            Assert.InRange(Distance(scene.Point(name), village), 0, 20);
        }
    }

    [Fact]
    public void TheRiverRunsDownhillFromTheWaterfallThroughTheValleyIntoTheLake()
    {
        var scene = VoxelTestSupport.BuildRoute(Seed);
        var grid = scene.Grid;
        var layout = VoxelTestSupport.RouteDraft;
        var surfaces = new List<int>();
        foreach (var (x, z) in layout.River!.Path)
        {
            var surface = WaterSurface(grid, x, z);
            Assert.True(surface > 0, $"no water at the river waypoint ({x}, {z})");
            surfaces.Add(surface);
        }

        output.WriteLine("river surface from the waterfall to the lake: " + string.Join(" ", surfaces));
        for (var i = 1; i < surfaces.Count; i++)
        {
            Assert.True(surfaces[i] <= surfaces[i - 1], $"the water runs uphill at waypoint {i}: {surfaces[i - 1]} then {surfaces[i]}");
        }

        Assert.True(surfaces[0] >= 40, "the river starts high, at the foot of the falls");
        Assert.True(surfaces[^1] <= layout.WaterLevel + 2, "the river ends in the lake");

        // The lake is level at the world's water level; the waterfall is a sheet of water from the plateau's lip down to the pool.
        var lake = scene.Point("lake");
        Assert.Equal(layout.WaterLevel, WaterSurface(grid, lake.X, lake.Z));
        var fall = scene.Point("waterfall");
        Assert.Equal(layout.Waterfall!.Top, fall.Y);
        var waterBlocks = Enumerable.Range(0, grid.SizeY).Count(y => grid.GetBlock(fall.X, y, fall.Z) == BlockId.Water);
        Assert.True(waterBlocks >= 40, $"the falling water is {waterBlocks} blocks tall");
        Assert.Equal(BlockId.Water, grid.GetBlock(fall.X, fall.Y - 20, fall.Z));
    }

    [Fact]
    public void TheBridgeSpansTheRiverAndItsTwoLandingsAreLevel()
    {
        var scene = VoxelTestSupport.BuildRoute(Seed);
        var grid = scene.Grid;
        var west = scene.Point("bridge.west");
        var east = scene.Point("bridge.east");
        Assert.Equal(west.Y, east.Y);
        var deck = west.Y;
        var bridge = scene.Point("bridge");
        var decks = 0;
        for (var x = west.X; x <= east.X; x++)
        {
            if (grid.GetBlock(x, deck, bridge.Z) == BlockId.Bridge)
            {
                decks++;
            }
        }

        Assert.Equal(BlockId.Bridge, grid.GetBlock(bridge.X, deck, bridge.Z));
        Assert.Equal(BlockId.Water, grid.GetBlock(bridge.X, bridge.Y, bridge.Z)); // the river runs under the middle of the deck
        Assert.True(deck - bridge.Y >= 2, "the deck stands above the water");

        Assert.InRange(decks, 5, 13);
        Assert.Equal(BlockId.Path, grid.GetBlock(west.X, deck, bridge.Z));
        Assert.Equal(BlockId.Path, grid.GetBlock(east.X, deck, bridge.Z));
    }

    [Theory]
    [InlineData(42UL)]
    [InlineData(920749448UL)]
    public void TheRoadIsLevelAcrossItsFullWidthFromTheBridgeToTheSquare(ulong seed)
    {
        var layout = VoxelTestSupport.RouteDraft;
        var terrain = TerrainGenerator.Generate(layout, seed);
        var bridge = layout.Site("bridge.east")!;
        var square = layout.Site("village")!;
        for (var x = bridge.X; x <= square.X; x++)
        {
            var width = 0;
            for (var z = bridge.Z - 2; z <= square.Z + 2; z++)
            {
                var column = (z * terrain.SizeX) + x;
                if ((terrain.Flags[column] & Terrain.PathFlag) != 0)
                {
                    Assert.Equal(bridge.Y, terrain.Height[column]);
                    width++;
                }
            }

            Assert.True(width >= 3, $"Only {width} road cells at x={x}");
        }
    }

    [Fact]
    public void TheTrailDescendsAtMostOneBlockPerStepAllTheWayIntoTheClearing()
    {
        var layout = VoxelTestSupport.RouteDraft;
        var terrain = TerrainGenerator.Generate(layout, Seed);
        var trail = layout.Paths.Single(static p => p.Name == "trail");
        var ledge = layout.Site(trail.From)!;
        var clearing = layout.Site(trail.To)!;
        var from = (ledge.X, ledge.Z);
        var previous = terrain.Height[(from.Z * terrain.SizeX) + from.X];
        foreach (var (x, z) in trail.Via.Append((clearing.X, clearing.Z)))
        {
            var dx = x - from.X;
            var dz = z - from.Z;
            var steps = Math.Max(Math.Abs(dx), Math.Abs(dz));
            for (var i = 1; i <= steps; i++)
            {
                var column = from.X + (int)Math.Round(dx * (double)i / steps);
                var row = from.Z + (int)Math.Round(dz * (double)i / steps);
                var height = terrain.Height[(row * terrain.SizeX) + column];
                Assert.InRange(previous - height, 0, 1);
                previous = height;
            }

            from = (x, z);
        }
    }

    [Fact]
    public void ThePlayerCanWalkTheTrailAndTheRoadFromTheCampToTheVillageAndBackToTheRiver()
    {
        // Pathfind on the grid (a feet cell with head room, a solid cell under it, steps of up to one block up and three down, and no wading: water is
        // closed) from waypoint to waypoint of the layout's trail and road, then drive the real body along the cells. The bridge is the only dry way over.
        var scene = VoxelTestSupport.BuildRoute(Seed);
        var grid = scene.Grid;
        var layout = VoxelTestSupport.RouteDraft;
        var waypoints = new List<(int X, int Z)> { (scene.Spawn.Feet.X, scene.Spawn.Feet.Z) };
        foreach (var path in layout.Paths.Where(static p => p.Name is "trail" or "road" or "village.road")) // the walk ends at the village; the pass road (B08a) is walked in PassTests
        {
            waypoints.AddRange(path.Via);
            var to = layout.Site(path.To)!;
            waypoints.Add((to.X, to.Z));
        }

        var sim = VoxelSimulation.Create(scene, TestItems.Catalogue);
        var crossed = false;
        var totalCells = 0;
        for (var i = 1; i < waypoints.Count; i++)
        {
            var from = sim.Player.FeetBlock;
            var target = new BlockPos(waypoints[i].X, FeetAt(grid, waypoints[i].X, waypoints[i].Z), waypoints[i].Z);
            var path = WalkPath(grid, from, target);
            Assert.True(path is not null, $"no way from {from} to the waypoint {target}");
            totalCells += path.Count;
            crossed |= path.Any(p => grid.GetBlock(p.X, p.Y - 1, p.Z) == BlockId.Bridge);
            foreach (var cell in path.Skip(1))
            {
                var goalX = (cell.X * Units) + (Units / 2);
                var goalZ = (cell.Z * Units) + (Units / 2);
                var reached = false;
                for (var tick = 0; tick < 240 && !reached; tick++)
                {
                    var dx = Math.Sign(goalX - sim.Player.CenterX) * (Math.Abs(goalX - sim.Player.CenterX) > 200 ? 1 : 0);
                    var dz = Math.Sign(goalZ - sim.Player.CenterZ) * (Math.Abs(goalZ - sim.Player.CenterZ) > 200 ? 1 : 0);
                    reached = dx == 0 && dz == 0;
                    if (!reached)
                    {
                        sim.Step([VoxelCommand.Move(dx, dz)]);
                    }
                }

                Assert.True(reached, $"the body never reached {cell} (at {sim.Player.FeetBlock})");
            }
        }

        output.WriteLine($"walked {totalCells} cells from the camp to the village, over the bridge: {crossed}");
        Assert.True(crossed, "the road crosses the river by the bridge");
        var village = scene.Point("village");
        Assert.True(Math.Abs(sim.Player.FeetBlock.X - village.X) <= 2 && Math.Abs(sim.Player.FeetBlock.Z - village.Z) <= 2, $"the walk ended at {sim.Player.FeetBlock}");
        Assert.True(sim.Player.Grounded);
    }

    [Fact]
    public void TheWalkingTimesAtTheBodysSpeedFitTheBrief()
    {
        // Straight-line length of each leg of the layout at the body's walking speed (294 units a tick), the way the brief's targets are given.
        var layout = VoxelTestSupport.RouteDraft;
        double Seconds(PathSpec path)
        {
            var points = new List<(int X, int Z)> { (layout.Site(path.From)!.X, layout.Site(path.From)!.Z) };
            points.AddRange(path.Via);
            points.Add((layout.Site(path.To)!.X, layout.Site(path.To)!.Z));
            double length = 0;
            for (var i = 1; i < points.Count; i++)
            {
                var dx = points[i].X - points[i - 1].X;
                var dz = points[i].Z - points[i - 1].Z;
                length += Math.Sqrt((dx * dx) + (dz * dz));
            }

            return length / ((double)VoxelPhysics.WalkSpeed * VoxelPhysics.TicksPerSecond / Units);
        }

        var trail = Seconds(layout.Paths.Single(p => p.Name == "trail"));
        var road = layout.Paths.Where(static p => p.Name is "road" or "village.road").Sum(Seconds);
        output.WriteLine($"camp.player to forest.clearing by the trail: {trail:F1} s; forest.clearing to the village by the road: {road:F1} s");
        Assert.InRange(trail, 15, 35); // ON06: the descent is shorter, so the walk to Luna takes about twenty seconds
        Assert.InRange(road, 30, 60);

        // The village to the river: the stall to the nearest water, over the plaza and along the road, is 10 to 25 seconds' walk.
        var scene = VoxelTestSupport.BuildRoute(Seed);
        var village = scene.Point("village");
        var nearest = double.MaxValue;
        foreach (var (x, z) in layout.River!.Path)
        {
            nearest = Math.Min(nearest, Math.Sqrt(((x - village.X) * (x - village.X)) + ((z - village.Z) * (z - village.Z))) - layout.River.HalfWidth);
        }

        var toRiver = nearest / ((double)VoxelPhysics.WalkSpeed * VoxelPhysics.TicksPerSecond / Units);
        output.WriteLine($"the village to the nearest river water: {toRiver:F1} s");
        Assert.InRange(toRiver, 10, 25);
    }

    [Theory]
    [InlineData(42UL)]
    [InlineData(7UL)]
    [InlineData(123456789UL)]
    public void TreesNeverStandOnOrOverhangTheRoute(ulong seed)
    {
        var scene = VoxelTestSupport.BuildRoute(seed);
        var layout = VoxelTestSupport.RouteDraft;
        var grid = scene.Grid;
        Assert.True(scene.TreeCount > 1800, "the forest should be a forest");

        // The route: every path block, every column that holds a built block, and the named places. (The wild berry bushes of ON05 are no part of it: they grow in the woods, beside the trees.)
        var width = grid.SizeX;
        var route = new HashSet<int>();
        foreach (var kind in new[]
        {
            BlockId.Path, BlockId.Planks, BlockId.Door, BlockId.Table, BlockId.Torch, BlockId.Stall, BlockId.Roof, BlockId.Fence, BlockId.Wall, BlockId.FireRing,
            BlockId.Sign, BlockId.Bridge, BlockId.Timber, BlockId.Lantern, BlockId.Crate, BlockId.AwningRed, BlockId.AwningWhite,
            BlockId.Canvas, BlockId.Chest, BlockId.Farmland, BlockId.SignTiendaA, BlockId.SignRio, BlockId.SignMontanaA,
        })
        {
            foreach (var p in grid.BlocksOfKind(kind))
            {
                route.Add((p.Z * width) + p.X);
            }
        }

        route.Add((scene.Spawn.Feet.Z * width) + scene.Spawn.Feet.X);
        foreach (var n in scene.Npcs)
        {
            route.Add((n.Feet.Z * width) + n.Feet.X);
        }

        foreach (var p in scene.Points.Values)
        {
            route.Add((p.Z * width) + p.X);
        }

        Assert.True(route.Count > 800);
        var margin = layout.Trees.Margin;
        bool Near(int x, int z, int distance)
        {
            for (var dz = -distance; dz <= distance; dz++)
            {
                for (var dx = -distance; dx <= distance; dx++)
                {
                    if (route.Contains(((z + dz) * width) + x + dx))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        foreach (var trunk in AllTrunks(grid))
        {
            Assert.False(Near(trunk.X, trunk.Z, margin - 1), $"trunk at {trunk} is within {margin - 1} columns of the route");
        }

        var leaves = grid.BlocksOfKind(BlockId.Leaves);
        leaves.AddRange(grid.BlocksOfKind(BlockId.SpruceLeaves));
        leaves.AddRange(grid.BlocksOfKind(BlockId.BirchLeaves));
        foreach (var leaf in leaves)
        {
            Assert.False(Near(leaf.X, leaf.Z, margin - 3), $"leaves at {leaf} are on the route");
        }
    }

    [Theory]
    [InlineData(42UL)]
    [InlineData(7UL)]
    [InlineData(123456789UL)]
    [InlineData(1UL)]
    [InlineData(2026UL)]
    [InlineData(99UL)]
    public void WildBerryBushesKeepOffPathsDoorsPlotsAndBuildingsAndLunasClearingHasFruitAndWoodNearIt(ulong seed)
    {
        // ON05: the wild clusters grow in the woods and meadow edges, but never on or beside a path, a door, a building, a fence or the village, never on the two plots
        // the player buys, and the forest clearing where the journey starts has berries and trees to gather within reach on every seed.
        var layout = VoxelTestSupport.RouteDraft;
        var scene = VoxelTestSupport.BuildRoute(seed);
        var grid = scene.Grid;
        var propBushes = layout.Props.Where(static p => p.Type is "bush" or "berry_bush").Select(static p => (p.X, p.Z)).ToHashSet(); // the cottage's own bush is no wild one
        var wild = grid.BlocksOfKind(BlockId.BerryBush).Concat(grid.BlocksOfKind(BlockId.Bush)).Where(p => !propBushes.Contains((p.X, p.Z))).ToList();
        Assert.True(wild.Count > 100, $"seed {seed}: only {wild.Count} wild bushes");

        var built = new HashSet<(int X, int Z)>();
        foreach (var kind in new[] { BlockId.Path, BlockId.Door, BlockId.Planks, BlockId.Wall, BlockId.Roof, BlockId.Timber, BlockId.Fence, BlockId.Farmland, BlockId.Bridge, BlockId.FireRing, BlockId.Stall, BlockId.Sign })
        {
            foreach (var p in grid.BlocksOfKind(kind))
            {
                built.Add((p.X, p.Z));
            }
        }

        var village = layout.Site("village")!;
        var plots = new[] { "meadow.north", "meadow.south" }.Select(layout.Site).Select(static s => s!).ToList();
        foreach (var bush in wild)
        {
            for (var dz = -2; dz <= 2; dz++)
            {
                for (var dx = -2; dx <= 2; dx++)
                {
                    Assert.False(built.Contains((bush.X + dx, bush.Z + dz)), $"seed {seed}: the wild bush at {bush} stands within two columns of a path or a building");
                }
            }

            foreach (var plot in plots)
            {
                Assert.True(((bush.X - plot.X) * (bush.X - plot.X)) + ((bush.Z - plot.Z) * (bush.Z - plot.Z)) > 20 * 20, $"seed {seed}: the wild bush at {bush} stands on the plot {plot.Name}");
            }

            Assert.False(((bush.X - village.X) * (bush.X - village.X)) + ((bush.Z - village.Z) * (bush.Z - village.Z)) <= village.Radius * village.Radius, $"seed {seed}: the wild bush at {bush} stands in the village");
            Assert.True(grid.IsSolid(bush.X, bush.Y - 1, bush.Z), $"seed {seed}: the wild bush at {bush} has no ground");
        }

        // Fruit and wood within reach of the clearing: 6 berry bushes and 4 trunks between 8 and 26 blocks from Luna.
        var clearing = scene.Point("forest.clearing");
        bool Near(BlockPos p) => ((p.X - clearing.X) * (p.X - clearing.X)) + ((p.Z - clearing.Z) * (p.Z - clearing.Z)) is >= 64 and <= 676;
        Assert.True(grid.BlocksOfKind(BlockId.BerryBush).Count(Near) >= 6, $"seed {seed}: fewer than six berry bushes near the clearing");
        Assert.True(AllTrunks(grid).Count(Near) >= 4, $"seed {seed}: fewer than four trunks near the clearing");

        // Nothing stands in the clearing itself: the guide is in sight of the trail.
        var site = layout.Site("forest.clearing")!;
        foreach (var bush in grid.BlocksOfKind(BlockId.BerryBush).Concat(grid.BlocksOfKind(BlockId.Bush)).Concat(AllTrunks(grid)))
        {
            Assert.True(((bush.X - site.X) * (bush.X - site.X)) + ((bush.Z - site.Z) * (bush.Z - site.Z)) > site.Radius * site.Radius, $"seed {seed}: {bush} stands in the clearing");
        }
    }

    [Fact]
    public void TrunksKeepTheirSpacingAndTheForestIsDense()
    {
        var scene = VoxelTestSupport.BuildRoute(Seed);
        var grid = scene.Grid;
        var trunks = new HashSet<(int X, int Z)>();
        foreach (var p in AllTrunks(grid))
        {
            trunks.Add((p.X, p.Z));
        }

        Assert.Equal(scene.TreeCount + ExplicitTrees, trunks.Count); // the scatter's trees and the layout's own (the farmer's orchard, V04)
        var spacing = VoxelTestSupport.RouteDraft.Trees.Spacing;
        foreach (var (x, z) in trunks)
        {
            for (var dz = -(spacing - 1); dz <= spacing - 1; dz++)
            {
                for (var dx = -(spacing - 1); dx <= spacing - 1; dx++)
                {
                    Assert.False((dx != 0 || dz != 0) && trunks.Contains((x + dx, z + dz)), $"two trunks are closer than {spacing} columns at ({x}, {z})");
                }
            }
        }

        // The forest is dense on the valley floor: about one tree in twenty columns of grass at the least, and none above the tree line.
        var treeLine = VoxelTestSupport.RouteDraft.Trees.TreeLine;
        Assert.All(trunks, t => Assert.True(Ground(grid, t.X, t.Z) <= treeLine, $"a tree above the tree line at {t}"));
        var grassOnTheFloor = 0;
        for (var z = 0; z < grid.SizeZ; z++)
        {
            for (var x = 0; x < grid.SizeX; x++)
            {
                var y = Ground(grid, x, z);
                if (y <= 45 && grid.GetBlock(x, y, z) == BlockId.Grass)
                {
                    grassOnTheFloor++;
                }
            }
        }

        output.WriteLine($"{trunks.Count} trees over {grassOnTheFloor} columns of grass at or under 45");
        Assert.True(trunks.Count * 20 > grassOnTheFloor, "the valley floor is a dense forest");
    }

    [Fact]
    public void ALayoutThatPutsAPropOnUnevenGroundIsRejected()
    {
        var json = File.ReadAllText(VoxelTestSupport.RouteDraftPath())
            .Replace("\"props\": [", "\"props\": [ {\"type\": \"house\", \"site\": \"village\", \"dx\": 24, \"dz\": -3, \"width\": 5, \"depth\": 5, \"facing\": \"west\"},", StringComparison.Ordinal);
        var layout = SceneLayout.Parse(json);
        var error = Assert.Throws<SceneLayoutException>(() => ValleyBuild.Build(layout, Seed));
        Assert.Contains("flat", error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("{}", "schemaVersion")]
    [InlineData("not json", "not valid JSON")]
    [InlineData("{\"schemaVersion\": 1, \"name\": \"old\"}", "schemaVersion must be 2")]
    [InlineData("{\"schemaVersion\": 2, \"size\": {\"x\": 50, \"y\": 32, \"z\": 64}}", "multiple of 16")]
    public void MalformedLayoutsAreRejectedWithAMessage(string json, string fragment)
    {
        var error = Assert.Throws<SceneLayoutException>(() => SceneLayout.Parse(json));
        Assert.Contains(fragment, error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("\"site\": \"village\"", "\"site\": \"nowhere\"", "no site 'nowhere'")]
    [InlineData("\"mode\": \"grade\"", "\"mode\": \"sideways\"", "mode must be grade or follow")]
    [InlineData("\"block\": \"path\"", "\"block\": \"cheese\"", "unknown block 'cheese'")]
    public void ALayoutThatNamesWhatDoesNotExistIsRejected(string find, string replacement, string fragment)
    {
        var json = File.ReadAllText(VoxelTestSupport.RouteDraftPath()).Replace(find, replacement, StringComparison.Ordinal);
        var error = Assert.Throws<SceneLayoutException>(() => SceneLayout.Parse(json));
        Assert.Contains(fragment, error.Message, StringComparison.Ordinal);
    }

    // The columns a building of the layout stands on, as the builder lays it out (village-plan V04): a house, a stall or a field from its north-west corner with
    // its default size, a stamp as drawn and turned to its facing, a fire ring round its centre, a fence line along its axis.
    private static IEnumerable<(int X, int Z)> Footprint(PropSpec prop, SceneLayout layout)
    {
        var (x0, z0, width, depth) = prop.Type switch
        {
            "house" => (prop.X, prop.Z, prop.Width > 0 ? prop.Width : 5, prop.Depth > 0 ? prop.Depth : 5),
            "stall" => (prop.X, prop.Z, prop.Width > 0 ? prop.Width : 5, prop.Depth > 0 ? prop.Depth : 2),
            "field" => (prop.X, prop.Z, prop.Width > 0 ? prop.Width : 7, prop.Depth > 0 ? prop.Depth : 7),
            "fence_line" => (prop.X, prop.Z, prop.AlongZ ? 1 : prop.Length, prop.AlongZ ? prop.Length : 1),
            "fire_ring" => (prop.X - 1, prop.Z - 1, 3, 3),
            "stamp" => StampFootprint(prop, layout.Stamps[prop.Stamp!]),
            _ => (prop.X, prop.Z, 1, 1),
        };
        for (var z = z0; z < z0 + depth; z++)
        {
            for (var x = x0; x < x0 + width; x++)
            {
                yield return (x, z);
            }
        }
    }

    private static (int X, int Z, int Width, int Depth) StampFootprint(PropSpec prop, StampSpec stamp)
    {
        var drawnWidth = stamp.Layers.Max(static layer => layer.Count == 0 ? 0 : layer.Max(static row => row.Length));
        var drawnDepth = stamp.Layers.Max(static layer => layer.Count);
        return prop.Facing is Direction.East or Direction.West ? (prop.X, prop.Z, drawnDepth, drawnWidth) : (prop.X, prop.Z, drawnWidth, drawnDepth);
    }

    /// <summary>The trees the layout plants itself (<c>tree</c> props: the farmer's orchard, V04), which <see cref="Scene.TreeCount"/> does not count.</summary>
    internal static int ExplicitTrees => VoxelTestSupport.RouteDraft.Props.Count(static p => p.Type == "tree");

    /// <summary>The y of the top block of the ground in a column: the highest block that is not a tree, a roof or air.</summary>
    private static int Ground(VoxelGrid grid, int x, int z)
    {
        var y = grid.HighestBlock(x, z);
        while (y > 0 && IsNotGround(grid.GetBlock(x, y, z)))
        {
            y--;
        }

        return y;
    }

    // A tree of any species, the undergrowth (S14), a bush, water and air are on the ground, not the ground.
    private static bool IsNotGround(BlockId block) =>
        block is BlockId.Air or BlockId.Water or BlockId.Bush or BlockId.BerryBush
        || BlockDefinition.IsLeaves(block) || BlockDefinition.IsTrunk(block) || BlockDefinition.IsDecor(block);

    private static int TrunkBlocks(VoxelGrid grid) =>
        grid.BlocksOfKind(BlockId.Trunk).Count + grid.BlocksOfKind(BlockId.SpruceTrunk).Count + grid.BlocksOfKind(BlockId.BirchTrunk).Count;

    private static List<BlockPos> AllTrunks(VoxelGrid grid)
    {
        var trunks = grid.BlocksOfKind(BlockId.Trunk);
        trunks.AddRange(grid.BlocksOfKind(BlockId.SpruceTrunk));
        trunks.AddRange(grid.BlocksOfKind(BlockId.BirchTrunk));
        return trunks;
    }

    private static int WaterSurface(VoxelGrid grid, int x, int z)
    {
        for (var y = grid.SizeY - 1; y >= 0; y--)
        {
            if (grid.GetBlock(x, y, z) == BlockId.Water)
            {
                return y;
            }
        }

        return -1;
    }

    private static int FeetAt(VoxelGrid grid, int x, int z) => Ground(grid, x, z) + 1;

    private static double Distance(BlockPos a, BlockPos b) => Math.Sqrt(((a.X - b.X) * (double)(a.X - b.X)) + ((a.Z - b.Z) * (double)(a.Z - b.Z)));

    private static Dictionary<BlockId, int> CountBlocks(VoxelGrid grid)
    {
        var counts = Enum.GetValues<BlockId>().ToDictionary(b => b, _ => 0);
        foreach (var chunk in grid.Chunks)
        {
            if (chunk.IsEmpty)
            {
                continue;
            }

            foreach (var block in chunk.Blocks)
            {
                counts[block]++;
            }
        }

        return counts;
    }

    /// <summary>A breadth-first walk over feet cells; returns the cells from the start to the target, or null.</summary>
    private static List<BlockPos>? WalkPath(VoxelGrid grid, BlockPos start, BlockPos target)
    {
        var previous = new Dictionary<BlockPos, BlockPos>();
        var queue = new Queue<BlockPos>();
        queue.Enqueue(start);
        previous[start] = start;
        (int, int)[] steps = [(1, 0), (-1, 0), (0, 1), (0, -1)];
        while (queue.Count > 0)
        {
            var cell = queue.Dequeue();
            if (cell.X == target.X && cell.Z == target.Z)
            {
                var path = new List<BlockPos>();
                for (var c = cell; ; c = previous[c])
                {
                    path.Add(c);
                    if (c == start)
                    {
                        break;
                    }
                }

                path.Reverse();
                return path;
            }

            foreach (var (sx, sz) in steps)
            {
                for (var dy = 1; dy >= -3; dy--)
                {
                    var next = new BlockPos(cell.X + sx, cell.Y + dy, cell.Z + sz);
                    if (!CanStand(grid, next) || previous.ContainsKey(next))
                    {
                        continue;
                    }

                    var low = next.Y;
                    var high = Math.Max(next.Y + 1, cell.Y + 1);
                    var clear = Enumerable.Range(low, high - low + 1).All(y => !grid.IsSolid(next.X, y, next.Z))
                        && (dy <= 0 || !grid.IsSolid(cell.X, cell.Y + 2, cell.Z));
                    if (clear)
                    {
                        previous[next] = cell;
                        queue.Enqueue(next);
                        break;
                    }
                }
            }
        }

        return null;
    }

    private static bool CanStand(VoxelGrid grid, BlockPos feet) =>
        grid.InBounds(feet.X, feet.Y, feet.Z)
        && !grid.IsSolid(feet.X, feet.Y, feet.Z)
        && !grid.IsSolid(feet.X, feet.Y + 1, feet.Z)
        && grid.IsSolid(feet.X, feet.Y - 1, feet.Z)
        && grid.GetBlock(feet.X, feet.Y, feet.Z) != BlockId.Water
        && grid.GetBlock(feet.X, feet.Y + 1, feet.Z) != BlockId.Water;
}
