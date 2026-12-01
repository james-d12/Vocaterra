using Vocaterra.Game.Core.Event;
using Vocaterra.Game.Core.Language.Lessons;
using Vocaterra.Game.Core.Language.Words;
using Vocaterra.Game.Core.Npc;
using Vocaterra.Game.Core.Session;
using Vocaterra.Game.Core.Tests.TestSupport;

namespace Vocaterra.Game.Core.Tests.Language.Lessons;

/// <summary>
/// Lesson 1, «Hola» (Z03, D-game-38): the shipped <c>first-words</c> through the real core, step by step: the sixteen steps, the name step that credits <c>me llamo</c> with any name and with none, the person retry
/// for «¿cómo te llamas?», the joined step «Hola, me llamo …», the two build steps, «otra vez, por favor» repeating the longer line before it, and the player's name filled into the help and the recap.
/// </summary>
public sealed class HolaLessonTests
{
    private const string LongLine = "Aquí todos hablamos español, y tú también vas a hablar español.";

    private static readonly string[] StepIds =
    [
        "h1-welcome", "h2-hello", "h3-say-hello", "h4-her-name", "h5-your-name", "h6-nice", "h7-how", "h8-ask-how", "h9-fine", "h10-long", "h11-again", "h12-task", "h13-camp", "h14-introduce", "h15-bye", "h16-recap",
    ];

    private static VoxelSession AtGuide(string player)
    {
        var session = new VoxelSession(TestGame.Data.ForPlayer(player), TestGame.Seed, GuideSession.DefaultStartedAt, TestGame.Route(), CreditRules.FullTyped);
        Stage.TeleportToNpc(session, "guide");
        _ = session.OpenTalkForClass("guide");
        Assert.Equal("first-words", session.Lessons.Active?.Id);
        return session;
    }

    // The lesson as a learner who gets everything right plays it, up to (not including) the step.
    internal static VoxelSession AtStep(string stepId, string player = "Ana")
    {
        var session = AtGuide(player);
        while (session.Lessons.Current is { } step && step.Id != stepId)
        {
            _ = LessonDriver.DoStep(session);
        }

        Assert.Equal(stepId, session.Lessons.Current?.Id);
        return session;
    }

    [Fact]
    public void TheLessonIsSixteenStepsInTheOrderOfThePlanAndTheLearnerSpeaksInSeven()
    {
        var lesson = TestGame.NewSessionWithShippedLessons().Lessons.Book.Find("first-words")!;

        Assert.Equal(StepIds, lesson.Steps.Select(static s => s.Id));
        Assert.True(lesson.AutoStart);
        Assert.Equal(7, lesson.Steps.Count(static s => s.Type is LessonStepType.Repeat or LessonStepType.Answer));
        Assert.Equal(["h8-ask-how", "h14-introduce"], lesson.Steps.Where(static s => s.Build).Select(static s => s.Id));
        Assert.Equal("1sg", lesson.Steps.Single(static s => s.Id == "h5-your-name").Person);
    }

    [Fact]
    public void ThePlayerWalksTheWholeLessonWithTypedAnswersAndEveryStepEndsDone()
    {
        var session = AtGuide("Ana");

        var steps = LessonDriver.CompleteAll(session);

        Assert.Equal(StepIds, steps.Select(static s => s.Id));
        Assert.All(steps, static s => Assert.Equal(StepOutcome.Done, s.Outcome));
        Assert.Equal("Me llamo Ana", steps.Single(static s => s.Id == "h5-your-name").Sent); // the phrase's Spanish with the name filled in
        Assert.Equal("Hola, me llamo Ana", steps.Single(static s => s.Id == "h14-introduce").Sent);
    }

    // ---- The name step.

    [Theory]
    [InlineData("me llamo ana")] // the chosen name
    [InlineData("me llamo siobhan")] // another name, a name the model would not know: a name is never wrong
    [InlineData("me llamo")] // the name lost
    [InlineData("me llamo [unk]")] // the name lost to the recognizer's [unk]
    public void TheNameStepCreditsMeLlamoWithAnyNameAndWithNone(string said)
    {
        var session = AtStep("h5-your-name");

        var turn = session.Say(said);

        Assert.Equal("ask_name", turn.Intent);
        Assert.Equal("h6-nice", session.Lessons.Current!.Id);
        Assert.Contains(("h5-your-name", StepOutcome.Done), session.Lessons.OutcomesOf("first-words").Select(static o => (o.StepId, o.Outcome)));
        Assert.Contains(session.Events.OfType<PhraseUse>(), static u => u.PhraseId == "me-llamo-player" && u.Correct); // the use is counted, whatever the name
    }

    [Fact]
    public void ComoTeLlamasAtTheNameStepIsTheWrongPersonAndGetsThePersonRetry()
    {
        var session = AtStep("h5-your-name");

        var turn = session.Say("¿cómo te llamas?");

        Assert.Equal("ask_name", turn.Intent);
        Assert.Equal("h5-your-name", session.Lessons.Current!.Id); // not credited
        Assert.Equal("She asked about you. Say me llamo (I am called), and then your name.", session.Lessons.View!.Hint);
    }

