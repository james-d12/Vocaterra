using Vocaterra.Game.Core.Menu;

namespace Vocaterra.Game.UI.Menu;

/// <summary>
/// What the menu's state machine asks of the drawn page (<see cref="IMenuMetrics"/>), answered from <see cref="MenuLayout"/> and the controls page's wrapped lines on the canvas
/// as it is now, so a click lands on what is drawn at any text size.
/// </summary>
public sealed class MenuMetrics : IMenuMetrics
{
    private readonly Func<(int Width, int Height)> _canvas;
    private readonly Func<IReadOnlyList<MenuRow>> _rows;
    private readonly Func<MenuLayout, IReadOnlyList<ControlsPageLine>> _lines;
    private readonly Func<IReadOnlyList<int>>? _tabWidths;

    /// <summary>Creates the metrics.</summary>
    /// <param name="canvas">The canvas's size now.</param>
    /// <param name="rows">The settings page's rows now (the shown tab's).</param>
    /// <param name="lines">The controls page's lines for a layout.</param>
    /// <param name="tabWidths">The widths of the tab labels as the page draws them, or <see langword="null"/> for a page without a tab bar.</param>
    public MenuMetrics(Func<(int Width, int Height)> canvas, Func<IReadOnlyList<MenuRow>> rows, Func<MenuLayout, IReadOnlyList<ControlsPageLine>> lines, Func<IReadOnlyList<int>>? tabWidths = null)
    {
        _tabWidths = tabWidths;
        _canvas = canvas;
        _rows = rows;
        _lines = lines;
    }

    /// <inheritdoc />
    public int SettingsCapacity => LayoutOf(MenuPage.Settings).Capacity;

    /// <inheritdoc />
    public int ControlsMaxScroll
    {
        get
        {
            var layout = LayoutOf(MenuPage.Controls);
            return Math.Max(0, _lines(layout).Count - layout.LineCapacity);
        }
    }

    // The part of a choice row that is its "<" arrow, in canvas pixels from the value's left edge: the arrow and its space are about 14 pixels at the native size, with room to miss.
    private const int PreviousWidth = 26;
    private const int PreviousSlack = 8;

    /// <inheritdoc />
    public MenuHit? HitAt(MenuPage page, int settingsScroll, int x, int y)
    {
        var layout = LayoutOf(page);
        if (page != MenuPage.Main && layout.Back.Contains(x, y))
        {
            return MenuHit.Back;
        }

        if (page == MenuPage.Main)
        {
            for (var i = 0; i < Enum.GetValues<MenuItem>().Length; i++)
            {
                if (layout.Button(i).Contains(x, y))
                {
                    return new MenuHit(i);
                }
            }

            return null;
        }

        if (page == MenuPage.Controls)
        {
            return null;
        }

        if (layout.TabAt(x, y) is >= 0 and var tab)
        {
            return MenuHit.Tab(tab);
        }

        var rows = _rows();
        for (var shown = 0; shown < layout.Capacity && settingsScroll + shown < rows.Count; shown++)
        {
            var row = layout.Row(shown);
            var index = settingsScroll + shown;
            if (!row.Contains(x, y) || !rows[index].Selectable)
            {
                continue;
            }

            var track = MenuLayout.Track(row);
            var controlX = MenuLayout.ControlX(row);
            var onPrevious = rows[index].Kind == MenuRowKind.Choice && x >= controlX - PreviousSlack && x < controlX + PreviousWidth; // the "< " drawn at the start of the value
            return new MenuHit(index, rows[index].Kind == MenuRowKind.Slider && x >= track.X - 6 && x <= track.Right + 6, OnPrevious: onPrevious);
        }

        return null;
    }

    /// <inheritdoc />
    public double TrackFraction(int settingsScroll, int row, int x)
    {
        var layout = LayoutOf(MenuPage.Settings);
        var track = MenuLayout.Track(layout.Row(Math.Clamp(row - settingsScroll, 0, layout.Capacity - 1)));
        return Math.Clamp((x - track.X) / (double)Math.Max(1, track.Width), 0, 1);
    }

    private MenuLayout LayoutOf(MenuPage page)
    {
        var (width, height) = _canvas();
        return new MenuLayout(width, height, page, page == MenuPage.Settings ? _tabWidths?.Invoke() : null);
    }
}
