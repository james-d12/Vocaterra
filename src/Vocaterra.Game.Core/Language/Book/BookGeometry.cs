namespace Vocaterra.Game.Core.Language.Book;

/// <summary>
/// The book's screen geometry at a viewport size (S28): the cover, the paper of the open book as two pages with the spine between them, the ribbon
/// bookmarks along the top edge and the areas the pages are written in. The left page lists (<see cref="ContentLeft"/> to <see cref="ContentRight"/>, the lines
/// the scroll moves over); the right page shows the selected item's detail (<see cref="DetailLeft"/> to <see cref="DetailRight"/>). The layer and the mouse
/// read the same numbers, so a click lands on the ribbon that is drawn there. Plain values.
/// </summary>
public sealed record BookGeometry(int ViewportWidth, int ViewportHeight)
{
    /// <summary>The widest the cover is (ON01: wider breathing room around the spread).</summary>
    public const int MaxPanelWidth = 1120;

    /// <summary>The gap from the window's edge to the cover on a wide canvas (ON01: widened from 10); a narrow canvas gives up some of it, down to <see cref="MinMargin"/>.</summary>
    public const int Margin = 18;

    /// <summary>The least gap from the window's edge to the cover (a 533 px canvas, 800 px at 150 percent, needs the room for its rows).</summary>
    public const int MinMargin = 10;

    /// <summary>The padding inside a page, between its edge and its writing.</summary>
    public const int Padding = 16;

    /// <summary>The height of one line of content, in pixels.</summary>
    public const int LineHeight = 19;

    /// <summary>The widest a ribbon's click area is, in pixels (it narrows when the paper is too narrow for the ribbons side by side, X08).</summary>
    public const int TabWidth = 124;

    /// <summary>The narrowest a ribbon is: the longest label (Phrases, Lessons) is seven letters, about 45 px in the font, with 8 px either side.</summary>
    public const int MinTabWidth = 72;

    /// <summary>The gap between two ribbons.</summary>
    public const int TabGap = 3;

    /// <summary>The height of a ribbon (it hangs from above the paper's top edge into the page).</summary>
    public const int TabHeight = 44;

    /// <summary>The width of the cover showing at the left, the right and the top of the paper.</summary>
    public const int CoverBorder = 9;

    /// <summary>The height of the cover above the paper (the ribbons rise out of it).</summary>
    public const int CoverTop = 18;

    /// <summary>The height of the cover under the paper (the key hints are written on it).</summary>
    public const int CoverBottom = 30;

    /// <summary>The width of the spine between the two pages.</summary>
    public const int SpineWidth = 14;

    /// <summary>The horizontal gap from the window's edge to the cover: <see cref="Margin"/> from a 720 px wide canvas up, narrowing to <see cref="MinMargin"/> on a narrow one.</summary>
    public int HorizontalMargin => Math.Clamp(ViewportWidth / 40, MinMargin, Margin);

    /// <summary>The vertical gap from the window's top and bottom edges to the cover (scales gently with viewport height).</summary>
    public int VerticalMargin => Math.Clamp(ViewportHeight / 20, Margin, 48);

    /// <summary>The cover.</summary>
    public BookRect Panel
    {
        get
        {
            var width = Math.Min(MaxPanelWidth, ViewportWidth - (HorizontalMargin * 2));
            var vertical = VerticalMargin;
            return new BookRect((ViewportWidth - width) / 2, vertical, width, ViewportHeight - (vertical * 2));
        }
    }

    /// <summary>The paper: the cover less its border, under the ribbons' rise and above the hints.</summary>
    public BookRect Paper => new(Panel.X + CoverBorder, Panel.Y + CoverTop, Panel.Width - (CoverBorder * 2), Panel.Height - CoverTop - CoverBottom);

    /// <summary>The width of one page.</summary>
    public int PageWidth => (Paper.Width - SpineWidth) / 2;

    /// <summary>The left page: the list.</summary>
    public BookRect LeftPage => new(Paper.X, Paper.Y, PageWidth, Paper.Height);

    /// <summary>The right page: the selected item's detail.</summary>
    public BookRect RightPage => new(Paper.X + PageWidth + SpineWidth, Paper.Y, PageWidth, Paper.Height);

    /// <summary>The spine between the pages.</summary>
    public BookRect Spine => new(Paper.X + PageWidth, Paper.Y, SpineWidth, Paper.Height);

    /// <summary>The top of the left page's title (U07: the page's name at 32 px in the ribbon's colour, under the ribbons) and of the right page's summary.</summary>
    public int TitleTop => Paper.Y + 36;

    /// <summary>The top of the ribbons' labels.</summary>
    public int TabsTop => Panel.Y + 12;

    /// <summary>The first ribbon's left edge.</summary>
    public int TabsLeft => Paper.X + 6;

