using Vocaterra.Game.Core.Title;
using Vocaterra.Game.UI.Common;

namespace Vocaterra.Game.UI.Title;

/// <summary>What the title screen's state machine asks of the drawn pages (<see cref="ITitleMetrics"/>), answered from <see cref="TitleLayout"/> on the canvas as it is now, so a click lands on what is drawn at any text size.</summary>
public sealed class TitleMetrics : ITitleMetrics
{
    private readonly Func<(int Width, int Height)> _canvas;
    private readonly Func<int> _terrainRows;

    /// <summary>Creates the metrics.</summary>
    /// <param name="canvas">The canvas's size now.</param>
    /// <param name="terrainRows">How many terrain options the New page has (Q03), or <see langword="null"/> for none.</param>
    public TitleMetrics(Func<(int Width, int Height)> canvas, Func<int>? terrainRows = null)
    {
        ArgumentNullException.ThrowIfNull(canvas);
        _canvas = canvas;
        _terrainRows = terrainRows ?? (static () => 0);
    }

    /// <inheritdoc />
    public int LoadCapacity => LayoutOf(TitlePage.Load).Capacity;

    /// <inheritdoc />
    public int TerrainCapacity(int rowCount) => LayoutOf(TitlePage.New, rowCount).TerrainCapacity;

    /// <inheritdoc />
    public int? TerrainRowAt(int rowCount, int terrainScroll, int x, int y)
    {
        var layout = LayoutOf(TitlePage.New, rowCount);
        for (var shown = 0; shown < layout.TerrainCapacity && terrainScroll + shown < rowCount; shown++)
        {
            if (layout.TerrainRow(shown).Contains(x, y))
            {
                return terrainScroll + shown;
            }
        }

        return null;
    }

    /// <inheritdoc />
    public bool OnTerrainTrack(int rowCount, int terrainScroll, int row, int x)
    {
        var track = TitleLayout.Track(RowBox(rowCount, terrainScroll, row));
        return x >= track.X - 6 && x <= track.Right + 6;
    }

    /// <inheritdoc />
    public double TerrainFraction(int rowCount, int terrainScroll, int row, int x)
    {
        var track = TitleLayout.Track(RowBox(rowCount, terrainScroll, row));
        return Math.Clamp((x - track.X) / (double)Math.Max(1, track.Width), 0, 1);
    }

    /// <inheritdoc />
    public int? SlotAt(TitlePage page, int loadScroll, int worldCount, int x, int y)
    {
        var layout = LayoutOf(page);
        switch (page)
        {
            case TitlePage.Main:
                for (var i = 0; i < TitleSlot.MainCount; i++)
                {
                    if (layout.Button(i).Contains(x, y))
                    {
                        return i;
                    }
                }

                return null;
            case TitlePage.New:
                if (layout.NewBack.Contains(x, y))
                {
                    return TitleSlot.Back;
                }

                if (layout.DefaultsButton.Contains(x, y))
                {
                    return TitleSlot.Defaults;
                }

                if (layout.Create.Contains(x, y))
                {
                    return TitleSlot.Create;
                }

                if (layout.PlayerField.Contains(x, y))
                {
                    return TitleSlot.PlayerField;
                }

                if (layout.NameField.Contains(x, y))
                {
                    return TitleSlot.NameField;
                }

                if (layout.SeedField.Contains(x, y))
                {
                    return TitleSlot.SeedField;
                }

                if (layout.RandomButton.Contains(x, y))
                {
                    return TitleSlot.RandomSeed;
                }

                return layout.TypeRow.Contains(x, y) ? TitleSlot.WorldType : null;
            case TitlePage.Load:
                if (layout.LoadBack.Contains(x, y))
                {
                    return TitleSlot.Back;
                }

                if (layout.LoadButton.Contains(x, y))
                {
                    return TitleSlot.LoadAction;
                }

                if (layout.DeleteButton.Contains(x, y))
                {
                    return TitleSlot.DeleteAction;
                }

                for (var shown = 0; shown < layout.Capacity && loadScroll + shown < worldCount; shown++)
                {
                    if (layout.WorldRow(shown).Contains(x, y))
                    {
                        return loadScroll + shown;
                    }
                }

                return null;
            case TitlePage.ConfirmDelete:
                if (layout.ConfirmDelete.Contains(x, y))
                {
                    return TitleSlot.ConfirmDelete;
                }

                return layout.ConfirmKeep.Contains(x, y) ? TitleSlot.ConfirmKeep : null;
            default:
                return null; // the settings page is the menu's own: its metrics answer
        }
    }

    private TitleLayout LayoutOf(TitlePage page) => LayoutOf(page, page == TitlePage.New ? _terrainRows() : 0);

    private TitleLayout LayoutOf(TitlePage page, int terrainRows)
    {
        var (width, height) = _canvas();
        return new TitleLayout(width, height, page, terrainRows);
    }

    // The box of a terrain option's row as the page shows it now; a row scrolled out of view is held to the nearest shown one so a drag that runs past the group keeps its track.
    private PixelBox RowBox(int rowCount, int terrainScroll, int row)
    {
        var layout = LayoutOf(TitlePage.New, rowCount);
        return layout.TerrainRow(Math.Clamp(row - terrainScroll, 0, Math.Max(0, layout.TerrainCapacity - 1)));
    }
}
