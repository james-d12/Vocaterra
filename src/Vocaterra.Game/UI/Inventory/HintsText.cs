namespace Vocaterra.Game.UI.Inventory;

/// <summary>
/// The key hints under the inventory (K14, QA-2026-11-30-ui-3): the long line while it fits, else the short line with the buttons' keys (the last two parts of the long line: the sort button's and the trash cell's)
/// in a smaller font, and only then the short line cut. Plain strings and a measuring function, so a test can check it without a font.
/// </summary>
public static class HintsText
{
    /// <summary>The parts of a hints line are set apart by this.</summary>
    public const string Separator = "   ";

    /// <summary>How many parts at the end of the long line belong to the buttons under the bag.</summary>
    public const int ButtonParts = 2;

    /// <summary>The line to draw and the font step to draw it at.</summary>
    /// <param name="full">The long line (the keys of the screen and of its two buttons).</param>
    /// <param name="shortLine">The short line (the keys of the screen only).</param>
    /// <param name="width">The room in pixels.</param>
    /// <param name="steps">How many font steps below the normal one may be used.</param>
    /// <param name="measure">The width of a text at a font step (0 normal).</param>
    public static (string Text, int Step) Pick(string full, string shortLine, int width, int steps, Func<string, int, float> measure)
    {
        ArgumentNullException.ThrowIfNull(full);
        ArgumentNullException.ThrowIfNull(shortLine);
        ArgumentNullException.ThrowIfNull(measure);
        if (measure(full, 0) <= width)
        {
            return (full, 0);
        }

        var parts = full.Split(Separator, StringSplitOptions.RemoveEmptyEntries);
        var withButtons = parts.Length > ButtonParts ? shortLine + Separator + string.Join(Separator, parts[^ButtonParts..]) : shortLine;
        for (var step = 0; step <= steps; step++)
        {
            if (measure(withButtons, step) <= width)
            {
                return (withButtons, step);
            }
        }

        return (shortLine, 0);
    }
}
