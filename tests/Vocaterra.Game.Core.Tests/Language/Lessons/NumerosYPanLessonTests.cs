using Vocaterra.Game.Core.Activities;
using Vocaterra.Game.Core.Content;
using Vocaterra.Game.Core.Event;
using Vocaterra.Game.Core.Items;
using Vocaterra.Game.Core.Language.Lessons;
using Vocaterra.Game.Core.Language.Words;
using Vocaterra.Game.Core.Session;
using Vocaterra.Game.Core.Tests.TestSupport;
using Vocaterra.Nlp.Es;
using Xunit.Abstractions;

namespace Vocaterra.Game.Core.Tests.Language.Lessons;

/// <summary>
/// Lesson 6, «Números y pan» (Z09, D-game-38): Luz's class at the bakery, <c>numeros-y-pan</c>, through the real core, step by step: the fifteen steps, what each said step credits (with a player
/// name that is not the default), Luz's questions, the build steps, the negation, the person, the verb (<c>puedo</c> against <c>voy a</c>, the <c>lemma</c> flag), the order the class gives at its
/// seventh step and what the class does when the order is already taken, done, put off or the wood already carried, the coins either way, and the baker's own answers outside the lesson.
/// </summary>
[Trait(TestSpeed.Trait, TestSpeed.Slow)]
public sealed class NumerosYPanLessonTests(ITestOutputHelper output)
{
    private const string LessonId = "numeros-y-pan";

    private static readonly string[] StepIds =
    [
        "b1-how", "b2-want", "b3-count", "b4-two", "b5-coins", "b6-help", "b7-order", "b8-plan", "b9-wood", "b10-back", "b11-pay", "b12-buy", "b12-got", "b13-next", "b14-bye", "b15-recap",
    ];

    private static LessonBook Book => TestGame.NewSessionWithShippedLessons().Lessons.Book;

    // «El pueblo» done in session 4 (Números y pan comes after it), then still session 4 at the baker: her class is offered and taken. A learner who did Mar's order would carry two coins; the
    // run of El pueblo in these tests brings no fruit to the fisher, so the coins of the second case are granted.
    private static VoxelSession SessionFourAtBaker(int wood = 0, int coins = 0, string player = "Mateo", int day = 4)
    {
        var session = ElPuebloLessonTests.AtStep("(after the last step)", player); // no step has this id: El pueblo runs to its end
        Assert.Equal(LessonStatus.Completed, session.Lessons.StatusOf("el-pueblo"));
        session.EndTalk();
        session.Lessons.CountAsCompleted("un-pan", 3);
        session.Lessons.CountAsCompleted("vendo-madera", 3);
        session.Day = day; // the lesson's own session is 4; on time El pueblo's plan is due at session 4 as the class's first review (b1-how asks it), and a learner a session late (day 5) gets the same review
        session.Sitting = day;
        if (wood > 0)
        {
            Assert.Equal(0, session.Simulation.GrantItems(ItemId.Wood, wood));
        }

        if (coins > 0)
        {
            Assert.Equal(0, session.Simulation.GrantItems(ItemId.Coin, coins));
        }

        Stage.TeleportToNpc(session, "baker");
        _ = session.OpenTalkForClass("baker");
        return session;
    }

    // The lesson as a learner who gets everything right does it, up to the step with this id.
    internal static VoxelSession AtStep(string stepId, int coins = 0, string player = "Mateo", int day = 4)
    {
        var session = SessionFourAtBaker(coins: coins, player: player, day: day);
        while (session.Lessons.Current is { } step && step.Id != stepId)
        {
            _ = Walk(session, step);
        }

        return session;
    }

    // One step: the wood is what the forest's edge gives (the step waits for the first piece, the order for all five); the purchase is said to the baker herself (a do step takes no
    // turn); a talk the step waits for is opened at that NPC; every other step is the driver's.
    private static LessonDriver.Done? Walk(VoxelSession session, LessonStep step)
    {
        if (step.Id == "b9-wood")
        {
            Assert.Equal(0, session.Simulation.GrantItems(ItemId.Wood, 5));
            return LessonDriver.DoStep(session);
        }

        if (step.Id == "b12-buy")
        {
            const string Purchase = "Quiero dos panes, por favor";
            var turn = session.Say(Purchase);
            return new LessonDriver.Done(step.Id, "do", Purchase, session.Lessons.OutcomesOf(LessonId).Single(o => o.StepId == step.Id).Outcome, turn.GuideLines, turn);
        }

        if (step is { Type: LessonStepType.Do, At: { } npc })
        {
            session.EndTalk();
            Stage.TeleportToNpc(session, npc);
            _ = session.OpenTalkForClass(npc);
            return null;
        }

        return LessonDriver.DoStep(session);
    }

    private static IEnumerable<(string StepId, StepOutcome Outcome)> Outcomes(VoxelSession session) => session.Lessons.OutcomesOf(LessonId).Select(static o => (o.StepId, o.Outcome));

    // ---- The lesson

    [Fact]
    public void NumerosYPanIsTheBakersLessonOfSessionFiveAfterElPuebloAndTheLearnerSpeaksInTenOfItsSixteenSteps()
    {
        var lesson = Book.Find(LessonId)!;

        Assert.Equal(StepIds, lesson.Steps.Select(static s => s.Id));
        Assert.Equal(("baker", 4, false, "el-pueblo", LessonLevels.A1), (lesson.Npc, lesson.Session, lesson.AutoStart, lesson.After, lesson.Level));
        Assert.StartsWith("Session 4", lesson.Objective, StringComparison.Ordinal);
        Assert.Contains("bakery", lesson.Objective, StringComparison.Ordinal); // the objective line names where to go: the bakery
        Assert.Contains("Números y pan", lesson.Objective, StringComparison.Ordinal);
        Assert.Contains("bakery", Book.Find("el-pueblo")!.Steps[^1].English, StringComparison.Ordinal); // and El pueblo's recap names it as the next place
        Assert.Contains("smith", lesson.Steps[^1].English, StringComparison.Ordinal); // and this recap names the smithy, the next class's place
        Assert.Equal(["baker"], lesson.Steps.Select(lesson.NpcOf).Distinct()); // no walk to the stall: the class stays at the bakery
        Assert.Equal(LessonStepType.Recap, lesson.Steps[^1].Type);
        Assert.Equal(10, lesson.Steps.Count(static s => s.Type is LessonStepType.Repeat or LessonStepType.Answer or LessonStepType.Review));
        Assert.Equal(["b2-want", "b5-coins", "b8-plan", "b13-next"], lesson.Steps.Where(static s => s.Build).Select(static s => s.Id));
        Assert.Equal(
            ["quiero-pan-por-favor", "quiero-dos-panes", "no-tengo-cuatro-monedas", "si-puedo-buscar-madera", "si-por-favor", "voy-a-buscar-madera", "gracias", "voy-a-comprar-pan", "adios"],
            lesson.TaughtPhrases);
        Assert.Equal(["b3-count"], lesson.Steps.Where(static s => s.Type == LessonStepType.Listen).Select(static s => s.Id));
        Assert.True(lesson.Steps.Single(static s => s.Id == "b3-count").HoldEnglish);
        Assert.Equal(["b9-wood", "b10-back", "b12-buy"], lesson.Steps.Where(static s => s.Type == LessonStepType.Do).Select(static s => s.Id));
        Assert.Equal("b1-how", lesson.Steps[0].Id);
        Assert.Equal(LessonStepType.Review, lesson.Steps[0].Type);
        foreach (var step in lesson.Steps.Where(static s => s.Line is not null))
        {
            Assert.Equal("baker", step.Line!.Speaker);
        }

        var morphology = TestGame.Bundle.SpanishMorphology();
        Assert.Equal(["puedo", "voy a buscar"], lesson.TaughtVerbs.Select(v => v.Text(morphology, TestGame.Data.Words.NearFuture)));
    }

