using System.Globalization;
using System.Text;
using Vocaterra.Game.Core.Input;

namespace Vocaterra.Game.Core.Language.Book;

/// <summary>Familiarity filter on the Phrases tab (ON04).</summary>
public enum PhraseFamiliarityFilter
{
    /// <summary>Show all phrases (encountered first).</summary>
    All,

    /// <summary>Only phrases the player has met.</summary>
    Encountered,

    /// <summary>Met phrases whose card/audio help is still active.</summary>
    WithHelp,

    /// <summary>Met phrases usable without help.</summary>
    WithoutHelp,

    /// <summary>Phrases not met yet.</summary>
    NotMet,
}

/// <summary>
/// Shared accent-insensitive search helper across Nouns, Verbs, Phrases and What I said (ON04).
/// Accepts missing accents in queries (<c>panaderia</c> matches <c>panadería</c>) while results retain their original accented spelling.
/// </summary>
public static class JournalSearch
{
    /// <summary>Folds diacritics and case for matching while never mutating displayed strings.</summary>
    public static string Fold(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return string.Empty;
        }

        var decomposed = text.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(decomposed.Length);
        foreach (var ch in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark)
            {
                sb.Append(char.ToLowerInvariant(ch));
            }
        }

        return sb.ToString();
    }

    /// <summary>Whether every whitespace-separated token of <paramref name="query"/> appears accent-insensitively in any of <paramref name="fields"/>.</summary>
    public static bool Matches(string? query, params string?[] fields)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return true;
        }

        var tokens = Fold(query).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (tokens.Length == 0)
        {
            return true;
        }

        var folded = fields.Where(static f => !string.IsNullOrEmpty(f)).Select(Fold).ToArray();
        if (folded.Length == 0)
        {
            return false;
        }

        foreach (var token in tokens)
        {
            var found = false;
            foreach (var field in folded)
            {
                if (field.Contains(token, StringComparison.Ordinal))
                {
                    found = true;
                    break;
                }
            }

            if (!found)
            {
                return false;
            }
        }

        return true;
    }
}

/// <summary>Shared search and per-tab filter state for the journal (ON04).</summary>
public sealed class JournalFilterState
{
    /// <summary>Shared search query across Nouns, Verbs, Phrases and What I said.</summary>
    public TextEntry Search { get; } = new(48);

    /// <summary>Whether the journal search input currently has keyboard focus.</summary>
    public bool SearchFocused { get; set; }

    /// <summary>Whether the Phrases tab filters to favourited phrases only.</summary>
    public bool FavouritesOnly { get; set; }

    /// <summary>Optional speaker id filter on the Phrases tab, or <see langword="null"/> for all speakers.</summary>
    public string? PhraseSpeaker { get; set; }

    /// <summary>Familiarity filter on the Phrases tab.</summary>
    public PhraseFamiliarityFilter Familiarity { get; set; } = PhraseFamiliarityFilter.All;

    /// <summary>Optional speaker/context filter on What I said (<c>diary</c>, <c>practice</c>, or an NPC id), or <see langword="null"/> for all.</summary>
    public string? SaidSpeaker { get; set; }

    /// <summary>Optional lesson id filter on What I said (<c>"*"</c> for any lesson, or a specific lesson id), or <see langword="null"/> for all.</summary>
    public string? SaidLesson { get; set; }

    /// <summary>Whether What I said filters to mistakes (slips and misses) only.</summary>
    public bool SaidMistakesOnly { get; set; }

    /// <summary>Current search query string.</summary>
    public string Query => Search.Text.Trim();

    /// <summary>Whether any filter or search query is active.</summary>
    public bool HasActiveFilter =>
        Query.Length > 0 || FavouritesOnly || PhraseSpeaker is not null || Familiarity != PhraseFamiliarityFilter.All
        || SaidSpeaker is not null || SaidLesson is not null || SaidMistakesOnly;

    /// <summary>Clears the search box and leaves focus.</summary>
    public void ClearSearch()
    {
        Search.Clear();
        SearchFocused = false;
    }

    /// <summary>Resets all filters and search.</summary>
    public void ResetAll()
    {
        ClearSearch();
        FavouritesOnly = false;
        PhraseSpeaker = null;
        Familiarity = PhraseFamiliarityFilter.All;
        SaidSpeaker = null;
        SaidLesson = null;
        SaidMistakesOnly = false;
    }
}
