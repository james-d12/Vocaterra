using Vocaterra.Game.Core.Event;
using Vocaterra.Game.Core.Language.Words;
using Vocaterra.Game.Core.Needs;
using Vocaterra.Game.Core.Npc;
using Vocaterra.Game.Core.Save;
using Vocaterra.Game.Core.Session;
using Vocaterra.Game.Core.Tests.Land;
using Vocaterra.Game.Core.Tests.TestSupport;
using Vocaterra.Game.Core.Voxel;

namespace Vocaterra.Game.Core.Tests.Session;

/// <summary>Y08, ON06: the mountain camp and Luna's own fire are gone from the world, the data and the code; a player without a room wakes at the forest recovery point after a fall and sleeps at the ring of their own camp, the console names where a night ended, and the innkeeper follows the lodging.</summary>
public sealed class MountainRemovedTests
{
    private static void Sleep(VoxelSession session) => SaveGame.Sleep(session, SaveGame.Capture(session));

    // The player's own camp with its ring lit (Y12): the only fire there is to sleep at before a room.
    private static VoxelSession LitCamp()
    {
        var session = CampRig.Owner();
        _ = CampRig.Place(session);
        _ = session.SleepPlaces.Remove(VoxelSession.CampBedPlace); // the bedroll is a bed, usable cold: these tests are about the fire
        CampRig.Light(session);
        return session;
    }

    [Fact]
    public void Given_ANewGameAndADeathBeforeAnySleep_When_ThePlayerWakes_Then_TheyWakeBesideTheForestRecoveryPoint()
    {
        var session = TestGame.NewSession();
        session.SetNeed(NeedMeter.Thirst, 0);
        session.SetNeed(NeedMeter.Health, 0.25);

        for (var i = 0; i < 60; i++)
        {
            session.Step([]);
        }

        Assert.Equal(1, session.DeathCount);
        Assert.Null(session.LastSleepPlace);
        Assert.Equal("forest.recovery", session.SleepPlaces.WakeAt?.Id);
        var recovery = session.Scene.Point(LunaJourney.ClearingPoint);
        var feet = session.Simulation.Player.FeetBlock;
        var apart = Math.Sqrt((((long)recovery.X - feet.X) * ((long)recovery.X - feet.X)) + (((long)recovery.Z - feet.Z) * ((long)recovery.Z - feet.Z)));
        Assert.InRange(apart, 2, 5);
        Assert.True(VoxelWalker.IsStandable(session.Scene.Grid, feet));
    }

    [Fact]
    public void Given_ThePlayersLitCampFireAndNoLodging_When_ThePlayerSleepsThere_Then_TheNextDayBeginsAndTheFireIsTheLastPlace()
    {
        var session = LitCamp();
        var day = session.Day;
        session.Simulation.TeleportTo(session.Camp!.Fire);
        Assert.False(session.LodgingGiven);
        Assert.Equal(VoxelSession.CampFirePlace, session.CurrentSleepPlace?.Id);
        Assert.True(session.CanSleep);

        Sleep(session);

        Assert.Equal(day + 1, session.Day);
        Assert.Equal(VoxelSession.CampFirePlace, session.LastSleepPlace?.Id);
        Assert.False(session.LodgingGiven);
    }

    [Fact]
    public void Given_ANewGameWithNoFireAnywhereAndNoLodging_When_ThePlayerStandsAtTheRecoveryPoint_Then_NoSleepIsOffered()
    {
        var session = TestGame.NewSession();
        session.Simulation.TeleportTo(session.Scene.Point(LunaJourney.ClearingPoint));

        Assert.False(session.AtSleepPlace);
        Assert.False(session.CanSleep);
    }

    [Fact]
    public void Given_ThePlayersColdCampFireAndNoLodging_When_ThePlayerStandsAtIt_Then_NoSleepIsOffered()
    {
        var session = CampRig.Owner();
        var camp = CampRig.Place(session);
        _ = session.SleepPlaces.Remove(VoxelSession.CampBedPlace); // the bedroll beside the ring is a bed, usable cold: this is about the fire
        session.Simulation.TeleportTo(camp.Fire);

        Assert.False(session.AtSleepPlace);
        Assert.False(session.CanSleep);
    }

    [Fact]
    public void Given_TheShippedBundle_When_ItsSleepPlacesAndPointsAreRead_Then_NoneIsNamedFireringPlayerOrCampFire()
    {
        var data = TestGame.Data;
        var scene = TestGame.Route();

        Assert.DoesNotContain(data.Needs.SleepPlaces, static p => p.Id == "camp.fire" || p.Point == "firering.player" || p.Point == "firering" || p.Kind == SleepPlaceSpec.KindFire);
        Assert.Equal("forest.recovery", data.Needs.Death.WakeAt);
        foreach (var gone in new[] { "firering", "firering.player", "camp.fire", "camp.guide", "chest.player", "tent" })
        {
            Assert.DoesNotContain(gone, scene.Points.Keys);
        }

        Assert.All(data.Needs.SleepPlaces, place => Assert.Contains(place.Point, scene.Points.Keys));
    }

