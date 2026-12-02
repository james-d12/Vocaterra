using System.Text.RegularExpressions;
using Vocaterra.Game.Core.Content;
using Vocaterra.Game.Core.Tests.TestSupport;

namespace Vocaterra.Game.Core.Tests.Architecture;

/// <summary>
/// CL01 (docs/game/content-layers-plan.md, 4.2): the content paths are asked for in one place. A string literal of the repository's C# (<c>src</c>,
/// <c>tools</c> and <c>tests</c>) that spells the bundle, as <c>content/game-v1</c>, as the pair <c>"content", "game-v1"</c> or as <c>game-v1/</c>,
/// fails here unless its file is a locator or the allow-list below names it with a reason. In the game's code (<c>Vocaterra.Game.Core</c>,
/// <c>Vocaterra.Game</c> and <c>Vocaterra.Host</c>) a literal that names a host file (<c>game/…</c>) must be in <see cref="GameFiles"/>, so the one
/// table is the only place the file names are written. Comments are not the target (they may name the bundle); the literals come from
/// <see cref="LiteralsOf"/>, which skips comments and reads verbatim, raw and interpolated strings.
/// </summary>
public sealed class ContentPathGuardTests
{
    private static readonly string[] Roots = ["src", "tools", "tests"];
    private static readonly string[] GameCode = ["src/Vocaterra.Game.Core", "src/Vocaterra.Game", "src/Vocaterra.Host"];
    private static readonly Regex HostFile = new(@"^game/[\w-]+(\.json|/)", RegexOptions.CultureInvariant);

    // The files that may spell the bundle, each with its reason. The locators (the game's, and the core's tests') are the one place the layout is named;
    // the rest is the core's demo CLI, whose usage example spells the bundle until CL12 (the core references no game project, ADR 0009).
    private static readonly Dictionary<string, string> Allowed = new(StringComparer.Ordinal)
    {
        ["src/Vocaterra.Game.Core/Content/GameContentPaths.cs"] = "the game's locator: the one place that spells the layout",
        ["tests/Shared/GameBundleLocator.cs"] = "the core's tests' locator: the same search as GameContentPaths.LocateBundle, which the core's tests cannot reference",
        ["tests/Vocaterra.Game.Core.Tests/Architecture/ContentPathGuardTests.cs"] = "this guard: its own patterns are written as literals",
        ["tools/Vocaterra.Nlp.Cli/Program.cs"] = "the core's demo CLI: its usage example names the bundle (a core tool; the core never references the game, ADR 0009; CL12 moves it)",
    };

    [Fact]
    public void TheBundleIsSpelledOnlyByTheLocators()
    {
        var offences = new List<string>();
        var files = 0;
        foreach (var (relative, full) in Sources())
        {
            files++;
            var text = File.ReadAllText(full);
            var literals = LiteralsOf(text);
            if (Allowed.ContainsKey(relative))
            {
                continue;
            }

            foreach (var literal in literals)
            {
                if (Spells(literal.Value))
                {
                    offences.Add($"{relative}:{LineOf(text, literal.Start)}: \"{literal.Value}\"");
                }
            }

            for (var i = 0; i + 1 < literals.Count; i++)
            {
                if (literals[i].Value == "content" && literals[i + 1].Value == "game-v1"
                    && Regex.IsMatch(text[literals[i].End..literals[i + 1].Start], @"^\s*,\s*$"))
                {
                    offences.Add($"{relative}:{LineOf(text, literals[i].Start)}: \"content\", \"game-v1\"");
                }
            }
        }

        Assert.True(files > 300, $"only {files} C# files were read; the scan is not looking at the repository");
        Assert.Empty(offences);
    }

    [Fact]
    public void TheGamesCodeNamesHostFilesOnlyInTheTable()
    {
        var offences = new List<string>();
        foreach (var (relative, full) in Sources())
        {
            if (relative == "src/Vocaterra.Game.Core/Content/GameFiles.cs" || !GameCode.Any(root => relative.StartsWith(root + "/", StringComparison.Ordinal)))
            {
                continue;
            }

            var text = File.ReadAllText(full);
            foreach (var literal in LiteralsOf(text).Where(literal => HostFile.IsMatch(literal.Value)))
            {
                offences.Add($"{relative}:{LineOf(text, literal.Start)}: \"{literal.Value}\" (use GameFiles)");
            }
        }

        Assert.Empty(offences);
    }

    [Fact]
    public void OnlyTheLocatorDecidesBetweenALayoutAndAFolder()
    {
        // CL11: the game's code and tools open the content through GameContentPaths.Open; no other file of theirs names the layout files (the core's own
        // projects, Vocaterra.Nlp*, own the layout format and are not the game's).
        var offences = new List<string>();
        foreach (var (relative, full) in Sources())
        {
            if (relative.StartsWith("tests/", StringComparison.Ordinal) || relative.Contains("/Vocaterra.Nlp", StringComparison.Ordinal)
                || relative == "src/Vocaterra.Game.Core/Content/GameContentPaths.cs")
            {
                continue;
            }

            var text = File.ReadAllText(full);
            foreach (var literal in LiteralsOf(text).Where(literal => literal.Value is "layout.json" or "locale-layout.json"))
            {
                offences.Add($"{relative}:{LineOf(text, literal.Start)}: \"{literal.Value}\" (use GameContentPaths.Open)");
            }
        }

        Assert.Empty(offences);
    }

