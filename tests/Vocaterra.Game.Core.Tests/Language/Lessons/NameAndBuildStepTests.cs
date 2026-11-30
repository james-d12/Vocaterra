using System.Text.Json.Nodes;
using Vocaterra.Game.Core.Content;
using Vocaterra.Game.Core.Event;
using Vocaterra.Game.Core.Language.Lessons;
using Vocaterra.Game.Core.Language.Phrases;
using Vocaterra.Game.Core.Language.Speech;
using Vocaterra.Game.Core.Language.Words;
using Vocaterra.Game.Core.Session;
using Vocaterra.Game.Core.Tests.TestSupport;

namespace Vocaterra.Game.Core.Tests.Language.Lessons;

/// <summary>
/// The name steps and the build step of Z02, with fixture lessons (not in <c>content/game-v1</c>, whose lesson is Z03's): an <c>answer</c> step whose phrase is <c>ask_name</c> and takes the first person credits any name
/// said, and none; the joined step «Hola, me llamo {player}.» credits the line read through <see cref="Vocaterra.Game.Core.Npc.Greeting.Rest(string, Vocaterra.Game.Core.Language.Words.GameWords)"/>; <c>{player}</c> is the player's name wherever the
/// lesson shows text; and a <c>build</c> step keeps the phrase's Spanish off the strip until help, or a turn that did not work, shows it.
/// </summary>
public sealed class NameAndBuildStepTests
{
    private const string Names = """
        { "schemaVersion": 1, "lessons": [ { "id": "names", "npc": "smith", "level": "a1", "title": "Names for {player}", "english": "Tell the smith your name, {player}.", "autoStart": false, "steps": [
          { "id": "say-name", "type": "answer", "phrase": "me-llamo-player", "prompt": "smith-open", "line": "smith_name.1", "translation": "I am called Domingo. And you, {player}?", "english": "Say: my name is {player}.", "help": "Say: Me llamo {player}.", "retry": "Not quite, {player}. Say: Me llamo, and your name.", "person": "1sg", "personRetry": "That is you: say me llamo, {player}." },
          { "id": "say-hello-name", "type": "answer", "phrase": "hola-me-llamo-player", "prompt": "smith-open", "line": "smith_name.1", "translation": "I am called Domingo. And you?", "english": "Greet him and say your name.", "retry": "Greet him, then say your name." },
          { "id": "build-name", "type": "repeat", "phrase": "me-llamo-player", "prompt": "smith-open", "english": "Build it: my name is {player}.", "help": "It is: Me llamo {player}." },
          { "id": "sum", "type": "recap", "english": "You said:" }
        ] } ] }
        """;

