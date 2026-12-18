using Vocaterra.Game.Core.Event;
using Vocaterra.Game.Core.Language.Lessons;
using Vocaterra.Game.Core.Language.Phrases;
using Vocaterra.Game.Core.Npc;
using Vocaterra.Game.Core.Session;
using Vocaterra.Game.Core.Tests.TestSupport;
using Xunit.Abstractions;

namespace Vocaterra.Game.Core.Tests.Language.Lessons;

/// <summary>
/// The guide's first lesson, <c>first-words</c> (S17, D-game-15; rebuilt as «Hola» by Z03, D-game-38), through the real core: the opening that holds no quiz, the sixteen steps in order with typed
/// answers, the guide speaking for herself through the lesson (her ordinary replies are not shown), the repeat that does what it says, the help at the name step, the English that thins, the
/// fail-forward paths and the phrases the lesson leaves on the support ladder. The steps themselves are in <see cref="HolaLessonTests"/>.
/// </summary>
public sealed class ShippedLessonTests(ITestOutputHelper output)
{
    private static VoxelSession AtGuide()
    {
        var session = TestGame.NewSessionWithShippedLessons();
        Stage.TeleportToNpc(session, "guide");
        _ = session.OpenTalkForClass("guide");
        return session;
    }

    // The introduction done, then Luna's first class taken (the player says Sí to her offer).
    private static VoxelSession AtFirstClass()
    {
        var session = AtGuide();
        _ = LessonDriver.CompleteAll(session);
        session.EndTalk();
        session.SkipToEnding();
        session.Day = 2;
        Stage.TeleportToNpc(session, "guide");
        _ = session.OpenTalkForClass("guide");
        Assert.Equal("first-class", session.Lessons.Active?.Id);
        return session;
    }

    [Fact]
    public void ThereIsNoQuizAtSpawnAndTheLessonWaitsForTheGuide()
    {
        var session = TestGame.NewSessionWithShippedLessons();

        Assert.Null(session.Lessons.View);
        Assert.False(session.Lessons.Engaged);
        Assert.Null(session.PhraseReview);
        Assert.Null(session.Review);
        Assert.Equal("meet-guide", session.CurrentObjective?.Id);
        Assert.Empty(session.Events.OfType<PhraseUse>());
        Assert.Equal("start", session.Data.Tips[0].When); // the opening is the support-language tips (the first is "look")
    }

    [Fact]
    public void TheLessonStartsByItselfWhenThePlayerFirstTalksToTheGuideAndHerOpeningIsTheLessonNotAQuestion()
    {
        var session = TestGame.NewSessionWithShippedLessons();
        Stage.TeleportToNpc(session, "guide");

        var opening = session.OpenTalkForClass("guide");

        Assert.Empty(opening.Lines); // no "¿En qué te ayudo?" before the first step
        Assert.True(session.Lessons.Engaged);
        Assert.Equal("h1-welcome", session.Lessons.Current!.Id);
        Assert.True(session.GuideMet);
        Assert.Equal("help-luna", session.CurrentObjective?.Id);
        Assert.Contains(session.Events.OfType<WorldEvent>(), static e => e.Name == WorldEvents.GuideMet);
        Assert.Contains("Luna", session.Lessons.View!.English, StringComparison.Ordinal);
    }

    [Fact]
    public void TheWholeLessonRunsWithTypedAnswersInSixteenStepsAndEveryStepEndsDone()
    {
        var session = AtGuide();

        var steps = LessonDriver.CompleteAll(session);

        foreach (var step in steps)
        {
            output.WriteLine($"{step.Id,-14} {step.Type,-8} {step.Sent,-26} {step.Outcome,-8} {string.Join(" / ", step.Shown)}");
        }

        Assert.Equal(15, steps.Count); // the introduction, «Hola» (Z03, the plan's 3.4; Z04b cut the second «Me llamo»)
        Assert.All(steps, static s => Assert.Equal(StepOutcome.Done, s.Outcome));
        Assert.Equal(["h1-welcome", "h2-hello", "h3-say-hello", "h4-her-name"], steps.Take(4).Select(static s => s.Id));
        Assert.Equal("h15-recap", steps[^1].Id);
        Assert.Equal(LessonStatus.Completed, session.Lessons.StatusOf("first-words"));
        Assert.Null(session.Lessons.Active);
        Assert.Null(session.Lessons.OfferFor("guide")); // Help Luna first.
        Assert.False(session.Lessons.Engaged);
        Assert.Null(session.Lessons.HudLine);
    }

