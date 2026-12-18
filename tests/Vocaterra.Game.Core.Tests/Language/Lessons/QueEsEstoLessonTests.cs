using Vocaterra.Game.Core.Event;
using Vocaterra.Game.Core.Language.Lessons;
using Vocaterra.Game.Core.Language.Words;
using Vocaterra.Game.Core.Session;
using Vocaterra.Game.Core.Tests.TestSupport;

namespace Vocaterra.Game.Core.Tests.Language.Lessons;

/// <summary>
/// Lesson 2, «¿Qué es esto?» (Z04, D-game-38; Z04b): Luna's first class, <c>first-class</c>, through the real core, step by step: the eighteen steps, what each said step credits and what it does not, the six build steps,
/// the warm-up that asks Luna «¿Qué tal?» back (she is not asked her name again), the person retry for «¿Quieres agua?» answered with <c>quieres</c>, the bare «sí» that is not a wish, and the recap.
/// </summary>
public sealed class QueEsEstoLessonTests
{
    private static readonly string[] StepIds =
    [
        "q0-how", "q0-ask", "q0-fine", "q1-ask", "q1-wood", "q1-ask-again", "q1-water", "q2-name-wood", "q2-name-water", "q3-dont-know", "q3-fruit", "q4-yes", "q4-no", "q5-want-water", "q5-want-wood", "q5-no-thanks",
        "q6-what", "q7-recap",
    ];

    // The introduction done, then Luna's first class taken from her offer.
    private static VoxelSession AtClass(string player)
    {
        var session = new VoxelSession(TestGame.Data.ForPlayer(player), TestGame.Seed, GuideSession.DefaultStartedAt, TestGame.Route(), CreditRules.FullTyped);
        session.Lessons.CountAsCompleted("first-words", 1);
        session.SkipToEnding();
        session.Day = 2;
        Stage.TeleportToNpc(session, "guide");
        _ = session.OpenTalkForClass("guide");
        Assert.Equal("first-class", session.Lessons.Active?.Id);
        return session;
    }

    // The class as a learner who gets everything right plays it, up to (not including) the step.
    internal static VoxelSession AtStep(string stepId, string player = "Ana")
    {
        var session = AtClass(player);
        while (session.Lessons.Current is { } step && step.Id != stepId)
        {
            _ = LessonDriver.DoStep(session);
        }

        Assert.Equal(stepId, session.Lessons.Current?.Id);
        return session;
    }

    [Fact]
    public void TheClassIsEighteenStepsInTheOrderOfThePlanAndTheLearnerSpeaksInThirteen()
    {
        var lesson = TestGame.NewSessionWithShippedLessons().Lessons.Book.Find("first-class")!;

        Assert.Equal(StepIds, lesson.Steps.Select(static s => s.Id));
        Assert.False(lesson.AutoStart);
        Assert.Equal("first-words", lesson.After);
        Assert.Equal(13, lesson.Steps.Count(static s => s.Type is LessonStepType.Repeat or LessonStepType.Answer));
        Assert.Equal(["q0-ask", "q1-ask-again", "q2-name-water", "q5-want-wood", "q5-no-thanks", "q6-what"], lesson.Steps.Where(static s => s.Build).Select(static s => s.Id));
        Assert.Equal(["q5-want-water", "q5-want-wood", "q6-what"], lesson.Steps.Where(static s => s.Person == "1sg").Select(static s => s.Id));
        Assert.Equal(["querer 1 sg pres"], lesson.TaughtVerbs.Select(static v => $"{v.Lemma} {v.Person} {v.Number} {v.Tense}"));
    }

    [Fact]
    public void ThePlayerWalksTheWholeClassWithTypedAnswersAndEveryStepEndsDone()
    {
        var session = AtClass("Ana");

        var steps = LessonDriver.CompleteAll(session, "first-class");

        Assert.Equal(StepIds, steps.Select(static s => s.Id));
        Assert.All(steps, static s => Assert.Equal(StepOutcome.Done, s.Outcome));
        Assert.Equal(
            ["Bien, gracias", "¿Qué tal?", "¿Qué es esto?", "¿Qué es esto?", "Es madera", "Es agua", "No sé", "Sí", "No", "Sí, quiero agua", "Sí, quiero madera, por favor", "No, gracias", "Quiero agua, por favor"],
            steps.Where(static s => s.Sent is not null).Select(static s => s.Sent));
        Assert.Equal(["state_wellbeing", "ask_wellbeing", "ask_what", "ask_what", "name_object", "name_object", "dont_know", "confirm", "deny", "state_want", "state_want", "deny", "state_want"], steps.Where(static s => s.Turn is not null).Select(static s => s.Turn!.Intent));
        Assert.Equal("tengo-y-necesito", session.Lessons.OfferFor("guide")?.LessonId); // her second class is next (Z04)
    }

