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
/// Lesson 5, «El pueblo» (Z08, D-game-38): Mar's class at the bridge, <c>el-pueblo</c>, through the real core, step by step: the twelve steps, what each said step credits (with a player name that is not the default),
/// Mar's questions, the build steps, the negation and the person, the order the class gives at its fourth step and what the class does when the order is already taken, done or put off, the beacon to the bakery
/// after the class, and the fisher's own answers outside the lesson.
/// </summary>
public sealed class ElPuebloLessonTests(ITestOutputHelper output)
{
    private const string LessonId = "el-pueblo";

    private static readonly string[] StepIds =
    [
        "r1-meet", "r2-seek", "r3-buy", "r4-order", "r5-thanks", "r6-where", "r7-left", "r8-right", "r9-going", "r10-plan", "r11-bye", "r12-recap",
    ];

    private static LessonBook Book => TestGame.NewSessionWithShippedLessons().Lessons.Book;

    // Luna's three lessons and «En la tienda» done, then session 4 at Mar's: his class is offered and taken (it tells his order, so the order is not offered on its own).
    private static VoxelSession SessionThreeAtFisher(string player = "Mateo")
    {
        var session = new VoxelSession(TestGame.Data.ForPlayer(player), TestGame.Seed, GuideSession.DefaultStartedAt, TestGame.Route(), CreditRules.FullTyped);
        Stage.CountLunasClassesDone(session);
        session.Lessons.CountAsCompleted("en-la-tienda", 2);
        session.Day = 3; // Z10b: the lesson's session (its json says 3), so the next lesson (session 4) is a session later
        session.Sitting = 3;
        Stage.TeleportToNpc(session, "fisher");
        _ = session.OpenTalkForClass("fisher");
        Assert.Equal(LessonId, session.Lessons.Active?.Id);
        return session;
    }

    // The lesson as a learner who gets everything right does it, up to (not including) the step with this id.
    internal static VoxelSession AtStep(string stepId, string player = "Mateo")
    {
        var session = SessionThreeAtFisher(player);
        while (session.Lessons.Current is { } step && step.Id != stepId)
        {
            _ = LessonDriver.DoStep(session);
        }

        return session;
    }

    private static IEnumerable<(string StepId, StepOutcome Outcome)> Outcomes(VoxelSession session) => session.Lessons.OutcomesOf(LessonId).Select(static o => (o.StepId, o.Outcome));

    // ---- The lesson

    [Fact]
    public void ElPuebloIsTheFishersLessonAfterEnLaTiendaAndTheLearnerSpeaksInNineOfItsTwelveSteps()
    {
        var lesson = Book.Find(LessonId)!;

        Assert.Equal(StepIds, lesson.Steps.Select(static s => s.Id));
        Assert.Equal(("fisher", 3, false, "en-la-tienda", LessonLevels.A1), (lesson.Npc, lesson.Session, lesson.AutoStart, lesson.After, lesson.Level));
        Assert.StartsWith("Session 3", lesson.Objective, StringComparison.Ordinal);
        Assert.Contains("bridge", lesson.Objective, StringComparison.Ordinal); // the objective line sends the player down the road to the bridge
        Assert.Equal(["fisher"], lesson.Steps.Select(lesson.NpcOf).Distinct()); // no walk: the class stays at the bridge
        Assert.Equal(LessonStepType.Recap, lesson.Steps[^1].Type);
        Assert.Equal(9, lesson.Steps.Count(static s => s.Type is LessonStepType.Repeat or LessonStepType.Answer));
        Assert.Equal(["r1-meet", "r2-seek", "r3-buy", "r9-going", "r10-plan"], lesson.Steps.Where(static s => s.Build).Select(static s => s.Id));
        Assert.Equal(["r1-meet", "r2-seek", "r3-buy", "r9-going", "r10-plan"], lesson.Steps.Where(static s => s.Person == "1sg").Select(static s => s.Id));
        Assert.Equal(
            ["me-llamo-player", "necesito-monedas-pero-no-tengo", "si-quiero-comprar-pan", "si-por-favor", "donde-esta-la-panaderia", "gracias", "voy-a-la-panaderia-del-pueblo", "voy-a-comprar-pan", "adios"],
            lesson.TaughtPhrases);
        Assert.DoesNotContain(lesson.Steps, static s => s.Type is LessonStepType.Do or LessonStepType.Review); // no walk, no review: the class is a conversation
        foreach (var step in lesson.Steps.Where(static s => s.Line is not null))
        {
            Assert.Equal("fisher", step.Line!.Speaker);
        }

        var morphology = TestGame.Bundle.SpanishMorphology();
        Assert.Equal(["voy a comprar"], lesson.TaughtVerbs.Select(v => v.Text(morphology, TestGame.Data.Words.NearFuture)));
    }

