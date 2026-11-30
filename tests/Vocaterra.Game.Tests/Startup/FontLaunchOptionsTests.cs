using Vocaterra.Game.Startup;

namespace Vocaterra.Game.Tests.Startup;

/// <summary>The <c>--font</c> launch option: the typeface of the Interface tab's Font row for the run.</summary>
public sealed class FontLaunchOptionsTests
{
    [Fact]
    public void Given_NoOption_When_Parsed_Then_TheSavedSettingDecides()
    {
        Assert.True(LaunchOptions.TryParse(["--screenshot", "x.png"], out var options, out _));

        Assert.Null(options.Font);
        Assert.Null(options.ToLaunchSettings().Font);
    }

    [Theory]
    [InlineData("lexend", 0)]
    [InlineData("atkinson", 1)]
    [InlineData("pixel", 2)]
    public void Given_AFont_When_Parsed_Then_TheOptionAndTheLaunchSettingsHoldIt(string text, int expected)
    {
        Assert.True(LaunchOptions.TryParse(["--font", text], out var options, out var error), error);

        Assert.Equal(expected, options.Font);
        Assert.Equal(expected, options.ToLaunchSettings().Font);
    }

    [Theory]
    [InlineData("comic")]
    [InlineData("Lexend")]
    [InlineData("1")]
    public void Given_AnUnknownFont_When_Parsed_Then_ItIsRefusedWithTheChoices(string text)
    {
        Assert.False(LaunchOptions.TryParse(["--font", text], out _, out var error));

        Assert.Contains("lexend, atkinson, pixel", error, StringComparison.Ordinal);
    }

    [Fact]
    public void TheUsageNamesTheOption()
    {
        Assert.Contains("--font <lexend|atkinson|pixel>", LaunchOptions.Usage, StringComparison.Ordinal);
    }
}
