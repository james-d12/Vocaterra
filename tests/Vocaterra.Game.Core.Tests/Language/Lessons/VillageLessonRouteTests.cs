using Vocaterra.Game.Core.Activities;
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

/// <summary>One player, one inventory, the shipped baker and all her colleagues. No direct lesson starts or synthetic world events.</summary>
public sealed class VillageLessonRouteTests
{
    [Fact]
    public void ARequestForFlourDuringTheFreeBreadExerciseDoesNotSpendCoins()
    {
        using var session = TestGame.NewSessionWithShippedLessons();
        var lesson = session.Lessons.Book.Find("en-la-tienda")!;
        SessionSkip.ToLesson(session, lesson.Id, lesson.Steps.ToList().FindIndex(s => s.Id == "s4-ask"));
        _ = session.Simulation.GrantItems(ItemId.Coin, 1);
        _ = session.OpenTalk("shopkeeper");
        var wrong = session.Say("Quiero harina.");
        Assert.Equal(1, session.Simulation.Inventory.Count(ItemId.Coin));
        Assert.Equal(0, session.Simulation.Inventory.Count(TestItems.Flour));
        Assert.Equal("s4-ask", session.Lessons.Current?.Id);
        Assert.Contains("Quiero pan", Assert.Single(wrong.EnglishNotes), StringComparison.Ordinal);
        _ = session.Say("Quiero pan.");
        Assert.Equal("s4-got", session.Lessons.Current?.Id);
        Assert.Equal(1, session.Simulation.Inventory.Count(TestItems.Bread));
    }

    [Fact]
    public void AskingForBreadDuringTheWaterExerciseCannotCollectAFreeLoaf()
    {
        using var session = TestGame.NewSessionWithShippedLessons();
        SessionSkip.Apply(session, 2);
        Stage.TeleportToNpc(session, "shopkeeper");
        _ = session.OpenTalk("shopkeeper");
        _ = session.Say("Sí.");
        _ = session.Say("Hola.");
        _ = session.Say("Quiero pan.");
        Assert.Equal("water", session.Lessons.Current?.Id);
        Assert.Equal(0, session.Simulation.Inventory.Count(TestItems.Bread));
        Assert.Equal(0, session.Simulation.Inventory.Count(ItemId.Bottle));
        _ = session.Say("Quiero agua.");
        Assert.Equal(1, session.Simulation.Inventory.Count(ItemId.Bottle));
        Assert.Equal("fill", session.Lessons.Current?.Id);
    }

    [Fact]
    public void TheMarketWaitsForTheRightPersonAndResumesThePurchaseWithTheFarmer()
    {
        using var session = TestGame.NewSessionWithShippedLessons();
        var lesson = session.Lessons.Book.Find("el-mercado")!;
        SessionSkip.ToLesson(session, lesson.Id, lesson.Steps.ToList().FindIndex(s => s.Id == "k4-walk"));
        _ = session.Simulation.GrantItems(ItemId.Coin, 1);
        _ = session.OpenTalk("baker");
        session.EndTalk();
        Stage.TeleportToNpc(session, "smith");
        _ = session.OpenTalk("smith");
        _ = session.Say("Hola.");
        session.EndTalk();
        Assert.Equal("k4-walk", session.Lessons.Current?.Id);
        Stage.TeleportToNpc(session, "farmer");
        _ = session.OpenTalk("farmer");
        _ = session.Say("Es barato.");
        Assert.Equal("k4-buy", session.Lessons.Current?.Id);
        session.EndTalk();
        _ = session.OpenTalk("farmer");
        Assert.Equal(lesson.Id, session.Lessons.OfferStandingAt("farmer"));
        _ = session.Say("Sí.");
        var bag = session.Simulation.Inventory;
        var apples = bag.Count(TestItems.Apple);
        _ = session.Say("Quiero pan.");
        Assert.Equal("k4-buy", session.Lessons.Current?.Id);
        Assert.Equal(1, bag.Count(ItemId.Coin));
        _ = session.Say("Quiero una manzana roja, por favor.");
        Assert.Equal(apples + 1, bag.Count(TestItems.Apple));
        Assert.Equal(0, bag.Count(ItemId.Coin));
        session.EndTalk();
        Stage.TeleportToNpc(session, "shopkeeper");
        _ = session.OpenTalk("shopkeeper");
        Assert.Equal("k5-ask", session.Lessons.Current?.Id);
        _ = LessonDriver.CompleteAll(session, lesson.Id);
    }

