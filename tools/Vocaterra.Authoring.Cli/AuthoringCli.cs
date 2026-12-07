using System.Globalization;

namespace Vocaterra.Authoring.Cli;

/// <summary>
/// The command line of the authoring tool: it parses the arguments, runs one read-only command on the library and writes its answer to the writers it is given (the process's
/// console, or a test's). Nothing here writes a content file.
/// </summary>
public static class AuthoringCli
{
    /// <summary>Exit code: success.</summary>
    public const int ExitOk = 0;

    /// <summary>Exit code: the content has problems, or an id is unknown.</summary>
    public const int ExitProblem = 1;

    /// <summary>Exit code: the command line is wrong.</summary>
    public const int ExitUsage = 2;

    /// <summary>The help text.</summary>
    public const string Usage = """
        usage: scripts/content.sh author <command> [options]

        commands (all read-only except migrate):
          check [--watch]                     the core's load and the game's validator; problems as `file: message`. --watch runs it again on a change
                                              under the content folders and leaves on Ctrl+C.
          refs <id> [--all]                   where an id is defined and every use, grouped by kind of file, with the file and the JSON path.
                                              An unknown id lists close matches. --all lists every use (the default is 20 a group).
          graph <npc> [--format mermaid|text] the NPC's agent: its states and transitions (what triggers each, the pools it says). Mermaid by default
                                              (paste it in a ```mermaid block); text lists the transitions in the order they are tried.
          talk <npc> [--script <file>]        a talk with the NPC on the game's own service, with the fixed seed and time of a --transcript run.
                                              Type a line to say it; /event <name> raises a host event, /state shows the state, /quit leaves.
                                              --script reads the lines from a file instead of the keyboard.
          lesson [<id>]                       a lesson as a script to review: each step, its prompt, the accepted answers, the lines spoken and the
                                              English text. With no id, lists the lessons.
          migrate agents [--check]            writes every agent file in the shorthand, with the modules of behaviours/ (CL07; run it again after a merge).
                                              --check writes nothing and exits 1 when a file would change. The manifest is stale after a write: rehash.
          migrate defaults [--check]          the one command that writes content (CL08): drops the values the defaults give anyway from the
                                              dialogue, answer sets and prompts, and shares the answer runs that repeat. --check writes nothing
                                              and exits 1 if a file would change. scripts/content.sh migrate defaults runs it.
          migrate names [--check] [--map <file>]  gives every dialogue pool, line, gloss, recording and prompt the name <owner>.<name>, merges the
                                              small talk every NPC says alike into shared pools, renames the NPC mayor to mayor, and rewrites
                                              every reference (CL09; the exceptions are content/notes/game/names.json). --check writes nothing and
                                              exits 1 if anything would change; --map writes the old-to-new names as JSON. The manifest is stale
                                              after a write: rehash.

        options for every command:
          --content <folder>                  the bundle's folder (default: the game's search, or VOCATERRA_CONTENT_DIR)
          --locale-dir <folder>               the locale bundle's folder (default: beside the bundle)
        """;

    /// <summary>Runs one command line.</summary>
    /// <param name="args">The arguments after the program name.</param>
    /// <param name="input">Where a talk reads its lines when it has no script.</param>
    /// <param name="output">Where the answer goes.</param>
    /// <param name="error">Where a usage error goes.</param>
    /// <param name="cancel">Cancelled to leave a watch or a talk (Ctrl+C).</param>
    /// <returns>The exit code.</returns>
    public static async Task<int> RunAsync(string[] args, TextReader input, TextWriter output, TextWriter error, CancellationToken cancel = default)
    {
        ArgumentNullException.ThrowIfNull(args);
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(error);
        Options options;
        try
        {
            options = Options.Parse(args);
        }
        catch (ArgumentException ex)
        {
            error.WriteLine(ex.Message);
            error.WriteLine(Usage);
            return ExitUsage;
        }

        if (options.Command is null or "help" or "--help" or "-h")
        {
            (options.Command is null ? error : output).WriteLine(Usage);
            return options.Command is null ? ExitUsage : ExitOk;
        }

        try
        {
            return options.Command switch
            {
                "check" => await Commands.CheckAsync(options, output, error, cancel),
                "refs" => Commands.Refs(options, output, error),
                "graph" => Commands.Graph(options, output, error),
                "talk" => await Commands.TalkAsync(options, input, output, error, cancel),
                "lesson" => Commands.Lesson(options, output, error),
                "migrate" => MigrateCommands.Run(options, output, error),
                _ => Fail(error, $"unknown command '{options.Command}'"),
            };
        }
        catch (DirectoryNotFoundException ex)
        {
            error.WriteLine(ex.Message);
            return ExitUsage;
        }
        catch (OperationCanceledException)
        {
            return ExitOk;
        }
    }

    internal static int Fail(TextWriter error, string message)
    {
        error.WriteLine("author: " + message);
        error.WriteLine(Usage);
        return ExitUsage;
    }

    internal static string Number(double value) => value.ToString("0.00", CultureInfo.InvariantCulture);
}

/// <summary>The parsed command line: the command, its positional arguments and its options.</summary>
internal sealed class Options
{
    private readonly Dictionary<string, string?> _values = new(StringComparer.Ordinal);

    private static readonly string[] WithValue = ["--content", "--locale-dir", "--format", "--script", "--map"];
    private static readonly string[] Flags = ["--watch", "--all", "--check"];

    public string? Command { get; private set; }

    public List<string> Positional { get; } = [];

    public string? Content => Value("--content");

    public string? LocaleDirectory => Value("--locale-dir");

    public bool Has(string name) => _values.ContainsKey(name);

    public string? Value(string name) => _values.GetValueOrDefault(name);

    public static Options Parse(string[] args)
    {
        var options = new Options();
        for (var i = 0; i < args.Length; i++)
        {
            var arg = args[i];
            if (WithValue.Contains(arg, StringComparer.Ordinal))
            {
                options._values[arg] = i + 1 < args.Length ? args[++i] : throw new ArgumentException($"{arg} needs a value.");
            }
            else if (Flags.Contains(arg, StringComparer.Ordinal))
            {
                options._values[arg] = null;
            }
            else if (arg.StartsWith("--", StringComparison.Ordinal) && arg is not "--help")
            {
                throw new ArgumentException($"unknown option '{arg}'.");
            }
            else if (options.Command is null)
            {
                options.Command = arg;
            }
            else
            {
                options.Positional.Add(arg);
            }
        }

        return options;
    }
}
