using System.Globalization;
using System.Text;
using Vocaterra.Game.Core.Event;
using Vocaterra.Game.Core.Language.Lessons;
using Vocaterra.Game.Core.Language.Words;
using Vocaterra.Game.Core.Save;
using Vocaterra.Game.Core.Session;
using Vocaterra.Game.Core.Tests.TestSupport;
using Vocaterra.Nlp.Es;
using Xunit.Abstractions;

namespace Vocaterra.Game.Core.Tests.Language.Lessons;

/// <summary>
/// The verbs in the lessons (S26, D-game-19; Luna's two classes since Z04): the want, have and need steps of the guide's classes (yo of querer, tener and necesitar, tú of tener) (the lesson "Personas" has its own
/// class, PersonasLessonTests), the unlocking of lessons by play session, the replay of a completed lesson, the save of all of it, and the verb forms each lesson
/// declares that it teaches (the conjugation tables of S28 read them).
/// </summary>
public sealed class VerbLessonTests(ITestOutputHelper output)
{
    private static VoxelSession AtGuide()
    {
        var session = TestGame.NewSessionWithShippedLessons();
        session.Lessons.CountAsCompleted("first-words", 1); // the introduction is done; the verb unit is Luna's first class (L01)
        session.SkipToEnding();
        session.Day = 2;
        Stage.TeleportToNpc(session, "guide");
        _ = session.OpenTalkForClass("guide");
        Assert.Equal("first-class", session.Lessons.Active?.Id);
        return session;
    }

    private static LessonBook Book => TestGame.NewSessionWithShippedLessons().Lessons.Book;

    // ---- Session 1: the verbs of Luna's classes

    // The first class done, then the second taken from her offer.
    private static VoxelSession AtSecondClass()
    {
        var session = AtGuide();
        _ = LessonDriver.CompleteAll(session, "first-class");
        session.EndTalk();
        _ = session.OpenTalkForClass("guide");
        Assert.Equal("tengo-y-necesito", session.Lessons.Active?.Id);
        return session;
    }

    [Fact]
    public void TheWantStepsAreInTheFirstClassAndTheHaveAndNeedStepsInTheSecond()
    {
        var first = Book.Find("first-class")!.Steps;
        var second = Book.Find("tengo-y-necesito")!.Steps;

        Assert.Equal(
            [("q5-want-water", LessonStepType.Answer), ("q5-want-wood", LessonStepType.Answer), ("q5-no-thanks", LessonStepType.Answer), ("q6-what", LessonStepType.Answer)],
            first.Skip(first.ToList().FindIndex(static s => s.Id == "q5-want-water")).Take(4).Select(static s => (s.Id, s.Type)));
        Assert.Equal(["t0-want", "t1-have-wood", "t1-no-water", "t2-chain-1", "t2-chain-2", "t3-need", "t3-have-wood", "t3-build", "t4-ask"], second.Where(static s => s.Person is not null).Select(static s => s.Id));
        Assert.Equal("q7-recap", first[^1].Id); // each class ends with its recap
        Assert.Equal("t6-recap", second[^1].Id);
    }

