using Vocaterra.Game.Core.Dialogue;
using Vocaterra.Game.Core.Event;
using Vocaterra.Game.Core.Input;
using Vocaterra.Game.Core.Items;
using Vocaterra.Game.Core.Language.Words;
using Vocaterra.Game.Core.Navigation;
using Vocaterra.Game.Core.Needs;
using Vocaterra.Game.Core.Npc;
using Vocaterra.Game.Core.Save;
using Vocaterra.Game.Core.Session;
using Vocaterra.Game.Core.Simulation;
using Vocaterra.Game.Core.Tests.TestSupport;
using Vocaterra.Game.Core.Voxel;

namespace Vocaterra.Game.Core.Tests.Session;

/// <summary>
/// ON06: replace Luna's old camp with the forest clearing encounter, mandatory Meet -> Help -> Walk Together -> Settle In
/// journey, Mar's bridge greeting, save v16 across every stage, recovery before lodging, and needs-disabled compatibility.
/// </summary>
public sealed class On06LunaJourneyTests
{
    private static readonly IReadOnlyList<VoxelCommand> Idle = [];

    [Fact]
    public void OldGuideCampIsRemovedAndForestClearingHasVisibleLunaAndRecoveryPoint()
    {
        var session = TestGame.NewSession();
        Assert.False(session.Scene.Points.ContainsKey("camp.guide"));
        Assert.False(session.Scene.Points.ContainsKey("firering"));
        Assert.False(session.Scene.Points.ContainsKey("pergola"));
        Assert.False(session.Scene.Points.ContainsKey("chest.guide"));
        Assert.Null(session.SleepPlaces.Find("guide.fire"));

        Assert.True(session.Scene.Points.ContainsKey("forest.clearing"));
        Assert.Equal("forest.clearing", session.Data.Objectives.BeaconStart);
        var recovery = session.SleepPlaces.WakeAt;
        Assert.NotNull(recovery);
        Assert.Equal("forest.recovery", recovery!.Id);
        Assert.False(session.SleepPlaces.IsUsable(recovery)); // wake-only, never sleepable

        var clearing = session.Scene.Point("forest.clearing");
        var guide = session.Scene.Npc(NpcService.GuideAgent);
        Assert.True(Math.Abs(guide.Feet.X - clearing.X) <= 2 && Math.Abs(guide.Feet.Z - clearing.Z) <= 2);
    }