    [Fact]
    public void LuzAsksEachQuestionAndSaysEachLineOfTheLesson()
    {
        var lesson = Book.Find(LessonId)!;
        var expected = new Dictionary<string, string>
        {
            ["b2-want"] = "¿Qué quieres?",
            ["b4-two"] = "¿Cuántos panes quieres?",
            ["b5-coins"] = "Dos panes, cuatro monedas. ¿Tienes cuatro monedas?",
            ["b6-help"] = "Necesito madera para el horno. ¿Puedes buscar madera?",
            ["b7-order"] = "Cinco bloques de madera. Te doy cuatro monedas. ¿Está bien?",
            ["b8-plan"] = "¡Gracias! ¿Qué vas a hacer ahora?",
            ["b13-next"] = "Mañana hay más pan. ¿Qué vas a hacer?",
            ["b14-bye"] = "¡Adiós! Hasta luego.",
        };

        Assert.Equal(expected, lesson.Steps.Where(static s => s.Type == LessonStepType.Answer).ToDictionary(static s => s.Id, static s => s.Line!.Text));
        Assert.Equal("Uno, dos, tres, cuatro, cinco. Tengo cinco panes.", lesson.Steps.Single(static s => s.Id == "b3-count").Line!.Text);
        Assert.Equal(["voy-a-comprar-pan", "bien-gracias"], lesson.Steps[0].Candidates!.Select(static c => c.Phrase));
        Assert.Equal(["¡Hola! ¿Qué vas a hacer hoy?", "¡Hola! ¿Qué tal?"], lesson.Steps[0].Candidates!.Select(static c => c.Line.Text));
        Assert.DoesNotContain("traes", lesson.Steps.Single(static s => s.Id == "b7-order").Line!.Text, StringComparison.Ordinal); // «traer» of her own offer is above A1
    }

    [Theory]
    [InlineData("Mateo", 0)]
    [InlineData("Sofía", 2)]
    public void ThePlayerWalksTheWholeClassWithTypedAnswersAndEveryStepEndsDone(string player, int coins)
    {
        // The coins the learner brings are two (the fisher's pay) or none; the class is true either way (b5), and the loaves cost the four Luz pays.
        var session = SessionFourAtBaker(coins: coins, player: player, day: 5);
        var first = session.Lessons.Current!;
        Assert.Equal(("b1-how", "voy-a-comprar-pan", "¡Hola! ¿Qué vas a hacer hoy?"), (first.Id, first.Phrase, first.Line!.Text)); // session 4's plan is due, asked by her
        Assert.Equal(coins, session.Simulation.Inventory.Count(ItemId.Coin));

        var done = new List<LessonDriver.Done>();
        while (session.Lessons.StatusOf(LessonId) == LessonStatus.InProgress)
        {
            var step = session.Lessons.Current!;
            if (step.Id == "b9-wood")
            {
                Assert.Equal("árbol", session.Pointer!.Place); // the arrow on the nearest tree, at the forest's edge
                Assert.Equal("Collect wood (madera) at the forest's edge", session.Lessons.HudLine);
            }

            if (Walk(session, step) is { } d)
            {
                done.Add(d);
            }

            if (step.Id == "b4-two")
            {
                // Z10: the request is the step's answer: nothing changes hands and Luz's shop answer does not come before the step that asks about the coins.
                Assert.DoesNotContain("Necesitas más monedas.", done[^1].Shown);
                Assert.Equal((coins, 0), (session.Simulation.Inventory.Count(ItemId.Coin), session.Simulation.Inventory.Count(TestItems.Bread)));
                Assert.DoesNotContain(session.Events.OfType<WorldEvent>(), static e => e.Name is WorldEvents.ItemTaken or WorldEvents.ItemGiven && e.Npc == "baker");
            }

            if (step.Id == "b11-pay")
            {
                Assert.Equal((coins + 4, 0), (session.Simulation.Inventory.Count(ItemId.Coin), session.Simulation.Inventory.Count(ItemId.Wood))); // the wood went, the pay came
            }
        }

        foreach (var d in done)
        {
            output.WriteLine($"{d.Id,-12} {d.Type,-8} {d.Sent,-30} {d.Turn?.Intent,-16} {d.Outcome}");
        }

        Assert.Equal(LessonStatus.Completed, session.Lessons.StatusOf(LessonId));
        Assert.Equal(5, session.Lessons.Record.Single(static r => r.LessonId == LessonId).CompletedSession);
        Assert.All(done, static d => Assert.Equal(StepOutcome.Done, d.Outcome));

        // The purchase: four coins for two loaves, said to Luz herself and not taken by the lesson.
        var purchase = done.Single(static d => d.Id == "b12-buy");
        Assert.Equal(("request_item", false), (purchase.Turn!.Intent, purchase.Turn.LessonHandled));
        Assert.Contains(purchase.Turn.GuideLines, static l => l.EndsWith("¡Gracias!", StringComparison.Ordinal));
        Assert.Equal((coins, 2), (session.Simulation.Inventory.Count(ItemId.Coin), session.Simulation.Inventory.Count(TestItems.Bread)));

        var turns = done.Where(static d => d.Turn is not null && d.Id != "b12-buy").ToList();
        Assert.Equal(
            [
                "Voy a comprar pan", "Quiero pan, por favor", "Quiero dos panes, por favor", "No tengo cuatro monedas", "Sí, puedo buscar madera", "Sí, por favor", "Voy a buscar madera", "Gracias",
                "Voy a comprar pan", "Adiós",
            ],
            turns.Select(static d => d.Sent));
        Assert.Equal(
            ["state_action", "state_want", "request_item", "state_have", "state_action", "confirm", "state_action", "thank", "state_action", "farewell"],
            turns.Select(static d => d.Turn!.Intent));
        Assert.All(turns, static d =>
        {
            Assert.True(d.Turn!.Communicated, d.Id);
            Assert.Empty(d.Turn.Errors);
            Assert.True(d.Turn.LessonHandled, d.Id);
            Assert.Equal("baker", d.Turn.Npc);
        });
        Assert.Contains(session.Events.OfType<WorldEvent>(), static e => e.Name == WorldEvents.ReviewAnswered && e.Detail == "voy-a-comprar-pan, lesson");

        // The order and the purchase in the log.
        var world = session.Events.OfType<WorldEvent>().ToList();
        Assert.Contains(world, static e => e.Name == WorldEvents.OrderAccepted && e.Detail == "oven-wood, lesson");
        Assert.Contains(world, static e => e.Name == WorldEvents.OrderDelivered && e.Npc == "baker" && e.Detail == "oven-wood");
        Assert.Contains(world, static e => e.Name == WorldEvents.ItemTaken && e.Npc == "baker" && e.Detail == "madera, order");
        Assert.Contains(world, static e => e.Name == WorldEvents.ItemGiven && e.Npc == "baker" && e.Detail == "moneda, order");
        Assert.Contains(world, static e => e.Name == WorldEvents.ItemTaken && e.Npc == "baker" && e.Detail == "moneda, request");
        Assert.Contains(world, static e => e.Name == WorldEvents.ItemGiven && e.Npc == "baker" && e.Detail == "pan, request");
        Assert.True(session.Objectives.Single(static o => o.Id == "oven-wood").Complete);
    }

