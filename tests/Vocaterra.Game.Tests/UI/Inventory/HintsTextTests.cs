using Vocaterra.Game.UI.Inventory;

namespace Vocaterra.Game.Tests.UI.Inventory;

/// <summary>K14 (QA-2026-11-30-ui-3): the short key hints keep the sort and trash keys, in a smaller font, before they are cut.</summary>
public sealed class HintsTextTests
{
    private const string Full = "I or Esc: close   left click: take, put, swap   right click: half, one   shift+click: wear or move   bars: sort   bin: trash";
    private const string Short = "I or Esc: close   left: take, put   right: half, one   shift: wear";

    private static float Measure(string text, int step) => text.Length * (8 - step);

    [Fact]
    public void Given_ARoomForTheLongLine_When_TheHintsArePicked_Then_ItIsUsed() =>
        Assert.Equal((Full, 0), HintsText.Pick(Full, Short, 2000, 3, Measure));

    [Fact]
    public void Given_ARoomForTheShortLinePlusTheButtonsAtASmallerFont_When_TheHintsArePicked_Then_TheButtonKeysAreKept()
    {
        var (text, step) = HintsText.Pick(Full, Short, 480, 3, Measure);

        Assert.EndsWith("bars: sort   bin: trash", text, StringComparison.Ordinal);
        Assert.StartsWith(Short, text, StringComparison.Ordinal);
        Assert.True(step > 0);
        Assert.True(Measure(text, step) <= 480);
    }

    [Fact]
    public void Given_NoRoomForTheButtonKeys_When_TheHintsArePicked_Then_TheShortLineStands() =>
        Assert.Equal((Short, 0), HintsText.Pick(Full, Short, 200, 3, Measure));
}
