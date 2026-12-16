using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Vocaterra.Game.Core.Content;
using Vocaterra.Game.Core.Language.Words;
using Vocaterra.Game.Graphics;
using Vocaterra.Game.UI.Common;

namespace Vocaterra.Game.UI.Dialogue;

/// <summary>Draw the stall's key words above the panel. Phrase support is inside the panel.</summary>
public sealed class SupportLayer : IFrameLayer
{
    /// <summary>The label for a suggestion whose model can only be heard.</summary>
    /// <param name="words">The game's target-language words.</param>
    public static string ChipText(GameWords words) => words.Support.ListenChip;

    /// <summary>The note on a card at the second rung of the ladder: the English is one key away (S16, D-game-13).</summary>
    /// <param name="ui">The support language (<c>ui.supportOnHelp</c>, C04).</param>
    public static string EnglishOnHelp(LocaleText ui) => (ui ?? throw new ArgumentNullException(nameof(ui))).Ui("supportOnHelp");

    private const int PhraseSize = 32;
    private static readonly Color Gold = new(255, 214, 64);
    private static readonly Color Ink = new(250, 246, 232);
    private static readonly Color Dim = UiPalette.Muted.ToColor();
    private static readonly Color Empty = new(90, 90, 110);
    private static readonly Color Back = new(12, 16, 30, 226);

    /// <inheritdoc />
    public void Draw(SpriteBatch spriteBatch, FrameView view)
    {
        if (!view.Dialogue.IsOpen)
        {
            return;
        }

        var session = view.Session;
        var frame = ConversationFrame.For(view);
        var small = view.Fonts.Get(FontProvider.NativeSize);
        var large = view.Fonts.Get(PhraseSize);
        // ON03: "Puedes decir" support cards live inside the collapsible drawer of DialoguePanel (no competing floating cards).
        var words = session.KeyWordCards;
        for (var i = 0; i < words.Count && i < frame.KeyWords.Count; i++)
        {
            var placement = frame.KeyWords[i];
            if (placement.State == CardPresence.Full)
            {
                DrawKeyWord(spriteBatch, view, small, large, words[i], Rect(placement.Box), frame.KeyWordsAlone);
            }
            else if (placement.State == CardPresence.Collapsed)
            {
                DrawLine(spriteBatch, view, small, words[i].Phrase, Rect(placement.Box), Gold);
            }
        }
    }

    /// <summary>A card collapsed to one line (S22): the phrase on a slim strip, in the card's colour.</summary>
    private static void DrawLine(SpriteBatch spriteBatch, FrameView view, FontStashSharp.SpriteFontBase small, string phrase, Rectangle box, Color border)
    {
        spriteBatch.Draw(view.Pixel, box, Back);
        DrawHelpers.Border(spriteBatch, view.Pixel, box, 1, border);
        var text = phrase;
        var room = box.Width - 16;
        while (text.Length > 1 && DrawHelpers.Width(small, text) > room)
        {
            text = text[..^2] + "…";
        }

        DrawHelpers.Text(spriteBatch, small, text, new Vector2(box.X + 8, box.Y + 4), Ink);
    }

    private static Rectangle Rect(PixelBox box) => new(box.X, box.Y, box.Width, box.Height);

    private static void DrawKeyWord(SpriteBatch spriteBatch, FrameView view, FontStashSharp.SpriteFontBase small, FontStashSharp.SpriteFontBase large, WordCard card, Rectangle box, bool alone)
    {
        spriteBatch.Draw(view.Pixel, box, Back);
        DrawHelpers.Border(spriteBatch, view.Pixel, box, 2, Gold);
        if (alone)
        {
            // Before the question the heading is the card's own first line (S22: it used to be a separate strip over the row).
            DrawHelpers.Text(spriteBatch, small, view.Session.Data.Words.Support.KeyWordsHeading, new Vector2(box.X + 14, box.Y + 6), Gold);
        }

        DrawHelpers.Text(spriteBatch, large, DrawHelpers.Fit(large, card.Phrase, box.Width - 28), new Vector2(box.X + 14, box.Y + (alone ? 24 : 6)), Ink);
        var slot = alone ? new Rectangle(box.X + 14, box.Y + 68, 52, 18) : new Rectangle(box.X + 14, box.Y + 42, 48, 16);
        spriteBatch.Draw(view.Pixel, slot, new Color(30, 30, 44));
        DrawHelpers.Border(spriteBatch, view.Pixel, slot, 1, Empty);
        DrawHelpers.Text(spriteBatch, small, "audio", new Vector2(slot.X + 4, slot.Y + (alone ? 1 : 0)), Dim);
    }
}
