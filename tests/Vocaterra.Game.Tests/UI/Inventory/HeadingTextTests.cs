using Vocaterra.Game.UI.Inventory;

namespace Vocaterra.Game.Tests.UI.Inventory;

/// <summary>I04b, I04c: what a doll column's heading says as the room shrinks.</summary>
public sealed class HeadingTextTests
{
    private static float Seven(string text) => text.Length * 7f;

    [Fact]
    public void Given_RoomForTheNoun_When_TheHeadingIsPicked_Then_ItIsTheBareNounWithoutAnArticle()
    {
        Assert.Equal("ropa", HeadingText.Pick("ropa", 64, Seven));
        Assert.Equal("apariencia", HeadingText.Pick("apariencia", 70, Seven));
    }

    [Fact]
    public void Given_RoomForNothingLonger_When_TheHeadingIsPicked_Then_ItIsTheShortMark()
    {
        Assert.Equal("apa…", HeadingText.Pick("apariencia", 36, Seven));
        Assert.Equal("ro", HeadingText.Mark("ro"));
        Assert.Equal("arm…", HeadingText.Mark("armadura"));
    }

    [Theory]
    [InlineData(10)]
    [InlineData(25)]
    [InlineData(30)]
    [InlineData(40)]
    [InlineData(60)]
    [InlineData(200)]
    public void Given_AnyRoom_When_TheShippedNounsAreFitted_Then_EachIsWholeOrCarriesTheCutMarkAndNeverABarePrefix(int room)
    {
        foreach (var noun in new[] { "ropa", "armadura", "apariencia", "cabeza", "cuerpo", "pierna", "pie", "mano", "espalda" })
        {
            var (text, _) = HeadingText.Fit(noun, room, 3, (t, step) => t.Length * (7f - step));

            Assert.True(text == noun || (text.EndsWith(HeadingText.CutMark, StringComparison.Ordinal) && noun.StartsWith(text[..^1], StringComparison.Ordinal)), $"{noun} became {text} in {room} px");
        }
    }
}
