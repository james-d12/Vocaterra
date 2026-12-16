using Vocaterra.Game.Core.Language.Words;
using Vocaterra.Game.Core.Needs;
using Vocaterra.Game.Core.Save;
using Vocaterra.Game.Core.Session;
using Vocaterra.Game.Core.Tests.Land;
using Vocaterra.Game.Core.Tests.TestSupport;
using Vocaterra.Game.Core.Voxel;
using Vocaterra.Game.Core.World;

namespace Vocaterra.Game.Core.Tests.Save;

/// <summary>Save version 9 (8 added the sleep entry, Y02): the lodging given, the place last slept at and the places made in play survive a save, a load and a sleep; an older version is refused.</summary>
public sealed class SleepEntrySaveTests
{
    private const string OtherBundle = "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef";

    private static Scene Pristine(ulong seed = TestGame.Seed) => TestGame.Route(seed);

    // ON06: Luna's ring is gone; the fire a player sleeps at is the ring of the camp they set up on their plot (Y12), lit with a torch on its rim.
    private static VoxelSession LitCamp()
    {
        var session = CampRig.Owner();
        _ = CampRig.Place(session);
        CampRig.Light(session);
        return session;
    }

    private static BlockPos Ring(VoxelSession session) => session.Camp!.Fire;

    // Where the shipped game wakes a player before any sleep: the forest recovery point.
    private static BlockPos Recovery(VoxelSession session) => session.Scene.Point(LunaJourney.ClearingPoint);

    private static SleepPlace Bed(string id, BlockPos cell, string access = SleepPlaceSpec.AccessAlways) => new(id, null, cell, SleepPlaceSpec.KindBed, 2, 2, access);

    // A cell far from the recovery point, on the scene's points.
    private static BlockPos FarCell(VoxelSession session)
    {
        var from = Recovery(session);
        return session.Scene.Points.Values.OrderByDescending(p => (((long)p.X - from.X) * ((long)p.X - from.X)) + (((long)p.Z - from.Z) * ((long)p.Z - from.Z))).First();
    }

    private static VoxelSession Reload(VoxelSession session, bool migrate = false, string? bundle = null)
    {
        var document = SaveGame.Capture(session);
        if (bundle is not null)
        {
            document = document with { BundleHash = bundle };
        }

        return SaveGame.Load(SaveGame.Serialize(document), TestGame.Data, Pristine, credit: CreditRules.FullTyped, bumpSession: false, migrate: migrate);
    }

    private static void Sleep(VoxelSession session, bool collapse = false) => SaveGame.Sleep(session, SaveGame.Capture(session), collapse);

