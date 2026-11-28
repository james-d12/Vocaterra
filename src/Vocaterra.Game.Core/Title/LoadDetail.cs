using Vocaterra.Game.Core.Dialogue;

namespace Vocaterra.Game.Core.Title;

/// <summary>
/// What the Load page shows below its list so that no text of a world's row is lost (Q04): a row is one line per part (its refusal or its seed and time, its terrain summary), cut with "..." where it is too wide for the
/// row, and the box under the list holds the whole text of the chosen world's cut parts, wrapped. The measure is the font's, supplied by the front-end, so the choice is tested without a window.
/// </summary>
public static class LoadDetail
{
    /// <summary>The lines of the detail box for the chosen world: each part that does not fit its row's width, wrapped to the box's width, in order, and cut with a closing "..." only when the box has too few lines for them all.</summary>
    /// <param name="parts">The row's parts, one text per line of the row (empty ones are skipped).</param>
    /// <param name="rowWidth">The width a part has in its row.</param>
    /// <param name="boxWidth">The width of the detail box.</param>
    /// <param name="maxLines">How many lines the box has.</param>
    /// <param name="measure">The width of a text in the font.</param>
    public static IReadOnlyList<string> Lines(IEnumerable<string> parts, float rowWidth, float boxWidth, int maxLines, Func<string, float> measure)
    {
        ArgumentNullException.ThrowIfNull(parts);
        ArgumentNullException.ThrowIfNull(measure);
        var lines = new List<string>();
        foreach (var part in parts)
        {
            if (part.Length > 0 && measure(part) > rowWidth)
            {
                lines.AddRange(TextWrap.Wrap(part, boxWidth, measure));
            }
        }

        if (lines.Count <= maxLines)
        {
            return lines;
        }

        var kept = lines.Take(maxLines).ToList();
        kept[^1] = kept[^1] + " ...";
        return kept;
    }
}
