using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Vocaterra.Game.Core.Content;
using Vocaterra.Game.Core.Dialogue;
using Vocaterra.Game.Core.Input;
using Vocaterra.Game.Core.Language.Lessons;
using Vocaterra.Game.Core.Language.Phrases;
using Vocaterra.Game.Core.Language.Speech;
using Vocaterra.Game.Core.Npc;
using Vocaterra.Game.Core.Simulation;
using Vocaterra.Game.Graphics;
using Vocaterra.Game.UI.Common;

namespace Vocaterra.Game.UI.Dialogue;

public sealed partial class DialoguePanel
{
    private static readonly Color Gold = new(255, 206, 86);
    private static readonly Color Translation = new(208, 209, 222);
    private GuideTurn? _response;
    private long _responseUntil;
    private int _previousTop;
    private int _fadeFrom;
    private long _scrollTick;
    private int _historyPosition = -1;

    private static int ControlSize(int width) => width >= 1100 ? 23 : DialogueLayout.BodySize;

    private static readonly Color IncorrectColor = new(255, 102, 102);
    private const int MarkSpace = 25;

    private readonly record struct Subtitle(string Text, int Size, Color Tint, int Gap, ReplyMark Mark = ReplyMark.None,
        IReadOnlyList<Range>? Replies = null, bool LeadingMark = false)
    {
        public int Height => Size + (Size / 5) + Gap;
    }

    // Anchor the reading area to the actual controls. They can occupy several rows
    // with repair choices, lesson buttons, typing or a large interface scale.
    private void DrawCinematic(SpriteBatch batch, FrameView view, DialogueLayout layout)
    {
        var dialogue = view.Dialogue;
        if (!ReferenceEquals(dialogue.LastTurn, _response))
        {
            _response = dialogue.LastTurn;
            _responseUntil = view.Tick + (5 * VoxelSimulation.TicksPerSecond);
        }

        var bottom = layout.Panel.Y;
        var width = Math.Min(1334, view.ViewportWidth - 40);
        var size = Math.Clamp(Math.Min(view.ViewportWidth / 29, view.ViewportHeight / 17), 23, 41);
        bottom -= size / 2;
        var exchange = VisibleExchange(dialogue, view.LessonStep, view.LessonOffer);
        var history = dialogue.Expanded;
        if (CompactExercise(view))
        {
            size = Math.Min(size, DialogueLayout.DisplaySize);
        }
        else if (history)
        {
            // Keep transcript type stable even when the last visible entry changes.
            size = Math.Max(DialogueLayout.BodySize, size * 4 / 5);
        }

        var end = history ? Math.Max(0, exchange.Count - dialogue.ScrollBack) : exchange.Count;
        var first = history ? Math.Max(0, end - DialogueLayout.HistoryRows(view.ViewportHeight)) : 0;
        var recent = view.Tick < _responseUntil;
        var rows = SubtitleRows(view, layout, size, width, recent, exchange, first, end);
        while (rows.Sum(r => r.Height) > bottom * 0.52)
        {
            // Scroll by complete transcript entries. Keep the current type sizes when
            // possible by dropping older entries before shrinking a single long one.
            if (history && first + 1 < end)
            {
                first++;
            }
            else if (size > DialogueLayout.BodySize)
            {
                size = Math.Max(DialogueLayout.BodySize, size - 2);
            }
            else
            {
                break;
            }

            rows = SubtitleRows(view, layout, size, width, recent, exchange, first, end);
        }

        var top = bottom - rows.Sum(r => r.Height);
        var status = ToRectangle(layout.Panel);
        status.Y = top;
        var position = history ? dialogue.ScrollBack : -1;
        if (position != _historyPosition)
        {
            _historyPosition = position;
            _scrollTick = view.Tick;
            _fadeFrom = _previousTop;
        }

        // Ease the fade boundary as the transcript changes height. The text and
        // control targets stay sharp and anchored above the same microphone row.
        var t = Math.Clamp((view.Tick - _scrollTick) / 9f, 0, 1);
        _previousTop = _fadeFrom > 0 ? (int)MathHelper.SmoothStep(_fadeFrom, top, t) : top;
        DialogueBubbleLayer.Draw(batch, view, top, ProgressBox(view));
        DrawBackground(batch, view, _previousTop, layout.Compact);
        if (history && end - first < exchange.Count)
        {
            var track = bottom - top;
            var (offset, length) = HistoryThumb(track, first, end - first, exchange.Count);
            var x = (view.ViewportWidth + width) / 2 + 4;
            batch.Draw(view.Pixel, new Rectangle(x, top, ScrollbarWidth, track), ScrollTrack);
            batch.Draw(view.Pixel, new Rectangle(x, top + offset, ScrollbarWidth, length), NoteColor);
        }

        foreach (var row in rows)
        {
            var font = view.Fonts.Get(row.Size);
            var textWidth = DrawHelpers.Width(font, row.Text);
            var x = (view.ViewportWidth - textWidth - (row.Mark == ReplyMark.None ? 0 : MarkSpace)) / 2;
            var y = top + row.Gap;
            if (row.Mark != ReplyMark.None)
            {
                // On a voice comparison the mark belongs to "Heard", never to the expected answer.
                var markX = row.LeadingMark ? x + 8 : x + textWidth + 16;
                DrawMark(batch, view, row.Mark, new Vector2(markX, y + row.Size / 2f));
                if (row.LeadingMark)
                {
                    x += MarkSpace;
                }
            }

            DrawHelpers.Text(batch, font, row.Text, new Vector2(x, y), row.Tint);
            if (row.Replies is { Count: > 0 } replies)
            {
                HighlightAnswers(batch, font, row.Text, x, y, replies);
            }

            top += row.Height;
        }

        var native = view.Fonts.Get(DialogueLayout.BodySize);
        DrawLessonHeading(batch, view, native);
        DrawStatus(batch, view, native, dialogue, status);
    }

