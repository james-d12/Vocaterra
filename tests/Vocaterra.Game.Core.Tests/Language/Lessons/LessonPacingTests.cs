using Vocaterra.Game.Core.Event;
using Vocaterra.Game.Core.Items;
using Vocaterra.Game.Core.Language.Lessons;
using Vocaterra.Game.Core.Language.Words;
using Vocaterra.Game.Core.Save;
using Vocaterra.Game.Core.Session;
using Vocaterra.Game.Core.Simulation;
using Vocaterra.Game.Core.Tests.TestSupport;
using Vocaterra.Game.Core.Voxel;

namespace Vocaterra.Game.Core.Tests.Language.Lessons;

public sealed class LessonPacingTests
{
    [Fact]
    public void FirstSleepGuidesThePlayerToLunaAndNeverStartsLandEvenAfterReload()
    {
        var (session, _) = OpeningRun.GatherForLuna();
        OpeningRun.HandOverAndWalk(session, takeLesson: true);
        Stage.TeleportToNpc(session, "innkeeper");
        _ = session.OpenTalk("innkeeper");
        _ = session.Say("Me llamo Sam.");
        _ = session.Say("Sí, por favor.");
        session.EndTalk();
        session.Step([]);
        Assert.True(session.LodgingGiven);
        Assert.True(session.SessionComplete);
        Assert.False(session.Lessons.IsDone("first-class"));
        session.Simulation.TeleportTo(session.SleepPlaces.Find("inn.bed")!.Cell);
        SaveGame.Sleep(session, SaveGame.Capture(session));

        Assert.Equal(2, session.Day);
        Assert.Equal("Next · Visit Luna at her cottage. Ask what something is.", Assert.Single(session.ObjectiveHud()).Text);
        Stage.TeleportToNpc(session, "mayor");
        _ = session.OpenTalk("mayor");
        Assert.False(session.LandOffered);
        Assert.Null(session.Lessons.OfferStandingAt("mayor"));
        session.EndTalk();
        var loaded = Reload(session);
        Assert.False(loaded.Shown(loaded.Data.Objectives.Find("my-land")!));
        Assert.Equal(0, loaded.Simulation.Inventory.Count(ItemId.Stake));
        Assert.Contains("Luna", Assert.Single(loaded.ObjectiveHud()).Text, StringComparison.Ordinal);
    }

    [Fact]
    public void EvenAfterMeetingEveryoneOnlyOneNewClassOpensAtEachStepOfTheBook()
    {
        var session = TestGame.NewSessionWithShippedLessons();
        var runner = session.Lessons;
        var lessons = runner.Book.Lessons;
        var teachers = lessons.Select(l => l.Npc).Distinct().ToArray();
        foreach (var npc in teachers)
        {
            session.MarkMet(npc);
        }

        foreach (var expected in lessons)
        {
            if (expected.Id == "first-class")
            {
                Assert.False(runner.Start(expected.Id));
                Assert.False(runner.RequestReplay(expected.Id));
                session.SkipToEnding();
                session.Day = 2;
            }

            var offer = Assert.Single(teachers.Select(runner.OfferFor).OfType<LessonOffer>());
            Assert.Equal(expected.Id, offer.LessonId);
            Assert.Equal(expected, Assert.Single(lessons, l => !runner.IsDone(l.Id) && runner.IsUnlocked(l)));
            Assert.Equal(expected, Assert.Single(lessons, l => runner.WaitOf(l.Id)?.Kind is LessonWaitKind.Next or LessonWaitKind.Open));
            runner.CountAsCompleted(expected.Id, expected.Session);
        }

        Assert.All(teachers, npc => Assert.Null(runner.OfferFor(npc)));
    }

    [Fact]
    public void AFormerlyOptionalGapHasOneNextTeacherAndKeepsLaterCreditOnLoad()
    {
        var session = TestGame.NewSessionWithShippedLessons();
        Stage.CountLunasClassesDone(session);
        session.Lessons.CountAsCompleted("en-la-tienda", 2);
        session.MarkMet("shopkeeper");
        session.MarkMet("fisher");
        var previous = session.Lessons.Capture() with { Replay = "tres-frutas" };
        session.Lessons.Restore(previous);
        var loaded = Reload(session);
        Assert.Null(loaded.Lessons.ReplayPending);
        Assert.Equal("una-botella", loaded.Lessons.OfferFor("shopkeeper")?.LessonId);
        Assert.Null(loaded.Lessons.OfferFor("fisher"));
        Assert.False(loaded.Lessons.RequestReplay("tres-frutas"));
        loaded.Lessons.CountAsCompleted("una-botella", 2);
        Assert.True(loaded.Lessons.IsDone("en-la-tienda"));
        Assert.Equal("tres-frutas", loaded.Lessons.OfferFor("fisher")?.LessonId);
    }

