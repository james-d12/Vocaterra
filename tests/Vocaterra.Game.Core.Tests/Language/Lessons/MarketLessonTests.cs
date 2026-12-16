using Vocaterra.Game.Core.Content;
using Vocaterra.Game.Core.Event;
using Vocaterra.Game.Core.Items;
using Vocaterra.Game.Core.Language.Book;
using Vocaterra.Game.Core.Language.Lessons;
using Vocaterra.Game.Core.Language.Speech;
using Vocaterra.Game.Core.Language.Words;
using Vocaterra.Game.Core.Npc;
using Vocaterra.Game.Core.Session;
using Vocaterra.Game.Core.Tests.TestSupport;
using Xunit.Abstractions;

namespace Vocaterra.Game.Core.Tests.Language.Lessons;

/// <summary>
/// The lesson "El mercado" (lesson 13, session 11, Z14 part B), an <c>a2</c> lesson and the last of the book: market day. The baker Luz counts her loaves (the numbers 11 to 20 are
/// <c>listen</c> steps; <c>tienes quince panes</c>, <c>tienes veinte panes</c>), buys the learner's wood (<c>quiero vender madera</c>: the intent <c>offer_item</c> and the host's <c>buy</c>);
/// the farmer León asks if an apple at a coin is dear or cheap (<c>es barato</c>) and sells one; the shopkeeper Pablo shows a coat at ten coins (<c>¿cuánto cuesta?</c>, <c>es caro</c>).
/// A learner arrives with no coins (V14, V17): the coin of the apple is the wood's, sold to Luz. Five new items: quince, veinte, vender, caro, barato.
/// </summary>
[Trait(TestSpeed.Trait, TestSpeed.Slow)]
public sealed class MarketLessonTests(ITestOutputHelper output)
{
    private const string LessonId = "el-mercado";

    // The wood a learner collects at the trees for the sale (the step asks for three or more: León's apples cost a coin each).
    private const int Wood = 3;

    private static LessonBook Book => TestGame.NewSessionWithShippedLessons().Lessons.Book;

    // Mañana en el pueblo done in session 10 (El mercado comes after it), then session 11 at the bakery: the baker's lesson starts by itself. A learner who followed
    // sessions 4 to 9 has no coins, the farmer's three apples, the two loaves of session 5 and the axe.
    private static VoxelSession SessionElevenAtBakery()
    {
        var session = TomorrowLessonTests.AtStep("(after the last step)"); // no step has this id: Mañana en el pueblo runs to its end
        Assert.Equal(LessonStatus.Completed, session.Lessons.StatusOf("manana-en-el-pueblo"));
        session.EndTalk();
        session.Day = 11;
        session.Sitting = 11;
        Stage.TeleportToNpc(session, "baker");
        _ = session.OpenTalkForClass("baker");
        return session;
    }

    // The lesson as a learner who gets everything right does it, up to the step with this id.
    internal static VoxelSession AtStep(string stepId) => Through(SessionElevenAtBakery(), stepId);

    private static VoxelSession Through(VoxelSession session, string stepId, List<LessonDriver.Done>? done = null)
    {
        while (session.Lessons.Current is { } step && step.Id != stepId)
        {
            if (Walk(session, step) is { } d)
            {
                done?.Add(d);
            }
        }

        return session;
    }

    // One step: a talk the step waits for (the walks back to the baker, to the farmer and to the stall) is opened at that NPC; the wood is collected at the trees (three
    // pieces, as the axe gathers them); every other step is the driver's (the sale and the apple are answer steps).
    private static LessonDriver.Done? Walk(VoxelSession session, LessonStep step)
    {
        if (step is { Type: LessonStepType.Do, Event: WorldEvents.TalkOpened, At: { } npc })
        {
            session.EndTalk();
            Stage.TeleportToNpc(session, npc);
            _ = session.OpenTalkForClass(npc);
            return null;
        }

        if (step is { Type: LessonStepType.Do, Event: WorldEvents.ItemPickedUp })
        {
            session.EndTalk();
            _ = session.Simulation.GrantItems(ItemId.Wood, Wood);
            return LessonDriver.DoStep(session);
        }

        return LessonDriver.DoStep(session);
    }

