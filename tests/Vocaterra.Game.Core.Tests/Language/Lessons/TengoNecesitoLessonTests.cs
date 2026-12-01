using Vocaterra.Game.Core.Event;
using Vocaterra.Game.Core.Language.Lessons;
using Vocaterra.Game.Core.Language.Words;
using Vocaterra.Game.Core.Npc;
using Vocaterra.Game.Core.Session;
using Vocaterra.Game.Core.Tests.TestSupport;

namespace Vocaterra.Game.Core.Tests.Language.Lessons;

/// <summary>
/// Lesson 3, «Tengo y necesito» (Z04, D-game-38; Z04b): Luna's second class, <c>tengo-y-necesito</c>, through the real core, step by step: the seventeen steps, what each said step credits, the negation steps (the
/// affirmative is a miss with the step's <c>negationRetry</c>; the spoken «no no tengo agua» and the typed «No, no tengo agua.» are credited), the person retries, the polite no and the sentence after it, «más
/// despacio» that makes Luna say her long line again slowly, and the build steps.
/// </summary>
public sealed class TengoNecesitoLessonTests
{
    private const string LongLine = "No, no tengo agua. Hay agua en el pueblo.";

    private static readonly string[] StepIds =
    [
        "t0-what", "t0-want", "t1-have", "t1-have-wood", "t1-no-water", "t2-chain-1", "t2-chain-2", "t3-need", "t3-need-wood", "t3-have-wood", "t3-build", "t4-ask", "t4-long", "t4-slower", "t4-where", "t5-thanks",
        "t6-recap",
    ];

