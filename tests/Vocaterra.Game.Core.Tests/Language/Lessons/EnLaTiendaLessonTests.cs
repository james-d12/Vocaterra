using Vocaterra.Game.Core.Event;
using Vocaterra.Game.Core.Language.Lessons;
using Vocaterra.Game.Core.Language.Words;
using Vocaterra.Game.Core.Session;
using Vocaterra.Game.Core.Tests.TestSupport;

namespace Vocaterra.Game.Core.Tests.Language.Lessons;

/// <summary>
/// Lesson 4, «En la tienda» (Z07, D-game-38): Pablo's class at the stall, <c>en-la-tienda</c>, through the real core, step by step: the sixteen steps, what each said step credits (with a player name that is not the
/// default), Pablo's questions, the negation steps, the build sentence that answers «¿Quieres comprar pan?», the free-talk step that waits for the bread with all three ways of asking, the same-day replay and the
/// book's new order.
/// </summary>
public sealed class EnLaTiendaLessonTests
{
    private static readonly string[] StepIds =
    [
        "s1-how", "s1-name", "s1-nice", "s2-ask", "s2-have", "s2-need", "s2-water", "s2-price", "s2-cost", "s3-buy", "s3-gift", "s4-ask", "s4-got", "s4-more", "s5-bye", "s6-recap",
    ];

    // Luna's three lessons done, then Pablo's class taken from his offer.
    private static VoxelSession AtClass(string player, bool breadGivenToday = false)
    {
        var session = new VoxelSession(TestGame.Data.ForPlayer(player), TestGame.Seed, GuideSession.DefaultStartedAt, TestGame.Route(), CreditRules.FullTyped);
        session.Lessons.CountAsCompleted("first-words", 1);
        session.Lessons.CountAsCompleted("first-class", 1);
        session.Lessons.CountAsCompleted("tengo-y-necesito", 1);
        session.Lessons.CountAsCompleted("una-botella", 2);
        session.Day = 2; // the class is the book's second session (the test aid OpenTalkForClass picks the class its day has reached)
        session.Sitting = 2;
        Stage.TeleportToNpc(session, "shopkeeper");
        if (breadGivenToday)
        {
            _ = session.OpenTalk("shopkeeper");
            _ = session.Say("quiero agua, por favor"); // the bottle, then the bread offered with it: yes, please
            _ = session.Say("sí, por favor");
            session.EndTalk();
            Stage.TeleportToNpc(session, "shopkeeper");
        }

        _ = session.OpenTalkForClass("shopkeeper");
        Assert.Equal("en-la-tienda", session.Lessons.Active?.Id);
        return session;
    }

    // The class as a learner who gets everything right plays it, up to (not including) the step.
    internal static VoxelSession AtStep(string stepId, string player = "Mateo", bool breadGivenToday = false)
    {
        var session = AtClass(player, breadGivenToday);
        while (session.Lessons.Current is { } step && step.Id != stepId)
        {
            Advance(session, step);
        }

        Assert.Equal(stepId, session.Lessons.Current?.Id);
        return session;
    }

    // One step as a learner who gets everything right does it: the free-talk step is Pablo's real request (the driver's world event carries no NPC), every other step is the driver's.
    private static void Advance(VoxelSession session, LessonStep step)
    {
        if (step.Id == "s4-ask")
        {
            _ = session.Say("quiero pan, por favor");
            Assert.NotEqual("s4-ask", session.Lessons.Current?.Id);
            return;
        }

        _ = LessonDriver.DoStep(session);
    }

    private static int Bread(VoxelSession session) => session.Simulation.Inventory.Count(TestItems.Bread);

