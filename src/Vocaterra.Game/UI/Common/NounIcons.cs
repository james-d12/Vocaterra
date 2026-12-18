using Vocaterra.Game.Core.Content;
using Vocaterra.Game.Core.Voxel;
using Vocaterra.Game.Graphics.Blocks;

namespace Vocaterra.Game.UI.Common;

/// <summary>The journal uses the same picture in the list, the detail heading and the grey tiles for words not yet met.</summary>
public static class NounIcons
{
    /// <summary>Prefer the object the player sees in the world. Words from conversations can have their own art even outside the catalogue.</summary>
    public static BlockCell CellFor(GameData data, string lemma)
    {
        ArgumentNullException.ThrowIfNull(data);
        var noun = data.Nouns.ForLemma(lemma);
        if (noun is { Items.Count: > 0 })
        {
            return BlockAtlasLayout.IconFor(data.Items.Get(noun.Items[0]));
        }

        if (noun is { Blocks.Count: > 0 })
        {
            return BlockAtlasLayout.CellFor(noun.Blocks[0], BlockFace.East);
        }

        foreach (var station in data.Stations.Stations)
        {
            foreach (var fixture in station.Fixtures)
            {
                if (string.Equals(fixture.Noun, lemma, StringComparison.Ordinal))
                {
                    return BlockAtlasLayout.IconForKey(fixture.Icon);
                }
            }
        }

        return data.Nouns.JournalIcons.TryGetValue(lemma, out var key) ? BlockAtlasLayout.IconForKey(key) : BlockCell.IconSpeechBubble;
    }

    /// <summary>With the greyscale switch a word stays grey until known. Otherwise every entry is in colour.</summary>
    public static double Saturation(bool greyscale, bool known) => greyscale && !known ? 0.0 : 1.0;
}
