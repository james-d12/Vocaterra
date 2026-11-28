using Vocaterra.Game.Core.Tests.TestSupport;
using Vocaterra.Game.Core.World.Options;
using Vocaterra.Game.Startup;

namespace Vocaterra.Game.Tests.Startup;

/// <summary><c>--title-terrain</c> (Q03), the scripted aid that fills the New game page's sliders, and the text a world made on the page starts with (<see cref="TerrainChoices.Format"/> into <c>--terrain</c>).</summary>
public sealed class TitleTerrainLaunchOptionsTests
{
    private static TerrainOptionData Table => TestGame.Data.TerrainOptions;

    [Fact]
    public void Given_TheFlag_When_ParsedAndChecked_Then_ItImpliesTheTitleIsNotAnAutomationFlagAndNamesTheBundlesOptions()
    {
        Assert.True(LaunchOptions.TryParse(["--screenshot", "x.png", "--title-page", "new", "--title-terrain", "mountains=150,ocean=3"], out var options, out var error), error);

        Assert.Equal("mountains=150,ocean=3", options.TitleTerrain);
        Assert.True(options.Title);
        Assert.False(options.HasAutomationFlag);
        Assert.Null(options.Terrain);
        Assert.True(options.CheckTitleTerrain(Table, out var asked, out _));
        Assert.Equal("mountains=150;ocean=3", asked!.Canonical);
        Assert.True(LaunchOptions.TryParse(["--title-terrain", "hills=50"], out var alone, out _));
        Assert.True(alone.ShowsTitle);
        Assert.Null(alone.WithoutStartFlags().TitleTerrain);
    }

    [Theory]
    [InlineData("hills")]
    [InlineData("hills=high")]
    [InlineData(",,")]
    public void Given_AMalformedList_When_Parsed_Then_ItIsRefusedAtOnce(string text)
    {
        Assert.False(LaunchOptions.TryParse(["--title-terrain", text], out _, out var error));
        Assert.Contains("--title-terrain needs", error, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("volcanoes=3", "no terrain option 'volcanoes'")]
    [InlineData("mountains=110", "not one")]
    public void Given_AnIdOrValueTheBundleRefuses_When_Checked_Then_TheMessageNamesTheFlagAndWhy(string text, string reason)
    {
        Assert.True(LaunchOptions.TryParse(["--title-terrain", text], out var options, out _));

        Assert.False(options.CheckTitleTerrain(Table, out var asked, out var message));
        Assert.Null(asked);
        Assert.StartsWith("--title-terrain: ", message, StringComparison.Ordinal);
        Assert.Contains(reason, message, StringComparison.Ordinal);
    }

    [Fact]
    public void Given_NoFlag_When_Checked_Then_NothingIsAsked()
    {
        Assert.True(LaunchOptions.TryParse([], out var options, out _));

        Assert.True(options.CheckTitleTerrain(Table, out var asked, out _));
        Assert.Null(asked);
    }

    [Fact]
    public void Given_AWorldsTerrainValues_When_FormattedAndReadAsTerrain_Then_TheOptionsAreTheSame()
    {
        var made = Table.Create([new("ocean", 3), new("mountains", 150)]);

        var text = TerrainChoices.Format(made.Values);

        Assert.Equal("mountains=150,ocean=3", text);
        Assert.True(LaunchOptions.TryParse(["--terrain", text!], out var options, out _));
        Assert.True(options.CheckTerrain(Table, out var asked, out _));
        Assert.Equal(made, asked);
        Assert.Null(TerrainChoices.Format(null));
        Assert.Null(TerrainChoices.Format(new Dictionary<string, int>()));
    }
}