    [Fact]
    public void AWaterRequestAtTheStallDoesNotPreventTheFlourPurchaseOrBreadSale()
    {
        using var session = new VoxelSession(TestGame.BreadData, TestGame.Seed, GuideSession.DefaultStartedAt, TestGame.Route(), CreditRules.FullTyped);
        var lesson = session.Lessons.Book.Find("en-la-panaderia")!;
        SessionSkip.ToLesson(session, lesson.Id, lesson.Steps.ToList().FindIndex(s => s.Id == "k5-walk"));
        _ = session.Simulation.GrantItems(ItemId.Coin, 1);
        var bag = session.Simulation.Inventory;
        var bread = bag.Count(TestItems.Bread);
        Assert.True(bread > 0);
        _ = session.OpenTalk("baker");
        session.EndTalk();
        Stage.TeleportToNpc(session, "shopkeeper");
        _ = session.OpenTalk("shopkeeper");
        var wrong = session.Say("Quiero agua.");
        Assert.Equal("k5-flour", session.Lessons.Current?.Id);
        Assert.DoesNotContain("stall.give_water", wrong.HostEvents);
        _ = session.Say("Quiero harina.");
        Assert.Equal("k5-sell", session.Lessons.Current?.Id);
        Assert.Equal(1, bag.Count(TestItems.Flour));
        Assert.Equal(0, bag.Count(ItemId.Coin));
        _ = session.Say("Quiero pan.");
        Assert.Equal("k5-sell", session.Lessons.Current?.Id);
        Assert.Equal(bread, bag.Count(TestItems.Bread));
        _ = session.Say("Vendo pan.");
        Assert.Equal(0, bag.Count(TestItems.Bread));
        Assert.Equal(bread, bag.Count(ItemId.Coin));
        _ = LessonDriver.CompleteAll(session, lesson.Id);
    }

