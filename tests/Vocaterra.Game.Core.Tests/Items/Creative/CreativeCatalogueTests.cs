using Vocaterra.Game.Core.Items;
using Vocaterra.Game.Core.Items.Creative;
using Vocaterra.Game.Core.Tests.TestSupport;

namespace Vocaterra.Game.Core.Tests.Items.Creative;

/// <summary>J01: the craft-anything search: every item in catalogue order, matched by the Spanish label, the English word or the key, without case and accents.</summary>
public sealed class CreativeCatalogueTests
{
    private static readonly CreativeCatalogue Catalogue = new(TestGame.Nouns.Items, TestGame.Nouns, TestGame.Locale.NounSupport);

    private static string[] Keys(string query) => [.. Catalogue.Search(query).Select(static i => i.Definition.Name)];

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Given_AnEmptyQuery_When_Searched_Then_EveryItemIsListedInCatalogueOrder(string query)
    {
        Assert.Equal(TestGame.Nouns.Items.All.Select(static d => d.Name), Keys(query));
        Assert.Equal(TestGame.Nouns.Items.All.Select(static d => d.Id), Catalogue.All.Select(static i => i.Id));
    }

    [Theory]
    [InlineData("PANTALON")]
    [InlineData("pantalón")]
    [InlineData("Pantalón")]
    [InlineData("pantalon")]
    public void Given_CaseAndAccents_When_Searched_Then_TheyAreIgnored(string query)
    {
        Assert.Contains("trousers", Keys(query));
    }

    [Fact]
    public void Given_ThePan_When_Searched_Then_BothTheBreadAndTheTrousersAreFoundInCatalogueOrder()
    {
        var found = Keys("pan");
        Assert.Equal(["bread", "trousers"], found);
    }

    [Fact]
    public void Given_TheTildeOfN_When_Folded_Then_ItIsAnNAndASearchForItFindsTheLabelsWithAnN()
    {
        Assert.Equal("n", SearchText.Fold("Ñ"));
        Assert.Equal("anos", SearchText.Fold("AÑOS"));
        Assert.Equal("u", SearchText.Fold("Ü"));
        Assert.Contains("belt", Keys("Ñ")); // «cinturón» holds an n
        Assert.Contains("belt", Keys("CINTURÓN"));
    }

    [Fact]
    public void Given_AnEnglishWord_When_Searched_Then_TheItemWhoseNounItGlossesIsFound()
    {
        Assert.Contains("trousers", Keys("trousers"));
        Assert.Contains("torch", Keys("TORCH"));
        Assert.DoesNotContain("trousers", Keys("torch"));
    }

    [Fact]
    public void Given_AnItemKey_When_Searched_Then_TheHyphenMatchesASpaceAndTheHyphen()
    {
        Assert.Contains("camp-kit", Keys("camp-kit"));
        Assert.Contains("camp-kit", Keys("camp kit"));
        Assert.Contains("camp-kit", Keys("p k"));
        Assert.Contains("water-bottle", Keys("water bottle"));
    }

    [Fact]
    public void Given_TheArticle_When_Searched_Then_TheLabelWithItsArticleMatchesToo()
    {
        Assert.Contains("trousers", Keys("los pantalones"));
        Assert.Contains("torch", Keys("la antorcha"));
        Assert.DoesNotContain("torch", Keys("el antorcha"));
    }

    [Fact]
    public void Given_ATextNothingHas_When_Searched_Then_NothingIsFound()
    {
        Assert.Empty(Catalogue.Search("zzzqx"));
    }

    [Fact]
    public void Given_EveryItem_When_ItsOwnLabelIsSearched_Then_ItIsFound()
    {
        foreach (var item in Catalogue.All)
        {
            Assert.Contains(item, Catalogue.Search(item.Label));
            Assert.Contains(item, Catalogue.Search(item.Definition.Name));
            if (item.English is { } english)
            {
                Assert.Contains(item, Catalogue.Search(english));
            }
        }
    }

    [Fact]
    public void Given_TheTorch_When_ItsPaneIsMade_Then_ItNamesTheLabelsTheStackLimitAndItsRecipe()
    {
        var session = RouteScene.NewSession(TestGame.Bundle, TestGame.Nouns);
        var pane = Catalogue.PaneOf(TestGame.Nouns.Items.Find("torch")!.Id, session.Recipes)!;

        Assert.Equal("antorcha", pane.Item.Label);
        Assert.Equal("torch", pane.Item.English);
        Assert.Equal(TestGame.Nouns.Items.Find("torch")!.MaxStack, pane.StackLimit);
        var recipe = Assert.Single(pane.Recipes);
        Assert.False(recipe.Repairs);
        Assert.Equal("mesa", recipe.Station);
        Assert.NotEmpty(recipe.Ingredients);
        Assert.All(recipe.Ingredients, static i => Assert.True(i.Count > 0));
    }

    [Fact]
    public void Given_AnItemWithARepairRow_When_ItsPaneIsMade_Then_TheRepairIsMarkedAndAnItemWithNoRecipeHasNone()
    {
        var session = RouteScene.NewSession(TestGame.Bundle, TestGame.Nouns);
        var hat = Catalogue.PaneOf(TestGame.Nouns.Items.Find("hat")!.Id, session.Recipes)!;
        Assert.Contains(hat.Recipes, static r => r.Repairs);
        Assert.Contains(hat.Recipes, static r => !r.Repairs);

        var coin = Catalogue.PaneOf(TestGame.Nouns.Items.Find("coin")!.Id, session.Recipes)!;
        Assert.Empty(coin.Recipes);
        Assert.Null(Catalogue.PaneOf((ItemId)60000, session.Recipes));
    }

    [Fact]
    public void Given_TheBundlesItems_When_TheirWordsAreRead_Then_EachHasASpanishLabel()
    {
        Assert.All(Catalogue.All, static i => Assert.False(string.IsNullOrEmpty(i.Label)));
    }
}
