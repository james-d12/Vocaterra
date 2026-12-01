namespace Vocaterra.Game.UI.Inventory;

/// <summary>
/// What a doll column's heading says (I04b, I04c): the bare Spanish noun (<c>ropa</c>, no article, I04c) while it fits, else a short mark of its first letters (<c>apa</c>);
/// the noun with its article and the English are on hover whatever is drawn. Plain numbers and a measuring function, so a test checks it with a stand-in font.
/// </summary>
public static class HeadingText
{
    /// <summary>The mark a cut word ends in (one glyph, so it takes little room).</summary>
    public const string CutMark = "…";

    /// <summary>How many letters the short mark keeps.</summary>
    public const int MarkLetters = 3;

    /// <summary>The bare noun when it fits <paramref name="width"/>, else its short mark.</summary>
    /// <param name="noun">The noun alone, without its article.</param>
    /// <param name="width">The room in pixels.</param>
    /// <param name="measure">The width of a text in the panel's font.</param>
    public static string Pick(string noun, int width, Func<string, float> measure)
    {
        ArgumentNullException.ThrowIfNull(noun);
        ArgumentNullException.ThrowIfNull(measure);
        return measure(noun) <= width ? noun : Mark(noun);
    }

    /// <summary>The short mark of a noun: its first letters and the cut mark.</summary>
    /// <param name="noun">The noun.</param>
    public static string Mark(string noun)
    {
        ArgumentNullException.ThrowIfNull(noun);
        return noun.Length <= MarkLetters ? noun : noun[..MarkLetters] + CutMark;
    }

    /// <summary>
    /// The noun in the largest font step that holds it whole (K14, QA-2026-11-30-ui-3), else its longest prefix that fits the smallest step followed by <see cref="CutMark"/> (never a bare prefix).
    /// </summary>
    /// <param name="noun">The noun alone, without its article.</param>
    /// <param name="width">The room in pixels.</param>
    /// <param name="steps">How many font steps below the normal one may be used.</param>
    /// <param name="measure">The width of a text at a font step (0 normal).</param>
    /// <param name="minStep">The smallest step to try, so a row of nouns can share one font (the largest step any of them needed).</param>
    public static (string Text, int Step) Fit(string noun, int width, int steps, Func<string, int, float> measure, int minStep = 0)
    {
        ArgumentNullException.ThrowIfNull(noun);
        ArgumentNullException.ThrowIfNull(measure);
        for (var step = Math.Min(minStep, steps); step <= steps; step++)
        {
            if (measure(noun, step) <= width)
            {
                return (noun, step);
            }
        }

        var cut = noun.Length - 1;
        while (cut > 1 && measure(noun[..cut] + CutMark, steps) > width)
        {
            cut--;
        }

        return (noun[..cut] + CutMark, steps); // a word that is not whole always carries the mark, so a learner never takes a cut for a Spanish word
    }
}
