using System.Globalization;
using FontStashSharp;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Vocaterra.Game.Core.Content;
using Vocaterra.Game.Core.Dialogue;
using Vocaterra.Game.Core.Diary;
using Vocaterra.Game.Core.Language.Book;
using Vocaterra.Game.Graphics;
using Vocaterra.Game.UI.Book;
using Vocaterra.Game.UI.Common;

namespace Vocaterra.Game.UI.Diary;

/// <summary>
/// The diary tab inside the journal (<see cref="BookPage.Diary"/>; DY01–DY05) and the one-line bedtime offer bar
/// (<c>Write in your diary? (Enter / Esc)</c>) shown before sleep. <see cref="BookLayer"/> calls <see cref="DrawPages"/>
/// on the shared open book spread; everything is drawn in code (D-game-5).
/// </summary>
public sealed class DiaryLayer : IFrameLayer
{
    private static readonly Color CoverLight = new(66, 118, 86);
    private static readonly Color Ink = UiPalette.Ink.ToColor();
    private static readonly Color InkMeta = UiPalette.InkMeta.ToColor();
    private static readonly Color CorrectionInk = new(162, 74, 34);
    private static readonly Color WarnInk = new(170, 52, 42);
    private static readonly Color InputFill = new(246, 240, 224);
    private static readonly Color SpeakerFill = new(246, 236, 210);
    private static readonly Color SelectedFill = new(220, 234, 232);
    private static readonly Color Cream = new(238, 220, 176);
    private static readonly Color OfferFill = new(24, 36, 28, 238);

    private readonly record struct StyledRow(string Text, Color Colour, string? SpeakLineId = null);

    private readonly record struct SuggestionChip(int X, int Y, int Width, int Height, string Label, string Text)
    {
        public int Bottom => Y + Height;
    }

    /// <inheritdoc />
    public void Draw(SpriteBatch spriteBatch, FrameView view)
    {
        if (view.BedtimeOfferOpen)
        {
            DrawBedtimeOffer(spriteBatch, view);
        }
    }

    /// <summary>Draws the Diary tab's Today / Entries toggle and left/right pages inside the open journal spread.</summary>
    internal static void DrawPages(SpriteBatch spriteBatch, Texture2D pixel, SpriteFontBase font, BookGeometry geometry, FrameView view, Color accent)
    {
        view.Diary.TabHits.Clear();
        view.Diary.DayHits.Clear();
        view.Diary.SpeakerHits.Clear();
        view.Diary.SuggestionHits.Clear();
        view.Diary.InputBoxHit = null;
        view.Diary.SkipButtonHit = null;

        DrawSubTabs(spriteBatch, pixel, font, geometry, view, accent);

        if (view.Diary.Tab == DiaryTab.Today)
        {
            DrawTodayLeft(spriteBatch, font, geometry, view);
            DrawTodayRight(spriteBatch, pixel, font, geometry, view, accent);
        }
        else
        {
            DrawEntriesLeft(spriteBatch, pixel, font, geometry, view, accent);
            DrawEntriesRight(spriteBatch, pixel, font, geometry, view, accent);
        }
    }

    /// <summary>Returns the footer key-hint line for the Diary tab inside the book.</summary>
    internal static string HintsFor(SpriteFontBase font, LocaleText ui, DiaryModel diary, int hintRoom)
    {
        var hints = diary.IsTyping
            ? ui.Ui("diaryTypingHints")
            : diary.Tab == DiaryTab.Entries
                ? ui.Ui("diaryEntriesHints")
                : DrawHelpers.Width(font, ui.Ui("diaryHints")) <= hintRoom ? ui.Ui("diaryHints") : ui.Ui("diaryHintsShort");
        return DrawHelpers.Fit(font, hints, hintRoom);
    }

    private static void DrawBedtimeOffer(SpriteBatch spriteBatch, FrameView view)
    {
        var font = view.Fonts.Get(FontProvider.NativeSize);
        var text = view.Session.Locale.Ui("diaryBedtimeOffer");
        var textWidth = (int)Math.Ceiling(DrawHelpers.Width(font, text));
        var boxWidth = Math.Min(view.ViewportWidth - 40, textWidth + 36);
        var boxHeight = 36;
        var box = new Rectangle((view.ViewportWidth - boxWidth) / 2, view.ViewportHeight - 132, boxWidth, boxHeight);
        spriteBatch.Draw(view.Pixel, box, OfferFill);
        DrawHelpers.Border(spriteBatch, view.Pixel, box, 2, CoverLight);
        DrawHelpers.Text(spriteBatch, font, DrawHelpers.Fit(font, text, boxWidth - 20), new Vector2(box.Left + 18, box.Top + 8), Cream);
    }

