using Vocaterra.Game.Core.Dialogue;
using Vocaterra.Game.Core.Tests.TestSupport;
using Vocaterra.Game.Tests.UI.Common;
using Vocaterra.Game.UI.Common;
using Vocaterra.Game.UI.Hud;
using Vocaterra.Game.UI.Inventory;
using Xunit.Abstractions;

namespace Vocaterra.Game.Tests.UI.Hud;

/// <summary>
/// N05: the needs' HUD (bars, drive icons, the stage line) and the inventory's list of needs on the six canvases the two window sizes and three scales make: nothing leaves the
/// canvas, the bars, icons and line never overlap the hotbar, the objective tracker at its tallest, or the tip box (and the line under it), and what is shown follows the meters.
/// </summary>
public sealed class NeedsHudLayoutTests(ITestOutputHelper output)
{
    private static float Small(string text) => text.Length * 7f; // a stand-in font wider than the real one, as UiScaleLayoutTests uses

    private static bool Apart(PixelBox a, PixelBox b) => a.Right <= b.X || b.Right <= a.X || a.Bottom <= b.Y || b.Bottom <= a.Y;

    private static bool Inside(PixelBox box, PixelBox outer) => box.X >= outer.X && box.Y >= outer.Y && box.Right <= outer.Right && box.Bottom <= outer.Bottom;

    public static TheoryData<int, int, int> Cases => UiScaleLayoutTests.Cases;

    // The widest stage lines the game has: the longest Spanish and the longest English among them.
    private static (string Spanish, string English) LongestLine()
    {
        var data = TestGame.Data;
        var keys = Vocaterra.Game.Core.Content.GameDataValidator.HudLineKeys(data).Where(static k => k.StartsWith("need.", StringComparison.Ordinal)).ToList();
        var spanish = keys.Select(k => data.Words.HudLine(k)!).MaxBy(static t => t.Length)!;
        var english = keys.Select(k => data.Locale.Text(k)).MaxBy(static t => t.Length)!;
        return (spanish, english);
    }

    // The tip box and the "Esc: menu" line under it, as TipLayer draws them for the needs tip (the longest of the first-time tips).
    private static PixelBox TipArea(int canvasWidth)
    {
        var text = TestGame.Data.Locale.Text("tip.needs");
        var width = Math.Min(480, canvasWidth / 2);
        var rows = TextWrap.Wrap(text, width - 16, Small);
        var height = 8 + 20 + (rows.Count * 20) + 20;
        return new PixelBox(TipLayer.Margin, TipLayer.Margin, width, height + 6 + 20);
    }

    // The checklist at its tallest: three rows, as wide as the canvas lets it be.
    private static PixelBox TrackerArea(int canvasWidth) => HudLayout.ObjectiveBox(canvasWidth, canvasWidth, HudLayout.MaxObjectiveRows);

