using Vocaterra.Game.Core.Content;
using Vocaterra.Game.Core.Event;
using Vocaterra.Game.Core.Language.Lessons;
using Vocaterra.Game.Core.Session;
using Vocaterra.Game.Core.Tests.TestSupport;
using Xunit.Abstractions;

namespace Vocaterra.Game.Core.Tests.Language.Lessons;

/// <summary>
/// Lesson 10, «Ayer» (Z12, D-game-38): the mayor in the square, the first lesson in the past. He tells his yesterday in natural Spanish (heard only: «quería», «tenía»), and the learner says
/// what they did, each report true after lessons 4 to 9: bought bread (compré), went to the bakery (fui), ate an apple (comí), had to go (tuve que, built on lesson 8's «tengo que»). Through the
/// real core, step by step: the eleven steps, the mayor's lines, the tense and person checks, the build steps, the credits with a typed name and the recap.
/// </summary>
public sealed class AyerLessonTests(ITestOutputHelper output)
{
    private const string LessonId = "ayer";

    private static readonly string[] StepIds =
    [
        "y1-how", "y1-review", "y2-model", "y2-bought", "y2-more", "y2-where", "y3-ate", "y4-why", "y4-day", "y5-review", "y5-bye", "y5-recap",
    ];

    private static LessonBook Book => TestGame.NewSessionWithShippedLessons().Lessons.Book;

    // ¿Cómo es? done in session 7, then the talk with the mayor in session 8: the lesson is on offer and runs as a class.
    private static VoxelSession SessionEightAtVillager(string player = "Mateo")
    {
        var session = ComoEsLessonTests.AtStep("(after the last step)", player: player);
        Assert.Equal(LessonStatus.Completed, session.Lessons.StatusOf("como-es"));
        session.EndTalk();
        session.Day = 8;
        session.Sitting = 8;
        Stage.TeleportToNpc(session, "mayor");
        _ = session.OpenTalkForClass("mayor");
        Assert.Equal(LessonId, session.Lessons.Active?.Id);
        return session;
    }

    private static VoxelSession AtStep(string stepId, string player = "Mateo")
    {
        var session = SessionEightAtVillager(player);
        while (session.Lessons.Current is { } step && step.Id != stepId)
        {
            _ = LessonDriver.DoStep(session);
        }

        return session;
    }

    [Fact]
    public void AyerIsTheVillagersA2LessonOfSessionEightAfterComoEs()
    {
        var lesson = Book.Find(LessonId)!;

        Assert.Equal(StepIds, lesson.Steps.Select(static s => s.Id));
        Assert.Equal(("mayor", 8, false, "como-es", LessonLevels.A2), (lesson.Npc, lesson.Session, lesson.AutoStart, lesson.After, lesson.Level));
        Assert.Equal(LessonStepType.Recap, lesson.Steps[^1].Type);
        Assert.Equal(["ayer-compre-pan", "compre-agua", "ayer-fui-a-la-panaderia", "ayer-comi-una-manzana", "ayer-tuve-que-ir", "ayer-fui-y-compre-pan", "adios"], lesson.TaughtPhrases.Where(static p => p != "bien-gracias"));
        Assert.Equal(["y1-how", "y2-more", "y4-why", "y4-day", "y5-bye"], lesson.Steps.Where(static s => s.Build).Select(static s => s.Id)); // the first three past phrases are new: shown with their Spanish; y2-more recombines compré and agua (Z14)
        Assert.Equal(
            ["comprar 1 sg pret", "ir 1 sg pret", "comer 1 sg pret", "tener 1 sg pret"],
            lesson.TaughtVerbs.Select(static v => $"{v.Lemma} {v.Person} {v.Number} {v.Tense}"));
        Assert.Equal(
            [["necesito-pan", "tengo-madera", "quiero-agua-por-favor"], ["voy-a-comprar-pan", "tengo-que-comprar-pan"]],
            lesson.Steps.Where(static s => s.Type == LessonStepType.Review).Select(static s => s.Candidates!.Select(static c => c.Phrase).ToArray()));
        Assert.All(lesson.Steps.Where(static s => s.Line is not null), static s => Assert.Equal("mayor", s.Line!.Speaker));
        Assert.Empty(GameDataValidator.Validate(TestGame.Data));
    }

