using Vocaterra.Game.Core.Tests.TestSupport;
using Vocaterra.Game.Graphics.Blocks;

namespace Vocaterra.Game.Tests.Graphics.Blocks;

/// <summary>The icons of the five plant items (G01): each item names its own key and the atlas draws the plant's block texture for it, painted and unlike any other item's.</summary>
public sealed class PlantItemIconTests
{
    [Theory]
    [InlineData("tall-grass", BlockCell.TallGrass)]
    [InlineData("fern", BlockCell.Fern)]
    [InlineData("reeds", BlockCell.Reeds)]
    [InlineData("yellow-flower", BlockCell.YellowFlower)]
    [InlineData("white-flower", BlockCell.WhiteFlower)]
    public void Given_APlantItemsIconKey_When_ItIsLooked_Then_TheAtlasDrawsThePlantsOwnTexture(string key, BlockCell expected)
    {
        Assert.Equal(expected, BlockAtlasLayout.IconForKey(key));
        Assert.Contains(key, BlockAtlasLayout.IconKeys);
        Assert.Equal(key, TestItems.Catalogue.Find(key)!.Icon);
        Assert.Equal(expected, BlockAtlasLayout.IconFor(TestItems.Catalogue.Find(key)!));
        Assert.Contains(BlockArt.Pixels(expected).Where(static (_, i) => i % 4 == 3), static alpha => alpha > 0); // something is painted
    }
}
