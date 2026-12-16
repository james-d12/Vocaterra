using Vocaterra.Game.Core.Content;
using Vocaterra.Game.Core.Event;
using Vocaterra.Game.Core.Items;
using Vocaterra.Game.Core.Language.Lessons;
using Vocaterra.Game.Core.Language.Speech;
using Vocaterra.Game.Core.Session;
using Vocaterra.Game.Core.Tests.TestSupport;
using Xunit.Abstractions;

namespace Vocaterra.Game.Core.Tests.Language.Lessons;

/// <summary>
/// Lesson 11, «Ayer en el pueblo» (Z13, D-game-38), an <c>a2</c> lesson of session 9 after «Ayer»: the village's yesterday told by the mayor in the square and retold by the learner, to him
/// (Luz hizo pan, Mar fue al río, fuimos al río), to the smith Domingo at the smithy (ellos comieron pan) and to the fisher Mar at the river (Domingo compró madera): the preterite in the persons
/// lesson 10 lacked (él and ella, nosotros, ellos). The learner's own preterites are lesson 10's and «tengo que» lesson 8's. No order and no sale: nothing changes hands.
/// </summary>
[Trait(TestSpeed.Trait, TestSpeed.Slow)]
public sealed class YesterdayLessonTests(ITestOutputHelper output)
{
    private const string LessonId = "ayer-en-el-pueblo";

    private static readonly string[] StepIds =
    [
        "a0-how", "a0-review", "a1-news", "a1-luz", "a1-mar-story", "a1-mar", "a2-went", "a2-bye", "a3-walk", "a3-ate", "a3-bye", "a4-walk", "a4-bought", "a4-bye", "a5-recap",
    ];

    private static LessonBook Book => TestGame.NewSessionWithShippedLessons().Lessons.Book;

    // ¿Cómo es? done in session 7 and «Ayer» (lesson 10) counted done, then session 9 at the mayor: his lesson starts by itself. A learner who followed sessions 4 to 8 has no coins and the
    // farmer's three apples.
    private static VoxelSession SessionNineAtMayor(string player = "Mateo")
    {
        var session = ComoEsLessonTests.AtStep("(after the last step)", player: player); // no step has this id: ¿Cómo es? runs to its end
        Assert.Equal(LessonStatus.Completed, session.Lessons.StatusOf("como-es"));
        session.Lessons.CountAsCompleted("ayer", 8); // Ayer (lesson 10) comes before this lesson: counted done, not played
        session.EndTalk();
        session.Day = 9;
        session.Sitting = 9;
        Stage.TeleportToNpc(session, "mayor");
        _ = session.OpenTalkForClass("mayor");
        return session;
    }

    // The lesson as a learner who gets everything right does it, up to the step with this id.
    internal static VoxelSession AtStep(string stepId, string player = "Mateo")
    {
        var session = SessionNineAtMayor(player);
        while (session.Lessons.Current is { } step && step.Id != stepId)
        {
            Walk(session, step);
        }

        return session;
    }

    // One step: a talk the step waits for (the walks to the smith and to the fisher) is opened at that NPC; every other step is the driver's.
    private static LessonDriver.Done? Walk(VoxelSession session, LessonStep step)
    {
        if (step is { Type: LessonStepType.Do, At: { } npc })
        {
            session.EndTalk();
            Stage.TeleportToNpc(session, npc);
            _ = session.OpenTalkForClass(npc);
            return null;
        }

        return LessonDriver.DoStep(session);
    }

    // ---- The lesson