    [Fact]
    public void TheLessonIsNotOfferedBeforeElPuebloIsDoneNorBeforeSessionFour()
    {
        var early = TestGame.NewSessionWithShippedLessons();
        early.Day = 3;
        early.Sitting = 3;
        Assert.Null(early.Lessons.OfferFor("baker"));

        var skipped = TestGame.NewSessionWithShippedLessons();
        skipped.Day = 4; // session 4 reached without session 3's lesson: Números y pan waits for it (after)
        skipped.Sitting = 4;
        Assert.Null(skipped.Lessons.OfferFor("baker"));
        Assert.Equal(LessonStatus.NotStarted, skipped.Lessons.StatusOf(LessonId));

        var session = SessionFourAtBaker();
        Assert.Equal(LessonId, session.Lessons.Active!.Id);
        Assert.True(session.Lessons.Engaged);
    }

    [Fact]
    public void TakenOnTimeAtSessionFourTheClassAsksElPueblosPlanAsItsFirstReview()
    {
        // Z11b (the owner's «Add a due phrase»): El pueblo's plan (voy-a-comprar-pan) was credited in session 3, so at session 4 it is due (the sitting changed, no gap),
        // and b1-how asks it. The late case (day 5) is the test below; the spacing rules are unchanged.
        var session = SessionFourAtBaker();
        var first = session.Lessons.Current!;
        Assert.Equal(("b1-how", "voy-a-comprar-pan", "¡Hola! ¿Qué vas a hacer hoy?"), (first.Id, first.Phrase, first.Line!.Text));
    }

    [Theory]
    [InlineData(4, true)]
    [InlineData(3, false)]
    public void TheLessonIsOfferedOnSessionFourOnceElPuebloIsDoneAndNotOnSessionThree(int day, bool offered)
    {
        // Z10b: the lesson's session is 4 (its json and its objective line), so it is on offer at Luz on session 4 with El pueblo (session 3) done.
        var session = NewSession();
        session.Lessons.CountAsCompleted("en-la-tienda", 2);
        session.Lessons.CountAsCompleted("el-pueblo", 3);
        session.Lessons.CountAsCompleted("un-pan", 3);
        session.Lessons.CountAsCompleted("vendo-madera", 3);
        session.Day = day;
        session.Sitting = day;
        Stage.TeleportToNpc(session, "baker");

        _ = session.OpenTalkForClass("baker");

        Assert.Equal(offered ? LessonId : null, session.Lessons.Active?.Id);
    }

    // ---- What each said step credits (with a player name that is not the default), and what it does not.

    [Theory]
    [InlineData("b2-want", "quiero pan por favor", "hola", "b3-count")]
    [InlineData("b2-want", "quiero pan", "adiós", "b3-count")]
    [InlineData("b2-want", "yo quiero pan por favor", "gracias", "b3-count")]
    [InlineData("b2-want", "quiero un pan, por favor", "hola", "b3-count")]
    [InlineData("b4-two", "quiero dos panes por favor", "hola", "b5-coins")]
    [InlineData("b4-two", "quiero dos panes", "adiós", "b5-coins")]
    [InlineData("b4-two", "dos panes, por favor", "gracias", "b5-coins")]
    [InlineData("b5-coins", "no tengo cuatro monedas", "hola", "b6-help")]
    [InlineData("b5-coins", "yo no tengo cuatro monedas", "adiós", "b6-help")]
    [InlineData("b5-coins", "no tengo monedas", "gracias", "b6-help")]
    [InlineData("b6-help", "sí puedo buscar madera", "hola", "b7-order")]
    [InlineData("b6-help", "puedo buscar madera", "gracias", "b7-order")]
    [InlineData("b6-help", "sí, yo puedo buscar madera", "adiós", "b7-order")]
    [InlineData("b7-order", "sí por favor", "hola", "b8-plan")]
    [InlineData("b7-order", "claro", "adiós", "b8-plan")]
    [InlineData("b7-order", "sí gracias", "gracias", "b8-plan")]
    [InlineData("b8-plan", "voy a buscar madera", "hola", "b9-wood")]
    [InlineData("b8-plan", "yo voy a buscar madera", "gracias", "b9-wood")]
    [InlineData("b11-pay", "gracias", "hola", "b12-buy")]
    [InlineData("b11-pay", "muchas gracias", "adiós", "b12-buy")]
    [InlineData("b13-next", "voy a comprar pan", "hola", "b14-bye")]
    [InlineData("b13-next", "yo voy a comprar pan", "gracias", "b14-bye")]
    [InlineData("b14-bye", "adiós", "hola", "b15-recap")]
    [InlineData("b14-bye", "hasta luego", "gracias", "b15-recap")]
    public void EachSaidStepCreditsItsPhraseAndMissesAnotherIntent(string stepId, string right, string wrong, string next)
    {
        var session = AtStep(stepId, player: "Sofía");
        _ = session.Say(wrong);
        Assert.Equal(stepId, session.Lessons.Current!.Id); // not credited

        _ = session.Say(right);

        Assert.Equal(next, session.Lessons.Current!.Id);
        Assert.Contains((stepId, StepOutcome.Done), Outcomes(session));
    }

    [Fact]
    public void TheCountStepIsAListenStepWithItsEnglishHeldAndOnlyTheFiveLoavesAreRight()
    {
        var session = AtStep("b3-count");
        var step = session.Lessons.Current!;

        Assert.Equal((LessonStepType.Listen, true, 0), (step.Type, step.HoldEnglish, step.Correct));
        Assert.Equal(["She has five loaves.", "She has one loaf.", "She has ten loaves."], step.Options);
        Assert.True(session.Lessons.Pick(1));
        Assert.Equal("b3-count", session.Lessons.Current!.Id); // a wrong pick is not the step's end
        Assert.True(session.Lessons.Pick(0));
        Assert.True(session.Lessons.Continue());
        Assert.Equal("b4-two", session.Lessons.Current!.Id);
    }

