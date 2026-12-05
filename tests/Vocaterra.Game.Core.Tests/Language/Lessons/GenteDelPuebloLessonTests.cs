using Vocaterra.Game.Core.Content;
using Vocaterra.Game.Core.Event;
using Vocaterra.Game.Core.Items;
using Vocaterra.Game.Core.Language.Lessons;
using Vocaterra.Game.Core.Language.Speech;
using Vocaterra.Game.Core.Language.Words;
using Vocaterra.Game.Core.Npc;
using Vocaterra.Game.Core.Session;
using Vocaterra.Game.Core.Tests.TestSupport;
using Vocaterra.Nlp.Es;
using Xunit.Abstractions;

namespace Vocaterra.Game.Core.Tests.Language.Lessons;

/// <summary>
/// Lesson 7, «Gente del pueblo» (Z10, D-game-38): the villager meets the learner (the name, who Domingo is, what he wants: the third person next to the learner's own «quiero»), then Domingo at
/// the smithy (the first name the learner asks, the axe asked for, the order told and given inside the class, the wood, the delivery, goodbye), through the real core, step by step: the seventeen
/// steps, what each said step credits (with a player name that is not the default), the person and negation checks, the order cases (fresh, already taken, already delivered, put off, paused), the
/// coins either way, the shop held at the step that asks for the axe, and the smith and the farmer outside the lesson.
/// </summary>
[Trait(TestSpeed.Trait, TestSpeed.Slow)]
public sealed class GenteDelPuebloLessonTests(ITestOutputHelper output)
{
    private const string LessonId = "gente-del-pueblo";

    private static readonly string[] StepIds =
    [
        "g1-name", "g1-today", "g2-smith", "g2-who", "g3-wants", "g3-what", "g4-walk", "g4-name", "g4-nice", "g5-want", "g5-order", "g5-plan", "g5-wood", "g5-back", "g6-thanks", "g6-bye", "g6-recap",
    ];

    private static LessonBook Book => TestGame.NewSessionWithShippedLessons().Lessons.Book;

    // Números y pan done in session 4 (Gente del pueblo comes after it), then session 5 at the villager: his lesson starts by itself. A learner who followed lessons 5 and 6 has two coins (two
    // from fruit-for-mar, four from oven-wood, four spent on two loaves) or none if the fruit was never delivered; the run of the earlier lessons in these tests brings no fruit to the fisher, so
    // the two coins are granted. With goods, the learner also carries the order's wood.
    private static VoxelSession SessionFiveAtVillager(int coins = 2, int wood = 0, string player = "Mateo")
    {
        var session = NumerosYPanLessonTests.AtStep("(after the last step)", player: player, day: 5); // no step has this id: Números y pan runs to its end
        Assert.Equal(LessonStatus.Completed, session.Lessons.StatusOf("numeros-y-pan"));
        session.EndTalk();
        session.Day = 6;
        session.Sitting = 6;
        Assert.Equal(0, session.Simulation.Inventory.Count(ItemId.Coin)); // the four coins of the oven went on two loaves
        if (coins > 0)
        {
            Assert.Equal(0, session.Simulation.GrantItems(ItemId.Coin, coins));
        }

        if (wood > 0)
        {
            Assert.Equal(0, session.Simulation.GrantItems(ItemId.Wood, wood));
        }

        Stage.TeleportToNpc(session, "villager");
        _ = session.OpenTalkForClass("villager");
        return session;
    }

    // The lesson as a learner who gets everything right does it, up to the step with this id.
    internal static VoxelSession AtStep(string stepId, int coins = 2, string player = "Mateo")
    {
        var session = SessionFiveAtVillager(coins, player: player);
        while (session.Lessons.Current is { } step && step.Id != stepId)
        {
            _ = Walk(session, step);
        }

        return session;
    }