    [Fact]
    public void EveryAllowListEntryIsAFileThatStillNeedsIt()
    {
        foreach (var (file, reason) in Allowed)
        {
            Assert.False(string.IsNullOrWhiteSpace(reason), $"{file} has no reason");
            var full = Repo.Path(file.Split('/'));
            Assert.True(File.Exists(full), $"{file} is not a file of the repository");
            Assert.Contains(LiteralsOf(File.ReadAllText(full)), literal => Spells(literal.Value));
        }
    }

    private static bool Spells(string value) => value.Contains("content/game-v1", StringComparison.Ordinal) || value.Contains("game-v1/", StringComparison.Ordinal);

    private static IEnumerable<(string Relative, string Full)> Sources()
    {
        foreach (var root in Roots)
        {
            foreach (var full in Directory.EnumerateFiles(Repo.Path(root), "*.cs", SearchOption.AllDirectories))
            {
                var relative = Path.GetRelativePath(Repo.Root, full).Replace('\\', '/');
                if (!relative.Contains("/bin/", StringComparison.Ordinal) && !relative.Contains("/obj/", StringComparison.Ordinal))
                {
                    yield return (relative, full);
                }
            }
        }
    }

    private static int LineOf(string text, int index)
    {
        var line = 1;
        for (var i = 0; i < index && i < text.Length; i++)
        {
            if (text[i] == '\n')
            {
                line++;
            }
        }

        return line;
    }

    /// <summary>A string literal of a C# source: its text between the quotes (not unescaped) and its span in the source.</summary>
    private sealed record Literal(string Value, int Start, int End);

    /// <summary>The string literals of a C# source in order, skipping comments and character literals.</summary>
    private static List<Literal> LiteralsOf(string text)
    {
        var found = new List<Literal>();
        var i = 0;
        while (i < text.Length)
        {
            var c = text[i];
            if (c == '/' && i + 1 < text.Length && text[i + 1] == '/')
            {
                var eol = text.IndexOf('\n', i);
                i = eol < 0 ? text.Length : eol + 1;
                continue;
            }

            if (c == '/' && i + 1 < text.Length && text[i + 1] == '*')
            {
                var end = text.IndexOf("*/", i + 2, StringComparison.Ordinal);
                i = end < 0 ? text.Length : end + 2;
                continue;
            }

            if (c == '\'')
            {
                var j = i + 1;
                j += j < text.Length && text[j] == '\\' ? 2 : 1;
                i = j + 1;
                continue;
            }

            if (c is '"' or '$' or '@')
            {
                var j = i;
                var interpolated = false;
                var verbatim = false;
                while (j < text.Length && (text[j] == '$' || text[j] == '@'))
                {
                    interpolated |= text[j] == '$';
                    verbatim |= text[j] == '@';
                    j++;
                }

                if (j < text.Length && text[j] == '"')
                {
                    var (value, end) = ReadString(text, j, interpolated, verbatim);
                    found.Add(new Literal(value, i, end));
                    i = end;
                    continue;
                }
            }

            i++;
        }

        return found;
    }

    // The literal whose opening quote is at q: returns its text and the index after its closing quote(s).
    private static (string Value, int End) ReadString(string text, int q, bool interpolated, bool verbatim)
    {
        if (q + 2 < text.Length && text[q + 1] == '"' && text[q + 2] == '"')
        {
            var n = 0;
            while (q + n < text.Length && text[q + n] == '"')
            {
                n++;
            }

            var closing = new string('"', n);
            var close = text.IndexOf(closing, q + n, StringComparison.Ordinal);
            if (close < 0)
            {
                return (text[(q + n)..], text.Length);
            }

            return (text[(q + n)..close], close + n);
        }

        var k = q + 1;
        if (verbatim)
        {
            while (k < text.Length)
            {
                if (text[k] == '"')
                {
                    if (k + 1 < text.Length && text[k + 1] == '"')
                    {
                        k += 2;
                        continue;
                    }

                    return (text[(q + 1)..k], k + 1);
                }

                k++;
            }

            return (text[(q + 1)..], text.Length);
        }

        var depth = 0;
        while (k < text.Length)
        {
            var ch = text[k];
            if (depth == 0)
            {
                if (ch == '\\')
                {
                    k += 2;
                    continue;
                }

                if (ch == '"')
                {
                    return (text[(q + 1)..k], k + 1);
                }

                if (interpolated && ch == '{')
                {
                    if (k + 1 < text.Length && text[k + 1] == '{')
                    {
                        k += 2;
                        continue;
                    }

                    depth = 1;
                }

                k++;
                continue;
            }

            // Inside an interpolation hole: a nested string (which may hold braces or quotes) is skipped whole.
            if (ch == '"')
            {
                k = SkipQuoted(text, k);
                continue;
            }

            if (ch == '{')
            {
                depth++;
            }
            else if (ch == '}')
            {
                depth--;
            }

            k++;
        }

        return (text[(q + 1)..], text.Length);
    }

    private static int SkipQuoted(string text, int q)
    {
        var k = q + 1;
        while (k < text.Length && text[k] != '"')
        {
            k += text[k] == '\\' ? 2 : 1;
        }

        return k + 1;
    }
}
