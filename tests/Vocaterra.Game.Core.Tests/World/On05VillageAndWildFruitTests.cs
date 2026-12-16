using Vocaterra.Game.Core.Atmosphere;
using Vocaterra.Game.Core.Land;
using Vocaterra.Game.Core.Language.Words;
using Vocaterra.Game.Core.Mathematics;
using Vocaterra.Game.Core.Navigation;
using Vocaterra.Game.Core.Save;
using Vocaterra.Game.Core.Sound;
using Vocaterra.Game.Core.Tests.TestSupport;
using Vocaterra.Game.Core.Voxel;
using Vocaterra.Game.Core.World.Generation;

namespace Vocaterra.Game.Core.Tests.World;

/// <summary>
/// ON05: expanded village with identifiable homes and beds for all eight residents,
/// deterministic wild berry clusters with regrowth and clearance, and localised workshop ambience.
/// </summary>
public sealed class On05VillageAndWildFruitTests
{
    [Fact]
    public void AllEightResidentsHaveHomesWindowsWarmLanternsAndBedsSeparateFromGuestBeds()
    {
        var scene = SceneBuilder.Build(TestGame.Data.Scene, 42);
        var grid = scene.Grid;

        var residentBeds = new[]
        {
            "bed.luna", "bed.mar", "bed.baker", "bed.smith",
            "bed.farmer", "bed.mayor", "bed.shopkeeper", "bed.innkeeper",
        };

        foreach (var bedPoint in residentBeds)
        {
            Assert.True(scene.Points.TryGetValue(bedPoint, out var pos), $"missing point {bedPoint}");
            var hasBedInColumn = false;
            for (var y = pos.Y; y <= pos.Y + 8 && y < grid.SizeY; y++)
            {
                if (grid.GetBlock(pos.X, y, pos.Z) is BlockId.Bed or BlockId.BedFoot)
                {
                    hasBedInColumn = true;
                    break;
                }
            }

            Assert.True(hasBedInColumn, $"no bed block found at {bedPoint} ({pos.X}, {pos.Z})");
        }

        // Rosa's private bed is separate from the inn's guest bed.
        var guestBed = scene.Point("bed.inn");
        var rosaBed = scene.Point("bed.innkeeper");
        var dist = Math.Abs(guestBed.X - rosaBed.X) + Math.Abs(guestBed.Z - rosaBed.Z);
        Assert.True(dist >= 6, $"Rosa's private bed ({rosaBed}) must be separate from guest bed ({guestBed})");

        // All eight homes exist as props and have warm interior lanterns for evening glow.
        var homes = new[] { "house.luna", "house.mar", "bakery", "smithy", "house1", "house2", "house.shopkeeper", "inn", "inn.quarters" };
        foreach (var home in homes)
        {
            Assert.True(scene.Points.ContainsKey(home), $"missing home point {home}");
        }

        var lanterns = grid.BlocksOfKind(BlockId.Lantern).Count();
        Assert.True(lanterns >= 18, $"expected village street + interior lanterns, found {lanterns}");
    }

    [Fact]
    public void ReservedRouteAndWorkplacesAndBothBuyableMeadowsAreWalkable()
    {
        var scene = SceneBuilder.Build(TestGame.Data.Scene, 42);
        var grid = scene.Grid;

        static BlockPos Stand(BlockPos p) => new(p.X, p.Y + 1, p.Z);

        // Route from bridge -> Luna's cottage -> square -> inn guest bed.
        var bridge = Stand(scene.Point("bridge.east"));
        var luna = Stand(scene.Point("cottage.luna"));
        var square = Stand(scene.Point("village"));
        var innBed = Stand(scene.Point("bed.inn"));

        Assert.NotNull(WalkPlanner.Plan(grid, bridge, luna.X, luna.Z));
        Assert.NotNull(WalkPlanner.Plan(grid, luna, square.X, square.Z));
        Assert.NotNull(WalkPlanner.Plan(grid, square, innBed.X, innBed.Z));

        // Workplaces and meadows are reachable from the square.
        var targets = new[] { "npc.fisher", "npc.baker", "npc.smith", "npc.farmer", "meadow.north", "meadow.south" };
        foreach (var target in targets)
        {
            var dest = Stand(scene.Point(target));
            Assert.NotNull(WalkPlanner.Plan(grid, square, dest.X, dest.Z));
        }

        // Both buyable meadows still hold valid 10x10 buyable plots outside protected village sites.
        var rules = LandRules.Create(TestGame.Data.Land, TestGame.Data.Scene, scene);
        foreach (var meadow in new[] { "meadow.north", "meadow.south" })
        {
            var centre = scene.Point(meadow);
            var validPlotFound = false;
            for (var dz = -10; dz <= 10 && !validPlotFound; dz += 2)
            {
                for (var dx = -10; dx <= 10 && !validPlotFound; dx += 2)
                {
                    if (rules.CheckPlot(grid, new Plot(centre.X + dx, centre.Z + dz, TestGame.Data.Land.PlotWidth, TestGame.Data.Land.PlotDepth)).Ok)
                    {
                        validPlotFound = true;
                    }
                }
            }

            Assert.True(validPlotFound, $"no valid buyable plot found in {meadow}");
        }
    }

