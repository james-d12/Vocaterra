using Vocaterra.Game.Core.Content;
using Vocaterra.Game.Core.Language.Lessons;
using Vocaterra.Game.Core.Language.Speech;
using Vocaterra.Game.Core.Session;
using Vocaterra.Game.Core.Tests.TestSupport;

namespace Vocaterra.Game.Core.Tests.Language.Lessons;

/// <summary>
/// The lessons file of S16 (<c>game/lessons.json</c>): the shipped sample loads and means what it says, the seven step types parse with their fields, and a
/// lesson that does not hold together (an unknown phrase, a prompt that cannot recognise the phrase, a line with no pre-rendered speech, an event the game
/// never raises...) is a load error, not a surprise in a playtest.
/// </summary>
public sealed class LessonBookTests
{
    /// <summary>A lesson with every step type, on phrases and lines that exist in the bundle.</summary>
    public const string Rich = """
        { "schemaVersion": 1, "lessons": [ { "id": "rich", "npc": "guide", "level": "a1", "title": "Rich", "english": "Every step type.", "steps": [
          { "id": "read", "type": "explain", "english": "Read this." },
          { "id": "hear", "type": "model", "line": "phrase.hola", "translation": "Hello.", "english": "Listen." },
          { "id": "pick", "type": "listen", "line": "phrase.hola", "translation": "Hello.", "english": "What does she say?", "options": ["Hello", "Goodbye", "Thank you"], "correct": 0 },
          { "id": "say", "type": "repeat", "phrase": "hola", "prompt": "guide.open", "english": "Say it." },
          { "id": "reply", "type": "answer", "phrase": "gracias", "prompt": "guide.open", "line": "guide.offer_yes.1", "translation": "Of course! Here you are.", "english": "Thank her." },
          { "id": "get", "type": "do", "trigger": { "event": "item_picked_up", "detail": "fruta" }, "english": "Pick a fruit." },
          { "id": "sum", "type": "recap", "english": "Well done." } ] } ] }
        """;

    private static LessonBook Book(string json) => TestGame.Lessons(json);

    private static string Lesson(string steps, string head = "\"id\": \"t\", \"npc\": \"guide\", \"level\": \"a1\", \"title\": \"T\", \"english\": \"E\"") =>
        "{ \"schemaVersion\": 1, \"lessons\": [ { " + head + ", \"steps\": [ " + steps + " ] } ] }";

