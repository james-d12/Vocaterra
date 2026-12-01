namespace Vocaterra.Game.Core.Items.Creative;

/// <summary>One item of the craft-anything browser: its definition, the words it is shown and searched by.</summary>
/// <param name="Definition">The catalogue row.</param>
/// <param name="Label">The Spanish label the game uses for the item (<c>pantalón</c>, <c>manzana asada</c>), or the item's key when no noun names it.</param>
/// <param name="English">The English word of the item's noun (the locale's <c>noun.&lt;lemma&gt;</c>), or <see langword="null"/> when there is none.</param>
/// <param name="Haystack">The folded texts a query is looked for in: the label, the label with its article, the English word and the key.</param>
public sealed record CreativeItem(ItemDefinition Definition, string Label, string? English, IReadOnlyList<string> Haystack)
{
    /// <summary>The item's id.</summary>
    public ItemId Id => Definition.Id;

    /// <summary>Whether the folded query is a substring of any of the item's texts (an empty query matches).</summary>
    /// <param name="folded">The query after <see cref="SearchText.Fold"/> and a trim.</param>
    public bool Matches(string folded) => folded.Length == 0 || Haystack.Any(text => text.Contains(folded, StringComparison.Ordinal));
}