    [Theory]
    [InlineData("una-botella")]
    [InlineData("tres-frutas")]
    [InlineData("un-pan")]
    [InlineData("vendo-madera")]
    [InlineData("una-antorcha")]
    [InlineData("diez-monedas")]
    public void ShortClassesCanBeTakenWithTypedAnswersAndDoNotSpendOrAcceptJobs(string id)
    {
        var session = TestGame.NewSessionWithShippedLessons();
        Stage.CountBookBefore(session, id);
        var lesson = session.Lessons.Book.Find(id)!;
        Assert.InRange(lesson.Steps.Count, 3, 5);
        Assert.InRange(lesson.Steps.Count(s => s.WaitsOnTurn || s.Type == LessonStepType.Listen), 1, 4);
        Assert.Equal(LessonStepType.Recap, lesson.Steps[^1].Type);
        _ = session.Simulation.GrantItems(ItemId.Wood, 5);
        _ = session.Simulation.GrantItems(ItemId.Coin, 2);
        Stage.TeleportToNpc(session, lesson.Npc);
        _ = session.OpenTalk(lesson.Npc);
        Assert.Equal(id, session.Lessons.OfferStandingAt(lesson.Npc));
        Assert.Null(session.OrderOffered);
        _ = session.Say("Sí, por favor.");
        Assert.Equal(id, session.Lessons.Active?.Id);
        var turns = LessonDriver.CompleteAll(session, id);
        Assert.All(turns, t => Assert.Equal(StepOutcome.Done, t.Outcome));
        Assert.Empty(session.GivenOrders);
        Assert.Equal(5, session.Simulation.Inventory.Count(ItemId.Wood));
        Assert.Equal(2, session.Simulation.Inventory.Count(ItemId.Coin));
        if (id == "una-botella")
        {
            Assert.Equal(1, session.Simulation.Inventory.Count(ItemId.Bottle));
        }
    }

    [Fact]
    public void PausingAtLunasTableDoesNotAskOrCreditTheNextQuestion()
    {
        var session = QueEsEstoLessonTests.AtStep("q2-name-water");
        _ = session.Say("Es agua.");
        Assert.True(session.Lessons.AtPause);
        Assert.Equal(LessonStepType.Explain, session.Lessons.Current?.Type);
        Assert.Null(session.Lessons.Current?.Line);
        var count = session.Lessons.OutcomesOf("first-class").Count;
        session.EndTalk();
        var loaded = Reload(session);
        Stage.TeleportToNpc(loaded, "guide");
        _ = loaded.OpenTalkForClass("guide");
        Assert.False(loaded.Lessons.AtPause);
        Assert.Equal("q3-dont-know", loaded.Lessons.Current?.Id);
        Assert.Equal(count, loaded.Lessons.OutcomesOf("first-class").Count);
    }

    [Fact]
    public void SkippingAnInvitationCannotAssignAnErrand()
    {
        var session = ElPuebloLessonTests.AtStep("r4-order");
        Assert.True(session.Lessons.Skip());
        Assert.Empty(session.GivenOrders);
        Assert.Equal("r12-recap", session.Lessons.Current?.Id);
    }

    [Fact]
    public void TwoCoinsBuyOneLoafAndAnotherSaleIsThePlayersChoice()
    {
        var session = TestGame.NewSessionWithShippedLessons();
        Stage.CountBookBefore(session, "tres-frutas");
        Stage.TeleportToNpc(session, "fisher");
        _ = session.OpenTalk("fisher");
        _ = session.Say("Sí.");
        _ = LessonDriver.CompleteAll(session, "tres-frutas");
        session.EndTalk();
        _ = session.OpenTalk("fisher");
        Assert.Equal("el-pueblo", session.Lessons.OfferStandingAt("fisher"));
        _ = session.Say("Sí, por favor.");
        _ = LessonDriver.CompleteAll(session, "el-pueblo");
        Assert.True(session.HasOrder("fruit-for-mar"));
        session.EndTalk();
        _ = session.Simulation.GrantItems(ItemId.Berry, 3);
        _ = session.OpenTalk("fisher");
        _ = session.Say("Aquí tienes tres frutas.");
        session.EndTalk();
        Assert.Equal(2, session.Simulation.Inventory.Count(ItemId.Coin));

        Stage.TeleportToNpc(session, "baker");
        _ = session.OpenTalk("baker");
        _ = session.Say("Sí.");
        _ = LessonDriver.CompleteAll(session, "un-pan");
        Assert.Equal(2, session.Simulation.Inventory.Count(ItemId.Coin));
        _ = session.Say("Quiero pan, por favor.");
        Assert.Equal(1, session.Simulation.Inventory.Count(TestItems.Bread));
        Assert.Equal(0, session.Simulation.Inventory.Count(ItemId.Coin));
        session.EndTalk();

        _ = session.Simulation.GrantItems(ItemId.Wood, 3);
        _ = session.OpenTalk("baker");
        _ = session.Say("Sí.");
        _ = LessonDriver.DoStep(session);
        Assert.Contains("3 coins", session.Lessons.View?.English, StringComparison.Ordinal);
        _ = LessonDriver.CompleteAll(session, "vendo-madera");
        Assert.Equal(3, session.Simulation.Inventory.Count(ItemId.Wood));
        _ = session.Say("Vendo un bloque de madera.");
        Assert.Equal(2, session.Simulation.Inventory.Count(ItemId.Wood));
        Assert.Equal(1, session.Simulation.Inventory.Count(ItemId.Coin));
    }

