using Vocaterra.Game.Core.Input;

namespace Vocaterra.Game.Core.Items.Creative;

/// <summary>
/// The craft-anything screen's state (J01, G while the cheat is on): open or closed, the search box, the items it finds and the grid's scroll. Opening it empties the box and
/// shows every item; it marks no word read and touches no learner state (D-game-40 item 4: it is a test aid, not a lesson), unlike <c>CraftingScreen.Open</c>.
/// </summary>
public sealed class CreativeScreen
{
    /// <summary>The longest query, in characters.</summary>
    public const int MaxQueryLength = 40;

    private readonly CreativeCatalogue _catalogue;
    private string? _searched;

    /// <summary>Creates the closed screen.</summary>
    /// <param name="catalogue">The items it lists.</param>
    public CreativeScreen(CreativeCatalogue catalogue)
    {
        ArgumentNullException.ThrowIfNull(catalogue);
        _catalogue = catalogue;
        Matches = catalogue.All;
    }

    /// <summary>Whether the screen is shown. While it is, the player does not walk and the mouse does not mine or place.</summary>
    public bool IsOpen { get; private set; }

    /// <summary>The search box.</summary>
    public TextEntry Query { get; } = new(MaxQueryLength);

    /// <summary>The items the query finds, in catalogue order (every item for an empty query).</summary>
    public IReadOnlyList<CreativeItem> Matches { get; private set; }

    /// <summary>The first row of the grid on screen, kept in range by <see cref="ScrollBy"/> and <see cref="Refresh"/>.</summary>
    public int Scroll { get; private set; }

    /// <summary>The item the pane shows when no pointer is over a cell (a scripted run has no pointer, so its pictures name the item), or <see langword="null"/>.</summary>
    public ItemId? Pinned { get; set; }

    /// <summary>The catalogue the screen lists.</summary>
    public CreativeCatalogue Catalogue => _catalogue;

    /// <summary>Opens the screen with an empty box (or <paramref name="query"/>), at the top of the grid. Nothing else changes.</summary>
    /// <param name="query">What the box starts with (a scripted run's), or <see langword="null"/> for an empty box.</param>
    public void Open(string? query = null)
    {
        Query.Clear();
        if (query is not null)
        {
            _ = Query.Insert(query);
        }

        Pinned = null;
        IsOpen = true;
        Scroll = 0;
        _searched = null;
        Refresh();
    }

    /// <summary>Closes the screen.</summary>
    public void Close() => IsOpen = false;

    /// <summary>Moves the scroll by some rows (down is positive), kept between 0 and <paramref name="max"/>.</summary>
    /// <param name="rows">The rows to move.</param>
    /// <param name="max">The largest scroll (the layout knows it).</param>
    public void ScrollBy(int rows, int max) => Scroll = Math.Clamp(Scroll + rows, 0, Math.Max(max, 0));

    /// <summary>Looks the query up again when it has changed: the matches are new and the grid goes back to the top.</summary>
    public void Refresh()
    {
        var text = Query.Text;
        if (string.Equals(text, _searched, StringComparison.Ordinal))
        {
            return;
        }

        _searched = text;
        Matches = _catalogue.Search(text);
        Scroll = 0;
    }
}