    // Luna's first class done, then her second class taken from her offer.
    private static VoxelSession AtClass(string player)
    {
        var session = new VoxelSession(TestGame.Data.ForPlayer(player), TestGame.Seed, GuideSession.DefaultStartedAt, TestGame.Route(), CreditRules.FullTyped);
        session.Lessons.CountAsCompleted("first-words", 1);
        session.Lessons.CountAsCompleted("first-class", 1);
        Stage.TeleportToNpc(session, "guide");
        _ = session.OpenTalkForClass("guide");
        Assert.Equal("tengo-y-necesito", session.Lessons.Active?.Id);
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
    public void TheClassIsSeventeenStepsInTheOrderOfThePlanWithTheSplitPoliteNoAndTheLearnerSpeaksInThirteen()
    {
        var lesson = TestGame.NewSessionWithShippedLessons().Lessons.Book.Find("tengo-y-necesito")!;

        Assert.Equal(StepIds, lesson.Steps.Select(static s => s.Id));
        Assert.False(lesson.AutoStart);
        Assert.Equal("first-class", lesson.After);
        Assert.Equal(13, lesson.Steps.Count(static s => s.Type is LessonStepType.Repeat or LessonStepType.Answer));
        Assert.Equal(["t0-what", "t0-want", "t2-chain-1", "t2-chain-2", "t3-need-wood", "t3-have-wood", "t3-build"], lesson.Steps.Where(static s => s.Build).Select(static s => s.Id));
        Assert.Equal(
            ["t0-want", "t1-have-wood", "t1-no-water", "t2-chain-1", "t2-chain-2", "t3-need", "t3-have-wood", "t3-build"],
            lesson.Steps.Where(static s => s.Person == "1sg").Select(static s => s.Id));
        Assert.Equal("2sg", lesson.Steps.Single(static s => s.Id == "t4-ask").Person);
        Assert.Equal(["tener 1 sg pres", "tener 2 sg pres", "necesitar 1 sg pres"], lesson.TaughtVerbs.Select(static v => $"{v.Lemma} {v.Person} {v.Number} {v.Tense}"));
        Assert.Equal(0, lesson.Steps.Single(static s => s.Id == "t4-where").Correct);
    }

    [Fact]
    public void ThePlayerWalksTheWholeClassWithTypedAnswersAndEveryStepEndsDone()
    {
        var session = AtClass("Ana");

        var steps = LessonDriver.CompleteAll(session, "tengo-y-necesito");

        Assert.Equal(StepIds, steps.Select(static s => s.Id));
        Assert.All(steps, static s => Assert.Equal(StepOutcome.Done, s.Outcome));
        Assert.Equal(
            [
                "Es una fruta", "Quiero madera, por favor", "Sí, tengo madera", "No tengo agua", "Tengo madera y fruta", "Tengo madera y fruta, pero no tengo agua", "Necesito agua", "No, gracias", "Tengo madera",
                "Necesito agua, pero no tengo agua", "¿Tienes agua?", "Más despacio, por favor", "Gracias",
            ],
            steps.Where(static s => s.Sent is not null).Select(static s => s.Sent));
        Assert.True(session.Lessons.IsDone("tengo-y-necesito"));
        Assert.Null(session.Lessons.OfferFor("guide")); // nothing else of Luna's is open
    }

    // ---- What each said step credits, and what it does not.

    [Theory]
    [InlineData("t0-what", "es una fruta", "hola", "t0-want")]
    [InlineData("t0-what", "esto es una fruta", "adiós", "t0-want")]
    [InlineData("t0-want", "quiero madera por favor", "hola", "t1-have")]
    [InlineData("t1-have-wood", "sí tengo madera", "hola", "t1-no-water")]
    [InlineData("t1-have-wood", "tengo madera", "adiós", "t1-no-water")]
    [InlineData("t1-no-water", "no tengo agua", "hola", "t2-chain-1")]
    [InlineData("t2-chain-1", "tengo madera y fruta", "hola", "t2-chain-2")]
    [InlineData("t2-chain-2", "tengo madera y fruta pero no tengo agua", "hola", "t3-need")]
    [InlineData("t3-need", "necesito agua", "hola", "t3-need-wood")]
    [InlineData("t3-need-wood", "no gracias", "sí", "t3-have-wood")]
    [InlineData("t3-have-wood", "tengo madera", "hola", "t3-build")]
    [InlineData("t3-build", "necesito agua pero no tengo agua", "hola", "t4-ask")]
    [InlineData("t3-build", "necesito agua pero no tengo", "hola", "t4-ask")]
    [InlineData("t4-ask", "tienes agua", "hola", "t4-long")]
    [InlineData("t4-ask", "tú tienes agua", "adiós", "t4-long")]
    [InlineData("t4-slower", "más despacio por favor", "hola", "t4-where")]
    [InlineData("t5-thanks", "gracias", "hola", "t6-recap")]
    public void EachSaidStepCreditsItsPhraseAndMissesAnotherIntent(string stepId, string right, string wrong, string next)
    {
        var session = AtStep(stepId);
        _ = session.Say(wrong);
        Assert.Equal(stepId, session.Lessons.Current!.Id); // not credited

        _ = session.Say(right);

        Assert.Equal(next, session.Lessons.Current!.Id);
        Assert.Contains((stepId, StepOutcome.Done), session.Lessons.OutcomesOf("tengo-y-necesito").Select(static o => (o.StepId, o.Outcome)));
    }

    [Fact]
    public void LunaAsksEachQuestionWithTheLineOfThePlan()
    {
        var expected = new Dictionary<string, string>
        {
            ["t0-what"] = "Mira. ¿Qué es esto?",
            ["t2-chain-1"] = "¿Qué tienes?",
            ["t0-want"] = "¿Qué quieres?",
            ["t1-have-wood"] = "¿Tienes madera?",
            ["t1-no-water"] = "¿Tienes agua?",
            ["t3-need"] = "¿Qué necesitas?",
            ["t3-need-wood"] = "¿Necesitas madera?",
            ["t5-thanks"] = "Toma una fruta.",
        };
        var lesson = TestGame.NewSessionWithShippedLessons().Lessons.Book.Find("tengo-y-necesito")!;

        Assert.Equal(expected, lesson.Steps.Where(static s => s.Type == LessonStepType.Answer).ToDictionary(static s => s.Id, static s => s.Line!.Text));
        Assert.Equal(["Tengo madera.", LongLine], lesson.Steps.Where(static s => s.Type == LessonStepType.Model).Select(static s => s.Line!.Text)); // Luna has wood and no water, all lesson long (Z04b)
        Assert.Equal(LongLine, lesson.Steps.Single(static s => s.Id == "t4-where").Line!.Text);
    }

    // ---- The negation steps.

    [Theory]
    [InlineData("no tengo agua")] // spoken: one transcript, read as negated
    [InlineData("no no tengo agua")] // spoken «No, no tengo agua.»
    [InlineData("No tengo agua.")]
    [InlineData("No, no tengo agua.")] // typed: the first no answers, the second negates the verb
    public void TheNegatedAnswerIsCreditedWhateverWayItIsSaid(string said)
    {
        var session = AtStep("t1-no-water");

        var turn = session.Say(said);

        Assert.Equal("state_have", turn.Intent);
        Assert.True(turn.Negated);
        Assert.Equal("t2-chain-1", session.Lessons.Current!.Id);
        Assert.Contains(session.Events.OfType<PhraseUse>(), static u => u.PhraseId == "no-tengo-agua" && u.Correct);
    }

    [Theory]
    [InlineData("t1-no-water", "tengo agua", "Say no before the verb: No tengo agua.")]
    [InlineData("t2-chain-2", "tengo madera y fruta pero tengo agua", "The second part has no: pero no tengo agua.")]
    [InlineData("t3-build", "necesito agua pero tengo agua", "The second part has no: pero no tengo agua.")]
    public void TheAffirmativeAtANegationStepIsAMissWithItsNegationRetry(string stepId, string said, string retry)
    {
        var session = AtStep(stepId);

        var turn = session.Say(said);

        Assert.False(turn.Negated);
        Assert.Equal(stepId, session.Lessons.Current!.Id); // not credited
        Assert.Equal(retry, session.Lessons.View!.Hint);
    }

    [Theory]
    [InlineData("t1-have-wood", "no tengo madera")] // the other way: a negated line at an affirmative step
    [InlineData("t3-have-wood", "no tengo madera")]
    public void ANegatedLineAtAnAffirmativeStepIsAMiss(string stepId, string said)
    {
        var session = AtStep(stepId);

        var turn = session.Say(said);

        Assert.True(turn.Negated);
        Assert.Equal(stepId, session.Lessons.Current!.Id);
    }

    // ---- The person.

    [Theory]
    [InlineData("t1-have-wood", "tienes madera", "tengo means I have")]
    [InlineData("t2-chain-1", "tienes madera y fruta", "Say tengo")]
    [InlineData("t3-need", "necesitas agua", "necesito means I need")]
    [InlineData("t4-ask", "tengo agua", "You are asking her, so say tienes")]
    public void TheWrongPersonIsTheStepsPersonRetry(string stepId, string said, string hint)
    {
        var session = AtStep(stepId);

        var turn = session.Say(said);

        Assert.True(turn.Communicated);
        Assert.Equal(stepId, session.Lessons.Current!.Id);
        Assert.Contains(hint, session.Lessons.View!.Hint, StringComparison.Ordinal);
    }

    // ---- The polite no and the sentence after it.

    [Fact]
    public void TheSpokenPoliteNoWithTheSentenceThatFollowsIsReadAsDenyAloneAndTheNextStepAsksForTheSentence()
    {
        // Core gap (Z04): «no gracias tengo madera» is one transcript, read as deny (the rest is dropped), so the plan's single step would credit «No, gracias» alone. The class asks the two parts as two steps.
        var session = AtStep("t3-need-wood");

        var turn = session.Say("no gracias tengo madera");

        Assert.Equal("deny", turn.Intent);
        Assert.Equal("t3-have-wood", session.Lessons.Current!.Id);
        Assert.Contains("you have wood", session.Lessons.View!.English, StringComparison.Ordinal);
    }

    // ---- Más despacio.

    [Fact]
    public void MasDespacioMakesLunaSayTheLongLineOfTheStepBeforeAgainSlowly()
    {
        var session = AtClass("Ana");
        LessonDriver.Done slower = null!;
        while (session.Lessons.Current is { } step)
        {
            var done = LessonDriver.DoStep(session);
            if (step.Id == "t4-slower")
            {
                slower = done;
                break;
            }
        }

        Assert.Equal("Más despacio, por favor", slower.Sent);
        Assert.Equal("ask_slower", slower.Turn!.Intent);
        Assert.Equal([LongLine], slower.Shown);
        Assert.True(slower.Turn.SlowFollowUp);
        Assert.Contains(GuideEvents.RepeatSlow, slower.Turn.HostEvents);
        Assert.Equal(StepOutcome.Done, slower.Outcome);
        Assert.Equal("t4-where", session.Lessons.Current!.Id);
    }

    [Fact]
    public void TheListenStepAsksWhereThereIsWaterAndTheVillageIsTheFirstOption()
    {
        var session = AtStep("t4-where");

        var view = session.Lessons.View!;

        Assert.Equal(["In the village.", "At the shop.", "At the camp."], view.Options);
        Assert.Equal(LessonStepType.Listen, view.Type);
    }

    // ---- The build steps.

    [Theory]
    [InlineData("t0-what", "Es una fruta.")]
    [InlineData("t0-want", "Quiero madera, por favor.")]
    [InlineData("t2-chain-1", "Tengo madera y fruta.")]
    [InlineData("t2-chain-2", "Tengo madera y fruta, pero no tengo agua.")]
    [InlineData("t3-need-wood", "No, gracias.")]
    [InlineData("t3-have-wood", "Tengo madera.")]
    [InlineData("t3-build", "Necesito agua, pero no tengo agua.")]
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

        Assert.False(session.Lessons.Focus!.Card);
        Assert.True(session.Lessons.Help());
        Assert.Contains(spanish, step.Type == LessonStepType.Answer ? session.Lessons.View!.Hint : session.Lessons.View!.Spanish, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("t1-have-wood", "Sí, tengo madera.")]
    [InlineData("t3-need", "Necesito agua.")]
    [InlineData("t4-ask", "¿Tienes agua?")]
    public void TheFirstTimeAFormIsMetItsSpanishIsShown(string stepId, string spanish)
    {
        var session = AtStep(stepId);

        var step = session.Lessons.Current!;
        Assert.Contains(spanish.TrimEnd('.', '?').TrimStart('¿'), step.Type == LessonStepType.Answer ? session.Lessons.View!.English : session.Lessons.View!.Spanish, StringComparison.Ordinal); // an answer step names its Spanish in the English, a repeat step shows it
    }

    // ---- The order of the conversation (Z04b).

    [Fact]
    public void TheLessonRunsProblemQuestionAnswerSlowerAndThanksSoTheBuildComesBeforeLunaSaysWhereTheWaterIs()
    {
        var steps = TestGame.NewSessionWithShippedLessons().Lessons.Book.Find("tengo-y-necesito")!.Steps.Select(static s => s.Id).ToList();

        Assert.True(steps.IndexOf("t3-build") < steps.IndexOf("t4-ask"));
        Assert.True(steps.IndexOf("t3-build") > steps.IndexOf("t3-have-wood"));
        Assert.Equal(["t3-build", "t4-ask", "t4-long", "t4-slower", "t4-where", "t5-thanks"], steps.Skip(steps.IndexOf("t3-build")).Take(6));
    }

    [Theory]
    [InlineData("necesito agua pero no tengo agua")]
    [InlineData("necesito agua pero no tengo")] // the shorter way a speaker says it: the second clause has no object
    [InlineData("necesito agua, pero no tengo agua")]
    public void TheMovedBuildSentenceIsStillCreditedWithItsNegation(string said)
    {
        var session = AtStep("t3-build");

        var turn = session.Say(said);

        Assert.Equal("state_want", turn.Intent);
        Assert.Equal("t4-ask", session.Lessons.Current!.Id);
        Assert.Contains(session.Events.OfType<PhraseUse>(), static u => u.PhraseId == "necesito-agua-pero-no-tengo" && u.Correct);
    }

    [Fact]
    public void LunaHasWoodAndNoWaterFromHerFirstLineToHerLast()
    {
        // Z04b: «Tengo agua.» at t1-have contradicted «No, no tengo agua.» at t4-long; her first line is now her wood, so her offer «¿Necesitas madera?» is real.
        var lesson = TestGame.NewSessionWithShippedLessons().Lessons.Book.Find("tengo-y-necesito")!;
        var texts = lesson.Steps.Where(static s => s.Line is not null).Select(static s => s.Line!.Text).ToList();

        Assert.DoesNotContain("Tengo agua.", texts);
        Assert.Equal("Tengo madera.", lesson.Steps.Single(static s => s.Id == "t1-have").Line!.Text);
        Assert.Equal("I have wood.", lesson.Steps.Single(static s => s.Id == "t1-have").Translation);
        Assert.Contains("¿Necesitas madera?", texts);
    }

    [Fact]
    public void LunaAsksWhatYouHaveBeforeTheChainAndTheCopiedFirstLinkIsCut()
    {
        var lesson = TestGame.NewSessionWithShippedLessons().Lessons.Book.Find("tengo-y-necesito")!;
        var chain = lesson.Steps.Where(static s => s.Id.StartsWith("t2-", StringComparison.Ordinal)).ToList();

        Assert.Equal(["t2-chain-1", "t2-chain-2"], chain.Select(static s => s.Id));
        Assert.Equal((LessonStepType.Answer, "¿Qué tienes?", "tengo-madera-y-fruta"), (chain[0].Type, chain[0].Line!.Text, chain[0].Phrase));
        Assert.DoesNotContain(lesson.Steps.Skip(5), static s => s.Phrase == "tengo-madera" && s.Id.StartsWith("t2-", StringComparison.Ordinal)); // «tengo madera» is said once more, at t3-have-wood, with a reason
    }

    [Fact]
    public void TheWarmUpNamesTheFruitNotTheLogSoItDoesNotCopyLessonTwo()
    {
        var lesson = TestGame.NewSessionWithShippedLessons().Lessons.Book.Find("tengo-y-necesito")!;
        var warmUp = lesson.Steps.Single(static s => s.Id == "t0-what");

        Assert.Equal("es-una-fruta", warmUp.Phrase);
        Assert.NotEqual("es-madera-said", warmUp.Phrase);
        Assert.Equal("Mira. ¿Qué es esto?", warmUp.Line!.Text);
    }

    [Fact]
    public void TheLongLineOfTheWaterIsHeldBackFromTheEnglishUntilTheWhereQuestionIsAnswered()
    {
        var session = AtStep("t4-long");
        Assert.Null(session.SupportForNpcLine("guide", LongLine));
        Assert.True(session.Lessons.Continue());
        _ = session.Say("más despacio por favor");
        Assert.Equal("t4-where", session.Lessons.Current!.Id);
        Assert.Null(session.SupportForNpcLine("guide", LongLine));

        Assert.True(session.Lessons.Pick(0));

        Assert.Equal("No, I don't have water. There is water in the village.", session.SupportForNpcLine("guide", LongLine));
    }

    // ---- The class after the first, and the lesson after both.

    [Fact]
    public void LunasSecondClassComesAfterTheFirstAndTheStallsClassAfterBoth()
    {
        var session = TestGame.NewSessionWithShippedLessons();
        var book = session.Lessons.Book;

        Assert.Equal("first-class", book.Find("tengo-y-necesito")!.After);
        Assert.Equal("tengo-y-necesito", book.Find("en-la-tienda")!.After);
        Assert.Contains("tengo-y-necesito", TestGame.Data.Pass.RequiredLessons);

        session.Lessons.CountAsCompleted("first-words", 1);
        Assert.Equal(LessonWaitKind.Meet, session.Lessons.WaitOf("tengo-y-necesito")!.Kind); // Luna is not met yet
        Stage.TeleportToNpc(session, "guide");
        _ = session.OpenTalk("guide");
        Assert.Equal(LessonWaitKind.After, session.Lessons.WaitOf("tengo-y-necesito")!.Kind);
        Assert.Equal("first-class", session.Lessons.WaitOf("tengo-y-necesito")!.After);
        session.Lessons.CountAsCompleted("first-class", 1);
        Assert.Equal(LessonWaitKind.Open, session.Lessons.WaitOf("tengo-y-necesito")!.Kind);
        session.Lessons.CountAsCompleted("tengo-y-necesito", 1);
        Assert.Equal(LessonWaitKind.Meet, session.Lessons.WaitOf("en-la-tienda")!.Kind); // the shopkeeper is next (Z07)
    }
}