    [Fact]
    public void AyerEnElPuebloIsTheMayorsA2LessonOfSessionNineAfterAyerWithTheSmithAndTheFisher()
    {
        var lesson = Book.Find(LessonId)!;

        Assert.Equal(StepIds, lesson.Steps.Select(static s => s.Id));
        Assert.Equal(("mayor", 9, false, "ayer", LessonLevels.A2), (lesson.Npc, lesson.Session, lesson.AutoStart, lesson.After, lesson.Level));
        Assert.StartsWith("Session 9", lesson.Objective, StringComparison.Ordinal);
        Assert.Contains("square", lesson.Objective, StringComparison.Ordinal); // the objective line names where to go: the mayor in the square
        Assert.Contains("Ayer en el pueblo", lesson.Objective, StringComparison.Ordinal);
        Assert.Equal("Ayer en el pueblo", lesson.ShortTitle);
        Assert.Equal(["mayor", "smith", "fisher"], lesson.Steps.Select(lesson.NpcOf).Distinct());
        Assert.Equal(LessonStepType.Recap, lesson.Steps[^1].Type);

        // Five new past forms (compró, hizo, fue, fuimos, comieron), each said in one step; the greeting and the goodbyes are older phrases.
        Assert.Equal(["bien-gracias", "hizo-pan", "fue-a-la-panaderia", "fuimos-a-la-panaderia", "adios", "comieron-pan", "domingo-compro-madera"], lesson.TaughtPhrases);
        Assert.Equal(
            [["necesito-pan", "tengo-madera", "quiero-agua-por-favor", "voy-a-comprar-pan", "tengo-que-comprar-pan", "ayer-compre-pan", "ayer-fui-a-la-panaderia"]], // lesson 10's own warm-up lines: the spine for the budget of place 11
            lesson.Steps.Where(static s => s.Type == LessonStepType.Review).Select(static s => s.Candidates!.Select(static c => c.Phrase).ToArray()));
        Assert.Equal(
            ["comprar 3 sg pret", "hacer 3 sg pret", "ir 3 sg pret", "ir 1 pl pret", "comer 3 pl pret", "pescar 3 sg pret"],
            lesson.TaughtVerbs.Select(static v => $"{v.Lemma} {v.Person} {v.Number} {v.Tense}"));
        Assert.Equal(["a0-how", "a1-mar", "a2-bye", "a3-bye", "a4-bye"], lesson.Steps.Where(static s => s.Build).Select(static s => s.Id));

        foreach (var step in lesson.Steps)
        {
            if (step.Line is { } line)
            {
                Assert.Equal(lesson.NpcOf(step), line.Speaker); // the speaker of each line its NPC (V01's rule): the mayor's, Domingo's and Mar's own voices
            }

            foreach (var candidate in step.Candidates ?? [])
            {
                Assert.Equal(lesson.NpcOf(step), candidate.Line.Speaker);
            }
        }

        // Z13: fourteen steps, nine of them speaking (curriculum plan 3.2: at least 60 percent).
        Assert.Equal(9, lesson.Steps.Count(static s => s.Type == LessonStepType.Answer));
        Assert.Empty(GameDataValidator.Validate(TestGame.Data));
    }