    [Fact]
    public void TheShippedLessonsAreTheGuidesIntroductionHerTwoClassesAndElevenMoreInTheBooksOrder()
    {
        var book = RouteScene.DataOf(TestGame.Bundle).Lessons;

        Assert.Equal(["first-words", "first-class", "tengo-y-necesito", "en-la-tienda", "el-pueblo", "numeros-y-pan", "gente-del-pueblo", "personas", "como-es", "ayer", "ayer-y-manana", "ayer-en-el-pueblo", "manana-en-el-pueblo", "el-mercado", "en-la-panaderia"], book.Lessons.Select(static l => l.Id));
        var lesson = book.Find("first-words")!;
        Assert.Equal(("first-words", "guide", true, 1), (lesson.Id, lesson.Npc, lesson.AutoStart, lesson.Session)); // it starts by itself when the player first talks to her
        Assert.Null(book.Find("sample"));
        Assert.Equal(15, lesson.Steps.Count); // «Hola» (Z03, the plan's 3.4; Z04b cut the second «Me llamo»): h1 to h15
        Assert.All(lesson.Steps.Select(static (s, i) => (s.Id, i)), t => Assert.StartsWith($"h{t.i + 1}-", t.Id, StringComparison.Ordinal));

        var firstClass = book.Find("first-class")!; // Luna's first class (L01, rebuilt by Z04): she offers it once the introduction is done
        Assert.Equal(("guide", false, "first-words"), (firstClass.Npc, firstClass.AutoStart, firstClass.After));
        Assert.All(firstClass.Steps.Select(static (s, i) => (s.Id, i)), t => Assert.Matches("^q[0-7]-", t.Id)); // the units of the book are the q0 to q7 prefixes
        var secondClass = book.Find("tengo-y-necesito")!; // her second class (Z04)
        Assert.Equal(("guide", false, "first-class"), (secondClass.Npc, secondClass.AutoStart, secondClass.After));
        Assert.All(secondClass.Steps, s => Assert.Matches("^t[0-6]-", s.Id));

        Assert.Equal(LessonStepType.Recap, lesson.Steps[^1].Type); // the recap of the phrases learnt closes it
        Assert.Equal(
            ["hola", "me-llamo-player", "bien-gracias", "que-tal", "otra-vez", "adios"],
            lesson.TaughtPhrases);
        Assert.Equal(
            ["bien-gracias", "que-tal", "que-es-esto", "es-madera-said", "es-agua", "no-se", "si", "no", "si-quiero-agua", "si-quiero-madera-por-favor", "no-gracias", "quiero-agua-por-favor"],
            firstClass.TaughtPhrases);
        Assert.Equal(
            ["es-una-fruta", "quiero-madera-por-favor", "si-tengo-madera", "no-tengo-agua", "tengo-madera-y-fruta", "tengo-madera-pero-no-agua", "necesito-agua", "no-gracias", "tengo-madera", "necesito-agua-pero-no-tengo", "tienes-agua-said", "mas-despacio", "gracias"],
            secondClass.TaughtPhrases);
        Assert.Equal(lesson.TaughtPhrases.Concat(firstClass.TaughtPhrases).Concat(secondClass.TaughtPhrases).Concat(book.Find("en-la-tienda")!.TaughtPhrases).Concat(book.Find("el-pueblo")!.TaughtPhrases).Concat(book.Find("numeros-y-pan")!.TaughtPhrases).Concat(book.Find("gente-del-pueblo")!.TaughtPhrases).Concat(book.Find("personas")!.TaughtPhrases).Concat(book.Find("como-es")!.TaughtPhrases).Concat(book.Find("ayer")!.TaughtPhrases).Concat(book.Find("ayer-y-manana")!.TaughtPhrases).Concat(book.Find("ayer-en-el-pueblo")!.TaughtPhrases).Concat(book.Find("manana-en-el-pueblo")!.TaughtPhrases).Concat(book.Find("el-mercado")!.TaughtPhrases).Concat(book.Find("en-la-panaderia")!.TaughtPhrases).Distinct(), book.TaughtPhrases); // quiero-madera is asked again at the start of Personas
        Assert.All(lesson.TaughtPhrases, id => Assert.True(RouteScene.DataOf(TestGame.Bundle).Phrases.Find(id)!.IsLearnerPhrase, id));
        foreach (var type in Enum.GetValues<LessonStepType>().Where(static t => t is not (LessonStepType.Recap or LessonStepType.Review)))
        {
            Assert.Contains(lesson.Steps.Concat(firstClass.Steps).Concat(book.Find("personas")!.Steps), s => s.Type == type); // built from the runner's step types: explain, model, listen, repeat, answer and do (a review needs an earlier lesson, X06)
        }

        Assert.DoesNotContain(firstClass.Steps.Concat(secondClass.Steps), static s => s.Type == LessonStepType.Do); // the fruit step went with the old class (Z04): Luna's classes are all talk
        var walk = Assert.Single(book.Find("personas")!.Steps, static s => s.Type == LessonStepType.Do);
        Assert.Equal(("talk_opened", "stall"), (walk.Event, walk.PointPlace)); // the do step the built-from-the-step-types check meets instead
        Assert.False(string.IsNullOrWhiteSpace(walk.Hud));
    }

