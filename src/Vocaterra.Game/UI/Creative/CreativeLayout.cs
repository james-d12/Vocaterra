using Vocaterra.Game.UI.Common;

namespace Vocaterra.Game.UI.Creative;

/// <summary>
/// Where the craft-anything screen's pieces are for a canvas, in pixels (J01), so that drawing and mouse hits use the same numbers and a test can hit a cell without a window.
/// The panel is centred: a title row, the search box, then the grid of cells on the left and the hover pane on the right, and a line of key hints at the foot. The pane stands
/// beside the grid in a column of its own, so it never covers the cell under the pointer and never leaves the panel. When the matches do not fit, the grid shows a window of
/// <see cref="VisibleRows"/> rows from <see cref="Scroll"/>; the wheel and the keys move it.
/// </summary>
public readonly record struct CreativeLayout
{
    /// <summary>The padding inside the panel, in pixels.</summary>
    public const int Padding = 16;

    /// <summary>The height of the title row, in pixels.</summary>
    public const int TitleHeight = 30;

    /// <summary>The height of the search box, in pixels.</summary>
    public const int SearchHeight = 30;

    /// <summary>The space between the pieces, in pixels.</summary>
    public const int Gap = 8;

    /// <summary>The height of the footer (the key hints), in pixels.</summary>
    public const int FooterHeight = 28;

    /// <summary>The space between cells, in pixels.</summary>
    public const int CellGap = 4;

    /// <summary>The width of the scroll track, in pixels.</summary>
    public const int TrackWidth = 6;

    /// <summary>The widest panel, in pixels.</summary>
    public const int MaxWidth = 1100;

    /// <summary>The tallest panel, in pixels.</summary>
    public const int MaxHeight = 600;

    /// <summary>The narrowest pane, in pixels.</summary>
    public const int MinPaneWidth = 210;

    /// <summary>The widest pane, in pixels.</summary>
    public const int MaxPaneWidth = 340;

    /// <summary>Computes the layout for a canvas and the number of items the query found.</summary>
    /// <param name="viewportWidth">The canvas width.</param>
    /// <param name="viewportHeight">The canvas height.</param>
    /// <param name="matchCount">How many items the grid lists.</param>
    /// <param name="scroll">The first row shown; kept between 0 and <see cref="MaxScroll"/>.</param>
    public CreativeLayout(int viewportWidth, int viewportHeight, int matchCount, int scroll = 0)
    {
        MatchCount = Math.Max(matchCount, 0);
        Width = Math.Min(MaxWidth, Math.Max(viewportWidth - 32, 200));
        Height = Math.Min(MaxHeight, Math.Max(viewportHeight - 16, 200));
        X = (viewportWidth - Width) / 2;
        Y = Math.Max(0, (viewportHeight - Height) / 2);
        Cell = Width >= 860 ? 44 : 36;
        PaneWidth = Math.Clamp(Width / 3, MinPaneWidth, MaxPaneWidth);
        var gridWidth = Math.Max(Width - (Padding * 2) - PaneWidth - Gap, Cell);
        Columns = Math.Max(1, (gridWidth - TrackWidth - 4 + CellGap) / (Cell + CellGap));
        Search = new PixelBox(X + Padding, Y + Padding + TitleHeight, Width - (Padding * 2), SearchHeight);
        var bodyTop = Search.Bottom + Gap;
        var bodyBottom = Y + Height - Padding - FooterHeight;
        BodyHeight = Math.Max(bodyBottom - bodyTop, Cell);
        BodyTop = bodyTop;
        VisibleRows = Math.Max(1, (BodyHeight + CellGap) / (Cell + CellGap));
        TotalRows = (MatchCount + Columns - 1) / Columns;
        Scroll = Math.Clamp(scroll, 0, MaxScroll);
        Pane = new PixelBox(X + Width - Padding - PaneWidth, bodyTop, PaneWidth, BodyHeight);
    }

    /// <summary>The number of items the grid lists.</summary>
    public int MatchCount { get; }

    /// <summary>The panel's left edge.</summary>
    public int X { get; }

    /// <summary>The panel's top edge.</summary>
    public int Y { get; }

    /// <summary>The panel's width.</summary>
    public int Width { get; }

    /// <summary>The panel's height.</summary>
    public int Height { get; }

    /// <summary>The panel as a box.</summary>
    public PixelBox Panel => new(X, Y, Width, Height);

    /// <summary>The side of one cell.</summary>
    public int Cell { get; }

    /// <summary>The width of the pane.</summary>
    public int PaneWidth { get; }

    /// <summary>The cells in a row.</summary>
    public int Columns { get; }

    /// <summary>The rows that stand on the panel at once.</summary>
    public int VisibleRows { get; }

    /// <summary>The rows the matches make.</summary>
    public int TotalRows { get; }

    /// <summary>The first row on the panel.</summary>
    public int Scroll { get; }

    /// <summary>The largest <see cref="Scroll"/>: the one that puts the last row at the bottom.</summary>
    public int MaxScroll => Math.Max(TotalRows - VisibleRows, 0);

    /// <summary>Whether some rows are off the panel (a scroll mark is drawn).</summary>
    public bool Scrolls => TotalRows > VisibleRows;

    /// <summary>The search box.</summary>
    public PixelBox Search { get; }

    /// <summary>The top of the grid and the pane.</summary>
    public int BodyTop { get; }

    /// <summary>The height of the grid and the pane.</summary>
    public int BodyHeight { get; }

    /// <summary>The hover pane's column.</summary>
    public PixelBox Pane { get; }

    /// <summary>The left edge of the grid.</summary>
    public int GridX => X + Padding;

    /// <summary>The key hints' top edge.</summary>
    public int FooterY => Y + Height - Padding - FooterHeight + 6;

    /// <summary>The width the hints may take.</summary>
    public int FooterWidth => Width - (Padding * 2);

    /// <summary>The cell of a match, or <see langword="null"/> when the match is off the panel (above or below the window of rows).</summary>
    /// <param name="index">The match's index.</param>
    public PixelBox? CellBox(int index)
    {
        if (index < 0 || index >= MatchCount)
        {
            return null;
        }

        var row = (index / Columns) - Scroll;
        return row < 0 || row >= VisibleRows ? null : new PixelBox(GridX + ((index % Columns) * (Cell + CellGap)), BodyTop + (row * (Cell + CellGap)), Cell, Cell);
    }

    /// <summary>The match under a point, or <see langword="null"/> when the point is on no cell (the gap, the pane or outside).</summary>
    /// <param name="x">The canvas x.</param>
    /// <param name="y">The canvas y.</param>
    public int? CellAt(int x, int y)
    {
        var dx = x - GridX;
        var dy = y - BodyTop;
        if (dx < 0 || dy < 0)
        {
            return null;
        }

        var column = dx / (Cell + CellGap);
        var row = dy / (Cell + CellGap);
        if (column >= Columns || row >= VisibleRows || dx % (Cell + CellGap) >= Cell || dy % (Cell + CellGap) >= Cell)
        {
            return null;
        }

        var index = ((Scroll + row) * Columns) + column;
        return index < MatchCount ? index : null;
    }

    /// <summary>The scroll mark's track, a strip right of the grid, or an empty box when the rows all fit.</summary>
    public PixelBox Track => Scrolls ? new PixelBox(GridX + (Columns * (Cell + CellGap)) + 2, BodyTop, TrackWidth, (VisibleRows * (Cell + CellGap)) - CellGap) : new PixelBox(0, 0, 0, 0);

    /// <summary>The scroll mark's thumb inside the <see cref="Track"/>: its length is the shown share of the rows, its place the scroll.</summary>
    public PixelBox Thumb
    {
        get
        {
            var track = Track;
            if (!Scrolls)
            {
                return track;
            }

            var length = Math.Max(8, track.Height * VisibleRows / TotalRows);
            var travel = track.Height - length;
            return new PixelBox(track.X, track.Y + (MaxScroll == 0 ? 0 : travel * Scroll / MaxScroll), track.Width, length);
        }
    }
}