    [Fact]
    public void GatheringEarlyEatingFruitSkippingLessonAndSingleHandoverWorkCleanly()
    {
        var session = TestGame.NewSessionWithShippedLessons();

        // Gather 5 wood and 3 berries BEFORE meeting Luna.
        Assert.Equal(0, session.Simulation.GrantItems(ItemId.Wood, 5));
        Assert.Equal(0, session.Simulation.GrantItems(ItemId.Berry, 3));
        session.Step(Idle);

        Assert.Empty(session.Completed); // the hidden checklist must not leak through a toast

        // Gathering alone must NOT auto-complete meet-guide or start handover!
        var meet = session.Objectives.Single(static o => o.Id == "meet-guide");
        Assert.False(meet.Complete);
        Assert.Equal(LunaJourneyStage.NotMet, session.Journey.Stage);
        Assert.False(session.HandOverToLuna()); // must meet Luna first!

        // Meet Luna: first-words starts; early inventory counts live.
        Stage.TeleportToNpc(session, NpcService.GuideAgent);
        var dialogue = new DialogueModel(new InputFocus(), session.OpeningLine, session.Data, session.Phrases, session.Locale);
        dialogue.Open(session.OpenTalk(NpcService.GuideAgent), "Luna");
        dialogue.AddHint("Necesito madera y fruta.");
        dialogue.Close();
        Assert.True(meet.Complete);
        Assert.Equal(LunaJourneyStage.GatheringSupplies, session.Journey.Stage);
        Assert.Equal((0, 0), session.Journey.MissingSupplies(session.Simulation.Inventory));

        // Skipping lesson exercises must NOT complete the handover!
        while (session.Lessons.Engaged)
        {
            _ = session.Lessons.Skip();
        }

        Assert.False(session.Journey.HandoverDone);
        Assert.Equal(LunaJourneyStage.GatheringSupplies, session.Journey.Stage);
        session.EndTalk();

        // Eating a berry reduces held fruit and updates outstanding count dynamically.
        session.Needs.Set(NeedMeter.Hunger, 40);
        session.Simulation.TakeItems(ItemId.Berry, 1);
        session.Step(Idle);
        Assert.Equal((0, 1), session.Journey.MissingSupplies(session.Simulation.Inventory));
        Assert.False(session.HandOverToLuna());

        // Replace missing fruit and talk to Luna again -> single handover succeeds once and never duplicates.
        Assert.Equal(0, session.Simulation.GrantItems(ItemId.Berry, 1));
        session.Step(Idle);
        Assert.Equal("berry", Assert.Single(session.Completed).Key);
        session.Step(Idle);
        Assert.Empty(session.Completed);
        Assert.True(session.PinObjective("help-luna"));
        var opening = session.OpenTalk(NpcService.GuideAgent);
        Assert.Null(session.PinnedObjectiveId);
        Assert.Single(session.Events.OfType<WorldEvent>(), static e => e.Name == WorldEvents.ObjectiveComplete);
        Assert.True(session.Journey.HandoverDone);
        Assert.Equal(LunaJourneyStage.WalkingToVillage, session.Journey.Stage);
        Assert.Equal(0, session.Simulation.Inventory.Count(ItemId.Wood));
        Assert.Equal(0, session.Simulation.Inventory.Count(ItemId.Berry));
        var thanks = Assert.Single(opening.Lines);
        dialogue.Open(opening, "Luna");
        Assert.Contains(dialogue.Lines, line => line.Text == thanks);
        Assert.Equal(thanks, session.LastLineOf(NpcService.GuideAgent));
        Assert.Equal(1, session.PhraseProgress.RecordOf("vamos-al-pueblo").Heard);
        Assert.Null(session.Lessons.OfferStandingAt(NpcService.GuideAgent));
        Assert.Empty(session.Lessons.TakeLines());
        Assert.Null(session.ReviewLine);
        Assert.Contains("Vamos al pueblo", thanks, StringComparison.Ordinal);
        Assert.Contains(session.Data.Speech, l => l.LineId == "guide.handover.1" && l.Speaker == "guide" && l.Text == thanks);
        Assert.Empty(session.TakeSpoken());
        session.EndTalk();

        // A second handover attempt does nothing and takes no items.
        Assert.Equal(0, session.Simulation.GrantItems(ItemId.Wood, 5));
        Assert.Equal(0, session.Simulation.GrantItems(ItemId.Berry, 3));
        Assert.False(session.HandOverToLuna());
        Assert.Equal(5, session.Simulation.Inventory.Count(ItemId.Wood));
        Assert.Equal(3, session.Simulation.Inventory.Count(ItemId.Berry));
    }