    private static LessonEvent Done(VoxelSession session, string stepId) =>
        Assert.Single(session.Events.OfType<LessonEvent>(), e => e.Kind == LessonEventKind.StepDone && e.StepId == stepId);

    // ---- The lesson

    private static readonly string[] StepIds =
    [
        "k0-how", "k0-review", "k1-fifteen", "k1-loaves", "k1-twenty", "k1-more", "k2-help", "k2-wood", "k2-back", "k3-sell", "k3-bye",
        "k4-walk", "k4-cheap", "k4-buy", "k5-walk", "k5-ask", "k5-dear", "k5-bye", "k6-recap",
    ];

    [Fact]
    public void ElMercadoIsTheBakersA2LessonOfSessionElevenAfterMananaEnElPuebloWithTheFarmerAndTheShopkeeper()
    {
        var lesson = Book.Find(LessonId)!;

        Assert.Equal(("baker", 11, false, "manana-en-el-pueblo", LessonLevels.A2), (lesson.Npc, lesson.Session, lesson.AutoStart, lesson.After, lesson.Level));
        Assert.StartsWith("Session 11", lesson.Objective, StringComparison.Ordinal);
        Assert.Contains("El mercado", lesson.Objective, StringComparison.Ordinal);
        Assert.Equal("El mercado", lesson.ShortTitle);
        Assert.Equal(StepIds, lesson.Steps.Select(static s => s.Id));
        Assert.Equal(["baker", "farmer", "shopkeeper"], lesson.Steps.Select(lesson.NpcOf).Distinct());
        Assert.Same(lesson, Book.Lessons[^2]); // the last of the book; the optional bakery class follows it
        Assert.Equal(11, SessionSkip.LastSession(Book));

        // The learner says eleven lines (a greeting, two counts, the plan, the sale, three prices and the apple, two goodbyes); the review at the start has five.
        Assert.Equal(
            ["bien-gracias", "tienes-quince-panes", "tienes-veinte-panes", "si-puedo-buscar-madera", "quiero-vender-madera", "adios", "es-barato", "quiero-una-manzana-roja-por-favor", "cuanto-cuesta", "es-caro", "adios"],
            lesson.Steps.Where(static s => s.Type is LessonStepType.Answer or LessonStepType.Repeat).Select(static s => s.Phrase!));
        Assert.Equal(
            ["quiero-dos-panes", "no-tengo-cuatro-monedas", "voy-a-comprar-pan", "manana-comprare-pan", "fue-a-la-panaderia"],
            lesson.Steps.Single(static s => s.Type == LessonStepType.Review).Candidates!.Select(static c => c.Phrase));
        Assert.Equal(["k0-how", "k3-bye", "k4-buy", "k5-ask", "k5-bye"], lesson.Steps.Where(static s => s.Build).Select(static s => s.Id));
        Assert.Equal(LessonStepType.Recap, lesson.Steps[^1].Type);
        Assert.InRange(lesson.Steps.Count, 12, 20);
        foreach (var step in lesson.Steps)
        {
            if (step.Line is { } line)
            {
                Assert.Equal(lesson.NpcOf(step), line.Speaker); // each line in its NPC's own voice (V01's rule)
            }

            foreach (var candidate in step.Candidates ?? [])
            {
                Assert.Equal(lesson.NpcOf(step), candidate.Line.Speaker);
            }
        }

        // A step that builds does not print its Spanish in its English cue (the build rule).
        var sheet = TestGame.Data.Phrases;
        foreach (var step in lesson.Steps.Where(static s => s.Build))
        {
            var spanish = sheet.Find(step.Phrase!)!.Spanish.TrimEnd('.', '¿', '?', '!');
            Assert.DoesNotContain(spanish, step.English, StringComparison.OrdinalIgnoreCase);
        }

        // The heard rows are lines of its steps.
        foreach (var id in new[] { "once-a-quince", "dieciseis-a-veinte", "cuantos-panes-tengo", "manzanas-del-mercado", "mas-barata-que-un-pan", "aqui-hay-de-todo" })
        {
            var row = sheet.Find(id)!;
            Assert.Equal("hears", row.Says);
            Assert.Contains(lesson.Steps, s => s.Line is { } line && row.AudioLineIds.Contains(line.LineId, StringComparer.Ordinal));
        }

        // The do steps: the trees, back to the bakery, the field, the stall. The sale and the apple are the answer steps' own exchange.
        var walks = lesson.Steps.Where(static s => s.Type == LessonStepType.Do).ToList();
        Assert.Equal(
            [
                (null, WorldEvents.ItemPickedUp, null, "madera"),
                ("npc.baker", WorldEvents.TalkOpened, "baker", null),
                ("npc.farmer", WorldEvents.TalkOpened, "farmer", null),
                ("stall", WorldEvents.TalkOpened, "shopkeeper", null),
            ],
            walks.Select(static s => ((string?)s.PointPlace, s.Event!, s.At, s.Detail)));
        Assert.All(walks, static s => Assert.False(string.IsNullOrWhiteSpace(s.Hud), s.Id));
        Assert.DoesNotContain(TestGame.Data.Objectives.Objectives, static o => o.Lesson == LessonId);

        // The numbers 11 to 20 are heard in Luz's count and said in a quantity; the lesson has one short English note on the first new form and no explain step.
        var steps = lesson.Steps.ToList();
        Assert.Equal("Once, doce, trece, catorce, quince.", steps.Single(static s => s.Id == "k1-fifteen").Line!.Text);
        Assert.Equal("Dieciséis, diecisiete, dieciocho, diecinueve, veinte.", steps.Single(static s => s.Id == "k1-twenty").Line!.Text);
        Assert.Equal(["Tienes quince panes.", "Tienes veinte panes.", "Es barato.", "Es caro."], new[] { "tienes-quince-panes", "tienes-veinte-panes", "es-barato", "es-caro" }.Select(id => sheet.Find(id)!.Spanish));
        Assert.DoesNotContain(lesson.Steps, static s => s.Type == LessonStepType.Explain);
        Assert.DoesNotContain("every lesson is done", steps[^1].English, StringComparison.Ordinal); // the optional bakery class still follows (Z16)
        Assert.Contains("optional bakery class", steps[^1].English, StringComparison.Ordinal);
        Assert.All(steps, s => Assert.True(s.English.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length <= 45, s.Id));
    }