    [Fact]
    public void TheClassIsSixteenStepsPabloTeachesItAfterLunasThirdAndTheLearnerSpeaksInTen()
    {
        var lesson = TestGame.NewSessionWithShippedLessons().Lessons.Book.Find("en-la-tienda")!;

        Assert.Equal(StepIds, lesson.Steps.Select(static s => s.Id));
        Assert.False(lesson.AutoStart);
        Assert.Equal(("shopkeeper", "tengo-y-necesito", 2, LessonLevels.A1), (lesson.Npc, lesson.After, lesson.Session, lesson.Level));
        Assert.Equal(10, lesson.Steps.Count(static s => s.Type is LessonStepType.Repeat or LessonStepType.Answer));
        Assert.Equal(["s1-how", "s1-name", "s2-water", "s3-buy", "s4-more"], lesson.Steps.Where(static s => s.Build).Select(static s => s.Id));
        Assert.Equal(["s1-name", "s2-need", "s2-water", "s3-buy"], lesson.Steps.Where(static s => s.Person == "1sg").Select(static s => s.Id));
        Assert.Equal(["s2-ask"], lesson.Steps.Where(static s => s.Person == "2sg").Select(static s => s.Id));
        Assert.Equal(["item_given"], lesson.Steps.Where(static s => s.Type == LessonStepType.Do).Select(static s => s.Event!));
        Assert.Equal(("shopkeeper", "pan, request"), (lesson.Steps.Single(static s => s.Id == "s4-ask").Npc ?? "shopkeeper", lesson.Steps.Single(static s => s.Id == "s4-ask").Detail!));
    }

    [Fact]
    public void ThePlayerWalksTheWholeClassWithTypedAnswersAndEveryStepEndsDone()
    {
        var session = AtClass("Mateo");
        var steps = new List<LessonDriver.Done>();
        while (session.Lessons.Current is { } step)
        {
            if (step.Id == "s4-ask")
            {
                _ = session.Say("quiero pan, por favor");
                continue;
            }

            steps.Add(LessonDriver.DoStep(session));
        }

        Assert.Equal(StepIds.Where(static id => id != "s4-ask"), steps.Select(static s => s.Id));
        Assert.All(steps, static s => Assert.Equal(StepOutcome.Done, s.Outcome));
        Assert.Contains(("s4-ask", StepOutcome.Done), session.Lessons.OutcomesOf("en-la-tienda").Select(static o => (o.StepId, o.Outcome)));
        Assert.Equal(
            [
                "Bien, gracias", "Me llamo Mateo", "Mucho gusto", "¿Tienes agua?", "Necesito pan", "Quiero agua, por favor", "¿Cuánto cuesta?", "Quiero comprar pan, pero no tengo monedas", "No, gracias", "Adiós",
            ],
            steps.Where(static s => s.Sent is not null).Select(static s => s.Sent));
        Assert.True(session.Lessons.IsDone("en-la-tienda"));
    }

    [Fact]
    public void PabloAsksEachQuestionAndSaysEachLineOfThePlan()
    {
        var lesson = TestGame.NewSessionWithShippedLessons().Lessons.Book.Find("en-la-tienda")!;
        var expected = new Dictionary<string, string>
        {
            ["s1-how"] = "¡Hola! ¿Qué tal?",
            ["s1-name"] = "Me llamo Pablo. ¿Cómo te llamas?",
            ["s1-nice"] = "Mucho gusto.",
            ["s2-need"] = "¿Qué necesitas?",
            ["s2-water"] = "¿Quieres agua?",
            ["s3-buy"] = "¿Quieres comprar pan?",
            ["s4-more"] = "¿Algo más?",
            ["s5-bye"] = "¡Hasta luego!",
        };

        Assert.Equal(expected, lesson.Steps.Where(static s => s.Type == LessonStepType.Answer).ToDictionary(static s => s.Id, static s => s.Line!.Text));
        Assert.Equal(["Tengo agua y pan.", "El pan cuesta dos monedas.", "No hay problema. Hoy el pan es para ti.", "Ahora tienes pan."], lesson.Steps.Where(static s => s.Type == LessonStepType.Model).Select(static s => s.Line!.Text));
    }

    // ---- What each said step credits (with a player name that is not the default), and what it does not.

