using Vocaterra.Game.Core.Content;
using Vocaterra.Game.Core.Tests.TestSupport;
using Vocaterra.Game.Core.Title;
using Vocaterra.Game.UI.Common;
using Vocaterra.Game.UI.Menu;
using Vocaterra.Game.UI.Title;

namespace Vocaterra.Game.Tests.UI.Title;

/// <summary>
/// The New game page with the terrain sliders (Q03) at the three text scales on 1280 x 720 and larger windows: every slider, the Defaults, Create and Back buttons inside the panel and apart, the notice and the hint kept
/// clear, as many sliders shown as the canvas has room for (all of them when it has), the pointer's answers from the same layout, and the track's ends.
/// </summary>
public sealed class TitleTerrainLayoutTests
{
    private static readonly (int Width, int Height)[] Windows = [(1280, 720), (1600, 900), (1920, 1080)];
    private static readonly int[] Scales = [100, 125, 150];

    private static readonly Lazy<LocaleText> English = new(() => TestGame.Data.Locale);

    /// <summary>Every window size and scale.</summary>
    public static TheoryData<int, int, int> Cases
    {
        get
        {
            var data = new TheoryData<int, int, int>();
            foreach (var (width, height) in Windows)
            {
                foreach (var scale in Scales)
                {
                    data.Add(width, height, scale);
                }
            }

            return data;
        }
    }

    private static int Rows => TestGame.Data.TerrainOptions.Options.Count;

    private static bool Inside(PixelBox box, PixelBox outer) => box.X >= outer.X && box.Y >= outer.Y && box.Right <= outer.Right && box.Bottom <= outer.Bottom;

    private static bool Apart(PixelBox a, PixelBox b) => a.Right <= b.X || b.Right <= a.X || a.Bottom <= b.Y || b.Bottom <= a.Y;

    private static (int X, int Y) Middle(PixelBox box) => (box.X + (box.Width / 2), box.Y + (box.Height / 2));

