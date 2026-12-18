using Vocaterra.Game.Core.Dialogue;
using Vocaterra.Game.Core.Event;
using Vocaterra.Game.Core.Input;
using Vocaterra.Game.Core.Language.Lessons;
using Vocaterra.Game.Core.Language.Words;
using Vocaterra.Game.Core.Npc;
using Vocaterra.Game.Core.Session;
using Vocaterra.Game.Core.Tests.TestSupport;

namespace Vocaterra.Game.Core.Tests.Language.Lessons;

/// <summary>
/// Lesson 1, «Hola» (Z03, D-game-38; Z04b): the shipped <c>first-words</c> through the real core, step by step: the fifteen steps, the name step that credits <c>me llamo</c> with any name and with none (and is the
/// only time the lesson asks it), the person retry for «¿cómo te llamas?», the build step «¿Qué tal?», Luna's request said fast, «otra vez, por favor» repeating it, its quiz with the English withheld until
/// it is answered, the goodbye before the gathering instructions, and the player's name filled into the help and the recap.
/// </summary>
public sealed class HolaLessonTests
{
    private const string TaskLine = "Necesito madera y fruta. ¿Me ayudas?";

    private static readonly string[] StepIds =
    [
        "h1-welcome", "h2-hello", "h3-say-hello", "h4-her-name", "h5-your-name", "h6-nice", "h7-how", "h8-ask-how", "h9-fine", "h10-fast", "h11-again", "h12-task", "h13-bye", "h14-camp", "h15-recap",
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
    public void TheLessonIsFifteenStepsInTheOrderOfThePlanAndTheLearnerSpeaksInSix()
    {
        var lesson = TestGame.NewSessionWithShippedLessons().Lessons.Book.Find("first-words")!;

        Assert.Equal(StepIds, lesson.Steps.Select(static s => s.Id));
        Assert.True(lesson.AutoStart);
        Assert.Equal(6, lesson.Steps.Count(static s => s.Type is LessonStepType.Repeat or LessonStepType.Answer));
        Assert.Equal(["h8-ask-how"], lesson.Steps.Where(static s => s.Build).Select(static s => s.Id));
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
        Assert.Equal(["Hola", "Me llamo Ana", "Bien, gracias", "¿Qué tal?", "Otra vez, por favor", "Adiós"], steps.Where(static s => s.Sent is not null).Select(static s => s.Sent)); // the name is said once (Z04b)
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
        Assert.True(turn.AnswerAccepted);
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
        Assert.False(turn.AnswerAccepted);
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

    // ---- The build steps.

    [Fact]
    public void ABuildStepShowsOnlyTheEnglishCueUntilHelp()
    {
        const string stepId = "h8-ask-how";
        const string english = "Now ask her how she is, with the words she used.";
        const string spanish = "¿Qué tal?";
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
    public void TheAskBackBuildStepIsDoneByQueTalByComoEstasAndByAndYouToo()
    {
        // «¿Y tú?» is what a speaker says back (Z04b): the core reads it as ask_wellbeing at this prompt, and so the longer «bien gracias y tú».
        foreach (var said in new[] { "qué tal", "cómo estás", "y tú", "¿y tú?" })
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
    public void AskingAgainSuppliesTheListeningQuestionOnceAtSlowSpeed()
    {
        var session = AtStep("h11-again");
        var dialogue = new DialogueModel(new InputFocus(), session.OpeningLine, session.Data, session.Phrases, session.Locale);
        dialogue.Open(session.OpenTalk("guide"), "Luna");
        var frontend = new LessonFrontend(session, dialogue, static _ => { });
        frontend.Pump();
        _ = session.Support.TakeCues();
        var before = dialogue.Lines.Count;
        _ = dialogue.Entry.Insert("otra vez por favor");

        var turn = dialogue.Submit(line => session.Say(line))!;
        frontend.Pump();
        frontend.Pump();

        Assert.Equal("h12-task", session.Lessons.Current?.Id);
        Assert.True(turn.SlowFollowUp);
        Assert.Equal([TaskLine], turn.GuideLines);
        Assert.DoesNotContain(session.Support.TakeCues(), static cue => cue.Text == TaskLine);
        Assert.Single(dialogue.Lines.Skip(before), static line => line.Text == TaskLine);
    }

    [Fact]
    public void SkippingTheRepeatStillPlaysTheListeningQuestion()
    {
        var session = AtStep("h11-again");
        _ = session.Support.TakeCues();
        _ = session.Lessons.Skip();
        Assert.Single(session.Support.TakeCues(), static cue => cue.Text == TaskLine);
    }

    [Fact]
    public void OtraVezAtStepElevenMakesLunaSayTheCampTaskOfStepTenAgain()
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
        Assert.Equal([TaskLine], again.Shown);
        Assert.Contains(GuideEvents.Repeat, again.Turn.HostEvents);
        Assert.Equal(StepOutcome.Done, again.Outcome);
        Assert.Equal("h12-task", session.Lessons.Current!.Id);
    }

    [Fact]
    public void LunaSaysGoodbyeAndHastaLuegoCountsAsAdios()
    {
        foreach (var said in new[] { "adiós", "hasta luego" })
        {
            var session = AtStep("h13-bye");
            Assert.Equal("¡Hasta luego!", session.Lessons.Current!.Line!.Text);

            var turn = session.Say(said);

            Assert.Equal("farewell", turn.Intent);
            Assert.Equal("h14-camp", session.Lessons.Current!.Id); // the controls are the last thing read before play
        }
    }

    // ---- {player}.

    [Fact]
    public void ThePlayersNameFillsTheRecapAndTheSummary()
    {
        var session = AtStep("h15-recap", "Siobhán");
        LessonDriver.AnswerChecks(session.Lessons);

        var view = session.Lessons.View!;

        Assert.StartsWith("Well done, Siobhán.", view.English, StringComparison.Ordinal);
        Assert.Contains("Me llamo Siobhán. = My name is Siobhán.", view.RecapLines);
        Assert.DoesNotContain(view.RecapLines, static l => l.StartsWith("Hola, me llamo", StringComparison.Ordinal)); // the second «Me llamo» is cut (Z04b)
        Assert.Contains("Hola. = Hello.", view.RecapLines);
        Assert.Contains("Adiós. = Goodbye.", view.RecapLines);
    }

    // ---- Luna asks for supplies.

    [Fact]
    public void LunaAsksAtNormalSpeedAndOnlyTheRightAnswerNamesTheSupplies()
    {
        var lesson = TestGame.NewSessionWithShippedLessons().Lessons.Book.Find("first-words")!;
        var fast = lesson.Steps.Single(static s => s.Id == "h10-fast");
        var quiz = lesson.Steps.Single(static s => s.Id == "h12-task");

        Assert.Equal((LessonStepType.Model, TaskLine), (fast.Type, fast.Line!.Text));
        Assert.Equal((LessonStepType.Listen, TaskLine), (quiz.Type, quiz.Line!.Text)); // the listening question shares the slow repeat
        Assert.Equal(0, quiz.Correct);
        Assert.Equal("Wood and fruit.", quiz.Options[0]);
        Assert.True(quiz.HoldEnglish);

        string[] supplies = ["wood", "fruit"];
        Assert.All(quiz.Options.Skip(1), option => Assert.DoesNotContain(supplies, word => option.Contains(word, StringComparison.OrdinalIgnoreCase)));
    }

    [Fact]
    public void LunasRequestNamesBothSuppliesRequiredBeforeHandover()
    {
        var steps = TestGame.Data.Objectives.Find("help-luna")!.Steps;

        Assert.Equal(["wood", "berry", "handover"], steps.Select(static s => s.Id));
        Assert.All(steps.Take(2), step => Assert.Contains(step.Noun, TaskLine, StringComparison.Ordinal));
    }

    [Fact]
    public void TheEnglishOfTheRequestIsNotShownUntilTheQuizIsAnswered()
    {
        // The gloss under Luna's line would answer the quiz before it is asked: it waits for the pick (listen step, holdEnglish).
        var session = AtStep("h10-fast");
        Assert.Null(session.SupportForNpcLine("guide", TaskLine)); // she speaks fast: nothing to read yet
        Assert.True(session.Lessons.Continue());

        Assert.Equal("h11-again", session.Lessons.Current!.Id);
        _ = session.Say("otra vez por favor"); // her repeat of the line is held too
        Assert.Equal("h12-task", session.Lessons.Current!.Id);
        Assert.Null(session.SupportForNpcLine("guide", TaskLine));

        Assert.True(session.Lessons.Pick(1)); // a wrong pick: still held
        Assert.Null(session.SupportForNpcLine("guide", TaskLine));
        Assert.True(session.Lessons.Pick(0));

        Assert.Equal("I need wood and fruit. Can you help me?", session.SupportForNpcLine("guide", TaskLine)); // answered: the gloss appears
    }

    [Fact]
    public void TheLessonEndsOnTheGoodbyeThenTheControlsThenTheRecapAndSaysTheNameOnce()
    {
        var lesson = TestGame.NewSessionWithShippedLessons().Lessons.Book.Find("first-words")!;

        Assert.Equal(["h13-bye", "h14-camp", "h15-recap"], lesson.Steps.Skip(12).Select(static s => s.Id));
        Assert.Equal(["h5-your-name"], lesson.Steps.Where(static s => s.Phrase is "me-llamo-player" or "hola-me-llamo-player").Select(static s => s.Id));
        Assert.Equal(["hola", "me-llamo-player", "bien-gracias", "que-tal", "otra-vez", "adios"], lesson.TaughtPhrases);
    }
}