    [Fact]
    public void WaterRequestAndRiverFillWorkAwayFromThePanel()
    {
        var session = TestGame.NewSessionWithShippedLessons();
        SessionSkip.Apply(session, 2);
        Assert.Null(session.Lessons.OfferFor("fisher"));
        Stage.TeleportToNpc(session, "shopkeeper");
        _ = session.OpenTalk("shopkeeper");
        _ = session.Say("Sí.");
        _ = session.Say("Hola.");
        _ = session.Say("Quiero agua, por favor.");
        Assert.Equal("fill", session.Lessons.Current?.Id);
        session.EndTalk();
        var water = Stage.WalkToWater(session, Stage.NearestRiver(session));
        Assert.True(Stage.Fill(session, water) > 0);
        Assert.Equal("recap", session.Lessons.Current?.Id);
        Assert.Equal(1, session.Simulation.Inventory.Count(ItemId.WaterBottle));

        Stage.TeleportToNpc(session, "shopkeeper");
        _ = session.OpenTalk("shopkeeper");
        _ = session.Say("Sí.");
        Assert.Equal("una-botella", session.Lessons.Active?.Id);
        _ = LessonDriver.CompleteAll(session, "una-botella");
        session.EndTalk();

        _ = session.OpenTalk("shopkeeper");
        Assert.Equal("en-la-tienda", session.Lessons.OfferStandingAt("shopkeeper"));
        _ = session.Say("Sí.");
        Assert.Equal("en-la-tienda", session.Lessons.Active?.Id);
        while (session.Lessons.Current is { } step)
        {
            if (step.Id == "s4-ask")
            {
                _ = session.Say("Quiero pan, por favor.");
                Assert.NotEqual(step.Id, session.Lessons.Current?.Id);
            }
            else
            {
                _ = LessonDriver.DoStep(session);
            }
        }

        session.EndTalk();
        Assert.Equal("Next · Count fruit with Mar at the bridge.", Assert.Single(session.ObjectiveHud()).Text);
        Stage.TeleportToNpc(session, "fisher");
        _ = session.OpenTalk("fisher");
        Assert.Equal("tres-frutas", session.Lessons.OfferStandingAt("fisher"));
        Assert.Null(session.OrderOffered);
    }

    [Fact]
    public void TheWorkbenchCraftFinishesTheTorchExercise()
    {
        var session = TestGame.NewSessionWithShippedLessons();
        Stage.CountBookBefore(session, "una-antorcha");
        Stage.TeleportToNpc(session, "smith");
        _ = session.OpenTalk("smith");
        _ = session.Say("Sí.");
        _ = LessonDriver.DoStep(session);
        Assert.Equal("make", session.Lessons.Current?.Id);
        session.EndTalk();
        var bench = session.Scene.Point("workbench");
        session.Simulation.TeleportTo(new BlockPos(bench.X, bench.Y + 1, bench.Z + 1));
        _ = session.Simulation.GrantItems(ItemId.Wood, 2);
        session.Step([VoxelCommand.Craft(session.Recipes.Rules.ToList().FindIndex(static r => r.Output == ItemId.Torch))]);
        Assert.Equal(1, session.Simulation.Inventory.Count(ItemId.Torch));
        Assert.Equal("recap", session.Lessons.Current?.Id);
        Assert.Empty(session.GivenOrders);
    }

    [Fact]
    public void AQuestionAboutBreadDoesNotOfferLandAndAStakeHolderGetsAReminder()
    {
        var session = TestGame.NewSessionWithShippedLessons();
        Stage.TeleportToNpc(session, "mayor");
        _ = session.OpenTalk("mayor");
        _ = session.Say("¿Cuánto cuesta el pan?");
        Assert.False(session.LandOffered);
        _ = session.Simulation.GrantItems(ItemId.Stake, 1);
        _ = session.Say("¿Cuánto cuesta el terreno?");
        Assert.False(session.LandOffered);
        Assert.Equal(1, session.Simulation.Inventory.Count(ItemId.Stake));
        Assert.True(session.PinObjective("my-land"));
        var target = session.Pointer!.Target;
        Assert.True(session.Land.Rules.IsEligible(target.X, target.Z));
    }

    private static VoxelSession Reload(VoxelSession session) =>
        SaveGame.Load(SaveGame.Save(session), TestGame.Data, TestGame.Route, credit: CreditRules.FullTyped, bumpSession: false);
}
