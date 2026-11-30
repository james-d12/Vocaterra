using Vocaterra.Game.Core.Content;
using Vocaterra.Game.Core.Dialogue;
using Vocaterra.Game.Core.Save;
using Vocaterra.Game.Core.Tests.TestSupport;
using Vocaterra.Game.Core.Title;
using Vocaterra.Game.Graphics;
using Vocaterra.Game.UI.Common;
using Vocaterra.Game.UI.Title;

namespace Vocaterra.Game.Tests.UI.Title;

/// <summary>
/// The main menu's text and layout fixes (Q04) measured in the real font at the two window sizes and the three text scales: a Load row keeps all its text (the detail box under the list holds what its row cut, and a refusal wraps over
/// it), Load, Delete and Back stay visible, and no terrain hint is cut on the New page (the Valley note is one line).
/// </summary>
public sealed class TitleMenuFixesLayoutTests
{
    private static readonly (int Width, int Height)[] Windows = [(1280, 720), (800, 600)];
    private static readonly int[] Scales = [100, 125, 150];

    private static readonly Lazy<LocaleText> English = new(() => TestGame.Data.Locale);

    private static readonly Lazy<Func<string, float>> Measure = new(() =>
    {
        var font = new FontProvider(Repo.Path("assets", "fonts", "pixel-operator", "PixelOperator.ttf")).Get(FontProvider.NativeSize);
        return text => DrawHelpers.Width(font, text);
    });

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

    [Theory]
    [MemberData(nameof(Cases))]
    public void TheLoadPageKeepsLoadDeleteAndBackVisibleWithTheDetailBoxBetweenTheRowsAndTheButtons(int windowWidth, int windowHeight, int scale)
    {
        var (width, height) = UiScale.Canvas(scale, windowWidth, windowHeight);
        var window = new PixelBox(0, 0, width, height);

        var layout = new TitleLayout(width, height, TitlePage.Load);

        Assert.True(Inside(layout.Panel, window));
        Assert.True(layout.Capacity >= 2, $"only {layout.Capacity} worlds are shown at {width}x{height}");
        Assert.Equal(TitleLayout.DetailLines * TitleLayout.DetailLineHeight, layout.Notice.Height);
        Assert.True(Inside(layout.Notice, layout.Panel));
        Assert.True(layout.WorldRow(layout.Capacity - 1).Bottom <= layout.Notice.Y, "the rows run into the detail box");
        foreach (var button in new[] { layout.LoadButton, layout.DeleteButton, layout.LoadBack })
        {
            Assert.True(Inside(button, window) && Inside(button, layout.Panel), $"a button {button} is not visible on {width}x{height}");
            Assert.True(Apart(button, layout.Notice), "a button meets the detail box");
        }
    }

    private static string AllFiveSummary()
    {
        var table = TestGame.Data.TerrainOptions;
        var values = table.Options.ToDictionary(static o => o.Id, static o => o.Id == "rivers" ? o.Default - o.Step : o.Max);
        return TerrainSummary.Of(table, values)!;
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void ALoadRowsLongTerrainSummaryIsInTheDetailBoxInFullWithoutACut(int windowWidth, int windowHeight, int scale)
    {
        var (width, height) = UiScale.Canvas(scale, windowWidth, windowHeight);
        var layout = new TitleLayout(width, height, TitlePage.Load);
        var summary = AllFiveSummary();
        var describe = "seed 18446744073709551615   Valley (the small one)   last played 2026-11-28 12:00   not saved yet";

        var lines = LoadDetail.Lines([describe, summary], layout.WorldRow(0).Width - 16, layout.Notice.Width, TitleLayout.DetailLines, Measure.Value);

        Assert.DoesNotContain("...", string.Join(' ', lines), StringComparison.Ordinal);
        Assert.True(lines.Count <= TitleLayout.DetailLines);
        Assert.All(lines, line => Assert.True(Measure.Value(line) <= layout.Notice.Width, $"'{line}' is wider than the box"));
        var shown = string.Join(' ', lines);
        if (Measure.Value(summary) > layout.WorldRow(0).Width - 16)
        {
            Assert.Contains(summary, shown, StringComparison.Ordinal); // the row cuts it: the box has the whole summary, every part of it
        }
        else
        {
            Assert.DoesNotContain("Mountain", shown, StringComparison.Ordinal); // the row shows it whole: the box does not repeat it
        }
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void ARefusalOnTheLoadPageWrapsOverTheDetailBoxWithoutBeingCut(int windowWidth, int windowHeight, int scale)
    {
        var (width, height) = UiScale.Canvas(scale, windowWidth, windowHeight);
        var layout = new TitleLayout(width, height, TitlePage.Load);
        var refusal = English.Value.Ui("titleCannotLoad", ("name", "Wide Abcdefghijklmnopqrstuvwxyz World"), ("why", SaveGame.UnreadableMessage));

        var lines = LoadDetail.Lines([refusal], 0, layout.Notice.Width, TitleLayout.DetailLines, Measure.Value);

        Assert.DoesNotContain("...", string.Join(' ', lines), StringComparison.Ordinal);
        Assert.Equal(refusal, string.Join(' ', lines));
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void EveryTerrainHintAndTheIntroAndTheValleyNoteFitTheHintLinesOfTheNewPage(int windowWidth, int windowHeight, int scale)
    {
        var (width, height) = UiScale.Canvas(scale, windowWidth, windowHeight);
        var layout = new TitleLayout(width, height, TitlePage.New, Rows);
        var box = layout.TerrainHint;
        if (layout.TerrainCapacity == 0)
        {
            Assert.Equal(0, layout.TerrainHintLines); // a canvas too short for the group (800 x 600 at 150 percent) leaves it, and its hint, off the page
            return;
        }

        foreach (var option in TestGame.Data.TerrainOptions.Options)
        {
            var text = TitleDrawer.HintOf(English.Value, option);
            var lines = TextWrap.Wrap(text, box.Width, Measure.Value);
            Assert.True(lines.Count <= layout.TerrainHintLines, $"the hint of {option.Id} takes {lines.Count} lines of the {layout.TerrainHintLines} at {width}x{height}: {text}");
        }

        Assert.True(TextWrap.Wrap(English.Value.Ui("titleTerrainIntro"), box.Width, Measure.Value).Count <= layout.TerrainHintLines, "the intro is cut");
        Assert.True(Measure.Value(English.Value.Ui("titleTerrainValleyNote")) <= box.Width, "the Valley note is more than one line");
    }
}