    // One step: the wood is what the forest's edge gives (the step waits for the first piece, the order for both); a talk the step waits for (a walk, or the delivery, which happens as the talk
    // opens) is opened at that NPC; every other step is the driver's.
    private static LessonDriver.Done? Walk(VoxelSession session, LessonStep step)
    {
        if (step.Id == "g5-wood")
        {
            Assert.Equal(0, session.Simulation.GrantItems(ItemId.Wood, 2));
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
    public void GenteDelPuebloIsTheVillagersLessonOfSessionFiveAfterNumerosYPanAndThenTheSmithsAndTheLearnerSpeaksInElevenOfItsSeventeenSteps()
    {
        var lesson = Book.Find(LessonId)!;

        Assert.Equal(StepIds, lesson.Steps.Select(static s => s.Id));
        Assert.Equal(("villager", 5, false, "numeros-y-pan", LessonLevels.A1), (lesson.Npc, lesson.Session, lesson.AutoStart, lesson.After, lesson.Level));
        Assert.StartsWith("Session 5", lesson.Objective, StringComparison.Ordinal);
        Assert.Contains("square", lesson.Objective, StringComparison.Ordinal); // the objective line names where to go: the villager in the square, who shows the smith
        Assert.Contains("Gente del pueblo", lesson.Objective, StringComparison.Ordinal);
        Assert.Contains("smith", Book.Find("numeros-y-pan")!.Steps[^1].English, StringComparison.Ordinal); // and Números y pan's recap names the smithy as what comes next
        Assert.Equal(["villager", "smith"], lesson.Steps.Select(lesson.NpcOf).Distinct()); // the villager, then Domingo: no walk to the farmer
        Assert.Equal(LessonStepType.Recap, lesson.Steps[^1].Type);
        Assert.Equal(11, lesson.Steps.Count(static s => s.Type is LessonStepType.Repeat or LessonStepType.Answer or LessonStepType.Review));
        Assert.Equal(["g1-name", "g3-what", "g4-nice", "g5-plan"], lesson.Steps.Where(static s => s.Build).Select(static s => s.Id));
        Assert.Equal(["g5-want"], lesson.Steps.Where(static s => s.HoldShop).Select(static s => s.Id)); // the one step whose line is a request for goods that is not a purchase
        Assert.Equal(
            ["me-llamo-player", "es-el-herrero", "domingo-quiere-madera", "como-te-llamas", "mucho-gusto-said", "quiero-el-hacha-por-favor", "si-por-favor", "voy-a-buscar-madera", "gracias", "adios"],
            lesson.TaughtPhrases);
        Assert.Equal(
            [["necesito-pan", "voy-a-comprar-pan"]],
            lesson.Steps.Where(static s => s.Type == LessonStepType.Review).Select(static s => s.Candidates!.Select(static c => c.Phrase).ToArray()));
        Assert.DoesNotContain(lesson.Steps, static s => s.Type == LessonStepType.Listen); // what Domingo says is heard in the answer steps' lines
        Assert.Equal(["g2-smith", "g3-wants"], lesson.Steps.Where(static s => s.Type == LessonStepType.Model).Select(static s => s.Id));
        foreach (var step in lesson.Steps)
        {
            if (step.Line is { } line)
            {
                Assert.Equal(lesson.NpcOf(step), line.Speaker); // the speaker of each line its NPC (V01's rule): the villager's and Domingo's own voices
            }

            foreach (var candidate in step.Candidates ?? [])
            {
                Assert.Equal(lesson.NpcOf(step), candidate.Line.Speaker);
            }
        }

        // The heard rows are the lines of its steps: Domingo's name (the learner asks it) and the price of the axe (the order's step); his thanks at the delivery is a line of no step.
        var sheet = TestGame.Data.Phrases;
        foreach (var id in new[] { "me-llamo-domingo", "necesito-dos-bloques" })
        {
            var row = sheet.Find(id)!;
            Assert.Equal("hears", row.Says);
            Assert.Contains(lesson.Steps, s => s.Line is { } line && row.AudioLineIds.Contains(line.LineId, StringComparer.Ordinal));
        }

        // The do steps: the walk to the smith, the wood (the arrow on the nearest tree), the order delivered.
        var walks = lesson.Steps.Where(static s => s.Type == LessonStepType.Do).ToList();
        Assert.Equal(
            [
                ("npc.smith", null, WorldEvents.TalkOpened, "smith", null),
                (null, "árbol", WorldEvents.ItemPickedUp, null, "madera"),
                (null, null, WorldEvents.OrderDelivered, "smith", "axe-handle"),
            ],
            walks.Select(static s => (s.PointPlace, s.Point, s.Event!, s.At, s.Detail)));
        Assert.All(walks, static s => Assert.False(string.IsNullOrWhiteSpace(s.Hud), s.Id));

        // The verbs it declares: te llamas (the first name the learner asks) and quiere (the third person of querer, next to quiero of lessons 1, 4 and 6).
        var morphology = TestGame.Bundle.SpanishMorphology();
        Assert.Equal(["llamas", "quiere"], lesson.TaughtVerbs.Select(v => v.Text(morphology, TestGame.Data.Words.NearFuture)));
    }

    [Fact]
    public void TheVillagerAndDomingoAskAndSayEachLineOfTheLessonAndNoLineSaysWhatTheNextAnswerRepeats()
    {
        var lesson = Book.Find(LessonId)!;
        var expected = new Dictionary<string, string>
        {
            ["g1-name"] = "¡Hola! ¿Cómo te llamas?",
            ["g2-who"] = "¿Quién es Domingo?",
            ["g3-what"] = "¿Qué quiere Domingo?",
            ["g4-name"] = "¡Hola! Esta es mi herrería.",
            ["g4-nice"] = "Me llamo Domingo.",
            ["g5-want"] = "¿Qué quieres?",
            ["g5-order"] = "¡Muy bien! Necesito dos bloques de madera y dos monedas. ¿Está bien?",
            ["g5-plan"] = "¡Muy bien! ¿Qué vas a hacer ahora?",
            ["g6-bye"] = "¡Adiós! Hasta luego.",
        };

        Assert.Equal(expected, lesson.Steps.Where(static s => s.Type == LessonStepType.Answer).ToDictionary(static s => s.Id, static s => s.Line!.Text));
        Assert.Equal("Mira, allí está Domingo, en la herrería.", lesson.Steps.Single(static s => s.Id == "g2-smith").Line!.Text);
        Assert.Equal("Domingo hace hachas. Necesita madera.", lesson.Steps.Single(static s => s.Id == "g3-wants").Line!.Text);
        Assert.Equal(["¿Qué necesitas ahora?", "¿Y qué vas a hacer hoy?"], lesson.Steps[1].Candidates!.Select(static c => c.Line.Text));

        // The owner's no-echo rule (Z04b): what the villager says before a question is not the answer to it, and no said line is contained in the next.
        Assert.DoesNotContain("herrero", lesson.Steps.Single(static s => s.Id == "g2-smith").Line!.Text, StringComparison.Ordinal); // «Es el herrero» is the learner's to find
        Assert.DoesNotContain("quiere", lesson.Steps.Single(static s => s.Id == "g3-wants").Line!.Text, StringComparison.Ordinal); // the heard verb is necesita; quiere is said
        var session = TestGame.NewSessionWithShippedLessons();
        var said = lesson.Steps.Where(static s => s.Phrase is not null && s.Type != LessonStepType.Review).Select(s => (s.Id, Spanish: session.Phrases.Find(s.Phrase!)!.Spanish)).ToList();
        for (var i = 1; i < said.Count; i++)
        {
            Assert.DoesNotContain(Strip(said[i - 1].Spanish), Strip(said[i].Spanish), StringComparison.Ordinal);
        }
    }

    private static string Strip(string text) => new([.. text.ToLowerInvariant().Where(char.IsLetter)]);

    [Fact]
    public void ItsSaidStepsDeclareThePersonAndThePlanTenseAndNoSaidPhraseOrVariantReadsAsAnImperative()
    {
        var lesson = Book.Find(LessonId)!;
        var expected = new Dictionary<string, (string? Person, string? Tense)>
        {
            ["me-llamo-player"] = ("1sg", null),
            ["es-el-herrero"] = ("3sg", null),
            ["domingo-quiere-madera"] = ("3sg", null),
            ["como-te-llamas"] = ("2sg", null),
            ["mucho-gusto-said"] = (null, null),
            ["quiero-el-hacha-por-favor"] = ("1sg", null),
            ["si-por-favor"] = (null, null),
            ["voy-a-buscar-madera"] = ("1sg", "ir-a"),
            ["gracias"] = (null, null),
            ["adios"] = (null, null),
        };

        foreach (var step in lesson.Steps.Where(static s => s.Type is LessonStepType.Answer or LessonStepType.Repeat))
        {
            Assert.Equal(expected[step.Phrase!], (step.Person, step.Tense));
            Assert.Equal(step.Person is not null, !string.IsNullOrWhiteSpace(step.PersonRetry));
            Assert.Equal(step.Tense == TaughtVerbForm.NearFuture, step.PresentNote is not null);
        }

        // Z07c's finding: «trabaja en la herrería» read as an imperative of tú. None of this lesson's rows or variants has a verb in a form that could (the old g6-works went with its row), and the
        // verbs it says about someone are quiere and necesita.
        foreach (var id in lesson.TaughtPhrases)
        {
            var row = TestGame.Data.Phrases.Find(id)!;
            foreach (var text in new[] { row.Spanish }.Concat(row.Variants))
            {
                Assert.DoesNotContain("trabaja", text, StringComparison.OrdinalIgnoreCase);
                Assert.DoesNotContain("busca ", text + " ", StringComparison.OrdinalIgnoreCase);
            }
        }

        Assert.Null(TestGame.Data.Phrases.Find("trabaja-en-la-herreria"));
        Assert.Null(TestGame.Data.Phrases.Find("hizo-un-hacha")); // the past retelling moves to lesson 11 (Z13)
    }

    [Fact]
    public void TheLessonIsNotOfferedBeforeNumerosYPanIsDoneNorBeforeSessionFive()
    {
        var early = TestGame.NewSessionWithShippedLessons();
        early.Day = 4;
        early.Sitting = 4;
        Assert.NotEqual(LessonId, early.Lessons.OfferFor("villager")?.LessonId);

        var skipped = TestGame.NewSessionWithShippedLessons();
        skipped.Day = 5; // session 5 reached without session 4's lesson: Gente del pueblo waits for it (after)
        skipped.Sitting = 5;
        Assert.NotEqual(LessonId, skipped.Lessons.OfferFor("villager")?.LessonId);
        Assert.Equal(LessonStatus.NotStarted, skipped.Lessons.StatusOf(LessonId));

        var session = SessionFiveAtVillager();
        Assert.Equal(LessonId, session.Lessons.Active!.Id);
        Assert.True(session.Lessons.Engaged);
    }

    [Theory]
    [InlineData("Mateo", 2)]
    [InlineData("Sofía", 0)]
    public void ThePlayerWalksTheWholeClassWithTypedAnswersAndEveryStepEndsDone(string player, int coins)
    {
        // The coins the learner brings are two (the fruit order's pay) or none; the class is true either way: Domingo names the price, the order is given, and with no coins the delivery waits
        // (below), so this walk gives the missing two at the delivery, as the fruit order's pay would.
        var session = SessionFiveAtVillager(coins, player: player);
        Assert.Equal(("g1-name", "¡Hola! ¿Cómo te llamas?"), (session.Lessons.Current!.Id, session.Lessons.Current.Line!.Text));
        Assert.Equal(coins, session.Simulation.Inventory.Count(ItemId.Coin));

        var done = new List<LessonDriver.Done>();
        while (session.Lessons.StatusOf(LessonId) == LessonStatus.InProgress)
        {
            var step = session.Lessons.Current!;
            if (step.Id == "g4-walk")
            {
                Assert.Equal(("npc.smith", "herrero"), (session.Pointer!.Point, session.Pointer.Place)); // the walk to the smith names him in Spanish
            }

            if (step.Id == "g5-wood")
            {
                Assert.Equal("árbol", session.Pointer!.Place); // the arrow on the nearest tree, at the forest's edge
                Assert.Equal("Collect wood (madera) at the forest's edge", session.Lessons.HudLine);
            }

            if (step.Id == "g5-back" && coins == 0)
            {
                Assert.Equal(0, session.Simulation.GrantItems(ItemId.Coin, 2)); // the fruit order's pay
            }

            if (Walk(session, step) is { } d)
            {
                done.Add(d);
            }

            if (step.Id == "g5-plan")
            {
                Assert.Equal((coins, 0, 0), (session.Simulation.Inventory.Count(ItemId.Coin), session.Simulation.Inventory.Count(ItemId.Wood), session.Simulation.Inventory.Count(TestItems.Axe)));
            }

            if (step.Id == "g5-back")
            {
                // The goods went and the axe came, the moment the talk opened.
                Assert.Equal((0, 0, 1), (session.Simulation.Inventory.Count(ItemId.Coin), session.Simulation.Inventory.Count(ItemId.Wood), session.Simulation.Inventory.Count(TestItems.Axe)));
            }
        }

        foreach (var d in done)
        {
            output.WriteLine($"{d.Id,-12} {d.Type,-8} {d.Sent,-32} {d.Turn?.Intent,-16} {d.Outcome}");
        }

        Assert.Equal(LessonStatus.Completed, session.Lessons.StatusOf(LessonId));
        Assert.Equal(6, session.Lessons.Record.Single(static r => r.LessonId == LessonId).CompletedSession);
        Assert.All(done, static d => Assert.Equal(StepOutcome.Done, d.Outcome));

        var turns = done.Where(static d => d.Turn is not null && d.Type != "review").ToList();
        Assert.Equal(
            [$"Me llamo {player}", "Es el herrero", "Domingo quiere madera", "¿Cómo te llamas?", "Mucho gusto", "Quiero el hacha, por favor", "Sí, por favor", "Voy a buscar madera", "Gracias", "Adiós"],
            turns.Select(static d => d.Sent));
        Assert.Equal(
            ["ask_name", "name_object", "state_want", "ask_name", "greet", "state_want", "confirm", "state_action", "thank", "farewell"],
            turns.Select(static d => d.Turn!.Intent));
        Assert.All(turns, static d =>
        {
            Assert.True(d.Turn!.Communicated, d.Id);
            Assert.Empty(d.Turn.Errors);
            Assert.True(d.Turn.LessonHandled, d.Id);
        });
        Assert.Equal(["villager", "villager", "villager", "smith", "smith", "smith", "smith", "smith", "smith", "smith"], turns.Select(static d => d.Turn!.Npc));
        Assert.Equal(player.ToLowerInvariant(), turns[0].Turn!.Slots["name"].ToLowerInvariant()); // the name the learner typed is the name the villager heard

        // The order and the axe in the log, and no sale ever raised for the learner's request of the axe.
        var world = session.Events.OfType<WorldEvent>().ToList();
        Assert.Contains(world, static e => e.Name == WorldEvents.OrderAccepted && e.Npc == "smith" && e.Detail == "axe-handle, lesson");
        Assert.Contains(world, static e => e.Name == WorldEvents.OrderDelivered && e.Npc == "smith" && e.Detail == "axe-handle");
        Assert.Contains(world, static e => e.Name == WorldEvents.ItemTaken && e.Npc == "smith" && e.Detail == "madera, order");
        Assert.Contains(world, static e => e.Name == WorldEvents.ItemTaken && e.Npc == "smith" && e.Detail == "moneda, order");
        Assert.Contains(world, static e => e.Name == WorldEvents.ItemGiven && e.Npc == "smith" && e.Detail == "hacha, order");
        Assert.DoesNotContain(world, static e => e.Npc == "smith" && e.Detail is { } d && d.EndsWith("request", StringComparison.Ordinal));
        Assert.True(session.Objectives.Single(static o => o.Id == "axe-handle").Complete);
    }

    // ---- What each said step credits (with a player name that is not the default), and what it does not.

    [Theory]
    [InlineData("g1-name", "me llamo Sofía", "hola", "g1-today")]
    [InlineData("g1-name", "soy Sofía", "adiós", "g1-today")]
    [InlineData("g2-who", "es el herrero", "hola", "g3-wants")]
    [InlineData("g2-who", "domingo es el herrero", "gracias", "g3-wants")]
    [InlineData("g2-who", "él es el herrero", "adiós", "g3-wants")]
    [InlineData("g3-what", "domingo quiere madera", "hola", "g4-walk")]
    [InlineData("g3-what", "él quiere madera", "gracias", "g4-walk")]
    [InlineData("g4-name", "¿cómo te llamas?", "hola", "g4-nice")]
    [InlineData("g4-name", "¿cómo te llamas tú?", "gracias", "g4-nice")]
    [InlineData("g4-nice", "mucho gusto", "adiós", "g5-want")]
    [InlineData("g5-want", "quiero el hacha por favor", "hola", "g5-order")]
    [InlineData("g5-want", "quiero el hacha", "adiós", "g5-order")]
    [InlineData("g5-want", "quiero un hacha por favor", "gracias", "g5-order")]
    [InlineData("g5-order", "sí por favor", "hola", "g5-plan")]
    [InlineData("g5-order", "claro", "adiós", "g5-plan")]
    [InlineData("g5-plan", "voy a buscar madera", "hola", "g5-wood")]
    [InlineData("g5-plan", "yo voy a buscar madera", "gracias", "g5-wood")]
    [InlineData("g6-thanks", "gracias", "hola", "g6-bye")]
    [InlineData("g6-thanks", "muchas gracias", "adiós", "g6-bye")]
    [InlineData("g6-bye", "adiós", "hola", "g6-recap")]
    [InlineData("g6-bye", "hasta luego", "gracias", "g6-recap")]
    public void EachSaidStepCreditsItsPhraseAndMissesAnotherIntent(string stepId, string right, string wrong, string next)
    {
        var session = AtStep(stepId, player: "Sofía");
        _ = session.Say(wrong);
        Assert.Equal(stepId, session.Lessons.Current!.Id); // not credited

        _ = session.Say(right);

        Assert.Equal(next, session.Lessons.Current!.Id);
        Assert.True(Outcomes(session).Contains((stepId, StepOutcome.Done)), string.Join(", ", Outcomes(session)));
    }

    [Fact]
    public void TheVillagerAsksTheLearnersNameInTheDefaultAndInAnotherName()
    {
        foreach (var player in new[] { "Mateo", "Sofía" })
        {
            var session = SessionFiveAtVillager(player: player);
            var turn = session.Say($"Me llamo {player}");

            Assert.Equal("ask_name", turn.Intent);
            Assert.Equal(player.ToLowerInvariant(), turn.Slots["name"].ToLowerInvariant());
            Assert.Equal("g1-today", session.Lessons.Current!.Id);
        }
    }

    // ---- The person, the negation and the build steps.

    [Theory]
    [InlineData("g1-name", "me llamas Sofía", "Say it about yourself")]
    [InlineData("g2-who", "soy el herrero", "“es”")]
    [InlineData("g3-what", "quiero madera", "quiere (he wants)")]
    [InlineData("g3-what", "domingo quieres madera", "quiere (he wants)")]
    [InlineData("g3-what", "quiere madera", "quiere (he wants)")]
    [InlineData("g4-name", "¿cómo se llama usted?", "“¿Cómo te llamas?”")]
    [InlineData("g5-want", "quiere el hacha por favor", "quiero means I want")]
    [InlineData("g5-want", "quieres el hacha por favor", "quiero means I want")]
    [InlineData("g5-plan", "vas a buscar madera", "“voy a buscar”")]
    public void TheWrongPersonIsTheStepsPersonRetry(string stepId, string said, string hint)
    {
        var session = AtStep(stepId, player: "Sofía");

        var turn = session.Say(said);

        Assert.True(turn.Communicated, said);
        Assert.Equal(stepId, session.Lessons.Current!.Id);
        Assert.Contains(hint, session.Lessons.View!.Hint, StringComparison.Ordinal);
    }

    [Fact]
    public void TheThirdPersonAndTheFirstAreToldApartBothWays()
    {
        // «Quiero madera» about Domingo is the first person: a miss with the retry that names quiere. «Domingo quiere madera» at the asking-for-the-axe step is the third person: a miss that names quiero.
        var third = AtStep("g3-what");
        AssertMiss(third, "quiero madera", "g3-what", "wrong person: said 1sg, expected 3sg", "quiere (he wants)");
        _ = third.Say("Domingo quiere madera");
        Assert.Equal("g4-walk", third.Lessons.Current!.Id);

        var first = AtStep("g5-want");
        AssertMiss(first, "Domingo quiere el hacha", "g5-want", "wrong person: said", "quiero means I want"); // «Domingo quiere...» reads as said to Domingo (2sg): a lone name before the verb may be the listener
        _ = first.Say("Quiero el hacha, por favor");
        Assert.Equal("g5-order", first.Lessons.Current!.Id);

        // «Yo quiere madera» the core flags itself (conj.person): a slip, and the step goes on with the third person it needed.
        var slip = AtStep("g3-what");
        var turn = slip.Say("yo quiere madera");
        Assert.True(turn.Communicated);
        Assert.Equal("quiero", Assert.Single(turn.Errors, static e => e.Tag == "conj.person").Expected);
    }

    [Theory]
    [InlineData("g3-what", "domingo no quiere madera", "Domingo does want wood")]
    [InlineData("g5-want", "no quiero el hacha", "You do want the axe")]
    public void ANoWhereTheStepExpectsTheWantIsAMissWithItsNegationRetry(string stepId, string said, string hint)
    {
        var session = AtStep(stepId);

        var turn = session.Say(said);

        Assert.True(turn.Negated);
        Assert.Equal(stepId, session.Lessons.Current!.Id);
        Assert.Contains(hint, session.Lessons.View!.Hint, StringComparison.Ordinal);
    }

    [Fact]
    public void AdroppedArticleAtTheWhoStepIsAHintAndNotADeadEnd()
    {
        // «Es herrero» reads unknown (the draft's risk): the step is not credited and asks again with its help; «es el herrero» goes on. The article is the lesson's: it says «es el herrero» in its text.
        var session = AtStep("g2-who");
        Assert.Contains("“Es el herrero”", session.Lessons.View!.English, StringComparison.Ordinal);

        var turn = session.Say("es herrero");

        Assert.Equal("unknown", turn.Intent);
        Assert.Equal("g2-who", session.Lessons.Current!.Id);
        Assert.True(session.Lessons.Help());
        Assert.Contains("Es el herrero", session.Lessons.View!.Hint, StringComparison.Ordinal);
        _ = session.Say("es el herrero");
        Assert.Equal("g3-wants", session.Lessons.Current!.Id);
    }

    [Theory]
    [InlineData("g1-name", "Me llamo {player}.")]
    [InlineData("g3-what", "Domingo quiere madera.")]
    [InlineData("g4-nice", "Mucho gusto.")]
    [InlineData("g5-plan", "Voy a buscar madera.")]
    public void ABuildStepShowsOnlyTheEnglishCueUntilHelp(string stepId, string spanish)
    {
        var session = AtStep(stepId, player: "Sofía");
        spanish = spanish.Replace("{player}", "Sofía", StringComparison.Ordinal);

        var view = session.Lessons.View!;

        var step = session.Lessons.Current!;
        Assert.False(string.IsNullOrWhiteSpace(view.English));
        Assert.Null(view.Hint);
        Assert.DoesNotContain(spanish.TrimEnd('.', '!', '?').TrimStart('¿', '¡'), view.English, StringComparison.OrdinalIgnoreCase); // Z10b: the English cue does not give the answer away
        Assert.Equal(step.Line!.Text, view.Spanish); // the NPC's line is all the Spanish an answer step shows; the answer is the learner's to build
        Assert.NotEqual(spanish, view.Spanish);
        Assert.False(session.Lessons.Focus!.Card);
        Assert.True(session.Lessons.Help());
        Assert.Contains(spanish, session.Lessons.View!.Hint, StringComparison.Ordinal);
    }

    [Fact]
    public void TheFirstTimeTheFormsAreMetTheirSpanishIsShownAtTheWhoAndOrderSteps()
    {
        Assert.Contains("“Es el herrero”", AtStep("g2-who").Lessons.View!.English, StringComparison.Ordinal);
        Assert.Contains("quiere", AtStep("g3-what").Lessons.View!.English, StringComparison.Ordinal);
        Assert.Contains("“Sí, por favor”", AtStep("g5-order").Lessons.View!.English, StringComparison.Ordinal);
        Assert.False(AtStep("g2-who").Lessons.Current!.Build); // es el herrero is new: the step shows it
        Assert.Contains("“¿Cómo te llamas?”", AtStep("g4-name").Lessons.View!.English, StringComparison.Ordinal); // Z10b: asked for the first time, so not a build step
        Assert.Contains("“Quiero el hacha, por favor”", AtStep("g5-want").Lessons.View!.English, StringComparison.Ordinal);
        Assert.All(new[] { "g4-name", "g5-want" }, id => Assert.False(Book.Find(LessonId)!.Steps.Single(s => s.Id == id).Build));
        Assert.Equal(["g1-name", "g3-what", "g4-nice", "g5-plan"], Book.Find(LessonId)!.Steps.Where(static s => s.Build).Select(static s => s.Id)); // four build steps since Z10b (five before; g4-name and g5-want are met for the first time, g4-nice is a build step instead)
    }

    // ---- The shop is held at the step that asks for the axe (Z10: item 2's rule, the flag holdShop).

    [Theory]
    [InlineData(0, 0)]
    [InlineData(2, 2)]
    public void TheRequestForTheAxeIsTheStepsAnswerAndDomingoMakesNoSaleAndSaysNoRefusalForIt(int coins, int wood)
    {
        // «Quiero el hacha» reads as state_want {hacha}, which Domingo's agent turns into a sale (smith.sell_goods) and, with nothing for sale, his offer line: the step holds the shop, so he
        // sells nothing and says none of it; the class says its own order line at the next step, and the axe comes only with the order's goods.
        var session = AtStep("g5-want", coins);
        if (wood > 0)
        {
            Assert.Equal(0, session.Simulation.GrantItems(ItemId.Wood, wood));
        }

        var events = session.Events.Count;

        var turn = session.Say("Quiero el hacha, por favor");

        Assert.Equal("state_want", turn.Intent);
        Assert.True(turn.LessonHandled);
        Assert.Equal("g5-order", session.Lessons.Current!.Id);
        Assert.DoesNotContain(turn.GuideLines, static l => l.Contains("¿Quieres un hacha?", StringComparison.Ordinal)); // his free-talk offer
        Assert.DoesNotContain("smith.wont_sell", turn.HostEvents);
        Assert.DoesNotContain("smith.cant_pay", turn.HostEvents);
        Assert.DoesNotContain(session.Events.Skip(events).OfType<WorldEvent>(), static e => e.Name is WorldEvents.ItemTaken or WorldEvents.ItemGiven);
        Assert.Equal((coins, wood, 0), (session.Simulation.Inventory.Count(ItemId.Coin), session.Simulation.Inventory.Count(ItemId.Wood), session.Simulation.Inventory.Count(TestItems.Axe)));
    }

    [Theory]
    [InlineData("Quiero hierro, por favor")]
    [InlineData("Quiero una antorcha")]
    [InlineData("Vendo madera")]
    [InlineData("Tengo madera, por favor")]
    public void NoTradeIsMadeAtG5WantWhateverTheLearnerAsksForOrOffers(string line)
    {
        // Z10b: Domingo sells iron and torches and buys wood, and the step holds the shop: whatever the line, the coins and the wood are as they were.
        var session = AtStep("g5-want", 5);
        Assert.Equal(0, session.Simulation.GrantItems(ItemId.Wood, 3));
        var before = (session.Simulation.Inventory.Count(ItemId.Coin), session.Simulation.Inventory.Count(ItemId.Wood));
        var events = session.Events.Count;

        var turn = session.Say(line);

        Assert.DoesNotContain("smith.sell_goods", turn.HostEvents);
        Assert.DoesNotContain("smith.buy_wood", turn.HostEvents);
        Assert.DoesNotContain(session.Events.Skip(events).OfType<WorldEvent>(), static e => e.Name is WorldEvents.ItemTaken or WorldEvents.ItemGiven);
        Assert.Equal(before, (session.Simulation.Inventory.Count(ItemId.Coin), session.Simulation.Inventory.Count(ItemId.Wood)));
    }

    // ---- The order the class gives (axe-handle, lessonStep g5-order), the coins either way, and the cases the free talk allows before the class.

    private const string DomingoOffers = "¿Quieres un hacha? Necesito dos bloques de madera y dos monedas.";

    private static VoxelSession NewSession(string player = "Mateo")
    {
        var session = new VoxelSession(TestGame.Data.ForPlayer(player), TestGame.Seed, GuideSession.DefaultStartedAt, TestGame.Route(), CreditRules.FullTyped);
        Stage.CountLunasClassesDone(session);
        return session;
    }

    // The class opened at the villager in session 5 on a session where Números y pan is done by count (the free-talk cases begin before it).
    private static VoxelSession OpenTheClass(VoxelSession session)
    {
        session.Lessons.CountAsCompleted("en-la-tienda", 2);
        session.Lessons.CountAsCompleted("el-pueblo", 3);
        session.Lessons.CountAsCompleted("numeros-y-pan", 4);
        session.Day = 5;
        session.Sitting = 5;
        Stage.TeleportToNpc(session, "villager");
        _ = session.OpenTalkForClass("villager");
        Assert.Equal(LessonId, session.Lessons.Active?.Id);
        return session;
    }

    [Fact]
    public void TheClassGivesTheOrderAtItsOrderStepAndTheAnswerIsTheStepsNotTheOffers()
    {
        var session = AtStep("g5-order");
        Assert.True(session.HasOrder("axe-handle")); // told at the step: it is given when Domingo names the job
        Assert.Contains(session.Events.OfType<WorldEvent>(), static e => e.Name == WorldEvents.OrderAccepted && e.Detail == "axe-handle, lesson");
        Assert.Null(session.OrderOffered); // the class owns the talk: no yes-or-no offer stands beside the step
        Assert.Equal((LessonId, "g5-order"), (TestGame.Data.Objectives.Find("axe-handle")!.Lesson, TestGame.Data.Objectives.Find("axe-handle")!.LessonStep));

        var turn = session.Say("Sí, por favor");

        Assert.Equal("confirm", turn.Intent);
        Assert.Equal("g5-plan", session.Lessons.Current!.Id);
        Assert.Single(session.GivenOrders, "axe-handle");
    }

    [Fact]
    public void ANoAtTheOrderStepIsNotTheStepsAnswerAndTheOrderStaysGivenAsTheStepBegan()
    {
        var session = AtStep("g5-order");

        var turn = session.Say("No");

        Assert.Equal("deny", turn.Intent);
        Assert.Equal("g5-order", session.Lessons.Current!.Id); // not credited: the step asks for «sí»
        Assert.Equal("Not quite. Say: Sí, por favor.", session.Lessons.View!.Hint);
        Assert.True(session.HasOrder("axe-handle"));
        _ = session.Say("Sí, por favor");
        Assert.Equal("g5-plan", session.Lessons.Current!.Id);
        Assert.Single(session.GivenOrders, "axe-handle");
    }

    [Theory]
    [InlineData(2)]
    [InlineData(0)]
    public void TheOrderAndTheAxeAreTrueWithTwoCoinsOrNoneAndTheDeliveryWaitsForTheCoinsOnly(int coins)
    {
        var session = AtStep("g5-back", coins);
        Assert.True(session.HasOrder("axe-handle"));
        Assert.Equal(coins, session.Simulation.Inventory.Count(ItemId.Coin));
        Assert.Equal(2, session.Simulation.Inventory.Count(ItemId.Wood));

        // The step's own words are true for both learners: it names the two coins and, for a learner with none, where they come from.
        var back = Book.Find(LessonId)!.Steps.Single(static s => s.Id == "g5-back");
        Assert.Contains("two coins", back.Hud, StringComparison.Ordinal);
        Assert.Contains("pays two for three fruits", back.Help, StringComparison.Ordinal);

        session.EndTalk();
        Stage.TeleportToNpc(session, "smith");
        _ = session.OpenTalkForClass("smith");

        if (coins == 2)
        {
            Assert.Equal((0, 0, 1), (session.Simulation.Inventory.Count(ItemId.Coin), session.Simulation.Inventory.Count(ItemId.Wood), session.Simulation.Inventory.Count(TestItems.Axe)));
            Assert.Equal("g6-thanks", session.Lessons.Current!.Id);
        }
        else
        {
            // Nothing changes hands, he does not pretend: the step stays, and the axe is made once the coins come (the fruit order is Mar's).
            Assert.Equal((0, 2, 0), (session.Simulation.Inventory.Count(ItemId.Coin), session.Simulation.Inventory.Count(ItemId.Wood), session.Simulation.Inventory.Count(TestItems.Axe)));
            Assert.Equal("g5-back", session.Lessons.Current!.Id);
            Assert.Contains("Take two wood (madera) and two coins", session.Lessons.HudLine, StringComparison.Ordinal);
            session.EndTalk();
            Assert.Equal(0, session.Simulation.GrantItems(ItemId.Coin, 2));
            _ = session.OpenTalkForClass("smith");
            Assert.Equal((0, 0, 1), (session.Simulation.Inventory.Count(ItemId.Coin), session.Simulation.Inventory.Count(ItemId.Wood), session.Simulation.Inventory.Count(TestItems.Axe)));
            Assert.Equal("g6-thanks", session.Lessons.Current!.Id);
        }
    }

    [Fact]
    public void AnOrderPutOffWithANoAtTheSmithIsAskedAgainByTheClassAndGivenThere()
    {
        // The player met Domingo before the class was open and said no to his order.
        var session = NewSession();
        Stage.TeleportToNpc(session, "smith");
        Assert.Equal([DomingoOffers], session.OpenTalk("smith").Lines);
        _ = session.Say("No.");
        session.EndTalk();
        Assert.False(session.HasOrder("axe-handle"));
        Assert.Contains("axe-handle", session.OrdersDeclinedToday);

        // The class opens the same day, and its order step asks again and gives the order.
        _ = OpenTheClass(session);
        while (session.Lessons.Current is { } step && step.Id != "g5-order")
        {
            _ = Walk(session, step);
        }

        Assert.Equal("g5-order", session.Lessons.Current!.Id);
        Assert.True(session.HasOrder("axe-handle"));
        _ = session.Say("Sí, por favor");
        Assert.Contains(("g5-order", StepOutcome.Done), Outcomes(session));
    }

    [Fact]
    public void AnOrderTakenBeforeTheClassIsNotAskedForAgainTheStepIsSkippedAndNothingIsGivenTwice()
    {
        // The player met Domingo before the class was open (his talk offered the order) and said yes.
        var session = NewSession();
        Stage.TeleportToNpc(session, "smith");
        Assert.Equal([DomingoOffers], session.OpenTalk("smith").Lines);
        _ = session.AcceptOrder();
        session.EndTalk();
        Assert.True(session.HasOrder("axe-handle"));
        Assert.Single(session.Events.OfType<WorldEvent>(), static e => e.Name == WorldEvents.OrderAccepted && e.Detail == "axe-handle, offer");

        _ = OpenTheClass(session);
        var asked = new List<string>();
        while (session.Lessons.Current is { } step && step.Id != "g5-plan")
        {
            asked.Add(step.Id);
            Assert.NotEqual("g5-order", step.Id); // Domingo does not ask for what he was already promised
            _ = Walk(session, step);
        }

        Assert.Equal("g5-plan", session.Lessons.Current!.Id);
        Assert.Contains("g5-want", asked); // asking for the axe is still the class's: the step before the order
        Assert.Contains(("g5-order", StepOutcome.Skipped), Outcomes(session));
        Assert.Single(session.Events.OfType<WorldEvent>(), static e => e.Name == WorldEvents.OrderAccepted); // not given a second time
        Assert.Single(session.GivenOrders, "axe-handle");
    }

    [Fact]
    public void AnOrderAlreadyDeliveredBeforeTheClassIsNotAskedForAgainEitherAndItsWoodAndDeliveryStepsEndByThemselves()
    {
        var session = NewSession();
        Stage.TeleportToNpc(session, "smith");
        _ = session.OpenTalk("smith");
        _ = session.AcceptOrder();
        session.EndTalk();
        _ = session.Simulation.GrantItems(ItemId.Wood, 2);
        _ = session.Simulation.GrantItems(ItemId.Coin, 2);
        _ = session.OpenTalk("smith"); // the goods are handed over in Spanish (D-game-27)
        _ = session.HandOverGoods();
        session.EndTalk();
        Assert.True(session.Objectives.Single(static o => o.Id == "axe-handle").Complete);
        Assert.Equal(1, session.Simulation.Inventory.Count(TestItems.Axe));

        _ = OpenTheClass(session);
        while (session.Lessons.Current is { } step && step.Id != "g6-thanks")
        {
            Assert.NotEqual("g5-order", step.Id);
            _ = Walk(session, step);
        }

        Assert.Contains(("g5-order", StepOutcome.Skipped), Outcomes(session));
        Assert.Contains(session.Events.OfType<LessonEvent>(), static e => e.StepId == "g5-back" && e.Detail == "delivered before");
        while (session.Lessons.StatusOf(LessonId) == LessonStatus.InProgress)
        {
            _ = Walk(session, session.Lessons.Current!);
        }

        Assert.True(session.Lessons.IsDone(LessonId));
        Assert.Equal(1, session.Simulation.Inventory.Count(TestItems.Axe)); // one axe, not two
    }

    [Fact]
    public void ALessonPausedAtTheOrderStepAndTakenUpAgainAsksTheOrderStepAgain()
    {
        // Esc at the order step pauses the class; the order was given when the step began, but the step is the learner's still: only a step reached from the one before is skipped.
        var session = AtStep("g5-order");
        Assert.True(session.HasOrder("axe-handle"));
        session.EndTalk();
        Stage.TeleportToNpc(session, "smith");

        _ = session.OpenTalkForClass("smith");

        Assert.Equal("g5-order", session.Lessons.Current!.Id);
        Assert.DoesNotContain(("g5-order", StepOutcome.Skipped), Outcomes(session));
    }

    [Fact]
    public void TheShippedOrderNamesTheClassAndItsStepAndTheClassHasTheWoodAndTheDeliveryAfterIt()
    {
        var order = TestGame.Data.Objectives.Find("axe-handle")!;
        var lesson = Book.Find(LessonId)!;

        Assert.Equal((LessonId, "g5-order"), (order.Lesson, order.LessonStep));
        Assert.Equal(5, order.Session);
        var told = lesson.Steps.ToList().FindIndex(static s => s.Id == "g5-order");
        var delivery = lesson.Steps.ToList().FindIndex(static s => s.Type == LessonStepType.Do && s.Trigger?.Event == WorldEvents.OrderDelivered && s.Trigger.Detail == "axe-handle");
        Assert.True(told < delivery, "the order is told before the step that waits for its delivery");
        Assert.Empty(GameDataValidator.Validate(TestGame.Data));
    }

    [Fact]
    public void ALearnerWhoArrivesWithTheWoodAndTheCoinsHasTheAxeAtTheDeliveryStepAndTheClassTakenLateGoesOn()
    {
        // The goods may come first. The lesson starts at the villager and walks the learner to Domingo, so the first talk with him is the class's and he offers no order of his own. The order is
        // given at the order step, and the axe is made at the step that waits for it: his price comes before his thanks, as V14 meant.
        var session = SessionFiveAtVillager(coins: 2, wood: 2);
        Assert.False(session.HasOrder("axe-handle"));
        while (session.Lessons.Current is { Id: not "g5-order" } step)
        {
            _ = Walk(session, step);
        }

        Assert.True(session.HasOrder("axe-handle")); // the step that tells the order gives it, with no offer of his own
        Assert.Contains(session.Events.OfType<WorldEvent>(), static e => e.Name == WorldEvents.OrderAccepted && e.Npc == "smith" && e.Detail == "axe-handle, lesson");
        Assert.DoesNotContain(session.Events.OfType<WorldEvent>(), static e => e.Name == WorldEvents.OrderOffered && e.Npc == "smith");
        Assert.False(session.Objectives.Single(static o => o.Id == "axe-handle").Complete);

        // The two wood are in the bag already, so the wood step ends by itself (V23a); the step that waits for the delivery opens the talk where he asks for the goods.
        while (session.Lessons.Current is { Id: not "g6-thanks" } step)
        {
            _ = Walk(session, step);
        }

        Assert.True(session.Objectives.Single(static o => o.Id == "axe-handle").Complete);
        Assert.Equal(1, session.Simulation.Inventory.Count(TestItems.Axe));
        Assert.DoesNotContain(session.Events.OfType<LessonEvent>(), static e => e.StepId == "g5-back" && e.Detail == "delivered before"); // made at its own step
    }

    // ---- The smith and the farmer outside the lesson, and the order

    [Fact]
    public void TheSmithAndTheFarmerStandAtTheirPointsAndSpeakWithTheirOwnVoices()
    {
        var data = TestGame.Data;
        var smith = data.Scene.Npcs.Single(static n => n.Name == "smith");
        var farmer = data.Scene.Npcs.Single(static n => n.Name == "farmer");
        Assert.Equal((302, 206), (smith.X, smith.Z)); // npc.smith, by the smithy's door
        Assert.Equal((300, 218), (farmer.X, farmer.Z)); // npc.farmer, at the wheat field's west fence

        Assert.Equal(new NpcVoiceSpec(36, "im_nicola", 1.0f, 0.6f), data.Npcs.Find("smith")!.Voice);
        Assert.Equal(new NpcVoiceSpec(44, "pm_santa", 1.0f), data.Npcs.Find("farmer")!.Voice);
        Assert.Equal(("smith", "smith", "farmer", "villager"), (SpeechSpeakers.OfPool("smith_name", data.Npcs), SpeechSpeakers.OfPool("guide.lesson.smith.order", data.Npcs), SpeechSpeakers.OfPool("farmer_name", data.Npcs), SpeechSpeakers.OfPool("guide.lesson.villager.smith", data.Npcs)));

        var session = TestGame.NewSessionWithShippedLessons().TakeOrders(); // session 1: no lesson of theirs, so they talk as themselves (their orders taken, issue #54)
        Stage.TeleportToNpc(session, "smith");
        Assert.Equal(["¡Hola!"], session.OpenTalkForClass("smith").Lines); // he greets at every talk
        Assert.Equal(["¡Hola! Esta es mi herrería."], session.Say("Hola").GuideLines);
        Assert.Equal(["Me llamo Domingo."], session.Say("¿Cómo te llamas?").GuideLines);
        Assert.Equal(["Soy el herrero. Trabajo con fuego y madera."], session.Say("¿Qué haces?").GuideLines);
        Assert.Equal(["¿Quieres un hacha? Necesito dos bloques de madera y dos monedas."], session.Say("Tengo madera").GuideLines);
        var help = session.Say("¿Qué hago?"); // what do I do: the help question, not ¿Qué haces?
        Assert.Equal("ask_help", help.Intent);
        Assert.Equal(["Puedes preguntar: «¿Cómo te llamas?»."], help.GuideLines);
        session.EndTalk();

        Stage.TeleportToNpc(session, "farmer");
        Assert.Equal(["¡Hola!"], session.OpenTalkForClass("farmer").Lines);
        Assert.Equal(["Me llamo León."], session.Say("¿Cómo te llamas?").GuideLines);
        Assert.Equal(["Soy el granjero. Trabajo en el campo."], session.Say("¿Qué haces?").GuideLines);
    }

    [Fact]
    public void TheOrderTakesTwoWoodAndTwoCoinsOnceDomingoIsMetAndGivesTheAxeAndWithOneCoinNothing()
    {
        var early = TestGame.NewSessionWithShippedLessons();
        early.Day = 5;
        early.Sitting = 5;
        _ = early.Simulation.GrantItems(ItemId.Wood, 2);
        _ = early.Simulation.GrantItems(ItemId.Coin, 2);
        Stage.TeleportToNpc(early, "smith");
        Assert.Equal(["¿Quieres un hacha? Necesito dos bloques de madera y dos monedas."], early.OpenTalkForClass("smith").Lines); // issue #54: Domingo offers the order, whatever the day, and «sí» takes it
        Assert.True(early.HasOrder("axe-handle"));
        early.EndTalk();
        _ = early.OpenTalkForClass("smith"); // the next talk takes the goods, handed over in Spanish (D-game-27)
        Assert.Equal((0, 0, 1), (early.Simulation.Inventory.Count(ItemId.Wood), early.Simulation.Inventory.Count(ItemId.Coin), early.Simulation.Inventory.Count(TestItems.Axe)));

        var poor = TestGame.NewSessionWithShippedLessons().TakeOrders("axe-handle");
        poor.Day = 6;
        poor.Sitting = 6;
        _ = poor.Simulation.GrantItems(ItemId.Wood, 3);
        _ = poor.Simulation.GrantItems(ItemId.Coin, 1);
        Stage.TeleportToNpc(poor, "smith");
        var short1 = poor.OpenTalkForClass("smith"); // one coin is not enough: nothing changes hands, he greets as usual
        Assert.False(short1.Delivered);
        Assert.Equal(["¡Hola!"], short1.Lines);
        Assert.Equal((3, 1, 0), (poor.Simulation.Inventory.Count(ItemId.Wood), poor.Simulation.Inventory.Count(ItemId.Coin), poor.Simulation.Inventory.Count(TestItems.Axe)));
        Assert.DoesNotContain(poor.Events.OfType<WorldEvent>(), static e => e.Name is WorldEvents.ItemTaken or WorldEvents.OrderDelivered && e.Npc == "smith");

        var session = TestGame.NewSessionWithShippedLessons().TakeOrders("axe-handle");
        session.Day = 6;
        session.Sitting = 6;
        _ = session.Simulation.GrantItems(ItemId.Wood, 3);
        _ = session.Simulation.GrantItems(ItemId.Coin, 2);
        Stage.TeleportToNpc(session, "smith");

        var opening = session.OpenTalk("smith"); // Domingo asks what the learner has, and the goods are handed over in Spanish (D-game-27)
        Assert.Equal(["¡Hola! ¿Qué tienes para mí?"], opening.Lines);

        var turn = session.HandOverGoods()!; // «Aquí tienes la madera y las monedas.»

        Assert.Equal(["¡Gracias! Toma el hacha."], turn.FollowUp);
        Assert.Equal((1, 0, 1), (session.Simulation.Inventory.Count(ItemId.Wood), session.Simulation.Inventory.Count(ItemId.Coin), session.Simulation.Inventory.Count(TestItems.Axe)));
        Assert.Contains(session.Events.OfType<WorldEvent>(), static e => e.Name == WorldEvents.OrderDelivered && e.Npc == "smith" && e.Detail == "axe-handle");
        Assert.True(session.Objectives.Single(static o => o.Id == "axe-handle").Complete);
        Assert.Equal(1, session.ObjectiveStep("axe-handle.delivered")!.Count);

        // Once is enough: the next talk is an ordinary one.
        session.EndTalk();
        _ = session.Simulation.GrantItems(ItemId.Coin, 2);
        Assert.False(session.OpenTalkForClass("smith").Delivered);
        Assert.Equal(1, session.Simulation.Inventory.Count(TestItems.Axe));
    }
}