    /// <summary>The rule under the title (U07: two pixels in the page's accent on the left page, one in the paper's rule colour on the right).</summary>
    public int RuleTop => Paper.Y + 72;

    /// <summary>The top of the content (U07: 80 px under the paper's top, 12 lower than before: the 32 px title costs a row).</summary>
    public int ContentTop => Paper.Y + 80;

    /// <summary>The left edge of the list (the text of a line starts here, before its indent).</summary>
    public int ContentLeft => LeftPage.X + Padding;

    /// <summary>The right edge of the list (a row's right-hand text, lamps, pips and speaker button end here).</summary>
    public int ContentRight => LeftPage.Right - Padding;

    /// <summary>The bottom of the content (the scroll position sits under it, on the paper).</summary>
    public int ContentBottom => Paper.Bottom - 28;

    /// <summary>The left edge of the right page's writing.</summary>
    public int DetailLeft => RightPage.X + Padding;

    /// <summary>The right edge of the right page's writing.</summary>
    public int DetailRight => RightPage.Right - Padding;

    /// <summary>The height of the writing on the right page (the detail scrolls within it, X03).</summary>
    public int DetailHeight => ContentBottom - ContentTop;

    /// <summary>How many whole lines of the list fit (at least one).</summary>
    public int LinesVisible => Math.Max(1, (ContentBottom - ContentTop) / LineHeight);

    /// <summary>
    /// The relative widths of the ribbons when seven of at least <see cref="MinTabWidth"/> do not fit along the paper (ON04: the Objectives ribbon made it seven): the length of
    /// each English label (Nouns, Verbs, Phrases, Lessons, What I said, Diary, Objectives), so a short label does not take the room a long one needs.
    /// </summary>
    private static readonly int[] TabWeights = [5, 5, 7, 7, 11, 5, 10];

    /// <summary>The room along the paper for the ribbons themselves, less the gaps between them.</summary>
    private int TabRoom => (Panel.Right - Padding) - TabsLeft - ((Enum.GetValues<BookPage>().Length - 1) * TabGap);

    /// <summary>
    /// The width of one ribbon when they all share the room equally: <see cref="TabWidth"/> when all of them fit along the paper (from its left padding), otherwise the share
    /// that does, never under <see cref="MinTabWidth"/>. When even <see cref="MinTabWidth"/> each does not fit (a small canvas, a large text scale), the ribbons are
    /// not equal: see <see cref="TabRect"/>.
    /// </summary>
    public int TabPixels => Math.Clamp(TabRoom / Enum.GetValues<BookPage>().Length, MinTabWidth, TabWidth);

    /// <summary>The click area of a ribbon, by page. Equal ribbons while <see cref="MinTabWidth"/> each fits; otherwise the room is shared by the length of the labels, so every ribbon stays inside the cover.</summary>
    /// <param name="page">The page.</param>
    public BookRect TabRect(BookPage page)
    {
        var count = Enum.GetValues<BookPage>().Length;
        var room = TabRoom;
        if (room / count >= MinTabWidth)
        {
            return new BookRect(TabsLeft + ((int)page * (TabPixels + TabGap)), Panel.Y + 4, TabPixels, TabHeight);
        }

        var total = TabWeights.Sum();
        var left = TabsLeft;
        for (var i = 0; i < (int)page; i++)
        {
            left += (room * TabWeights[i] / total) + TabGap;
        }

        return new BookRect(left, Panel.Y + 4, room * TabWeights[(int)page] / total, TabHeight);
    }

    /// <summary>The page whose ribbon is at a point, or <see langword="null"/> when the point is on no ribbon.</summary>
    /// <param name="x">The x of the point.</param>
    /// <param name="y">The y of the point.</param>
    public BookPage? TabAt(int x, int y)
    {
        foreach (var page in Enum.GetValues<BookPage>())
        {
            if (TabRect(page).Contains(x, y))
            {
                return page;
            }
        }

        return null;
    }

    /// <summary>
    /// The turning leaf at a moment of the page turn (<paramref name="progress"/> from 0 to 1): a sheet hinged at the spine. In the first half it is on the right
    /// page (forward) or the left page (back) and narrows to nothing at the spine; in the second half it widens on the other page. Its width is
    /// <c>|cos(pi * progress)|</c> of a page.
    /// </summary>
    /// <param name="progress">How far the turn has gone, 0 to 1.</param>
    /// <param name="forward">Whether the turn goes to a later page.</param>
    public BookRect Leaf(double progress, bool forward)
    {
        var p = Math.Clamp(progress, 0, 1);
        var width = (int)Math.Round(PageWidth * Math.Abs(Math.Cos(Math.PI * p)));
        var onRight = forward ? p < 0.5 : p >= 0.5;
        return onRight
            ? new BookRect(RightPage.X, Paper.Y, width, Paper.Height)
            : new BookRect(LeftPage.Right - width, Paper.Y, width, Paper.Height);
    }
}