    [Fact]
    public void MarAsksEachQuestionAndSaysEachLineOfThePlan()
    {
        var lesson = Book.Find(LessonId)!;
        var expected = new Dictionary<string, string>
        {
            ["r1-meet"] = "¡Hola! Me llamo Mar. ¿Y tú?",
            ["r2-seek"] = "Mucho gusto. ¿Qué buscas?",
            ["r3-buy"] = "¿Quieres comprar algo?",
            ["r4-order"] = "Tengo hambre. ¿Puedes buscar tres frutas? Te doy dos monedas.",
            ["r6-where"] = "Y hay pan en la panadería.",
            ["r8-right"] = "Y la herrería está a la derecha.",
            ["r9-going"] = "Y con las monedas, ¿adónde vas?",
            ["r10-plan"] = "¿Qué vas a hacer allí?",
            ["r11-bye"] = "¡Adiós! Hasta luego.",
        };

        Assert.Equal(expected, lesson.Steps.Where(static s => s.Type == LessonStepType.Answer).ToDictionary(static s => s.Id, static s => s.Line!.Text));
        Assert.Equal(["¡Gracias! Hay fruta en el campamento de Luna."], lesson.Steps.Where(static s => s.Type == LessonStepType.Model).Select(static s => s.Line!.Text));
        Assert.Equal("En el pueblo, mira la torre. La panadería está a la izquierda.", lesson.Steps.Single(static s => s.Id == "r7-left").Line!.Text);
    }

    [Fact]
    public void ThePlayerWalksTheWholeClassWithTypedAnswersAndEveryStepEndsDone()
    {
        var session = SessionThreeAtFisher();
        Assert.Equal("r1-meet", session.Lessons.Current!.Id);

        var done = new List<LessonDriver.Done>();
        while (session.Lessons.StatusOf(LessonId) == LessonStatus.InProgress)
        {
            done.Add(LessonDriver.DoStep(session));
            if (done[^1].Id == "r6-where")
            {
                Assert.Equal(("bakery", "panadería"), (session.Pointer!.Point, session.Pointer.Place)); // he points the way from the place the learner named (fisher.point, point_at_slot)
            }
        }

        foreach (var d in done)
        {
            output.WriteLine($"{d.Id,-12} {d.Type,-8} {d.Sent,-40} {d.Turn?.Intent,-16} {d.Outcome}");
        }

        Assert.Equal(StepIds, done.Select(static d => d.Id));
        Assert.All(done, static d => Assert.Equal(StepOutcome.Done, d.Outcome));
        Assert.Equal(3, session.Lessons.Record.Single(static r => r.LessonId == LessonId).CompletedSession);
        var turns = done.Where(static d => d.Turn is not null).ToList();
        Assert.Equal(
            [
                "Me llamo Mateo", "Necesito monedas, pero no tengo", "Sí, quiero comprar pan", "Sí, por favor", "¿Dónde está la panadería?", "Gracias", "Voy a la panadería del pueblo", "Voy a comprar pan", "Adiós",
            ],
            turns.Select(static d => d.Sent));
        Assert.Equal(["ask_name", "state_want", "state_want", "confirm", "ask_directions", "thank", "state_action", "state_action", "farewell"], turns.Select(static d => d.Turn!.Intent));
        Assert.All(turns, static d =>
        {
            Assert.True(d.Turn!.Communicated, d.Id);
            Assert.Empty(d.Turn.Errors);
            Assert.True(d.Turn.LessonHandled, d.Id);
            Assert.Equal("fisher", d.Turn.Npc);
        });

        Assert.True(session.Lessons.IsDone(LessonId));
        Assert.Equal(["bakery"], session.Events.OfType<WorldEvent>().Where(static e => e.Name == WorldEvents.PlaceAsked && e.Npc == "fisher").Select(static e => e.Detail));
    }