    [Fact]
    public void LunaWalksAuthoredRouteWaitsWhenPlayerWandersRecoversFromBlockGreetsMarAndSettlesAtCottage()
    {
        var session = TestGame.NewSession();
        StartWalk(session);

        // Player wanders far behind -> Luna pauses and waits patiently at her landmark.
        var farBehind = session.Scene.Point("camp.player");
        session.Simulation.TeleportTo(new BlockPos(farBehind.X, farBehind.Y + 1, farBehind.Z));
        for (var i = 0; i < 10; i++)
        {
            session.Step(Idle);
        }

        Assert.True(session.Journey.WaitingForPlayer);
        Assert.False(session.Journey.IsWalking);

        // Player rejoins Luna -> she resumes walking physically along the route!
        var lunaFeet = session.Journey.CurrentFeetBlock;
        session.Simulation.TeleportTo(new BlockPos(lunaFeet.X, lunaFeet.Y, lunaFeet.Z));
        for (var i = 0; i < 15; i++)
        {
            session.Step(Idle);
        }

        Assert.False(session.Journey.WaitingForPlayer);
        Assert.True(session.Journey.IsWalking || session.Journey.WaypointIndex > 0);

        // Player takes a shortcut straight to Luna's cottage early -> Luna keeps walking cleanly all the way past Mar to her cottage!
        var cottage = session.Scene.Point("cottage.luna");
        session.Simulation.TeleportTo(new BlockPos(cottage.X, cottage.Y + 1, cottage.Z));

        // Walk all the way across the bridge to her cottage (bounded deterministic ticks).
        for (var tick = 0; tick < 3500 && session.Journey.Stage != LunaJourneyStage.SettledAtCottage; tick++)
        {
            session.Step(Idle);
        }

        Assert.Equal(LunaJourneyStage.SettledAtCottage, session.Journey.Stage);
        Assert.True(session.Journey.BridgeGreeted);
        Assert.Equal(1, session.PhraseProgress.RecordOf("hola-luna").Heard);
        Assert.True(session.Words.RecordOf("río").Discovered);
        Assert.True(session.Words.RecordOf("puente").Discovered);
        var greeting = Assert.Single(session.TakeSpoken(), static line => line.Speaker == "fisher");
        Assert.Equal("¡Hola, Luna! ¿Qué tal?", greeting.Spanish);
        Assert.Equal(session.Locale.Line("fisher.lesson_bridge_luna.1"), greeting.English);
        Assert.Empty(session.TakeSpoken());
        Assert.Single(session.Events.OfType<WorldEvent>(), e => e.Name == WorldEvents.BridgeGreeting && e.Detail == greeting.Spanish);
        Assert.Single(session.Scene.Npcs, static n => n.Name == NpcService.GuideAgent); // never duplicated!

        var settledLuna = session.Scene.Npc(NpcService.GuideAgent);
        Assert.Equal(cottage.X, settledLuna.Feet.X);
        Assert.Equal(cottage.Z, settledLuna.Feet.Z);

        // Walk-with-Luna objective completed and pointed the player to the inn!
        var walkObj = session.Objectives.Single(static o => o.Id == "walk-with-luna");
        Assert.True(walkObj.Complete);
        Assert.Equal("inn", session.Pointer?.Point);
        Assert.True(session.PinObjective("inn-room"));
    }

