using System.Globalization;
using FontStashSharp;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Vocaterra.Game.Core.Items.Creative;
using Vocaterra.Game.Graphics;
using Vocaterra.Game.UI.Common;

namespace Vocaterra.Game.UI.Creative;

/// <summary>
/// The craft-anything screen (G while the cheat is on; J01): the search box, the grid of every item the query finds (each cell its icon) and, in a column beside it, JEI's recipe
/// view of the hovered item: its Spanish label and English word, its stack limit and every recipe that makes it. Drawing only: the state is <see cref="CreativeScreen"/>, the
/// places are <see cref="CreativeLayout"/>. The colours and the font are the other panels'.
/// </summary>
public sealed class CreativeLayer : IFrameLayer
{
    private const int LineHeight = 20;
    private const int PaneIcon = 24;

    private static readonly Color Gold = new(255, 214, 64);
    private static readonly Color Known = new(255, 240, 190);
    private static readonly Color Hints = UiPalette.Muted.ToColor();
    private static readonly Color Empty = new(30, 30, 44, 230);
    private static readonly Color Filled = new(16, 16, 30, 240);
    private static readonly Color Edge = new(70, 70, 90);
    private static readonly Color Refusal = new(255, 140, 110);

    /// <summary>Wraps a text to a width, at spaces, in at most <paramref name="maxLines"/> lines (the last one is cut with an ellipsis when the text is longer); a word wider than the width is cut.</summary>
    /// <param name="font">The font the text is measured in.</param>
    /// <param name="text">The text.</param>
    /// <param name="width">The width of a line.</param>
    /// <param name="maxLines">The most lines.</param>
    public static IReadOnlyList<string> Wrap(SpriteFontBase font, string text, int width, int maxLines)
    {
        var lines = new List<string>();
        var current = string.Empty;
        var words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        for (var i = 0; i < words.Length; i++)
        {
            var trial = current.Length == 0 ? words[i] : current + " " + words[i];
            if (DrawHelpers.Width(font, trial) <= width || current.Length == 0)
            {
                current = trial;
                continue;
            }

            lines.Add(current);
            current = words[i];
            if (lines.Count == maxLines)
            {
                break;
            }
        }

        if (lines.Count < maxLines && current.Length > 0)
        {
            lines.Add(current);
        }
        else if (lines.Count == maxLines && lines.Count > 0)
        {
            lines[^1] = DrawHelpers.Fit(font, lines[^1] + "…", width);
        }

        return [.. lines.Select(line => DrawHelpers.Fit(font, line, width))];
    }