    [Fact]
    public void TheGuideAsksQueQuieresAndTienesMaderaAndTheLearnerAnswersWithTheYoFormsThroughTheCore()
    {
        var session = AtGuide();
        var first = LessonDriver.CompleteAll(session, "first-class");
        session.EndTalk();
        _ = session.OpenTalkForClass("guide");
        var second = LessonDriver.CompleteAll(session, "tengo-y-necesito");

        var verbs = first.Concat(second).Where(static d => d.Turn is { Intent: "state_want" or "state_have" }).ToList();
        foreach (var d in verbs)
        {
            output.WriteLine($"{d.Id,-14} {d.Type,-8} {d.Sent,-44} {d.Turn?.Intent}");
        }

        Assert.Equal(
            [
                "Sí, quiero agua", "Sí, quiero madera, por favor", "Quiero agua, por favor", "Quiero madera, por favor", "Sí, tengo madera", "No tengo agua", "Tengo madera y fruta",
                "Tengo madera y fruta, pero no tengo agua", "Necesito agua", "Tengo madera", "Necesito agua, pero no tengo agua", "¿Tienes agua?",
            ],
            verbs.Select(static d => d.Sent));
        Assert.Equal(
            ["state_want", "state_want", "state_want", "state_want", "state_have", "state_have", "state_have", "state_have", "state_want", "state_have", "state_want", "state_have"],
            verbs.Select(static d => d.Turn!.Intent));
        Assert.All(verbs, static d =>
        {
            Assert.True(d.Turn!.Communicated, d.Id);
            Assert.Empty(d.Turn.Errors);
            Assert.Empty(d.Turn.HostEvents); // the guide hands nothing over: it is a lesson, not a request
            Assert.Equal(StepOutcome.Done, d.Outcome);
        });
        Assert.All(verbs, static d => Assert.Contains(d.Turn!.Prompt, new[] { "first-class.want", "tengo-y-necesito.have", "tengo-y-necesito.need" }));
    }

    [Fact]
    public void TheTuFormNextToYoIsAPersonSlipAndTheStepStillEnds()
    {
        var session = AtGuide();
        while (session.Lessons.Current is { } step && step.Id != "q6-what")
        {
            _ = LessonDriver.DoStep(session);
        }

        var turn = session.Say("yo quieres agua por favor");

        Assert.True(turn.Communicated);
        Assert.Contains(turn.Errors, static e => e.Tag == "conj.person");
        Assert.Equal("q7-recap", session.Lessons.Current!.Id); // a slip is the phrase tracking's business: the lesson goes on
        Assert.Equal(StepOutcome.Done, session.Lessons.OutcomesOf("first-class")[^1].Outcome);
    }

    [Fact]
    public void TheRegularizedFormOfTenerIsAnIrregularSlip()
    {
        var session = TengoNecesitoLessonTests.AtStep("t1-have-wood");

        var turn = session.Say("sí yo teno madera");

        Assert.Contains(turn.Errors, static e => e.Tag == "conj.irregular");
    }

    // ---- Sessions

    [Fact]
    public void AClassIsOpenOnceItsTeacherIsMetWhateverTheDay()
    {
        var session = TestGame.NewSessionWithShippedLessons();
        Stage.CountBookBefore(session, "personas"); // «Personas» comes after «Gente del pueblo» since Z07
        Stage.TeleportToNpc(session, "mayor");

        Assert.Equal(1, session.Day);
        Assert.Null(session.Lessons.OfferFor("mayor")); // not met: nothing is open (L01)
        Assert.Null(session.Lessons.OpenClass());
        var opening = session.OpenTalk("mayor");
        Assert.NotEmpty(opening.Lines); // the mayor's own "Hola." (the river errand of session 1)
        Assert.Null(session.Lessons.Active); // a class never starts by itself
        Assert.Equal(LessonStatus.NotStarted, session.Lessons.StatusOf("personas"));
        Assert.Equal("personas", session.Lessons.OfferFor("mayor")?.LessonId); // met: the first class of the series is on offer, on day 1 as on any day
        Assert.Equal("mayor.class_offer.1", session.Support.TakeCues().Last().LineId);
        Assert.Equal(["¿Una clase hoy? ¿Sí o no?"], session.Lessons.TakeLines());
    }

    [Fact]
    public void TheObjectiveNeverNamesAClassAndTheBeaconDoesNotPointAtItsTeacher()
    {
        var session = TestGame.NewSessionWithShippedLessons();
        Stage.CountBookBefore(session, "personas"); // «Personas» comes after «Gente del pueblo» since Z07
        session.Day = 6;
        session.Sitting = 6;
        _ = session.OpenTalk("mayor");
        session.EndTalk();
        session.BeginPlaySession();

        Assert.Equal("personas", session.Lessons.OfferFor("mayor")!.LessonId);
        Assert.DoesNotContain("Personas", session.ObjectiveHud()[0].Text, StringComparison.Ordinal);
        Assert.NotEqual("mayor", session.Pointer?.Point);
    }

