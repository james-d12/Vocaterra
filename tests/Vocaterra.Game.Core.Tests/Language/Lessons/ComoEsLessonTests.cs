using Vocaterra.Game.Core.Content;
using Vocaterra.Game.Core.Event;
using Vocaterra.Game.Core.Items;
using Vocaterra.Game.Core.Language.Lessons;
using Vocaterra.Game.Core.Language.Phrases;
using Vocaterra.Game.Core.Language.Speech;
using Vocaterra.Game.Core.Session;
using Vocaterra.Game.Core.Tests.TestSupport;
using Xunit.Abstractions;

namespace Vocaterra.Game.Core.Tests.Language.Lessons;

/// <summary>
/// Lesson 9, «¿Cómo es?» (Z11, D-game-38): León at the field. His first words depend on the talk (a stranger is asked the name, someone met is asked «¿Qué tal?»), then the apples (what the
/// learner likes, what the apple is like, a red one asked for and its price told), the water order told and taken inside the class, the walk to the river and back and the apples given. Through
/// the real core, step by step: the fourteen steps, the two openings, what each said step credits, the person, negation and gender checks, the shop held at the request for an apple, the coins
/// either way, the order cases (fresh, taken before, delivered before, put off, paused) and León outside the class.
/// </summary>
public sealed class ComoEsLessonTests(ITestOutputHelper output)
{
    private const string LessonId = "como-es";

    private static readonly string[] StepIds =
    [
        "c1-name", "c1-how", "c1-review", "c2-look", "c2-like", "c2-much", "c3-big", "c3-want", "c3-price", "c4-plan", "c5-river", "c5-back", "c6-review", "c6-recap",
    ];

    private const string LeonOffers = "Mis plantas necesitan agua. ¿Me traes agua del río? Te doy tres manzanas.";

    private static LessonBook Book => TestGame.NewSessionWithShippedLessons().Lessons.Book;

    // Personas done in session 6 (¿Cómo es? comes after it), then session 7 at León's field. The run of the earlier lessons is played, so a learner who followed sessions 4 to 8 has no coins (the
    // two went on the axe) and the bread and the axe; the water a learner carries from session 1 is granted when a test wants it. With `met`, a first talk was had before the class (he was only
    // said hello to and his order put off), so the class opens on a talk that is not the first; the learner who never talked to him gets the class in the first talk.
    private static VoxelSession SessionSevenAtFarmer(bool met = false, int coins = 0, int water = 0, string player = "Mateo", string? due = null)
    {
        var session = PersonasLessonTests.AtStep("(after the last step)", player); // no step has this id: Personas runs to its end
        Assert.Equal(LessonStatus.Completed, session.Lessons.StatusOf("personas"));
        session.EndTalk();
        if (met)
        {
            // The learner said hello to León in an earlier session (the class is not on offer before session 7), so the class opens on a talk that is not the first.
            Stage.TeleportToNpc(session, "farmer");
            _ = session.OpenTalk("farmer");
            session.EndTalk();
        }

        session.Day = 7;
        session.Sitting = 7;
        if (due is not null)
        {
            // The phrase was credited in an earlier play session, so its review is due: the review step asks it (a review with nothing due is skipped).
            session.PhraseProgress.Restore([new PhraseRecord(due, SupportLevel.CardAndAudio, CreditedUses: 1, LastCreditedAt: 1, LastCreditedSession: 0)]);
        }

        GrantAll(session, coins, water);
        Stage.TeleportToNpc(session, "farmer");
        _ = session.OpenTalkForClass("farmer");
        Assert.Equal(LessonId, session.Lessons.Active?.Id);
        return session;
    }

    private static void GrantAll(VoxelSession session, int coins, int water)
    {
        if (coins > 0)
        {
            Assert.Equal(0, session.Simulation.GrantItems(ItemId.Coin, coins));
        }

        if (water > 0)
        {
            Assert.Equal(0, session.Simulation.GrantItems(ItemId.WaterBottle, water));
        }
    }

    internal static VoxelSession AtStep(string stepId, bool met = false, int coins = 0, int water = 0, string player = "Mateo")
    {
        var session = SessionSevenAtFarmer(met, coins, water, player);
        while (session.Lessons.Current is { } step && step.Id != stepId)
        {
            _ = Walk(session, step);
        }

        return session;
    }