    /// <inheritdoc />
    public void Draw(SpriteBatch spriteBatch, FrameView view)
    {
        if (view.Creative is not { IsOpen: true } screen)
        {
            return;
        }

        var pixel = view.Pixel;
        var font = view.Fonts.Get(FontProvider.NativeSize);
        var viewport = new Rectangle(0, 0, view.ViewportWidth, view.ViewportHeight);
        spriteBatch.Draw(pixel, viewport, new Color(6, 6, 14, 150));

        var layout = new CreativeLayout(viewport.Width, viewport.Height, screen.Matches.Count, screen.Scroll);
        var panel = new Rectangle(layout.X, layout.Y, layout.Width, layout.Height);
        spriteBatch.Draw(pixel, panel, new Color(18, 18, 34, 250));
        DrawHelpers.Border(spriteBatch, pixel, panel, 2, Gold);

        var ui = view.Session.Locale;
        var left = layout.GridX;
        var inner = layout.Width - (CreativeLayout.Padding * 2);
        var count = ui.Ui("craftAnythingCount", ("n", screen.Matches.Count.ToString(CultureInfo.InvariantCulture)));
        var countWidth = (int)DrawHelpers.Width(font, count);
        DrawHelpers.Text(spriteBatch, font, DrawHelpers.Fit(font, ui.Ui("craftAnythingTitle"), inner - countWidth - 12), new Vector2(left, panel.Top + 10), Gold);
        DrawHelpers.Text(spriteBatch, font, count, new Vector2(panel.Right - CreativeLayout.Padding - countWidth, panel.Top + 10), Known);

        DrawSearch(spriteBatch, view, font, layout, screen);

        var hovered = view.Mouse is { } pointer ? layout.CellAt(pointer.X, pointer.Y) : null;
        if (hovered is null && screen.Pinned is { } pinned)
        {
            var at = -1;
            for (var i = 0; i < screen.Matches.Count && at < 0; i++)
            {
                at = screen.Matches[i].Id == pinned ? i : -1;
            }

            hovered = at >= 0 ? at : null;
        }

        if (screen.Matches.Count == 0)
        {
            DrawHelpers.Text(spriteBatch, font, DrawHelpers.Fit(font, ui.Ui("craftAnythingNone"), layout.Pane.X - left - CreativeLayout.Gap), new Vector2(left, layout.BodyTop + 4), Refusal);
        }

        var first = layout.Scroll * layout.Columns;
        var last = Math.Min(screen.Matches.Count, first + (layout.VisibleRows * layout.Columns));
        for (var i = first; i < last; i++)
        {
            if (layout.CellBox(i) is { } box)
            {
                DrawCell(spriteBatch, view, new Rectangle(box.X, box.Y, box.Width, box.Height), screen.Matches[i], hovered == i);
            }
        }

        if (layout.Scrolls)
        {
            var track = layout.Track;
            spriteBatch.Draw(pixel, new Rectangle(track.X, track.Y, track.Width, track.Height), Edge);
            var thumb = layout.Thumb;
            spriteBatch.Draw(pixel, new Rectangle(thumb.X, thumb.Y, thumb.Width, thumb.Height), Gold);
        }

        DrawPane(spriteBatch, view, font, layout, hovered is { } index ? screen.Matches[index] : null);

        var hints = DrawHelpers.Width(font, ui.Ui("craftAnythingHints")) <= layout.FooterWidth ? ui.Ui("craftAnythingHints") : ui.Ui("craftAnythingHintsShort");
        DrawHelpers.Text(spriteBatch, font, DrawHelpers.Fit(font, hints, layout.FooterWidth), new Vector2(left, layout.FooterY), Hints);
    }

    private static void DrawSearch(SpriteBatch spriteBatch, FrameView view, SpriteFontBase font, CreativeLayout layout, CreativeScreen screen)
    {
        var box = new Rectangle(layout.Search.X, layout.Search.Y, layout.Search.Width, layout.Search.Height);
        spriteBatch.Draw(view.Pixel, box, Empty);
        DrawHelpers.Border(spriteBatch, view.Pixel, box, 1, Gold);
        var textTop = box.Y + ((box.Height - 16) / 2);
        var query = screen.Query;
        var room = box.Width - 16;
        if (query.Text.Length == 0)
        {
            DrawHelpers.Text(spriteBatch, font, DrawHelpers.Fit(font, view.Session.Locale.Ui("craftAnythingSearch"), room), new Vector2(box.X + 8, textTop), Hints);
        }
        else
        {
            DrawHelpers.Text(spriteBatch, font, DrawHelpers.Fit(font, query.Text, room), new Vector2(box.X + 8, textTop), Known);
        }

        if ((view.Tick / 20) % 2 == 0)
        {
            var caretX = box.X + 8 + (int)DrawHelpers.Width(font, query.Text[..Math.Min(query.Caret, query.Text.Length)]);
            spriteBatch.Draw(view.Pixel, new Rectangle(Math.Min(caretX, box.Right - 6), textTop, 2, 16), Known);
        }
    }

    private static void DrawCell(SpriteBatch spriteBatch, FrameView view, Rectangle box, CreativeItem item, bool hot)
    {
        spriteBatch.Draw(view.Pixel, box, Filled);
        DrawHelpers.Border(spriteBatch, view.Pixel, box, hot ? 2 : 1, hot ? Gold : Edge);
        var size = box.Width - 8;
        view.DrawIcon(spriteBatch, item.Id, new Rectangle(box.X + 4, box.Y + 4, size, size));
    }