    private static (VoxelSession Session, string Player) NameSession(string player = "Ana")
    {
        var strings = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["phrase.me-llamo-player.meaning"] = "My name is {player}.",
            ["phrase.me-llamo-player.card"] = "me llamo = I am called · {player} = you",
            ["phrase.hola-me-llamo-player.meaning"] = "Hello, my name is {player}.",
            ["phrase.hola-me-llamo-player.card"] = "hola = hello · me llamo = I am called",
        };
        var locale = TestGame.Locale.With(strings).WithPlayer(player);
        var root = JsonNode.Parse(GameData.HostText(TestGame.Bundle, PhraseSheet.RelativePath))!;
        var rows = root["phrases"]!.AsArray();
        rows.Add(JsonNode.Parse("""{ "id": "me-llamo-player", "says": "says", "spanish": "Me llamo {player}.", "intent": "ask_name", "prompt": "smith-open", "variants": [], "audioLineIds": [] }"""));
        rows.Add(JsonNode.Parse("""{ "id": "hola-me-llamo-player", "says": "says", "spanish": "Hola, me llamo {player}.", "intent": "ask_name", "prompt": "smith-open", "variants": [], "audioLineIds": [] }"""));
        var sheet = PhraseSheet.Parse(root.ToJsonString(), locale);
        var data = TestGame.Data.WithLocale(locale).WithPhrases(sheet);
        var (file, lessonStrings) = LocaleFixture.SplitLessons(Names);
        var book = LessonBook.Parse(file, sheet, data.Speech, TestGame.Bundle.Prompts, locale.With(lessonStrings), data.Npcs.Ids);
        var session = new VoxelSession(data, TestGame.Seed, GuideSession.DefaultStartedAt, TestGame.Route(), CreditRules.FullTyped, book);
        Stage.TeleportToNpc(session, "smith");
        _ = session.OpenTalk("smith");
        Assert.True(session.Lessons.Start("names"));
        return (session, player);
    }

    private static VoxelSession AtGuide(string lesson)
    {
        var session = TestGame.NewSession(lessons: TestGame.Lessons(lesson));
        Stage.TeleportToNpc(session, "guide");
        _ = session.OpenTalk("guide");
        return session;
    }

    // ---- The name step.

    [Theory]
    [InlineData("me llamo ana")] // the chosen name
    [InlineData("me llamo james")] // another name, which is never wrong
    [InlineData("me llamo siobhan")] // a name the model would not know
    [InlineData("me llamo")] // the name lost to the recognizer's [unk]
    public void TheNameStepCreditsMeLlamoWithAnyNameAndWithNone(string said)
    {
        var (session, _) = NameSession();

        var turn = session.Say(said);

        Assert.Equal("ask_name", turn.Intent);
        Assert.Equal(said, turn.Line); // grading uses what the player said: the core never saw {player}
        Assert.Equal(("say-name", StepOutcome.Done), session.Lessons.OutcomesOf("names").Single());
        Assert.Equal("say-hello-name", session.Lessons.Current!.Id);
    }

    [Fact]
    public void ComoTeLlamasIsTheWrongPersonAndGetsThePersonRetry()
    {
        var (session, _) = NameSession();

        var turn = session.Say("¿cómo te llamas?");

        Assert.Equal("ask_name", turn.Intent);
        Assert.Empty(session.Lessons.OutcomesOf("names")); // not credited
        Assert.Equal("say-name", session.Lessons.Current!.Id);
        Assert.Equal("That is you: say me llamo, Ana.", session.Lessons.View!.Hint); // the person retry, with the name in it
        Assert.Contains(session.Events.OfType<Vocaterra.Game.Core.Event.LessonEvent>(), static e => e.Kind == Vocaterra.Game.Core.Event.LessonEventKind.Retry && e.Detail!.StartsWith("wrong person", StringComparison.Ordinal));
    }

    // ---- The joined step.

    [Theory]
    [InlineData("hola me llamo ana")]
    [InlineData("hola me llamo siobhan")]
    [InlineData("hola me llamo")]
    [InlineData("hola, me llamo ana")]
    public void TheJoinedStepCreditsAGreetingThenMeLlamo(string said)
    {
        var (session, _) = NameSession();
        _ = session.Say("me llamo ana"); // the first step

        var turn = session.Say(said);

        Assert.Equal("ask_name", turn.Intent); // the line was read through Greeting.Rest, as the NPCs' turns are: the rest answers
        Assert.Equal(("say-hello-name", StepOutcome.Done), session.Lessons.OutcomesOf("names")[1]);
    }

    [Fact]
    public void ABareHolaAtTheJoinedStepGetsTheOrdinaryRetry()
    {
        var (session, _) = NameSession();
        _ = session.Say("me llamo ana");

        var turn = session.Say("hola");

        Assert.Equal("greet", turn.Intent);
        Assert.Single(session.Lessons.OutcomesOf("names")); // only the first step is done
        Assert.Equal("say-hello-name", session.Lessons.Current!.Id);
        Assert.Equal("Greet him, then say your name.", session.Lessons.View!.Hint);
    }

    // ---- {player} in what the lesson shows.

    [Fact]
    public void ThePlayersNameFillsTheLessonsTextTheTranslationTheHelpTheRetryAndTheRecap()
    {
        var (session, _) = NameSession("Siobhán");
        var book = session.Lessons.Book;

        Assert.Equal("Names for Siobhán", book.Find("names")!.Title);
        Assert.Equal("Tell the smith your name, Siobhán.", book.Find("names")!.English);
        var view = session.Lessons.View!;
        Assert.Equal("Say: my name is Siobhán.", view.English);
        Assert.Equal("I am called Domingo. And you, Siobhán?", view.Translation);

        Assert.True(session.Lessons.Help());
        Assert.Equal("Say: Me llamo Siobhán.", session.Lessons.View!.Hint);

        _ = session.Say("me llamo"); // done; the hello step is next
        _ = session.Say("hola me llamo"); // done; the build step is next
        _ = session.Say("me llamo siobhán"); // done; the recap
        var recap = session.Lessons.View!;
        Assert.Equal(["Me llamo Siobhán. = My name is Siobhán.", "Hola, me llamo Siobhán. = Hello, my name is Siobhán."], recap.RecapLines);
    }

    [Fact]
    public void APhrasesSpanishCarriesThePlayersNameOnTheStripAndTheSheet()
    {
        var (session, _) = NameSession("Ana");
        _ = session.Say("me llamo");
        _ = session.Say("hola me llamo");

        Assert.Equal("build-name", session.Lessons.Current!.Id);
        Assert.True(session.Lessons.Help()); // the build step shows its Spanish after help
        Assert.Equal("Me llamo Ana.", session.Lessons.View!.Spanish);
        var row = session.Phrases.Find("me-llamo-player")!;
        Assert.Equal("Me llamo Ana.", row.Spanish);
        Assert.Equal("My name is Ana.", row.English);
        Assert.True(row.NamesPlayer);
        Assert.Equal("Hola, me llamo Ana.", session.Phrases.Find("hola-me-llamo-player")!.Spanish);
    }

    [Fact]
    public void APhraseThatCarriesTheNameIsNeverRecorded()
    {
        var (session, _) = NameSession();

        Assert.DoesNotContain(SpeechLines.Enumerate(TestGame.Bundle, TestGame.Nouns, session.Phrases, session.Data.Npcs), static l => l.LineId.Contains("llamo-player", StringComparison.Ordinal));
        Assert.Contains(SpeechLines.Enumerate(TestGame.Bundle, TestGame.Nouns, session.Phrases, session.Data.Npcs), static l => l.LineId == "phrase.hola");
    }

    // ---- The build step.

    private const string BuildHola = "{ \"id\": \"say\", \"type\": \"repeat\", \"phrase\": \"hola\", \"prompt\": \"guide-open\", \"english\": \"Say hello.\", \"help\": \"Say: Hola.\", \"retry\": \"Not quite. Say: Hola.\", \"build\": true }";

    private static string Lesson(string steps) =>
        "{ \"schemaVersion\": 1, \"lessons\": [ { \"id\": \"t\", \"npc\": \"guide\", \"level\": \"a1\", \"title\": \"T\", \"english\": \"E\", \"autoStart\": false, \"steps\": [ " + steps + " ] } ] }";

    [Fact]
    public void ABuildStepShowsItsEnglishAndNoSpanishWhileItWaits()
    {
        var session = AtGuide(Lesson(BuildHola));
        Assert.True(session.Lessons.Start("t"));

        var view = session.Lessons.View!;

        Assert.Equal("Say hello.", view.English);
        Assert.Null(view.Spanish);
        Assert.Null(view.Hint);
        Assert.True(session.Lessons.Current!.Build);
        Assert.False(session.Lessons.Focus!.Card); // the support card would show the phrase
    }

    [Fact]
    public void ABuildStepShowsTheSpanishAfterHelp()
    {
        var session = AtGuide(Lesson(BuildHola));
        Assert.True(session.Lessons.Start("t"));

        Assert.True(session.Lessons.Help());

        var view = session.Lessons.View!;
        Assert.Equal("Hola.", view.Spanish);
        Assert.Equal("Say: Hola.", view.Hint);
    }

    [Fact]
    public void ABuildStepShowsTheRightSpanishAfterATurnThatDidNotWork()
    {
        var session = AtGuide(Lesson(BuildHola));
        Assert.True(session.Lessons.Start("t"));

        _ = session.Say("gracias");

        var view = session.Lessons.View!;
        Assert.Equal("Hola.", view.Spanish);
        Assert.Equal("Not quite. Say: Hola.", view.Hint);
        Assert.Empty(session.Lessons.OutcomesOf("t"));
    }

    [Fact]
    public void ABuildStepGradesRetriesAndFailsForwardAsAnyStepDoes()
    {
        var session = AtGuide(Lesson(BuildHola + "," + "{ \"id\": \"read\", \"type\": \"explain\", \"english\": \"Read this.\" }"));
        Assert.True(session.Lessons.Start("t"));

        _ = session.Say("gracias");
        Assert.Equal("say", session.Lessons.Current!.Id); // the first miss is a retry
        _ = session.Say("adiós");

        Assert.Equal("read", session.Lessons.Current!.Id); // the second moves on (the default two attempts)
        Assert.Equal(("say", StepOutcome.MovedOn), session.Lessons.OutcomesOf("t").Single());
    }

    [Fact]
    public void ABuildStepIsDoneByTheRightPhraseAndTheNextStepShowsAsItAlwaysDoes()
    {
        var session = AtGuide(Lesson(BuildHola + "," + "{ \"id\": \"say2\", \"type\": \"repeat\", \"phrase\": \"gracias\", \"prompt\": \"guide-open\", \"english\": \"Say thanks.\" }"));
        Assert.True(session.Lessons.Start("t"));

        _ = session.Say("hola");

        Assert.Equal(("say", StepOutcome.Done), session.Lessons.OutcomesOf("t").Single());
        Assert.Equal("Gracias.", session.Lessons.View!.Spanish); // the step without the flag shows its phrase
    }

    [Fact]
    public void ABuildAnswerStepStillShowsTheNpcsLine()
    {
        var session = AtGuide(Lesson("{ \"id\": \"reply\", \"type\": \"answer\", \"phrase\": \"gracias\", \"prompt\": \"guide-open\", \"line\": \"guide_offer_yes.1\", \"translation\": \"Of course! Here you are.\", \"english\": \"Thank her.\", \"build\": true }"));
        Assert.True(session.Lessons.Start("t"));

        var view = session.Lessons.View!;

        Assert.Equal("Thank her.", view.English);
        Assert.Equal(TestGame.Speech.Single(static l => l.LineId == "guide_offer_yes.1").Text, view.Spanish);
        Assert.Equal("Of course! Here you are.", view.Translation);
    }

    [Theory]
    [InlineData("{ \"id\": \"read\", \"type\": \"explain\", \"english\": \"Read.\", \"build\": true }", "goes with a repeat or answer step")]
    [InlineData("{ \"id\": \"say\", \"type\": \"repeat\", \"phrase\": \"hola\", \"prompt\": \"guide-open\", \"english\": \"Say.\", \"build\": \"yes\" }", "true or false")]
    public void ABuildFlagThatDoesNotHoldIsALoadError(string step, string problem)
    {
        var ex = Assert.Throws<InvalidDataException>(() => TestGame.Lessons(Lesson(step)));

        Assert.Contains(problem, ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ABuildFlagOfFalseIsAnOrdinaryStep()
    {
        var session = AtGuide(Lesson(BuildHola.Replace("\"build\": true", "\"build\": false", StringComparison.Ordinal)));
        Assert.True(session.Lessons.Start("t"));

        Assert.False(session.Lessons.Current!.Build);
        Assert.Equal("Hola.", session.Lessons.View!.Spanish);
    }

    [Fact]
    public void TheLessonSchemaKnowsTheBuildFlag()
    {
        var schema = File.ReadAllText(Repo.Path("content", "schema", "lesson.schema.json"));

        Assert.Contains("\"build\": {", schema, StringComparison.Ordinal);
    }
}