    // ---- What each said step credits, and what it does not.

    [Theory]
    [InlineData("q0-how", "bien gracias", "hola", "q0-ask")]
    [InlineData("q0-ask", "qué tal", "hola", "q0-fine")]
    [InlineData("q0-ask", "cómo estás", "adiós", "q0-fine")]
    [InlineData("q1-ask", "qué es esto", "hola", "q1-wood")]
    [InlineData("q1-ask-again", "qué es eso", "adiós", "q1-water")]
    [InlineData("q2-name-wood", "es madera", "hola", "q2-name-water")]
    [InlineData("q2-name-wood", "esto es madera", "adiós", "q2-name-water")]
    [InlineData("q2-name-water", "es agua", "hola", "q3-dont-know")]
    [InlineData("q2-name-water", "esto es agua", "adiós", "q3-dont-know")]
    [InlineData("q3-dont-know", "no sé", "es madera", "q3-fruit")]
    [InlineData("q4-yes", "sí", "no", "q4-no")]
    [InlineData("q4-no", "no", "sí", "q5-want-water")]
    [InlineData("q5-want-water", "sí quiero agua", "hola", "q5-want-wood")]
    [InlineData("q5-want-water", "quiero agua", "adiós", "q5-want-wood")]
    [InlineData("q5-want-wood", "sí quiero madera por favor", "hola", "q5-no-thanks")]
    [InlineData("q5-no-thanks", "no gracias", "sí", "q6-what")]
    [InlineData("q6-what", "quiero agua por favor", "hola", "q7-recap")]
    public void EachSaidStepCreditsItsPhraseAndMissesAnotherIntent(string stepId, string right, string wrong, string next)
    {
        var session = AtStep(stepId);
        _ = session.Say(wrong);
        Assert.Equal(stepId, session.Lessons.Current!.Id); // not credited

        _ = session.Say(right);

        Assert.Equal(next, session.Lessons.Current!.Id);
        Assert.Contains((stepId, StepOutcome.Done), session.Lessons.OutcomesOf("first-class").Select(static o => (o.StepId, o.Outcome)));
    }

    [Fact]
    public void LunaAsksEachQuestionWithTheLineOfThePlan()
    {
        var expected = new Dictionary<string, string>
        {
            ["q0-how"] = "¿Qué tal?",
            ["q2-name-wood"] = "Mira. ¿Qué es esto?",
            ["q2-name-water"] = "A ver, ¿qué es esto?",
            ["q3-dont-know"] = "¿Qué es esto? Mira bien.",
            ["q4-yes"] = "¿Es agua?",
            ["q4-no"] = "¿Es madera?",
            ["q5-want-water"] = "¿Quieres agua?",
            ["q5-want-wood"] = "¿Quieres madera?",
            ["q5-no-thanks"] = "¿Quieres fruta?",
            ["q6-what"] = "¿Qué quieres?",
        };
        var lesson = TestGame.NewSessionWithShippedLessons().Lessons.Book.Find("first-class")!;

        Assert.Equal(expected, lesson.Steps.Where(static s => s.Type == LessonStepType.Answer).ToDictionary(static s => s.Id, static s => s.Line!.Text));
        Assert.Equal(["Muy bien, gracias.", "Es madera.", "Es agua.", "Es una fruta."], lesson.Steps.Where(static s => s.Type == LessonStepType.Model).Select(static s => s.Line!.Text));
    }

    [Fact]
    public void NoSeAtTheQuestionAboutTheUnknownFruitIsTheAnswerAndLunaNamesIt()
    {
        var session = AtStep("q3-dont-know");

        var turn = session.Say("no sé");

        Assert.Equal("dont_know", turn.Intent);
        Assert.Equal("q3-fruit", session.Lessons.Current!.Id);
        Assert.Contains(session.Events.OfType<PhraseUse>(), static u => u.PhraseId == "no-se" && u.Correct);
    }