    [Fact]
    public void ALoadIntoTheNextSessionUnlocksItsLessonAndTheSaveHoldsTheSession()
    {
        var session = AtSecondClass();
        _ = LessonDriver.CompleteAll(session, "tengo-y-necesito");
        session.EndTalk();
        session.Day = 2; // the sleep at the fire (V25: a load keeps the day, only a sleep moves it)
        session.Sitting = 2;
        session.BeginPlaySession();

        var text = SaveGame.Save(session);
        var document = SaveGame.Parse(text);
        var loaded = SaveGame.Load(text, TestGame.Data, TestGame.Route, credit: CreditRules.FullTyped);

        Assert.Equal(SaveGame.CurrentVersion, document.Version);
        Assert.Equal(2, document.Session);
        Assert.Equal(2, loaded.Day);
        Assert.False(loaded.Lessons.IsUnlocked(loaded.Lessons.Book.Find("en-la-tienda")!)); // Pablo is not met yet: the day opens nothing
        _ = loaded.OpenTalk("shopkeeper");
        Assert.Equal("una-botella", loaded.Lessons.OfferFor("shopkeeper")!.LessonId); // the first class of the series after Luna's (Z07)
        Assert.Equal(LessonStatus.Completed, loaded.Lessons.StatusOf("first-class"));
    }

    // ---- Replay

    [Fact]
    public void ACompletedLessonCanBePractisedAgainAndStartsAtItsNpc()
    {
        var session = AtGuide();
        _ = LessonDriver.CompleteAll(session, "first-class");
        session.EndTalk();
        Assert.Equal("tengo-y-necesito", session.Lessons.OfferFor("guide")!.LessonId); // her second class is the next on offer (Z04)

        Assert.True(session.Lessons.RequestReplay("first-class"));

        Assert.Equal("first-class", session.Lessons.ReplayPending);
        var title = session.Lessons.Book.Find("first-class")!.ShortTitle;
        Assert.Equal($"Practise again: talk to the guide to start “{title}”", session.Lessons.ReplayHud);
        Assert.Equal($"Practise again: talk to the guide to start “{title}”", session.ObjectiveHud()[0].Text);
        Assert.NotNull(session.Pointer); // the beacon points at Luna
        Assert.Equal("first-class", session.Lessons.OfferFor("guide")!.LessonId);
        Assert.Contains(session.Events.OfType<LessonEvent>(), static e => e.Kind == LessonEventKind.ReplayRequested);

        Stage.TeleportToNpc(session, "guide");
        var opening = session.OpenTalkForClass("guide");

        Assert.Empty(opening.Lines); // the lesson speaks first
        Assert.True(session.Lessons.Engaged);
        Assert.Equal("q0-how", session.Lessons.Current!.Id); // from its first step
        Assert.Null(session.Lessons.ReplayPending);
        Assert.True(session.Lessons.IsDone("first-class")); // still done while it runs again
        Assert.Null(session.Lessons.ReplayHud);

        var again = LessonDriver.CompleteAll(session, "first-class");

        Assert.Equal(18, again.Count);
        Assert.Equal(LessonStatus.Completed, session.Lessons.StatusOf("first-class"));
    }

    [Fact]
    public void ALessonNeverCompletedCannotBePractisedAgainNorWhileAnotherIsUnderWay()
    {
        var session = AtGuide();

        Assert.False(session.Lessons.RequestReplay("personas")); // another class is under way
        Assert.False(session.Lessons.RequestReplay("no-such-lesson"));
        Assert.Null(session.Lessons.ReplayPending);
        Assert.True(session.Lessons.RequestReplay("first-class")); // the class under way: asking for it again resumes it at its teacher (L01)
        Assert.Equal("first-class", session.Lessons.ReplayPending);
    }