    // Compact Today | Entries toggle pills on the right-page header line (left of "Today, day N").
    private static void DrawSubTabs(SpriteBatch spriteBatch, Texture2D pixel, SpriteFontBase font, BookGeometry geometry, FrameView view, Color accent)
    {
        var ui = view.Session.Locale;
        string[] labels = [ui.Ui("diaryTabToday"), ui.Ui("diaryTabEntries")];
        var x = geometry.DetailLeft;
        var y = geometry.TitleTop + 12;
        const int Height = 22;
        for (var i = 0; i < labels.Length; i++)
        {
            var active = (i == 0 && view.Diary.Tab == DiaryTab.Today) || (i == 1 && view.Diary.Tab == DiaryTab.Entries);
            var w = Math.Max(68, (int)Math.Ceiling(DrawHelpers.Width(font, labels[i])) + 20);
            var rect = new Rectangle(x, y, w, Height);
            spriteBatch.Draw(pixel, rect, active ? accent : InputFill);
            DrawHelpers.Border(spriteBatch, pixel, rect, 1, active ? accent : BookSpread.PageEdgeLine);
            var labelX = rect.X + ((rect.Width - (int)DrawHelpers.Width(font, labels[i])) / 2);
            spriteBatch.DrawString(font, labels[i], new Vector2(labelX, rect.Top + 2), active ? UiPalette.RibbonLabel.ToColor() : InkMeta);
            view.Diary.TabHits.Add(new DiaryIndexHit(new DiaryBox(rect.X, rect.Y, rect.Width, rect.Height), i));
            x += w + 6;
        }
    }

    private static void DrawTodayLeft(SpriteBatch spriteBatch, SpriteFontBase font, BookGeometry geometry, FrameView view)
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