    [Theory]
    [InlineData("s1-how", "bien gracias", "adiós", "s1-name")]
    [InlineData("s1-how", "muy bien gracias", "hola", "s1-name")]
    [InlineData("s1-name", "me llamo Mateo", "hola", "s1-nice")]
    [InlineData("s1-name", "me llamo", "adiós", "s1-nice")]
    [InlineData("s1-nice", "mucho gusto", "adiós", "s2-ask")]
    [InlineData("s1-nice", "mucho gusto Pablo", "bien gracias", "s2-ask")]
    [InlineData("s2-ask", "tienes agua", "hola", "s2-have")]
    [InlineData("s2-ask", "¿tienes agua?", "adiós", "s2-have")]
    [InlineData("s2-need", "necesito pan", "hola", "s2-water")]
    [InlineData("s2-water", "quiero agua por favor", "hola", "s2-price")]
    [InlineData("s2-water", "quiero agua", "adiós", "s2-price")]
    [InlineData("s2-price", "cuánto cuesta", "hola", "s2-cost")]
    [InlineData("s2-price", "cuánto cuesta el pan", "adiós", "s2-cost")]
    [InlineData("s2-price", "cuánto es", "hola", "s2-cost")]
    [InlineData("s3-buy", "quiero comprar pan pero no tengo monedas", "hola", "s3-gift")]
    [InlineData("s3-buy", "quiero comprar pan, pero no tengo monedas", "adiós", "s3-gift")]
    [InlineData("s4-more", "no gracias", "hola", "s5-bye")]
    [InlineData("s5-bye", "adiós", "hola", "s6-recap")]
    [InlineData("s5-bye", "hasta luego", "gracias", "s6-recap")]
    public void EachSaidStepCreditsItsPhraseAndMissesAnotherIntent(string stepId, string right, string wrong, string next)
    {
        var session = AtStep(stepId);
        _ = session.Say(wrong);
        Assert.Equal(stepId, session.Lessons.Current!.Id); // not credited

        _ = session.Say(right);

        Assert.Equal(next, session.Lessons.Current!.Id);
        Assert.Contains((stepId, StepOutcome.Done), session.Lessons.OutcomesOf("en-la-tienda").Select(static o => (o.StepId, o.Outcome)));
    }

    [Theory]
    [InlineData("Mateo")]
    [InlineData("Sofía")]
    [InlineData("Zoe")]
    public void AnyNameIsCreditedAtTheNameStep(string player)
    {
        var session = AtStep("s1-name", player);

        var turn = session.Say("Me llamo " + player);

        Assert.Equal("ask_name", turn.Intent);
        Assert.Equal("s1-nice", session.Lessons.Current!.Id);
        Assert.Contains(session.Events.OfType<PhraseUse>(), static u => u.PhraseId == "me-llamo-player" && u.Correct);
    }

    // ---- The negation steps and the person.

    [Fact]
    public void ThePlayerSaysTheyHaveNoCoinsOnceAndNoSaidLineIsRepeatedAtTheNextStep()
    {
        var session = TestGame.NewSessionWithShippedLessons();
        var lesson = session.Lessons.Book.Find("en-la-tienda")!;
        var said = lesson.Steps.Where(static s => s.Phrase is not null).Select(s => session.Phrases.Find(s.Phrase!)!.Spanish).ToList();

        Assert.Single(said, static t => t.Contains("no tengo monedas", StringComparison.OrdinalIgnoreCase));
        for (var i = 1; i < said.Count; i++)
        {
            Assert.DoesNotContain(Strip(said[i - 1]), Strip(said[i]), StringComparison.Ordinal); // the owner's no-echo rule (Z04b)
        }
    }

    private static string Strip(string text) => new([.. text.ToLowerInvariant().Where(char.IsLetter)]);

    [Theory]
    [InlineData("s3-buy", "quiero comprar pan pero tengo monedas", "The second part has no: pero no tengo monedas.")]
    public void TheAffirmativeAtANegationStepIsAMissWithItsNegationRetry(string stepId, string said, string retry)
    {
        var session = AtStep(stepId);

        var turn = session.Say(said);

        Assert.False(turn.Negated);
        Assert.Equal(stepId, session.Lessons.Current!.Id); // not credited
        Assert.Equal(retry, session.Lessons.View!.Hint);
    }

