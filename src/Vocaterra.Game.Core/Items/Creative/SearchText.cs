using System.Globalization;
using System.Text;

namespace Vocaterra.Game.Core.Items.Creative;

/// <summary>
/// How the craft-anything search compares texts (J01): without case, without accents (<c>pantalon</c> finds <c>pantalón</c>, <c>Ñ</c> is <c>n</c>) and with a hyphen
/// as a space (an item's key <c>camp-kit</c> matches <c>camp kit</c>). Both the query and every text searched go through <see cref="Fold"/>.
/// </summary>
public static class SearchText
{
    /// <summary>The text folded for comparing: lower case, the marks taken off the letters, hyphens as spaces.</summary>
    /// <param name="text">The text.</param>
    public static string Fold(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var decomposed = text.ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);
        foreach (var c in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            builder.Append(c == '-' ? ' ' : c);
        }

        return builder.ToString().Normalize(NormalizationForm.FormC);
    }
}