    private static void DrawPane(SpriteBatch spriteBatch, FrameView view, SpriteFontBase font, CreativeLayout layout, CreativeItem? hovered)
    {
        var ui = view.Session.Locale;
        var box = new Rectangle(layout.Pane.X, layout.Pane.Y, layout.Pane.Width, layout.Pane.Height);
        spriteBatch.Draw(view.Pixel, box, Filled);
        DrawHelpers.Border(spriteBatch, view.Pixel, box, 1, Edge);
        var x = box.X + 8;
        var width = box.Width - 16;

        // The hint stands at the foot of the pane, wrapped to its width, so the recipes above it never run into it.
        var hint = Wrap(font, ui.Ui("craftAnythingGive"), width, 2);
        var hintTop = box.Bottom - 6 - (hint.Count * LineHeight);
        for (var i = 0; i < hint.Count; i++)
        {
            DrawHelpers.Text(spriteBatch, font, hint[i], new Vector2(x, hintTop + (i * LineHeight)), Hints);
        }

        var y = box.Y + 6;
        var pane = hovered is null ? null : view.Creative!.Catalogue.PaneOf(hovered.Id, view.Session.Recipes);
        if (pane is null)
        {
            foreach (var line in Wrap(font, ui.Ui("craftAnythingPoint"), width, Math.Max(1, (hintTop - y) / LineHeight)))
            {
                DrawHelpers.Text(spriteBatch, font, line, new Vector2(x, y), Hints);
                y += LineHeight;
            }

            return;
        }

        DrawHelpers.Text(spriteBatch, font, DrawHelpers.Fit(font, pane.Item.Label, width), new Vector2(x, y), Known);
        y += LineHeight;
        if (pane.Item.English is { } english)
        {
            DrawHelpers.Text(spriteBatch, font, DrawHelpers.Fit(font, english, width), new Vector2(x, y), Dialogue.DialoguePanel.EnglishColor);
            y += LineHeight;
        }

        DrawHelpers.Text(spriteBatch, font, DrawHelpers.Fit(font, ui.Ui("craftAnythingStack", ("n", pane.StackLimit.ToString(CultureInfo.InvariantCulture))), width), new Vector2(x, y), Hints);
        y += LineHeight + 4;
        spriteBatch.Draw(view.Pixel, new Rectangle(x, y - 2, width, 1), new Color(255, 214, 64, 90));
        y += 4;

        if (pane.Recipes.Count == 0)
        {
            foreach (var line in Wrap(font, ui.Ui("craftAnythingNoRecipe"), width, Math.Max(1, (hintTop - y) / LineHeight)))
            {
                DrawHelpers.Text(spriteBatch, font, line, new Vector2(x, y), Hints);
                y += LineHeight;
            }

            return;
        }

        foreach (var recipe in pane.Recipes)
        {
            // A recipe is a heading, the ingredients as icons with their counts (wrapped onto another row when they do not fit) and the station.
            var perRow = Math.Max(1, width / (PaneIcon + 30));
            var rows = Math.Max(1, (recipe.Ingredients.Count + perRow - 1) / perRow);
            var height = LineHeight + (rows * (PaneIcon + 4)) + LineHeight + 6;
            if (y + height > hintTop)
            {
                DrawHelpers.Text(spriteBatch, font, "…", new Vector2(x, Math.Min(y, hintTop - LineHeight)), Hints);
                return;
            }

            var heading = recipe.Repairs ? ui.Ui("craftRepair") : ui.Ui("craftAnythingMakes", ("n", recipe.OutputCount.ToString(CultureInfo.InvariantCulture)));
            DrawHelpers.Text(spriteBatch, font, DrawHelpers.Fit(font, heading, width), new Vector2(x, y), recipe.Repairs ? Refusal : Gold);
            y += LineHeight;
            for (var i = 0; i < recipe.Ingredients.Count; i++)
            {
                var part = recipe.Ingredients[i];
                var cellX = x + ((i % perRow) * (width / perRow));
                var cellY = y + ((i / perRow) * (PaneIcon + 4));
                view.DrawIcon(spriteBatch, part.Item, new Rectangle(cellX, cellY, PaneIcon, PaneIcon));
                DrawHelpers.Text(spriteBatch, font, "×" + part.Count.ToString(CultureInfo.InvariantCulture), new Vector2(cellX + PaneIcon + 3, cellY + 4), Known);
            }

            y += rows * (PaneIcon + 4);
            var station = recipe.Station is null
                ? ui.Ui("craftingByHand")
                : ui.Ui("craftAnythingStation", ("station", recipe.StationEnglish is { } en ? $"{recipe.Station} ({en})" : recipe.Station));
            DrawHelpers.Text(spriteBatch, font, DrawHelpers.Fit(font, station, width), new Vector2(x, y), Hints);
            y += LineHeight + 6;
        }
    }
}
