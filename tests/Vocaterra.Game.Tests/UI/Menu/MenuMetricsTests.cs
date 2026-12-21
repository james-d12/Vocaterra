using Vocaterra.Game.Core.Menu;
using Vocaterra.Game.UI.Menu;

namespace Vocaterra.Game.Tests.UI.Menu;

/// <summary>The pointer's answers come from the same layout the menu is drawn with, so a click lands on what is drawn.</summary>
public sealed class MenuMetricsTests
{
    private static (MenuMetrics Metrics, IReadOnlyList<MenuRow> Rows, PlayerSettings Settings) Build(int width, int height)
    {
        var settings = new PlayerSettings();
        var rows = MenuRows.Settings(settings, null);
        return (new MenuMetrics(() => (width, height), () => rows, static _ => Enumerable.Range(0, 80).Select(static i => new ControlsPageLine(false, "K", "line " + i)).ToList()), rows, settings);
    }

    [Fact]
    public void Given_TheMainPage_When_AButtonIsPointedAt_Then_ItsIndexComesBack()
    {
        var (metrics, _, _) = Build(1280, 720);
        var layout = new MenuLayout(1280, 720, MenuPage.Main);
        for (var i = 0; i < MenuLayout.ButtonCount; i++)
        {
            var button = layout.Button(i);
            Assert.Equal(i, metrics.HitAt(MenuPage.Main, 0, button.X + 5, button.Y + 5)?.Index);
        }

        Assert.Null(metrics.HitAt(MenuPage.Main, 0, 2, 2));
    }

    [Fact]
    public void Given_TheSettingsPage_When_ARowIsPointedAt_Then_TheScrolledRowComesBackAndHeadingsAreNotHit()
    {
        var settings = new PlayerSettings();
        var rows = MenuRows.Tabs(settings, null)[1].Rows; // Graphics: four rows, then the "Shaders and effects" subheading
        var metrics = new MenuMetrics(() => (1280, 720), () => rows, static _ => []);
        var layout = new MenuLayout(1280, 720, MenuPage.Settings);
        var first = layout.Row(0);
        var hit = metrics.HitAt(MenuPage.Settings, 0, first.X + 20, first.Y + 5);
        Assert.Equal(0, hit?.Index);
        Assert.False(hit?.OnTrack);
        Assert.Null(metrics.HitAt(MenuPage.Settings, 0, first.X + 20, layout.Row(4).Y + 5)); // the subheading
        var scrolled = metrics.HitAt(MenuPage.Settings, 3, first.X + 20, first.Y + 5);
        Assert.Equal(3, scrolled?.Index);
        Assert.Equal(MenuRowKind.Choice, rows[0].Kind);
    }

    [Fact]
    public void Given_ASliderRow_When_ThePointerIsOnTheTrack_Then_TheHitIsOnTheTrackAndTheFractionFollowsX()
    {
        var (metrics, _, _) = Build(1280, 720);
        var layout = new MenuLayout(1280, 720, MenuPage.Settings);
        var row = layout.Row(1);
        var track = MenuLayout.Track(row);
        Assert.True(metrics.HitAt(MenuPage.Settings, 0, track.X + 10, row.Y + 5)?.OnTrack);
        Assert.Equal(0, metrics.TrackFraction(0, 1, track.X - 50));
        Assert.Equal(1, metrics.TrackFraction(0, 1, track.Right + 50));
        Assert.Equal(0.5, metrics.TrackFraction(0, 1, track.X + (track.Width / 2)), 2);
    }

    [Fact]
    public void Given_BackAndTheControlsPage_When_Used_Then_BackIsHitAndTheScrollEndsWhereTheLinesEnd()
    {
        var (metrics, _, _) = Build(800, 600);
        var layout = new MenuLayout(800, 600, MenuPage.Controls);
        Assert.True(metrics.HitAt(MenuPage.Controls, 0, layout.Back.X + 3, layout.Back.Y + 3)?.IsBack);
        Assert.Equal(80 - layout.LineCapacity, metrics.ControlsMaxScroll);
    }

    private static readonly int[] TabWidths = [40, 70, 70, 70, 70, 60];

    private static MenuMetrics WithTabs(int width, int height, Func<IReadOnlyList<MenuRow>> rows) => new(() => (width, height), rows, static _ => [], () => TabWidths);