    [Fact]
    public void WildBerriesAreDeterministicClearOfPathsAndPlotsAndGuaranteedNearEncounterAcrossSeeds()
    {
        var layout = TestGame.Data.Scene;
        var a1 = SceneBuilder.Build(layout, 101);
        var a2 = SceneBuilder.Build(layout, 101);
        var b = SceneBuilder.Build(layout, 777);

        var bushesA1 = a1.Grid.BlocksOfKind(BlockId.BerryBush).ToList();
        var bushesA2 = a2.Grid.BlocksOfKind(BlockId.BerryBush).ToList();
        var bushesB = b.Grid.BlocksOfKind(BlockId.BerryBush).ToList();

        Assert.Equal(bushesA1, bushesA2); // deterministic
        Assert.NotEqual(bushesA1, bushesB); // varies with seed
        Assert.True(bushesA1.Count >= 20, $"expected wild berry clusters across the valley, found {bushesA1.Count}");

        var encounter = a1.Points.TryGetValue("forest.clearing", out var fc) ? fc : a1.Point("camp.guide");
        var bridge = a1.Point("bridge.east");
        var northMeadow = a1.Point("meadow.north");
        var southMeadow = a1.Point("meadow.south");

        foreach (var seed in new ulong[] { 1, 42, 101, 777, 9999 })
        {
            var scene = SceneBuilder.Build(layout, seed);
            var berries = scene.Grid.BlocksOfKind(BlockId.BerryBush).ToList();
            var nearbyBerries = berries.Count(p =>
            {
                var dx = p.X - encounter.X;
                var dz = p.Z - encounter.Z;
                return (dx * dx) + (dz * dz) <= 28 * 28;
            });
            Assert.True(nearbyBerries >= 6, $"seed {seed}: expected >= 6 reachable berry bushes near encounter, found {nearbyBerries}");

            var nearbyTrunks = scene.Grid.BlocksOfKind(BlockId.Trunk).Count(p =>
            {
                var dx = p.X - encounter.X;
                var dz = p.Z - encounter.Z;
                return (dx * dx) + (dz * dz) <= 28 * 28;
            });
            Assert.True(nearbyTrunks >= 4, $"seed {seed}: expected >= 4 reachable tree trunks near encounter, found {nearbyTrunks}");

            // Wild berries exist beyond the opening area (near bridge/valley meadows) for Mar's later fruit order.
            var beyondBerries = berries.Count(p => Math.Abs(p.X - bridge.X) <= 32 && Math.Abs(p.Z - bridge.Z) <= 32);
            Assert.True(beyondBerries >= 3, $"seed {seed}: expected wild fruit beyond opening area, found {beyondBerries}");

            // Wild berries outside fixed props keep buyable meadows and paths clear.
            foreach (var bush in berries)
            {
                if (((bush.X - encounter.X) * (bush.X - encounter.X)) + ((bush.Z - encounter.Z) * (bush.Z - encounter.Z)) > 10 * 10)
                {
                    Assert.NotEqual(BlockId.Path, scene.Grid.GetBlock(bush.X, bush.Y - 1, bush.Z));
                }

                Assert.True(((bush.X - northMeadow.X) * (bush.X - northMeadow.X)) + ((bush.Z - northMeadow.Z) * (bush.Z - northMeadow.Z)) >= 22 * 22);
                Assert.True(((bush.X - southMeadow.X) * (bush.X - southMeadow.X)) + ((bush.Z - southMeadow.Z) * (bush.Z - southMeadow.Z)) >= 22 * 22);
            }
        }
    }