    [Fact]
    public void NoSeWhereTheLearnerCouldNameTheLogIsHelpNotAnAnswer()
    {
        var session = AtStep("q2-name-wood");

        var turn = session.Say("no sé");

        Assert.Equal("dont_know", turn.Intent);
        Assert.Equal("q2-name-wood", session.Lessons.Current!.Id); // «no sé» is the step's answer only where it is taught (q3-dont-know); here it asks for the help
        Assert.Equal("Say: Es madera. It means it is wood.", session.Lessons.View!.Hint);
    }

    // ---- The person.

    [Theory]
    [InlineData("q5-want-water", "quieres agua")]
    [InlineData("q5-want-wood", "quieres madera por favor")]
    [InlineData("q6-what", "quieres agua por favor")]
    public void QuieresForQuieroIsThePersonRetryAndTheStepStaysOpen(string stepId, string said)
    {
        var session = AtStep(stepId);

        var turn = session.Say(said);

        Assert.Equal("state_want", turn.Intent);
        Assert.Equal(stepId, session.Lessons.Current!.Id); // not credited
        Assert.Contains("quiero means I want", session.Lessons.View!.Hint, StringComparison.Ordinal); // the person retry names the ending
    }

    [Theory]
    [InlineData("q5-want-water", "sí")]
    [InlineData("q5-want-wood", "sí")]
    public void ABareSiIsNotAWishAndCreditsNeitherWantStep(string stepId, string said)
    {
        // At the prompt first-class.want a bare «sí» is confirm, not the step's state_want, so the step is not credited (pinned, Z04).
        var session = AtStep(stepId);

        var turn = session.Say(said);

        Assert.NotEqual("state_want", turn.Intent);
        Assert.Equal(stepId, session.Lessons.Current!.Id);
    }

    // ---- The build steps.