    [Fact]
    public void ItsStepsDeclareTheirPersonAndItTeachesNoNewVerbForm()
    {
        var lesson = Book.Find(LessonId)!;
        var expected = new Dictionary<string, (string? Person, string? Tense)>
        {
            ["k1-loaves"] = ("2sg", "pres"),
            ["k1-more"] = ("2sg", "pres"),
            ["k4-cheap"] = ("3sg", null),
            ["k4-buy"] = ("1sg", null),
            ["k5-dear"] = ("3sg", null),
        };
        foreach (var step in lesson.Steps.Where(static s => s.Type is LessonStepType.Answer or LessonStepType.Repeat))
        {
            var want = expected.GetValueOrDefault(step.Id);
            Assert.Equal(want, (step.Person, step.Tense));
            Assert.Equal(step.Tense is not null, step.TenseRetry is not null);
        }

        Assert.Equal("poder", lesson.Steps.Single(static s => s.Id == "k2-help").Lemma);
        Assert.Empty(lesson.TaughtVerbs); // tienes is lesson 1's form (each form belongs to one lesson); vender is only said in the infinitive
    }

    [Fact]
    public void ItIsAnA2LessonAndTheValidatorPassesIt()
    {
        // Its words are A1 but cada and the numbers (A2, Luz's price and her count, heard); it is a2.
        Assert.Empty(GameDataValidator.Validate(TestGame.Data));
        Assert.Equal(LessonLevels.A2, Book.Find(LessonId)!.Level);
    }