    [Fact]
    public void TheGuideSpeaksForHerselfThroughTheLessonSoHerOrdinaryRepliesAreNotShown()
    {
        var session = AtGuide();

        var steps = LessonDriver.CompleteAll(session);

        // A turn the lesson took shows nothing of the guide's chatter ("¿Qué buscas?", "A ver qué es.", "¡Muy bien!"): the lesson's next step is what she says.
        var turns = steps.Where(static s => s.Turn is not null && s.Id is not "h11-again").ToList();
        Assert.True(turns.Count >= 5);
        Assert.All(turns, s =>
        {
            Assert.True(s.Turn!.LessonHandled, s.Id);
            Assert.Empty(s.Shown);
            Assert.NotEmpty(s.Turn.Replies); // she did reply for the core: the lesson just does not show it
        });
    }

    [Fact]
    public void OtraVezDoesWhatItSaysTheGuideRepeatsHerLastLineAndMasDespacioSaysItSlowly()
    {
        var session = AtGuide();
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

        const string Long = "Necesito madera y fruta. ¿Me ayudas?"; // step h10's line, said at normal speed
        Assert.Equal("Otra vez, por favor", again.Sent);
        Assert.Equal("ask_repeat", again.Turn!.Intent);
        Assert.Equal([Long], again.Shown);
        Assert.True(again.Turn.SlowFollowUp);
        Assert.Contains(GuideEvents.Repeat, again.Turn.HostEvents);
        Assert.Equal(StepOutcome.Done, again.Outcome);

        // «Más despacio, por favor» is no step of this lesson (Luna's class teaches it, Z04), but it works with her: the slow recording of the same line.
        var slower = session.Say("más despacio, por favor");
        Assert.Equal("ask_slower", slower.Intent);
        Assert.True(slower.SlowFollowUp);
        Assert.Contains(GuideEvents.RepeatSlow, slower.HostEvents);
    }

    [Fact]
    public void TheRepeatWorksAnywhereWithTheGuideNotOnlyInTheLessonAndRepeatsWhatSheSaidLast()
    {
        var session = TestGame.NewSession(); // no lesson: her ordinary conversation
        Stage.TeleportToNpc(session, "guide");
        _ = session.OpenTalkForClass("guide");
        var first = session.Say("¿dónde está el árbol?");
        var lastLine = first.GuideLines[^1];

        var again = session.Say("otra vez, por favor");
        var slower = session.Say("más despacio, por favor");

        Assert.Equal("ask_repeat", again.Intent);
        Assert.False(again.LessonHandled);
        Assert.Equal(lastLine, again.GuideLines[^1]); // her last line, said again after her "Claro. Otra vez."
        Assert.Equal(2, again.GuideLines.Count);
        Assert.Equal(lastLine, slower.GuideLines[^1]);
        Assert.True(slower.SlowFollowUp);
        Assert.Equal(lastLine, session.LastLineOf("guide")); // asking again does not make "Claro. Otra vez." the line to repeat
    }

    [Fact]
    public void NoSeAtTheNameStepIsNeverWrongAndShowsTheHelpNotARetry()
    {
        var session = AtGuide();
        while (session.Lessons.Current is { } step && step.Id != "h5-your-name")
        {
            _ = LessonDriver.DoStep(session);
        }

        var turn = session.Say("no sé");

        Assert.Equal("dont_know", turn.Intent);
        Assert.Equal("h5-your-name", session.Lessons.Current!.Id); // not credited, and not a failed attempt
        Assert.Equal("Say: Me llamo Sam. It means my name is Sam. Any name is fine.", session.Lessons.View!.Hint);
        Assert.DoesNotContain(session.Events.OfType<PhraseUse>(), static u => !u.Correct);
    }

    [Fact]
    public void TheLessonLeavesItsPhrasesOnTheSupportLadderWithTheEnglishOffTheCardAfterTheFirstCorrectUse()
    {
        var session = AtGuide();

        _ = LessonDriver.CompleteAll(session);

        foreach (var id in new[] { "hola", "otra-vez" })
        {
            var record = session.PhraseProgress.RecordOf(id);
            Assert.Equal(SupportLevel.CardAndAudio, record.Level); // the English rung went with the first correct use (S16); the next rungs need the spacing gaps
            Assert.True(record.Supported > 0, $"{id} was used with its card up");
            Assert.True(record.CardShown >= 1, id);
        }

        foreach (var id in new[] { "bien-gracias", "que-tal", "adios" })
        {
            var record = session.PhraseProgress.RecordOf(id);
            Assert.True(record.Unaided > 0, $"{id} was said with no card up"); // an answer step shows only Luna's line; the build step hides the phrase
        }

        Assert.Equal(0, session.PhraseProgress.RecordOf("que-tal").Supported); // the build step: no help was pressed
    }