    private static void DrawTodayRight(SpriteBatch spriteBatch, Texture2D pixel, SpriteFontBase font, BookGeometry geometry, FrameView view, Color accent)
    {
        var session = view.Session;
        var ui = session.Locale;
        var diary = view.Diary;
        var x = geometry.DetailLeft;
        var width = geometry.DetailRight - x;
        var bottomLimit = geometry.Paper.Bottom - 16;

        var history = BuildEntryRows(session.DiaryJournal.ForDay(session.Day), font, ui, width, view.Recordings, accent);

        if (diary.CurrentQuestion is { } current)
        {
            var progress = ui.Ui("diaryProgress", ("index", (diary.QuestionIndex + 1).ToString(CultureInfo.InvariantCulture)), ("count", diary.Questions.Count.ToString(CultureInfo.InvariantCulture)));
            var hasRecording = current.RecordingId is { } recId && view.Recordings.Has(recId);
            var qWidth = hasRecording ? Math.Max(80, width - BookSpeakers.ButtonSize - BookSpeakers.Gap) : width;
            var qLines = BookLayer.Wrap(font, current.Spanish, qWidth);
            IReadOnlyList<string> glossLines = diary.ShowEnglish && !string.IsNullOrEmpty(current.English) ? BookLayer.Wrap(font, current.English, width) : [];
            IReadOnlyList<string> noticeLines = diary.Notice is { Length: > 0 } notice ? BookLayer.Wrap(font, notice, width) : [];
            var suggestions = diary.Thinking ? [] : current.EffectiveSuggestions;
            var chipLayout = LayoutSuggestionChips(suggestions, font, width);
            var suggestionsHeight = chipLayout.Count > 0 ? 8 + BookGeometry.LineHeight + chipLayout[^1].Bottom : 0;
            var inputHeight = 30;
            var activeHeight = BookGeometry.LineHeight
                + (qLines.Count * BookGeometry.LineHeight)
                + (glossLines.Count * BookGeometry.LineHeight)
                + 8
                + inputHeight
                + (noticeLines.Count > 0 ? 6 + (noticeLines.Count * BookGeometry.LineHeight) : 0)
                + suggestionsHeight;

            var naturalTop = geometry.ContentTop + (history.Count > 0 ? (history.Count * BookGeometry.LineHeight) + 10 : 0);
            var pinnedTop = Math.Max(geometry.ContentTop, bottomLimit - activeHeight);
            var activeTop = Math.Min(naturalTop, pinnedTop);
            var historyRoom = activeTop - geometry.ContentTop - 10;
            var historyVisible = Math.Max(0, historyRoom / BookGeometry.LineHeight);
            if (historyVisible > 0 && history.Count > 0)
            {
                var start = Math.Max(0, history.Count - historyVisible);
                DrawStyledRows(spriteBatch, pixel, font, history, start, historyVisible, x, geometry.ContentTop, width, diary, accent);
                spriteBatch.Draw(pixel, new Rectangle(x, activeTop - 6, width, 1), BookSpread.PageEdgeLine);
            }

            var cursorY = activeTop;
            var skipLabel = ui.Ui("diarySkip");
            var skipWidth = (int)Math.Ceiling(DrawHelpers.Width(font, skipLabel)) + 14;
            spriteBatch.DrawString(font, DrawHelpers.Fit(font, progress, Math.Max(40, width - skipWidth - 8)), new Vector2(x, cursorY), InkMeta);
            if (!diary.Thinking)
            {
                var skipRect = new Rectangle(x + width - skipWidth, cursorY - 2, skipWidth, 20);
                spriteBatch.Draw(pixel, skipRect, InputFill);
                DrawHelpers.Border(spriteBatch, pixel, skipRect, 1, BookSpread.PageEdgeLine);
                spriteBatch.DrawString(font, skipLabel, new Vector2(skipRect.Left + 7, skipRect.Top + 1), InkMeta);
                diary.SkipButtonHit = new DiaryBox(skipRect.X, skipRect.Y, skipRect.Width, skipRect.Height);
            }

            cursorY += BookGeometry.LineHeight;
            for (var i = 0; i < qLines.Count; i++)
            {
                spriteBatch.DrawString(font, qLines[i], new Vector2(x, cursorY), accent);
                if (i == 0 && hasRecording && current.RecordingId is { } rec)
                {
                    DrawSpeakerButton(spriteBatch, pixel, x + width - BookSpeakers.ButtonSize, cursorY + 2, rec, diary, accent);
                }

                cursorY += BookGeometry.LineHeight;
            }

            foreach (var row in glossLines)
            {
                spriteBatch.DrawString(font, row, new Vector2(x, cursorY), InkMeta);
                cursorY += BookGeometry.LineHeight;
            }

            cursorY += 6;
            var box = new Rectangle(x, cursorY, width, inputHeight);
            diary.InputBoxHit = new DiaryBox(box.X, box.Y, box.Width, box.Height);
            spriteBatch.Draw(pixel, box, InputFill);
            DrawHelpers.Border(spriteBatch, pixel, box, diary.IsTyping || diary.Listening ? 2 : 1, diary.IsTyping || diary.Listening ? accent : BookSpread.PageEdgeLine);
            var entry = diary.Entry;
            var textY = box.Top + ((box.Height - 18) / 2);
            if (diary.Thinking)
            {
                spriteBatch.DrawString(font, DrawHelpers.Fit(font, ui.Ui("diaryThinking"), width - 16), new Vector2(box.Left + 8, textY), accent);
            }
            else if (diary.Listening)
            {
                spriteBatch.DrawString(font, DrawHelpers.Fit(font, ui.Ui("diaryListening"), width - 16), new Vector2(box.Left + 8, textY), accent);
            }
            else if (entry.Text.Length > 0 || diary.IsTyping)
            {
                var (visibleText, caretOffset) = TextWrap.Window(entry.Text, entry.Caret, width - 16, text => DrawHelpers.Width(font, text));
                spriteBatch.DrawString(font, visibleText, new Vector2(box.Left + 8, textY), Ink);
                if (diary.IsTyping && (view.Tick / 30) % 2 == 0)
                {
                    var caretX = DrawHelpers.Width(font, visibleText[..caretOffset]);
                    spriteBatch.Draw(pixel, new Rectangle((int)(box.Left + 8 + caretX), box.Top + 5, 2, box.Height - 10), accent);
                }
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

            if (chipLayout.Count > 0)
            {
                cursorY += 6;
                spriteBatch.DrawString(font, DrawHelpers.Fit(font, ui.Ui("diarySuggestions"), width), new Vector2(x, cursorY), InkMeta);
                cursorY += BookGeometry.LineHeight;
                foreach (var chip in chipLayout)
                {
                    var chipRect = new Rectangle(x + chip.X, cursorY + chip.Y, chip.Width, chip.Height);
                    spriteBatch.Draw(pixel, chipRect, SelectedFill);
                    DrawHelpers.Border(spriteBatch, pixel, chipRect, 1, accent);
                    spriteBatch.DrawString(font, chip.Label, new Vector2(chipRect.Left + 8, chipRect.Top + 3), accent);
                    diary.SuggestionHits.Add(new DiarySuggestionHit(new DiaryBox(chipRect.X, chipRect.Y, chipRect.Width, chipRect.Height), chip.Text));
                }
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
            DrawStyledRows(spriteBatch, pixel, font, history, diary.RightOffset, visible, x, geometry.ContentTop, width, diary, accent);
        }
    }

    private static void DrawEntriesLeft(SpriteBatch spriteBatch, Texture2D pixel, SpriteFontBase font, BookGeometry geometry, FrameView view, Color accent)
    {
        var session = view.Session;
        var ui = session.Locale;
        var left = geometry.ContentLeft;
        var width = geometry.ContentRight - left;
        var days = session.DiaryJournal.Days;

        if (days.Count == 0)
        {
            var yEmpty = geometry.ContentTop;
            foreach (var row in BookLayer.Wrap(font, ui.Ui("diaryNoEntries"), width))
            {
                spriteBatch.DrawString(font, row, new Vector2(left, yEmpty), InkMeta);
                yEmpty += BookGeometry.LineHeight;
            }

            return;
        }

        view.Diary.SelectDay(view.Diary.SelectedDayIndex, days.Count);
        var visible = geometry.LinesVisible;
        var y = geometry.ContentTop;
        for (var i = 0; i < days.Count && i < visible; i++)
        {
            var day = days[i];
            var count = session.DiaryJournal.ForDay(day).Count;
            var label = ui.Ui("diaryDayLabel", ("day", day.ToString(CultureInfo.InvariantCulture)), ("count", count.ToString(CultureInfo.InvariantCulture)));
            var rowRect = new Rectangle(left - 4, y - 2, width + 8, BookGeometry.LineHeight);
            if (i == view.Diary.SelectedDayIndex)
            {
                spriteBatch.Draw(pixel, rowRect, SelectedFill);
            }

            spriteBatch.DrawString(font, DrawHelpers.Fit(font, label, width), new Vector2(left, y), i == view.Diary.SelectedDayIndex ? accent : Ink);
            view.Diary.DayHits.Add(new DiaryIndexHit(new DiaryBox(rowRect.X, rowRect.Y, rowRect.Width, rowRect.Height), i));
            y += BookGeometry.LineHeight;
        }
    }

    private static void DrawEntriesRight(SpriteBatch spriteBatch, Texture2D pixel, SpriteFontBase font, BookGeometry geometry, FrameView view, Color accent)
    {
        var session = view.Session;
        var ui = session.Locale;
        var days = session.DiaryJournal.Days;
        if (days.Count == 0)
        {
            return;
        }

        var selectedDay = days[Math.Clamp(view.Diary.SelectedDayIndex, 0, days.Count - 1)];
        var x = geometry.DetailLeft;
        var width = geometry.DetailRight - x;
        var bottomLimit = geometry.Paper.Bottom - 16;
        var rows = BuildEntryRows(session.DiaryJournal.ForDay(selectedDay), font, ui, width, view.Recordings, accent);
        var visible = Math.Max(1, (bottomLimit - geometry.ContentTop) / BookGeometry.LineHeight);
        view.Diary.ClampRightTo(rows.Count, visible);
        DrawStyledRows(spriteBatch, pixel, font, rows, view.Diary.RightOffset, visible, x, geometry.ContentTop, width, view.Diary, accent);
    }

    private static List<StyledRow> BuildEntryRows(IReadOnlyList<DiaryPageEntry> entries, SpriteFontBase font, LocaleText ui, int width, BookRecordings recordings, Color accent)
    {
        var textWidth = Math.Max(80, width - BookSpeakers.ButtonSize - BookSpeakers.Gap);
        var rows = new List<StyledRow>();
        foreach (var entry in entries)
        {
            var qSpeak = entry.QuestionLineId is { Length: > 0 } qId && recordings.Has(qId) ? qId : null;
            var qWrapped = BookLayer.Wrap(font, entry.Question, qSpeak is not null ? textWidth : width);
            for (var i = 0; i < qWrapped.Count; i++)
            {
                rows.Add(new StyledRow(qWrapped[i], accent, i == 0 ? qSpeak : null));
            }

            foreach (var line in BookLayer.Wrap(font, "> " + entry.Answer, width))
            {
                rows.Add(new StyledRow(line, Ink));
            }

            if (entry.Correction is { Length: > 0 } correction)
            {
                foreach (var line in BookLayer.Wrap(font, ui.Ui("diaryCorrection", ("recast", correction)), width))
                {
                    rows.Add(new StyledRow(line, CorrectionInk));
                }
            }

            var rSpeak = entry.ReplyLineId is { Length: > 0 } rId && recordings.Has(rId) ? rId : null;
            var rWrapped = BookLayer.Wrap(font, entry.Reply, rSpeak is not null ? textWidth : width);
            for (var i = 0; i < rWrapped.Count; i++)
            {
                rows.Add(new StyledRow(rWrapped[i], accent, i == 0 ? rSpeak : null));
            }

            rows.Add(new StyledRow(string.Empty, Ink));
        }

        return rows;
    }

    private static void DrawStyledRows(SpriteBatch spriteBatch, Texture2D pixel, SpriteFontBase font, IReadOnlyList<StyledRow> rows, int start, int visible, int x, int top, int width, DiaryModel diary, Color accent)
    {
        var y = top;
        for (var i = start; i < rows.Count && i < start + visible; i++)
        {
            if (rows[i].Text.Length > 0)
            {
                spriteBatch.DrawString(font, rows[i].Text, new Vector2(x, y), rows[i].Colour);
            }

            if (rows[i].SpeakLineId is { } lineId)
            {
                DrawSpeakerButton(spriteBatch, pixel, x + width - BookSpeakers.ButtonSize, y + 2, lineId, diary, accent);
            }

            y += BookGeometry.LineHeight;
        }
    }

    private static void DrawSpeakerButton(SpriteBatch spriteBatch, Texture2D pixel, int x, int y, string lineId, DiaryModel diary, Color accent)
    {
        var box = new Rectangle(x, y, BookSpeakers.ButtonSize, BookSpeakers.ButtonSize);
        spriteBatch.Draw(pixel, box, SpeakerFill);
        DrawHelpers.Border(spriteBatch, pixel, box, 1, accent);
        spriteBatch.Draw(pixel, new Rectangle(x + 3, y + 6, 3, 4), accent);
        spriteBatch.Draw(pixel, new Rectangle(x + 6, y + 4, 2, 8), accent);
        spriteBatch.Draw(pixel, new Rectangle(x + 8, y + 2, 2, 12), accent);
        spriteBatch.Draw(pixel, new Rectangle(x + 11, y + 5, 1, 6), accent);
        spriteBatch.Draw(pixel, new Rectangle(x + 13, y + 3, 1, 10), accent);
        diary.SpeakerHits.Add(new DiarySpeakerHit(new DiaryBox(box.X, box.Y, box.Width, box.Height), lineId));
    }

    private static List<SuggestionChip> LayoutSuggestionChips(IReadOnlyList<string> suggestions, SpriteFontBase font, int maxWidth)
    {
        const int ChipHeight = 24;
        const int ChipPad = 16;
        const int GapX = 6;
        const int GapY = 6;

        var chips = new List<SuggestionChip>(suggestions.Count);
        var cx = 0;
        var cy = 0;
        foreach (var text in suggestions)
        {
            var label = DrawHelpers.Fit(font, text, Math.Max(40, maxWidth - ChipPad));
            var chipWidth = Math.Min(maxWidth, (int)Math.Ceiling(DrawHelpers.Width(font, label)) + ChipPad);
            if (cx > 0 && cx + chipWidth > maxWidth)
            {
                cx = 0;
                cy += ChipHeight + GapY;
            }

            chips.Add(new SuggestionChip(cx, cy, chipWidth, ChipHeight, label, text));
            cx += chipWidth + GapX;
        }

        return chips;
    }
}