    [Fact]
    public void TheNameStepAsksForTheNameInEnglishAndNeverQuotesTheSpanish()
    {
        var session = AtStep("h5-your-name", "Siobhán");

        var view = session.Lessons.View!;

        Assert.Equal("She asks your name. Tell her: “My name is Siobhán.”", view.English);
        Assert.DoesNotContain("llamo", view.English, StringComparison.OrdinalIgnoreCase);
        Assert.Equal("¿Cómo te llamas?", session.Lessons.Current!.Line!.Text); // Luna's question
        Assert.True(session.Lessons.Help());
        Assert.Equal("Say: Me llamo Siobhán. It means my name is Siobhán. Any name is fine.", session.Lessons.View!.Hint);
    }

    // ---- The joined step.

    [Theory]
    [InlineData("hola me llamo ana")]
    [InlineData("hola, me llamo siobhan")]
    [InlineData("hola me llamo")]
    [InlineData("hola me llamo [unk]")] // the name lost to the recognizer
    public void TheJoinedStepCreditsAGreetingThenMeLlamo(string said)
    {
        var session = AtStep("h14-introduce");

        var turn = session.Say(said);

        Assert.Equal("ask_name", turn.Intent); // read through Greeting.Rest: the words after the greeting answer
        Assert.Contains(("h14-introduce", StepOutcome.Done), session.Lessons.OutcomesOf("first-words").Select(static o => (o.StepId, o.Outcome)));
        Assert.Equal("h15-bye", session.Lessons.Current!.Id);
    }

    [Fact]
    public void ABareHolaAtTheJoinedStepGetsTheRetry()
    {
        var session = AtStep("h14-introduce");

        var turn = session.Say("hola");

        Assert.Equal("greet", turn.Intent);
        Assert.Equal("h14-introduce", session.Lessons.Current!.Id);
        Assert.Equal("Not quite. Say hello, and then your name: hola, me llamo, and your name.", session.Lessons.View!.Hint);
    }

    // ---- The build steps.

    [Theory]
    [InlineData("h8-ask-how", "Now ask her how she is, with the words she used.", "¿Qué tal?")]
    [InlineData("h14-introduce", "In the village people will want to meet you. Say hello and your name in one go.", "Hola, me llamo Ana.")]
    public void ABuildStepShowsOnlyTheEnglishCueUntilHelp(string stepId, string english, string spanish)
    {
        var session = AtStep(stepId);

        var view = session.Lessons.View!;

        Assert.Equal(english, view.English);
        Assert.Null(view.Spanish);
        Assert.Null(view.Hint);
        Assert.False(session.Lessons.Focus!.Card); // the support card would show the phrase
        Assert.True(session.Lessons.Help());
        Assert.Equal(spanish, session.Lessons.View!.Spanish);
    }

    [Fact]
    public void TheAskBackBuildStepIsDoneByQueTalAndByComoEstas()
    {
        foreach (var said in new[] { "qué tal", "cómo estás" })
        {
            var session = AtStep("h8-ask-how");

            var turn = session.Say(said);

            Assert.Equal("ask_wellbeing", turn.Intent);
            Assert.Equal("h9-fine", session.Lessons.Current!.Id);
        }
    }

    [Fact]
    public void ThePlayersAnswerToHowAreYouIsTakenInTheShortAndTheLongForm()
    {
        foreach (var said in new[] { "bien gracias", "muy bien gracias", "bien", "estoy bien" })
        {
            var session = AtStep("h7-how");

            var turn = session.Say(said);

            Assert.Equal("state_wellbeing", turn.Intent);
            Assert.Equal("h8-ask-how", session.Lessons.Current!.Id);
        }
    }

    // ---- Otra vez.

    [Fact]
    public void OtraVezAtStepElevenMakesLunaSayTheLongLineOfStepTenAgain()
    {
        var session = AtGuide("Ana");
        LessonDriver.Done again = null!;
        while (session.Lessons.Current is { } step)
        {
            var done = LessonDriver.DoStep(session);
            if (step.Id == "h11-again")
            {
                again = done;
                break;
            }
        }

        Assert.Equal("Otra vez, por favor", again.Sent);
        Assert.Equal("ask_repeat", again.Turn!.Intent);
        Assert.Equal([LongLine], again.Shown);
        Assert.Contains(GuideEvents.Repeat, again.Turn.HostEvents);
        Assert.Equal(StepOutcome.Done, again.Outcome);
        Assert.Equal("h12-task", session.Lessons.Current!.Id);
    }

    [Fact]
    public void LunaSaysGoodbyeAndHastaLuegoCountsAsAdios()
    {
        foreach (var said in new[] { "adiós", "hasta luego" })
        {
            var session = AtStep("h15-bye");
            Assert.Equal("¡Hasta luego!", session.Lessons.Current!.Line!.Text);

            var turn = session.Say(said);

            Assert.Equal("farewell", turn.Intent);
            Assert.Equal("h16-recap", session.Lessons.Current!.Id);
        }
    }

    // ---- {player}.

    [Fact]
    public void ThePlayersNameFillsTheRecapAndTheSummary()
    {
        var session = AtStep("h16-recap", "Siobhán");

        var view = session.Lessons.View!;

        Assert.StartsWith("Well done, Siobhán.", view.English, StringComparison.Ordinal);
        Assert.Contains("Me llamo Siobhán. = My name is Siobhán.", view.RecapLines);
        Assert.Contains("Hola, me llamo Siobhán. = Hello, my name is Siobhán.", view.RecapLines);
        Assert.Contains("Hola. = Hello.", view.RecapLines);
        Assert.Contains("Adiós. = Goodbye.", view.RecapLines);
    }
}