    [Fact]
    public void AReplayUnderWayAndAReplayAskedForSurviveASaveAndALoad()
    {
        var session = AtGuide();
        _ = LessonDriver.CompleteAll(session, "first-class");
        session.EndTalk();
        Assert.True(session.Lessons.RequestReplay("first-class"));
        var asked = SaveGame.Save(session);

        var restored = SaveGame.Load(asked, TestGame.Data, TestGame.Route, credit: CreditRules.FullTyped, bumpSession: false);

        Assert.Equal("first-class", restored.Lessons.ReplayPending);
        Assert.True(restored.Lessons.IsDone("first-class"));
        Assert.Equal(asked, SaveGame.Save(restored));

        // and half way through the replay: the lesson is in progress and still done
        Stage.TeleportToNpc(restored, "guide");
        _ = restored.OpenTalkForClass("guide");
        for (var i = 0; i < 5; i++)
        {
            _ = LessonDriver.DoStep(restored);
        }

        restored.EndTalk();
        var half = SaveGame.Save(restored);
        var again = SaveGame.Load(half, TestGame.Data, TestGame.Route, credit: CreditRules.FullTyped, bumpSession: false);

        Assert.Equal(LessonStatus.InProgress, again.Lessons.StatusOf("first-class"));
        Assert.True(again.Lessons.IsDone("first-class"));
        Assert.Null(again.Lessons.ReplayPending);
        Assert.Equal(half, SaveGame.Save(again));
        Assert.Equal(5, again.Lessons.OutcomesOf("first-class").Count);
    }

    [Fact]
    public void ASaveBeforeTheReplayWasKeptReadsACompletedLessonAsDone()
    {
        var session = AtGuide();
        _ = LessonDriver.CompleteAll(session, "first-class");
        session.EndTalk();
        var document = SaveGame.Parse(SaveGame.Save(session));
        var old = document with
        {
            Lessons = document.Lessons! with
            {
                Replay = null,
                Lessons = document.Lessons.Lessons.Select(static l => l with { EverCompleted = null }).ToArray(),
            },
        };

        var loaded = SaveGame.Load(SaveGame.Serialize(old), TestGame.Data, TestGame.Route, credit: CreditRules.FullTyped, bumpSession: false);

        Assert.True(loaded.Lessons.IsDone("first-class"));
        Assert.False(loaded.Lessons.IsDone("personas"));
    }

    // ---- The verb forms a lesson declares it teaches

    [Fact]
    public void LunasClassesDeclareTheFormsTheLearnerSaysAndOnlyThose()
    {
        // Z04: a form belongs to one lesson and is declared only where the learner says it: quieres and necesitas (Luna's questions) went with the old class.
        Assert.Equal(["querer 1 sg pres"], Book.Find("first-class")!.TaughtVerbs.Select(Show));
        Assert.Equal(["tener 1 sg pres", "tener 2 sg pres", "necesitar 1 sg pres"], Book.Find("tengo-y-necesito")!.TaughtVerbs.Select(Show));
    }

    [Fact]
    public void EveryDeclaredFormIsAWordTheLearnerMeetsInItsLesson()
    {
        foreach (var lesson in Book.Lessons)
        {
            var text = Plain(LessonText(lesson));
            foreach (var form in lesson.TaughtVerbs)
            {
                var word = form.Text(TestGame.Bundle.SpanishMorphology(), TestGame.Data.Words.NearFuture, TestGame.Data.Words.Obligation); // voy a comer for the near future (ir-a): ir's present, a and the infinitive
                Assert.True(word is not null, $"{lesson.Id}: the core has no form for {Show(form)}.");
                Assert.True(text.Contains(Plain(word), StringComparison.Ordinal), $"{lesson.Id} declares {Show(form)} ({word}) but never shows it.");
            }
        }
    }

