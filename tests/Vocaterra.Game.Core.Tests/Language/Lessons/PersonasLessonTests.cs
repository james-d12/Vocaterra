using Vocaterra.Game.Core.Event;
using Vocaterra.Game.Core.Language.Lessons;
using Vocaterra.Game.Core.Session;
using Vocaterra.Game.Core.Tests.TestSupport;
using Xunit.Abstractions;

namespace Vocaterra.Game.Core.Tests.Language.Lessons;

/// <summary>
/// Lesson 8, «Personas» (Z11, D-game-38): the learner and the villager are «nosotros» in the square (what we want, have and need, then what the learner alone has to do), then the learner goes to the
/// stall alone and asks Pablo if there is bread. Through the real core, step by step: the thirteen steps, what each said step credits, the person checks (the we-form against the I-form), the
/// shop held at the step that asks «¿Hay pan?», and the lines of the villager and the stall.
/// </summary>
public sealed class PersonasLessonTests(ITestOutputHelper output)
{
    private const string LessonId = "personas";

    private static readonly string[] StepIds =
    [
        "p1-want", "p1-have", "p2-need", "p2-must", "p3-go", "p3-walk", "p4-how", "p4-hay", "p4-bread", "p4-need", "p4-more", "p5-bye", "p5-recap",
    ];

    private static LessonBook Book => TestGame.NewSessionWithShippedLessons().Lessons.Book;

    // Gente del pueblo done in session 6 (Personas comes after it), then the talk with the villager: his lesson starts by itself. The run of the earlier lessons is played, so the learner carries what
    // they leave: no coins (the two went on the axe), two loaves and the axe.
    private static VoxelSession SessionSixAtVillager(string player = "Mateo")
    {
        var session = GenteDelPuebloLessonTests.AtStep("(after the last step)", player: player); // no step has this id: Gente del pueblo runs to its end
        Assert.Equal(LessonStatus.Completed, session.Lessons.StatusOf("gente-del-pueblo"));
        session.EndTalk();
        session.Day = 6;
        session.Sitting = 6;
        Stage.TeleportToNpc(session, "villager");
        _ = session.OpenTalkForClass("villager");
        return session;
    }

    internal static VoxelSession AtStep(string stepId, string player = "Mateo")
    {
        var session = SessionSixAtVillager(player);
        while (session.Lessons.Current is { } step && step.Id != stepId)
        {
            _ = Walk(session, step);
        }

        return session;
    }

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
    public void PersonasIsTheVillagersLessonOfSessionSixAfterGenteDelPuebloAndTheStallIsItsSecondNpc()
    {
        var lesson = Book.Find(LessonId)!;

        Assert.Equal(StepIds, lesson.Steps.Select(static s => s.Id));
        Assert.Equal(("villager", 6, false, "gente-del-pueblo", LessonLevels.A1), (lesson.Npc, lesson.Session, lesson.AutoStart, lesson.After, lesson.Level));
        Assert.Equal(["villager", "shopkeeper"], lesson.Steps.Select(lesson.NpcOf).Distinct());
        Assert.Contains("Personas", lesson.Objective, StringComparison.Ordinal);
        Assert.Equal(LessonStepType.Recap, lesson.Steps[^1].Type);
        Assert.Contains("farmer", lesson.Steps[^1].English, StringComparison.Ordinal); // the recap names León, the next class's NPC
        Assert.Equal(["p2-must", "p4-how", "p4-more", "p5-bye"], lesson.Steps.Where(static s => s.Build).Select(static s => s.Id));
        Assert.Equal(["p4-hay"], lesson.Steps.Where(static s => s.HoldShop).Select(static s => s.Id)); // the one step whose line is a question to the stall that is not a purchase
        Assert.Equal(
            ["queremos-pan-y-agua", "tenemos-fruta", "necesitamos-monedas", "tengo-que-comprar-pan", "bien-gracias", "hay-pan", "no-gracias", "adios"],
            lesson.TaughtPhrases);
        Assert.Equal(
            [["necesito-pan", "quiero-agua-por-favor"]],
            lesson.Steps.Where(static s => s.Type == LessonStepType.Review).Select(static s => s.Candidates!.Select(static c => c.Phrase).ToArray()));
        Assert.DoesNotContain(lesson.Steps, static s => s.Type is LessonStepType.Repeat or LessonStepType.Listen); // every said phrase answers a question
        foreach (var step in lesson.Steps)
        {
            if (step.Line is { } line)
            {
                Assert.Equal(lesson.NpcOf(step), line.Speaker);
            }

            foreach (var candidate in step.Candidates ?? [])
            {
                Assert.Equal(lesson.NpcOf(step), candidate.Line.Speaker);
            }
        }

        // The heard row is the stall's answer: the price is lesson 4's, and no line says what the next answer repeats.
        var row = TestGame.Data.Phrases.Find("si-hay-pan")!;
        Assert.Equal("hears", row.Says);
        Assert.Contains(lesson.Steps, s => s.Line is { } line && row.AudioLineIds.Contains(line.LineId, StringComparer.Ordinal));
        Assert.Equal("Sí, hay pan. Cuesta dos monedas.", lesson.Steps.Single(static s => s.Id == "p4-bread").Line!.Text);

        var walk = Assert.Single(lesson.Steps, static s => s.Type == LessonStepType.Do);
        Assert.Equal((WorldEvents.TalkOpened, "shopkeeper", "stall"), (walk.Event, walk.At, walk.PointPlace));
        Assert.False(string.IsNullOrWhiteSpace(walk.Hud));

        // The verbs it declares: the we-forms of querer, tener and necesitar.
        Assert.Equal(["querer", "tener", "necesitar"], lesson.TaughtVerbs.Select(static v => v.Lemma));
        Assert.All(lesson.TaughtVerbs, static v => Assert.Equal(("1", "pl"), (v.Person, v.Number)));
    }

