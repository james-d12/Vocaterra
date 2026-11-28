using Vocaterra.Game.Core.Scripted;
using Vocaterra.Game.Startup;

namespace Vocaterra.Game.Tests.Startup;

/// <summary>The title's scripted steps (Q04): <c>--title-do</c>, <c>--title-select</c> and <c>--main-menu</c> in a <c>--screenshot</c> run, their order against the worlds they start and end, and how the script splits into the title's steps and each world's.</summary>
public sealed class TitleScriptLaunchOptionsTests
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

    private static readonly string[] RoundTrip =
    [
        "--screenshot", "out.png", "--title-do", "new", "--title-do", "create", "--wait", "2", "--shot", "a.png", "--main-menu",
        "--title-do", "load-game", "--title-select", "1", "--title-do", "load", "--look", "90,0", "--main-menu",
        "--title-do", "back", "--shot", "t.png",
    ];

    [Fact]
    public void Given_TheRoundTripScript_When_Parsed_Then_TheStepsAreInOrderAndTheRunOpensOnTheTitle()
    {
        var options = Parse(RoundTrip);

        Assert.True(options.Title);
        Assert.True(options.ShowsTitle);
        Assert.True(options.HasTitleSteps);
        Assert.Equal(
            [ScriptStepKind.Title, ScriptStepKind.Title, ScriptStepKind.Wait, ScriptStepKind.Shot, ScriptStepKind.MainMenu, ScriptStepKind.Title, ScriptStepKind.Title, ScriptStepKind.Title, ScriptStepKind.Move, ScriptStepKind.MainMenu, ScriptStepKind.Title, ScriptStepKind.Shot],
            options.Script.Select(static s => s.Kind));
        Assert.Equal("new", options.Script[0].Value);
        Assert.Equal("select:1", options.Script[6].Value);
    }

    [Fact]
    public void Given_TheRoundTripScript_When_ItIsSplit_Then_EachWorldTakesItsStepsUpToItsMainMenu()
    {
        var options = Parse(RoundTrip);

        Assert.Equal(5, options.SegmentEnd(2)); // wait, shot, main-menu: the first world
        Assert.Equal([ScriptStepKind.Wait, ScriptStepKind.Shot, ScriptStepKind.MainMenu], options.ForWorldAt(2).Script.Select(static s => s.Kind));
        Assert.Equal(10, options.SegmentEnd(8)); // look, main-menu: the second
        Assert.Equal([ScriptStepKind.Move, ScriptStepKind.MainMenu], options.ForWorldAt(8).Script.Select(static s => s.Kind));
        Assert.Equal(options.Script.Count, options.SegmentEnd(10)); // no main-menu after: to the end
    }

    [Fact]
    public void Given_AWorldRunWithAMainMenuThenTheTitle_When_Parsed_Then_TheFirstWorldTakesTheStepsBeforeIt()
    {
        var options = Parse("--seed", "3", "--screenshot", "o.png", "--wait", "1", "--main-menu", "--title-do", "load-game", "--title-do", "load", "--wait", "1");

        Assert.Equal(2, options.SegmentEnd(0));
        Assert.Equal([ScriptStepKind.Wait, ScriptStepKind.MainMenu], options.ForWorldAt(0).Script.Select(static s => s.Kind));
    }

    [Fact]
    public void Given_ATitleStepAfterAWorldStarted_When_Parsed_Then_ItIsRefused()
    {
        Assert.Contains("act on the title", Refuse("--screenshot", "o.png", "--title-do", "new", "--title-do", "create", "--title-do", "back"), StringComparison.Ordinal);
    }

    [Fact]
    public void Given_AWorldStepBeforeAnyWorld_When_Parsed_Then_ItIsRefused()
    {
        Assert.Contains("needs a world", Refuse("--screenshot", "o.png", "--title-do", "new", "--wait", "3"), StringComparison.Ordinal);
    }

    [Fact]
    public void Given_AMainMenuAtTheTitle_When_Parsed_Then_ItIsRefused()
    {
        Assert.Contains("needs a world", Refuse("--screenshot", "o.png", "--title-do", "new", "--main-menu"), StringComparison.Ordinal);
    }

    [Fact]
    public void Given_ABadButtonOrNumber_When_Parsed_Then_TheErrorNamesTheChoices()
    {
        Assert.Contains("create", Refuse("--screenshot", "o.png", "--title-do", "open"), StringComparison.Ordinal);
        Assert.Contains("place of a world", Refuse("--screenshot", "o.png", "--title-select", "x"), StringComparison.Ordinal);
    }

    [Fact]
    public void Given_TitleStepsWithoutAScreenshot_When_Parsed_Then_TheyAreRefused()
    {
        Assert.Contains("--screenshot", Refuse("--title-do", "new"), StringComparison.Ordinal);
        Assert.Contains("--screenshot", Refuse("--main-menu"), StringComparison.Ordinal);
    }

    [Fact]
    public void Given_ATitleRunWithNoTitleSteps_When_Parsed_Then_ItIsAsItWas()
    {
        var options = Parse("--title", "--screenshot", "o.png", "--look", "90,0");

        Assert.False(options.HasTitleSteps);
        Assert.Single(options.Script); // the steps stay, and the title run ignores them as before
    }

    [Fact]
    public void TheUsageDocumentsTheNewSteps()
    {
        Assert.Contains("--title-do", LaunchOptions.Usage, StringComparison.Ordinal);
        Assert.Contains("--title-select", LaunchOptions.Usage, StringComparison.Ordinal);
        Assert.Contains("--main-menu", LaunchOptions.Usage, StringComparison.Ordinal);
    }
}