    [Theory]
    [MemberData(nameof(Cases))]
    public void TheTerrainGroupFitsAndTheButtonsStayVisible(int windowWidth, int windowHeight, int scale)
    {
        var (width, height) = UiScale.Canvas(scale, windowWidth, windowHeight);
        var window = new PixelBox(0, 0, width, height);

        var layout = new TitleLayout(width, height, TitlePage.New, Rows);

        Assert.True(Inside(layout.Panel, window), $"the panel {layout.Panel} is outside the {width}x{height} canvas");
        Assert.Equal(Rows, layout.TerrainRowCount);
        Assert.True(layout.TerrainCapacity >= 2, $"only {layout.TerrainCapacity} sliders are shown at {width}x{height}");
        if (scale <= 100 || (scale <= 125 && height >= 700))
        {
            Assert.Equal(Rows, layout.TerrainCapacity); // at 100 percent, and at 125 on a canvas that tall, every slider is on the page (Z02's Your name row took 60 pixels: a 1280 x 720 window at 125 scrolls the sliders)
        }

        var pieces = new List<(string Name, PixelBox Box)>
        {
            ("player", layout.PlayerField), ("name", layout.NameField), ("seed", layout.SeedField), ("random", layout.RandomButton), ("type", layout.TypeRow), ("hint", layout.TerrainHint),
            ("defaults", layout.DefaultsButton), ("create", layout.Create), ("back", layout.NewBack), ("notice", layout.Notice),
        };
        for (var shown = 0; shown < layout.TerrainCapacity; shown++)
        {
            pieces.Add(($"slider {shown}", layout.TerrainRow(shown)));
        }

        foreach (var (name, box) in pieces)
        {
            Assert.True(Inside(box, layout.Panel), $"the {name} {box} leaves the panel");
        }

        for (var i = 0; i < pieces.Count; i++)
        {
            for (var j = i + 1; j < pieces.Count; j++)
            {
                Assert.True(Apart(pieces[i].Box, pieces[j].Box), $"{pieces[i].Name} {pieces[i].Box} meets {pieces[j].Name} {pieces[j].Box}");
            }
        }

        Assert.True(layout.TerrainTop >= layout.TypeRow.Bottom, "the terrain group starts above the world type's end");
        Assert.True(layout.TerrainHint.Bottom <= layout.Notice.Y, "the hint runs into the notice");
        Assert.True(layout.Create.Bottom <= layout.HintY && layout.NewBack.Bottom <= layout.HintY && layout.DefaultsButton.Bottom <= layout.HintY, "a button runs into the hint line");
        Assert.True(layout.NewBack.Bottom <= layout.Panel.Bottom && layout.Create.Y >= layout.TerrainHint.Bottom, "Create and Back are not clear of the group");
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void EachSlidersLabelAndValueFitItsRowAndItsTrackHasRoom(int windowWidth, int windowHeight, int scale)
    {
        var (width, height) = UiScale.Canvas(scale, windowWidth, windowHeight);
        var layout = new TitleLayout(width, height, TitlePage.New, Rows);
        var options = TestGame.Data.TerrainOptions.Options;
        var row = layout.TerrainRow(0);
        var track = TitleLayout.Track(row);

        Assert.True(track.Width >= 120, $"the track is {track.Width} px wide");
        Assert.True(track.X >= MenuLayout.ControlX(row) && track.Right + TitleLayout.TerrainValueWidth <= row.Right, "the value runs out of the row");
        foreach (var option in options)
        {
            Assert.True(option.Label.Length * 7f <= MenuLayout.LabelWidth(row), $"the label '{option.Label}' is wider than the label column at the stand-in font");
            for (var value = option.Min; value <= option.Max; value += option.Step)
            {
                Assert.True(option.Show(value).Length * 7f <= TitleLayout.TerrainValueWidth - 12, $"the value '{option.Show(value)}' is wider than the value column");
            }
        }
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void ThePointerFindsEachSliderTheDefaultsButtonAndTheTracksEnds(int windowWidth, int windowHeight, int scale)
    {
        var (width, height) = UiScale.Canvas(scale, windowWidth, windowHeight);
        var metrics = new TitleMetrics(() => (width, height), () => Rows);
        var layout = new TitleLayout(width, height, TitlePage.New, Rows);

        Assert.Equal(layout.TerrainCapacity, metrics.TerrainCapacity(Rows));
        var scroll = Rows - layout.TerrainCapacity; // scrolled to the end
        for (var shown = 0; shown < layout.TerrainCapacity; shown++)
        {
            var box = layout.TerrainRow(shown);
            var (x, y) = Middle(box);
            Assert.Equal(scroll + shown, metrics.TerrainRowAt(Rows, scroll, x, y));
            Assert.Null(metrics.SlotAt(TitlePage.New, 0, 0, x, y)); // a slider's row is no field or button
            var track = TitleLayout.Track(box);
            Assert.True(metrics.OnTerrainTrack(Rows, scroll, scroll + shown, track.X + 4));
            Assert.False(metrics.OnTerrainTrack(Rows, scroll, scroll + shown, box.X + 4));
            Assert.Equal(0.0, metrics.TerrainFraction(Rows, scroll, scroll + shown, track.X - 30));
            Assert.Equal(1.0, metrics.TerrainFraction(Rows, scroll, scroll + shown, track.Right + 30));
            Assert.Equal(0.5, metrics.TerrainFraction(Rows, scroll, scroll + shown, track.X + (track.Width / 2)), 2);
        }

        Assert.Null(metrics.TerrainRowAt(Rows, 0, layout.Create.X + 2, layout.Create.Y + 2));
        (PixelBox Box, int Slot)[] buttons = [(layout.DefaultsButton, TitleSlot.Defaults), (layout.Create, TitleSlot.Create), (layout.NewBack, TitleSlot.Back), (layout.NameField, TitleSlot.NameField), (layout.TypeRow, TitleSlot.WorldType)];
        foreach (var (box, slot) in buttons)
        {
            var (x, y) = Middle(box);
            Assert.Equal(slot, metrics.SlotAt(TitlePage.New, 0, 0, x, y));
        }
    }

    [Fact]
    public void WithNoRowsThePageIsAsItWasAndHasNoDefaultsButton()
    {
        var plain = new TitleLayout(1280, 720, TitlePage.New);
        var none = new TitleLayout(1280, 720, TitlePage.New, 0);

        Assert.Equal(plain.Panel, none.Panel);
        Assert.Equal(0, none.TerrainCapacity);
        Assert.Equal(0, none.DefaultsButton.Width);
        Assert.Null(new TitleMetrics(() => (1280, 720)).SlotAt(TitlePage.New, 0, 0, plain.Panel.X + 1, plain.Panel.Y + 1));
    }

    [Fact]
    public void TheHintsAndTheLoadLinesFitTheirPlacesAtTheStandInFont()
    {
        var layout = new TitleLayout(1280, 720, TitlePage.New, Rows);
        var loads = new TitleLayout(1280, 720, TitlePage.Load);

        Assert.True(English.Value.Ui("titleNewHint").Length * 7f <= layout.Panel.Width - 32, "the New game hint is wider than the panel");
        Assert.True(English.Value.Ui("titleTerrainIntro").Length * 7f <= layout.TerrainHint.Width * layout.TerrainHintLines, "the terrain intro does not fit its lines");
        Assert.True(loads.Capacity >= 1);
        Assert.True(TitleLayout.WorldRowHeight >= 63, "a world's row has no room for its third line");
        Assert.Equal(3, layout.TerrainHintLines);
    }
}