    [Fact]
    public void EachStepsPhraseIsUnderstoodAtItsStepWithNoErrorAndEndsIt()
    {
        var lesson = Book.Find(LessonId)!;
        var sheet = TestGame.Data.Phrases;
        var session = SessionElevenAtBakery();
        foreach (var step in lesson.Steps.Where(static s => s.Phrase is not null && s.Type != LessonStepType.Review))
        {
            var row = sheet.Find(step.Phrase!)!;
            Assert.Contains(row.Intent!, TestGame.Bundle.Prompts[step.Prompt!].AllowedIntentIds);
            session = Through(session, step.Id);
            if (session.Lessons.AtPause)
            {
                Assert.True(session.Lessons.Continue());
            }

            var turn = session.Say(row.Spanish);

            Assert.True(turn.Communicated, row.Spanish);
            Assert.Equal(row.Intent, turn.Intent);
            Assert.Empty(turn.Errors);
            Assert.NotEqual(step.Id, session.Lessons.Current?.Id); // said at its step, it ends it
        }
    }

    [Fact]
    public void TheLessonIsNotOfferedBeforeMananaEnElPuebloIsDone()
    {
        var early = TomorrowLessonTests.AtStep("(after the last step)");
        early.EndTalk();
        early.Lessons.CountAsCompleted("vendo-madera", 3);
        Assert.Equal(LessonId, early.Lessons.OfferFor("baker")?.LessonId); // Mañana en el pueblo done and Luz met: the class is on offer

        var skipped = TestGame.NewSessionWithShippedLessons();
        skipped.Day = 11; // the day opens nothing: Luz is not met, and El mercado waits for the lesson before it (after)
        skipped.Sitting = 11;
        Assert.NotEqual(LessonId, skipped.Lessons.OfferFor("baker")?.LessonId);

        var session = SessionElevenAtBakery();
        Assert.Equal(LessonId, session.Lessons.Active!.Id);
        Assert.True(session.Lessons.Engaged);
    }

    [Fact]
    public void TheLessonRunsFromTheBakeryToTheFieldAndTheStallAndTheAppleIsPaidWithTheWoodsCoin()
    {
        var session = SessionElevenAtBakery();
        var bag = session.Simulation.Inventory;
        Assert.Equal((0, 3, 2, 1), (bag.Count(ItemId.Coin), bag.Count(TestItems.Apple), bag.Count(TestItems.Bread), bag.Count(TestItems.Axe))); // no coins (V14, V17)
        var earlier = session.Events.Count;

        var done = new List<LessonDriver.Done>();
        while (session.Lessons.StatusOf(LessonId) == LessonStatus.InProgress)
        {
            var step = session.Lessons.Current!;
            if (step.Id == "k2-wood")
            {
                Assert.Equal("Collect wood (madera) to sell to Luz", session.Lessons.HudLine);
            }

            if (step.Id == "k4-walk")
            {
                Assert.Equal(Wood, bag.Count(ItemId.Coin)); // the wood sold to Luz: a coin a piece (her line says so: «te pago una moneda por cada bloque»)
            }

            if (Walk(session, step) is { } d)
            {
                done.Add(d);
            }
        }

        foreach (var d in done)
        {
            output.WriteLine($"{d.Id,-12} {d.Type,-8} {d.Sent,-40} {d.Turn?.Intent,-16} {d.Outcome} {string.Join(" / ", d.Turn?.FollowUp ?? [])}");
        }

        Assert.Equal(LessonStatus.Completed, session.Lessons.StatusOf(LessonId));
        Assert.Equal(11, session.Lessons.Record.Single(static r => r.LessonId == LessonId).CompletedSession);
        Assert.All(done, static d => Assert.Equal(StepOutcome.Done, d.Outcome));

        // The sale: the wood is taken and the coins given, as the world works (the price is the host event's: one coin a block).
        var sale = done.Single(static d => d.Id == "k3-sell").Turn!;
        Assert.Equal(("offer_item", "baker"), (sale.Intent, sale.Npc));
        Assert.Contains(session.Events.Skip(earlier).OfType<WorldEvent>(), static e => e is { Name: WorldEvents.ItemTaken, Npc: "baker", Detail: "madera, request" });
        Assert.Contains(session.Events.Skip(earlier).OfType<WorldEvent>(), static e => e is { Name: WorldEvents.ItemGiven, Npc: "baker", Detail: "moneda, request" });

        // The apple: the farmer sells it for a coin, as his line says (an apple costs one coin, cheaper than the loaf at two).
        Assert.Contains(session.Events.Skip(earlier).OfType<WorldEvent>(), static e => e is { Name: WorldEvents.ItemGiven, Npc: "farmer", Detail: "manzana, request" });

        var turns = done.Where(static d => d.Turn is not null && d.Type is "answer" or "repeat").ToList();
        Assert.All(turns, static d =>
        {
            Assert.True(d.Turn!.Communicated, d.Id);
            Assert.Empty(d.Turn.Errors);
        });
        Assert.Equal(["baker", "baker", "baker", "baker", "baker", "baker", "farmer", "farmer", "shopkeeper", "shopkeeper", "shopkeeper"], turns.Select(static d => d.Turn!.Npc));
        var review = done.Single(static d => d.Type == "review");
        Assert.Equal(("k0-review", "baker", true), (review.Id, review.Turn!.Npc, review.Turn!.Communicated));

        // The coin path: no coins in; three wood sold for three coins; one apple bought for one. Out: two coins, four apples, two loaves and the axe.
        Assert.Equal((2, 4, 2, 1, 0), (bag.Count(ItemId.Coin), bag.Count(TestItems.Apple), bag.Count(TestItems.Bread), bag.Count(TestItems.Axe), bag.Count(ItemId.Wood)));
    }

