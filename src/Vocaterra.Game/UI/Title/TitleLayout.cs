using Vocaterra.Game.Core.Title;
using Vocaterra.Game.UI.Common;
using Vocaterra.Game.UI.Menu;

namespace Vocaterra.Game.UI.Title;

/// <summary>
/// The title screen's pages on a canvas, in plain numbers (Q01; <see cref="TitleLayer"/> draws them, <see cref="TitleMetrics"/> answers the pointer from them). Every page is a panel in the Esc menu's look, centred;
/// the main page has the game's name above it. The New game page's rows run from the name to the Create button, with the terrain options' sliders under the world type (Q03: <see cref="TerrainTop"/>, one row each of
/// <see cref="TerrainRowHeight"/>; when the canvas is too short for them all the group shows as many as fit and scrolls, and the notice, the buttons and the hint keep their places at the panel's foot).
/// </summary>
public readonly record struct TitleLayout
{
    /// <summary>The width of the label column to the left of the New page's three text fields (Z02).</summary>
    public const int LabelWidth = 110;

    /// <summary>The distance kept from the canvas's edge.</summary>
    public const int Margin = 8;

    /// <summary>The height of a button of the main page.</summary>
    public const int ButtonHeight = 44;

    /// <summary>The space between the main page's buttons.</summary>
    public const int ButtonGap = 12;

    /// <summary>The space above a page's rows (its heading).</summary>
    public const int HeaderHeight = 44;

    /// <summary>The height of a text field and of a button inside a page.</summary>
    public const int FieldHeight = 30;

    /// <summary>The height of a world's row on the Load page: its name, and under it its seed, type and time, and its terrain (Q03).</summary>
    public const int WorldRowHeight = 66;

    /// <summary>The height of the game's name above the main page (a 64 pixel font).</summary>
    public const int NameHeight = 64;

    /// <summary>The height of a terrain slider's row (the Esc menu's row height).</summary>
    public const int TerrainRowHeight = 30;

    /// <summary>The height of the terrain group's label line above its rows.</summary>
    public const int TerrainLabelHeight = 20;

    /// <summary>The height of one line of the hint under the terrain rows (the focused slider's text: three lines when the canvas has room, else two).</summary>
    public const int TerrainHintLine = 20;

    /// <summary>The width of the value text (a number and its unit, or a stop's name) to the right of a terrain slider's track.</summary>
    public const int TerrainValueWidth = 120;

    /// <summary>The width of the New page's Defaults button.</summary>
    public const int DefaultsWidth = 110;

    /// <summary>How many lines the box under the Load page's list has (Q04): a refusal, or the whole text of the chosen world's row where its row cut it.</summary>
    public const int DetailLines = 4;

    /// <summary>The height of one line of the Load page's detail box.</summary>
    public const int DetailLineHeight = 20;

    private const int ActionHeight = 36;
    private const int NoticeHeight = 22;
    private const int HintHeight = 34;
    private const int DetailHeight = DetailLines * DetailLineHeight;

    // What the Load page has besides its rows: the heading, the detail box (where its notice is), the buttons and the hint, with their gaps.
    private const int ListOverhead = HeaderHeight + DetailHeight + 4 + ActionHeight + 8 + HintHeight;

    /// <summary>Computes the layout of a page on a canvas.</summary>
    /// <param name="viewportWidth">The canvas's width.</param>
    /// <param name="viewportHeight">The canvas's height.</param>
    /// <param name="page">The page.</param>
    /// <param name="terrainRows">How many terrain options the New page has (Q03), 0 for none.</param>
    public TitleLayout(int viewportWidth, int viewportHeight, TitlePage page, int terrainRows = 0)
    {
        Page = page;
        var limit = viewportHeight - (2 * Margin);
        var width = page switch
        {
            TitlePage.Main => Math.Min(440, viewportWidth - 32),
            TitlePage.New => Math.Min(560, viewportWidth - 32),
            TitlePage.Load => Math.Min(640, viewportWidth - 32),
            TitlePage.ConfirmDelete => Math.Min(520, viewportWidth - 32),
            _ => Math.Min(680, viewportWidth - 32),
        };
        var newFixed = HeaderHeight + 176 + 4 + NoticeHeight + 8 + ActionHeight + 8 + HintHeight;
        var rows = page == TitlePage.New ? Math.Max(0, terrainRows) : 0;
        var roomy = limit - newFixed - (TerrainLabelHeight + 4 + (3 * TerrainHintLine)) >= rows * TerrainRowHeight;
        var hintLines = roomy ? 3 : 2; // a long hint gets a third line when every slider still fits
        var chrome = TerrainLabelHeight + 4 + (hintLines * TerrainHintLine);
        var visible = rows == 0 ? 0 : Math.Clamp((limit - newFixed - chrome) / TerrainRowHeight, 0, rows);
        if (visible == 0)
        {
            chrome = 0; // a canvas too short for the label, one slider and the hint (under 1280 x 720 at 150 percent): the group is left off rather than drawn over the notice and the buttons
            hintLines = 0;
        }
        TerrainRowCount = rows;
        TerrainCapacity = visible;
        TerrainHintLines = hintLines;
        var newBottom = newFixed + (visible == 0 ? 0 : chrome + (visible * TerrainRowHeight));
        var wanted = page switch
        {
            TitlePage.Main => 16 + (TitleSlot.MainCount * ButtonHeight) + ((TitleSlot.MainCount - 1) * ButtonGap) + 8 + NoticeHeight + HintHeight,
            TitlePage.New => newBottom,
            TitlePage.Load => ListOverhead + (5 * WorldRowHeight),
            TitlePage.ConfirmDelete => HeaderHeight + 96 + ActionHeight + 8 + HintHeight,
            _ => 640,
        };
        var height = Math.Min(wanted, limit);
        var block = page == TitlePage.Main ? NameHeight + 24 + height : height;
        var top = Math.Max(Margin, (viewportHeight - block) / 2);
        NameY = top;
        var panelY = page == TitlePage.Main ? top + NameHeight + 24 : top;
        if (page == TitlePage.Main && panelY + height > viewportHeight - Margin)
        {
            panelY = Math.Max(Margin, viewportHeight - Margin - height);
            NameY = Math.Max(0, panelY - 24 - NameHeight);
        }

        Panel = new PixelBox((viewportWidth - width) / 2, panelY, width, height);
        var left = Panel.X + 16;
        var inner = Panel.Width - 32;
        ListTop = Panel.Y + (page == TitlePage.Main ? 16 : HeaderHeight);
        var hintY = Panel.Bottom - 28;
        HintY = hintY;
        var buttonsY = Panel.Bottom - HintHeight - 8 - ActionHeight;
        Notice = page == TitlePage.Main
            ? new PixelBox(left, Panel.Bottom - HintHeight - NoticeHeight - 2, inner, NoticeHeight)
            : page == TitlePage.Load
                ? new PixelBox(left, buttonsY - 4 - DetailHeight, inner, DetailHeight) // the Load page's notice wraps over the detail box's lines
                : new PixelBox(left, buttonsY - 4 - NoticeHeight, inner, NoticeHeight);
        Capacity = Math.Max(1, (height - ListOverhead) / WorldRowHeight);
        var fieldX = left + LabelWidth; // the labels stand to the left of their fields, so the three text rows take no more height than the two with labels above them did (Z02)
        var fieldWidth = inner - LabelWidth;
        PlayerField = new PixelBox(fieldX, ListTop + 4, fieldWidth, FieldHeight);
        NameField = new PixelBox(fieldX, ListTop + 42, fieldWidth, FieldHeight);
        SeedField = new PixelBox(fieldX, ListTop + 80, fieldWidth - 8 - 110, FieldHeight);
        RandomButton = new PixelBox(left + inner - 110, ListTop + 80, 110, FieldHeight);
        TypeRow = new PixelBox(left, ListTop + 138, inner, FieldHeight);
        TerrainTop = ListTop + 176;
        TerrainRowsTop = TerrainTop + TerrainLabelHeight;
        TerrainHint = new PixelBox(left, TerrainRowsTop + (visible * TerrainRowHeight) + 4, inner, hintLines * TerrainHintLine);
        var taken = rows == 0 ? 0 : DefaultsWidth + 8; // the Defaults button stands first when there are sliders to reset
        var half = (inner - taken - 8) / 2;
        DefaultsButton = rows == 0 ? default : new PixelBox(left, buttonsY, DefaultsWidth, ActionHeight);
        Create = new PixelBox(left + taken, buttonsY, half, ActionHeight);
        NewBack = new PixelBox(left + taken + half + 8, buttonsY, half, ActionHeight);
        LoadButton = new PixelBox(left, buttonsY, 120, ActionHeight);
        DeleteButton = new PixelBox(left + 128, buttonsY, 120, ActionHeight);
        LoadBack = new PixelBox(left + inner - 120, buttonsY, 120, ActionHeight);
        Message = new PixelBox(left, ListTop + 8, inner, 80);
        var confirmY = Panel.Bottom - HintHeight - 8 - ActionHeight;
        ConfirmDelete = new PixelBox(Panel.X + (Panel.Width / 2) - 156, confirmY, 140, ActionHeight);
        ConfirmKeep = new PixelBox(Panel.X + (Panel.Width / 2) + 16, confirmY, 140, ActionHeight);
    }

    /// <summary>The page.</summary>
    public TitlePage Page { get; }

    /// <summary>The panel.</summary>
    public PixelBox Panel { get; }

    /// <summary>The top of the game's name above the main page.</summary>
    public int NameY { get; }

    /// <summary>The top of what is under the heading.</summary>
    public int ListTop { get; }

    /// <summary>The top of the hint line at the panel's foot.</summary>
    public int HintY { get; }

    /// <summary>The line above the buttons where a refusal or a failure is said; on the Load page it is the detail box of <see cref="DetailLines"/> lines, where the refusal wraps or the chosen world's whole text is shown (Q04).</summary>
    public PixelBox Notice { get; }

    /// <summary>How many worlds the Load page shows at once.</summary>
    public int Capacity { get; }

    /// <summary>The New page's Your name field (Z02), the first row.</summary>
    public PixelBox PlayerField { get; }

    /// <summary>The New page's world name field.</summary>
    public PixelBox NameField { get; }

    /// <summary>The New page's seed field.</summary>
    public PixelBox SeedField { get; }

    /// <summary>The New page's Random button.</summary>
    public PixelBox RandomButton { get; }

    /// <summary>The New page's world type row.</summary>
    public PixelBox TypeRow { get; }

    /// <summary>Where the terrain group's label line is on the New page (Q03).</summary>
    public int TerrainTop { get; }

    /// <summary>Where the first terrain slider's row is.</summary>
    public int TerrainRowsTop { get; }

    /// <summary>How many terrain options there are.</summary>
    public int TerrainRowCount { get; }

    /// <summary>How many terrain sliders are shown at once (all of them when the canvas has room; fewer, scrolling, when it has not).</summary>
    public int TerrainCapacity { get; }

    /// <summary>How many lines the hint under the sliders has (3 when the canvas has room, else 2).</summary>
    public int TerrainHintLines { get; }

    /// <summary>The place under the sliders where the focused slider's hint is written (<see cref="TerrainHintLines"/> lines of <see cref="TerrainHintLine"/>).</summary>
    public PixelBox TerrainHint { get; }

    /// <summary>The New page's Defaults button (an empty box when there are no terrain options).</summary>
    public PixelBox DefaultsButton { get; }

    /// <summary>The box of the terrain slider shown <paramref name="shown"/> rows from the top of the group.</summary>
    /// <param name="shown">How far down the group, from 0.</param>
    public PixelBox TerrainRow(int shown) => new(Panel.X + 12, TerrainRowsTop + (shown * TerrainRowHeight), Panel.Width - 24, TerrainRowHeight);

    /// <summary>The track of a terrain slider (the Esc menu's slider look: the label column, then the track, then the value).</summary>
    /// <param name="row">The row's box.</param>
    public static PixelBox Track(PixelBox row)
    {
        var x = MenuLayout.ControlX(row);
        return new PixelBox(x, row.Y + 11, Math.Max(40, row.Right - 8 - x - TerrainValueWidth), 8);
    }

    /// <summary>The New page's Create button.</summary>
    public PixelBox Create { get; }

    /// <summary>The New page's Back button.</summary>
    public PixelBox NewBack { get; }

    /// <summary>The Load page's Load button.</summary>
    public PixelBox LoadButton { get; }

    /// <summary>The Load page's Delete button.</summary>
    public PixelBox DeleteButton { get; }

    /// <summary>The Load page's Back button.</summary>
    public PixelBox LoadBack { get; }

    /// <summary>The confirmation's message.</summary>
    public PixelBox Message { get; }

    /// <summary>The confirmation's Delete button.</summary>
    public PixelBox ConfirmDelete { get; }

    /// <summary>The confirmation's Keep button.</summary>
    public PixelBox ConfirmKeep { get; }

    /// <summary>A button of the main page.</summary>
    /// <param name="index">The button's place from 0.</param>
    public PixelBox Button(int index) => new(Panel.X + 32, ListTop + (index * (ButtonHeight + ButtonGap)), Panel.Width - 64, ButtonHeight);

    /// <summary>The box of the world shown <paramref name="shown"/> rows from the top of the Load page's list.</summary>
    /// <param name="shown">How far down the list, from 0.</param>
    public PixelBox WorldRow(int shown) => new(Panel.X + 12, ListTop + (shown * WorldRowHeight), Panel.Width - 24, WorldRowHeight);
}