    [Fact]
    public void SaveAndReloadVersion16PreservesJourneyAtEveryStageAndRejectsPreV16()
    {
        // Pre-v16 saves are cleanly refused.
        var fresh = TestGame.NewSession();
        var v16Json = SaveGame.Save(fresh);
        var v15Json = v16Json.Replace("\"version\":16", "\"version\":15", StringComparison.Ordinal);
        Assert.Throws<SaveException>(() => SaveGame.Parse(v15Json));

        // Stage 1: before handover (after meeting Luna).
        var session = TestGame.NewSession();
        Stage.TeleportToNpc(session, NpcService.GuideAgent);
        _ = session.OpenTalk(NpcService.GuideAgent);
        while (session.Lessons.Engaged)
        {
            _ = session.Lessons.Skip();
        }

        session.EndTalk();
        var loaded1 = SaveGame.Load(SaveGame.Save(session), TestGame.Data, TestGame.Route, credit: CreditRules.FullTyped, bumpSession: false);
        Assert.Equal(LunaJourneyStage.GatheringSupplies, loaded1.Journey.Stage);
        Assert.False(loaded1.Journey.HandoverDone);

        // Stage 2: after handover (mid-walk).
        Assert.Equal(0, loaded1.Simulation.GrantItems(ItemId.Wood, 5));
        Assert.Equal(0, loaded1.Simulation.GrantItems(ItemId.Berry, 3));
        loaded1.Step(Idle);
        Assert.True(loaded1.HandOverToLuna());
        var cottage = loaded1.Scene.Point("cottage.luna");
        loaded1.Simulation.TeleportTo(new BlockPos(cottage.X, cottage.Y + 1, cottage.Z));
        for (var i = 0; i < 60; i++)
        {
            loaded1.Step(Idle);
        }

        var midX = loaded1.Journey.SmoothX;
        var loaded2 = SaveGame.Load(SaveGame.Save(loaded1), TestGame.Data, TestGame.Route, credit: CreditRules.FullTyped, bumpSession: false);
        Assert.Equal(LunaJourneyStage.WalkingToVillage, loaded2.Journey.Stage);
        Assert.True(loaded2.Journey.HandoverDone);
        Assert.InRange(loaded2.Journey.SmoothX, midX - 1f, midX + 1f);

        // Stage 3: settled at cottage.
        for (var i = 0; i < 3500 && loaded2.Journey.Stage != LunaJourneyStage.SettledAtCottage; i++)
        {
            loaded2.Step(Idle);
        }

        var loaded3 = SaveGame.Load(SaveGame.Save(loaded2), TestGame.Data, TestGame.Route, credit: CreditRules.FullTyped, bumpSession: false);
        Assert.Equal(LunaJourneyStage.SettledAtCottage, loaded3.Journey.Stage);
        Assert.True(loaded3.Journey.BridgeGreeted);
        Assert.Single(loaded3.Scene.Npcs, static n => n.Name == NpcService.GuideAgent);
        Assert.Equal(cottage.X, loaded3.Scene.Npc(NpcService.GuideAgent).Feet.X);
    }

