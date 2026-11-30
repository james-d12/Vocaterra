using System.Text.Json.Nodes;
using Vocaterra.Game.Core.Content;
using Vocaterra.Game.Core.Language.Phrases;
using Vocaterra.Game.Core.Tests.TestSupport;

namespace Vocaterra.Game.Core.Tests.Content;

/// <summary><c>{player}</c> (Z02): the locale fills it with the player's name, the validator knows it, a phrase's Spanish may carry it, and a world's data is made for one name.</summary>
public sealed class PlayerPlaceholderTests
{
    private static LocaleText With(string text) => TestGame.Locale.With(new Dictionary<string, string>(StringComparer.Ordinal) { ["ui.hi"] = text, ["ui.hi.one"] = text + " (one)", ["ui.hi.other"] = text + " (many)" });

    [Fact]
    public void TheLocaleFillsPlayerWithTheDefaultNameUntilItIsGivenOne()
    {
        var locale = With("Welcome, {player}!");

        Assert.Equal("Sam", locale.Player);
        Assert.Equal("Welcome, Sam!", locale.Text("ui.hi"));
        Assert.Equal("Welcome, Sam!", locale.Ui("hi"));
        Assert.Equal("Welcome, {player}!", locale.Raw("ui.hi")); // the file's text, for the checks between files
    }

    [Fact]
    public void WithPlayerFillsEveryWayTheLocaleGivesAString()
    {
        var locale = With("Welcome, {player}! {n}").WithPlayer("  Siobhán  ");

        Assert.Equal("Siobhán", locale.Player);
        Assert.Equal("Welcome, Siobhán! 3", locale.Text("ui.hi", ("n", "3")));
        Assert.Equal("Welcome, Siobhán! {n} (one)", locale.Plural("ui.hi", 1));
        Assert.Equal("Welcome, Siobhán! {n} (many)", locale.Plural("ui.hi", 4));
        Assert.Equal("Me llamo Siobhán.", locale.FillPlayer("Me llamo {player}."));
    }

    [Fact]
    public void TheNameSurvivesWithAndWithNames()
    {
        var bound = TestGame.Locale.WithPlayer("Ana");

        Assert.Equal("Ana", bound.With(new Dictionary<string, string>(StringComparer.Ordinal) { ["ui.x"] = "x" }).Player);
        Assert.Equal("Ana", bound.WithNames(new Dictionary<string, string>(StringComparer.Ordinal), new Dictionary<string, Vocaterra.Game.Core.Input.GameKey>()).Player);
        Assert.Equal("Sam", TestGame.Locale.Player); // the shared locale is not changed
    }

    [Theory]
    [InlineData("")]
    [InlineData("R2D2")]
    public void ARefusedNameIsAnArgumentException(string name) => Assert.Throws<ArgumentException>(() => TestGame.Locale.WithPlayer(name));

    [Fact]
    public void PlayerIsAKnownPlaceholderOfTheValidator()
    {
        Assert.Equal([("player", string.Empty)], LocaleText.NamePlaceholders("Hello {player}, {count}"));
        var data = TestGame.Data.WithLocale(TestGame.Data.Locale.With(new Dictionary<string, string>(StringComparer.Ordinal) { ["tip.look"] = "Hello {player}." }));

        Assert.DoesNotContain(GameDataValidator.Validate(data), static p => p.Contains("{player}", StringComparison.Ordinal));
    }

    [Fact]
    public void ThePlayerPlaceholderIsNotEatenFromTheShippedStrings()
    {
        Assert.Contains("{who}", TestGame.Locale.Raw("ui.titleWorldLine"), StringComparison.Ordinal); // the Load list names the world's player with its own value
        Assert.Equal("Ana   seed 1   T   last played P", TestGame.Locale.Text("ui.titleWorldLine", ("who", "Ana"), ("seed", "1"), ("type", "T"), ("played", "P")));
    }

    [Fact]
    public void APhrasesSpanishAndItsVariantsCarryTheName()
    {
        var locale = TestGame.Locale.With(new Dictionary<string, string>(StringComparer.Ordinal) { ["phrase.me-llamo-player.meaning"] = "I am {player}.", ["phrase.me-llamo-player.card"] = "card" }).WithPlayer("Ana");
        var root = JsonNode.Parse(GameData.HostText(TestGame.Bundle, PhraseSheet.RelativePath))!;
        root["phrases"]!.AsArray().Add(JsonNode.Parse("""{ "id": "me-llamo-player", "says": "says", "spanish": "Me llamo {player}.", "intent": "ask_name", "prompt": "smith-open", "variants": ["soy {player}"], "audioLineIds": [] }"""));

        var row = PhraseSheet.Parse(root.ToJsonString(), locale).Find("me-llamo-player")!;

        Assert.Equal("Me llamo Ana.", row.Spanish);
        Assert.Equal(["soy Ana"], row.Variants);
        Assert.Equal("I am Ana.", row.English);
        Assert.True(row.NamesPlayer);
        Assert.False(TestGame.Phrases.Find("hola")!.NamesPlayer);
    }

    [Fact]
    public void ForPlayerMakesTheDataForOneNameAndKeepsTheRest()
    {
        var data = TestGame.Data;

        var ana = data.ForPlayer("Ana");

        Assert.Same(data, data.ForPlayer("Sam")); // already the default
        Assert.Equal("Ana", ana.Locale.Player);
        Assert.Equal("Sam", data.Locale.Player);
        Assert.Same(data.Items, ana.Items);
        Assert.Equal(data.Lessons.Lessons.Select(static l => l.Id), ana.Lessons.Lessons.Select(static l => l.Id));
        Assert.Equal(data.Phrases.Rows.Count, ana.Phrases.Rows.Count);
        Assert.Equal(data.Speech.Count, ana.Speech.Count);
    }
}