    [Fact]
    public void EveryFormTheLessonsDeclareIsDeclaredOnceAndTheirSessionsAreInOrder()
    {
        var book = Book;

        Assert.All(book.Lessons, static l => Assert.Equal(l.TaughtVerbs.Count, l.TaughtVerbs.Distinct().Count()));
        Assert.Equal(book.Lessons.Sum(static l => l.TaughtVerbs.Count), book.Lessons.SelectMany(static l => l.TaughtVerbs).Distinct().Count()); // each form belongs to one lesson
        Assert.Equal([1, 1, 1, 2, 2, 2, 3, 3, 3, 4, 4, 4, 5, 6, 7, 8, 9, 10, 11, 12], book.Lessons.Select(static l => l.Session)); // Z14: ayer-y-manana (13) is deleted; Z10: the rebuilt lessons are sessions 2 to 5, the rest keep theirs until Z14 renumbers them
    }

    [Fact]
    public void ALessonFileMustNameItsObjectiveWhenItUnlocksLaterAndKeepItsFormsWellFormed()
    {
        string Lesson(string extra, string step = "{ \"id\": \"a\", \"type\": \"explain\", \"english\": \"E\" }") =>
            "{ \"schemaVersion\": 1, \"lessons\": [ { \"id\": \"t\", \"npc\": \"guide\", \"level\": \"a1\", \"title\": \"T\", \"english\": \"E\", " + extra + " \"steps\": [ " + step + " ] } ] }";

        Assert.Contains("objective", Assert.Throws<InvalidDataException>(() => TestGame.Lessons(Lesson("\"session\": 2,"))).Message, StringComparison.Ordinal);
        Assert.Equal(2, Assert.Single(TestGame.Lessons(Lesson("\"session\": 2, \"objective\": \"Go.\",")).Lessons).Session);
        Assert.Contains("person", Assert.Throws<InvalidDataException>(() => TestGame.Lessons(Lesson("\"verbs\": [ { \"lemma\": \"ir\", \"person\": \"4\", \"number\": \"sg\", \"tense\": \"pres\" } ],"))).Message, StringComparison.Ordinal);
        Assert.Contains("twice", Assert.Throws<InvalidDataException>(() => TestGame.Lessons(Lesson(
            "\"verbs\": [ { \"lemma\": \"ir\", \"person\": \"1\", \"number\": \"sg\", \"tense\": \"pres\" }, { \"lemma\": \"ir\", \"person\": \"1\", \"number\": \"sg\", \"tense\": \"pres\" } ],"))).Message, StringComparison.Ordinal);
        Assert.Contains("NPC", Assert.Throws<InvalidDataException>(() => TestGame.Lessons(Lesson("", "{ \"id\": \"a\", \"type\": \"explain\", \"english\": \"E\", \"npc\": \"miller\" }"))).Message, StringComparison.Ordinal);
        Assert.Contains("spoken by", Assert.Throws<InvalidDataException>(() => TestGame.Lessons(Lesson("", "{ \"id\": \"a\", \"type\": \"model\", \"line\": \"shopkeeper.need.1\", \"translation\": \"T\", \"english\": \"E\" }"))).Message, StringComparison.Ordinal);
        // C06: a do step's NPC is its trigger's npc; the old field "at" is refused, so a lesson cannot wait at an NPC by a name the matcher does not read.
        Assert.Contains("'at'", Assert.Throws<InvalidDataException>(() => TestGame.Lessons(Lesson("", "{ \"id\": \"a\", \"type\": \"do\", \"trigger\": { \"event\": \"talk_opened\", \"at\": \"shopkeeper\" }, \"english\": \"E\" }"))).Message, StringComparison.Ordinal);
    }

    // ---- The person of the answer's verb (S26 part 2)