    [Fact]
    public void AGarbledOrWrongAnswerNeverBlocksTheLessonItMovesOnAfterTheAttemptsAndIsNotALanguageFailure()
    {
        var session = AtGuide();
        _ = session.Lessons.Start("first-words");
        var guard = 0;
        while (session.Lessons.StatusOf("first-words") == LessonStatus.InProgress && guard++ < 400)
        {
            var step = session.Lessons.Current!;
            switch (step.Type)
            {
                case LessonStepType.Repeat or LessonStepType.Answer:
                    _ = session.Say("blah blah"); // not understood, twice: the step moves on
                    _ = session.Say("blah blah");
                    break;
                case LessonStepType.Listen:
                    _ = session.Lessons.Pick((step.Correct + 1) % step.Options.Count);
                    _ = session.Lessons.Pick((step.Correct + 1) % step.Options.Count);
                    _ = session.Lessons.Continue();
                    break;
                case LessonStepType.Recap:
                    _ = LessonDriver.DoStep(session);
                    break;
                case LessonStepType.Do:
                    Assert.True(session.Lessons.Skip()); // skipping is always possible
                    break;
                default:
                    _ = session.Lessons.Continue();
                    break;
            }
        }

        Assert.Equal(LessonStatus.Completed, session.Lessons.StatusOf("first-words"));
        var outcomes = session.Lessons.OutcomesOf("first-words");
        Assert.Contains(outcomes, static o => o.Outcome == StepOutcome.MovedOn);
        Assert.DoesNotContain(session.Events.OfType<PhraseUse>(), static u => !u.Correct); // not understood is never counted as a mistake in the phrase
    }

    [Fact]
    public void SkippingPracticeCannotBypassTheFinalCheck()
    {
        var session = AtGuide();
        _ = session.Lessons.Start("first-words");

        for (var guard = 0; session.Lessons.CurrentCheck is null && guard < 100; guard++)
        {
            Assert.True(session.Lessons.Skip());
        }

        Assert.False(session.Lessons.Skip());
        Assert.False(session.Lessons.Continue());
        Assert.False(session.Lessons.IsDone("first-words"));
        Assert.All(session.Lessons.OutcomesOf("first-words"), static o => Assert.Equal(StepOutcome.Skipped, o.Outcome));
        _ = LessonDriver.DoStep(session);
        Assert.True(session.Lessons.IsDone("first-words"));
    }

    [Fact]
    public void LunasTwoClassesFollowTheIntroductionOneAfterTheOtherAndNeitherStartsByItself()
    {
        // Z04: the fruit step of the old class went (the camp task of «Hola» is the introduction's); the two classes are offered in turn and each ends with its recap.
        var session = AtFirstClass();
        Assert.Equal("q0-how", session.Lessons.Current!.Id); // the first class opens with a warm-up of the introduction, no explanation
        _ = LessonDriver.CompleteAll(session, "first-class");
        Assert.False(session.Lessons.Engaged);
        Assert.Equal("tengo-y-necesito", session.Lessons.OfferFor("guide")?.LessonId);

        session.EndTalk();
        _ = session.OpenTalkForClass("guide");
        Assert.Equal("tengo-y-necesito", session.Lessons.Active?.Id);
        _ = LessonDriver.CompleteAll(session, "tengo-y-necesito");

        Assert.Null(session.Lessons.OfferFor("guide"));
        Assert.True(session.Lessons.IsDone("first-class"));
        Assert.True(session.Lessons.IsDone("tengo-y-necesito"));
    }

    [Fact]
    public void TheRecapListsEveryPhraseTheLessonTaught()
    {
        var session = AtGuide();
        while (session.Lessons.Current is { Type: not LessonStepType.Recap })
        {
            _ = LessonDriver.DoStep(session);
        }

        LessonDriver.AnswerChecks(session.Lessons);
        var view = session.Lessons.View!;

        Assert.Equal(LessonStepType.Recap, view.Type);
        Assert.Equal(6, view.RecapLines.Count);
        Assert.Contains("Hola. = Hello.", view.RecapLines);
        Assert.Contains("Bien, gracias. = Fine, thank you.", view.RecapLines);
        Assert.Contains("¿Qué tal? = How are you?", view.RecapLines);
        Assert.Contains("Otra vez, por favor. = Again, please.", view.RecapLines);
        Assert.Contains("Adiós. = Goodbye.", view.RecapLines);
    }

    [Fact]
    public void TheLearnerSaysTheirOwnNameAndLunaSaysHers()
    {
        var lesson = TestGame.NewSessionWithShippedLessons().Lessons.Book.Find("first-words")!;
        var sheet = RouteScene.DataOf(TestGame.Bundle).Phrases;

        // «Me llamo Luna.» is heard (step h4) and the learner says «Me llamo {player}.» (step h5, D-game-38): the name is the player's own.
        Assert.Contains(lesson.Steps, static s => s.Line?.Text == "Me llamo Luna.");
        Assert.Contains(lesson.Steps, s => s.Phrase is { } id && sheet.Find(id)!.NamesPlayer && sheet.Find(id)!.Intent == "ask_name");
        Assert.False(sheet.Find("me-llamo")!.IsLearnerPhrase);
        Assert.True(sheet.Find("me-llamo-player")!.IsLearnerPhrase);
    }
}
