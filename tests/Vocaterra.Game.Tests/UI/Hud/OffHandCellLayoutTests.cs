using Vocaterra.Game.Core.Tests.TestSupport;
using Vocaterra.Game.Tests.UI.Common;
using Vocaterra.Game.UI.Common;
using Vocaterra.Game.UI.Hud;
using Xunit.Abstractions;

namespace Vocaterra.Game.Tests.UI.Hud;

/// <summary>I04b: the off-hand cell left of the hotbar: set apart by a gap, clear of the needs' HUD and the bubble meter at every canvas the window sizes and scales make, and the hotbar where it was with nothing in the off-hand.</summary>
public sealed class OffHandCellLayoutTests(ITestOutputHelper output)
{
    private static float Small(string text) => text.Length * 7f;

    private static bool Apart(PixelBox a, PixelBox b) => a.Right <= b.X || b.Right <= a.X || a.Bottom <= b.Y || b.Bottom <= a.Y;

    public static TheoryData<int, int, int> Cases => UiScaleLayoutTests.Cases;

    [Theory]
    [MemberData(nameof(Cases))]
    public void Given_AnyCanvas_When_TheOffHandCellIsPlaced_Then_ItIsOneSlotLeftOfTheHotbarWithAGapOrAboveItsLeftEndWhereThereIsNoRoom(int windowWidth, int windowHeight, int scale)
    {
        var (width, height) = UiScale.Canvas(scale, windowWidth, windowHeight);
        var hotbar = HotbarLayer.BoxFor(width, height);

        var cell = HotbarLayer.OffHandBoxFor(width, height);

        Assert.Equal(HotbarLayer.SlotSize, cell.Width);
        Assert.Equal(HotbarLayer.SlotSize, cell.Height);
        Assert.True(HotbarLayer.OffHandGap > HotbarLayer.Gap, "the cell is set apart by more than the hotbar's own gap");
        Assert.True(cell.X >= 0 && cell.Y >= 0 && cell.Right <= width, $"the cell {cell} leaves the canvas {width}x{height}");
        Assert.True(Apart(cell, hotbar), $"the cell {cell} overlaps the hotbar {hotbar}");
        if (HotbarLayer.OffHandAbove(width, height))
        {
            Assert.Equal(hotbar.X, cell.X);
            Assert.Equal(HotbarLayer.OffHandGap, hotbar.Y - cell.Bottom);
        }
        else
        {
            Assert.Equal(hotbar.Y, cell.Y);
            Assert.Equal(HotbarLayer.OffHandGap, hotbar.X - cell.Right);
            Assert.True(cell.X >= HudLayout.Margin);
        }
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void Given_AnyCanvas_When_TheNeedsHudIsPlacedWithAnOffHand_Then_NothingOfItOverlapsTheOffHandCellTheHotbarOrTheBubbles(int windowWidth, int windowHeight, int scale)
    {
        var (width, height) = UiScale.Canvas(scale, windowWidth, windowHeight);
        var cell = HotbarLayer.OffHandBoxFor(width, height);
        var hotbar = HotbarLayer.BoxFor(width, height);
        var spanish = TestGame.Data.Words.HudLine("need.thirst.4")!;
        var english = TestGame.Data.Locale.Text("need.thirst.4");
        var needs = NeedsHudLayout.Place(width, height, spanish, english, Small, offHand: true);
        Assert.True(Apart(needs.Block, cell) && Apart(needs.Block, hotbar));
        Assert.True(Apart(needs.Line!.Value, cell) && Apart(needs.Line.Value, hotbar));
        Assert.Equal(hotbar.Right, needs.Block.Right);
        Assert.True(needs.Centre.Width >= 108);
        var raise = BreathHudLayout.RaiseAbove(width, height, needs);
        Assert.All(BreathHudLayout.Bubbles(width, height, raise), bubble =>
            Assert.True(Apart(bubble, cell) && Apart(bubble, needs.Block) && Apart(bubble, needs.Line.Value)));
        output.WriteLine($"{width}x{height}: cell {cell}, hotbar {hotbar}, needs {needs.Block}");
    }

    [Theory]
    [InlineData(1920, 1080)]
    [InlineData(1280, 720)]
    [InlineData(533, 400)]
    public void Given_ACanvas_When_TheHotbarIsPlaced_Then_ItsTenSlotsAreCentredAndNoOffHandReserveMovesThem(int width, int height)
    {
        var hotbar = HotbarLayer.BoxFor(width, height);
        var expectedWidth = (10 * HotbarLayer.SlotSize) + (9 * HotbarLayer.Gap);

        Assert.Equal(new PixelBox((width - expectedWidth) / 2, height - HotbarLayer.SlotSize - HotbarLayer.Bottom, expectedWidth, HotbarLayer.SlotSize), hotbar);
    }
}