    /// <summary>Position and length of the scroll thumb for a partially visible transcript.</summary>
    public static (int Offset, int Length) HistoryThumb(int track, int first, int visible, int total)
    {
        if (visible >= total)
        {
            return (0, track);
        }

        var length = Math.Min(track, Math.Max(12, track * visible / total));
        return ((track - length) * first / (total - visible), length);
    }

    /// <summary>Show a clean match once. Keep both phrases when the words differ or recognition is uncertain.</summary>
    public static string VoiceFeedback(HeardLine heard, ReplyMark mark, LocaleText locale, PhraseRow? retryTarget = null)
    {
        ArgumentNullException.ThrowIfNull(heard);
        ArgumentNullException.ThrowIfNull(locale);
        // With no reliable words, the closest phrase at a shared prompt can belong to a different exercise.
        if (retryTarget is not null)
        {
            heard = heard with { Expected = retryTarget.CardPhrase, ExpectedId = retryTarget.Id };
        }

        return mark == ReplyMark.Correct && heard.Expected is { } expected && PhraseSheet.Plain(heard.Heard) == PhraseSheet.Plain(expected)
            ? locale.Ui("dialogueYou") + expected
            : heard.Text(locale);
    }

    // Draw the shapes directly so every game font has the same distinct symbols.
    private static void DrawMark(SpriteBatch batch, FrameView view, ReplyMark mark, Vector2 centre)
    {
        void Stroke(int x, int y, float angle, float length, Color colour) =>
            DrawHelpers.Bar(batch, view.Pixel, centre + new Vector2(x, y), angle, length, 3, colour);

        switch (mark)
        {
            case ReplyMark.Correct:
                Stroke(-7, 0, MathHelper.PiOver4, 7, ListeningColor);
                Stroke(-3, 5, -MathHelper.PiOver4, 15, ListeningColor);
                break;
            case ReplyMark.Partial:
                Stroke(0, -7, MathHelper.PiOver2, 9, Gold);
                Stroke(0, 4, MathHelper.PiOver2, 3, Gold);
                break;
            case ReplyMark.Incorrect:
                Stroke(-6, -6, MathHelper.PiOver4, 17, IncorrectColor);
                Stroke(-6, 6, -MathHelper.PiOver4, 17, IncorrectColor);
                break;
        }
    }

    // Listening exercises keep the spoken example and its translation together
    // above the recognition feedback and question.
    private static bool CompactExercise(FrameView view) =>
        !view.Dialogue.Expanded && view.LessonStep?.Type is LessonStepType.Model or LessonStepType.Listen;