    [Fact]
    public void FromASkipToSessionElevenALearnerWithNoCoinsFinishesTheLessonAndTheRecapNamesThePlayer()
    {
        // --skip-to-session 11: a new game where a learner who did sessions 1 to 10 stands, with no coins (V14, V17), under a typed name.
        var session = new VoxelSession(TestGame.Data.ForPlayer("Ana"), TestGame.Seed, GuideSession.DefaultStartedAt, TestGame.Route(), CreditRules.FullTyped);
        SessionSkip.Apply(session, 11);
        Assert.True(session.Lessons.IsUnlocked(session.Lessons.Book.Find(LessonId)!)); // open at Luz, not forced on the objective or the beacon (L01)
        Assert.Equal(LessonStatus.NotStarted, session.Lessons.StatusOf(LessonId));
        Assert.Equal(0, session.Simulation.Inventory.Count(ItemId.Coin));
        Stage.TeleportToNpc(session, "baker");
        _ = session.OpenTalkForClass("baker");
        Assert.Equal(LessonId, session.Lessons.Active!.Id);

        _ = Through(session, "(after the last step)");

        Assert.Equal(LessonStatus.Completed, session.Lessons.StatusOf(LessonId));
        Assert.Equal((2, 4), (session.Simulation.Inventory.Count(ItemId.Coin), session.Simulation.Inventory.Count(TestItems.Apple)));
        Assert.Contains("Well done, Ana.", session.Lessons.Book.Find(LessonId)!.Steps[^1].English, StringComparison.Ordinal);
    }

    // ---- Person, number and the core's slips at their steps

