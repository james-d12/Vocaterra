using Vocaterra.Game.Core.Worlds;
using Vocaterra.Game.Startup;

namespace Vocaterra.Game.Tests.Startup;

/// <summary><c>--name</c> and <c>--title-player</c> (Z02): the player's name of a run, its default, and what refuses it.</summary>
public sealed class PlayerNameLaunchOptionsTests
{
    private static LaunchOptions Parse(params string[] args)
    {
        Assert.True(LaunchOptions.TryParse(args, out var options, out var error), error);
        return options;
    }

    private static string Refuse(params string[] args)
    {
        Assert.False(LaunchOptions.TryParse(args, out _, out var error));
        return error;
    }

    [Fact]
    public void WithoutTheFlagTheNameIsNullAndTheRunUsesTheFixedDefault()
    {
        var options = Parse("--no-title", "--seed", "7");

        Assert.Null(options.PlayerName);
        Assert.Equal("Sam", options.PlayerNameOrDefault);
        Assert.Equal(PlayerNames.Default, options.PlayerNameOrDefault);
    }

    [Theory]
    [InlineData("Ana", "Ana")]
    [InlineData("  Zoë   Núñez ", "Zoë Núñez")]
    [InlineData("O'Brien-Smith", "O'Brien-Smith")]
    public void NameSetsTheNameCleaned(string given, string expected)
    {
        var options = Parse("--no-title", "--name", given);

        Assert.Equal(expected, options.PlayerName);
        Assert.Equal(expected, options.PlayerNameOrDefault);
    }

    [Theory]
    [InlineData("--seed", "7")]
    [InlineData("--world", "valley")]
    [InlineData("--playtest")]
    [InlineData("--screenshot", "a.png")]
    public void NameGoesWithTheRunsThatSkipTheTitle(params string[] others)
    {
        Assert.Equal("Ana", Parse([.. others, "--name", "Ana"]).PlayerName);
    }

    [Fact]
    public void NameDoesNotOpenOrSkipTheTitleByItself()
    {
        var options = Parse("--name", "Ana");

        Assert.True(options.ShowsTitle);
        Assert.False(options.Title);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("R2D2")]
    [InlineData("Ana!")]
    [InlineData("Abcdefghijklmnopqrstu")]
    public void ABadNameIsRefusedLikeTheOtherFlags(string name)
    {
        var error = Refuse("--no-title", "--name", name);

        Assert.StartsWith("--name needs the player's name: 1 to 20 letters, spaces, apostrophes and hyphens", error, StringComparison.Ordinal);
    }

    [Fact]
    public void NameNeedsAValue() => Assert.Equal("--name needs a value.", Refuse("--name"));

    [Fact]
    public void NameWithLoadIsRefusedBecauseTheSaveHoldsTheName()
    {
        var error = Refuse("--load", "a.save", "--name", "Ana");

        Assert.Contains("--name cannot be combined with --load", error, StringComparison.Ordinal);
        Assert.Contains("the save holds the player's name", error, StringComparison.Ordinal);
        Assert.Contains("--name cannot be combined with --load", Refuse("--name", "Ana", "--load", "a.save"), StringComparison.Ordinal);
    }

    [Fact]
    public void TitlePlayerTypesTheNameOnTheNewGamePageAndMayBeEmpty()
    {
        var options = Parse("--screenshot", "a.png", "--title-page", "new", "--title-player", string.Empty);

        Assert.True(options.Title);
        Assert.Equal(string.Empty, options.TitlePlayer);
        Assert.Equal("Ana", Parse("--title-player", "Ana").TitlePlayer);
    }

    [Fact]
    public void AWorldChosenOnTheTitleDoesNotKeepTheFirstWorldsName()
    {
        var options = Parse("--no-title", "--name", "Ana", "--title-player", "Bo").WithoutStartFlags();

        Assert.Null(options.PlayerName);
        Assert.Null(options.TitlePlayer);
    }

    [Fact]
    public void TheHelpTextNamesTheFlagsAndTheDefault()
    {
        Assert.Contains("--name <text>", LaunchOptions.Usage, StringComparison.Ordinal);
        Assert.Contains("uses Sam without it", LaunchOptions.Usage, StringComparison.Ordinal);
        Assert.Contains("--title-player <text>", LaunchOptions.Usage, StringComparison.Ordinal);
    }
}