    [Fact]
    public void InterruptedDeliveryAndWrongQuantitiesKeepTheBakersPurchaseAvailable()
    {
        using var session = new VoxelSession(TestGame.BreadData, TestGame.Seed, GuideSession.DefaultStartedAt, TestGame.Route(), CreditRules.FullTyped);
        var lesson = session.Lessons.Book.Find("numeros-y-pan")!;
        SessionSkip.ToLesson(session, lesson.Id, lesson.Steps.ToList().FindIndex(s => s.Id == "b10-back"));
        var bag = session.Simulation.Inventory;
        _ = session.OpenTalk("baker");
        Assert.True(session.HandOverOpen);
        _ = session.Say("Aquí tienes la fruta.");
        session.EndTalk();
        Assert.Equal(5, bag.Count(ItemId.Wood));
        _ = session.OpenTalk("baker");
        Assert.True(session.HandOverOpen);
        _ = session.Say("Ayuda.");
        _ = session.Say("Aquí tienes la madera.");
        Assert.Equal(0, bag.Count(ItemId.Wood));
        Assert.Equal("b11-pay", session.Lessons.Current?.Id);
        var balance = bag.Count(ItemId.Coin);
        _ = session.Say("Gracias.");
        Assert.True(session.Lessons.AtPause);
        _ = session.Say("Quiero dos panes.");
        Assert.Equal(balance, bag.Count(ItemId.Coin));
        Assert.True(session.Lessons.Continue());
        Assert.Equal("b12-buy", session.Lessons.Current?.Id);
        session.EndTalk();
        _ = session.OpenTalk("baker");
        foreach (var line in new[] { "Quiero un pan.", "Quiero pan.", "Quiero tres panes." })
        {
            var wrong = session.Say(line);
            Assert.Equal("b12-buy", session.Lessons.Current?.Id);
            Assert.DoesNotContain("baker.sell_bread", wrong.HostEvents);
            Assert.Contains("dos panes", Assert.Single(wrong.EnglishNotes), StringComparison.Ordinal);
            Assert.Equal(balance, bag.Count(ItemId.Coin));
            Assert.Equal(0, bag.Count(TestItems.Bread));
        }

        _ = session.Say("Quiero dos panes.");
        Assert.Equal("b12-got", session.Lessons.Current?.Id);
        Assert.Equal(balance - 4, bag.Count(ItemId.Coin));
        Assert.Equal(2, bag.Count(TestItems.Bread));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AShortfallAllowsSellingWoodOrContinuingWithoutAnImaginaryPurchase(bool sellWood)
    {
        using var session = new VoxelSession(TestGame.BreadData, TestGame.Seed, GuideSession.DefaultStartedAt, TestGame.Route(), CreditRules.FullTyped);
        var lesson = session.Lessons.Book.Find("numeros-y-pan")!;
        SessionSkip.ToLesson(session, lesson.Id, lesson.Steps.ToList().FindIndex(s => s.Id == "b12-buy"));
        Assert.True(session.Simulation.TakeItems(ItemId.Coin, session.Simulation.Inventory.Count(ItemId.Coin)));
        _ = session.OpenTalk("baker");
        var shortfall = session.Say("Quiero dos panes.");
        Assert.Contains("Necesitas más monedas.", shortfall.GuideLines);
        Assert.Equal("b12-buy", session.Lessons.Current?.Id);
        if (sellWood)
        {
            session.EndTalk();
            Gather(session, 4);
            Stage.TeleportToNpc(session, "baker");
            _ = session.OpenTalk("baker");
            _ = session.Say("Vendo madera.");
            Assert.Equal(4, session.Simulation.Inventory.Count(ItemId.Coin));
            _ = session.Say("Quiero dos panes.");
            Assert.Equal(2, session.Simulation.Inventory.Count(TestItems.Bread));
            Assert.Equal("b12-got", session.Lessons.Current?.Id);
            Assert.True(session.Lessons.Continue());
        }
        else
        {
            Assert.True(session.Lessons.Skip());
            Assert.Equal(0, session.Simulation.Inventory.Count(TestItems.Bread));
        }

        Assert.Equal("b13-next", session.Lessons.Current?.Id);
        _ = LessonDriver.CompleteAll(session, lesson.Id);
    }

    [Fact]
    public void AnEarlierInvitationToBakeCannotTakeTheAnswerToAnInvitationToClass()
    {
        using var session = new VoxelSession(TestGame.BreadData, TestGame.Seed, GuideSession.DefaultStartedAt, TestGame.Route(), CreditRules.FullTyped);
        _ = session.TakeOrders("oven-wood");
        Stage.TeleportToNpc(session, "baker");
        _ = session.OpenTalk("baker");
        Assert.Equal("offering_bake", session.Conversation.StateOf("baker"));
        session.EndTalk();

        Stage.CountBookBefore(session, "un-pan");
        _ = session.OpenTalk("baker");
        Assert.Equal("un-pan", session.Lessons.OfferStandingAt("baker"));
        var answer = session.Say("Sí.");
        Assert.DoesNotContain("baker.start_bake", answer.HostEvents);
        Assert.Equal("un-pan", session.Lessons.Active?.Id);
    }

    [Fact]
    public void ReturningToTheStallWithoutABottleStillSuppliesOneForTheRiver()
    {
        using var session = TestGame.NewSessionWithShippedLessons();
        SessionSkip.Apply(session, 2);
        Stage.TeleportToNpc(session, "shopkeeper");
        _ = session.OpenTalk("shopkeeper", teachKeyWords: true);
        session.FinishKeyWords();
        _ = session.Say("Sí.");
        _ = session.Say("Hola.");
        Assert.True(session.Lessons.Skip());
        Assert.Equal("fill", session.Lessons.Current?.Id);
        session.EndTalk();

        _ = session.OpenTalk("shopkeeper", teachKeyWords: true);
        Assert.Equal(1, session.Simulation.Inventory.Count(ItemId.Bottle));
        session.EndTalk();
        Assert.True(Stage.Fill(session, Stage.WalkToWater(session, Stage.NearestRiver(session))) > 0);
        Stage.TeleportToNpc(session, "shopkeeper");
        _ = session.OpenTalk("shopkeeper");
        Assert.Equal("recap", session.Lessons.Current?.Id);
        _ = LessonDriver.DoStep(session);
        session.EndTalk();
        _ = session.OpenTalk("shopkeeper");
        Assert.Equal("en-la-tienda", session.Lessons.OfferStandingAt("shopkeeper"));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void EveryVillageClassOpensAtItsTeacherAndCanBeFinishedInOrder(bool teachKeyWords)
    {
        using var session = new VoxelSession(TestGame.BreadData, TestGame.Seed, GuideSession.DefaultStartedAt, TestGame.Route(), CreditRules.FullTyped);
        if (teachKeyWords)
        {
            Gather(session, LunaJourney.RequiredWood);
            Gather(session, LunaJourney.RequiredFruit, fruit: true);
            OpeningRun.HandOverAndWalk(session, takeLesson: true);
            Stage.TeleportToNpc(session, "innkeeper");
            _ = session.OpenTalk("innkeeper", teachKeyWords: true);
            _ = session.Say("Me llamo Sam.");
            _ = session.Say("Sí, por favor.");
            session.EndTalk();
            session.Step([]);
            session.Simulation.TeleportTo(session.SleepPlaces.Find("inn.bed")!.Cell);
            SaveGame.Sleep(session, SaveGame.Capture(session));
        }
        else
        {
            SessionSkip.Apply(session, 2);
        }

        var runner = session.Lessons;
        var bag = session.Simulation.Inventory;

        void Visit(string npc)
        {
            if (session.TalkOpen)
            {
                session.EndTalk();
            }

            Stage.TeleportToNpc(session, npc);
            _ = session.OpenTalk(npc, teachKeyWords);
            session.FinishKeyWords();
            _ = session.TakeOpening();
        }

        foreach (var lesson in runner.Book.Lessons.Where(l => !runner.IsDone(l.Id)))
        {
            Assert.Equal(lesson.Id, runner.NextLesson?.Id);
            Visit(lesson.Npc);
            Assert.Equal(lesson.Id, runner.OfferStandingAt(lesson.Npc));
            _ = session.Say("Sí, por favor.");
            Assert.Equal(lesson.Id, runner.Active?.Id);
            for (var guard = 0; runner.Current is { } step && guard < 100; guard++)
            {
                // The speaker we are leaving gives the walking instructions, including any pause.
                if (session.TalkOpen)
                {
                    Assert.Equal(runner.CurrentNpc, session.CurrentNpc);
                }

                if (runner.AtPause)
                {
                    Assert.True(runner.Continue());
                    continue;
                }

                if (step.Type == LessonStepType.Do)
                {
                    switch (step.Event)
                    {
                        case WorldEvents.BottleFilled:
                            session.EndTalk();
                            Assert.True(Stage.Fill(session, Stage.WalkToWater(session, Stage.NearestRiver(session))) > 0);
                            Visit(lesson.Npc);
                            break;
                        case WorldEvents.ItemGiven:
                            _ = session.Say(step.At == "baker" ? "Quiero dos panes, por favor." : "Quiero pan, por favor.");
                            break;
                        case WorldEvents.ItemPickedUp:
                            session.EndTalk();
                            Gather(session, step.Id == "b9-wood" ? 5 : 2);
                            break;
                        case WorldEvents.OrderDelivered:
                            Visit(step.At!);
                            Assert.NotNull(session.HandOverGoods());
                            break;
                        case WorldEvents.ItemCrafted:
                            session.EndTalk();
                            Gather(session, 2);
                            var bench = session.Scene.Point("workbench");
                            session.Simulation.TeleportTo(new BlockPos(bench.X, bench.Y + 1, bench.Z + 1));
                            session.Step([VoxelCommand.Craft(session.Recipes.Rules.ToList().FindIndex(static r => r.Output == ItemId.Torch))]);
                            Assert.Equal(1, bag.Count(ItemId.Torch));
                            Visit(lesson.Npc);
                            break;
                        case WorldEvents.TalkOpened:
                            Visit(step.At!);
                            break;
                        case WorldEvents.ProcedureDone:
                            session.EndTalk();
                            Bake(session);
                            break;
                        default:
                            Assert.Fail($"Unexpected task {lesson.Id}/{step.Id}");
                            break;
                    }

                    Assert.NotEqual(step.Id, runner.Current?.Id);
                    continue;
                }

                Assert.True(session.TalkOpen);
                if (step.Type == LessonStepType.Recap)
                {
                    Assert.Equal(2, step.Checks.Count);
                    Assert.False(runner.Continue());
                    Assert.False(runner.Skip());
                    Assert.False(runner.IsDone(lesson.Id));
                }

                Assert.Equal(StepOutcome.Done, LessonDriver.DoStep(session).Outcome);
            }

            Assert.True(runner.IsDone(lesson.Id), lesson.Id);
            Assert.Equal((lesson.Steps[^1].Id, StepOutcome.Done), runner.OutcomesOf(lesson.Id)[^1]);
            session.EndTalk();
            session.Step([]);
            if (lesson.Id == "el-pueblo")
            {
                Gather(session, 3, fruit: true);
                Visit("fisher");
                Assert.NotNull(session.HandOverGoods());
                Assert.Equal(2, bag.Count(ItemId.Coin));
                session.EndTalk();
            }

            if (lesson.Id == "el-mercado")
            {
                Assert.True(session.Pass.IsOpen);
            }
        }

        Assert.Null(runner.NextLesson);
        Assert.Equal(1, bag.Count(TestItems.Axe));
        Assert.Equal(1, bag.Count(TestItems.Flour));
        Assert.Equal(0, bag.Count(TestItems.Bread));
    }

    private static void Gather(VoxelSession session, int amount, bool fruit = false)
    {
        for (var i = 0; i < amount; i++)
        {
            var from = session.Simulation.Player.FeetBlock;
            var grid = session.Scene.Grid;
            var block = fruit ? OpeningRun.FindBerryBush(grid, from, out var stand) : OpeningRun.FindTrunk(grid, from, out stand);
            session.Simulation.TeleportTo(stand!.Value);
            Assert.True(VoxelWalker.Gather(session, block!.Value));
        }
    }

    private static void Bake(VoxelSession session)
    {
        Assert.Equal(StartOutcome.Started, session.StartProcedure("pan", "horno", true));
        _ = session.Say("Quiero madera.");
        var recipe = session.Data.Procedures.Find("pan")!;
        foreach (var id in session.Procedures.Order.ToList())
        {
            var step = recipe.Steps.Single(s => s.Id == id);
            Assert.Equal(ActOutcome.Right, session.ActInProcedure(step.ActUse, step.ActOn, step.Verb).Outcome);
        }

        Assert.Equal(ProcedureState.Done, session.Procedures.State);
        session.LeaveStation();
    }
}