    [Fact]
    public void TheVillagerAsksEachNosotrosQuestionAndNoLineSaysWhatTheNextAnswerRepeats()
    {
        var lesson = Book.Find(LessonId)!;
        var expected = new Dictionary<string, string>
        {
            ["p1-want"] = "¡Hola otra vez! Tú y yo vamos a comer. ¿Qué queremos?",
            ["p1-have"] = "Bien. Yo tengo fruta en casa. ¿Qué tenemos?",
            ["p2-need"] = "Pero el pan y el agua cuestan monedas. ¿Qué necesitamos?",
            ["p2-must"] = "Yo tengo que ir a casa. ¿Y tú? ¿Qué tienes que hacer?",
            ["p4-hay"] = "¿Qué buscas?",
        };

        foreach (var (id, text) in expected)
        {
            Assert.Equal(text, lesson.Steps.Single(s => s.Id == id).Line!.Text);
        }

        var session = TestGame.NewSessionWithShippedLessons();
        var said = lesson.Steps.Where(static s => s.Phrase is not null && s.Type != LessonStepType.Review).Select(s => session.Phrases.Find(s.Phrase!)!.Spanish).ToList();
        for (var i = 1; i < said.Count; i++)
        {
            Assert.DoesNotContain(Strip(said[i - 1]), Strip(said[i]), StringComparison.Ordinal);
        }

        // Owner's rule (Z04b): the heard line before a question does not hold the answer: no NPC line contains the whole phrase its step asks the learner to say («¿Qué queremos?» asks for «queremos
        // pan y agua» without saying it; the stall's answer says «hay» only after it was asked).
        foreach (var step in lesson.Steps.Where(static s => s.Type == LessonStepType.Answer))
        {
            Assert.DoesNotContain(Strip(session.Phrases.Find(step.Phrase!)!.Spanish), Strip(step.Line!.Text), StringComparison.Ordinal);
        }

        Assert.DoesNotContain("hay", lesson.Steps.Single(static s => s.Id == "p4-hay").Line!.Text, StringComparison.Ordinal);
    }

    private static string Strip(string text) => new([.. text.ToLowerInvariant().Where(char.IsLetter)]);

