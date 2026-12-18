using Vocaterra.Game.Core.Tests.TestSupport;
using Vocaterra.Game.Graphics.Blocks;
using Vocaterra.Game.UI.Common;

namespace Vocaterra.Game.Tests.UI.Book;

public sealed class NounIconTests
{
    [Fact]
    public void EveryCatalogueNounHasArtWithoutUsingTheConversationFallback()
    {
        var data = TestGame.BreadData;
        foreach (var noun in data.Nouns.Nouns)
        {
            var cell = NounIcons.CellFor(data, noun.Lemma);
            Assert.True(cell is not (BlockCell.IconPlain or BlockCell.White or BlockCell.IconSpeechBubble), noun.Lemma);
        }
    }

    [Theory]
    [InlineData("agua", BlockCell.IconWaterBottle)]
    [InlineData("río", BlockCell.Water)]
    [InlineData("bol", BlockCell.IconBowl)]
    [InlineData("cuchara", BlockCell.IconSpoon)]
    [InlineData("horno", BlockCell.IconOven)]
    [InlineData("apariencia", BlockCell.IconMirror)]
    [InlineData("libro", BlockCell.IconBook)]
    public void JournalUsesTheItemThenBlockThenFixtureThenJournalArt(string lemma, BlockCell expected)
    {
        Assert.Equal(expected, NounIcons.CellFor(TestGame.BreadData, lemma));
    }

    [Theory]
    [InlineData("nota", BlockCell.IconNote)]
    [InlineData("panadería", BlockCell.IconBakery)]
    [InlineData("producto", BlockCell.IconParcel)]
    [InlineData("mariposa", BlockCell.IconSpeechBubble)]
    public void ConversationNounsHavePicturesWithoutChangingTheCatalogue(string lemma, BlockCell expected)
    {
        var data = TestGame.BreadData;
        Assert.Null(data.Nouns.ForLemma(lemma));
        Assert.Equal(expected, NounIcons.CellFor(data, lemma));
    }

    [Fact]
    public void JournalPicturesAreDistinctAndHaveVisibleColourAndGreyVersions()
    {
        var pictures = new HashSet<string>(StringComparer.Ordinal);
        var cells = TestGame.Nouns.JournalIcons.Values.Select(BlockAtlasLayout.IconForKey).Append(BlockCell.IconSpeechBubble);
        foreach (var cell in cells)
        {
            var pixels = BlockArt.Pixels(cell);
            Assert.True(pictures.Add(Convert.ToHexString(pixels)), cell.ToString());
            Assert.NotEqual(pixels, BlockArt.GreyPixels(cell));
            var painted = 0;
            for (var i = 3; i < pixels.Length; i += 4)
            {
                painted += pixels[i] > 0 ? 1 : 0;
            }

            Assert.InRange(painted, 20, 230);
        }
    }
}
