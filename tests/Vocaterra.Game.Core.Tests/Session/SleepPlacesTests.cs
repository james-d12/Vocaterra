using Vocaterra.Game.Core.Needs;
using Vocaterra.Game.Core.Session;
using Vocaterra.Game.Core.Tests.Land;
using Vocaterra.Game.Core.Tests.TestSupport;
using Vocaterra.Game.Core.Voxel;

namespace Vocaterra.Game.Core.Tests.Session;

/// <summary>The places the player can sleep at (Y01, ON06): the shipped forest recovery point (never a bed), a fire usable while a lit ring stands at it (the player's own camp), a bed by its access, and the places made while the game runs.</summary>
public sealed class SleepPlacesTests
{
    // The player's own camp on the plot they own (Y12): its ring is the only fire the shipped game sleeps at since ON06 removed Luna's.
    private static (VoxelSession Session, BlockPos Ring) CampWithRing()
    {
        var session = CampRig.Owner();
        var camp = CampRig.Place(session);
        _ = session.SleepPlaces.Remove(VoxelSession.CampBedPlace); // the bedroll beside the ring is a bed, usable cold: these tests are about the fire
        return (session, camp.Fire);
    }

    private static SleepPlace Bed(string id, string access, BlockPos cell) => new(id, null, cell, SleepPlaceSpec.KindBed, 2, 2, access);

    [Fact]
    public void GivenTheShippedBundle_WhenTheSessionStarts_ThenTheForestRecoveryPointIsTheFirstPlaceAndWakingNamesIt()
    {
        var session = TestGame.NewSession();

        Assert.Equal(["forest.recovery", "inn.bed"], session.SleepPlaces.All.Select(static p => p.Id));
        var place = session.SleepPlaces.All[0];
        Assert.Equal(("forest.recovery", LunaJourney.ClearingPoint, SleepPlaceSpec.KindRecovery, 5, 4), (place.Id, place.Point, place.Kind, place.RadiusBlocks, place.HeightBlocks));
        Assert.Equal(session.Scene.Point(LunaJourney.ClearingPoint), place.Cell);
        Assert.Same(place, session.SleepPlaces.WakeAt);
        Assert.False(session.SleepPlaces.IsUsable(place)); // a place to wake at, never one to sleep at
        Assert.False(session.CanSleep);
    }

    [Fact]
    public void GivenAColdRing_When_ItsTorchGoesOnTheRim_Then_TheFireBecomesUsableAndItGoesOutWithTheTorch()
    {
        var (session, ring) = CampWithRing();
        var place = session.SleepPlaces.Find(VoxelSession.CampFirePlace)!;
        Assert.False(session.SleepPlaces.IsUsable(place));
        Assert.False(session.SleepPlaces.AnyUsable);
        Assert.False(session.CanSleep);

        var rim = CampRig.Rim(session.Camp!);
        session.Scene.Grid.SetBlock(rim.X, rim.Y, rim.Z, BlockId.Torch);

        Assert.True(session.SleepPlaces.IsUsable(place));
        Assert.True(session.SleepPlaces.AnyUsable);
        Assert.True(session.CanSleep); // the --sleep aid, which checks no position

        session.Scene.Grid.SetBlock(rim.X, rim.Y, rim.Z, BlockId.Air);
        Assert.False(session.SleepPlaces.AnyUsable); // read from the world at the time of asking
        Assert.Equal(ring, place.Cell);
    }

    [Fact]
    public void GivenALitFire_When_ThePlayerStandsNearAndFar_Then_OnlyNearIsAtASleepPlace()
    {
        var (session, ring) = CampWithRing();
        CampRig.Light(session);

        session.Simulation.TeleportTo(new BlockPos(ring.X + 4, ring.Y, ring.Z));
        Assert.True(session.AtSleepPlace);
        Assert.Equal(VoxelSession.CampFirePlace, session.CurrentSleepPlace?.Id);

        session.Simulation.TeleportTo(new BlockPos(ring.X + 8, ring.Y, ring.Z));
        Assert.False(session.AtSleepPlace); // the reach across is four blocks (the camp fire's radius)

        session.Simulation.TeleportTo(new BlockPos(ring.X, ring.Y + 7, ring.Z));
        Assert.False(session.AtSleepPlace); // and three in height
    }

    [Fact]
    public void GivenAColdFire_When_ThePlayerStandsAtIt_Then_ItIsNoSleepPlace()
    {
        var (session, ring) = CampWithRing();
        session.Simulation.TeleportTo(new BlockPos(ring.X + 2, ring.Y, ring.Z));

        Assert.False(session.AtSleepPlace);
        Assert.Null(session.SleepPlaces.UsableAt(session.Simulation.Player.FeetBlock));
    }