    [Theory]
    [InlineData("s2-need", "necesitas pan", "necesito means I need")]
    [InlineData("s2-water", "quieres agua", "quiero means I want")]
    [InlineData("s2-ask", "tengo agua", "say tienes (you have)")]
    [InlineData("s3-buy", "quieres comprar pan pero no tengo monedas", "quiero (I want) and tengo (I have)")]
    [InlineData("s3-buy", "quiero comprar pan pero no tienes monedas", "quiero (I want) and tengo (I have)")]
    public void TheWrongPersonIsTheStepsPersonRetry(string stepId, string said, string hint)
    {
        var session = AtStep(stepId);

        var turn = session.Say(said);

        Assert.True(turn.Communicated);
        Assert.Equal(stepId, session.Lessons.Current!.Id);
        Assert.Contains(hint, session.Lessons.View!.Hint, StringComparison.Ordinal);
    }

    // ---- The build sentence is the answer to a question (Z07: not «tell him in one sentence»).

    [Fact]
    public void TheWholeSentenceIsTheAnswerToPablosQuestionAndNoStepAsksTheLearnerToRestateWhatWasJustSaid()
    {
        var session = AtStep("s3-buy");

        var step = session.Lessons.Current!;
        Assert.Equal(LessonStepType.Answer, step.Type);
        Assert.Equal("¿Quieres comprar pan?", step.Line!.Text);
        Assert.Equal("quiero-comprar-pan-pero-no-tengo-monedas", step.Phrase);
        Assert.True(step.Build);
        Assert.Equal("Do you want to buy bread?", step.Translation);
        Assert.DoesNotContain("one sentence", session.Lessons.View!.English, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("s1-how", "Bien, gracias.")]
    [InlineData("s1-name", "Me llamo Mateo.")]
    [InlineData("s2-water", "Quiero agua, por favor.")]
    [InlineData("s3-buy", "Quiero comprar pan, pero no tengo monedas.")]
    [InlineData("s4-more", "No, gracias.")]
    public void ABuildStepShowsOnlyTheEnglishCueUntilHelp(string stepId, string spanish)
    {
        var session = AtStep(stepId);

        var view = session.Lessons.View!;

        var step = session.Lessons.Current!;
        Assert.False(string.IsNullOrWhiteSpace(view.English));
        Assert.Null(view.Hint);
        Assert.Equal(step.Line!.Text, view.Spanish); // Pablo's question is all the Spanish an answer step shows; the answer is the learner's to build
        Assert.NotEqual(spanish, view.Spanish);
        Assert.False(session.Lessons.Focus!.Card);
        Assert.True(session.Lessons.Help());
        Assert.Contains(spanish.Replace("Mateo", "Mateo", StringComparison.Ordinal), session.Lessons.View!.Hint, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("s1-nice", "Mucho gusto")]
    [InlineData("s2-need", "Necesito pan")]
    [InlineData("s2-price", "¿Cuánto cuesta?")]
    public void TheFirstTimeAFormIsMetItsSpanishIsShown(string stepId, string spanish)
    {
        var session = AtStep(stepId);

        var step = session.Lessons.Current!;
        Assert.Contains(spanish.TrimEnd('?').TrimStart('¿'), step.Type == LessonStepType.Answer ? session.Lessons.View!.English : session.Lessons.View!.Spanish, StringComparison.Ordinal);
    }

    // ---- The free-talk step.

    [Theory]
    [InlineData("quiero comprar pan")]
    [InlineData("quiero pan por favor")]
    [InlineData("necesito pan")]
    [InlineData("Quiero pan, por favor.")]
    public void TheFreeTalkStepIsCreditedByAnyOfTheThreeWaysOfAskingPabloForBread(string said)
    {
        var session = AtStep("s4-ask");
        Assert.Equal(LessonStepType.Do, session.Lessons.Current!.Type);
        Assert.Equal(0, Bread(session));

        var turn = session.Say(said);

        Assert.Equal("request_item", turn.Intent);
        Assert.Equal(1, Bread(session));
        Assert.Equal("s4-got", session.Lessons.Current!.Id);
        Assert.Contains(session.Events.OfType<WorldEvent>(), static e => e.Name == WorldEvents.ItemGiven && e.Npc == "shopkeeper" && e.Detail == "pan, request");
        Assert.Contains(("s4-ask", StepOutcome.Done), session.Lessons.OutcomesOf("en-la-tienda").Select(static o => (o.StepId, o.Outcome)));
    }

    [Fact]
    public void TheStepAfterTheFreeTalkIsAModelSoTheRequestThatEndedItIsNotJudgedAgainAsAMissOfTheNextAnswer()
    {
        // The turn that gives the bread ends the do step through its world event; the runner then judges that same turn at the next step if it waits for the learner. A model step comes next (s4-got), so
        // «Quiero pan, por favor» is not a first miss of the answer «No, gracias».
        var session = AtStep("s4-ask");

        _ = session.Say("quiero pan, por favor");

        var next = session.Lessons.Current!;
        Assert.Equal(("s4-got", LessonStepType.Model), (next.Id, next.Type));
        Assert.Equal(0, session.Lessons.Attempts);
        Assert.Null(session.Lessons.View!.Hint);
        Assert.True(session.Lessons.Continue());
        Assert.Equal("s4-more", session.Lessons.Current!.Id);
        Assert.Equal(0, session.Lessons.Attempts);
        Assert.Null(session.Lessons.View!.Hint);
    }

    [Fact]
    public void AskingForSomethingElseAtTheFreeTalkStepDoesNotEndIt()
    {
        var session = AtStep("s4-ask");

        _ = session.Say("¿qué tal?");

        Assert.Equal("s4-ask", session.Lessons.Current!.Id);
        Assert.Equal(0, Bread(session));
    }

    // ---- The same-day replay (Pablo's free loaf is once a day).

    [Fact]
    public void ABreadAlreadyGivenTodayIsGivenAgainWhileTheLessonsStepWaitsForIt()
    {
        // GiftRequired (VoxelSession.Renewal): while the lesson's `do` step waits for item_given at the shopkeeper the gift is given whatever the day's count, and it does not count; so no alsoOn and no new event.
        var session = AtStep("s4-ask", breadGivenToday: true);
        Assert.Equal(1, Bread(session)); // the loaf from the free talk before the class
        Assert.Contains("shopkeeper:bread", session.GiftsGivenToday);
        Assert.False(session.GiftClosed("shopkeeper", TestItems.Bread)); // the class waits for it

        var turn = session.Say("quiero pan, por favor");

        Assert.DoesNotContain("Hoy no tengo más pan.", turn.Replies.Concat(turn.FollowUp ?? []));
        Assert.Equal(2, Bread(session));
        Assert.Equal("s4-got", session.Lessons.Current!.Id);
        Assert.Contains(("s4-ask", StepOutcome.Done), session.Lessons.OutcomesOf("en-la-tienda").Select(static o => (o.StepId, o.Outcome)));
        Assert.Single(session.GiftsGivenToday); // and it was not counted a second time
    }

    [Fact]
    public void OutsideTheLessonTheSecondLoafOfTheDayIsStillRefused()
    {
        var session = new VoxelSession(TestGame.Data, TestGame.Seed, GuideSession.DefaultStartedAt, TestGame.Route());
        Stage.TeleportToNpc(session, "shopkeeper");
        _ = session.OpenTalk("shopkeeper");
        _ = session.Say("quiero agua, por favor");
        _ = session.Say("sí, por favor");
        session.EndTalk();
        Stage.TeleportToNpc(session, "shopkeeper");
        _ = session.OpenTalk("shopkeeper");

        var again = session.Say("quiero pan, por favor");

        Assert.Equal(1, Bread(session));
        Assert.Contains("Hoy no tengo más pan.", again.Replies.Concat(again.FollowUp ?? []));
    }

    // ---- The book's new order (Z07).

    [Fact]
    public void TheBookRunsFromLunasThreeThroughThePabloLessonAndTheVillageToTheMarketWithPersonasAfterGenteDelPueblo()
    {
        var book = TestGame.NewSessionWithShippedLessons().Lessons.Book;

        Assert.Equal(
            [
                "first-words", "first-class", "tengo-y-necesito", "una-botella", "en-la-tienda", "tres-frutas", "el-pueblo", "un-pan", "vendo-madera", "numeros-y-pan", "una-antorcha", "diez-monedas", "gente-del-pueblo", "personas", "como-es", "ayer", "ayer-en-el-pueblo", "manana-en-el-pueblo", "el-mercado", "en-la-panaderia",
            ],
            book.Lessons.Select(static l => l.Id));
        var after = book.Lessons.ToDictionary(static l => l.Id, static l => l.After);
        Assert.Equal("tengo-y-necesito", after["en-la-tienda"]);
        Assert.Equal("en-la-tienda", after["el-pueblo"]);
        Assert.Equal("numeros-y-pan", after["gente-del-pueblo"]);
        Assert.Equal("gente-del-pueblo", after["personas"]);
        Assert.Equal("personas", after["como-es"]);
        Assert.Equal("manana-en-el-pueblo", after["el-mercado"]);
        Assert.Equal("como-es", after["ayer"]);
        Assert.Equal("ayer", after["ayer-en-el-pueblo"]);
        Assert.Equal("el-mercado", after["en-la-panaderia"]);
    }

    [Fact]
    public void EveryLessonOfTheChainComesAfterAnEarlierOneAndNoneIsLeftUnreachable()
    {
        var book = TestGame.NewSessionWithShippedLessons().Lessons.Book;
        var order = book.Lessons.Select(static l => l.Id).ToList();

        foreach (var lesson in book.Lessons.Where(static l => l.After is not null))
        {
            Assert.True(order.IndexOf(lesson.After!) < order.IndexOf(lesson.Id), $"{lesson.Id} comes after {lesson.After}, which the book lists later");
            Assert.True(book.Find(lesson.After!)!.Session <= lesson.Session, $"{lesson.Id} (session {lesson.Session}) is offered before its earlier lesson {lesson.After}'s session");
        }
    }

    [Fact]
    public void RequiredLessonsHoldsPabloLessonAfterLunasThree()
    {
        var required = TestGame.Data.Pass.RequiredLessons.ToList();

        Assert.Equal(["first-words", "first-class", "tengo-y-necesito", "en-la-tienda", "el-pueblo"], required.Take(5));
        Assert.Contains("personas", required);
        Assert.Equal(
            ["first-words", "first-class", "tengo-y-necesito", "en-la-tienda", "el-pueblo", "numeros-y-pan", "gente-del-pueblo", "personas", "como-es", "ayer", "ayer-en-el-pueblo", "manana-en-el-pueblo", "el-mercado"],
            required); // Z14: lessons 1 to 13 in book order; ayer-y-manana is deleted and the bakery class is optional
        Assert.DoesNotContain("en-la-panaderia", required);
    }

    [Fact]
    public void PabloIsMetThenHisClassWaitsForLunasThirdAndIsOfferedOnceItIsDone()
    {
        var session = TestGame.NewSessionWithShippedLessons();
        var runner = session.Lessons;
        runner.CountAsCompleted("first-words", 1);
        runner.CountAsCompleted("first-class", 1);
        Assert.Equal(LessonWaitKind.Meet, runner.WaitOf("en-la-tienda")!.Kind); // Pablo is not met yet
        Stage.TeleportToNpc(session, "shopkeeper");
        _ = session.OpenTalk("shopkeeper");
        Assert.Equal(LessonWaitKind.After, runner.WaitOf("en-la-tienda")!.Kind);
        Assert.Equal("tengo-y-necesito", runner.WaitOf("en-la-tienda")!.After);
        Assert.Equal("una-botella", runner.OfferFor("shopkeeper")?.LessonId);
        runner.CountAsCompleted("una-botella", 2);
        runner.CountAsCompleted("tengo-y-necesito", 1);
        Assert.Equal(LessonWaitKind.Open, runner.WaitOf("en-la-tienda")!.Kind);
        Assert.Equal("en-la-tienda", runner.OfferFor("shopkeeper")?.LessonId);
        runner.CountAsCompleted("en-la-tienda", 2);
        Assert.Equal(LessonWaitKind.Meet, runner.WaitOf("el-pueblo")!.Kind); // the fisher is next
    }
}