    [Theory]
    [InlineData("q0-ask", "¿Qué tal?")]
    [InlineData("q1-ask-again", "¿Qué es esto?")]
    [InlineData("q2-name-water", "Es agua.")]
    [InlineData("q5-want-wood", "Sí, quiero madera, por favor.")]
    [InlineData("q5-no-thanks", "No, gracias.")]
    [InlineData("q6-what", "Quiero agua, por favor.")]
    public void ABuildStepShowsOnlyTheEnglishCueUntilHelp(string stepId, string spanish)
    {
        var session = AtStep(stepId);

        var view = session.Lessons.View!;

        var step = session.Lessons.Current!;
        Assert.False(string.IsNullOrWhiteSpace(view.English));
        Assert.Null(view.Hint);
        if (step.Type == LessonStepType.Answer)
        {
            Assert.Equal(step.Line!.Text, view.Spanish); // Luna's question is all the Spanish an answer step shows; the answer is the learner's to build
            Assert.NotEqual(spanish, view.Spanish);
        }
        else
        {
            Assert.Null(view.Spanish);
        }

        Assert.False(session.Lessons.Focus!.Card); // the support card would show the phrase
        Assert.True(session.Lessons.Help());
        Assert.Contains(spanish, step.Type == LessonStepType.Answer ? session.Lessons.View!.Hint : session.Lessons.View!.Spanish, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("q1-ask", "¿Qué es esto?")]
    public void TheFirstTimeAFormIsMetItsSpanishIsShown(string stepId, string spanish)
    {
        var session = AtStep(stepId);

        Assert.Equal(spanish, session.Lessons.View!.Spanish);
        Assert.Contains(spanish.TrimEnd('.', '?').TrimStart('¿'), session.Lessons.View.English, StringComparison.Ordinal);
    }

    [Fact]
    public void TheFirstTimeThePlayerSaysEsMaderaTheEnglishNamesItBecauseTheEchoStepIsCut()
    {
        // Z04b: Luna says «Es madera.» (q1-wood), then the player says it for the first time when she asks (q2-name-wood), a plain answer step whose English quotes the Spanish.
        var session = AtStep("q2-name-wood");

        var step = session.Lessons.Current!;
        Assert.Equal(LessonStepType.Answer, step.Type);
        Assert.False(step.Build);
        Assert.Equal("Mira. ¿Qué es esto?", session.Lessons.View!.Spanish);
        Assert.Contains("“Es madera”", session.Lessons.View.English, StringComparison.Ordinal);
    }

    // ---- The warm-up (Z04b): the name is not asked again.

    [Fact]
    public void TheWarmUpAsksLunaHowSheIsAndShesAnswersAsInLessonOneAndNeverAsksTheNameAgain()
    {
        var session = AtStep("q0-ask");
        var lesson = session.Lessons.Active!;

        Assert.Equal("que-tal", session.Lessons.Current!.Phrase);
        Assert.True(session.Lessons.Current.Build);
        Assert.DoesNotContain(lesson.Steps, static s => s.Phrase is "me-llamo-player" || s.Line?.LineId == "first-words.your_name.1");

        var turn = session.Say("qué tal");

        Assert.Equal("ask_wellbeing", turn.Intent);
        Assert.Equal("q0-fine", session.Lessons.Current!.Id);
        Assert.Equal("Muy bien, gracias.", session.Lessons.Current.Line!.Text);
    }

    [Fact]
    public void TheYesHelpDoesNotTeachTheSiWithoutAnAccentThatMeansIf()
    {
        var session = AtStep("q4-yes");

        Assert.True(session.Lessons.Help());

        Assert.Equal("“Sí” (SEE) means yes. Try “Sí, es agua”.", session.Lessons.View!.Hint);
    }

    [Fact]
    public void WhatLunaPointsAtIsNamedInTheEnglishOfEachStepSoEstoRefersToSomething()
    {
        // Nothing is drawn for what Luna shows (the NPC figures hold no item), so each step's English says what she points at.
        var lesson = TestGame.NewSessionWithShippedLessons().Lessons.Book.Find("first-class")!;

        string[] englishOf(params string[] ids) => ids.Select(id => lesson.Steps.Single(s => s.Id == id).English).ToArray();
        Assert.All(englishOf("q1-ask", "q2-name-wood"), text => Assert.Contains("wood", text, StringComparison.Ordinal));
        Assert.All(englishOf("q1-ask-again", "q2-name-water", "q4-yes"), text => Assert.Contains("bottle", text, StringComparison.Ordinal));
        Assert.All(englishOf("q3-dont-know", "q4-no"), text => Assert.Contains("fruit", text, StringComparison.Ordinal));
        Assert.DoesNotContain(lesson.Steps, static s => s.English.Contains("holds up", StringComparison.Ordinal));
    }

    [Fact]
    public void TheOfferOfTheClassTellsThePlayerWhatToSayBeforeSiIsTaught()
    {
        // The action prompt teaches the replies even when translations are off.
        var gloss = TestGame.Data.SupportForLine("guide", "¿Quieres una clase? ¿Sí o no?");

        Assert.Equal("Do you want a class? Yes or no?", gloss);
        var prompt = TestGame.Data.Locale.Ui("orderOfferAsk");
        Assert.Contains("“Sí” to accept", prompt, StringComparison.Ordinal);
        Assert.Contains("“No, gracias” to decline", prompt, StringComparison.Ordinal);
    }

    // ---- The recap.

    [Fact]
    public void TheRecapListsTheThirteenSaidStepsPhrasesOnce()
    {
        var session = AtStep("q7-recap");
        LessonDriver.AnswerChecks(session.Lessons);

        var view = session.Lessons.View!;

        Assert.Contains("Next, tell Luna what you have.", view.English, StringComparison.Ordinal);
        Assert.Contains("¿Qué es esto? = What is this?", view.RecapLines);
        Assert.Contains("Es madera. = It is wood.", view.RecapLines);
        Assert.Contains("Es agua. = It is water.", view.RecapLines);
        Assert.Contains("No sé. = I don't know.", view.RecapLines);
        Assert.Contains("Sí. = Yes.", view.RecapLines);
        Assert.Contains("No. = No.", view.RecapLines);
        Assert.Contains("Sí, quiero agua. = Yes, I want water.", view.RecapLines);
        Assert.Contains("Quiero agua, por favor. = I want water, please.", view.RecapLines);
        Assert.Contains("¿Qué tal? = How are you?", view.RecapLines); // the warm-up's question
        Assert.Equal(12, view.RecapLines.Count); // 13 said steps, 1 repeated phrase (¿Qué es esto?)
    }
}
