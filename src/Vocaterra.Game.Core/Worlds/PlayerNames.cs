using System.Globalization;
using System.Text;

namespace Vocaterra.Game.Core.Worlds;

/// <summary>Why a player's name is refused (Z02; the New game page shows the reason).</summary>
public enum PlayerNameProblem
{
    /// <summary>The name is fine.</summary>
    None,

    /// <summary>Nothing, or nothing but spaces, was typed.</summary>
    Empty,

    /// <summary>The name is longer than <see cref="PlayerNames.MaxLength"/> (once cleaned).</summary>
    TooLong,

    /// <summary>The name has a character other than a letter (any script), a space, an apostrophe or a hyphen, or no letter at all.</summary>
    Invalid,
}

/// <summary>
/// The rules for the player's name (Z02, D-game-38): 1 to <see cref="MaxLength"/> characters of letters of any script (with their combining marks), spaces, apostrophes and hyphens, trimmed, a run of spaces one space.
/// The name is chosen on the New game page, stored in the world's metadata and in the save, and fills <c>{player}</c> in the lessons' text. A skipped title uses <see cref="Default"/>.
/// </summary>
public static class PlayerNames
{
    /// <summary>The longest a name may be.</summary>
    public const int MaxLength = 20;

    /// <summary>The name a run that skips the title uses unless <c>--name</c> gives another (the Vosk model knows it, Z02 checked).</summary>
    public const string Default = "Sam";

    /// <summary>The name as it is kept: white space trimmed and a run of it one space; nothing else is changed (a character the rules refuse stays, so <see cref="Check"/> can refuse it).</summary>
    /// <param name="text">What was typed.</param>
    public static string Clean(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return string.Empty;
        }

        var builder = new StringBuilder(text.Length);
        var space = false;
        foreach (var c in text)
        {
            if (char.IsWhiteSpace(c))
            {
                space = builder.Length > 0;
                continue;
            }

            if (space)
            {
                _ = builder.Append(' ');
                space = false;
            }

            _ = builder.Append(c);
        }

        return builder.ToString();
    }

    /// <summary>Whether <paramref name="text"/> can be the player's name.</summary>
    /// <param name="text">What was typed (cleaned here).</param>
    public static PlayerNameProblem Check(string? text)
    {
        var name = Clean(text);
        if (name.Length == 0)
        {
            return PlayerNameProblem.Empty;
        }

        if (name.Length > MaxLength)
        {
            return PlayerNameProblem.TooLong;
        }

        var letters = 0;
        foreach (var rune in name.EnumerateRunes())
        {
            if (Rune.IsLetter(rune))
            {
                letters++;
            }
            else if (!(rune.Value is ' ' or '\'' or '’' or '-' || IsMark(rune)))
            {
                return PlayerNameProblem.Invalid;
            }
        }

        return letters == 0 ? PlayerNameProblem.Invalid : PlayerNameProblem.None;
    }

    /// <summary>The locale key (without <c>ui.</c>) that says why a name is refused.</summary>
    /// <param name="problem">The problem.</param>
    public static string KeyOf(PlayerNameProblem problem) => problem switch
    {
        PlayerNameProblem.Empty => "titlePlayerEmpty",
        PlayerNameProblem.TooLong => "titlePlayerLong",
        PlayerNameProblem.Invalid => "titlePlayerInvalid",
        _ => string.Empty,
    };

    private static bool IsMark(Rune rune) =>
        Rune.GetUnicodeCategory(rune) is UnicodeCategory.NonSpacingMark or UnicodeCategory.SpacingCombiningMark;
}