    [Fact]
    public void Given_ADeathWakeAtThatNamesNoSleepPlace_When_TheNeedsAreValidated_Then_TheProblemIsReported()
    {
        var needs = TestGame.Data.Needs;
        var broken = needs with { Death = needs.Death with { WakeAt = "camp.fire" } };

        Assert.Contains(NeedsValidator.Validate(broken, TestItems.Catalogue), static p => p.Contains("wakeAt 'camp.fire' is not a listed sleep place", StringComparison.Ordinal));
    }

    [Fact]
    public void Given_ANightAtTheInnsBedAtTheCampFireAndWhereThePlayerFell_When_TheConsoleNamesWhereItEnded_Then_ItSaysTheInnTheFireOrWhereTheyFell()
    {
        var session = CampRig.Owner();
        _ = CampRig.Place(session);
        var bed = session.SleepPlaces.Find("inn.bed")!;
        var camp = session.SleepPlaces.Find(VoxelSession.CampFirePlace)!;
        var ring = new SleepPlace("custom.ring", null, camp.Cell, SleepPlaceSpec.KindFire, 4, 3, SleepPlaceSpec.AccessAlways); // a fire of another bundle: the shipped game has only the camp's

        Assert.Equal("at the inn", SleepOffer.EndedWhere(session, bed, collapse: false));
        Assert.Equal("at your camp", SleepOffer.EndedWhere(session, camp, collapse: false));
        Assert.Equal("at the fire", SleepOffer.EndedWhere(session, ring, collapse: false));
        Assert.Equal("where the player fell", SleepOffer.EndedWhere(session, camp, collapse: true));
        Assert.Equal("wherever the player stood", SleepOffer.EndedWhere(session, null, collapse: false)); // the scripts' aid away from any place
    }

    [Fact]
    public void Given_TheRoomGivenWithoutTheInnkeepersTalk_When_ShePicksTheTalkUp_Then_SheIsInTheGivenStateAndGreetsWithGoodNight()
    {
        var session = TestGame.NewSession();
        Assert.Equal("idle", session.Conversation.StateOf("innkeeper"));

        session.GrantLodging(); // the --lodging aid and the skip give the room this way

        Assert.Equal(NpcService.LodgingState, session.Conversation.StateOf("innkeeper"));
        Stage.TeleportToNpc(session, "innkeeper");
        var opening = session.OpenTalk("innkeeper");
        Assert.Equal(["Buenas noches."], opening.Lines);
        Assert.False(opening.HostTurn);
    }

    [Fact]
    public void Given_ASessionSkippedToSessionTwo_When_TheInnkeeperIsOpenedOn_Then_SheDoesNotOfferTheRoomAgain()
    {
        var session = TestGame.NewSessionWithShippedLessons();
        session.Lessons.CountAsCompleted("first-words", 1);
        session.SkipToEnding();

        Assert.Equal("given", session.Conversation.StateOf("innkeeper"));
        Stage.TeleportToNpc(session, "innkeeper");
        Assert.Equal(["Buenas noches."], session.OpenTalk("innkeeper").Lines);
    }

    [Fact]
    public void Given_ASaveWithTheRoomGivenAndTheInnkeeperStillIdle_When_ItLoads_Then_SheIsGiven()
    {
        var session = TestGame.NewSession();
        session.GrantLodging();
        var saved = SaveGame.Save(session);
        var node = System.Text.Json.Nodes.JsonNode.Parse(saved)!;
        foreach (var npc in node["npcs"]!.AsArray())
        {
            if ((string?)npc!["agent"] == "innkeeper")
            {
                npc["stateId"] = "idle"; // a save from before the follow
            }
        }

        var loaded = SaveGame.Load(node.ToJsonString(), TestGame.Data, TestGame.Route, credit: CreditRules.FullTyped, bumpSession: false);

        Assert.True(loaded.LodgingGiven);
        Assert.Equal("given", loaded.Conversation.StateOf("innkeeper"));
    }

    [Fact]
    public void Given_ARoomTakenInTheInnkeepersOwnTalk_When_ItIsGiven_Then_SheIsGivenOnceAndTheEventIsRaisedOnce()
    {
        var session = TestGame.NewSession();
        Stage.TeleportToNpc(session, "innkeeper");
        _ = session.OpenTalk("innkeeper");
        _ = session.Say("me llamo Sam"); // Z06c: Rosa asks the name first
        _ = session.Say("sí");
        session.EndTalk();

        Assert.Equal("given", session.Conversation.StateOf("innkeeper"));
        Assert.Equal(1, session.Events.OfType<WorldEvent>().Count(static e => e.Name == WorldEvents.LodgingGranted));
    }
}
