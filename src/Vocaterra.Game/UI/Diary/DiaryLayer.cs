using System.Globalization;
using FontStashSharp;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Vocaterra.Game.Core.Dialogue;
using Vocaterra.Game.Core.Diary;
using Vocaterra.Game.Core.Language.Book;
using Vocaterra.Game.Graphics;
using Vocaterra.Game.UI.Book;
using Vocaterra.Game.UI.Common;

namespace Vocaterra.Game.UI.Diary;

/// <summary>
/// The diary (U, or the diary item; DY01, DY03): the book's sibling, an open two-page spread on the book's cover and paper
/// (<see cref="BookSpread"/>, the book's <see cref="BookGeometry"/>) with a green cover. The left page lists what the player did today
/// (<c>Ate: pan ×2</c>, from the day log); the right page shows today's guided Spanish questions, the player's answers, any grammar recast,
/// the diary's replies, and the typing/speaking input box. Everything is drawn in code (D-game-5).
/// </summary>
public sealed class DiaryLayer : IFrameLayer
{
    private static readonly Color CoverDark = new(28, 56, 40);
    private static readonly Color Cover = new(44, 88, 62);
    private static readonly Color CoverLight = new(66, 118, 86);
    private static readonly Color Accent = new(40, 96, 66);
    private static readonly Color Ink = UiPalette.Ink.ToColor();
    private static readonly Color InkMeta = UiPalette.InkMeta.ToColor();
    private static readonly Color CorrectionInk = new(162, 74, 34);
    private static readonly Color WarnInk = new(170, 52, 42);
    private static readonly Color InputFill = new(246, 240, 224);
    private static readonly Color Cream = new(226, 236, 214);
    private static readonly Color Dim = new(6, 6, 14, 236);

    private readonly record struct StyledRow(string Text, Color Colour);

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

        // Headings: page title on the left, day number / question progress on the right.
        var left = geometry.ContentLeft;
        var right = geometry.ContentRight;
        var title = DrawHelpers.Fit(big, ui.Ui("diaryTitle"), right - left);
        spriteBatch.DrawString(big, title, new Vector2(left, geometry.TitleTop), Accent);
        var today = DrawHelpers.Fit(font, ui.Ui("diaryToday", ("day", session.Day.ToString(CultureInfo.InvariantCulture))), geometry.DetailRight - geometry.DetailLeft);
        spriteBatch.DrawString(font, today, new Vector2(geometry.DetailRight - DrawHelpers.Width(font, today), geometry.TitleTop + 16), InkMeta);
        spriteBatch.Draw(pixel, new Rectangle(left, geometry.RuleTop, right - left, 2), Accent);
        spriteBatch.Draw(pixel, new Rectangle(geometry.DetailLeft, geometry.RuleTop, geometry.DetailRight - geometry.DetailLeft, 1), BookSpread.PageEdgeLine);

        DrawLeftPage(spriteBatch, font, geometry, view);
        DrawRightPage(spriteBatch, pixel, font, geometry, view);