    // One step: at the river the learner fills the bottle (granted here when the bag holds no water), and the arrival ends the step; a talk the step waits for (the delivery, which happens as the
    // talk opens) is opened at that NPC; every other step is the driver's.
    private static LessonDriver.Done? Walk(VoxelSession session, LessonStep step)
    {
        if (step.Id == "c5-river")
        {
            session.EndTalk();
            if (session.Simulation.Inventory.Count(ItemId.WaterBottle) == 0)
            {
                Assert.Equal(0, session.Simulation.GrantItems(ItemId.WaterBottle, 1));
            }

            return LessonDriver.DoStep(session);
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

    private static void AssertMiss(VoxelSession session, string said, string stepId, string reasonStart, string hintContains)
    {
        var attempts = session.Lessons.Attempts;
        var turn = session.Say(said);

        Assert.True(turn.Communicated, said);
        Assert.True(turn.LessonHandled, said);
        Assert.Equal(stepId, session.Lessons.Current!.Id); // a miss: the step stays
        Assert.Equal(attempts + 1, session.Lessons.Attempts);
        Assert.Contains(hintContains, session.Lessons.View!.Hint, StringComparison.Ordinal);
        Assert.True(
            session.Events.OfType<LessonEvent>().Any(e => e.Kind == LessonEventKind.Retry && e.StepId == stepId && e.Detail!.StartsWith(reasonStart, StringComparison.Ordinal)),
            string.Join(" | ", session.Events.OfType<LessonEvent>().Where(e => e.Kind == LessonEventKind.Retry).Select(static e => e.Detail)));
    }

    // ---- The lesson

    [Fact]
    public void ComoEsIsTheFarmersA2LessonOfSessionSevenAfterPersonasAndStaysAtTheField()
    {
        var lesson = Book.Find(LessonId)!;

        Assert.Equal(StepIds, lesson.Steps.Select(static s => s.Id));
        Assert.Equal(("farmer", 7, false, "personas", LessonLevels.A2), (lesson.Npc, lesson.Session, lesson.AutoStart, lesson.After, lesson.Level));
        Assert.StartsWith("Session 7", lesson.Objective, StringComparison.Ordinal);
        Assert.Contains("field", lesson.Objective, StringComparison.Ordinal);
        Assert.Contains("León", lesson.Objective, StringComparison.Ordinal);
        Assert.Contains("¿Cómo es?", lesson.Objective, StringComparison.Ordinal);
        Assert.Equal("¿Cómo es?", lesson.ShortTitle);
        Assert.Contains("farmer", Book.Find("personas")!.Steps[^1].English, StringComparison.Ordinal); // lesson 8's recap names León as what comes next
        Assert.Equal(["farmer"], lesson.Steps.Select(lesson.NpcOf).Distinct()); // no walk to the stall: the class stays at the field and the river
        Assert.Equal(LessonStepType.Recap, lesson.Steps[^1].Type);
        Assert.Equal(
            ["me-llamo-player", "bien-gracias", "me-gusta-la-manzana", "me-gusta-mucho", "la-manzana-es-grande", "quiero-una-manzana-roja-por-favor", "voy-a-buscar-agua"],
            lesson.TaughtPhrases);
        Assert.Equal(
            [["necesito-agua", "tengo-madera", "quiero-agua-por-favor"], ["gracias", "adios"]],
            lesson.Steps.Where(static s => s.Type == LessonStepType.Review).Select(static s => s.Candidates!.Select(static c => c.Phrase).ToArray()));
        Assert.Equal([("c1-name", "first"), ("c1-how", "again")], lesson.Steps.Where(static s => s.Meeting is not null).Select(static s => (s.Id, s.Meeting!)));
        Assert.Equal(["c3-want"], lesson.Steps.Where(static s => s.HoldShop).Select(static s => s.Id)); // «Quiero una manzana roja» is the answer and no purchase, with or without coins
        Assert.Equal(
            ["¿Qué necesitas?", "¿Qué tienes?", "¿Quieres agua?"],
            lesson.Steps.Single(static s => s.Id == "c1-review").Candidates!.Select(static c => c.Line.Text)); // the spine verbs again: necesitar, tener, querer
        Assert.Equal(["c1-name", "c1-how", "c3-big", "c4-plan"], lesson.Steps.Where(static s => s.Build).Select(static s => s.Id)); // c3-want is not: «roja» is new; c3-big is: «grandes» was heard at c2-look
        foreach (var step in lesson.Steps)
        {
            if (step.Line is { } line)
            {
                Assert.Equal("farmer", line.Speaker);
            }

            foreach (var candidate in step.Candidates ?? [])
            {
                Assert.Equal("farmer", candidate.Line.Speaker);
            }
        }

        // The do steps: the river's bank where the fisher stands, and the delivery.
        var walks = lesson.Steps.Where(static s => s.Type == LessonStepType.Do).ToList();
        Assert.Equal(
            [("npc.fisher", WorldEvents.BeaconReached, "npc.fisher"), (null, WorldEvents.OrderDelivered, "water-for-plants")],
            walks.Select(static s => (s.PointPlace, s.Trigger!.Event, s.Trigger.Detail)));
        Assert.All(walks, static s => Assert.False(string.IsNullOrWhiteSpace(s.Hud), s.Id));

        // The order is told at the plan step and nothing in the lesson is in the past (that is lesson 10's).
        var order = TestGame.Data.Objectives.Find("water-for-plants")!;
        Assert.Equal((LessonId, "c4-plan"), (order.Lesson, order.LessonStep));
        Assert.Empty(GameDataValidator.Validate(TestGame.Data));
        Assert.DoesNotContain(lesson.Steps, static s => s.Tense == "pret");
    }

    [Fact]
    public void LeonAsksEachLineOfTheLessonAndNoLineSaysWhatTheNextAnswerRepeats()
    {
        var lesson = Book.Find(LessonId)!;
        var expected = new Dictionary<string, string>
        {
            ["c1-name"] = "¡Hola! ¿Cómo te llamas?",
            ["c1-how"] = "¡Hola otra vez! ¿Qué tal?",
            ["c2-like"] = "¿Te gusta la manzana?",
            ["c2-much"] = "¿Te gusta mucho o un poco?",
            ["c3-big"] = "¿Cómo es la manzana?",
            ["c3-want"] = "¿Quieres una manzana?",
            ["c4-plan"] = "Mis plantas necesitan agua. Si me traes agua del río, te doy tres manzanas. ¿Qué vas a hacer?",
        };

        Assert.Equal(expected, lesson.Steps.Where(static s => s.Type == LessonStepType.Answer).ToDictionary(static s => s.Id, static s => s.Line!.Text));
        Assert.Equal("Mira mis manzanas. Son rojas y grandes.", lesson.Steps.Single(static s => s.Id == "c2-look").Line!.Text);
        Assert.Equal("Una manzana cuesta una moneda.", lesson.Steps.Single(static s => s.Id == "c3-price").Line!.Text); // true with coins or without

        // Owner's rule (Z04b): the heard line before a question does not hold the answer, and no said line is contained in the next.
        var session = TestGame.NewSessionWithShippedLessons();
        var said = lesson.Steps.Where(static s => s.Phrase is not null && s.Type != LessonStepType.Review).Select(s => session.Phrases.Find(s.Phrase!)!.Spanish).ToList();
        for (var i = 1; i < said.Count; i++)
        {
            Assert.DoesNotContain(Strip(said[i - 1]), Strip(said[i]), StringComparison.Ordinal);
        }

        Assert.DoesNotContain("roja", lesson.Steps.Single(static s => s.Id == "c3-want").Line!.Text, StringComparison.Ordinal);
        Assert.DoesNotContain("grande", lesson.Steps.Single(static s => s.Id == "c3-big").Line!.Text, StringComparison.Ordinal);
    }

    private static string Strip(string text) => new([.. text.ToLowerInvariant().Where(char.IsLetter)]);

    [Fact]
    public void ItsSaidStepsDeclareThePersonAndThePlanTenseAndItsVerbsAreSerAndGustar()
    {
        var lesson = Book.Find(LessonId)!;
        var expected = new Dictionary<string, (string? Person, string? Tense)>
        {
            ["me-llamo-player"] = (null, null),
            ["bien-gracias"] = (null, null),
            ["me-gusta-la-manzana"] = ("3sg", "pres"),
            ["me-gusta-mucho"] = ("3sg", "pres"),
            ["la-manzana-es-grande"] = ("3sg", null),
            ["quiero-una-manzana-roja-por-favor"] = ("1sg", null),
            ["voy-a-buscar-agua"] = ("1sg", "ir-a"),
        };

        foreach (var step in lesson.Steps.Where(static s => s.Type == LessonStepType.Answer))
        {
            Assert.Equal(expected[step.Phrase!], (step.Person, step.Tense));
            Assert.True(step.Person is null || !string.IsNullOrWhiteSpace(step.PersonRetry), step.Id);
            Assert.Equal(step.Tense == TaughtVerbForm.NearFuture, step.PresentNote is not null);
        }

        // Both gustar steps and the two negation-sensitive steps carry a negation retry; the shipped forms are the third person of ser (heard: son) and of gustar.
        Assert.All(lesson.Steps.Where(static s => s.Phrase is "me-gusta-la-manzana" or "me-gusta-mucho"), static s => Assert.False(string.IsNullOrWhiteSpace(s.NegationRetry), s.Id));
        Assert.Equal(["ser 3 pl pres", "gustar 3 sg pres"], lesson.TaughtVerbs.Select(static v => $"{v.Lemma} {v.Person} {v.Number} {v.Tense}"));
        var earlier = Book.Lessons.TakeWhile(static l => l.Id != LessonId).SelectMany(static l => l.TaughtVerbs).ToList();
        Assert.Contains(new TaughtVerbForm("buscar", "1", "sg", TaughtVerbForm.NearFuture), earlier);
    }

    [Fact]
    public void ItIsAnA2LessonBecauseItsOrderLineUsesA2WordsAndTheValidatorHoldsItThere()
    {
        // The order's line says plantas and traes (planta and traer are A2 in the bundle's lists): the lesson is held to A2, and no lesson word is above it. The earlier eight stay a1.
        Assert.Empty(GameDataValidator.Validate(TestGame.Data));
        Assert.Equal([LessonLevels.A1, LessonLevels.A1, LessonLevels.A1, LessonLevels.A1, LessonLevels.A1, LessonLevels.A1, LessonLevels.A1, LessonLevels.A1, LessonLevels.A2], Book.Lessons.Take(9).Select(static l => l.Level));
        Assert.True(TestGame.Bundle.Cefr["a2"].Contains("traer") && !TestGame.Bundle.Cefr["a1"].Contains("traer"));
        Assert.True(TestGame.Bundle.Cefr["a2"].Contains("planta") && !TestGame.Bundle.Cefr["a1"].Contains("planta"));
    }

    [Fact]
    public void TheLessonIsNotOfferedBeforePersonasIsDoneNorBeforeSessionSeven()
    {
        var early = TestGame.NewSessionWithShippedLessons();
        Stage.CountBookBefore(early, LessonId);
        early.Day = 6;
        early.Sitting = 6;
        Assert.NotEqual(LessonId, early.Lessons.OfferFor("farmer")?.LessonId);

        var skipped = TestGame.NewSessionWithShippedLessons();
        skipped.Day = 7; // session 7 reached without lesson 8: ¿Cómo es? waits for it (after)
        skipped.Sitting = 7;
        Assert.Null(skipped.Lessons.OfferFor("farmer"));
        Assert.Equal(LessonStatus.NotStarted, skipped.Lessons.StatusOf(LessonId));

        var session = SessionSevenAtFarmer();
        Assert.Equal(LessonId, session.Lessons.Active!.Id);
        Assert.True(session.Lessons.Engaged);
    }

    // ---- The opening: a name for a stranger, «¿Qué tal?» for someone met

    [Fact]
    public void ALearnerWhoNeverTalkedToLeonIsAskedTheNameAndTheHowAreYouStepIsSkipped()
    {
        var session = SessionSevenAtFarmer(player: "Sofía");
        Assert.Equal(("c1-name", "¡Hola! ¿Cómo te llamas?"), (session.Lessons.Current!.Id, session.Lessons.Current.Line!.Text));

        var turn = session.Say("Me llamo Sofía");

        Assert.Equal("ask_name", turn.Intent);
        Assert.Equal("sofía", turn.Slots["name"].ToLowerInvariant());
        Assert.Equal("c2-look", session.Lessons.Current!.Id); // the review step after it is skipped: nothing is due
        Assert.Equal([("c1-name", StepOutcome.Done), ("c1-how", StepOutcome.Skipped)], Outcomes(session).Take(2));
    }

    [Fact]
    public void ALearnerWhoTalkedToLeonBeforeIsAskedHowTheyAreAndTheNameStepIsSkipped()
    {
        var session = SessionSevenAtFarmer(met: true);
        Assert.Equal(("c1-how", "¡Hola otra vez! ¿Qué tal?"), (session.Lessons.Current!.Id, session.Lessons.Current.Line!.Text));
        Assert.Equal([("c1-name", StepOutcome.Skipped)], Outcomes(session));

        var turn = session.Say("Bien, gracias");

        Assert.Equal("state_wellbeing", turn.Intent);
        Assert.Equal("c2-look", session.Lessons.Current!.Id); // the review step after it is skipped: nothing is due
        Assert.Equal([("c1-name", StepOutcome.Skipped), ("c1-how", StepOutcome.Done)], Outcomes(session).Take(2));
    }

    [Fact]
    public void TheFirstTalkIsRememberedOnlyForThatTalkAndAClassTakenUpAgainKeepsItsStep()
    {
        var session = TestGame.NewSessionWithShippedLessons();
        Stage.TeleportToNpc(session, "farmer");
        _ = session.OpenTalk("farmer");
        Assert.True(session.FirstTalkWith("farmer"));
        Assert.False(session.FirstTalkWith("smith"));
        session.EndTalk();
        Assert.False(session.FirstTalkWith("farmer"));
        _ = session.OpenTalk("farmer");
        Assert.False(session.FirstTalkWith("farmer")); // met: the class would open on «¿Qué tal?»

        // A class paused at the how-are-you step comes back to it, not to the first-talk name.
        var paused = SessionSevenAtFarmer(met: true);
        Assert.Equal("c1-how", paused.Lessons.Current!.Id);
        paused.EndTalk();
        _ = paused.OpenTalkForClass("farmer");
        Assert.Equal("c1-how", paused.Lessons.Current!.Id);
    }

    // ---- The review after the opening: it asks the due phrase of the spine, and is skipped when none is due

    [Theory]
    [InlineData("necesito-agua", "¿Qué necesitas?", "Necesito agua", "state_want")]
    [InlineData("tengo-madera", "¿Qué tienes?", "Tengo madera", "state_have")]
    [InlineData("quiero-agua-por-favor", "¿Quieres agua?", "Quiero agua, por favor", "state_want")]
    public void TheReviewAsksTheDuePhraseOfItsThreeAndCreditsTheAnswer(string due, string asks, string said, string intent)
    {
        var session = SessionSevenAtFarmer(met: true, due: due);
        _ = LessonDriver.DoStep(session); // c1-how
        Assert.Equal("c1-review", session.Lessons.Current!.Id);
        Assert.Equal(asks, session.Lessons.Current.Line!.Text);

        var turn = session.Say(said);

        Assert.Equal(intent, turn.Intent);
        Assert.Empty(turn.Errors);
        Assert.Equal("c2-look", session.Lessons.Current!.Id);
        Assert.Contains(("c1-review", StepOutcome.Done), Outcomes(session));
    }

    [Fact]
    public void TheReviewIsSkippedWhenNothingIsDueAndTheLearnerIsToldItRan()
    {
        var session = SessionSevenAtFarmer(met: true);

        _ = LessonDriver.DoStep(session); // c1-how

        Assert.Equal("c2-look", session.Lessons.Current!.Id);
        Assert.Contains(("c1-review", StepOutcome.Skipped), Outcomes(session));
    }

    // ---- The walk

    [Theory]
    [InlineData("Mateo", 0, false)]
    [InlineData("Sofía", 2, false)]
    [InlineData("Mateo", 0, true)]
    [InlineData("Sofía", 2, true)]
    public void ThePlayerWalksTheWholeClassWithTypedAnswersAndEveryStepEndsDoneOrIsTheOpeningNotTaken(string player, int coins, bool met)
    {
        var session = SessionSevenAtFarmer(met, coins, player: player);
        Assert.Equal((coins, 0, 0), (session.Simulation.Inventory.Count(ItemId.Coin), session.Simulation.Inventory.Count(TestItems.Apple), session.Simulation.Inventory.Count(ItemId.WaterBottle)));

        var done = new List<LessonDriver.Done>();
        while (session.Lessons.StatusOf(LessonId) == LessonStatus.InProgress)
        {
            var step = session.Lessons.Current!;
            if (step.Id == "c5-river")
            {
                Assert.Equal(("npc.fisher", "pescador"), (session.Pointer!.Point, session.Pointer.Place)); // the river's bank, where the fisher stands
                Assert.Equal("Go to the river (río) by the bridge and fill your bottle with water (agua)", session.Lessons.HudLine);
            }

            if (Walk(session, step) is { } d)
            {
                done.Add(d);
            }

            if (step.Id == "c3-want")
            {
                // «Quiero una manzana roja» is the step's answer and no purchase, with coins or without: nothing changes hands and León says nothing of coins.
                Assert.Equal((coins, 0), (session.Simulation.Inventory.Count(ItemId.Coin), session.Simulation.Inventory.Count(TestItems.Apple)));
                Assert.DoesNotContain(done[^1].Shown, static l => l.Contains("monedas", StringComparison.Ordinal));
                Assert.DoesNotContain(session.Events.OfType<WorldEvent>(), static e => e.Name is WorldEvents.ItemTaken or WorldEvents.ItemGiven && e.Npc == "farmer");
            }

            if (step.Id == "c5-back")
            {
                Assert.Equal((0, 3, coins), (session.Simulation.Inventory.Count(ItemId.WaterBottle), session.Simulation.Inventory.Count(TestItems.Apple), session.Simulation.Inventory.Count(ItemId.Coin)));
            }
        }

        foreach (var d in done)
        {
            output.WriteLine($"{d.Id,-10} {d.Type,-8} {d.Sent,-36} {d.Turn?.Intent,-16} {d.Outcome}");
        }

        foreach (var e in session.Events.OfType<LessonEvent>().Where(static e => e.StepId is "c4-plan" or "c5-back"))
        {
            output.WriteLine($"{e.StepId} {e.Kind} {e.Detail}");
        }

        Assert.Equal(LessonStatus.Completed, session.Lessons.StatusOf(LessonId));
        Assert.Equal(7, session.Lessons.Record.Single(static r => r.LessonId == LessonId).CompletedSession);
        Assert.All(done, static d => Assert.Equal(StepOutcome.Done, d.Outcome));
        Assert.Equal(StepOutcome.Skipped, session.Lessons.OutcomesOf(LessonId).Single(o => o.StepId == (met ? "c1-name" : "c1-how")).Outcome);
        Assert.Equal(StepOutcome.Done, session.Lessons.OutcomesOf(LessonId).Single(o => o.StepId == (met ? "c1-how" : "c1-name")).Outcome);

        var turns = done.Where(static d => d.Turn is not null && d.Type != "review").ToList();
        Assert.Equal(
            [met ? "Bien, gracias" : $"Me llamo {player}", "Me gusta la manzana", "Me gusta mucho", "La manzana es grande", "Quiero una manzana roja, por favor", "Voy a buscar agua"],
            turns.Select(static d => d.Sent));
        Assert.Equal([met ? "state_wellbeing" : "ask_name", "state_like", "state_like", "describe", "request_item", "state_action"], turns.Select(static d => d.Turn!.Intent));
        Assert.All(turns, static d =>
        {
            Assert.True(d.Turn!.Communicated, d.Id);
            Assert.Empty(d.Turn.Errors);
            Assert.True(d.Turn.LessonHandled, d.Id);
        });
        Assert.All(turns, static d => Assert.Equal("farmer", d.Turn!.Npc));

        var world = session.Events.OfType<WorldEvent>().ToList();
        Assert.Contains(world, static e => e.Name == WorldEvents.OrderAccepted && e.Npc == "farmer" && e.Detail == "water-for-plants, lesson");
        Assert.Contains(world, static e => e.Name == WorldEvents.OrderDelivered && e.Npc == "farmer" && e.Detail == "water-for-plants");
        Assert.Contains(world, static e => e.Name == WorldEvents.ItemGiven && e.Npc == "farmer" && e.Detail == "manzana, order");
        Assert.True(session.Objectives.Single(static o => o.Id == "water-for-plants").Complete);
    }

    // ---- What each said step credits, and the checks

    [Theory]
    [InlineData("c1-name", "me llamo sofía", "gracias", "c2-look")]
    [InlineData("c2-like", "me gusta la manzana", "gracias", "c2-much")]
    [InlineData("c2-like", "sí, me gusta", "adiós", "c2-much")]
    [InlineData("c2-much", "me gusta mucho", "hola", "c3-big")]
    [InlineData("c3-big", "la manzana es grande", "gracias", "c3-want")]
    [InlineData("c3-big", "es grande", "adiós", "c3-want")]
    [InlineData("c3-want", "quiero una manzana roja por favor", "hola", "c3-price")]
    [InlineData("c3-want", "quiero una manzana roja", "gracias", "c3-price")]
    [InlineData("c4-plan", "voy a buscar agua", "hola", "c5-river")]
    [InlineData("c4-plan", "yo voy a buscar agua", "gracias", "c5-river")]
    public void EachSaidStepCreditsItsPhraseAndMissesAnotherIntent(string stepId, string right, string wrong, string next)
    {
        var session = AtStep(stepId, player: "Sofía");
        _ = session.Say(wrong);
        Assert.Equal(stepId, session.Lessons.Current!.Id); // not credited

        _ = session.Say(right);

        Assert.Equal(next, session.Lessons.Current!.Id);
        Assert.True(Outcomes(session).Contains((stepId, StepOutcome.Done)), string.Join(", ", Outcomes(session)));
    }

    [Theory]
    [InlineData("c2-like", "me gusta la manzana", "me gusta la manzana")]
    [InlineData("c2-much", "me gusta mucho", "me gusta mucho")]
    public void ANoWhereTheStepExpectsTheLikingIsAMissWithItsNegationRetry(string stepId, string right, string ending)
    {
        var session = AtStep(stepId);

        var turn = session.Say("no " + right);

        Assert.True(turn.Negated);
        Assert.Equal(stepId, session.Lessons.Current!.Id);
        Assert.Contains("say it without “no”", session.Lessons.View!.Hint, StringComparison.Ordinal);
        Assert.Contains(ending[..8], session.Lessons.View!.Hint, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("c3-want", "quiere una manzana roja por favor", "quiero, I want")]
    [InlineData("c3-want", "queremos una manzana roja por favor", "quiero, I want")]
    [InlineData("c4-plan", "vas a buscar agua", "“voy a buscar”")]
    public void TheWrongPersonIsTheStepsPersonRetry(string stepId, string said, string hint)
    {
        var session = AtStep(stepId);

        var turn = session.Say(said);

        Assert.True(turn.Communicated, said);
        Assert.Equal(stepId, session.Lessons.Current!.Id);
        Assert.Contains(hint, session.Lessons.View!.Hint, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("c2-like", "me gustan la manzana", "conj.person", "gusta")]
    [InlineData("c3-big", "la manzana son grande", "conj.person", "es")]
    [InlineData("c2-like", "me gusta el manzana", "gender.agree", "la")]
    [InlineData("c3-big", "el manzana es grande", "gender.agree", "la")]
    [InlineData("c3-want", "quiero un manzana roja por favor", "gender.agree", "una")]
    [InlineData("c3-want", "quiero una manzana rojo por favor", "gender.agree", "roja")]
    public void AWordThatDoesNotAgreeIsTheCoresSlipAndTheStepGoesOn(string stepId, string said, string tag, string expected)
    {
        var session = AtStep(stepId);

        var turn = session.Say(said);

        Assert.True(turn.Communicated, said);
        Assert.Equal(expected, Assert.Single(turn.Errors, e => e.Tag == tag).Expected);
        Assert.NotEqual(stepId, session.Lessons.Current!.Id); // a slip: the step goes on
    }

    [Fact]
    public void ThePresentAtThePlanIsAMissWithATenseRetryAndVoyABuscoIsTheCoresSlip()
    {
        var miss = AtStep("c4-plan");
        AssertMiss(miss, "busco agua", "c4-plan", "wrong tense", "Say: Voy a buscar agua");
        _ = miss.Say("Voy a buscar agua");
        Assert.Equal("c5-river", miss.Lessons.Current!.Id);

        var slip = AtStep("c4-plan");
        var turn = slip.Say("voy a busco agua");
        Assert.True(turn.Communicated);
        Assert.Contains(turn.Errors, static e => e.Tag == "conj.tense");
        Assert.Equal("c5-river", slip.Lessons.Current!.Id);
    }

    // ---- Build steps show the English cue and none of the Spanish answer until help

    [Theory]
    [InlineData("c1-name", "Me llamo Sofía.")]
    [InlineData("c1-how", "Bien, gracias.")]
    [InlineData("c3-big", "La manzana es grande.")]
    [InlineData("c4-plan", "Voy a buscar agua.")]
    public void ABuildStepShowsOnlyTheEnglishCueUntilHelp(string stepId, string spanish)
    {
        var session = AtStep(stepId, met: stepId == "c1-how", player: "Sofía");

        var view = session.Lessons.View!;

        var step = session.Lessons.Current!;
        Assert.True(step.Build);
        Assert.False(string.IsNullOrWhiteSpace(view.English));
        Assert.DoesNotContain(spanish.TrimEnd('.'), view.English, StringComparison.OrdinalIgnoreCase); // no Spanish answer in the cue
        Assert.Null(view.Hint);
        Assert.Equal(step.Line!.Text, view.Spanish); // the NPC's line is all the Spanish an answer step shows
        Assert.True(session.Lessons.Help());
        Assert.Contains(spanish, session.Lessons.View!.Hint, StringComparison.Ordinal);
    }

    [Fact]
    public void TheFirstTimeTheFormsAreMetTheirSpanishIsShownAtTheLikingAndTheRequestSteps()
    {
        Assert.Contains("“Me gusta la manzana”", AtStep("c2-like").Lessons.View!.English, StringComparison.Ordinal);
        Assert.Contains("“Me gusta mucho”", AtStep("c2-much").Lessons.View!.English, StringComparison.Ordinal);
        Assert.True(AtStep("c3-big").Lessons.Current!.Build); // «grandes» was heard at c2-look: the learner builds the sentence
        Assert.Contains("“Quiero una manzana roja, por favor”", AtStep("c3-want").Lessons.View!.English, StringComparison.Ordinal);
        Assert.False(AtStep("c3-want").Lessons.Current!.Build);
    }

    // ---- The apples are no purchase in the class, with coins or without (the lesson prompt raises no sale)

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(3)]
    public void TheRequestForAnAppleIsTheStepsAnswerAndLeonSellsNothingAndSaysNoRefusalForIt(int coins)
    {
        var session = AtStep("c3-want", coins: coins);
        var events = session.Events.Count;

        var turn = session.Say("Quiero una manzana roja, por favor");

        Assert.Equal("request_item", turn.Intent);
        Assert.True(turn.LessonHandled);
        Assert.Equal("c3-price", session.Lessons.Current!.Id);
        Assert.DoesNotContain(turn.GuideLines, static l => l.Contains("Necesitas más monedas", StringComparison.Ordinal));
        Assert.DoesNotContain(session.Events.Skip(events).OfType<WorldEvent>(), static e => e.Name is WorldEvents.ItemTaken or WorldEvents.ItemGiven);
        Assert.Equal((coins, 0), (session.Simulation.Inventory.Count(ItemId.Coin), session.Simulation.Inventory.Count(TestItems.Apple)));
    }

    // ---- The order the class gives (water-for-plants, lessonStep c4-plan), and the cases the free talk allows before the class

    [Fact]
    public void TheClassGivesTheOrderAtItsPlanStepAndTheAnswerIsTheStepsNotTheOffers()
    {
        var session = AtStep("c4-plan");
        Assert.True(session.HasOrder("water-for-plants")); // told at the step: it is given when León names the job
        Assert.Contains(session.Events.OfType<WorldEvent>(), static e => e.Name == WorldEvents.OrderAccepted && e.Detail == "water-for-plants, lesson");
        Assert.Null(session.OrderOffered); // the class owns the talk: no yes-or-no offer stands beside the step

        var turn = session.Say("Voy a buscar agua");

        Assert.Equal("state_action", turn.Intent);
        Assert.Equal("c5-river", session.Lessons.Current!.Id);
        Assert.Single(session.GivenOrders, "water-for-plants");
    }

    [Fact]
    public void AnOrderPutOffWithANoAtTheFieldIsGivenByTheClassAtItsPlanStep()
    {
        var session = TestGame.NewSessionWithShippedLessons();
        session.Day = 7;
        session.Sitting = 7;
        Stage.TeleportToNpc(session, "farmer");
        Assert.Equal([LeonOffers], session.OpenTalk("farmer").Lines);
        _ = session.Say("No.");
        session.EndTalk();
        Assert.False(session.HasOrder("water-for-plants"));
        Assert.Contains("water-for-plants", session.OrdersDeclinedToday);

        // The class opens the same day (the learner met León: his opening is «¿Qué tal?»), and its plan step gives the order.
        Stage.CountBookBefore(session, LessonId);
        _ = session.OpenTalkForClass("farmer");
        Assert.Equal(LessonId, session.Lessons.Active?.Id);
        Assert.Equal("c1-how", session.Lessons.Current!.Id);
        while (session.Lessons.Current is { } step && step.Id != "c4-plan")
        {
            _ = Walk(session, step);
        }

        Assert.True(session.HasOrder("water-for-plants"));
        _ = session.Say("Voy a buscar agua");
        Assert.Contains(("c4-plan", StepOutcome.Done), Outcomes(session));
    }

    [Fact]
    public void AnOrderTakenBeforeTheClassIsNotAskedForAgainTheStepIsSkippedAndNothingIsGivenTwice()
    {
        var session = TestGame.NewSessionWithShippedLessons();
        session.Day = 7;
        session.Sitting = 7;
        Stage.TeleportToNpc(session, "farmer");
        Assert.Equal([LeonOffers], session.OpenTalk("farmer").Lines);
        _ = session.AcceptOrder();
        session.EndTalk();
        Assert.True(session.HasOrder("water-for-plants"));
        Assert.Single(session.Events.OfType<WorldEvent>(), static e => e.Name == WorldEvents.OrderAccepted && e.Detail == "water-for-plants, offer");

        Stage.CountBookBefore(session, LessonId);
        _ = session.OpenTalkForClass("farmer");
        var asked = new List<string>();
        while (session.Lessons.Current is { } step && step.Id != "c5-river")
        {
            asked.Add(step.Id);
            Assert.NotEqual("c4-plan", step.Id); // León does not ask for what he was already promised
            _ = Walk(session, step);
        }

        Assert.Equal("c5-river", session.Lessons.Current!.Id);
        Assert.Contains("c3-want", asked); // asking for an apple is still the class's: the step before the order
        Assert.Contains(("c4-plan", StepOutcome.Skipped), Outcomes(session));
        Assert.Single(session.Events.OfType<WorldEvent>(), static e => e.Name == WorldEvents.OrderAccepted); // not given a second time
        Assert.Single(session.GivenOrders, "water-for-plants");
    }

    [Fact]
    public void AnOrderAlreadyDeliveredBeforeTheClassIsNotAskedForAgainEitherAndItsRiverAndDeliveryStepsEndByThemselves()
    {
        var session = TestGame.NewSessionWithShippedLessons();
        session.Day = 7;
        session.Sitting = 7;
        Stage.TeleportToNpc(session, "farmer");
        _ = session.OpenTalk("farmer");
        _ = session.AcceptOrder();
        session.EndTalk();
        _ = session.Simulation.GrantItems(ItemId.WaterBottle, 1);
        _ = session.OpenTalk("farmer"); // the water is handed over in Spanish (D-game-27)
        _ = session.HandOverGoods();
        session.EndTalk();
        Assert.True(session.Objectives.Single(static o => o.Id == "water-for-plants").Complete);
        Assert.Equal(3, session.Simulation.Inventory.Count(TestItems.Apple));

        Stage.CountBookBefore(session, LessonId);
        _ = session.OpenTalkForClass("farmer");
        while (session.Lessons.Current is { } step && step.Id != "c6-review")
        {
            Assert.NotEqual("c4-plan", step.Id);
            _ = Walk(session, step);
        }

        Assert.Contains(("c4-plan", StepOutcome.Skipped), Outcomes(session));
        Assert.Contains(session.Events.OfType<LessonEvent>(), static e => e.StepId == "c5-back" && e.Detail == "delivered before");
        while (session.Lessons.StatusOf(LessonId) == LessonStatus.InProgress)
        {
            _ = Walk(session, session.Lessons.Current!);
        }

        Assert.True(session.Lessons.IsDone(LessonId));
        Assert.Equal(3, session.Simulation.Inventory.Count(TestItems.Apple)); // three apples, not six
    }

    [Fact]
    public void ALessonPausedAtThePlanStepAndTakenUpAgainAsksThePlanStepAgain()
    {
        // Esc at the plan step pauses the class; the order was given when the step began, but the step is the learner's still: only a step reached from the one before is skipped.
        var session = AtStep("c4-plan");
        Assert.True(session.HasOrder("water-for-plants"));
        session.EndTalk();
        Stage.TeleportToNpc(session, "farmer");

        _ = session.OpenTalkForClass("farmer");

        Assert.Equal("c4-plan", session.Lessons.Current!.Id);
        Assert.DoesNotContain(("c4-plan", StepOutcome.Skipped), Outcomes(session));
    }

    [Fact]
    public void ALearnerWhoArrivesWithTheWaterHasThemTakenAtTheDeliveryStepAndGetsThreeApplesOnce()
    {
        // The bottle filled at the river in session 1 is still full, so most learners walk up to León with the water. His class is offered first, so the first talk takes nothing: the class gives the
        // order at c4-plan (issue #54, lessonStep), and the water is handed over at the step that waits for it.
        var session = SessionSevenAtFarmer(water: 1);
        Assert.False(session.HasOrder("water-for-plants"));
        Assert.Equal((1, 0), (session.Simulation.Inventory.Count(ItemId.WaterBottle), session.Simulation.Inventory.Count(TestItems.Apple)));

        while (session.Lessons.Current is { Id: not "c6-review" } step)
        {
            _ = Walk(session, step);
        }

        Assert.True(session.HasOrder("water-for-plants"));
        Assert.True(session.Objectives.Single(static o => o.Id == "water-for-plants").Complete);
        Assert.Equal((0, 3), (session.Simulation.Inventory.Count(ItemId.WaterBottle), session.Simulation.Inventory.Count(TestItems.Apple)));
    }

    [Fact]
    public void ThanksForTheWaterIsSaidOnceAndTheThreeApplesGivenOnceInTheClass()
    {
        // Z11b: the delivery's own reply («¡Gracias! Toma tres manzanas.») is the only thanks; no lesson step says it again (the step c5-thanks went).
        var session = TestGame.NewSessionWithShippedLessons();
        const string Thanks = "¡Gracias! Toma tres manzanas.";
        Assert.DoesNotContain(session.Lessons.Book.Find(LessonId)!.Steps, static s => s.Line?.Text == Thanks);
        Assert.DoesNotContain(session.Lessons.Book.Find(LessonId)!.Steps, static s => s.Translation == Thanks);

        var played = SessionSevenAtFarmer(water: 1);
        while (played.Lessons.StatusOf(LessonId) == LessonStatus.InProgress)
        {
            _ = Walk(played, played.Lessons.Current!);
        }

        Assert.Equal(3, played.Simulation.Inventory.Count(TestItems.Apple)); // three apples, once
        Assert.Equal(1, played.Events.OfType<WorldEvent>().Count(static e => e.Name == WorldEvents.OrderDelivered && e.Npc == "farmer"));
    }

    [Fact]
    public void TheLessonsPageWaitsForLeonOnlyUntilTheFirstTalkAndTheClassOpensOnThatTalk()
    {
        // Z11b: the Lessons page's «meet León first» is the wait for the first talk; the class opens on that talk (the step `meeting: first` asks the name), so the note is true.
        var session = TestGame.NewSessionWithShippedLessons();
        session.Lessons.CountAsCompleted("personas", 6);
        session.Day = 7;
        session.Sitting = 7;
        Assert.Equal(LessonWaitKind.Meet, session.Lessons.WaitOf(LessonId)!.Kind);

        Stage.TeleportToNpc(session, "farmer");
        _ = session.OpenTalkForClass("farmer");
        Assert.Equal(LessonId, session.Lessons.Active?.Id);
        Assert.Equal("c1-name", session.Lessons.Current!.Id);
    }

    // ---- León outside the class: his sale, his price and his order

    [Fact]
    public void LeonSellsAnAppleForACoinAndWithTooFewCoinsSellsNothingAndSaysSo()
    {
        var session = TestGame.NewSessionWithShippedLessons().TakeOrders(); // session 1: ¿Cómo es? is not unlocked, so he talks as himself (his order taken, issue #54)
        Stage.TeleportToNpc(session, "farmer");
        Assert.Equal(["¡Hola!"], session.OpenTalkForClass("farmer").Lines);
        Assert.Equal(["Una manzana cuesta una moneda."], session.Say("¿Cuánto cuesta?").GuideLines);

        _ = session.Simulation.GrantItems(ItemId.Coin, 2);
        var short1 = session.Say("Quiero tres manzanas rojas"); // three apples are three coins
        Assert.Equal(("request_item", "3"), (short1.Intent, short1.Slots["qty"]));
        Assert.Empty(short1.Errors);
        Assert.Equal(["Necesitas más monedas. Una manzana cuesta una moneda."], short1.GuideLines);
        Assert.Equal((2, 0), (session.Simulation.Inventory.Count(ItemId.Coin), session.Simulation.Inventory.Count(TestItems.Apple)));

        _ = session.Simulation.GrantItems(ItemId.Coin, 1);
        var bought = session.Say("Quiero una manzana roja, por favor"); // his own prompt is a purchase, as it always was
        Assert.Single(bought.GuideLines, static l => l.EndsWith("¡Gracias!", StringComparison.Ordinal));
        Assert.Equal((2, 1), (session.Simulation.Inventory.Count(ItemId.Coin), session.Simulation.Inventory.Count(TestItems.Apple)));

        var like = session.Say("Me gusta la manzana");
        Assert.Equal(("state_like", true), (like.Intent, like.Communicated));
        Assert.Empty(like.Errors);
        Assert.Equal("describe", session.Say("La manzana es grande").Intent);
    }

    [Fact]
    public void TheOrderTakesTheWaterFromSessionSevenAndGivesThreeApplesOnce()
    {
        var session = TestGame.NewSessionWithShippedLessons().TakeOrders("water-for-plants");
        session.Day = 7;
        session.Sitting = 7;
        _ = session.Simulation.GrantItems(ItemId.WaterBottle, 2);
        Stage.TeleportToNpc(session, "farmer");

        var opening = session.OpenTalk("farmer"); // León asks what the learner has, and the water is handed over in Spanish (D-game-27)
        Assert.Equal(["¡Hola! ¿Qué tienes para mí?"], opening.Lines);

        var turn = session.Say("Aquí tienes la botella."); // the bottle names the goods as well as the water

        Assert.Equal(["¡Gracias! Toma tres manzanas."], turn.FollowUp);
        Assert.Equal((1, 3), (session.Simulation.Inventory.Count(ItemId.WaterBottle), session.Simulation.Inventory.Count(TestItems.Apple)));
        Assert.Contains(session.Events.OfType<WorldEvent>(), static e => e.Name == WorldEvents.OrderDelivered && e.Npc == "farmer" && e.Detail == "water-for-plants");
        Assert.True(session.Objectives.Single(static o => o.Id == "water-for-plants").Complete);

        // Once is enough: the next talk is an ordinary one.
        session.EndTalk();
        Assert.False(session.OpenTalkForClass("farmer").Delivered);
        Assert.False(session.HandOverOpen);
        Assert.Equal(3, session.Simulation.Inventory.Count(TestItems.Apple));
    }

    [Fact]
    public void LeonSpeaksTheLessonsLinesWithHisOwnVoiceAndHisFreeTalkAsksForTheRedApple()
    {
        var data = TestGame.Data;
        foreach (var pool in new[] { "farmer_cant_pay", "guide.lesson.farmer.water", "guide.lesson.farmer.name_q", "guide.lesson.farmer.how", "guide.lesson.farmer.like", "guide.lesson.farmer.much", "guide.lesson.farmer.want" })
        {
            Assert.Equal("farmer", SpeechSpeakers.OfPool(pool, data.Npcs));
        }

        Assert.Contains("quiero-una-manzana-roja-por-favor", data.Npcs.FocusAt("farmer-open")); // his apples are at home at his open prompt (V12b)
    }
}
