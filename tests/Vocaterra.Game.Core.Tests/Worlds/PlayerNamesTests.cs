using Vocaterra.Game.Core.Worlds;

namespace Vocaterra.Game.Core.Tests.Worlds;

/// <summary>The player's name (Z02, D-game-38): 1 to 20 letters of any script, spaces, apostrophes and hyphens, trimmed, a run of spaces one space.</summary>
public sealed class PlayerNamesTests
{
    [Theory]
    [InlineData("Sam")]
    [InlineData("Ana")]
    [InlineData("José")] // an accent
    [InlineData("Zoë")]
    [InlineData("Anne-Marie")] // a hyphen
    [InlineData("O'Brien")] // an apostrophe
    [InlineData("D’Arcy")] // a typographic apostrophe
    [InlineData("Siobhán")]
    [InlineData("Ana María")] // a space
    [InlineData("Анна")] // another script
    [InlineData("李雷")]
    [InlineData("émile")] // a combining mark
    [InlineData("𐐀𐐁")] // letters outside the basic plane
    [InlineData("A")] // one character
    [InlineData("Abcdefghijklmnopqrst")] // twenty
    public void AnAcceptableNameIsAccepted(string name) => Assert.Equal(PlayerNameProblem.None, PlayerNames.Check(name));

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t\n")]
    public void NothingIsRefusedAsEmpty(string name) => Assert.Equal(PlayerNameProblem.Empty, PlayerNames.Check(name));

    [Theory]
    [InlineData("Abcdefghijklmnopqrstu")] // twenty-one
    [InlineData("Anne-Marie Elisabeth Jones")]
    public void ALongNameIsRefused(string name) => Assert.Equal(PlayerNameProblem.TooLong, PlayerNames.Check(name));

    [Theory]
    [InlineData("R2D2")]
    [InlineData("Ana!")]
    [InlineData("123")]
    [InlineData("-")] // no letter at all
    [InlineData("'")]
    [InlineData("- '")]
    [InlineData("a_b")]
    [InlineData("a{player}")]
    [InlineData("Ana\u0007")] // a control character
    [InlineData("Ana😀")]
    public void ANameWithAnythingButLettersSpacesApostrophesAndHyphensIsRefused(string name) => Assert.Equal(PlayerNameProblem.Invalid, PlayerNames.Check(name));

    [Fact]
    public void TheNameIsTrimmedAndItsInnerSpacesCollapsed()
    {
        Assert.Equal("Ana María", PlayerNames.Clean("  Ana \t  María \n"));
        Assert.Equal(PlayerNameProblem.None, PlayerNames.Check("  Ana   María  "));
        Assert.Equal(string.Empty, PlayerNames.Clean(null));
    }

    [Fact]
    public void TheLengthIsCountedAfterCleaning()
    {
        Assert.Equal(PlayerNameProblem.None, PlayerNames.Check("  Abcdefghijklmnopqrst  ")); // 20 letters and spaces round them
        Assert.Equal(PlayerNameProblem.None, PlayerNames.Check("Abcdefghi      jklmnopqr")); // the run of spaces is one: 19
    }

    [Fact]
    public void EachProblemHasATextKeyAndNothingHasNone()
    {
        Assert.Equal("titlePlayerEmpty", PlayerNames.KeyOf(PlayerNameProblem.Empty));
        Assert.Equal("titlePlayerLong", PlayerNames.KeyOf(PlayerNameProblem.TooLong));
        Assert.Equal("titlePlayerInvalid", PlayerNames.KeyOf(PlayerNameProblem.Invalid));
        Assert.Equal(string.Empty, PlayerNames.KeyOf(PlayerNameProblem.None));
    }

    [Fact]
    public void TheDefaultNameIsAcceptable() => Assert.Equal(PlayerNameProblem.None, PlayerNames.Check(PlayerNames.Default));
}