    [Fact]
    public void TheNpcsSayTheLinesAndTheNewFormsAreHeardBeforeTheyAreSaid()
    {
        var lesson = Book.Find(LessonId)!;
        var expected = new Dictionary<string, string>
        {
            ["a0-how"] = "¡Hola otra vez! ¿Qué tal?",
            ["a1-news"] = "Ayer Luz hizo pan. Domingo compró madera.",
            ["a1-mar-story"] = "Mar fue a la panadería. Luego pescó en el río.",
            ["a1-luz"] = "Por la tarde, Luz y Mar comieron pan en la plaza. ¿Te acuerdas? ¿Qué hizo Luz por la mañana?",
            ["a1-mar"] = "¿Y Mar? ¿Adónde fue primero?",
            ["a2-went"] = "Ayer Luz y yo fuimos a la tienda. ¿Y tú y Mar? ¿Adónde fueron?",
            ["a2-bye"] = "Bueno, Domingo te busca. Está en la herrería. ¡Hasta luego!",
            ["a3-ate"] = "¡Hola! Ayer compré madera para el hacha. Oye, ¿qué comieron Luz y Mar en la plaza?",
            ["a3-bye"] = "¡Gracias! Mar está en el río. ¡Hasta luego!",
            ["a4-bought"] = "¡Hola! ¿Vienes de la herrería? ¿Qué compró Domingo ayer?",
        };

        Assert.Equal(expected, lesson.Steps.Where(static s => s.Line is not null && s.Type != LessonStepType.Review && s.Id != "a4-bye").ToDictionary(static s => s.Id, static s => s.Line!.Text));

        // Every said form is heard in an earlier line: the news says hizo, compró and fue; the mayor says comieron before the learner does, and fuimos in the line that asks for it.
        var news = lesson.Steps.Single(static s => s.Id == "a1-news").Line!.Text;
        Assert.Contains("hizo", news, StringComparison.Ordinal); // news is the news (a0-how, a1-news come first)
        Assert.Contains("compró", news, StringComparison.Ordinal);
        Assert.Contains("fue", lesson.Steps.Single(static s => s.Id == "a1-mar-story").Line!.Text, StringComparison.Ordinal);
        Assert.Contains("comieron", lesson.Steps.Single(static s => s.Id == "a1-luz").Line!.Text, StringComparison.Ordinal);
        Assert.Contains("fuimos", lesson.Steps.Single(static s => s.Id == "a2-went").Line!.Text, StringComparison.Ordinal);

        // Owner's rule (Z04b): no said line is contained in the next.
        var session = TestGame.NewSessionWithShippedLessons();
        var said = lesson.Steps.Where(static s => s.Phrase is not null && s.Type != LessonStepType.Review).Select(s => session.Phrases.Find(s.Phrase!)!.Spanish).ToList();
        for (var i = 1; i < said.Count; i++)
        {
            Assert.DoesNotContain(Strip(said[i - 1]), Strip(said[i]), StringComparison.Ordinal);
        }

        // Natural Spanish (owner, 2026-12-07): no preterite of a state, no «tengo que» (lesson 8's) and none of lesson 10's «yo» preterites taught here.
        var all = string.Join(' ', lesson.Steps.Where(static s => s.Phrase is not null).Select(s => session.Phrases.Find(s.Phrase!)!.Spanish));
        Assert.DoesNotContain("tengo que", all, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("compré", all, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("fui ", all, StringComparison.OrdinalIgnoreCase);
    }

    private static string Strip(string text) => new([.. text.ToLowerInvariant().Where(char.IsLetter)]);

    [Fact]
    public void EachPastAnswerStepDeclaresThePersonAndThePreteriteTense()
    {
        var lesson = Book.Find(LessonId)!;
        var past = lesson.Steps.Where(static s => s.Type == LessonStepType.Answer && s.Phrase is not ("bien-gracias" or "adios")).ToList();

        Assert.Equal(["a1-luz", "a1-mar", "a2-went", "a3-ate", "a4-bought"], past.Select(static s => s.Id));
        Assert.Equal(["3sg", "3sg", "1pl", "3pl", "3sg"], past.Select(static s => s.Person));
        Assert.All(past, static s =>
        {
            Assert.Equal("pret", s.Tense);
            Assert.False(string.IsNullOrWhiteSpace(s.PersonRetry), s.Id);
            Assert.False(string.IsNullOrWhiteSpace(s.TenseRetry), s.Id);
        });
        Assert.All(lesson.Steps.Where(static s => s.Phrase is "bien-gracias" or "adios"), static s => Assert.Null(s.Tense));
    }

    [Fact]
    public void TheLessonIsNotOfferedBeforeAyerIsDoneNorBeforeSessionNine()
    {
        var early = TestGame.NewSessionWithShippedLessons();
        early.Day = 9;
        early.Sitting = 9;
        Assert.NotEqual(LessonId, early.Lessons.OfferFor("mayor")?.LessonId); // session 9 reached without lesson 10: this class waits for it (after)
        Assert.Equal(LessonStatus.NotStarted, early.Lessons.StatusOf(LessonId));

        var session = SessionNineAtMayor();
        Assert.Equal(LessonId, session.Lessons.Active!.Id);
        Assert.True(session.Lessons.Engaged);
    }

    [Theory]
    [InlineData("Mateo")]
    [InlineData("Sofía")]
    public void TheLessonRunsFromTheSquareToTheSmithyAndTheRiverWithTypedAnswersAndEveryStepEndsDone(string player)
    {
        var session = SessionNineAtMayor(player);
        var bag = session.Simulation.Inventory;
        var before = (bag.Count(ItemId.Coin), bag.Count(TestItems.Apple), bag.Count(TestItems.Bread));
        Assert.Equal((0, 3), (before.Item1, before.Item2)); // no coins, the farmer's three apples: the lesson needs neither
        var earlier = session.Events.Count;

        var done = new List<LessonDriver.Done>();
        while (session.Lessons.StatusOf(LessonId) == LessonStatus.InProgress)
        {
            var step = session.Lessons.Current!;
            if (step.Id == "a3-walk")
            {
                Assert.Equal(("npc.smith", "herrero"), (session.Pointer!.Point, session.Pointer.Place));
            }

            if (step.Id == "a4-walk")
            {
                Assert.Equal(("npc.fisher", "pescador"), (session.Pointer!.Point, session.Pointer.Place)); // the river's bank, where the fisher stands
                Assert.Equal("Go to Mar at the river (río) by the bridge", session.Lessons.HudLine);
            }

            if (Walk(session, step) is { } d)
            {
                done.Add(d);
            }
        }

        foreach (var d in done)
        {
            output.WriteLine($"{d.Id,-12} {d.Type,-8} {d.Sent,-32} {d.Turn?.Intent,-16} {d.Outcome}");
        }

        Assert.Equal(LessonStatus.Completed, session.Lessons.StatusOf(LessonId));
        Assert.Equal(9, session.Lessons.Record.Single(static r => r.LessonId == LessonId).CompletedSession);
        Assert.All(done, static d => Assert.Equal(StepOutcome.Done, d.Outcome));

        // The review (Z11): lesson 10's phrases are counted done and not played in this run, so nothing credited them and the mayor's review has nothing due: it is skipped.
        // Z13 (budget fix): the warm-up has seven lines now, so one of them is due and the mayor asks it.
        Assert.Equal("a0-review", Assert.Single(done, static d => d.Type == "review").Id);

        var turns = done.Where(static d => d.Turn is not null && d.Type != "review").ToList();
        Assert.Equal(["Bien, gracias", "Hizo pan", "Fue a la panadería", "Fuimos a la panadería", "Adiós", "Comieron pan", "Adiós", "Domingo compró madera", "Adiós"], turns.Select(static d => d.Sent));
        Assert.Equal(["state_wellbeing", "state_action", "state_action", "state_action", "farewell", "state_action", "farewell", "state_action", "farewell"], turns.Select(static d => d.Turn!.Intent));
        Assert.All(turns, static d =>
        {
            Assert.True(d.Turn!.Communicated, d.Id);
            Assert.Empty(d.Turn.Errors);
            Assert.True(d.Turn.LessonHandled, d.Id);
        });
        Assert.Equal(["mayor", "mayor", "mayor", "mayor", "mayor", "smith", "smith", "fisher", "fisher"], turns.Select(static d => d.Turn!.Npc));

        foreach (var phrase in new[] { "hizo-pan", "fue-a-la-panaderia", "fuimos-a-la-panaderia", "comieron-pan", "domingo-compro-madera" })
        {
            Assert.True(session.PhraseProgress.RecordOf(phrase).CreditedUses >= 1, phrase);
        }

        // Nothing changed hands: no order, no sale.
        Assert.Equal(before, (bag.Count(ItemId.Coin), bag.Count(TestItems.Apple), bag.Count(TestItems.Bread)));
        Assert.DoesNotContain(session.Events.Skip(earlier).OfType<WorldEvent>(), static e => e.Name is WorldEvents.ItemTaken or WorldEvents.ItemGiven or WorldEvents.OrderDelivered);
    }

    [Theory]
    [InlineData("a1-luz", "Luz hizo pan", "gracias")]
    [InlineData("a1-mar", "Mar fue a la panadería", "hola")]
    [InlineData("a2-went", "fuimos a la panadería", "gracias")]
    [InlineData("a3-ate", "ellos comieron pan", "hola")]
    [InlineData("a4-bought", "Domingo compró madera", "gracias")]
    [InlineData("a1-luz", "ayer Luz hizo pan", "hola")]
    [InlineData("a4-bought", "compró madera", "hola")]
    public void EachSaidStepCreditsItsPhraseAndMissesAnotherIntent(string stepId, string right, string wrong)
    {
        var session = AtStep(stepId, "Sofía");
        _ = session.Say(wrong);
        Assert.Equal(stepId, session.Lessons.Current!.Id);

        _ = session.Say(right);

        Assert.NotEqual(stepId, session.Lessons.Current?.Id);
        Assert.Contains((stepId, StepOutcome.Done), session.Lessons.OutcomesOf(LessonId).Select(static o => (o.StepId, o.Outcome)));
    }

    // ---- The tense and person checks

    private static void AssertMiss(VoxelSession session, string said, string stepId, string reasonStart, string hintContains)
    {
        var attempts = session.Lessons.Attempts;
        var turn = session.Say(said);

        Assert.True(turn.Communicated, said);
        Assert.True(turn.LessonHandled, said);
        Assert.DoesNotContain(turn.Errors, static e => e.Tag.StartsWith("conj.", StringComparison.Ordinal)); // the core says nothing of it: the lesson does
        Assert.Equal(stepId, session.Lessons.Current!.Id); // a miss: the step stays
        Assert.Equal(attempts + 1, session.Lessons.Attempts);
        Assert.Contains(hintContains, session.Lessons.View!.Hint, StringComparison.Ordinal);
        Assert.Contains(session.Events.OfType<LessonEvent>(), e => e.Kind == LessonEventKind.Retry && e.StepId == stepId && e.Detail!.StartsWith(reasonStart, StringComparison.Ordinal));
    }

    private static void AssertSlip(string stepId, string said, string tag, string expected)
    {
        var session = AtStep(stepId);
        var turn = session.Say(said);

        Assert.True(turn.Communicated, said);
        Assert.Equal(expected, Assert.Single(turn.Errors, e => e.Tag == tag).Expected);
        Assert.NotEqual(stepId, session.Lessons.Current?.Id); // a slip: the step goes on
        Assert.Contains(session.Events.OfType<LessonEvent>(), e => e.Kind == LessonEventKind.StepDone && e.StepId == stepId && e.Detail == "with a slip");
    }

    [Theory]
    [InlineData("a1-luz", "Luz hace pan", "“hizo”")] // right Spanish with no time word: the core says nothing of the tense, the step that expects the past does
    [InlineData("a1-mar", "Mar va a la panadería", "“fue”")]
    [InlineData("a2-went", "vamos a la panadería", "“fuimos”")]
    [InlineData("a3-ate", "ellos comen pan", "“comieron”")]
    [InlineData("a4-bought", "Domingo compra madera", "“compró”")]
    public void ThePresentAtAPastStepIsAMissWithATenseRetry(string stepId, string said, string hint)
    {
        var session = AtStep(stepId);
        AssertMiss(session, said, stepId, "wrong tense", hint);
        _ = session.Say(LessonDriver.LineFor(session, session.Lessons.Current!));
        Assert.Equal(StepOutcome.Done, session.Lessons.OutcomesOf(LessonId).Single(o => o.StepId == stepId).Outcome);
    }

    [Theory]
    [InlineData("a1-luz", "ayer Luz hace pan", "hizo")] // with ayer the core flags the tense itself (conj.tense, M49): a slip, and the step goes on
    [InlineData("a1-mar", "ayer Mar va a la panadería", "fue")]
    [InlineData("a2-went", "ayer vamos a la panadería", "fuimos")]
    [InlineData("a4-bought", "ayer Domingo compra madera", "compró")]
    public void APresentWithAyerIsTheCoresTenseSlip(string stepId, string said, string expected) => AssertSlip(stepId, said, "conj.tense", expected);

    [Theory]
    [InlineData("a1-luz", "Luz hice pan", "said 1sg, expected 3sg", "“hizo”")] // a lone name before the verb may be the listener (Luz, hice pan), so the core never checks it (M59)
    [InlineData("a1-mar", "Mar fui a la panadería", "said 1sg, expected 3sg", "“fue”")]
    [InlineData("a2-went", "fui a la panadería", "said 1sg, expected 1pl", "“fuimos”")]
    [InlineData("a3-ate", "comió pan", "said 3sg, expected 3pl", "“comieron”")]
    [InlineData("a4-bought", "Domingo compré madera", "said 1sg, expected 3sg", "“compró”")]
    public void AWrongPersonWithoutAPronounIsTheLessonsPersonMissNotACoreError(string stepId, string said, string reason, string hint)
    {
        var session = AtStep(stepId);
        AssertMiss(session, said, stepId, "wrong person: " + reason, hint);
    }

    [Theory]
    [InlineData("a1-luz", "ella hice pan", "hizo")] // after a subject pronoun the core checks the person itself (conj.person): a slip
    [InlineData("a2-went", "nosotros fue a la panadería", "fuimos")] // and conj.irregular stays silent on fuimos, which is also ser's
    [InlineData("a3-ate", "ellos comió pan", "comieron")]
    [InlineData("a3-ate", "Luz y Mar comió pan", "comieron")] // two names joined by y are a plural subject to the core (M59)
    public void AWrongPersonNextToItsSubjectIsTheCoresPersonSlip(string stepId, string said, string expected) => AssertSlip(stepId, said, "conj.person", expected);

    [Theory]
    [InlineData("a1-mar", "Mar no fue a la panadería")]
    [InlineData("a1-mar", "ayer Mar no fue a la panadería")]
    [InlineData("a4-bought", "Domingo no compró madera")]
    [InlineData("a2-went", "no fuimos a la panadería")]
    public void ANoWhereTheStepExpectsTheReportIsAMissWithItsNegationRetry(string stepId, string said)
    {
        var session = AtStep(stepId);

        var turn = session.Say(said);

        Assert.True(turn.Communicated, said);
        Assert.Equal(stepId, session.Lessons.Current!.Id);
        Assert.Contains("without “no”", session.Lessons.View!.Hint, StringComparison.Ordinal);
    }

    [Fact]
    public void FuimosAndFueAreReadAsIrWithNoIrregularFormFlagged()
    {
        var session = AtStep("a2-went");
        var turn = session.Say("Fuimos al río");

        Assert.Equal(("state_action", true), (turn.Intent, turn.Communicated));
        Assert.Empty(turn.Errors); // no conj.irregular on fuimos
        Assert.Contains(turn.Words!, static w => w.Text == "fuimos" && w.Lemma == "ir" && w.Person == "1" && w.Tense == "pret");

        // «fue» is also ser's: before «al» and a place the core reads it as ir (the draft's risk), with the name as the subject.
        var mar = AtStep("a1-mar");
        var fue = mar.Say("Mar fue al río");
        Assert.Equal(("state_action", true), (fue.Intent, fue.Communicated));
        Assert.Empty(fue.Errors);
        Assert.Contains(fue.Words!, static w => w.Text == "fue" && w.Lemma == "ir" && w.Person == "3" && w.Tense == "pret");
    }

    [Theory]
    [InlineData("a0-how", "Bien, gracias.")]
    [InlineData("a1-mar", "Fue a la panadería.")]
    [InlineData("a2-bye", "Adiós.")]
    [InlineData("a3-bye", "Adiós.")]
    [InlineData("a4-bye", "Adiós.")]
    public void ABuildStepShowsOnlyTheEnglishCueUntilHelp(string stepId, string spanish)
    {
        var session = AtStep(stepId, "Sofía");

        var view = session.Lessons.View!;

        Assert.True(session.Lessons.Current!.Build);
        Assert.False(string.IsNullOrWhiteSpace(view.English));
        Assert.DoesNotContain(spanish.TrimEnd('.'), view.English, StringComparison.OrdinalIgnoreCase);
        Assert.Null(view.Hint);
        Assert.True(session.Lessons.Help());
        Assert.Contains(spanish, session.Lessons.View!.Hint, StringComparison.Ordinal);
    }

    [Fact]
    public void TheFirstStepWithNewFormsCarriesTheShortEnglishNoteAndTheRecapNamesTheLesson()
    {
        var lesson = Book.Find(LessonId)!;
        var note = lesson.Steps.Single(static s => s.Id == "a1-news").English;

        Assert.Contains("past", note, StringComparison.OrdinalIgnoreCase);
        Assert.True(note.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length <= 45, note);
        Assert.Contains("Luz hizo pan", lesson.Steps[^1].English, StringComparison.Ordinal);
    }

    [Fact]
    public void TheMayorTheSmithAndTheFisherSpeakTheLessonsLinesWithTheirOwnVoices()
    {
        var data = TestGame.Data;
        Assert.Equal(
            ("mayor", "smith", "fisher"),
            (SpeechSpeakers.OfPool("ayer-en-el-pueblo.day", data.Npcs), SpeechSpeakers.OfPool("ayer-en-el-pueblo.bye", data.Npcs), SpeechSpeakers.OfPool("ayer-en-el-pueblo.domingo", data.Npcs)));
    }
}