    [Fact]
    public void TheFirstUseOfAPhraseHasItsCardAndTheEnglishThinsAfterIt()
    {
        var book = RouteScene.DataOf(TestGame.Bundle).Lessons;
        var lesson = book.Find("first-words")!;

        // The first time a phrase is asked it is a repeat step (the card is up) unless an explain step has named it in English just before (the card is not
        // needed for a word the learner has just read); every later use is an answer step (no card), with fewer words of English. The same holds in Personas (S26).
        var sheet = RouteScene.DataOf(TestGame.Bundle).Phrases;
        var taughtBefore = new HashSet<string>(StringComparer.Ordinal);
        foreach (var each in book.Lessons)
        {
            foreach (var phrase in each.TaughtPhrases.Where(id => !sheet.Find(id)!.NamesPlayer && !taughtBefore.Contains(id))) // «Me llamo {player}.» is asked in English alone, never quoted (the plan's 3.3); a phrase of an earlier lesson comes back as a warm-up (Z04)
            {
                var uses = each.Steps.Where(s => s.WaitsOnTurn && s.Phrase == phrase).ToList();
                if (uses[0].Type != LessonStepType.Repeat && !uses[0].Build) // a build step gives the English cue alone, by design (Z02)
                {
                    var spanish = sheet.Find(phrase)!.Spanish.TrimEnd('.').Split(',')[0];
                    // an explain or model step before names it, or the step itself quotes the words it asks for (S26: "say “Tengo una fruta”")
                    var named = each.Steps.Take(each.Steps.ToList().IndexOf(uses[0]) + 1).Where(static s => s.Type is LessonStepType.Explain or LessonStepType.Answer or LessonStepType.Model);
                    var whole = sheet.Find(phrase)!.Spanish.TrimEnd('.', '!', '?').TrimStart('¿', '¡'); // «Bien, gracias» is quoted whole
                    Assert.Contains(named, s => s.English.Contains(spanish, StringComparison.OrdinalIgnoreCase) || s.English.Contains(whole, StringComparison.OrdinalIgnoreCase));
                }

                Assert.All(uses.Skip(1), static s => Assert.True(s.Type == LessonStepType.Answer || s.Build, s.Id + ": a later use is an answer step, or a build step (Z02)"));
            }

            taughtBefore.UnionWith(each.TaughtPhrases);
        }

        Assert.All(lesson.Steps.Where(static s => s.Build), static s => Assert.Equal(LessonStepType.Repeat, s.Type)); // the build steps of «Hola» give the English cue alone
    }

    [Fact]
    public void NoBuildStepOfAnyShippedLessonPrintsItsSpanishAnswerInItsEnglishCue()
    {
        // Z10b: a build step (Z02) gives the English cue alone until help or a miss; a line met for the first time is not a build step. Lessons 8 to 13 are held to it as they are rebuilt.
        var book = RouteScene.DataOf(TestGame.Bundle).Lessons;
        var sheet = RouteScene.DataOf(TestGame.Bundle).Phrases;
        var builds = 0;
        foreach (var lesson in book.Lessons)
        {
            foreach (var step in lesson.Steps.Where(s => s.Build && s.Phrase is not null && sheet.Find(s.Phrase)!.Intent is not ("confirm" or "deny" or "dont_know"))) // an answer particle («No») is no spelling of an answer to give away
            {
                builds++;
                foreach (var spanish in sheet.Find(step.Phrase!)!.Spanish.Split(',', StringSplitOptions.TrimEntries).Append(sheet.Find(step.Phrase!)!.Spanish))
                {
                    var target = spanish.TrimEnd('.', '!', '?').TrimStart('¿', '¡');
                    Assert.False(target.Length > 0 && step.English.Contains(target, StringComparison.OrdinalIgnoreCase), $"{lesson.Id}/{step.Id}: the English cue prints «{target}»");
                }
            }
        }

        Assert.True(builds > 0);
    }

    [Fact]
    public void EveryLineOfEveryStepOfTheShippedLessonsHasItsFilesAndTheirEnglish()
    {
        var book = RouteScene.DataOf(TestGame.Bundle).Lessons;
        var store = new SpeechStore(Path.Combine(GameBundle.ResolveDirectory(), SpeechLines.FolderName), SpeechLines.Enumerate(TestGame.Bundle, TestGame.Nouns, RouteScene.DataOf(TestGame.Bundle).Phrases, TestGame.Data.Npcs));
        var english = RouteScene.DataOf(TestGame.Bundle).Locale;

        foreach (var step in book.Lessons.SelectMany(static l => l.Steps))
        {
            Assert.False(string.IsNullOrWhiteSpace(step.English), step.Id);
            if (step.Line is { } line)
            {
                if (!PendingSpeech.Contains(line.LineId))
                {
                    Assert.True(store.Contains(line.LineId), $"{line.LineId}.wav");
                    Assert.True(store.Contains(SpeechFiles.SlowId(line.LineId)), $"{line.LineId}.slow.wav");
                }

                Assert.False(string.IsNullOrWhiteSpace(step.Translation), step.Id);
                Assert.Equal(step.Translation, english.Line(line.LineId)); // the gloss under the line is the same in the locale's lines and in the step
            }
        }
    }