    [Fact]
    public void TheClassIsNotOfferedBeforeEnLaTiendaIsDoneNorBeforeSessionFour()
    {
        var early = TestGame.NewSessionWithShippedLessons();
        early.Day = 2;
        early.Sitting = 2;
        Assert.Null(early.Lessons.OfferFor("fisher"));

        var skipped = TestGame.NewSessionWithShippedLessons();
        Stage.CountLunasClassesDone(skipped);
        skipped.Day = 3; // session 3 reached without «En la tienda»: El pueblo waits for it (after)
        skipped.Sitting = 3;
        Assert.Null(skipped.Lessons.OfferFor("fisher"));
        Assert.Equal(LessonStatus.NotStarted, skipped.Lessons.StatusOf(LessonId));

        var session = SessionThreeAtFisher();
        Assert.True(session.Lessons.Engaged);
    }

    // ---- What each said step credits (with a player name that is not the default), and what it does not.

    [Theory]
    [InlineData("r1-meet", "me llamo Mateo", "hola", "r2-seek")]
    [InlineData("r1-meet", "me llamo", "adiós", "r2-seek")]
    [InlineData("r2-seek", "necesito monedas pero no tengo", "hola", "r3-buy")]
    [InlineData("r2-seek", "necesito dinero, pero no tengo", "adiós", "r3-buy")]
    [InlineData("r2-seek", "yo necesito monedas, pero no tengo", "gracias", "r3-buy")]
    [InlineData("r3-buy", "sí quiero comprar pan", "adiós", "r4-order")]
    [InlineData("r3-buy", "quiero comprar pan", "hola", "r4-order")]
    [InlineData("r3-buy", "yo quiero comprar pan", "gracias", "r4-order")]
    [InlineData("r4-order", "sí por favor", "hola", "r5-thanks")]
    [InlineData("r4-order", "sí gracias", "adiós", "r5-thanks")]
    [InlineData("r4-order", "claro", "hola", "r5-thanks")]
    [InlineData("r6-where", "dónde está la panadería", "hola", "r7-left")]
    [InlineData("r6-where", "¿dónde queda la panadería?", "adiós", "r7-left")]
    [InlineData("r8-right", "gracias", "hola", "r9-going")]
    [InlineData("r8-right", "muchas gracias", "adiós", "r9-going")]
    [InlineData("r9-going", "voy a la panadería del pueblo", "hola", "r10-plan")]
    [InlineData("r9-going", "voy al pueblo", "gracias", "r10-plan")]
    [InlineData("r9-going", "voy a la panadería", "adiós", "r10-plan")]
    [InlineData("r10-plan", "voy a comprar pan", "hola", "r11-bye")]
    [InlineData("r10-plan", "yo voy a comprar pan", "gracias", "r11-bye")]
    [InlineData("r11-bye", "adiós", "hola", "r12-recap")]
    [InlineData("r11-bye", "hasta luego", "gracias", "r12-recap")]
    public void EachSaidStepCreditsItsPhraseAndMissesAnotherIntent(string stepId, string right, string wrong, string next)
    {
        var session = AtStep(stepId);
        _ = session.Say(wrong);
        Assert.Equal(stepId, session.Lessons.Current!.Id); // not credited

        _ = session.Say(right);

        Assert.Equal(next, session.Lessons.Current!.Id);
        Assert.Contains((stepId, StepOutcome.Done), Outcomes(session));
    }

    [Theory]
    [InlineData("Mateo")]
    [InlineData("Sofía")]
    [InlineData("Zoe")]
    public void AnyNameIsCreditedAtTheNameStep(string player)
    {
        var session = AtStep("r1-meet", player);

        var turn = session.Say("Me llamo " + player);

        Assert.Equal("ask_name", turn.Intent);
        Assert.Equal("r2-seek", session.Lessons.Current!.Id);
        Assert.Contains(session.Events.OfType<PhraseUse>(), static u => u.PhraseId == "me-llamo-player" && u.Correct);
    }

    // ---- The negation step and the person.

    [Theory]
    [InlineData("necesito monedas", "Say what you lack too: pero no tengo.")]
    public void TheNeedWithoutTheLackAtTheSeekStepIsAMissWithItsNegationRetry(string said, string retry)
    {
        var session = AtStep("r2-seek");

        var turn = session.Say(said);

        Assert.False(turn.Negated);
        Assert.Equal("r2-seek", session.Lessons.Current!.Id); // not credited
        Assert.Equal(retry, session.Lessons.View!.Hint);
    }