    [Theory]
    [MemberData(nameof(Cases))]
    public void TheBarsTheIconsAndTheStageLineNeverOverlapTheHotbarTheTrackerOrTheTipAtEveryScale(int windowWidth, int windowHeight, int scale)
    {
        var (width, height) = UiScale.Canvas(scale, windowWidth, windowHeight);
        var canvas = new PixelBox(0, 0, width, height);
        var hotbar = HotbarLayer.BoxFor(width, height);
        var tracker = TrackerArea(width);
        var tip = TipArea(width);
        var (spanish, english) = LongestLine();

        foreach (var withLine in new[] { false, true })
        {
            var needs = NeedsHudLayout.Place(width, height, withLine ? spanish : null, withLine ? english : null, Small);
            Assert.Equal(hotbar.Width, needs.Block.Width);
            Assert.Equal(hotbar.X, needs.Block.X);
            Assert.Equal(withLine, needs.Line.HasValue);
            Assert.True(Inside(needs.Centre, needs.Block));
            Assert.Equal(needs.Centre.X - needs.Block.X, needs.Block.Right - needs.Centre.Right);
            Assert.True(needs.Centre.Width >= 108);
            var raise = BreathHudLayout.RaiseAbove(width, height, needs);
            var bubbles = BreathHudLayout.Bubbles(width, height, raise);
            foreach (var box in new[] { needs.Block, needs.Line }.OfType<PixelBox>())
            {
                Assert.True(Inside(box, canvas));
                Assert.True(Apart(box, hotbar) && Apart(box, tracker) && Apart(box, tip));
                Assert.All(bubbles, bubble => Assert.True(Apart(bubble, box) && Inside(bubble, canvas) && Apart(bubble, tracker)));
            }

            Assert.True(needs.Line is null || Apart(needs.Block, needs.Line.Value));
        }

        Assert.Equal(0, BreathHudLayout.RaiseAbove(width, height, null));
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void TheInventoryHoldsTheFiveNeedsUnderItsSlotsAtEveryScale(int windowWidth, int windowHeight, int scale)
    {
        var (width, height) = UiScale.Canvas(scale, windowWidth, windowHeight);
        var layout = new InventoryLayout(width, height, 40, 5);
        var canvas = new PixelBox(0, 0, width, height);

        Assert.True(Inside(layout.Panel, canvas), $"the panel {layout.Panel} is outside the canvas {width}x{height}");
        var cells = Enumerable.Range(0, 40).Select(layout.Cell).ToList();
        Assert.All(cells, cell => Assert.True(Inside(cell, layout.Panel)));
        var lastRowBottom = cells.Max(static c => c.Bottom);
        Assert.True(lastRowBottom <= layout.NeedsTop, "the needs' list starts under the last row of slots");
        var needsBottom = layout.NeedsTop + (5 * layout.NeedsRowStep);
        Assert.True(needsBottom <= layout.Panel.Bottom - layout.HintsOffset, "the needs' list ends above the key hints");
        Assert.True(layout.HintsOffset >= 20 && layout.Panel.Bottom - layout.HintsOffset + 14 <= layout.Panel.Bottom, "the key hints stay inside the panel");
        Assert.True(layout.DividerY >= 26, "the title sits above the rule");
        output.WriteLine($"{width}x{height}: slots {layout.CellWidth} x {layout.CellHeight}, compact {layout.Compact}, tight {layout.Tight}, panel {layout.Panel}");
    }

    [Fact]
    public void WithoutTheNeedsTheInventoryIsWhatItWas()
    {
        var plain = new InventoryLayout(800, 600, 40);
        Assert.False(plain.Tight);
        Assert.Equal(44, plain.GridTop - plain.Panel.Y);
        Assert.Equal(36, plain.DividerY);
        Assert.Equal(26, plain.HintsOffset);
        Assert.Equal(16 + 44 + (plain.Cell(39).Bottom - plain.GridTop) + (2 * plain.Gap) + plain.SortButton.Height + 34 + 8, plain.Panel.Height); // the slots, then the buttons' row under them (I04), the footer and the padding
    }

    [Fact]
    public void WaypointKeepsItsColumnAndLiftsOnlyWhenItWouldCoverTheAnnouncementOrMeters()
    {
        var needs = NeedsHudLayout.Place(1280, 720, "Tengo hambre.", "I'm hungry.", Small);
        var line = needs.Line!.Value;
        var label = new PixelBox(line.X, line.Y, 120, Called.Height);
        var moved = Called.AboveNeeds(label, needs);
        Assert.Equal(label.X, moved.X);
        Assert.Equal(line.Y - Called.Margin, moved.Bottom);
        var side = label with { X = line.Right + 2 };
        Assert.Equal(side, Called.AboveNeeds(side, needs));
        var lower = side with { Y = needs.Block.Y };
        Assert.Equal(needs.Block.Y - Called.Margin, Called.AboveNeeds(lower, needs).Bottom);
    }

    [Fact]
    public void StaminaHasOneLimitAndNeverFillsPastIt()
    {
        Assert.Equal((32, 65), NeedsHudLayout.GaugeWidths(100, 0.32, 0.65));
        Assert.Equal((65, 65), NeedsHudLayout.GaugeWidths(100, 0.95, 0.65));
        Assert.Equal((100, 100), NeedsHudLayout.GaugeWidths(100, 1, 1));
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(0.001, 1)]
    [InlineData(0.25, 4)]
    [InlineData(0.5, 8)]
    [InlineData(0.55, 9)]
    [InlineData(1, 16)]
    [InlineData(2, 16)]
    public void TheRowsUseHalfIconsAndShowTheLastSliverOfAReserve(double reserve, int halves)
    {
        var row = Enumerable.Range(0, NeedsHudLayout.Slots).Select(slot => NeedsHudLayout.Halves(reserve, slot)).ToList();
        Assert.Equal(halves, row.Sum());
        Assert.All(row, n => Assert.InRange(n, 0, 2));
        Assert.True(row.Count(n => n == 1) <= 1);
        Assert.Equal(row.OrderDescending(), row);
    }
}