    [Fact]
    public void TheSevenStepTypesParseWithTheirFields()
    {
        var lesson = Assert.Single(Book(Rich).Lessons);

        Assert.Equal(
            [LessonStepType.Explain, LessonStepType.Model, LessonStepType.Listen, LessonStepType.Repeat, LessonStepType.Answer, LessonStepType.Do, LessonStepType.Recap],
            lesson.Steps.Select(static s => s.Type));
        Assert.Equal(["explain", "model", "listen", "repeat", "answer", "do", "recap"], lesson.Steps.Select(static s => LessonStepTypes.Of(s.Type)));
        var listen = lesson.Steps[2];
        Assert.Equal((3, 0, "phrase.hola", "Hello."), (listen.Options.Count, listen.Correct, listen.Line!.LineId, listen.Translation));
        Assert.Equal("guide", listen.Line.Speaker);
        var say = lesson.Steps[3];
        Assert.Equal(("hola", "guide.open", LessonStep.DefaultAttempts), (say.Phrase, say.Prompt, say.Attempts));
        Assert.Equal(("item_picked_up", "fruta"), (lesson.Steps[5].Event, lesson.Steps[5].Detail));
        Assert.True(say.WaitsOnTurn);
        Assert.False(lesson.Steps[5].WaitsOnTurn);
    }

    [Fact]
    public void ARepeatStepWithoutAPromptTakesTheOneOfThePhrasesRow()
    {
        var book = Book(Lesson("{ \"id\": \"s\", \"type\": \"repeat\", \"phrase\": \"pedir-agua\", \"english\": \"Ask.\", \"attempts\": 1 }"));

        var step = Assert.Single(book.Lessons[0].Steps);
        Assert.Equal(("shopkeeper.need", 1), (step.Prompt, step.Attempts));
    }