    [Fact]
    public void ItsSaidStepsDeclareTheirPersonAndTheSixthPersonIsTheFirstPluralInTheThreeWeSteps()
    {
        var lesson = Book.Find(LessonId)!;
        var expected = new Dictionary<string, string?>
        {
            ["queremos-pan-y-agua"] = "1pl",
            ["tenemos-fruta"] = "1pl",
            ["necesitamos-monedas"] = "1pl",
            ["tengo-que-comprar-pan"] = "1sg",
            ["bien-gracias"] = null,
            ["hay-pan"] = null,
            ["no-gracias"] = null,
            ["adios"] = null,
        };

        foreach (var step in lesson.Steps.Where(static s => s.Type is LessonStepType.Answer))
        {
            Assert.Equal(expected[step.Phrase!], step.Person);
            Assert.Equal(step.Person is not null, !string.IsNullOrWhiteSpace(step.PersonRetry));
        }
    }

    // ---- The walk

    [Theory]
    [InlineData("Mateo")]
    [InlineData("Sofía")]
    public void ThePlayerWalksTheWholeClassWithTypedAnswersAndEveryStepEndsDone(string player)
    {
        var session = SessionSixAtVillager(player);
        Assert.Equal(("p1-want", "¡Hola otra vez! Tú y yo vamos a comer. ¿Qué queremos?"), (session.Lessons.Current!.Id, session.Lessons.Current.Line!.Text));

        var done = new List<LessonDriver.Done>();
        while (session.Lessons.StatusOf(LessonId) == LessonStatus.InProgress)
        {
            var step = session.Lessons.Current!;
            if (step.Id == "p3-walk")
            {
                Assert.Equal("stall", session.Pointer!.Point);
                Assert.Equal("Walk to the stall and talk to the shopkeeper", session.Lessons.HudLine);
            }

            if (Walk(session, step) is { } d)
            {
                done.Add(d);
            }
        }

        foreach (var d in done)
        {
            output.WriteLine($"{d.Id,-10} {d.Type,-8} {d.Sent,-28} {d.Turn?.Intent,-18} {d.Outcome}");
        }

        Assert.Equal(LessonStatus.Completed, session.Lessons.StatusOf(LessonId));
        Assert.Equal(6, session.Lessons.Record.Single(static r => r.LessonId == LessonId).CompletedSession);
        Assert.All(done, static d => Assert.Equal(StepOutcome.Done, d.Outcome));
        var turns = done.Where(static d => d.Turn is not null && d.Type != "review").ToList();
        Assert.Equal(
            ["Queremos pan y agua", "Tenemos fruta", "Necesitamos monedas", "Tengo que comprar pan", "Bien, gracias", "¿Hay pan?", "No, gracias", "Adiós"],
            turns.Select(static d => d.Sent));
        Assert.Equal(
            ["state_want", "state_have", "state_want", "state_obligation", "state_wellbeing", "ask_availability", "deny", "farewell"],
            turns.Select(static d => d.Turn!.Intent));
        Assert.All(turns, static d =>
        {
            Assert.True(d.Turn!.Communicated, d.Id);
            Assert.Empty(d.Turn.Errors);
            Assert.True(d.Turn.LessonHandled, d.Id);
            Assert.Empty(d.Turn.HostEvents); // the stall sells nothing in the class, and the villager gives nothing
        });
        Assert.Equal(["villager", "villager", "villager", "villager", "shopkeeper", "shopkeeper", "shopkeeper", "shopkeeper"], turns.Select(static d => d.Turn!.Npc));
        Assert.Equal(0, session.Simulation.Inventory.Count(Vocaterra.Game.Core.Items.ItemId.Coin)); // the class changes no bag
        Assert.Null(session.Lessons.OfferFor("villager")); // the next class, ¿Cómo es?, is León's
    }

    [Fact]
    public void TheWalkOpensTheStallsPanelAndAnotherNpcsPanelDoesNotEndIt()
    {
        var session = AtStep("p3-walk");
        Assert.Equal("p3-walk", session.Lessons.Current!.Id);
        session.EndTalk();
        Assert.True(session.Lessons.Engaged);
        Stage.TeleportToNpc(session, "guide");
        _ = session.OpenTalkForClass("guide");
        Assert.Equal("p3-walk", session.Lessons.Current!.Id);
        session.EndTalk();
        Stage.TeleportToNpc(session, "shopkeeper");
        var opening = session.OpenTalkForClass("shopkeeper");
        Assert.Empty(opening.Lines); // the stall's lesson speaks first
        Assert.Equal("p4-how", session.Lessons.Current!.Id);
        Assert.Equal("shopkeeper", session.Lessons.CurrentNpc);
    }