    private static List<Subtitle> SubtitleRows(FrameView view, DialogueLayout layout, int size, int width, bool recent,
        IReadOnlyList<PanelRow> exchange, int first, int end)
    {
        var rows = new List<Subtitle>();
        var dialogue = view.Dialogue;
        var locale = view.Session.Locale;
        var history = dialogue.Expanded;
        var latest = exchange.Take(end).LastOrDefault(r => r.Line.Speaker == DialogueSpeaker.Guide);
        var target = LessonReply(view);
        var compact = CompactExercise(view);
        var small = compact ? 21 : Math.Max(DialogueLayout.BodySize, (size * 3) / 4);
        var prompt = compact ? DialogueLayout.BodySize : Math.Max(DialogueLayout.BodySize, (size * 4) / 5);
        var gap = compact ? 4 : size / 4;
        void Add(string text, int pixels, Color tint, int space, bool speech = false, bool choices = false, PhraseRow? target = null, ReplyMark leadingMark = ReplyMark.None)
        {
            var font = view.Fonts.Get(pixels);
            var available = leadingMark == ReplyMark.None ? width : width - MarkSpace;
            var lines = WrapSubtitle(text, speech ? Math.Min(1058, available) : available, s => DrawHelpers.Width(font, s));
            var replies = choices || target is not null ? ReplyRows(lines, target) : null;
            for (var i = 0; i < lines.Count; i++)
            {
                rows.Add(new Subtitle(lines[i], pixels, replies?[i].Count > 0 ? Color.White : tint, space,
                    i == 0 ? leadingMark : ReplyMark.None, replies?[i], LeadingMark: leadingMark != ReplyMark.None));
                space = 0;
            }
        }

        void AddResponse()
        {
            var pixels = compact ? DialogueLayout.BodySize : Math.Max(DialogueLayout.BodySize, size * 2 / 3);
            if (dialogue.Heard is { } heard && (heard.Unrecognized || heard.Expected is not null || dialogue.LastTurn is { Uncertain: true }))
            {
                var mark = !heard.Unrecognized && dialogue.LastTurn is { } spoken ? MarkFor(spoken) : ReplyMark.None;
                var retryTarget = view.LessonStep?.AnswerHint == true && dialogue.LastTurn is { Uncertain: true } ? target : null;
                Add(VoiceFeedback(heard, mark, locale, retryTarget), pixels, HeardColor, 0, leadingMark: mark);
            }
            else if (exchange.FirstOrDefault()?.Line is { Speaker: DialogueSpeaker.Player or DialogueSpeaker.PlayerSpoken } player
                && dialogue.LastTurn is { } turn && turn.Npc == dialogue.Npc && turn.Line == player.Text && recent)
            {
                var response = DrawHelpers.Fit(view.Fonts.Get(pixels), locale.Ui("dialogueYou") + player.Text, width - MarkSpace);
                rows.Add(new Subtitle(response, pixels, new Color(133, 220, 255), 0, MarkFor(turn)));
            }
        }

        if (history)
        {
            var heading = dialogue.IsTyping
                ? locale.Ui("dialogueHistoryTyping")
                : locale.Ui("dialogueHistory", ("shortcut", locale.KeyName(ControlTable.Key("history", 0))));
            Add(heading, small, HeardColor, 0);
        }
        else
        {
            if (!compact)
            {
                AddResponse();
            }

            Add(dialogue.NpcName, compact ? size : Math.Max(DialogueLayout.BodySize, size * 85 / 100), Gold, rows.Count > 0 ? gap : 0);
        }

        for (var i = first; i < end; i++)
        {
            var (index, line) = exchange[i];
            var start = rows.Count;
            switch (line.Speaker)
            {
                case DialogueSpeaker.Guide:
                    var repeat = index == dialogue.HighlightedLine && view.Tick < dialogue.HighlightUntilTick;
                    Add(line.Text, size, repeat ? Gold : Color.White, gap / 2, speech: index == latest?.Index, choices: HasReplies(line));
                    if (view.TranslationFor(line.Text) is { } support)
                    {
                        Add(support, small, compact ? EnglishColor : Translation, gap / 2);
                    }

                    break;
                case DialogueSpeaker.Player:
                case DialogueSpeaker.PlayerSpoken:
                    if (history)
                    {
                        Add(locale.Ui("dialogueYou") + line.Text, Math.Max(DialogueLayout.BodySize, size * 2 / 3), PlayerColor, gap);
                    }

                    break;
                case DialogueSpeaker.English:
                    Add(line.Text, prompt, Color.White, gap * 2, choices: HasReplies(line));
                    break;
                case DialogueSpeaker.World:
                    Add(line.Text, small, WorldColor, gap);
                    break;
                default:
                    Add(line.Text, small, line.Speaker == DialogueSpeaker.Note ? NoteColor : CorrectionColor, gap);
                    break;
            }

            if (history && i < end - 1)
            {
                var strength = Math.Max(0.68f, 1f - ((end - 1 - i) * 0.09f));
                for (var j = start; j < rows.Count; j++)
                {
                    rows[j] = rows[j] with { Tint = rows[j].Tint * strength, Replies = null };
                }
            }
        }

        if (history)
        {
            return rows;
        }

        if (compact)
        {
            AddResponse();
        }

        if (layout.LessonInstructionRows.Count > 0)
        {
            Add(string.Join(" ", layout.LessonInstructionRows), prompt, Color.White, gap, target: target);
        }

        if (layout.LessonHintRows.Count > 0)
        {
            Add(string.Join(" ", layout.LessonHintRows), prompt, Gold, gap, choices: view.LessonStep is null, target: target);
        }

        return rows;
    }

    /// <summary>Prefer a sentence break when it fits in the same number of rows.</summary>
    public static IReadOnlyList<string> WrapSubtitle(string text, int width, Func<string, float> measure)
    {
        var lines = TextWrap.Wrap(text, width, measure);
        if (lines.Count == 2)
        {
            for (var i = 1; i < text.Length - 1; i++)
            {
                if (text[i] == ' ' && text[i - 1] is '.' or '!' or '?' && measure(text[..i]) <= width && measure(text[(i + 1)..]) <= width)
                {
                    return [text[..i], text[(i + 1)..]];
                }
            }
        }

        return lines;
    }
}