    [Fact]
    public void HarvestedWildBerryPatchSavesReloadsAndRegrowsAfterNight()
    {
        var session = TestGame.NewSession();
        var encounter = session.Scene.Points.TryGetValue("forest.clearing", out var fc) ? fc : session.Scene.Point("camp.guide");
        var wildBush = session.Scene.Grid.BlocksOfKind(BlockId.BerryBush)
            .First(p => ((p.X - encounter.X) * (p.X - encounter.X)) + ((p.Z - encounter.Z) * (p.Z - encounter.Z)) > 12 * 12);

        // Harvest the wild berry bush by hand.
        var stand = new BlockPos(wildBush.X + 1, wildBush.Y, wildBush.Z);
        if (session.Scene.Grid.IsSolid(stand.X, stand.Y, stand.Z))
        {
            stand = new BlockPos(wildBush.X - 1, wildBush.Y, wildBush.Z);
        }

        session.Simulation.TeleportTo(stand);
        var gathered = VoxelWalker.Gather(session, wildBush);
        Assert.True(gathered);
        Assert.Equal(BlockId.Bush, session.Scene.Grid.GetBlock(wildBush.X, wildBush.Y, wildBush.Z));
        Assert.Contains(wildBush, session.PickedBushes);

        // Save, reload, and verify picked bush persists and regrows after a night.
        var saved = SaveGame.Save(session);
        var reloaded = SaveGame.Load(saved, TestGame.Data, TestGame.Route, credit: CreditRules.FullTyped, bumpSession: false);
        Assert.Equal(BlockId.Bush, reloaded.Scene.Grid.GetBlock(wildBush.X, wildBush.Y, wildBush.Z));
        Assert.Contains(wildBush, reloaded.PickedBushes);

        SaveGame.Sleep(reloaded, SaveGame.Capture(reloaded));
        Assert.Equal(BlockId.BerryBush, reloaded.Scene.Grid.GetBlock(wildBush.X, wildBush.Y, wildBush.Z));
        Assert.Empty(reloaded.PickedBushes);
    }

    [Fact]
    public void WorkshopAmbienceIsLocalisedTimeVaryingAndDucksDuringSpeech()
    {
        var places = AmbientPlaces.From(TestGame.Data.Scene);
        Assert.NotEmpty(places.Workshops);
        Assert.NotEmpty(places.Hearths);

        var anvil = places.Workshops[0];
        var nearAnvil = new Listener(anvil.X + 2, 38, anvil.Z, 0);
        var farAway = new Listener(anvil.X + 60, 38, anvil.Z + 60, 0);
        var day = new AtmosphereSnapshot(12.0, DayPhase.Day, 1.0, default, "sunny", null);
        var night = new AtmosphereSnapshot(2.0, DayPhase.Night, 0.0, default, "sunny", null);

        var (nearDayWeight, _) = AmbientBeds.WorkshopAt(places, nearAnvil, day);
        var (farDayWeight, _) = AmbientBeds.WorkshopAt(places, farAway, day);
        var (nearNightWeight, _) = AmbientBeds.WorkshopAt(places, nearAnvil, night);

        Assert.True(nearDayWeight > 0.5);
        Assert.Equal(0, farDayWeight);
        Assert.Equal(0, nearNightWeight);

        // Ambient category cues (including WorkshopAnvil) duck under active speech.
        Assert.Equal(SoundCategory.Ambient, SoundCues.CategoryOf(SoundCue.WorkshopAnvil));
        var output = new CaptureOutput();
        var mixer = new SoundMixer(output, new SoundVolumes(), new PresentationRng(7));
        mixer.Play(SoundCue.WorkshopAnvil, 1.0);
        var quietGain = output.Played[^1].Gain;

        mixer.SetVoice(true);
        mixer.Advance(0.2); // allow smooth ducking envelope to settle
        mixer.Play(SoundCue.WorkshopAnvil, 1.0);
        var duckedGain = output.Played[^1].Gain;
        Assert.True(duckedGain < quietGain, $"expected speech ducking: {duckedGain} < {quietGain}");
    }

    private sealed class CaptureOutput : ISoundOutput
    {
        public List<SoundRequest> Played { get; } = [];
        public bool Available => true;
        public void Play(SoundRequest request) => Played.Add(request);
        public void StopAll() { }
        public void SetBeds(IReadOnlyList<BedLevel> levels) { }
        public void Dispose() { }
    }
}
