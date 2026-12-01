using Vocaterra.Game.Core.Items.Crafting;
using Vocaterra.Game.Core.Language.Words;

namespace Vocaterra.Game.Core.Items.Creative;

/// <summary>
/// Every item of the catalogue as the craft-anything browser lists it (J01), in catalogue order, with the words each is searched by. It reads the item catalogue, the
/// noun catalogue (an item's Spanish label, as the inventory names it) and the locale's English words; no item is named here, so an item added to <c>game/items.json</c> appears by itself.
/// </summary>
public sealed class CreativeCatalogue
{
    private readonly NounCatalog _nouns;
    private readonly Func<string, string?> _english;
    private readonly Dictionary<ItemId, CreativeItem> _byId;

    /// <summary>Builds the browser's list.</summary>
    /// <param name="items">The item catalogue.</param>
    /// <param name="nouns">The noun catalogue.</param>
    /// <param name="english">The English word of a noun's lemma, or <see langword="null"/> (<c>LocaleText.NounSupport</c>).</param>
    public CreativeCatalogue(IItemCatalogue items, NounCatalog nouns, Func<string, string?> english)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(nouns);
        ArgumentNullException.ThrowIfNull(english);
        _nouns = nouns;
        _english = english;
        All = [.. items.All.Select(Describe)];
        _byId = All.ToDictionary(static i => i.Id);
    }

    /// <summary>Every item, in catalogue order.</summary>
    public IReadOnlyList<CreativeItem> All { get; }

    /// <summary>The browser's entry for an item, or <see langword="null"/> when the catalogue has none.</summary>
    /// <param name="item">The item.</param>
    public CreativeItem? Find(ItemId item) => _byId.GetValueOrDefault(item);

    /// <summary>
    /// The items a query finds, in catalogue order: those with the query in the Spanish label (with or without the article), the English word or the key, compared by <see cref="SearchText"/>.
    /// An empty (or blank) query finds every item.
    /// </summary>
    /// <param name="query">What the player typed.</param>
    public IReadOnlyList<CreativeItem> Search(string query)
    {
        ArgumentNullException.ThrowIfNull(query);
        var folded = SearchText.Fold(query).Trim();
        return folded.Length == 0 ? All : [.. All.Where(item => item.Matches(folded))];
    }

    /// <summary>What the hover pane shows for an item: its labels, its stack limit and every recipe of the book whose output it is (a repair row too, marked), or none.</summary>
    /// <param name="item">The item.</param>
    /// <param name="book">The recipes.</param>
    public CreativePane? PaneOf(ItemId item, RecipeBook book)
    {
        ArgumentNullException.ThrowIfNull(book);
        if (Find(item) is not { } entry)
        {
            return null;
        }

        var recipes = book.Entries
            .Where(e => e.Rule.Output == item)
            .Select(e => new CreativeRecipe(
                e.Rule.Repairs,
                e.OutputCount,
                [.. e.Ingredients.Select(i => new CreativeIngredient(i.Item, LabelOf(i.Item), i.Count))],
                e.Station?.Lemma,
                e.Station is { } station ? _english(station.Lemma) : null))
            .ToList();
        return new CreativePane(entry, entry.Definition.MaxStack, recipes);
    }

    private string LabelOf(ItemId item) => _nouns.LabelOf(item) ?? _nouns.Items.Get(item).Name;

    private CreativeItem Describe(ItemDefinition definition)
    {
        var noun = _nouns.ForItem(definition.Id);
        var label = _nouns.LabelOf(definition.Id) ?? definition.Name;
        var english = noun is null ? null : _english(noun.Lemma);
        var texts = new List<string> { label };
        if (noun is not null)
        {
            texts.Add(string.Equals(label, noun.Lemma, StringComparison.Ordinal) ? noun.WithDefinite : $"{noun.Definite} {label}"); // «los pantalones», «la manzana asada»
        }

        if (english is not null)
        {
            texts.Add(english);
        }

        texts.Add(definition.Name);
        return new CreativeItem(definition, label, english, [.. texts.Select(static t => SearchText.Fold(t))]);
    }
}