    [Fact]
    public void TheVillagerTellsHisYesterdayInNaturalSpanishAndAsksEachLine()
    {
        var lesson = Book.Find(LessonId)!;
        var expected = new Dictionary<string, string>
        {
            ["y1-how"] = "¡Hola! ¿Qué tal?",
            ["y2-model"] = "Ayer compré pan.",
            ["y2-bought"] = "¿Y tú? ¿Qué compraste ayer?",
            ["y2-more"] = "¿Y qué más compraste?",
            ["y2-where"] = "¿Adónde fuiste ayer?",
            ["y3-ate"] = "¿Y qué comiste ayer?",
            ["y4-why"] = "¿Y qué tuviste que hacer ayer?",
            ["y4-day"] = "Dime, ¿qué hiciste ayer?",
        };

        Assert.Equal(expected, lesson.Steps.Where(static s => s.Type is LessonStepType.Answer or LessonStepType.Model && s.Id != "y5-bye").ToDictionary(static s => s.Id, static s => s.Line!.Text));
        Assert.Contains(lesson.Steps, static s => s.Id == "y2-model" && s.Type == LessonStepType.Model);

        // Natural Spanish (owner, 2026-12-07): no preterite of a state in what he says or the learner is taught, and no «necesité».
        var all = string.Join(' ', lesson.Steps.Where(static s => s.Type is LessonStepType.Answer or LessonStepType.Model).Select(static s => s.Line!.Text));
        Assert.DoesNotContain("quise", all, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("necesit", all.Replace("necesito", string.Empty, StringComparison.Ordinal), StringComparison.OrdinalIgnoreCase);

        // Owner's rule (Z04b): no said line is contained in the next.
        var session = TestGame.NewSessionWithShippedLessons();
        var said = lesson.Steps.Where(static s => s.Phrase is not null && s.Type != LessonStepType.Review).Select(s => session.Phrases.Find(s.Phrase!)!.Spanish).ToList();
        Assert.Equal("Ayer tuve que ir a la panadería.", session.Phrases.Find("ayer-tuve-que-ir")!.Spanish);
        for (var i = 1; i < said.Count; i++)
        {
            Assert.DoesNotContain(Strip(said[i - 1]), Strip(said[i]), StringComparison.Ordinal);
        }
    }

    private static string Strip(string text) => new([.. text.ToLowerInvariant().Where(char.IsLetter)]);

    [Fact]
    public void EachPastAnswerStepDeclaresThePersonAndThePreteriteTense()
    {
        var lesson = Book.Find(LessonId)!;
        var pret = lesson.Steps.Where(static s => s.Type == LessonStepType.Answer && s.Phrase is not ("bien-gracias" or "adios")).ToList();

        Assert.Equal(["y2-bought", "y2-more", "y2-where", "y3-ate", "y4-why", "y4-day"], pret.Select(static s => s.Id));
        Assert.All(pret, static s =>
        {
            Assert.Equal(("1sg", "pret"), (s.Person, s.Tense));
            Assert.False(string.IsNullOrWhiteSpace(s.PersonRetry), s.Id);
            Assert.False(string.IsNullOrWhiteSpace(s.TenseRetry), s.Id);
        });
        Assert.All(lesson.Steps.Where(static s => s.Phrase is "bien-gracias" or "adios"), static s => Assert.Null(s.Tense));
    }

    [Fact]
    public void TheClassIsNotOfferedBeforeComoEsIsDoneNorBeforeSessionEight()
    {
        var early = TestGame.NewSessionWithShippedLessons();
        early.Day = 8;
        early.Sitting = 8;
        Assert.Null(early.Lessons.OfferFor("mayor")); // session 8 reached without ¿Cómo es?: Ayer waits for it (after)
        Assert.Equal(LessonStatus.NotStarted, early.Lessons.StatusOf(LessonId));

        var session = SessionEightAtVillager();
        Assert.Equal(LessonId, session.Lessons.Active!.Id);
        Assert.True(session.Lessons.Engaged);
    }

    [Theory]
    [InlineData("Mateo")]
    [InlineData("Sofía")]
    public void ThePlayerWalksTheWholeClassWithTypedAnswersAndEveryStepEndsDone(string player)
    {
        var session = SessionEightAtVillager(player);
        var done = new List<LessonDriver.Done>();
        while (session.Lessons.StatusOf(LessonId) == LessonStatus.InProgress)
        {
            done.Add(LessonDriver.DoStep(session));
        }

        foreach (var d in done)
        {
            output.WriteLine($"{d.Id,-10} {d.Type,-8} {d.Sent,-40} {d.Turn?.Intent,-16} {d.Outcome}");
        }

        Assert.Equal(LessonStatus.Completed, session.Lessons.StatusOf(LessonId));
        Assert.Equal(8, session.Lessons.Record.Single(static r => r.LessonId == LessonId).CompletedSession);
        Assert.All(done, static d => Assert.Equal(StepOutcome.Done, d.Outcome));

        var turns = done.Where(static d => d.Turn is not null && d.Type != "review").ToList();
        Assert.Equal(
            ["Bien, gracias", "Ayer compré pan", "Compré agua", "Ayer fui a la panadería", "Ayer comí una manzana", "Ayer tuve que ir a la panadería", "Ayer fui a la panadería y compré pan", "Adiós"],
            turns.Select(static d => d.Sent));
        Assert.Equal(["state_wellbeing", "state_action", "state_action", "state_action", "state_action", "state_obligation", "state_action", "farewell"], turns.Select(static d => d.Turn!.Intent));
        Assert.All(turns, static d =>
        {
            Assert.True(d.Turn!.Communicated, d.Id);
            Assert.Empty(d.Turn.Errors);
            Assert.True(d.Turn.LessonHandled, d.Id);
            Assert.Equal("mayor", d.Turn.Npc);
        });

        foreach (var phrase in new[] { "ayer-compre-pan", "compre-agua", "ayer-fui-a-la-panaderia", "ayer-comi-una-manzana", "ayer-tuve-que-ir", "ayer-fui-y-compre-pan" })
        {
            Assert.True(session.PhraseProgress.RecordOf(phrase).CreditedUses >= 1, phrase);
        }
    }

    [Theory]
    [InlineData("y2-bought", "ayer compré pan", "gracias", "y2-more")]
    [InlineData("y2-bought", "compré pan", "hola", "y2-more")]
    [InlineData("y2-where", "ayer fui a la panadería", "gracias", "y3-ate")]
    [InlineData("y3-ate", "ayer comí una manzana", "hola", "y4-why")]
    [InlineData("y4-why", "ayer tuve que ir a la panadería", "gracias", "y4-day")]
    [InlineData("y4-why", "tuve que ir a la panadería", "hola", "y4-day")]
    [InlineData("y4-day", "ayer fui a la panadería y compré pan", "gracias", "y5-review")]
    public void EachSaidStepCreditsItsPhraseAndMissesAnotherIntent(string stepId, string right, string wrong, string next)
    {
        var session = AtStep(stepId, "Sofía");
        _ = session.Say(wrong);
        Assert.Equal(stepId, session.Lessons.Current!.Id);

        _ = session.Say(right);

        Assert.True(session.Lessons.Current!.Id == next || next == "y5-review", session.Lessons.Current.Id);
        Assert.Contains((stepId, StepOutcome.Done), session.Lessons.OutcomesOf(LessonId).Select(static o => (o.StepId, o.Outcome)));
    }

    [Theory]
    [InlineData("y2-bought", "compro pan", "compré")]
    [InlineData("y2-where", "voy a la panadería", "fui")]
    [InlineData("y3-ate", "como una manzana", "comí")]
    [InlineData("y4-why", "tengo que ir a la panadería", "tuve")]
    public void ThePresentWhereThePastIsExpectedIsAMissWithATenseRetry(string stepId, string said, string form)
    {
        var session = AtStep(stepId);
        var attempts = session.Lessons.Attempts;

        var turn = session.Say(said);

        Assert.True(turn.Communicated, said);
        Assert.Equal(stepId, session.Lessons.Current!.Id);
        Assert.Equal(attempts + 1, session.Lessons.Attempts);
        Assert.Contains(form, session.Lessons.View!.Hint, StringComparison.Ordinal);
        Assert.Contains(session.Events.OfType<LessonEvent>(), static e => e.Kind == LessonEventKind.Retry && e.Detail!.StartsWith("wrong tense", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("y2-bought", "ayer compro pan")]
    [InlineData("y3-ate", "ayer como una manzana")]
    [InlineData("y4-why", "ayer tengo que ir a la panadería")]
    public void ATimeWordNextToThePresentIsTheCoresTenseSlipAndTheStepGoesOn(string stepId, string said)
    {
        var session = AtStep(stepId);

        var turn = session.Say(said);

        Assert.True(turn.Communicated, said);
        Assert.Contains(turn.Errors, static e => e.Tag == "conj.tense");
        Assert.NotEqual(stepId, session.Lessons.Current!.Id);
    }

    [Theory]
    [InlineData("y2-bought", "ayer compraste pan", "compré")]
    [InlineData("y2-where", "ayer fuiste a la panadería", "fui")]
    [InlineData("y3-ate", "ayer comiste una manzana", "comí")]
    [InlineData("y4-why", "ayer tuviste que ir a la panadería", "tuve")]
    public void TheWrongPersonIsTheStepsPersonRetry(string stepId, string said, string form)
    {
        var session = AtStep(stepId);

        var turn = session.Say(said);

        Assert.True(turn.Communicated, said);
        Assert.Equal(stepId, session.Lessons.Current!.Id);
        Assert.Contains(form, session.Lessons.View!.Hint, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("y2-bought", "ayer no compré pan")]
    [InlineData("y2-where", "ayer no fui a la panadería")]
    [InlineData("y3-ate", "ayer no comí una manzana")]
    public void ANoWhereTheStepExpectsTheReportIsAMissWithItsNegationRetry(string stepId, string said)
    {
        var session = AtStep(stepId);

        var turn = session.Say(said);

        Assert.True(turn.Communicated, said);
        Assert.Equal(stepId, session.Lessons.Current!.Id);
        Assert.Contains("without “no”", session.Lessons.View!.Hint, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("y1-how", "Bien, gracias.")]
    [InlineData("y4-why", "Ayer tuve que ir a la panadería.")]
    [InlineData("y4-day", "Ayer fui a la panadería y compré pan.")]
    [InlineData("y5-bye", "Adiós.")]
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
    public void TheFirstPastStepCarriesTheShortEnglishNoteAndTheRecapNamesTheLesson()
    {
        var lesson = Book.Find(LessonId)!;
        var note = lesson.Steps.Single(static s => s.Id == "y2-model").English;

        Assert.Contains("past", note, StringComparison.OrdinalIgnoreCase);
        Assert.True(note.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length <= 45, note);
        Assert.Contains("ayer", lesson.Steps[^1].English, StringComparison.OrdinalIgnoreCase);
    }

    // ---- General behaviour of the form checks, kept from the retired TenseLessonTests (Z16)

    private static IEnumerable<PhraseUse> Uses(VoxelSession session, string phrase) =>
        session.Events.OfType<PhraseUse>().Where(e => e.PhraseId == phrase);

    [Fact]
    public void AWrongTenseMissIsNotCreditedAsAUseOfThePhraseAndTheRightAnswerIs()
    {
        var session = AtStep("y2-bought");
        var before = Uses(session, "ayer-compre-pan").Count();
        var progressBefore = session.PhraseProgress.RecordOf("ayer-compre-pan");

        _ = session.Say("compro pan");

        Assert.Equal("y2-bought", session.Lessons.Current!.Id); // a miss
        Assert.Equal(before, Uses(session, "ayer-compre-pan").Count());
        Assert.Equal(progressBefore, session.PhraseProgress.RecordOf("ayer-compre-pan")); // the phrase's progress did not move

        _ = session.Say("Ayer compré pan");

        Assert.Equal(before + 1, Uses(session, "ayer-compre-pan").Count());
    }

    [Fact]
    public void ASlipTheCoreFlagsIsStillAUseOfThePhraseButNotACorrectOne()
    {
        var session = AtStep("y2-bought");

        _ = session.Say("ayer compro pan");

        var use = Assert.Single(Uses(session, "ayer-compre-pan"));
        Assert.False(use.Correct);
    }

    [Fact]
    public void AnAnswerOutsideAnyLessonStepIsNeverHeldBack()
    {
        var session = AtStep("y2-bought");
        session.EndTalk();
        Stage.TeleportToNpc(session, "shopkeeper");
        _ = session.OpenTalkForClass("shopkeeper");

        var before = Uses(session, "pedir-agua").Count();
        _ = session.Say("quiero agua, por favor");

        Assert.Equal(before + 1, Uses(session, "pedir-agua").Count());
    }

    [Fact]
    public void TheTenseOfAStepMustBeOneTheGameKnows()
    {
        static string Lesson(string step) =>
            "{ \"schemaVersion\": 1, \"lessons\": [ { \"id\": \"t\", \"npc\": \"guide\", \"level\": \"a1\", \"title\": \"T\", \"english\": \"E\", \"steps\": [ " + step + " ] } ] }";
        const string Say = "{ \"id\": \"a\", \"type\": \"repeat\", \"phrase\": \"voy-a-comprar-pan\", \"prompt\": \"el-pueblo.plan_there\", \"english\": \"E\", ";

        Assert.Equal("ir-a", Assert.Single(TestGame.Lessons(Lesson(Say + "\"tense\": \"ir-a\" }")).Lessons).Steps[0].Tense);
        Assert.Contains("tense", Assert.Throws<InvalidDataException>(() => TestGame.Lessons(Lesson(Say + "\"tense\": \"future\" }"))).Message, StringComparison.Ordinal);
        Assert.Contains("tense", Assert.Throws<InvalidDataException>(() => TestGame.Lessons(Lesson("{ \"id\": \"a\", \"type\": \"explain\", \"english\": \"E\", \"tense\": \"pres\" }"))).Message, StringComparison.Ordinal);
    }
}