    [Fact]
    public void RecoveryBeforeLodgingWakesNearForestClearingAndJourneyWorksWithNeedsDisabled()
    {
        // Death/collapse before lodging wakes safely near forest.clearing.
        var session = TestGame.NewSession();
        var far = session.Scene.Point("village");
        session.Simulation.TeleportTo(new BlockPos(far.X, far.Y + 1, far.Z));
        session.Needs.Set(NeedMeter.Health, 0);
        session.Step(Idle);

        var clearing = session.Scene.Point("forest.clearing");
        var feet = session.Simulation.Player.FeetBlock;
        var dx = feet.X - clearing.X;
        var dz = feet.Z - clearing.Z;
        Assert.True((dx * dx) + (dz * dz) <= 64, $"expected recovery near forest.clearing ({clearing}), woke at ({feet})");

        // Repeat opening journey with needs disabled.
        var noNeeds = TestGame.NewSession();
        noNeeds.NeedsEnabled = false;
        StartWalk(noNeeds);
        var cottage = noNeeds.Scene.Point("cottage.luna");
        noNeeds.Simulation.TeleportTo(new BlockPos(cottage.X, cottage.Y + 1, cottage.Z));
        for (var i = 0; i < 3500 && noNeeds.Journey.Stage != LunaJourneyStage.SettledAtCottage; i++)
        {
            noNeeds.Step(Idle);
        }

        Assert.Equal(LunaJourneyStage.SettledAtCottage, noNeeds.Journey.Stage);
        noNeeds.GrantLodging();
        Assert.True(noNeeds.SessionComplete);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AnExhaustedPatchCanBeReplacedBeforeSleep(bool needsEnabled)
    {
        var session = TestGame.NewSession();
        session.NeedsEnabled = needsEnabled;
        OpeningRig.MeetLuna(session);
        var clearing = session.Scene.Point(LunaJourney.ClearingPoint);
        var grid = session.Scene.Grid;
        var nearby = grid.BlocksOfKind(BlockId.BerryBush)
            .Where(b => ((b.X - clearing.X) * (b.X - clearing.X)) + ((b.Z - clearing.Z) * (b.Z - clearing.Z)) <= 26 * 26).ToList();
        Assert.True(nearby.Count >= 6);
        foreach (var bush in nearby)
        {
            grid.SetBlock(bush.X, bush.Y, bush.Z, BlockId.Bush);
        }

        Assert.Equal(0, session.Simulation.GrantItems(ItemId.Wood, 5));
        Assert.Equal(0, session.Simulation.GrantItems(TestItems.Apple, 3));
        Assert.False(session.HandOverToLuna());
        for (var count = 0; count < LunaJourney.RequiredFruit; count++)
        {
            var next = OpeningRun.FindBerryBush(grid, session.Simulation.Player.FeetBlock, out var stand);
            Assert.NotNull(next);
            Assert.True(VoxelWalker.WalkTo(session, feet => feet == stand));
            Assert.True(VoxelWalker.Gather(session, next.Value));
        }

        Assert.True(Stage.WalkToNpc(session, NpcService.GuideAgent));
        Assert.True(session.HandOverToLuna());
        Assert.Equal(3, session.Simulation.Inventory.Count(TestItems.Apple));
        Assert.Equal(1, session.Day);
    }

    [Fact]
    public void LunasMarkerOnlyAppearsAtAStopAndDisappearsWhenSheSetsOffAgain()
    {
        var session = TestGame.NewSession();
        StartWalk(session);
        var director = new BeaconDirector(session, _ => { }, _ => { });
        var tracked = false;
        for (var tick = 0; tick < 600; tick++)
        {
            session.Step(Idle);
            director.Sync();
            if (session.Journey.WaitingForPlayer)
            {
                break;
            }

            tracked |= session.Pointer?.Point == NpcService.GuideAgent;
            Assert.False(director.Beacon.IsSet);
        }

        Assert.True(tracked);
        Assert.True(session.Journey.WaitingForPlayer);
        Assert.Equal(session.Journey.CurrentFeetBlock, director.Beacon.Target);
        session.Simulation.TeleportTo(session.Journey.CurrentFeetBlock with { X = session.Journey.CurrentFeetBlock.X - 5 });
        session.Step(Idle);
        director.Sync();
        Assert.True(session.Journey.IsWalking);
        Assert.False(director.Beacon.IsSet);
    }

    [Fact]
    public void WalkingWithLunaRespectsAPinnedOrderAndOnlyReportsRejoiningOnce()
    {
        var session = TestGame.NewSession();
        StartWalk(session);
        Assert.False(session.PinObjective("inn-room")); // the cottage comes first
        session.GiveOrder("fisher", "fruit-for-mar", "offer");
        Assert.True(session.PinObjective("fruit-for-mar"));
        for (var i = 0; i < 60; i++)
        {
            session.Step(Idle);
        }

        Assert.Equal("fisher", session.Pointer?.Point);
        Assert.False(session.PinObjective("fruit-for-mar"));
        Assert.NotEqual("fisher", session.Pointer?.Point);
        Assert.True(session.PinObjective("walk-with-luna"));
        Assert.Equal(NpcService.GuideAgent, session.Pointer?.Point);
        for (var i = 0; i < 90; i++)
        {
            session.Simulation.TeleportTo(session.Journey.CurrentFeetBlock);
            session.Step(Idle);
        }

        Assert.Single(session.Events.OfType<WorldEvent>(), static e => e.Name == WorldEvents.BeaconReached && e.Detail == NpcService.GuideAgent);
    }

    private static void StartWalk(VoxelSession session)
    {
        Assert.Equal(0, session.Simulation.GrantItems(ItemId.Wood, 5));
        Assert.Equal(0, session.Simulation.GrantItems(ItemId.Berry, 3));
        Stage.TeleportToNpc(session, NpcService.GuideAgent);
        _ = session.OpenTalk(NpcService.GuideAgent);
        while (session.Lessons.Engaged)
        {
            _ = session.Lessons.Skip();
        }

        session.EndTalk();
        Assert.True(session.HandOverToLuna());
    }
}