    [Fact]
    public void GivenTheForestRecoveryPoint_When_ThePlayerStandsAtIt_Then_ItIsNoSleepPlaceAndNoBedIsLocked()
    {
        var session = TestGame.NewSession();
        session.Simulation.TeleportTo(session.Scene.Point(LunaJourney.ClearingPoint));

        Assert.False(session.AtSleepPlace);
        Assert.Null(session.SleepPlaces.UsableAt(session.Simulation.Player.FeetBlock));
        Assert.Null(session.SleepPlaces.LockedBedAt(session.Simulation.Player.FeetBlock));
    }

    [Fact]
    public void GivenABedWithEachAccess_When_LodgingIsGiven_Then_OnlyTheLodgingBedWaitsForIt()
    {
        var session = TestGame.NewSession();
        var cell = new BlockPos(10, 10, 10);
        session.SleepPlaces.Add(Bed("bed.free", SleepPlaceSpec.AccessAlways, cell));
        session.SleepPlaces.Add(Bed("bed.inn", SleepPlaceSpec.AccessLodging, new BlockPos(30, 10, 30)));

        Assert.True(session.SleepPlaces.IsUsable(session.SleepPlaces.Find("bed.free")!));
        Assert.False(session.SleepPlaces.IsUsable(session.SleepPlaces.Find("bed.inn")!));
        Assert.False(session.LodgingGiven);

        session.LodgingGiven = true;
        Assert.True(session.SleepPlaces.IsUsable(session.SleepPlaces.Find("bed.inn")!));
    }

    [Fact]
    public void GivenAPlaceMadeInPlay_When_ItIsAddedAndRemoved_Then_TheQuestionsFollow()
    {
        var session = TestGame.NewSession();
        var cell = new BlockPos(10, 10, 10);
        Assert.False(session.SleepPlaces.AnyUsable);

        session.SleepPlaces.Add(Bed("camp.made", SleepPlaceSpec.AccessAlways, cell));
        Assert.True(session.CanSleep);
        Assert.Null(session.SleepPlaces.UsableAt(new BlockPos(20, 10, 10)));
        Assert.Equal("camp.made", session.SleepPlaces.UsableAt(new BlockPos(11, 10, 11))?.Id);
        Assert.Equal("camp.made", session.SleepPlaces.NearestUsable(new BlockPos(90, 10, 90))?.Id);

        Assert.True(session.SleepPlaces.Remove("camp.made"));
        Assert.False(session.SleepPlaces.Remove("camp.made"));
        Assert.False(session.CanSleep);
    }

    [Fact]
    public void GivenSeveralUsablePlaces_When_TheArrowAsks_Then_TheNearestIsChosen()
    {
        var session = TestGame.NewSession();
        session.SleepPlaces.Add(Bed("far", SleepPlaceSpec.AccessAlways, new BlockPos(100, 10, 100)));
        session.SleepPlaces.Add(Bed("near", SleepPlaceSpec.AccessAlways, new BlockPos(12, 10, 10)));

        Assert.Equal("near", session.SleepPlaces.NearestUsable(new BlockPos(10, 10, 10))?.Id);
        Assert.Equal("far", session.SleepPlaces.NearestUsable(new BlockPos(98, 10, 100))?.Id);
    }

    [Fact]
    public void GivenAPlaceWhosePointTheSceneLacks_When_PlacesAreResolved_Then_ItIsLeftOut()
    {
        var scene = TestGame.Route();
        var specs = new[]
        {
            new SleepPlaceSpec("forest.recovery", LunaJourney.ClearingPoint, SleepPlaceSpec.KindRecovery, 5, 4, SleepPlaceSpec.AccessRecovery),
            new SleepPlaceSpec("ghost.bed", "nowhere.at.all", SleepPlaceSpec.KindBed, 2, 2, SleepPlaceSpec.AccessAlways),
        };

        var places = new SleepPlaces(specs, "ghost.bed", scene, new FireRings(scene), () => true);

        Assert.Equal(["forest.recovery"], places.All.Select(static p => p.Id).ToArray());
        Assert.Null(places.WakeAt);
    }

    [Fact]
    public void GivenALitFire_When_ThePlayerIsAwayFromIt_Then_TheCardOffersNoSleepButTheAidStillSleeps()
    {
        var (session, ring) = CampWithRing();
        CampRig.Light(session);
        session.Simulation.TeleportTo(new BlockPos(ring.X + 30, ring.Y, ring.Z));

        Assert.True(session.CanSleep);
        Assert.False(session.AtSleepPlace);
        Assert.False(SleepOffer.AtFire(session, free: true));
    }
}
