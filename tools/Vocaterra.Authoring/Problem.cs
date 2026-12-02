using System.Text.RegularExpressions;

namespace Vocaterra.Authoring;

/// <summary>
/// One problem the core's load or the game's validator found: the file it concerns (relative to the bundle folder, or to the content root for the locale) and what is
/// wrong. The core and the validator word a problem as <c>file: message</c>; a message with no file keeps <see cref="File"/> null.
/// </summary>
/// <param name="File">The file the problem names, or <see langword="null"/> when the message names none.</param>
/// <param name="Message">What is wrong.</param>
public sealed partial record Problem(string? File, string Message)
{
    /// <summary>The label the problem prints under when it names no file.</summary>
    public const string NoFile = "(content)";

    /// <summary>Splits a <c>file: message</c> line; a line that does not begin with a file name is all message.</summary>
    /// <param name="line">The problem as the core or the validator words it.</param>
    public static Problem Parse(string line)
    {
        ArgumentNullException.ThrowIfNull(line);
        var match = FileLine().Match(line);
        return match.Success ? new Problem(match.Groups[1].Value, match.Groups[2].Value) : new Problem(null, line);
    }

    /// <summary>The problem as one line, <c>file: message</c>.</summary>
    public override string ToString() => (File ?? NoFile) + ": " + Message;

    [GeneratedRegex(@"^([\w./-]+\.(?:json|txt|md)): (.*)$", RegexOptions.Singleline | RegexOptions.CultureInvariant)]
    private static partial Regex FileLine();
}