    [Theory]
    [InlineData("{ \"id\": \"s\", \"type\": \"dance\", \"english\": \"x\" }", "dance")]
    [InlineData("{ \"id\": \"s\", \"type\": \"repeat\", \"phrase\": \"no-such\", \"english\": \"x\" }", "not in the phrase sheet")]
    [InlineData("{ \"id\": \"s\", \"type\": \"repeat\", \"phrase\": \"que-necesitas\", \"english\": \"x\" }", "does not say")]
    [InlineData("{ \"id\": \"s\", \"type\": \"repeat\", \"phrase\": \"hola\", \"prompt\": \"en-la-tienda.usted\", \"english\": \"x\" }", "does not allow the intent")]
    [InlineData("{ \"id\": \"s\", \"type\": \"repeat\", \"phrase\": \"hola\", \"prompt\": \"nowhere\", \"english\": \"x\" }", "the bundle does not have")]
    [InlineData("{ \"id\": \"s\", \"type\": \"model\", \"line\": \"nowhere.1\", \"translation\": \"x\", \"english\": \"x\" }", "no pre-rendered speech line")]
    [InlineData("{ \"id\": \"s\", \"type\": \"model\", \"line\": \"phrase.hola\", \"english\": \"x\" }", "translation")]
    [InlineData("{ \"id\": \"s\", \"type\": \"listen\", \"line\": \"phrase.hola\", \"translation\": \"x\", \"english\": \"x\", \"options\": [\"a\", \"b\"], \"correct\": 2 }", "outside the options")]
    [InlineData("{ \"id\": \"s\", \"type\": \"listen\", \"line\": \"phrase.hola\", \"translation\": \"x\", \"english\": \"x\", \"options\": [\"a\"], \"correct\": 0 }", "two to four")]
    [InlineData("{ \"id\": \"s\", \"type\": \"do\", \"trigger\": { \"event\": \"the_moon_landed\" }, \"english\": \"x\" }", "not an event the game raises")]
    [InlineData("{ \"id\": \"s\", \"type\": \"do\", \"english\": \"x\" }", "no trigger")]
    [InlineData("{ \"id\": \"s\", \"type\": \"do\", \"trigger\": { \"event\": \"talk_opened\", \"npc\": \"miller\" }, \"english\": \"x\" }", "is not one of the NPCs")]
    [InlineData("{ \"id\": \"s\", \"type\": \"explain\", \"english\": \"x\", \"attempts\": 9 }", "1 to 5")]
    [InlineData("{ \"id\": \"s\", \"type\": \"explain\" }", "lesson.t.s.text")]
    [InlineData("{ \"id\": \"s\", \"type\": \"recap\", \"phrases\": [\"adios\"], \"english\": \"x\" }", "no repeat or answer step")]
    [InlineData("{ \"id\": \"s\", \"type\": \"repeat\", \"phrase\": \"pedir-agua\", \"english\": \"x\", \"holdShop\": true }", "holdShop")] // Z10: only an answer step holds the shop
    [InlineData("{ \"id\": \"s\", \"type\": \"explain\", \"english\": \"x\", \"holdShop\": \"yes\" }", "holdShop")]
    public void ALessonThatDoesNotHoldTogetherIsALoadError(string step, string problem)
    {
        var ex = Assert.Throws<InvalidDataException>(() => Book(Lesson(step)));

        Assert.Contains(problem, ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AnAnswerStepMayHoldTheShopAndNoOtherStepDoesByDefault()
    {
        var book = Book(Lesson(
            "{ \"id\": \"a\", \"type\": \"answer\", \"phrase\": \"pedir-agua\", \"prompt\": \"shopkeeper.need\", \"line\": \"phrase.hola\", \"translation\": \"x\", \"english\": \"x\", \"holdShop\": true },"
            + "{ \"id\": \"b\", \"type\": \"answer\", \"phrase\": \"pedir-agua\", \"prompt\": \"shopkeeper.need\", \"line\": \"phrase.hola\", \"translation\": \"x\", \"english\": \"x\" }"));

        Assert.Equal([true, false], book.Lessons[0].Steps.Select(static s => s.HoldShop));
    }

    [Fact]
    public void DuplicateIdsAnUnknownNpcAnEmptyLessonAndAnUnknownAfterAreRefused()
    {
        const string Step = "{ \"id\": \"s\", \"type\": \"explain\", \"english\": \"x\" }";

        Assert.Contains("twice", Assert.Throws<InvalidDataException>(() => Book(Lesson(Step + "," + Step))).Message, StringComparison.Ordinal);
        Assert.Contains("not one of the NPCs", Assert.Throws<InvalidDataException>(() => Book(Lesson(Step, "\"id\": \"t\", \"npc\": \"dragon\", \"level\": \"a1\", \"title\": \"T\", \"english\": \"E\""))).Message, StringComparison.Ordinal);
        Assert.Contains("no steps", Assert.Throws<InvalidDataException>(() => Book(Lesson(string.Empty))).Message, StringComparison.Ordinal);
        Assert.Contains("earlier lesson", Assert.Throws<InvalidDataException>(() => Book(Lesson(Step, "\"id\": \"t\", \"npc\": \"guide\", \"level\": \"a1\", \"title\": \"T\", \"english\": \"E\", \"after\": \"nope\""))).Message, StringComparison.Ordinal);
        var two = "{ \"schemaVersion\": 1, \"lessons\": [ { \"id\": \"a\", \"npc\": \"guide\", \"level\": \"a1\", \"title\": \"T\", \"english\": \"E\", \"steps\": [ " + Step + " ] }, { \"id\": \"a\", \"npc\": \"guide\", \"level\": \"a1\", \"title\": \"T\", \"english\": \"E\", \"steps\": [ " + Step + " ] } ] }";
        Assert.Contains("used twice", Assert.Throws<InvalidDataException>(() => Book(two)).Message, StringComparison.Ordinal);
        Assert.Throws<InvalidDataException>(() => Book("{ nope"));
        Assert.Throws<InvalidDataException>(() => Book("{ \"schemaVersion\": 2, \"lessons\": [] }"));
    }

    [Fact]
    public void TheLessonsAreAHashedHostFileOfTheBundleAndTheirTextIsTheLocalesOutsideIt()
    {
        var bundle = TestGame.Bundle;

        Assert.True(bundle.TryReadHostFile(GameFiles.Lessons, out _));
        Assert.Contains(GameFiles.Lessons, bundle.HostFilePaths);
        Assert.DoesNotContain("game/english.json", bundle.HostFilePaths); // the support language left the bundle (C03)
        var provenance = File.ReadAllText(Path.Combine(GameBundle.ResolveDirectory(), "provenance.json"));
        Assert.Contains("\"path\": \"game/lessons.json\", \"generatedBy\": \"hand-authored\"", provenance, StringComparison.Ordinal);
        Assert.DoesNotContain("english", File.ReadAllText(Repo.Bundle(GameFiles.Lessons)).Split('"').Where(static token => token is "english" or "title" or "translation" or "help" or "retry"));
        Assert.Equal("Hola: your first words with Luna", TestGame.Locale.Text(LessonBook.LessonId("first-words", "title")));
    }
}
