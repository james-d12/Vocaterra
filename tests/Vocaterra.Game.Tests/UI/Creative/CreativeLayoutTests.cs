using Vocaterra.Game.Core.Tests.TestSupport;
using Vocaterra.Game.Tests.TestSupport;
using Vocaterra.Game.UI.Common;
using Vocaterra.Game.UI.Creative;

namespace Vocaterra.Game.Tests.UI.Creative;

/// <summary>J01: the craft-anything screen's layout: on the canvas at every window size and text scale, a click finds the cell under it (with a scroll), the pane never covers a cell, and its texts fit in the widest face.</summary>
public sealed class CreativeLayoutTests
{
    private static readonly (int Width, int Height)[] Windows = [(800, 600), (1280, 720), (1920, 1080)];
    private static readonly int[] Scales = [100, 125, 150];

    public static TheoryData<int, int, int, int> Cases
    {
        get
        {
            var data = new TheoryData<int, int, int, int>();
            foreach (var (width, height) in Windows)
            {
                foreach (var scale in Scales)
                {
                    foreach (var matches in new[] { 0, 5, 37, 250 })
                    {
                        data.Add(width, height, scale, matches);
                    }
                }
            }

            return data;
        }
    }

    private static bool Inside(PixelBox box, PixelBox outer) => box.X >= outer.X && box.Y >= outer.Y && box.Right <= outer.Right && box.Bottom <= outer.Bottom;

    private static bool Overlaps(PixelBox a, PixelBox b) => a.X < b.Right && b.X < a.Right && a.Y < b.Bottom && b.Y < a.Bottom;

    [Theory]
    [MemberData(nameof(Cases))]
    public void ThePieceStayOnTheCanvasAndTheCellsAndThePaneNeverTouch(int windowWidth, int windowHeight, int scale, int matches)
    {
        var (width, height) = UiScale.Canvas(scale, windowWidth, windowHeight);
        var canvas = new PixelBox(0, 0, width, height);
        var first = new CreativeLayout(width, height, matches);
        for (var scroll = 0; scroll <= first.MaxScroll; scroll++)
        {
            var layout = new CreativeLayout(width, height, matches, scroll);
            Assert.True(Inside(layout.Panel, canvas), $"{width}x{height}: the panel {layout.Panel} is off the canvas");
            Assert.True(Inside(layout.Search, layout.Panel));
            Assert.True(Inside(layout.Pane, layout.Panel));
            Assert.True(layout.Columns >= 1 && layout.VisibleRows >= 1);
            Assert.True(layout.FooterY + 16 <= layout.Y + layout.Height, "the hints run off the panel");
            for (var i = 0; i < matches; i++)
            {
                if (layout.CellBox(i) is not { } cell)
                {
                    continue;
                }

                Assert.True(Inside(cell, layout.Panel), $"cell {i} is off the panel");
                Assert.True(cell.Bottom <= layout.BodyTop + layout.BodyHeight, $"cell {i} runs into the footer");
                Assert.False(Overlaps(cell, layout.Pane), $"cell {i} is under the pane");
                Assert.False(Overlaps(cell, layout.Search));
            }

            if (layout.Scrolls)
            {
                Assert.True(Inside(layout.Thumb, layout.Track));
                Assert.False(Overlaps(layout.Track, layout.Pane));
            }
        }
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void AClickOnACellFindsItsMatchWithAnyScrollAndTheGapsAndThePaneFindNone(int windowWidth, int windowHeight, int scale, int matches)
    {
        var (width, height) = UiScale.Canvas(scale, windowWidth, windowHeight);
        var max = new CreativeLayout(width, height, matches).MaxScroll;
        foreach (var scroll in new[] { 0, max / 2, max })
        {
            var layout = new CreativeLayout(width, height, matches, scroll);
            var shown = 0;
            for (var i = 0; i < matches; i++)
            {
                if (layout.CellBox(i) is not { } cell)
                {
                    Assert.True(i / layout.Columns < layout.Scroll || i / layout.Columns >= layout.Scroll + layout.VisibleRows);
                    continue;
                }

                shown++;
                Assert.Equal(i, layout.CellAt(cell.X, cell.Y));
                Assert.Equal(i, layout.CellAt(cell.Right - 1, cell.Bottom - 1));
                Assert.NotEqual(i, layout.CellAt(cell.Right, cell.Y)); // the gap is no cell of this one
                Assert.NotEqual(i, layout.CellAt(cell.X, cell.Y - 1));
            }

            Assert.Equal(Math.Min(matches - (layout.Scroll * layout.Columns), layout.VisibleRows * layout.Columns), shown);
            Assert.Null(layout.CellAt(layout.Pane.X + 4, layout.Pane.Y + 4));
            Assert.Null(layout.CellAt(-3, -3));
            Assert.Null(layout.CellAt(layout.GridX, layout.BodyTop - 2));
        }
    }

    [Fact]
    public void WithAScrollTheTopRowIsTheScrollsRow()
    {
        var layout = new CreativeLayout(1280, 720, 200, 3);

        Assert.Equal(3 * layout.Columns, layout.CellAt(layout.GridX + 2, layout.BodyTop + 2));
        Assert.Null(layout.CellBox(0));
        Assert.Equal(new PixelBox(layout.GridX, layout.BodyTop, layout.Cell, layout.Cell), layout.CellBox(3 * layout.Columns));
    }

    [Fact]
    public void AScrollPastTheEndIsHeldAtTheEndAndTheLastCellIsReachable()
    {
        var layout = new CreativeLayout(800, 600, 250, 10_000);

        Assert.Equal(layout.MaxScroll, layout.Scroll);
        var last = layout.CellBox(249);
        Assert.NotNull(last);
        Assert.Equal(249, layout.CellAt(last!.Value.X + 1, last.Value.Y + 1));
    }

    [Theory]
    [InlineData(100)]
    [InlineData(125)]
    [InlineData(150)]
    public void TheTextsFitTheirPlacesInTheWidestOfTheThreeFaces(int scale)
    {
        var locale = TestGame.Locale;
        foreach (var (windowWidth, windowHeight) in Windows)
        {
            var (width, height) = UiScale.Canvas(scale, windowWidth, windowHeight);
            var layout = new CreativeLayout(width, height, 40);
            var fonts = TestFonts.At(UiScale.MinFontSize);

            // The short hints always fit the foot; the long ones are used only when they do.
            Assert.All(fonts, font => Assert.True(Vocaterra.Game.Graphics.DrawHelpers.Width(font, locale.Ui("craftAnythingHintsShort")) <= layout.FooterWidth, $"{width}x{height}: the short hints"));

            // The pane's hint wraps in two lines or fewer, whatever the face; the title and the count share the title row.
            Assert.All(fonts, font => Assert.True(CreativeLayer.Wrap(font, locale.Ui("craftAnythingGive"), layout.Pane.Width - 16, 8).Count <= 2, $"{width}x{height}: the give hint takes more than two lines"));
            var count = TestFonts.Widest(UiScale.MinFontSize, locale.Ui("craftAnythingCount", ("n", "999")));
            var title = TestFonts.Widest(UiScale.MinFontSize, locale.Ui("craftAnythingTitle"));
            Assert.True(title + count + 12 <= layout.Width - (CreativeLayout.Padding * 2), $"{width}x{height}: the title and the count overlap");
        }
    }
}