    // ---- The coins either way, the negation and the person.

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    [InlineData(3)]
    public void TheCoinsAnswerIsTrueWhateverTheLearnerCarriesBelowFourAndNothingIsBoughtBeforeTheOrder(int coins)
    {
        var session = AtStep("b4-two", coins);

        var asked = session.Say("Quiero dos panes, por favor");
        Assert.Equal("request_item", asked.Intent);
        Assert.Equal("b5-coins", session.Lessons.Current!.Id);
        Assert.Equal((coins, 0), (session.Simulation.Inventory.Count(ItemId.Coin), session.Simulation.Inventory.Count(TestItems.Bread))); // two loaves are four coins

        var turn = session.Say("No tengo cuatro monedas");

        Assert.True(turn.Negated);
        Assert.Equal("b6-help", session.Lessons.Current!.Id);
        Assert.Equal(coins, session.Simulation.Inventory.Count(ItemId.Coin));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    [InlineData(3)]
    public void TheRequestAtB4IsTheStepsAnswerAndLuzSaysNothingOfCoinsBeforeB5AsksAndTheLoavesAreStillBoughtAtB12(int coins)
    {
        // Z10: a lesson step that waits for the learner's line takes the line as its answer (GuideScene.LessonHolds): «Quiero dos panes» at «¿Cuántos panes quieres?» is no purchase, so there is no
        // «Necesitas más monedas.» (baker.cant_pay) before b5 asks about the coins; what the bag cannot pay is not sold, as before. The do step b12-buy is the class's own purchase.
        var session = AtStep("b4-two", coins);
        var events = session.Events.Count;

        var turn = session.Say("Quiero dos panes, por favor");

        Assert.Equal("request_item", turn.Intent);
        Assert.True(turn.LessonHandled);
        Assert.Equal("b5-coins", session.Lessons.Current!.Id);
        Assert.DoesNotContain("Necesitas más monedas.", turn.GuideLines); // Luz's shop answer
        Assert.DoesNotContain("baker.cant_pay", turn.HostEvents);
        Assert.DoesNotContain(session.Events.Skip(events).OfType<WorldEvent>(), static e => e.Name is WorldEvents.ItemTaken or WorldEvents.ItemGiven);
        Assert.Equal((coins, 0), (session.Simulation.Inventory.Count(ItemId.Coin), session.Simulation.Inventory.Count(TestItems.Bread)));

        // At b12 the purchase is the class's own and Luz sells (four coins in the bag by then: the order paid them).
        var at12 = AtStep("b12-buy", coins);
        Assert.Equal(coins + 4, at12.Simulation.Inventory.Count(ItemId.Coin));
        var bought = at12.Say("Quiero dos panes, por favor");
        Assert.Contains(bought.GuideLines, static l => l.EndsWith("¡Gracias!", StringComparison.Ordinal));
        Assert.Equal((coins, 2), (at12.Simulation.Inventory.Count(ItemId.Coin), at12.Simulation.Inventory.Count(TestItems.Bread)));
    }

    [Theory]
    [InlineData(0, "Quiero dos panes, por favor")]
    [InlineData(2, "Quiero un pan, por favor")]
    [InlineData(2, "Quiero pan, por favor")]
    [InlineData(3, "Quiero un pan, por favor")]
    [InlineData(4, "Quiero dos panes, por favor")]
    [InlineData(4, "Quiero un pan, por favor")]
    [InlineData(4, "Quiero pan, por favor")]
    public void NoLoafIsSoldNorCoinSpentAtB4WhateverTheLearnerCarriesAndB12StillSellsTwoLoaves(int coins, string line)
    {
        // Z10b: holdShop stops the sale itself, not only the miss answers: the line is the step's answer, whatever it asks for and whatever the bag could pay.
        var session = AtStep("b4-two", coins);
        var events = session.Events.Count;

        var turn = session.Say(line);

        Assert.True(turn.LessonHandled);
        Assert.DoesNotContain("baker.sell_bread", turn.HostEvents);
        Assert.DoesNotContain(session.Events.Skip(events).OfType<WorldEvent>(), static e => e.Name is WorldEvents.ItemTaken or WorldEvents.ItemGiven);
        Assert.Equal((coins, 0), (session.Simulation.Inventory.Count(ItemId.Coin), session.Simulation.Inventory.Count(TestItems.Bread)));

        var at12 = AtStep("b12-buy", coins);
        Assert.Equal(coins + 4, at12.Simulation.Inventory.Count(ItemId.Coin));
        _ = at12.Say("Quiero dos panes, por favor");
        Assert.Equal((coins, 2), (at12.Simulation.Inventory.Count(ItemId.Coin), at12.Simulation.Inventory.Count(TestItems.Bread)));
    }

    [Fact]
    public void LuzsBakeOfferComesAfterTheClassWhenAClassIsOfferedAndAtOnceWhenNoClassIs()
    {
        // Z10 (the owner's item 5): «¿Quieres hacer pan?» (baker.offer_bake, W10) opened the talk before the class's first line, because the opening runs before the class is offered and the offer
        // is a yes-or-no that keeps the class from being offered at all. A class open at Luz is now first; the offer is made at a talk with no class on offer.
        const string BakeOffer = "¿Quieres hacer pan?";
        var offered = SessionFourAtBakerWithoutTalk(Bakery());
        var opening = offered.OpenTalk("baker");
        Assert.DoesNotContain(BakeOffer, opening.Lines);
        Assert.Equal(LessonId, offered.Lessons.OfferStandingAt("baker")); // the class is the one offer of this talk
        _ = offered.Say("No, gracias."); // put off today
        offered.EndTalk();
        Stage.TeleportToNpc(offered, "baker");
        Assert.Null(offered.Lessons.ClassOfferedAt("baker")); // a No ends the class offer for the day
        Assert.Contains(BakeOffer, offered.OpenTalk("baker").Lines); // the offer is Luz's again

        var none = Bakery();
        _ = none.TakeOrders();
        none.Day = 3;
        none.Sitting = 3; // lesson 6 is not open: it waits for El pueblo
        Stage.TeleportToNpc(none, "baker");
        Assert.Contains(BakeOffer, none.OpenTalk("baker").Lines);
    }

    [Fact]
    public void APractiseAgainOfTheClassBeforeAnyBakeOpensLuzIdleAndTheDaysBakeOfferIsNotSpent()
    {
        // Z10b: the bake offer needs the same guard as the order and land offers (Lessons.OwnsConversation): on a replay the class is completed, so no class is "on offer", and the offer was
        // made, stripped of its line and spent, and a «sí» could open the oven mid-lesson.
        var session = SessionFourAtBakerWithoutTalk(Bakery());
        session.Lessons.CountAsCompleted(LessonId, 4);
        Assert.Empty(session.Procedures.Progress.Known);
        var stations = 0;
        session.StationRequested += (_, _) => stations++;
        Assert.True(session.Lessons.RequestReplay(LessonId));

        _ = session.OpenTalk("baker");

        Assert.Equal("idle", session.Conversation.StateOf("baker"));
        Assert.Empty(session.OffersMadeToday);
        Assert.Equal(LessonId, session.Lessons.Active?.Id);

        var turn = session.Say("Sí, por favor");

        Assert.DoesNotContain("baker.start_bake", turn.HostEvents);
        Assert.Equal(0, stations);
        Assert.NotEqual(ProcedureState.InRun, session.Procedures.State);
    }

    // The session four of the class tests, at the baker with no talk opened yet.
    private static VoxelSession Bakery() => new(ProcedureRig.Data(), TestGame.Seed, GuideSession.DefaultStartedAt, TestGame.Route(), CreditRules.FullTyped); // the bundle's lessons with the test oven (the shipped data has no station in a test)

    private static VoxelSession SessionFourAtBakerWithoutTalk(VoxelSession session)
    {
        Stage.CountLunasClassesDone(session);
        _ = session.TakeOrders(); // not about the orders' offers (issue #54): Luz's oven order is taken, so her opening offers the bake or the class
        session.Lessons.CountAsCompleted("en-la-tienda", 2);
        session.Lessons.CountAsCompleted("el-pueblo", 4);
        session.Day = 4;
        session.Sitting = 4;
        Stage.TeleportToNpc(session, "baker");
        return session;
    }

    [Theory]
    [InlineData("tengo cuatro monedas")]
    [InlineData("sí tengo cuatro monedas")]
    public void SayingYouHaveTheCoinsAtTheCoinsStepIsAMissWithItsNegationRetry(string said)
    {
        var session = AtStep("b5-coins");

        var turn = session.Say(said);

        Assert.False(turn.Negated);
        Assert.Equal("b5-coins", session.Lessons.Current!.Id); // not credited
        Assert.Equal("You do not have them: say no tengo.", session.Lessons.View!.Hint);
    }

    [Theory]
    [InlineData("no puedo buscar madera")]
    [InlineData("no, no puedo buscar madera")]
    public void SayingYouCannotLookForWoodAtTheHelpStepIsAMissWithItsNegationRetry(string said)
    {
        var session = AtStep("b6-help");

        var turn = session.Say(said);

        Assert.True(turn.Negated);
        Assert.Equal("b6-help", session.Lessons.Current!.Id); // not credited: the step is «sí, puedo»
        Assert.Equal("She asks if you can look for wood: if you can, say yes. Sí, puedo buscar madera.", session.Lessons.View!.Hint);
    }

    [Theory]
    [InlineData("b2-want", "quieres pan por favor", "quiero means I want")]
    [InlineData("b4-two", "quieres dos panes por favor", "quiero means I want")]
    [InlineData("b5-coins", "no tienes cuatro monedas", "tengo means I have")]
    [InlineData("b6-help", "sí puedes buscar madera", "puedo means I can")]
    [InlineData("b6-help", "puedes buscar madera", "puedo means I can")]
    [InlineData("b8-plan", "vas a buscar madera", "voy a buscar")]
    [InlineData("b13-next", "vas a comprar pan", "voy a comprar")]
    public void TheWrongPersonIsTheStepsPersonRetry(string stepId, string said, string hint)
    {
        var session = AtStep(stepId);

        var turn = session.Say(said);

        Assert.True(turn.Communicated, said);
        Assert.Equal(stepId, session.Lessons.Current!.Id);
        Assert.Contains(hint, session.Lessons.View!.Hint, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("busco madera")]
    [InlineData("busqué madera")]
    public void ThePresentOrThePastAtThePlanStepIsAMissWithATenseRetry(string said)
    {
        var session = AtStep("b8-plan");

        var turn = session.Say(said);

        Assert.True(turn.Communicated, said);
        Assert.Equal("b8-plan", session.Lessons.Current!.Id);
        Assert.Contains("“voy a buscar”", session.Lessons.View!.Hint, StringComparison.Ordinal);
        _ = session.Say("Voy a buscar madera");
        Assert.Equal("b9-wood", session.Lessons.Current!.Id);
    }

    [Theory]
    [InlineData("luego busco madera")]
    [InlineData("después busco madera")]
    public void APlanInThePresentWithAFutureTimeWordIsCreditedWithTheNote(string said)
    {
        var session = AtStep("b8-plan");

        var turn = session.Say(said);

        Assert.True(turn.Communicated, said);
        Assert.Equal("b9-wood", session.Lessons.Current!.Id);
        Assert.Contains(("b8-plan", StepOutcome.Done), Outcomes(session));
        Assert.Equal(Book.Find(LessonId)!.Steps.Single(static s => s.Id == "b8-plan").PresentNote, session.Lessons.View!.Hint);
    }

    // ---- The verb: puedo and voy a are told apart (G3, the lemma flag).

    [Fact]
    public void ThePlanOfTheNextStepIsNotCreditedAtThePuedoStepAndPuedoIsNotCreditedAtThePlanStep()
    {
        var puedo = AtStep("b6-help");
        Assert.Equal("poder", puedo.Lessons.Current!.Lemma);
        var asPlan = puedo.Say("Sí, voy a buscar madera"); // the core reads both as state_action: the step reads the verb
        Assert.True(asPlan.Communicated);
        Assert.Equal("b6-help", puedo.Lessons.Current!.Id);
        Assert.Contains("puedo", puedo.Lessons.View!.Hint, StringComparison.Ordinal);
        _ = puedo.Say("puedo buscar madera"); // the second try, said right
        Assert.Equal("b7-order", puedo.Lessons.Current!.Id);
        var again = AtStep("b6-help");
        _ = again.Say("voy a buscar madera"); // a plan, with or without the «sí», is not «puedo»
        Assert.Equal("b6-help", again.Lessons.Current!.Id);
        Assert.Contains("puedo", again.Lessons.View!.Hint, StringComparison.Ordinal);

        var plan = AtStep("b8-plan");
        Assert.Null(plan.Lessons.Current!.Lemma); // the plan's own verb is told by its tense: puedo is a present, and a present with a future time word is right too
        var asCan = plan.Say("puedo buscar madera");
        Assert.True(asCan.Communicated);
        Assert.Equal("b8-plan", plan.Lessons.Current!.Id); // refused: the plan is voy a, not puedo
        Assert.Contains("“voy a buscar”", plan.Lessons.View!.Hint, StringComparison.Ordinal);
        _ = plan.Say("voy a buscar madera");
        Assert.Equal("b9-wood", plan.Lessons.Current!.Id);
    }

    // ---- The build steps.

    [Theory]
    [InlineData("b2-want", "Quiero pan, por favor.")]
    [InlineData("b5-coins", "No tengo cuatro monedas.")]
    [InlineData("b8-plan", "Voy a buscar madera.")]
    [InlineData("b13-next", "Voy a comprar pan.")]
    public void ABuildStepShowsOnlyTheEnglishCueUntilHelp(string stepId, string spanish)
    {
        var session = AtStep(stepId);

        var view = session.Lessons.View!;

        var step = session.Lessons.Current!;
        Assert.False(string.IsNullOrWhiteSpace(view.English));
        Assert.Null(view.Hint);
        Assert.Equal(step.Line!.Text, view.Spanish); // Luz's line is all the Spanish an answer step shows; the answer is the learner's to build
        Assert.NotEqual(spanish, view.Spanish);
        Assert.False(session.Lessons.Focus!.Card);
        Assert.True(session.Lessons.Help());
        Assert.Contains(spanish, session.Lessons.View!.Hint, StringComparison.Ordinal);
    }

    [Fact]
    public void TheFirstTimeTheFormsAreMetTheirSpanishIsShownAtThePuedoAndOrderSteps()
    {
        var help = AtStep("b6-help");
        Assert.Contains("Puedo is “I can”", help.Lessons.View!.English, StringComparison.Ordinal);
        Assert.False(help.Lessons.Current!.Build); // puedo is new: the step shows it
        Assert.Contains("“Quiero dos panes, por favor”", AtStep("b4-two").Lessons.View!.English, StringComparison.Ordinal);
    }

    [Fact]
    public void NoSaidLineIsRepeatedAtTheNextSaidStepAndTheNumbersAreHeardFirst()
    {
        var session = TestGame.NewSessionWithShippedLessons();
        var lesson = session.Lessons.Book.Find(LessonId)!;
        var said = lesson.Steps.Where(static s => s.Phrase is not null && s.Type != LessonStepType.Review).Select(s => (s.Id, Spanish: session.Phrases.Find(s.Phrase!)!.Spanish)).ToList();

        for (var i = 1; i < said.Count; i++)
        {
            Assert.DoesNotContain(Strip(said[i - 1].Spanish), Strip(said[i].Spanish), StringComparison.Ordinal); // the owner's no-echo rule (Z04b)
        }

        Assert.Equal(["b3-count"], lesson.Steps.Where(static s => s.Line!?.Text.Contains("cinco", StringComparison.Ordinal) == true).Select(static s => s.Id)); // «cuatro» and «dos» are said only after she has said them
    }

    private static string Strip(string text) => new([.. text.ToLowerInvariant().Where(char.IsLetter)]);

    // ---- The order the class gives (oven-wood, lessonStep b7-order) and the cases the free talk allows before the class.

    private const string LuzOffers = "¿Me traes cinco bloques de madera para el horno? Te pago cuatro monedas.";

    private static VoxelSession NewSession(string player = "Mateo")
    {
        var session = new VoxelSession(TestGame.Data.ForPlayer(player), TestGame.Seed, GuideSession.DefaultStartedAt, TestGame.Route(), CreditRules.FullTyped);
        Stage.CountLunasClassesDone(session);
        return session;
    }

    // The class opened at the baker in session 5 on a session where El pueblo is done by count (the free-talk cases begin before it).
    private static VoxelSession OpenTheClass(VoxelSession session)
    {
        session.Lessons.CountAsCompleted("en-la-tienda", 2);
        session.Lessons.CountAsCompleted("el-pueblo", 4);
        session.Day = 4;
        session.Sitting = 4;
        Stage.TeleportToNpc(session, "baker");
        _ = session.OpenTalkForClass("baker");
        Assert.Equal(LessonId, session.Lessons.Active?.Id);
        return session;
    }

    [Fact]
    public void TheClassGivesTheOrderAtItsSeventhStepAndTheAnswerIsTheStepsNotTheOffers()
    {
        var session = AtStep("b7-order");
        Assert.False(session.HasOrder("oven-wood"));
        Assert.Null(session.OrderOffered); // the class owns the talk: no yes-or-no offer stands beside the step
        Assert.Equal((LessonId, "b7-order"), (TestGame.Data.Objectives.Find("oven-wood")!.Lesson, TestGame.Data.Objectives.Find("oven-wood")!.LessonStep));

        var turn = session.Say("Sí, por favor");

        Assert.Contains(session.Events.OfType<WorldEvent>(), static e => e.Name == WorldEvents.OrderAccepted && e.Detail == "oven-wood, lesson");
        Assert.Equal("confirm", turn.Intent);
        Assert.Equal("b8-plan", session.Lessons.Current!.Id);
        Assert.Single(session.GivenOrders, "oven-wood");
    }

    [Fact]
    public void ANoAtTheOrderStepLeavesTheJobAndGoesToRecap()
    {
        var session = AtStep("b7-order");

        var turn = session.Say("No");

        Assert.Equal("deny", turn.Intent);
        Assert.Equal("b15-recap", session.Lessons.Current!.Id);
        Assert.Contains(("b7-order", StepOutcome.Skipped), Outcomes(session));
        Assert.False(session.HasOrder("oven-wood"));
    }

    [Fact]
    public void WhenTheClassIsOpenLuzOffersTheClassAndNotTheOrderAndANoToTheClassLetsHerOfferTheOrderNext()
    {
        var session = NewSession();
        session.Lessons.CountAsCompleted("en-la-tienda", 2);
        session.Lessons.CountAsCompleted("el-pueblo", 4);
        session.Day = 4;
        session.Sitting = 4;
        Stage.TeleportToNpc(session, "baker");

        var opening = session.OpenTalk("baker");

        Assert.DoesNotContain(LuzOffers, opening.Lines); // the class that tells the order is offered in its place
        Assert.Null(session.OrderOffered);
        Assert.Equal(LessonId, session.Lessons.OfferStandingAt("baker"));

        _ = session.Say("No, gracias."); // put off: no class today
        session.EndTalk();
        Assert.False(session.HasOrder("oven-wood"));
        Stage.TeleportToNpc(session, "baker");

        Assert.Equal([LuzOffers], session.OpenTalk("baker").Lines); // the order is hers to offer now
        Assert.Equal("oven-wood", session.OrderOffered);
    }

    [Fact]
    public void AnOrderPutOffWithANoIsAskedAgainByTheClassAndGivenThere()
    {
        // The player met Luz before the class was open and said no to her order.
        var session = NewSession();
        Stage.TeleportToNpc(session, "baker");
        Assert.Equal([LuzOffers], session.OpenTalk("baker").Lines);
        _ = session.Say("No.");
        session.EndTalk();
        Assert.False(session.HasOrder("oven-wood"));
        Assert.Contains("oven-wood", session.OrdersDeclinedToday);

        // The class opens the same day (the offer is the class's), and its seventh step asks again and gives the order.
        _ = OpenTheClass(session);
        while (session.Lessons.Current is { } step && step.Id != "b7-order")
        {
            _ = Walk(session, step);
        }

        Assert.Equal("b7-order", session.Lessons.Current!.Id);
        Assert.False(session.HasOrder("oven-wood"));
        _ = session.Say("Sí, por favor");
        Assert.Contains(("b7-order", StepOutcome.Done), Outcomes(session));
    }

    [Fact]
    public void AnOrderTakenBeforeTheClassIsNotAskedForAgainTheStepIsSkippedAndNothingIsGivenTwice()
    {
        // The player met Luz before the class was open (her talk offered the order) and said yes.
        var session = NewSession();
        Stage.TeleportToNpc(session, "baker");
        Assert.Equal([LuzOffers], session.OpenTalk("baker").Lines);
        _ = session.AcceptOrder();
        session.EndTalk();
        Assert.True(session.HasOrder("oven-wood"));
        Assert.Single(session.Events.OfType<WorldEvent>(), static e => e.Name == WorldEvents.OrderAccepted && e.Detail == "oven-wood, offer");

        _ = OpenTheClass(session);
        var asked = new List<string>();
        while (session.Lessons.Current is { } step && step.Id != "b8-plan")
        {
            asked.Add(step.Id);
            Assert.NotEqual("b7-order", step.Id); // Luz does not ask for what she was already promised
            _ = Walk(session, step);
        }

        Assert.Equal("b8-plan", session.Lessons.Current!.Id);
        Assert.Contains("b6-help", asked); // «puedo» is still asked: the step before the order is the class's own
        Assert.Contains(("b7-order", StepOutcome.Skipped), Outcomes(session));
        Assert.Single(session.Events.OfType<WorldEvent>(), static e => e.Name == WorldEvents.OrderAccepted); // not given a second time
        Assert.Single(session.GivenOrders, "oven-wood");
    }

    [Fact]
    public void AnOrderAlreadyDeliveredBeforeTheClassIsNotAskedForAgainEitherAndItsWoodStepsEndByThemselves()
    {
        var session = NewSession();
        Stage.TeleportToNpc(session, "baker");
        _ = session.OpenTalk("baker");
        _ = session.AcceptOrder();
        session.EndTalk();
        _ = session.Simulation.GrantItems(ItemId.Wood, 5);
        _ = session.OpenTalk("baker"); // the wood is handed over in Spanish (D-game-27)
        _ = session.HandOverGoods();
        session.EndTalk();
        Assert.True(session.Objectives.Single(static o => o.Id == "oven-wood").Complete);
        Assert.Equal(4, session.Simulation.Inventory.Count(ItemId.Coin));

        _ = OpenTheClass(session);
        while (session.Lessons.Current is { } step && step.Id != "b11-pay")
        {
            Assert.NotEqual("b7-order", step.Id);
            _ = Walk(session, step);
        }

        Assert.Contains(("b7-order", StepOutcome.Skipped), Outcomes(session));
        Assert.Contains(session.Events.OfType<LessonEvent>(), static e => e.StepId == "b10-back" && e.Detail == "delivered before");
        // The four coins the order paid are still in the bag at b4 (Z10b: the step holds the shop, so the exact answer «Quiero dos panes» buys nothing there); b12-buy is the class's own purchase and
        // sells the two loaves with the coins the player had.
        Assert.Equal((4, 0), (session.Simulation.Inventory.Count(ItemId.Coin), session.Simulation.Inventory.Count(TestItems.Bread)));
        while (session.Lessons.StatusOf(LessonId) == LessonStatus.InProgress)
        {
            _ = Walk(session, session.Lessons.Current!);
        }

        Assert.True(session.Lessons.IsDone(LessonId));
        Assert.Equal((0, 2), (session.Simulation.Inventory.Count(ItemId.Coin), session.Simulation.Inventory.Count(TestItems.Bread))); // the four coins of the order bought the two loaves of b12
    }

    [Fact]
    public void ALessonPausedAtTheOrderStepAndTakenUpAgainAsksTheOrderStepAgain()
    {
        // Closing before answering leaves the invitation open and the job unaccepted.
        var session = AtStep("b7-order");
        Assert.False(session.HasOrder("oven-wood"));
        session.EndTalk();
        Stage.TeleportToNpc(session, "baker");

        _ = session.OpenTalkForClass("baker");

        Assert.Equal("b7-order", session.Lessons.Current!.Id);
        Assert.DoesNotContain(("b7-order", StepOutcome.Skipped), Outcomes(session));
    }

    [Fact]
    public void TheShippedOrderNamesTheClassAndItsStepAndTheClassHasTheWoodAndTheDeliveryAfterIt()
    {
        var order = TestGame.Data.Objectives.Find("oven-wood")!;
        var lesson = Book.Find(LessonId)!;

        Assert.Equal((LessonId, "b7-order"), (order.Lesson, order.LessonStep));
        var told = lesson.Steps.ToList().FindIndex(static s => s.Id == "b7-order");
        var delivery = lesson.Steps.ToList().FindIndex(static s => s.Type == LessonStepType.Do && s.Trigger?.Event == WorldEvents.OrderDelivered && s.Trigger.Detail == "oven-wood");
        Assert.True(told < delivery, "the order is told before the step that waits for its delivery");
        Assert.Empty(GameDataValidator.Validate(TestGame.Data));
    }

    [Fact]
    public void ALearnerWhoArrivesWithTheWoodIsPaidAtTheDeliveryStepAndTheClassTakenLateGoesOn()
    {
        // The wood may come first. Luz's class tells the order, so she offers the class and not the order (issue #54): the first talk takes nothing, the class gives the order at
        // b7-order, and the wood is handed over at the step that waits for it, so «Voy a buscar madera» comes before her thanks, as V14 meant.
        var session = SessionFourAtBaker(wood: 5);
        Assert.Equal(LessonId, session.Lessons.Active!.Id);
        Assert.False(session.HasOrder("oven-wood"));
        Assert.Equal(5, session.Simulation.Inventory.Count(ItemId.Wood));
        while (session.Lessons.Current is { Id: not "b9-wood" } step)
        {
            _ = Walk(session, step);
        }

        Assert.True(session.HasOrder("oven-wood")); // given at b7-order
        Assert.Contains(session.Events.OfType<WorldEvent>(), static e => e.Name == WorldEvents.OrderAccepted && e.Detail == "oven-wood, lesson");
        Assert.Contains(session.Events.OfType<LessonEvent>(), static e => e is { Kind: LessonEventKind.StepDone, StepId: "b9-wood", Detail: "held before" }); // the bag held the five already
        while (session.Lessons.Current is { Id: not "b11-pay" } step)
        {
            _ = Walk(session, step);
        }

        Assert.True(session.Objectives.Single(static o => o.Id == "oven-wood").Complete);
        Assert.DoesNotContain(session.Events.OfType<LessonEvent>(), static e => e.StepId == "b10-back" && e.Detail == "delivered before"); // delivered at its own step
    }

    [Fact]
    public void AStepWaitingForAPickupIsNotDoneWhenTheBagHoldsFewerThanTheOrderNeeds()
    {
        // QA-progression-4: the wood step waited for a pickup although the five wood the order asks for were in the bag already (V23a); two of five still wait.
        var held = SessionFourAtBaker(wood: 0);
        _ = held.Simulation.GrantItems(ItemId.Wood, 2); // after the first talk, which would have taken them (L01)
        while (held.Lessons.Current is { Id: not "b8-plan" } step)
        {
            _ = Walk(held, step);
        }

        _ = Walk(held, held.Lessons.Current!); // the plan is said; the wood step is entered and waits: two of five
        Assert.Equal("b9-wood", held.Lessons.Current!.Id);
        Assert.DoesNotContain(held.Events.OfType<LessonEvent>(), static e => e is { Kind: LessonEventKind.StepDone, StepId: "b9-wood" });
    }

    // ---- The baker outside the lesson

    [Fact]
    public void TheBakerSellsTwoLoavesForFourCoinsAndWithThreeCoinsSellsNothingAndSaysSo()
    {
        var session = TestGame.NewSessionWithShippedLessons().TakeOrders(); // session 1: Números y pan is not unlocked, so she talks as herself (her order taken, issue #54)
        Stage.TeleportToNpc(session, "baker");
        Assert.Equal(["¡Hola!"], session.OpenTalkForClass("baker").Lines); // she greets at every talk
        Assert.Equal(["El pan cuesta dos monedas."], session.Say("¿Cuánto cuesta?").GuideLines);
        Assert.Equal(["Aquí hay pan. ¿Cuántos panes quieres?"], session.Say("¿Hay pan?").GuideLines);

        _ = session.Simulation.GrantItems(ItemId.Coin, 3);
        var short1 = session.Say("Quiero dos panes, por favor"); // two loaves are four coins
        Assert.Equal(("request_item", "2"), (short1.Intent, short1.Slots["qty"]));
        Assert.Equal(["Necesitas más monedas."], short1.GuideLines); // her line of the sale is not said; cant_pay is
        Assert.Equal((3, 0), (session.Simulation.Inventory.Count(ItemId.Coin), session.Simulation.Inventory.Count(TestItems.Bread)));
        Assert.DoesNotContain(session.Events.OfType<WorldEvent>(), static e => e.Name is WorldEvents.ItemTaken or WorldEvents.ItemGiven && e.Npc == "baker");

        _ = session.Simulation.GrantItems(ItemId.Coin, 1);
        var bought = session.Say("Quiero dos panes, por favor");
        Assert.Single(bought.GuideLines, static l => l.EndsWith("¡Gracias!", StringComparison.Ordinal));
        Assert.Equal((0, 2), (session.Simulation.Inventory.Count(ItemId.Coin), session.Simulation.Inventory.Count(TestItems.Bread)));
        Assert.Contains(session.Events.OfType<WorldEvent>(), static e => e.Name == WorldEvents.ItemTaken && e.Npc == "baker" && e.Detail == "moneda, request");
        Assert.Contains(session.Events.OfType<WorldEvent>(), static e => e.Name == WorldEvents.ItemGiven && e.Npc == "baker" && e.Detail == "pan, request");
    }

    [Fact]
    public void TheOrderOfWoodIsOfferedByLuzAndBringingFiveWoodPaysFourCoins()
    {
        var early = TestGame.NewSessionWithShippedLessons();
        early.Day = 3;
        early.Sitting = 3;
        _ = early.Simulation.GrantItems(ItemId.Wood, 5);
        Stage.TeleportToNpc(early, "baker");
        Assert.Equal([LuzOffers], early.OpenTalk("baker").Lines); // issue #54: with no class of hers open, Luz offers the order, whatever the day
        Assert.Equal(["¡Gracias! Hay árboles cerca del pueblo."], early.AcceptOrder()!.GuideLines);
        Assert.Equal(5, early.Simulation.Inventory.Count(ItemId.Wood));
        early.EndTalk();
        _ = early.OpenTalkForClass("baker"); // the next talk takes the wood, handed over in Spanish (D-game-27)
        Assert.Equal(0, early.Simulation.Inventory.Count(ItemId.Wood));

        var session = TestGame.NewSessionWithShippedLessons().TakeOrders("oven-wood");
        session.Day = 4;
        session.Sitting = 4;
        _ = session.Simulation.GrantItems(ItemId.Wood, 6);
        Stage.TeleportToNpc(session, "baker");

        var opening = session.OpenTalk("baker"); // Luz asks what the learner has, and the wood is handed over in Spanish (D-game-27)
        Assert.Equal(["¡Hola! ¿Qué tienes para mí?"], opening.Lines);
        Assert.Equal(6, session.Simulation.Inventory.Count(ItemId.Wood)); // nothing is taken before the line

        var turn = session.HandOverGoods()!; // «Aquí tienes cinco bloques de madera.»

        Assert.Equal(["¡Gracias! Toma cuatro monedas."], turn.FollowUp);
        Assert.Equal(1, session.Simulation.Inventory.Count(ItemId.Wood));
        Assert.Equal(4, session.Simulation.Inventory.Count(ItemId.Coin));
        Assert.Contains(session.Events.OfType<WorldEvent>(), static e => e.Name == WorldEvents.OrderDelivered && e.Npc == "baker" && e.Detail == "oven-wood");
        Assert.True(session.Objectives.Single(static o => o.Id == "oven-wood").Complete);
        Assert.Equal(1, session.ObjectiveStep("oven-wood.delivered")!.Count);
    }

    [Fact]
    public void TheClassWaitsUntilTheVisitAfterTheHandOver()
    {
        // D-game-27 (issue #42): no class is offered, started or resumed while the NPC waits for the goods, so her question and a lesson step never share the panel;
        // the next visit is free for a lesson.
        var session = ElPuebloLessonTests.AtStep("(after the last step)");
        session.EndTalk();
        session.Day = 4;
        session.Sitting = 4;
        Assert.Equal(0, session.Simulation.GrantItems(ItemId.Wood, 5));
        _ = session.TakeOrders("oven-wood"); // taken on an earlier day, before her class was open (issue #54)
        Stage.TeleportToNpc(session, "baker");

        _ = session.OpenTalk("baker");

        Assert.True(session.HandOverOpen);
        Assert.Null(session.Lessons.OfferStandingAt("baker"));
        Assert.False(session.Lessons.Engaged);

        _ = session.HandOverGoods();

        Assert.False(session.HandOverOpen);
        Assert.True(session.Objectives.Single(static o => o.Id == "oven-wood").Complete);
        Assert.Null(session.Lessons.OfferStandingAt("baker"));
        session.EndTalk();
        session.Lessons.CountAsCompleted("un-pan", 3);
        session.Lessons.CountAsCompleted("vendo-madera", 3);
        _ = session.OpenTalk("baker");
        Assert.Equal(LessonId, session.Lessons.OfferStandingAt("baker"));
    }

    [Fact]
    public void TheStallsFirstExchangeCostsNothingAndTheStallNowAnswersThePriceAndHayPan()
    {
        var session = TestGame.NewSessionWithShippedLessons();
        Stage.TeleportToNpc(session, "shopkeeper");

        Assert.Equal(["¿Qué necesitas?"], session.OpenTalkForClass("shopkeeper").Lines);
        Assert.Equal(["El pan cuesta dos monedas."], session.Say("¿Cuánto cuesta el pan?").GuideLines);
        Assert.Equal(["Hay agua, pan, harina, tela, cuero, ropa, bolsas, anillos y collares."], session.Say("¿Hay pan?").GuideLines);
        var water = session.Say("Quiero agua, por favor");
        Assert.Equal("request_item", water.Intent);
        Assert.Equal(1, session.Simulation.Inventory.Count(ItemId.Bottle));
        _ = session.Say("Sí, por favor"); // the bread the stall offers is still a gift: no coins, and none asked for

        Assert.Equal((1, 0), (session.Simulation.Inventory.Count(TestItems.Bread), session.Simulation.Inventory.Count(ItemId.Coin)));
        Assert.DoesNotContain(session.Events.OfType<WorldEvent>(), static e => e.Name == WorldEvents.ItemTaken);
    }
}