    [Theory]
    [InlineData(1920, 1080)]
    [InlineData(800, 600)]
    [InlineData(533, 400)]
    public void Given_TheSettingsPageWithTabs_When_ATabIsPointedAt_Then_ThatTabComesBackAndTheRowsStartBelowTheBar(int width, int height)
    {
        var layout = new MenuLayout(width, height, MenuPage.Settings, TabWidths);
        var rows = MenuRows.Tabs(new PlayerSettings(), null)[0].Rows;
        var metrics = WithTabs(width, height, () => rows);
        for (var i = 0; i < TabWidths.Length; i++)
        {
            var tab = layout.Tabs[i];
            Assert.Equal(MenuHit.Tab(i), metrics.HitAt(MenuPage.Settings, 0, tab.X + 2, tab.Y + 2));
            Assert.True(metrics.HitAt(MenuPage.Settings, 0, tab.Right - 1, tab.Bottom - 1)?.IsTab);
        }

        Assert.True(layout.ListTop >= layout.Tabs.Max(static tab => tab.Bottom));
        var first = layout.Row(0);
        Assert.Equal(0, metrics.HitAt(MenuPage.Settings, 0, first.X + 20, first.Y + 5)?.Index);
        Assert.False(metrics.HitAt(MenuPage.Settings, 0, first.X + 20, first.Y + 5)?.IsTab);
        Assert.True(metrics.SettingsCapacity <= (layout.Panel.Height - MenuLayout.HeaderHeight - MenuLayout.FooterHeight) / MenuLayout.RowHeight); // the bar takes rows' room
    }

    [Fact]
    public void Given_AScrolledTab_When_ARowIsPointedAt_Then_TheHitAndTheSliderFractionAccountForTheBar()
    {
        var rows = MenuRows.Tabs(new PlayerSettings(), null)[1].Rows; // Graphics: a subheading among the rows
        var metrics = WithTabs(1280, 720, () => rows);
        var layout = new MenuLayout(1280, 720, MenuPage.Settings, TabWidths);
        Assert.Equal(MenuRowKind.Subheading, rows[4].Kind);
        var shown = layout.Row(1);
        Assert.Equal(4 + 1, metrics.HitAt(MenuPage.Settings, 4, shown.X + 20, shown.Y + 5)?.Index); // scrolled by 4: the first shown row is the subheading (not hit), the next the antialiasing row
        Assert.Null(metrics.HitAt(MenuPage.Settings, 4, shown.X + 20, layout.Row(0).Y + 5));

        var slider = MenuRows.Tabs(new PlayerSettings(), null)[0].Rows;
        var soundMetrics = WithTabs(1280, 720, () => slider);
        var track = MenuLayout.Track(layout.Row(2));
        Assert.Equal(0.5, soundMetrics.TrackFraction(0, 2, track.X + (track.Width / 2)), 2);
        Assert.Equal(0.5, soundMetrics.TrackFraction(1, 3, track.X + (track.Width / 2)), 2); // scrolled by one, row 3 is shown second from the top
    }

    [Theory]
    [InlineData(1920, 1080)]
    [InlineData(800, 600)]
    [InlineData(533, 400)]
    [InlineData(400, 300)]
    public void Given_TheTabWidthsAtAnyCanvas_When_Laid_Out_Then_NoTabOverlapsAnotherOrLeavesThePanel(int width, int height)
    {
        var layout = new MenuLayout(width, height, MenuPage.Settings, TabWidths);
        Assert.Equal(TabWidths.Length, layout.Tabs.Count);
        for (var i = 0; i < layout.Tabs.Count; i++)
        {
            var tab = layout.Tabs[i];
            Assert.True(tab.X >= layout.Panel.X && tab.Right <= layout.Panel.Right && tab.Y >= layout.Panel.Y && tab.Bottom <= layout.ListTop);
            Assert.True(tab.Width >= Math.Min(TabWidths[i], layout.Panel.Width - 24));
            for (var j = 0; j < i; j++)
            {
                var other = layout.Tabs[j];
                Assert.True(tab.X >= other.Right || other.X >= tab.Right || tab.Y >= other.Bottom || other.Y >= tab.Bottom, $"tab {i} overlaps tab {j}");
            }
        }
    }

    [Fact]
    public void Given_ARoomyCanvas_When_TheTabsFit_Then_TheyStayOnOneLineAndANarrowOneWrapsThem()
    {
        Assert.Single(new MenuLayout(1920, 1080, MenuPage.Settings, TabWidths).Tabs.Select(static tab => tab.Y).Distinct());
        Assert.True(new MenuLayout(300, 300, MenuPage.Settings, TabWidths).Tabs.Select(static tab => tab.Y).Distinct().Count() > 1);
        Assert.Empty(new MenuLayout(1920, 1080, MenuPage.Settings).Tabs); // no tabs, no bar
    }
}