    private static void AssertMissThenDone(VoxelSession session, string wrong, string right, string stepId, string next, string ending)
    {
        var turn = session.Say(wrong);
        Assert.True(turn.Communicated, wrong);
        Assert.DoesNotContain(turn.Errors, static e => e.Tag.StartsWith("conj.", StringComparison.Ordinal)); // no pronoun, so the core flags no person: only the verb's person is wrong
        Assert.Equal(stepId, session.Lessons.Current!.Id); // a miss: the step stays
        Assert.Equal(1, session.Lessons.Attempts);
        Assert.Contains(ending, session.Lessons.View!.Hint, StringComparison.Ordinal); // the retry names the ending
        Assert.Contains(session.Events.OfType<LessonEvent>(), e => e.Kind == LessonEventKind.Retry && e.StepId == stepId && e.Detail!.StartsWith("wrong person", StringComparison.Ordinal)); // and the log says why

        _ = session.Say(right);
        Assert.Equal(next, session.Lessons.Current!.Id);
        Assert.Equal(StepOutcome.Done, session.Lessons.OutcomesOf(session.Lessons.Active!.Id)[^1].Outcome);
    }

    [Fact]
    public void TuForYoIsAMissAtQueQuieresAndTheRetryNamesTheEnding()
    {
        var session = AtGuide();
        while (session.Lessons.Current is { } step && step.Id != "q6-what")
        {
            _ = LessonDriver.DoStep(session);
        }

        AssertMissThenDone(session, "quieres agua por favor", "quiero agua por favor", "q6-what", "q7-recap", "quiero means I want");
    }

    [Fact]
    public void TuForYoIsAMissAtTienesMaderaAndTheRetryNamesTheForm()
    {
        var session = TengoNecesitoLessonTests.AtStep("t1-have-wood");

        AssertMissThenDone(session, "tienes madera", "tengo madera", "t1-have-wood", "t1-no-water", "tengo means I have");
    }

    [Fact]
    public void AMissIsStillFailForwardAndAStepWithNoDeclaredPersonJudgesNothingOfIt()
    {
        var session = AtGuide();
        while (session.Lessons.Current is { } step && step.Id != "q5-want-water")
        {
            _ = LessonDriver.DoStep(session);
        }

        _ = session.Say("quieres agua");
        _ = session.Say("quieres fruta");
        Assert.Equal("q5-want-wood", session.Lessons.Current!.Id); // the second miss moves on (attempts, D-game-9)
        Assert.Equal(StepOutcome.MovedOn, session.Lessons.OutcomesOf("first-class")[^1].Outcome);

        const string Plain = """
            { "schemaVersion": 1, "lessons": [ { "id": "t", "npc": "guide", "level": "a1", "title": "T", "english": "E", "steps": [
              { "id": "say", "type": "repeat", "phrase": "quiero-madera", "prompt": "first-class.want", "english": "Say it." },
              { "id": "end", "type": "explain", "english": "Done." } ] } ] }
            """;
        var other = TestGame.NewSession(lessons: TestGame.Lessons(Plain));
        Stage.TeleportToNpc(other, "guide");
        _ = other.OpenTalkForClass("guide");
        Assert.True(other.Lessons.Start("t"));

        _ = other.Say("quieres madera"); // no person declared: as before, the intent is all that counts

        Assert.Equal("end", other.Lessons.Current!.Id);
        Assert.Equal(StepOutcome.Done, other.Lessons.OutcomesOf("t")[^1].Outcome);
    }

