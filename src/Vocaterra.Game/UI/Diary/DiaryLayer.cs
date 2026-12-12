using System.Globalization;
using FontStashSharp;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Vocaterra.Game.Core.Diary;
using Vocaterra.Game.Core.Language.Book;
using Vocaterra.Game.Graphics;
using Vocaterra.Game.UI.Book;
using Vocaterra.Game.UI.Common;

namespace Vocaterra.Game.UI.Diary;

/// <summary>
/// The diary (U, or the diary item; DY01): the book's sibling, an open two-page spread on the book's cover and paper (<see cref="BookSpread"/>, the book's
/// <see cref="BookGeometry"/>) with a green cover. The left page lists what the player did today in English for now (<c>Ate: pan ×2</c>, from the day log); the right page says
/// that the questions come in a later version. It covers the screen while it is open and takes the keyboard (the player does not walk). Everything is drawn in code (D-game-5).
/// </summary>
public sealed class DiaryLayer : IFrameLayer
{
    private static readonly Color CoverDark = new(28, 56, 40);
    private static readonly Color Cover = new(44, 88, 62);
    private static readonly Color CoverLight = new(66, 118, 86);
    private static readonly Color Accent = new(40, 96, 66);
    private static readonly Color Ink = UiPalette.Ink.ToColor();
    private static readonly Color InkMeta = UiPalette.InkMeta.ToColor();
    private static readonly Color Cream = new(226, 236, 214);
    private static readonly Color Dim = new(6, 6, 14, 236);

    /// <inheritdoc />
    public void Draw(SpriteBatch spriteBatch, FrameView view)
    {
        if (!view.Diary.IsOpen)
        {
            return;
        }

        var pixel = view.Pixel;
        var font = view.Fonts.Get(FontProvider.NativeSize);
        var big = view.Fonts.Get(FontProvider.NativeSize * 2);
        var session = view.Session;
        var ui = session.Locale;
        spriteBatch.Draw(pixel, new Rectangle(0, 0, view.ViewportWidth, view.ViewportHeight), Dim);

        var geometry = new BookGeometry(view.ViewportWidth, view.ViewportHeight);
        BookSpread.DrawCover(spriteBatch, pixel, geometry, CoverDark, Cover, CoverLight);
        BookSpread.DrawPaper(spriteBatch, pixel, geometry);

        // The headings, as the book's: the page's name at 32 px in the cover's colour with a 2 px rule under it, a small summary at the right of the right page.
        var left = geometry.ContentLeft;
        var right = geometry.ContentRight;
        var title = DrawHelpers.Fit(big, ui.Ui("diaryTitle"), right - left);
        spriteBatch.DrawString(big, title, new Vector2(left, geometry.TitleTop), Accent);
        var today = DrawHelpers.Fit(font, ui.Ui("diaryToday", ("day", session.Day.ToString(CultureInfo.InvariantCulture))), geometry.DetailRight - geometry.DetailLeft);
        spriteBatch.DrawString(font, today, new Vector2(geometry.DetailRight - DrawHelpers.Width(font, today), geometry.TitleTop + 16), InkMeta);
        spriteBatch.Draw(pixel, new Rectangle(left, geometry.RuleTop, right - left, 2), Accent);
        spriteBatch.Draw(pixel, new Rectangle(geometry.DetailLeft, geometry.RuleTop, geometry.DetailRight - geometry.DetailLeft, 1), BookSpread.PageEdgeLine);

        // The left page: today's events, one wrapped line per kind.
        var lines = DiaryLines.Of(session.Diary.Today, ui, npc => session.Data.Npcs.CalledOf(npc), lesson => session.Data.Lessons.Find(lesson)?.ShortTitle ?? lesson);
        var rows = new List<string>();
        foreach (var line in lines)
        {
            rows.AddRange(BookLayer.Wrap(font, line, right - left));
        }

        var visible = geometry.LinesVisible;
        view.Diary.ClampTo(rows.Count, visible);
        var y = geometry.ContentTop;
        if (rows.Count == 0)
        {
            foreach (var row in BookLayer.Wrap(font, ui.Ui("diaryNothingToday"), right - left))
            {
                spriteBatch.DrawString(font, row, new Vector2(left, y), InkMeta);
                y += BookGeometry.LineHeight;
            }
        }

        for (var i = view.Diary.Offset; i < rows.Count && i < view.Diary.Offset + visible; i++)
        {
            spriteBatch.DrawString(font, rows[i], new Vector2(left, y), Ink);
            y += BookGeometry.LineHeight;
        }

        if (rows.Count > visible)
        {
            var position = ui.Ui("diaryLines", ("from", (view.Diary.Offset + 1).ToString(CultureInfo.InvariantCulture)), ("to", Math.Min(rows.Count, view.Diary.Offset + visible).ToString(CultureInfo.InvariantCulture)), ("count", rows.Count.ToString(CultureInfo.InvariantCulture)));
            spriteBatch.DrawString(font, DrawHelpers.Fit(font, position, right - left), new Vector2(left, geometry.Paper.Bottom - 22), InkMeta);
        }

        // The right page: the questions are not there yet.
        var top = geometry.ContentTop;
        foreach (var row in BookLayer.Wrap(font, ui.Ui("diaryQuestionsLater"), geometry.DetailRight - geometry.DetailLeft))
        {
            spriteBatch.DrawString(font, row, new Vector2(geometry.DetailLeft, top), InkMeta);
            top += BookGeometry.LineHeight;
        }

        var hintRoom = geometry.Panel.Width - 56;
        var hints = DrawHelpers.Width(font, ui.Ui("diaryHints")) <= hintRoom ? ui.Ui("diaryHints") : ui.Ui("diaryHintsShort");
        DrawHelpers.Text(spriteBatch, font, DrawHelpers.Fit(font, hints, hintRoom), new Vector2(geometry.Panel.X + 28, geometry.Panel.Bottom - 24), Cream);
    }
}