        var hintRoom = geometry.Panel.Width - 56;
        var hints = view.Diary.IsTyping
            ? ui.Ui("diaryTypingHints")
            : DrawHelpers.Width(font, ui.Ui("diaryHints")) <= hintRoom ? ui.Ui("diaryHints") : ui.Ui("diaryHintsShort");
        DrawHelpers.Text(spriteBatch, font, DrawHelpers.Fit(font, hints, hintRoom), new Vector2(geometry.Panel.X + 28, geometry.Panel.Bottom - 24), Cream);
    }

    private static void DrawLeftPage(SpriteBatch spriteBatch, SpriteFontBase font, BookGeometry geometry, FrameView view)
    {
        var session = view.Session;
        var ui = session.Locale;
        var left = geometry.ContentLeft;
        var width = geometry.ContentRight - left;
        var lines = DiaryLines.Of(session.Diary.Today, ui, npc => session.Data.Npcs.CalledOf(npc), lesson => session.Data.Lessons.Find(lesson)?.ShortTitle ?? lesson);
        var rows = new List<string>();
        foreach (var line in lines)
        {
            rows.AddRange(BookLayer.Wrap(font, line, width));
        }

        var visible = geometry.LinesVisible;
        view.Diary.ClampTo(rows.Count, visible);
        var y = geometry.ContentTop;
        if (rows.Count == 0)
        {
            foreach (var row in BookLayer.Wrap(font, ui.Ui("diaryNothingToday"), width))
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
            spriteBatch.DrawString(font, DrawHelpers.Fit(font, position, width), new Vector2(left, geometry.Paper.Bottom - 22), InkMeta);
        }
    }

    private static void DrawRightPage(SpriteBatch spriteBatch, Texture2D pixel, SpriteFontBase font, BookGeometry geometry, FrameView view)
    {
        var session = view.Session;
        var ui = session.Locale;
        var diary = view.Diary;
        var x = geometry.DetailLeft;
        var width = geometry.DetailRight - x;
        var bottomLimit = geometry.Paper.Bottom - 16;

        // Build wrapped rows for today's already-answered entries.
        var history = new List<StyledRow>();
        foreach (var entry in session.DiaryJournal.ForDay(session.Day))
        {
            foreach (var line in BookLayer.Wrap(font, entry.Question, width))
            {
                history.Add(new StyledRow(line, Accent));
            }

            foreach (var line in BookLayer.Wrap(font, "> " + entry.Answer, width))
            {
                history.Add(new StyledRow(line, Ink));
            }

            if (entry.Correction is { Length: > 0 } correction)
            {
                foreach (var line in BookLayer.Wrap(font, ui.Ui("diaryCorrection", ("recast", correction)), width))
                {
                    history.Add(new StyledRow(line, CorrectionInk));
                }
            }

            foreach (var line in BookLayer.Wrap(font, entry.Reply, width))
            {
                history.Add(new StyledRow(line, Accent));
            }

            history.Add(new StyledRow(string.Empty, Ink));
        }

        if (diary.CurrentQuestion is { } current)
        {
            // Reserve space at the bottom of the right page for the active question, input box, and optional notice.
            var progress = ui.Ui("diaryProgress", ("index", (diary.QuestionIndex + 1).ToString(CultureInfo.InvariantCulture)), ("count", diary.Questions.Count.ToString(CultureInfo.InvariantCulture)));
            var qLines = BookLayer.Wrap(font, current.Spanish, width);
            IReadOnlyList<string> glossLines = diary.ShowEnglish && !string.IsNullOrEmpty(current.English) ? BookLayer.Wrap(font, current.English, width) : [];
            IReadOnlyList<string> noticeLines = diary.Notice is { Length: > 0 } notice ? BookLayer.Wrap(font, notice, width) : [];
            var inputHeight = 30;
            var activeHeight = BookGeometry.LineHeight // progress header
                + (qLines.Count * BookGeometry.LineHeight)
                + (glossLines.Count * BookGeometry.LineHeight)
                + 8
                + inputHeight
                + (noticeLines.Count > 0 ? 6 + (noticeLines.Count * BookGeometry.LineHeight) : 0);

            var activeTop = Math.Max(geometry.ContentTop, bottomLimit - activeHeight);
            var historyRoom = activeTop - geometry.ContentTop - 10;
            var historyVisible = Math.Max(0, historyRoom / BookGeometry.LineHeight);
            if (historyVisible > 0 && history.Count > 0)
            {
                var start = Math.Max(0, history.Count - historyVisible);
                var y = geometry.ContentTop;
                for (var i = start; i < history.Count; i++)
                {
                    if (history[i].Text.Length > 0)
                    {
                        spriteBatch.DrawString(font, history[i].Text, new Vector2(x, y), history[i].Colour);
                    }

                    y += BookGeometry.LineHeight;
                }

                spriteBatch.Draw(pixel, new Rectangle(x, activeTop - 6, width, 1), BookSpread.PageEdgeLine);
            }

            var cursorY = activeTop;
            spriteBatch.DrawString(font, DrawHelpers.Fit(font, progress, width), new Vector2(x, cursorY), InkMeta);
            cursorY += BookGeometry.LineHeight;
            foreach (var row in qLines)
            {
                spriteBatch.DrawString(font, row, new Vector2(x, cursorY), Accent);
                cursorY += BookGeometry.LineHeight;
            }

            foreach (var row in glossLines)
            {
                spriteBatch.DrawString(font, row, new Vector2(x, cursorY), InkMeta);
                cursorY += BookGeometry.LineHeight;
            }

            cursorY += 6;
            var box = new Rectangle(x, cursorY, width, inputHeight);
            spriteBatch.Draw(pixel, box, InputFill);
            DrawHelpers.Border(spriteBatch, pixel, box, diary.IsTyping || diary.Listening ? 2 : 1, diary.IsTyping || diary.Listening ? Accent : BookSpread.PageEdgeLine);
            var typed = diary.Entry.Text;
            var textY = box.Top + ((box.Height - 18) / 2);
            if (diary.Thinking)
            {
                spriteBatch.DrawString(font, DrawHelpers.Fit(font, ui.Ui("diaryThinking"), width - 16), new Vector2(box.Left + 8, textY), Accent);
            }
            else if (diary.Listening)
            {
                spriteBatch.DrawString(font, DrawHelpers.Fit(font, ui.Ui("diaryListening"), width - 16), new Vector2(box.Left + 8, textY), Accent);
            }
            else if (typed.Length > 0 || diary.IsTyping)
            {
                var (visibleText, _) = TextWrap.Window(diary.IsTyping ? typed + "|" : typed, int.MaxValue, width - 16, text => DrawHelpers.Width(font, text));
                spriteBatch.DrawString(font, visibleText, new Vector2(box.Left + 8, textY), Ink);
            }
            else
            {
                spriteBatch.DrawString(font, DrawHelpers.Fit(font, ui.Ui("diaryAnswerHere"), width - 16), new Vector2(box.Left + 8, textY), InkMeta);
            }

            cursorY = box.Bottom + 6;
            foreach (var row in noticeLines)
            {
                spriteBatch.DrawString(font, row, new Vector2(x, cursorY), WarnInk);
                cursorY += BookGeometry.LineHeight;
            }
        }
        else
        {
            foreach (var row in BookLayer.Wrap(font, ui.Ui("diaryAllDone"), width))
            {
                history.Add(new StyledRow(row, InkMeta));
            }

            var visible = Math.Max(1, (bottomLimit - geometry.ContentTop) / BookGeometry.LineHeight);
            diary.ClampRightTo(history.Count, visible);
            var y = geometry.ContentTop;
            for (var i = diary.RightOffset; i < history.Count && i < diary.RightOffset + visible; i++)
            {
                if (history[i].Text.Length > 0)
                {
                    spriteBatch.DrawString(font, history[i].Text, new Vector2(x, y), history[i].Colour);
                }

                y += BookGeometry.LineHeight;
            }
        }
    }
}
