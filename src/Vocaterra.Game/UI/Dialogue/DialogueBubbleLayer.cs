using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Vocaterra.Game.Core.Dialogue;
using Vocaterra.Game.Graphics;
using Vocaterra.Game.UI.Common;
using Vocaterra.Game.UI.Hud;

namespace Vocaterra.Game.UI.Dialogue;

/// <summary>Spanish speech over the current speaker, when there is space above their head.</summary>
internal static class DialogueBubbleLayer
{
    private static readonly Color Back = new(16, 16, 24, 236);
    private static readonly Color Edge = new(112, 114, 136);
    private static readonly Color LineColour = new(246, 242, 232);

    internal static void Draw(SpriteBatch spriteBatch, FrameView view, int dialogueTop, PixelBox? progress = null)
    {
        var dialogue = view.Dialogue;
        if (dialogue.Expanded || dialogue.IsThinking ||
            dialogue.PanelRows().LastOrDefault(row => row.Line.Speaker == DialogueSpeaker.Guide)?.Line.Text is not { Length: > 0 } line ||
            view.Figures.FirstOrDefault(f => f.Name == dialogue.Npc) is not { } speaker)
        {
            return;
        }

        var feet = speaker.FeetPosition;
        var head = view.Camera3D.Screen.Project(feet.X, feet.Y + 2.1, feet.Z);
        if (!head.InFront || head.Y > dialogueTop)
        {
            return;
        }

        var font = view.Fonts.Get(FontProvider.NativeSize);
        float Measure(string text) => DrawHelpers.Width(font, text);
        var rows = DialogueBubble.Rows(line, DialogueBubble.MaxWidth - (2 * DialogueBubble.Padding), Measure);
        if (rows.Count == 0)
        {
            return;
        }

        var lineHeight = DialogueLayout.LineHeight;
        var width = (int)Math.Ceiling(Math.Max(rows.Max(Measure), Measure(dialogue.NpcName))) + (2 * DialogueBubble.Padding);
        var height = (2 * DialogueBubble.Padding) + ((rows.Count + 1) * lineHeight);
        var inset = view.Playtest ? ConversationLayout.BubbleTop : DialogueBubble.Margin;
        if (view.Toasts.Current(view.Tick) is { } toast)
        {
            var (bounds, _) = HudLayout.Toast(view.ViewportWidth, toast.Text, Measure);
            inset = Math.Max(inset, bounds.Bottom + ConversationLayout.Gap);
        }

        if (progress is { } strip && head.X + (width / 2) >= strip.X)
        {
            inset = Math.Max(inset, strip.Bottom + ConversationLayout.Gap);
        }

        // If there is no room, the subtitle still carries the line. Never push a bubble over the face.
        if (DialogueBubble.PlaceBetween(view.ViewportWidth, view.ViewportHeight, head.X, head.Y,
            width, height, inset, (int)head.Y) is not { } layout)
        {
            return;
        }

        var box = new Rectangle(layout.Box.X, layout.Box.Y, layout.Box.Width, layout.Box.Height);
        DrawHelpers.RoundedPanel(spriteBatch, view.Pixel, box, 7, Back, Edge, 2);

        // The pointer: a small triangle under the box, made of shrinking rows, leaning from the box towards the head.
        for (var i = 0; i < DialogueBubble.TailHeight; i++)
        {
            var half = Math.Max(0, 6 - ((i * 6) / DialogueBubble.TailHeight));
            var x = layout.TailBaseX + ((layout.TailX - layout.TailBaseX) * i / DialogueBubble.TailHeight);
            spriteBatch.Draw(view.Pixel, new Rectangle(x - half, box.Bottom - 1 + i, (2 * half) + 1, 1), Back);
        }

        DrawHelpers.Text(spriteBatch, font, dialogue.NpcName, new Vector2(box.X + DialogueBubble.Padding, box.Y + DialogueBubble.Padding), DialoguePanel.NameColor);
        for (var i = 0; i < rows.Count; i++)
        {
            DrawHelpers.Text(spriteBatch, font, rows[i], new Vector2(box.X + DialogueBubble.Padding, box.Y + DialogueBubble.Padding + ((i + 1) * lineHeight)), LineColour);
        }
    }
}