    [Fact]
    public void EveryVerbStepOfBothLessonsDeclaresItsPerson()
    {
        var expected = new Dictionary<string, string>
        {
            ["tengo-fruta"] = "1sg",
            ["necesito-agua"] = "1sg",
            ["necesito-pan"] = "1sg",
        };

        foreach (var step in Book.Lessons.SelectMany(static l => l.Steps).Where(s => s.Type is LessonStepType.Repeat or LessonStepType.Answer && expected.ContainsKey(s.Phrase!))) // a review step judges no person (X06)
        {
            Assert.Equal(expected[step.Phrase!], step.Person);
            Assert.False(string.IsNullOrWhiteSpace(step.PersonRetry), step.Id);
        }

        Assert.All(Book.Lessons.SelectMany(static l => l.Steps).Where(s => s.Type is LessonStepType.Repeat or LessonStepType.Answer && expected.ContainsKey(s.Phrase!)), s => Assert.NotNull(s.Person));
        Assert.Contains("person", Assert.Throws<InvalidDataException>(() => TestGame.Lessons(
            "{ \"schemaVersion\": 1, \"lessons\": [ { \"id\": \"t\", \"npc\": \"guide\", \"level\": \"a1\", \"title\": \"T\", \"english\": \"E\", \"steps\": [ { \"id\": \"a\", \"type\": \"explain\", \"english\": \"E\", \"person\": \"1sg\" } ] } ] }")).Message, StringComparison.Ordinal);
    }

    // ---- The new content

    [Fact]
    public void TheNewRowsAreMarkedPendingAndTheNewLinesAreInTheSpeechList()
    {
        var sheet = RouteScene.DataOf(TestGame.Bundle).Phrases;
        var added = new[]
        {
            "que-quieres", "tienes-fruta", "tengo-fruta", "necesito-agua",
            "que-quiere-luna", "que-necesita-usted", "necesito-pan",
        };

        Assert.All(added, id => Assert.NotNull(sheet.Find(id)));
        var speech = TestGame.Speech.ToDictionary(static l => l.LineId, StringComparer.Ordinal);
        Assert.Equal("mayor", speech["mayor.lesson_luna.1"].Speaker);
        Assert.Equal("shopkeeper", speech["shopkeeper.lesson_need.1"].Speaker);
        Assert.Equal("guide", speech["first-class.want.1"].Speaker);
        Assert.Equal("shopkeeper", speech["prompt.en-la-tienda.usted"].Speaker);
        Assert.All(PendingSpeech.Ids, id => Assert.True(speech.ContainsKey(id), id));
    }

    [Fact]
    public void ThePromptsOfTheVerbLessonsAllowTheNewStatementsAndNotTheRequestAtTheStall()
    {
        var prompts = TestGame.Bundle.Prompts;

        Assert.Contains("state_want", prompts["en-la-tienda.usted"].AllowedIntentIds);
        Assert.DoesNotContain("request_item", prompts["en-la-tienda.usted"].AllowedIntentIds); // a request at the stall would hand over water
        Assert.Contains("state_want", prompts["first-class.want"].AllowedIntentIds);
        Assert.DoesNotContain("request_item", prompts["first-class.want"].AllowedIntentIds); // at Luna and at the mayor nothing is handed over either
        Assert.Equal("mayor", prompts["gente-del-pueblo.she"].AgentId);
    }

    private static string Show(TaughtVerbForm form) => string.Create(CultureInfo.InvariantCulture, $"{form.Lemma} {form.Person} {form.Number} {form.Tense}");

    // Everything a lesson shows or says: the Spanish of its lines and phrases, and its English (which quotes the forms), one string of words between spaces.
    private static string LessonText(LessonDefinition lesson)
    {
        var sheet = RouteScene.DataOf(TestGame.Bundle).Phrases;
        var text = new StringBuilder(" ");
        foreach (var step in lesson.Steps)
        {
            text.Append(step.English).Append(' ').Append(step.Line?.Text).Append(' ').Append(step.Translation).Append(' ').Append(step.Help).Append(' ');
            if (step.Phrase is { } phrase)
            {
                text.Append(sheet.Find(phrase)!.Spanish).Append(' ');
            }
        }

        return text.ToString();
    }

    // Lower case, accents off, punctuation turned into spaces: so a form is found as a whole word.
    private static string Plain(string text)
    {
        var decomposed = text.Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(" ");
        foreach (var c in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            builder.Append(char.IsLetter(c) ? char.ToLowerInvariant(c) : ' ');
        }

        return builder.Append(' ').ToString();
    }
}
