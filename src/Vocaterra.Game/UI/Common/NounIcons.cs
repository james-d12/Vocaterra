using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Vocaterra.Game.UI.Common;

/// <summary>
/// The colour of a noun's icon in the book (S22). With <c>--greyscale</c> (the playtest A/B, D-game-6) a noun's icon is grey until the word is known and
/// then in colour, as the world draws its block; with the switch off every icon is in colour. The book had drawn every icon in colour in both arms.
/// </summary>
public static class NounIcons
{
    /// <summary>The saturation the icon is drawn with: 0 for the grey copy, 1 for full colour.</summary>
    /// <param name="greyscale">Whether <c>--greyscale</c> is on.</param>
    /// <param name="known">Whether the noun is known.</param>
    public static double Saturation(bool greyscale, bool known) => greyscale && !known ? 0.0 : 1.0;

    internal static void Draw(SpriteBatch spriteBatch, FrameView view, string lemma, Rectangle icon, Color fallback, bool grey = false)
    {
        var noun = view.Session.Nouns.ForLemma(lemma);

        // The colour rule of --greyscale (S22): a noun that is not known yet has a grey icon, a known one is in colour; with the switch off every icon is in colour.
        var saturation = grey ? 0.0 : NounIcons.Saturation(view.Greyscale, view.Session.Words.RecordOf(lemma).Known); // the tiles of the nouns not met are always grey
        if (noun is { Items.Count: > 0 })
        {
            view.VoxelIcons.DrawIcon(spriteBatch, noun.Items[0], icon, saturation);
        }
        else if (noun is { Blocks.Count: > 0 })
        {
            // A noun that names a block and no item (the tree, the river) shows the block's side, grey or in colour by the same rule (it was a dark square).
            view.VoxelIcons.DrawBlock(spriteBatch, noun.Blocks[0], icon, saturation);
        }
        else
        {
            spriteBatch.Draw(view.Pixel, icon, fallback);
        }
    }
}