    [Theory]
    [InlineData("r2-seek", "necesitas monedas pero no tienes", "necesito means I need")]
    [InlineData("r2-seek", "necesitas monedas pero no tengo", "necesito means I need")]
    [InlineData("r2-seek", "necesito monedas pero no tienes", "necesito means I need")]
    [InlineData("r3-buy", "sí quieres comprar pan", "quiero means I want")]
    [InlineData("r9-going", "vas a la panadería del pueblo", "“voy”, not “vas”")]
    [InlineData("r10-plan", "vas a comprar pan", "voy a comprar")]
    public void TheWrongPersonIsTheStepsPersonRetry(string stepId, string said, string hint)
    {
        var session = AtStep(stepId);

        var turn = session.Say(said);

        Assert.True(turn.Communicated);
        Assert.Equal(stepId, session.Lessons.Current!.Id);
        Assert.Contains(hint, session.Lessons.View!.Hint, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("compro pan")]
    [InlineData("compré pan")]
    public void ThePresentOrThePastAtThePlanStepIsAMissWithATenseRetry(string said)
    {
        var session = AtStep("r10-plan");

        var turn = session.Say(said);

        Assert.True(turn.Communicated, said);
        Assert.Equal("r10-plan", session.Lessons.Current!.Id);
        Assert.Contains("“voy a comprar”", session.Lessons.View!.Hint, StringComparison.Ordinal);
        _ = session.Say("Voy a comprar pan");
        Assert.Equal("r11-bye", session.Lessons.Current!.Id);
    }

    [Theory]
    [InlineData("mañana compro pan")]
    [InlineData("luego compro pan")]
    public void APlanInThePresentWithAFutureTimeWordIsCreditedWithTheNote(string said)
    {
        // Correct Spanish is never a miss (S27): the later time words count as mañana does (game/words.json, V10).
        var session = AtStep("r10-plan");

        var turn = session.Say(said);

        Assert.True(turn.Communicated, said);
        Assert.Equal("r11-bye", session.Lessons.Current!.Id);
        Assert.Contains(("r10-plan", StepOutcome.Done), Outcomes(session));
        Assert.Equal(Book.Find(LessonId)!.Steps.Single(static s => s.Id == "r10-plan").PresentNote, session.Lessons.View!.Hint);
    }

    // ---- The build steps and the first time a form is met.

    [Theory]
    [InlineData("r1-meet", "Me llamo Mateo.")]
    [InlineData("r2-seek", "Necesito monedas, pero no tengo.")]
    [InlineData("r3-buy", "Sí, quiero comprar pan.")]
    [InlineData("r9-going", "Voy a la panadería del pueblo.")]
    [InlineData("r10-plan", "Voy a comprar pan.")]
    public void ABuildStepShowsOnlyTheEnglishCueUntilHelp(string stepId, string spanish)
    {
        var session = AtStep(stepId);

        var view = session.Lessons.View!;

        var step = session.Lessons.Current!;
        Assert.False(string.IsNullOrWhiteSpace(view.English));
        Assert.Null(view.Hint);
        Assert.Equal(step.Line!.Text, view.Spanish); // Mar's line is all the Spanish an answer step shows; the answer is the learner's to build
        Assert.NotEqual(spanish, view.Spanish);
        Assert.False(session.Lessons.Focus!.Card);
        Assert.True(session.Lessons.Help());
        Assert.Contains(spanish, session.Lessons.View!.Hint, StringComparison.Ordinal);
    }

    [Fact]
    public void TheFirstTimeAFormIsMetItsSpanishIsShownAtTheWhereStepAndTheLeftStepHoldsItsEnglish()
    {
        var session = AtStep("r6-where");
        Assert.Contains("¿Dónde está la panadería?", session.Lessons.View!.English, StringComparison.Ordinal);

        var listen = AtStep("r7-left");
        Assert.True(listen.Lessons.Current!.HoldEnglish);
        Assert.Equal(LessonStepType.Listen, listen.Lessons.Current.Type);
    }

    [Fact]
    public void PuebloIsSaidOnceAtTheGoingStepAndNoSaidLineIsRepeatedAtTheNextStep()
    {
        var session = TestGame.NewSessionWithShippedLessons();
        var lesson = session.Lessons.Book.Find(LessonId)!;
        var said = lesson.Steps.Where(static s => s.Phrase is not null).Select(s => (s.Id, Spanish: session.Phrases.Find(s.Phrase!)!.Spanish)).ToList();

        Assert.Equal(["r9-going"], said.Where(static s => s.Spanish.Contains("pueblo", StringComparison.OrdinalIgnoreCase)).Select(static s => s.Id));
        for (var i = 1; i < said.Count; i++)
        {
            Assert.DoesNotContain(Strip(said[i - 1].Spanish), Strip(said[i].Spanish), StringComparison.Ordinal); // the owner's no-echo rule (Z04b)
        }
    }

    private static string Strip(string text) => new([.. text.ToLowerInvariant().Where(char.IsLetter)]);

    // ---- The order the class gives (fruit-for-mar, lessonStep r4-order) and the cases the free talk allows before the class.

    private static string Mar => "Tengo hambre. ¿Me traes tres frutas? Te doy dos monedas.";

    private static VoxelSession NewSession(string player = "Mateo")
    {
        var session = new VoxelSession(TestGame.Data.ForPlayer(player), TestGame.Seed, GuideSession.DefaultStartedAt, TestGame.Route(), CreditRules.FullTyped);
        Stage.CountLunasClassesDone(session);
        return session;
    }

    [Fact]
    public void TheClassGivesTheOrderAtItsFourthStepAndTheAnswerIsTheStepsNotTheOffers()
    {
        var session = AtStep("r4-order");
        Assert.True(session.HasOrder("fruit-for-mar")); // told at the step: it is given when Mar asks
        Assert.Contains(session.Events.OfType<WorldEvent>(), static e => e.Name == WorldEvents.OrderAccepted && e.Detail == "fruit-for-mar, lesson");
        Assert.Null(session.OrderOffered); // the class owns the talk: no yes-or-no offer stands beside the step

        var turn = session.Say("Sí, por favor");

        Assert.Equal("confirm", turn.Intent);
        Assert.Equal("r5-thanks", session.Lessons.Current!.Id);
        Assert.Equal("Tengo hambre. ¿Puedes buscar tres frutas? Te doy dos monedas.", session.Lessons.Book.Find(LessonId)!.Steps.Single(static s => s.Id == "r4-order").Line!.Text); // «traer» of his own offer is above A1
        Assert.Single(session.GivenOrders, "fruit-for-mar");
    }

    [Fact]
    public void WhenTheClassIsOpenMarOffersTheClassAndNotTheOrderAndANoToTheClassLetsHimOfferTheOrderNext()
    {
        var session = NewSession();
        session.Lessons.CountAsCompleted("en-la-tienda", 2);
        session.Day = 4;
        session.Sitting = 4;
        Stage.TeleportToNpc(session, "fisher");

        var opening = session.OpenTalk("fisher");

        Assert.DoesNotContain(Mar, opening.Lines); // the class that tells the order is offered in its place
        Assert.Null(session.OrderOffered);
        Assert.Equal(LessonId, session.Lessons.OfferStandingAt("fisher"));

        _ = session.Say("No, gracias."); // put off: no class today
        session.EndTalk();
        Assert.False(session.HasOrder("fruit-for-mar"));
        Stage.TeleportToNpc(session, "fisher");

        Assert.Equal([Mar], session.OpenTalk("fisher").Lines); // the order is his to offer now
        Assert.Equal("fruit-for-mar", session.OrderOffered);
    }

    [Fact]
    public void AnOrderPutOffWithANoIsAskedAgainByTheClassAndGivenThere()
    {
        // The player met Mar before the class was open and said no to his order.
        var session = NewSession();
        Stage.TeleportToNpc(session, "fisher");
        Assert.Equal([Mar], session.OpenTalk("fisher").Lines);
        _ = session.Say("No.");
        session.EndTalk();
        Assert.False(session.HasOrder("fruit-for-mar"));
        Assert.Contains("fruit-for-mar", session.OrdersDeclinedToday);

        // The class opens the same day (the offer is the class's), and its fourth step asks again and gives the order.
        session.Lessons.CountAsCompleted("en-la-tienda", 2);
        session.Day = 4;
        session.Sitting = 4;
        Stage.TeleportToNpc(session, "fisher");
        _ = session.OpenTalkForClass("fisher");
        while (session.Lessons.Current is { } step && step.Id != "r4-order")
        {
            _ = LessonDriver.DoStep(session);
        }

        Assert.Equal("r4-order", session.Lessons.Current!.Id);
        Assert.True(session.HasOrder("fruit-for-mar"));
        _ = session.Say("Sí, por favor");
        Assert.Contains(("r4-order", StepOutcome.Done), Outcomes(session));
    }

    [Fact]
    public void AnOrderTakenBeforeTheClassIsNotAskedForAgainTheStepIsSkippedAndNothingIsGivenTwice()
    {
        // The player met Mar before the class was open (his talk offered the order) and said yes.
        var session = NewSession();
        Stage.TeleportToNpc(session, "fisher");
        Assert.Equal([Mar], session.OpenTalk("fisher").Lines);
        _ = session.AcceptOrder();
        session.EndTalk();
        Assert.True(session.HasOrder("fruit-for-mar"));
        Assert.Single(session.Events.OfType<WorldEvent>(), static e => e.Name == WorldEvents.OrderAccepted && e.Detail == "fruit-for-mar, offer");

        session.Lessons.CountAsCompleted("en-la-tienda", 2);
        session.Day = 4;
        session.Sitting = 4;
        Stage.TeleportToNpc(session, "fisher");
        _ = session.OpenTalkForClass("fisher");
        while (session.Lessons.Current is { } step && step.Id != "r5-thanks")
        {
            Assert.NotEqual("r4-order", step.Id); // Mar does not ask for what he was already promised
            _ = LessonDriver.DoStep(session);
        }

        Assert.Equal("r5-thanks", session.Lessons.Current!.Id);
        Assert.Contains(("r4-order", StepOutcome.Skipped), Outcomes(session));
        Assert.Single(session.Events.OfType<WorldEvent>(), static e => e.Name == WorldEvents.OrderAccepted); // not given a second time
        Assert.Single(session.GivenOrders, "fruit-for-mar");
    }

    [Fact]
    public void AnOrderAlreadyDeliveredBeforeTheClassIsNotAskedForAgainEither()
    {
        var session = NewSession();
        Stage.TeleportToNpc(session, "fisher");
        _ = session.OpenTalk("fisher");
        _ = session.AcceptOrder();
        session.EndTalk();
        _ = session.Simulation.GrantItems(ItemId.Berry, 3);
        _ = session.OpenTalk("fisher"); // the fruit is handed over in Spanish (D-game-27)
        _ = session.HandOverGoods();
        session.EndTalk();
        Assert.True(session.Objectives.Single(static o => o.Id == "fruit-for-mar").Complete);
        Assert.Equal(2, session.Simulation.Inventory.Count(ItemId.Coin));

        session.Lessons.CountAsCompleted("en-la-tienda", 2);
        session.Day = 4;
        session.Sitting = 4;
        Stage.TeleportToNpc(session, "fisher");
        _ = session.OpenTalkForClass("fisher");
        while (session.Lessons.Current is { } step && step.Id != "r5-thanks")
        {
            Assert.NotEqual("r4-order", step.Id);
            _ = LessonDriver.DoStep(session);
        }

        Assert.Contains(("r4-order", StepOutcome.Skipped), Outcomes(session));
        Assert.Equal(2, session.Simulation.Inventory.Count(ItemId.Coin)); // nothing was paid again
        while (session.Lessons.StatusOf(LessonId) == LessonStatus.InProgress)
        {
            _ = LessonDriver.DoStep(session);
        }

        Assert.True(session.Lessons.IsDone(LessonId));
        Assert.Equal(2, session.Simulation.Inventory.Count(ItemId.Coin));
    }

    [Fact]
    public void ALessonPausedAtTheOrderStepAndTakenUpAgainAsksTheOrderStepAgain()
    {
        // Esc at the fourth step pauses the class; the order was given when the step began, but the step is the learner's still: only a step reached from the one before is skipped.
        var session = AtStep("r4-order");
        Assert.True(session.HasOrder("fruit-for-mar"));
        session.EndTalk();
        Stage.TeleportToNpc(session, "fisher");

        _ = session.OpenTalkForClass("fisher");

        Assert.Equal("r4-order", session.Lessons.Current!.Id);
        Assert.DoesNotContain(("r4-order", StepOutcome.Skipped), Outcomes(session));
    }

    [Fact]
    public void TheShippedOrderNamesTheClassAndItsStepAndTheClassHasNoDeliveryStep()
    {
        var order = TestGame.Data.Objectives.Objectives.Single(static o => o.Id == "fruit-for-mar");

        Assert.Equal((LessonId, "r4-order"), (order.Lesson, order.LessonStep));
        Assert.DoesNotContain(Book.Find(LessonId)!.Steps, static s => s.Type == LessonStepType.Do); // the goods are far from the bridge: the class only gives the order
        Assert.Empty(GameDataValidator.Validate(TestGame.Data));
    }

    // ---- The beacon after the class

    [Fact]
    public void AfterTheClassTheBeaconStandsOnTheBakeryAndTheObjectiveLineIsTheFruitForCoins()
    {
        var session = SessionThreeAtFisher();
        while (session.Lessons.StatusOf(LessonId) == LessonStatus.InProgress)
        {
            _ = LessonDriver.DoStep(session);
        }

        Assert.Equal(("bakery", "panadería"), (session.Pointer!.Point, session.Pointer.Place)); // set when he was asked where the bakery is, and nothing moved it since
        Assert.Null(session.Lessons.HudLine);
        Assert.Contains("three fruits", session.Locale.ObjectiveHudLine("fruit-for-mar"), StringComparison.Ordinal);
        Assert.Contains(session.ObjectiveTracker(false).Lines.SelectMany(static l => l.Pieces), static p => p.Text.Contains("three fruits", StringComparison.Ordinal));
    }

    // ---- The fisher outside the lesson

    [Fact]
    public void TheFisherPointsAtThePlaceAskedForSaysWhenHeDoesNotKnowItAndSaysItIsNear()
    {
        var session = TestGame.NewSessionWithShippedLessons().TakeOrders(); // session 1: El pueblo is not unlocked, so he talks as himself (his order taken, issue #54)
        Stage.TeleportToNpc(session, "fisher");

        Assert.Equal(["¡Hola!"], session.OpenTalkForClass("fisher").Lines); // he greets at every talk
        var far = session.Say("¿Está lejos?");
        Assert.Equal(["¿Lejos? ¿Qué buscas?"], far.GuideLines); // nothing was asked for yet

        var bakery = session.Say("¿Dónde está la panadería?");
        Assert.Equal("ask_directions", bakery.Intent);
        Assert.Equal(("bakery", "panadería"), (session.Pointer!.Point, session.Pointer.Place));
        Assert.Equal(["No, está cerca."], session.Say("¿Está lejos?").GuideLines);

        _ = session.Say("¿Hay un pozo?");
        Assert.Equal("well", session.Pointer!.Point);

        var unknown = session.Say("¿Dónde está la montaña?"); // the signpost's arm, but no place of the scene
        Assert.Contains("No sé dónde está.", unknown.GuideLines);
        Assert.Contains(session.Events.OfType<WorldEvent>(), static e => e.Name == WorldEvents.PlaceAsked && e.Npc == "fisher" && e.Detail == "unknown");
    }

    // ---- The order

    [Fact]
    public void TheOrderOfFruitIsOfferedByMarAndBringingThreeFruitsPaysTwoCoins()
    {
        var early = TestGame.NewSessionWithShippedLessons();
        _ = early.Simulation.GrantItems(ItemId.Berry, 3);
        Stage.TeleportToNpc(early, "fisher");
        Assert.Equal(["Tengo hambre. ¿Me traes tres frutas? Te doy dos monedas."], early.OpenTalk("fisher").Lines); // issue #54: Mar offers the order, whatever the day
        Assert.Equal(["¡Gracias! Hay fruta en el campamento de Luna."], early.AcceptOrder()!.GuideLines);
        Assert.Equal(3, early.Simulation.Inventory.Count(ItemId.Berry)); // the fruit stays until the next talk asks for it
        early.EndTalk();
        _ = early.OpenTalkForClass("fisher"); // the fruit is handed over in Spanish (D-game-27)
        Assert.Equal(0, early.Simulation.Inventory.Count(ItemId.Berry));

        var session = TestGame.NewSessionWithShippedLessons().TakeOrders("fruit-for-mar");
        session.Day = 4;
        session.Sitting = 4;
        _ = session.Simulation.GrantItems(ItemId.Berry, 4);
        Stage.TeleportToNpc(session, "fisher");

        var opening = session.OpenTalk("fisher"); // Mar asks what the learner has, and the fruit is handed over in Spanish (D-game-27)
        Assert.Equal(["¡Hola! ¿Qué tienes para mí?"], opening.Lines);
        Assert.Equal(4, session.Simulation.Inventory.Count(ItemId.Berry)); // nothing is taken before the line

        var turn = session.HandOverGoods()!; // «Aquí tienes tres frutas.»

        Assert.Equal(["¡Gracias! Toma dos monedas."], turn.FollowUp);
        Assert.Equal(1, session.Simulation.Inventory.Count(ItemId.Berry));
        Assert.Equal(2, session.Simulation.Inventory.Count(ItemId.Coin));
        Assert.Contains(session.Events.OfType<WorldEvent>(), static e => e.Name == WorldEvents.OrderDelivered && e.Npc == "fisher" && e.Detail == "fruit-for-mar");
        Assert.True(session.Objectives.Single(static o => o.Id == "fruit-for-mar").Complete);
        Assert.Equal(1, session.ObjectiveStep("fruit-for-mar.delivered")!.Count);
    }

    // ---- The review steps X06 left undone (village-plan 2.8)

    [Fact]
    public void PersonasAndAyerYMananaEachAskTwoEarlierPhrasesAgainAtTheirNpcs()
    {
        var personas = Book.Find("personas")!;
        var ayer = Book.Find("ayer-y-manana")!;

        Assert.Equal([("p0-hello", "villager"), ("p4-review", "shopkeeper")], personas.Steps.Where(static s => s.Type == LessonStepType.Review).Select(s => (s.Id, personas.NpcOf(s))));
        Assert.Equal([("f0-review", "villager"), ("y0-review", "shopkeeper")], ayer.Steps.Where(static s => s.Type == LessonStepType.Review).Select(s => (s.Id, ayer.NpcOf(s))));
        Assert.Equal(["quiero-madera", "necesitamos-agua", "ella-quiere-fruta"], ayer.Steps.Single(static s => s.Id == "f0-review").Candidates!.Select(static c => c.Phrase)); // session 2's, at the villager
        Assert.Equal(["necesito-pan", "queremos-pan", "tengo-botella"], ayer.Steps.Single(static s => s.Id == "y0-review").Candidates!.Select(static c => c.Phrase)); // and at the stall
    }

    [Theory]
    [InlineData("Ana", "hola me llamo ana")]
    [InlineData("Siobhán", "hola me llamo siobhan")] // a name that is not the default Sam: the player's own, said the way the recognizer writes it
    [InlineData("Ana", "hola soy ana")]
    [InlineData("Ana", "me llamo ana")]
    public void TheVillagerAsksTheNameAndTheLearnerAnswersWithAGreetingAndTheirName(string player, string said)
    {
        // Z04b: the name comes back when a new person asks it (the villager, on day 2), not when Luna asks it again; the step is the review of «Me llamo» (lesson 1's row, at its prompt).
        var session = AtVillagerOnDayTwo(player);

        var step = session.Lessons.Current!;
        Assert.Equal(("p0-hello", LessonStepType.Review, "me-llamo-player", "¡Hola! ¿Cómo te llamas?", "lesson-my-name"), (step.Id, step.Type, step.Phrase, step.Line!.Text, step.Prompt));

        var turn = session.Say(said);

        Assert.Equal("ask_name", turn.Intent);
        Assert.Equal("p1-intro", session.Lessons.Current!.Id);
        Assert.Equal("me-llamo-player, lesson", session.Events.OfType<WorldEvent>().Single(static e => e.Name == WorldEvents.ReviewAnswered).Detail);
    }

    [Fact]
    public void TheVillagersNameQuestionIsSkippedWhenTheNameWasNeverSaidInLessonOne()
    {
        var session = TestGame.NewSessionWithShippedLessons();
        Stage.CountBookBefore(session, "personas"); // the classes counted done, not played: «Me llamo» is not due
        session.Day = 6;
        session.Sitting = 6;
        Stage.TeleportToNpc(session, "villager");

        _ = session.OpenTalkForClass("villager");

        Assert.Equal("p1-intro", session.Lessons.Current!.Id);
    }

    // Lesson 1 played for real with the player's name, the others counted, then the villager on the second day.
    private static VoxelSession AtVillagerOnDayTwo(string player)
    {
        var session = HolaLessonTests.AtStep("h15-recap", player);
        Assert.True(session.Lessons.Continue());
        session.EndTalk();
        Stage.CountBookBefore(session, "personas");
        session.Day = 6; // a new play session: «Me llamo» is due
        session.Sitting = 6;
        Stage.TeleportToNpc(session, "villager");
        _ = session.OpenTalkForClass("villager");
        Assert.Equal("personas", session.Lessons.Active?.Id);
        return session;
    }
}
