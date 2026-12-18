using FontStashSharp;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Vocaterra.Game.Core.Dialogue;
using Vocaterra.Game.Core.Language.Phrases;
using Vocaterra.Game.Graphics;
using Vocaterra.Game.UI.Common;

namespace Vocaterra.Game.UI.Dialogue;

public sealed partial class DialoguePanel
{
    /// <summary>Fit complete suggestions in two lines after Help. Omit any model the NPC has just supplied.</summary>
    public static IReadOnlyList<string> PhraseHints(string tag, IReadOnlyList<SupportCard> cards,
        IReadOnlyList<PanelRow> exchange, int width, Func<string, float> measure)
    {
        ArgumentNullException.ThrowIfNull(cards);
        ArgumentNullException.ThrowIfNull(exchange);
        ArgumentNullException.ThrowIfNull(measure);
        var spoken = exchange.Where(r => r.Line.Speaker == DialogueSpeaker.Guide)
            .Select(r => " " + PhraseSheet.Plain(r.Line.Text) + " ").ToList();
        var prefix = exchange.Any(r => r.Line.Speaker == DialogueSpeaker.Guide && r.Line.Text.StartsWith(tag, StringComparison.OrdinalIgnoreCase))
            ? string.Empty : tag + "  ";
        var rows = new List<string>();
        foreach (var card in cards)
        {
            if (card.ListenOnly || string.IsNullOrWhiteSpace(card.Phrase) ||
                spoken.Any(s => s.Contains(" " + PhraseSheet.Plain(card.Phrase) + " ", StringComparison.Ordinal)))
            {
                continue;
            }

            var phrase = "«" + card.Phrase + "»";
            var line = rows.Count == 0 ? prefix + phrase : rows[^1] + "  ·  " + phrase;
            if (rows.Count > 0 && measure(line) <= width)
            {
                rows[^1] = line;
            }
            else if (rows.Count < 2 && measure(rows.Count == 0 ? line : phrase) <= width)
            {
                rows.Add(rows.Count == 0 ? line : phrase);
            }
        }

        return rows;
    }

    // Conversation choices occur both in the support instruction and in the NPC's
    // spoken examples. Never emphasise a player's transcript or a quoted mistake.
    private static bool HasReplies(DialogueLine line) =>
        line.Speaker == DialogueSpeaker.English || (line.Speaker == DialogueSpeaker.Guide && line.Text.Contains('«'));

    private static PhraseRow? LessonReply(FrameView view) =>
        view.LessonStep is { WaitsOnTurn: true } && view.Session.Lessons.Focus is { } focus
            ? view.Session.Phrases.Find(focus.PhraseId) : null;

    /// <summary>Conversation prompts quote their choices. For a lesson only the target and its variants are replies.</summary>
    public static IEnumerable<Range> ReplyRanges(string text, IEnumerable<string>? accepted = null)
    {
        ArgumentNullException.ThrowIfNull(text);
        for (var i = 0; i < text.Length; i++)
        {
            var close = text[i] switch { '“' => '”', '«' => '»', '"' => '"', _ => '\0' };
            var end = close == '\0' ? -1 : text.IndexOf(close, i + 1);
            if (end < 0)
            {
                continue;
            }

            var words = text[(i + 1)..end].TrimEnd('.');
            if (words.Length > 0 && (accepted is null || accepted.Any(answer =>
                string.Equals(answer.TrimEnd('.'), words, StringComparison.OrdinalIgnoreCase))))
            {
                yield return i..(end + 1);
            }

            i = end;
        }
    }

    /// <summary>
    /// Locate replies before splitting the emphasis across lines. A recall exercise can supply only a
    /// meaning, so emphasise that cue without inserting the answer. Help can then show the Spanish.
    /// </summary>
    public static IReadOnlyList<Range>[] ReplyRows(IReadOnlyList<string> lines, PhraseRow? target = null)
    {
        ArgumentNullException.ThrowIfNull(lines);
        var text = string.Join(" ", lines);
        var replies = ReplyRanges(text, target?.Texts).ToList();
        if (target is not null && replies.Count == 0)
        {
            // Prefer the entire reply over a short variant such as "no". Match whole words
            // so a short answer never colours part of an unrelated word.
            foreach (var phrase in new[] { target.Spanish, target.English })
            {
                var words = phrase.TrimEnd('.');
                var start = text.LastIndexOf(words, StringComparison.OrdinalIgnoreCase);
                var end = start + words.Length;
                if (words.Length > 0 && start >= 0 && (start == 0 || !char.IsLetterOrDigit(text[start - 1]))
                    && (end == text.Length || !char.IsLetterOrDigit(text[end])))
                {
                    replies.Add(start..end);
                    break;
                }
            }
        }

        var result = new IReadOnlyList<Range>[lines.Count];
        var offset = 0;
        for (var i = 0; i < lines.Count; i++)
        {
            var length = lines[i].Length;
            var spans = new List<Range>();
            foreach (var reply in replies)
            {
                var from = Math.Max(0, reply.Start.Value - offset);
                var to = Math.Min(length, reply.End.Value - offset);
                if (from < to)
                {
                    spans.Add(from..to);
                }
            }

            result[i] = spans;
            offset += length + 1;
        }

        return result;
    }

    private static void HighlightAnswers(SpriteBatch batch, SpriteFontBase font, string text, float x, int y, IReadOnlyList<Range> replies)
    {
        foreach (var range in replies)
        {
            var position = new Vector2(x + DrawHelpers.Width(font, text[..range.Start]), y);
            var reply = text[range];
            DrawHelpers.Text(batch, font, reply, position, Gold);
            batch.DrawString(font, reply, position + new Vector2(0.75f, 0), Gold);
        }
    }
}