    [Fact]
    public void GivenAGameWithNoLodgingNoLastPlaceAndNoPlaceMade_When_ItIsCaptured_Then_NoSleepEntryIsWritten()
    {
        var session = TestGame.NewSession();

        var document = SaveGame.Capture(session);

        Assert.Null(document.Systems!.Sleep);
        Assert.DoesNotContain("\"sleep\":{", SaveGame.Serialize(document), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenASaveWithoutTheEntry_When_ItLoads_Then_ThereIsNoLodgingNoLastPlaceAndNoPlaceMade()
    {
        var session = TestGame.NewSession();
        session.LodgingGiven = true;
        session.LastSleepPlace = new LastSleepSave("inn.bed");
        session.SleepPlaces.Add(Bed("camp.1", FarCell(session)));
        var document = SaveGame.Capture(session);

        var loaded = SaveGame.Load(SaveGame.Serialize(document with { Systems = document.Systems! with { Sleep = null } }), TestGame.Data, Pristine, bumpSession: false);

        Assert.False(loaded.LodgingGiven);
        Assert.Null(loaded.LastSleepPlace);
        Assert.Empty(loaded.SleepPlaces.MadeInPlay);
        Assert.Equal(["forest.recovery", "inn.bed"], loaded.SleepPlaces.All.Select(static p => p.Id)); // the shipped places (Y04: the inn's bed too; ON06: the forest recovery point)
    }

    [Fact]
    public void GivenTheLodgingAlone_When_ItIsSavedAndLoaded_Then_ItComesBack()
    {
        var session = TestGame.NewSession();
        session.LodgingGiven = true;

        var loaded = Reload(session);

        Assert.Equal(new SleepSave(LodgingGiven: true), SaveGame.Capture(session).Systems!.Sleep);
        Assert.True(loaded.LodgingGiven);
        Assert.Null(loaded.LastSleepPlace);
        Assert.Empty(loaded.SleepPlaces.MadeInPlay);
    }

    [Fact]
    public void GivenALastAuthoredPlaceAlone_When_ItIsSavedAndLoaded_Then_ItsIdComesBackWithNoCell()
    {
        var session = TestGame.NewSession();
        session.LastSleepPlace = new LastSleepSave("inn.bed");

        var loaded = Reload(session);

        Assert.Equal(new LastSleepSave("inn.bed"), loaded.LastSleepPlace);
        Assert.False(loaded.LodgingGiven);
    }

    [Fact]
    public void GivenAPlaceMadeInPlayAlone_When_ItIsSavedAndLoaded_Then_ItIsInSleepPlacesAgainWithEverythingAddNeeds()
    {
        var session = TestGame.NewSession();
        var cell = FarCell(session);
        var made = new SleepPlace("camp.1", null, cell, SleepPlaceSpec.KindFire, 3, 4, SleepPlaceSpec.AccessLodging);
        session.SleepPlaces.Add(made);

        var loaded = Reload(session);

        Assert.Equal(made, Assert.Single(loaded.SleepPlaces.MadeInPlay));
        Assert.Equal(made, loaded.SleepPlaces.Find("camp.1"));
        Assert.Equal(3, loaded.SleepPlaces.All.Count); // the recovery point, the inn's bed and the place made
        Assert.Null(loaded.LastSleepPlace);
    }

    [Fact]
    public void GivenEveryPart_When_ItIsSavedAndLoadedTwice_Then_TheSaveIsTheSameAndThePartsComeBack()
    {
        var session = TestGame.NewSession();
        var cell = FarCell(session);
        session.LodgingGiven = true;
        session.SleepPlaces.Add(Bed("camp.1", cell));
        session.LastSleepPlace = new LastSleepSave("camp.1", cell.X, cell.Y, cell.Z);
        var first = System.Text.Json.JsonSerializer.Serialize(SaveGame.Capture(session).Systems!.Sleep);

        var loaded = Reload(session);

        Assert.Equal(first, System.Text.Json.JsonSerializer.Serialize(SaveGame.Capture(loaded).Systems!.Sleep));
        Assert.True(loaded.LodgingGiven);
        Assert.Equal(new LastSleepSave("camp.1", cell.X, cell.Y, cell.Z), loaded.LastSleepPlace);
        Assert.Equal("camp.1", Assert.Single(loaded.SleepPlaces.MadeInPlay).Id);
    }

    [Fact]
    public void GivenAPlayerAtTheLitFire_When_TheySleep_Then_TheFireIsTheLastPlaceAndTheNextSaveHoldsIt()
    {
        var session = LitCamp();
        session.Simulation.TeleportTo(Ring(session));

        Sleep(session);

        var ring = Ring(session);
        var expected = new LastSleepSave(VoxelSession.CampFirePlace, ring.X, ring.Y, ring.Z); // a place made in play: saved with its cell
        Assert.Equal(expected, session.LastSleepPlace);
        Assert.Equal(expected, SaveGame.Capture(session).Systems!.Sleep!.Last);
    }

    [Fact]
    public void GivenTheFixtureWithThePlayerAtTheForestClearing_When_ItLoadsAndTheAidSleeps_Then_ThereIsNoPlaceToSleepAtAndNoLastPlace()
    {
        var text = SaveFixture.Read("save-v16.json");
        Assert.Null(SaveGame.Parse(text).Systems!.Sleep); // recorded before any sleep, with no lodging
        var loaded = SaveGame.Load(text, TestGame.Data, Pristine, credit: CreditRules.FullTyped, bumpSession: false);
        Assert.False(loaded.AtSleepPlace); // the forest recovery point is no place to sleep at
        Assert.False(loaded.CanSleep);
        Assert.Null(loaded.LastSleepPlace);

        Sleep(loaded);

        Assert.Null(loaded.LastSleepPlace);
    }

    [Fact]
    public void GivenTheLodgingAndAPlaceMade_When_ThePlayerSleeps_Then_BothAreStillThereAfterTheSleep()
    {
        var session = TestGame.NewSession();
        var cell = FarCell(session);
        session.LodgingGiven = true;
        session.SleepPlaces.Add(Bed("camp.1", cell));
        session.Simulation.TeleportTo(cell);

        Sleep(session);

        Assert.True(session.LodgingGiven);
        Assert.Equal(new LastSleepSave("camp.1", cell.X, cell.Y, cell.Z), session.LastSleepPlace);
        Assert.Equal("camp.1", Assert.Single(session.SleepPlaces.MadeInPlay).Id);
    }

    [Fact]
    public void GivenALitFireAndAPlayerAwayFromIt_When_TheAidSleeps_Then_TheLastPlaceIsAsItWas()
    {
        var session = LitCamp();
        var ring = Ring(session);
        session.Simulation.TeleportTo(ring);
        Sleep(session);
        var slept = session.LastSleepPlace;
        session.Simulation.TeleportTo(new BlockPos(ring.X + 40, ring.Y, ring.Z));
        Assert.False(session.AtSleepPlace);

        Sleep(session); // the --sleep aid: a usable place exists, the player is at none

        Assert.NotNull(slept);
        Assert.Equal(slept, session.LastSleepPlace);
    }

    [Fact]
    public void GivenAPlayerAwayFromAnyPlaceWhoSleptNowhere_When_TheAidSleeps_Then_ThereIsStillNoLastPlace()
    {
        var session = LitCamp();
        var ring = Ring(session);
        session.Simulation.TeleportTo(new BlockPos(ring.X + 40, ring.Y, ring.Z));

        Sleep(session);

        Assert.Null(session.LastSleepPlace);
    }

    [Fact]
    public void GivenAPlayerAtTheFire_When_TheyCollapse_Then_TheLastPlaceIsAsItWas()
    {
        var session = LitCamp();
        session.Simulation.TeleportTo(Ring(session));

        Sleep(session, collapse: true);
        Assert.Null(session.LastSleepPlace);

        session.LastSleepPlace = new LastSleepSave("somewhere.else");
        Sleep(session, collapse: true);
        Assert.Equal(new LastSleepSave("somewhere.else"), session.LastSleepPlace);
    }

    [Fact]
    public void GivenASecondPlaceSleptAt_When_ThePlayerDies_Then_TheyWakeThereAndNotAtTheFire()
    {
        var session = TestGame.NewSession();
        var cell = FarCell(session);
        session.SleepPlaces.Add(Bed("camp.1", cell));
        session.Simulation.TeleportTo(cell);
        Sleep(session);

        Kill(session);

        Assert.Equal(1, session.DeathCount);
        var feet = session.Simulation.Player.FeetBlock;
        Assert.True(SleepPlaces.IsWithinReach(session.SleepPlaces.Find("camp.1")!, new BlockPos(feet.X, cell.Y, feet.Z)) || AcrossFrom(cell, feet) <= 5.01);
        Assert.True(AcrossFrom(cell, feet) < AcrossFrom(Recovery(session), feet));
    }

    [Fact]
    public void GivenTheLastPlaceIsGone_When_ThePlayerDies_Then_TheyWakeAtTheAuthoredWakePlace()
    {
        var session = TestGame.NewSession();
        var cell = FarCell(session);
        session.SleepPlaces.Add(Bed("camp.1", cell));
        session.Simulation.TeleportTo(cell);
        Sleep(session);
        _ = session.SleepPlaces.Remove("camp.1");

        Kill(session);

        var feet = session.Simulation.Player.FeetBlock;
        Assert.InRange(AcrossFrom(Recovery(session), feet), 2, 5);
    }

    [Fact]
    public void GivenNoSleepAtAll_When_ThePlayerDies_Then_TheyWakeAtTheAuthoredWakePlace()
    {
        var session = TestGame.NewSession();
        session.SleepPlaces.Add(Bed("camp.1", FarCell(session)));

        Kill(session);

        Assert.InRange(AcrossFrom(Recovery(session), session.Simulation.Player.FeetBlock), 2, 5);
    }

    [Fact]
    public void GivenAVersion7Save_When_ItIsParsed_Then_ItIsRefusedWithItsVersionAndTheOldestThatLoads()
    {
        var error = Assert.Throws<SaveException>(() => SaveGame.Parse("{\"format\":\"vocaterra-save\",\"version\":7}"));

        Assert.Contains("version 7", error.Message, StringComparison.Ordinal);
        Assert.Contains("loads is 16", error.Message, StringComparison.Ordinal);
        Assert.Equal(16, SaveGame.OldestReadableVersion);
        Assert.Equal(16, SaveGame.CurrentVersion);
    }

    [Fact]
    public void GivenAVersion8Save_When_ItIsParsed_Then_ItIsRefusedWithItsVersionAndTheOldestThatLoads()
    {
        var error = Assert.Throws<SaveException>(() => SaveGame.Parse("{\"format\":\"vocaterra-save\",\"version\":8}"));

        Assert.Contains("version 8", error.Message, StringComparison.Ordinal);
        Assert.Contains("loads is 16", error.Message, StringComparison.Ordinal);
        Assert.Contains("not migrated", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void GivenASaveOfTheCurrentVersionMadeIntoVersion8_When_ItLoads_Then_ItIsRefused()
    {
        var document = SaveGame.Capture(TestGame.NewSession()) with { Version = 8 };

        _ = Assert.Throws<SaveException>(() => SaveGame.Load(SaveGame.Serialize(document), TestGame.Data, Pristine));
    }

    [Fact]
    public void GivenASleepEntryOfAnotherBundle_When_ItIsMigrated_Then_TheLodgingAndPlacesMadeStayAndAGonePlaceIsLetGo()
    {
        var session = TestGame.NewSession();
        var cell = FarCell(session);
        session.LodgingGiven = true;
        session.SleepPlaces.Add(Bed("camp.1", cell));
        session.LastSleepPlace = new LastSleepSave("camp.1", cell.X, cell.Y, cell.Z);

        var kept = Reload(session, migrate: true, bundle: OtherBundle);
        Assert.True(kept.LodgingGiven);
        Assert.Equal("camp.1", kept.LastSleepPlace?.Id);
        Assert.Equal("camp.1", Assert.Single(kept.SleepPlaces.MadeInPlay).Id);

        session.SleepPlaces.Remove("camp.1");
        session.LastSleepPlace = new LastSleepSave("an-old-inn");
        session.SleepPlaces.Add(Bed("far.away", new BlockPos(100_000, 0, 0)));
        var dropped = Reload(session, migrate: true, bundle: OtherBundle);
        Assert.True(dropped.LodgingGiven);
        Assert.Null(dropped.LastSleepPlace);
        Assert.Empty(dropped.SleepPlaces.MadeInPlay);
        Assert.Contains("an-old-inn", dropped.Migration!.Find("place last slept at")!.Dropped);
    }

    [Fact]
    public void GivenAnAuthoredLastPlaceOfAnotherBundle_When_ItIsMigrated_Then_ItStaysWhileTheNewBundleHasIt()
    {
        var session = TestGame.NewSession();
        session.LastSleepPlace = new LastSleepSave("inn.bed");

        var loaded = Reload(session, migrate: true, bundle: OtherBundle);

        Assert.Equal(new LastSleepSave("inn.bed"), loaded.LastSleepPlace);
    }

    // The player dies of thirst, as DeathTests does it.
    private static void Kill(VoxelSession session)
    {
        session.SetNeed(NeedMeter.Thirst, 0);
        session.SetNeed(NeedMeter.Health, 0.25);
        for (var i = 0; i < 60; i++)
        {
            session.Step([]);
        }
    }

    private static double AcrossFrom(BlockPos a, BlockPos b) => Math.Sqrt((((long)a.X - b.X) * ((long)a.X - b.X)) + (((long)a.Z - b.Z) * ((long)a.Z - b.Z)));
}