    [Theory]
    [InlineData("k1-loaves", "tengo quince panes", "wrong person: said 1sg, expected 2sg", "“tienes”")]
    [InlineData("k1-more", "tengo veinte panes", "wrong person: said 1sg, expected 2sg", "“tienes”")]
    public void ARightPhraseInAnotherPersonIsAMissWithTheStepsRetry(string stepId, string said, string reason, string hint)
    {
        var session = AtStep(stepId);
        var attempts = session.Lessons.Attempts;

        var turn = session.Say(said);

        Assert.True(turn.Communicated, said);
        Assert.Equal(stepId, session.Lessons.Current!.Id); // a miss: the step stays
        Assert.Equal(attempts + 1, session.Lessons.Attempts);
        Assert.Contains(hint, session.Lessons.View!.Hint, StringComparison.Ordinal);
        Assert.Contains(session.Events.OfType<LessonEvent>(), e => e.Kind == LessonEventKind.Retry && e.StepId == stepId && e.Detail!.StartsWith(reason, StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("hola, quiero vender madera")]
    [InlineData("buenos días, luz, quiero vender madera")]
    public void AGreetingBeforeTheSaleIsCreditedAsTheSale(string said)
    {
        // M113: the greeting (and the baker's name) before the request leave the request's reading, so the step is the sale and the baker takes the wood.
        var session = AtStep("k3-sell");
        var earlier = session.Events.Count;

        var turn = session.Say(said);

        Assert.Equal("offer_item", turn.Intent);
        Assert.True(turn.Communicated, said);
        Assert.NotEqual("k3-sell", session.Lessons.Current?.Id);
        Assert.NotNull(Done(session, "k3-sell")); // the step is done, not a retry
        Assert.Contains(session.Events.Skip(earlier).OfType<WorldEvent>(), static e => e is { Name: WorldEvents.ItemTaken, Npc: "baker", Detail: "madera, request" });
    }

    [Theory]
    [InlineData("k1-loaves", "tienes quince pan", "noun.number", "panes")]
    [InlineData("k4-cheap", "la manzana es barato", "gender.agree", "barata")] // M62: a predicate adjective agrees with its subject
    [InlineData("k5-dear", "el abrigo es cara", "gender.agree", "caro")]
    [InlineData("k3-sell", "yo quieres vender madera", "conj.person", "quiero")]
    public void ASlipIsTheCoresAndTheStepGoesOn(string stepId, string said, string tag, string expected)
    {
        var session = AtStep(stepId);
        var turn = session.Say(said);

        Assert.True(turn.Communicated, said);
        Assert.Equal(expected, Assert.Single(turn.Errors, e => e.Tag == tag).Expected);
        Assert.NotEqual(stepId, session.Lessons.Current?.Id); // a slip: the step goes on
        Assert.Equal("with a slip", Done(session, stepId).Detail);
    }

    [Theory]
    [InlineData("k1-more", "no, no tienes veinte panes")]
    [InlineData("k5-dear", "no es caro")]
    public void ANoWhereTheStepAsksForAnAnswerIsAMissAndTheStepStays(string stepId, string said)
    {
        var session = AtStep(stepId);

        _ = session.Say(said);

        Assert.Equal(stepId, session.Lessons.Current!.Id);
    }

    // ---- The book

    [Fact]
    public void TheLessonsPageSaysTheSeriesIsDoneOnceTheOptionalClassIsCountedToo()
    {
        var session = TestGame.NewSessionWithShippedLessons();
        SessionSkip.Apply(session, 11);
        Stage.TeleportToNpc(session, "baker");
        _ = session.OpenTalkForClass("baker");
        _ = Through(session, "(after the last step)");
        Assert.Equal(LessonStatus.Completed, session.Lessons.StatusOf(LessonId));

        session.Lessons.CountAsCompleted("en-la-panaderia", 12); // W10: the optional bakery class, counted as done too, so that every lesson is
        var lines = BookPages.Lessons(session.Locale, session.Lessons.Record, session.Phrases, null, BookPages.Waits(session.Lessons));
        Assert.Equal("Every lesson of the village is done, all 20: the series ends here. Practise any of them again with its button below.", lines[0].Text);
        Assert.Equal(BookTone.Gold, lines[0].Tone);
        Assert.DoesNotContain(lines, static l => l.Text.StartsWith("next:", StringComparison.Ordinal) || l.Text.StartsWith("open:", StringComparison.Ordinal));
        Assert.Equal(20, session.Lessons.Record.Count(static r => r.Status == LessonStatus.Completed));
    }

    [Fact]
    public void TheBakerTheFarmerAndTheShopkeeperSpeakTheLessonsLinesWithTheirOwnVoices()
    {
        var data = TestGame.Data;
        Assert.Equal(
            ("baker", "baker", "farmer", "farmer", "shopkeeper", "shopkeeper", "shopkeeper", "baker"),
            (SpeechSpeakers.OfPool("el-mercado.more", data.Npcs), SpeechSpeakers.OfPool("el-mercado.need", data.Npcs), SpeechSpeakers.OfPool("el-mercado.price", data.Npcs),
             SpeechSpeakers.OfPool("el-mercado.pay", data.Npcs), SpeechSpeakers.OfPool("el-mercado.coat", data.Npcs), SpeechSpeakers.OfPool("el-mercado.coat_price", data.Npcs),
             SpeechSpeakers.OfPool("el-mercado.coat_bye", data.Npcs), SpeechSpeakers.OfPool("baker.buy", data.Npcs)));
        Assert.Equal(NpcEffect.BuyAt(ItemId.Wood, 1), data.HostEvents.Of("baker", "baker.buy_wood"));
    }
}