    [Fact]
    public void ThePhraseCardsStayDownWhilePersonasRunsBecauseNoStepIsARepeat()
    {
        var session = SessionSixAtVillager();
        while (session.Lessons.Current is { } step)
        {
            Assert.Empty(session.Support.Cards);
            _ = Walk(session, step);
        }
    }

    // ---- Build steps show the English cue and none of the Spanish answer until help

    [Theory]
    [InlineData("p2-must", "Tengo que comprar pan")]
    [InlineData("p4-how", "Bien, gracias")]
    [InlineData("p4-more", "No, gracias")]
    [InlineData("p5-bye", "Adiós")]
    public void ABuildStepShowsOnlyTheEnglishCueUntilHelp(string stepId, string spanish)
    {
        var session = AtStep(stepId, player: "Sofía");

        var view = session.Lessons.View!;

        Assert.True(session.Lessons.Current!.Build);
        Assert.False(string.IsNullOrWhiteSpace(view.English));
        Assert.DoesNotContain(spanish, view.English, StringComparison.OrdinalIgnoreCase); // no Spanish answer in the cue
        Assert.Null(view.Hint);
        Assert.True(session.Lessons.Help());
        Assert.Contains(spanish, session.Lessons.View!.Hint, StringComparison.OrdinalIgnoreCase);
    }

    // ---- The person

    [Theory]
    [InlineData("p1-want", "quiero pan y agua", "queremos (we want)")]
    [InlineData("p1-have", "tengo fruta", "tenemos (we have)")]
    [InlineData("p2-need", "necesito monedas", "necesitamos (we need)")]
    [InlineData("p2-must", "tenemos que comprar pan", "tengo que")]
    public void TheWrongPersonIsTheStepsPersonRetry(string stepId, string said, string hint)
    {
        var session = AtStep(stepId, player: "Sofía");

        var turn = session.Say(said);

        Assert.True(turn.Communicated, said);
        Assert.Equal(stepId, session.Lessons.Current!.Id);
        Assert.Contains(hint, session.Lessons.View!.Hint, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("p1-want", "nosotros quiere pan y agua", "queremos")]
    [InlineData("p1-have", "nosotros tiene fruta", "tenemos")]
    [InlineData("p2-need", "nosotros necesita monedas", "necesitamos")]
    public void ANosotrosWithTheWrongEndingIsAConjugationSlipTheCoreFlags(string stepId, string said, string expected)
    {
        var session = AtStep(stepId);

        var turn = session.Say(said);

        Assert.True(turn.Communicated, said);
        Assert.Equal(expected, Assert.Single(turn.Errors, static e => e.Tag == "conj.person").Expected);
    }

    [Theory]
    [InlineData("p1-want", "nosotros queremos pan y agua")]
    [InlineData("p1-want", "queremos pan")]
    [InlineData("p1-have", "tenemos una fruta")]
    [InlineData("p2-need", "nosotros necesitamos monedas")]
    [InlineData("p2-must", "yo tengo que comprar pan")]
    public void TheVariantsOfTheSaidPhrasesAreAcceptedAndCredit(string stepId, string said)
    {
        var session = AtStep(stepId);

        var turn = session.Say(said);

        Assert.True(turn.LessonHandled, said);
        Assert.NotEqual(stepId, session.Lessons.Current?.Id);
        Assert.Empty(turn.Errors);
    }

    // ---- The stall

    [Fact]
    public void TheStallAnswersTheQuestionWithBreadAndItsPriceAndSellsNothing()
    {
        var session = AtStep("p4-hay");
        session.Simulation.GrantItems(Vocaterra.Game.Core.Items.ItemId.Coin, 4);

        var turn = session.Say("¿Hay pan?");

        Assert.Equal("ask_availability", turn.Intent);
        Assert.Empty(turn.HostEvents);
        Assert.Equal("p4-bread", session.Lessons.Current!.Id);
        Assert.Equal("Sí, hay pan. Cuesta dos monedas.", session.Lessons.Current.Line!.Text);
        Assert.Equal(4, session.Simulation.Inventory.Count(Vocaterra.Game.Core.Items.ItemId.Coin));
    }
}
