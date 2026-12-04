using System.Text;
using Vocaterra.Authoring.Cli;
using Vocaterra.Game.Core.Content;

namespace Vocaterra.Authoring.Tests;

/// <summary>Runs the CLI in the test's process and compares its output with the files kept in <c>Expected/</c>.</summary>
internal static class Support
{
    private const string RecordVariable = "VOCATERRA_RECORD_GOLDEN";

    /// <summary>The locale bundle beside the repository's bundle (a temporary bundle copy has none beside it).</summary>
    public static string RepoLocale { get; } = GameContentPaths.LocaleDirectory(GameBundleLocator.Directory);

    public static async Task<(int Code, string Output, string Error)> RunAsync(params string[] args)
    {
        var output = new StringWriter();
        var error = new StringWriter();
        var code = await AuthoringCli.RunAsync(args, TextReader.Null, output, error);
        return (code, output.ToString().Replace("\r\n", "\n", StringComparison.Ordinal), error.ToString());
    }

    /// <summary>Checks <paramref name="actual"/> against <c>Expected/&lt;name&gt;.txt</c>; with VOCATERRA_RECORD_GOLDEN=1 the file is written instead.</summary>
    public static void MatchesExpected(string name, string actual)
    {
        var path = Path.Combine(SourceFolder(), "Expected", name + ".txt");
        if (Environment.GetEnvironmentVariable(RecordVariable) == "1")
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, actual, new UTF8Encoding(false));
            return;
        }

        Assert.True(File.Exists(path), $"{path} is missing: record it with {RecordVariable}=1 dotnet test tests/Vocaterra.Authoring.Tests");
        Assert.Equal(File.ReadAllText(path, Encoding.UTF8).Replace("\r\n", "\n", StringComparison.Ordinal), actual);
    }

    public static string Script(string name) => Path.Combine(SourceFolder(), "Scripts", name + ".txt");

    // The test project's own folder in the checkout, so a recording lands in the source tree and not in bin/.
    private static string SourceFolder()
    {
        var root = Path.GetDirectoryName(GameContentPaths.ContentRoot(GameBundleLocator.Directory))!;
        return Path.Combine(root, "tests", "Vocaterra.Authoring.Tests");
    }

    /// <summary>A text writer a test can wait on: it signals when what was written so far contains a marker.</summary>
    public sealed class SignalWriter : TextWriter
    {
        private readonly StringBuilder _text = new();
        private readonly List<(string Marker, TaskCompletionSource Done)> _waiters = [];

        public override Encoding Encoding => Encoding.UTF8;

        public override void Write(char value) => Append(value.ToString());

        public override void Write(string? value) => Append(value ?? string.Empty);

        public override void WriteLine(string? value) => Append((value ?? string.Empty) + "\n");

        public string Text
        {
            get
            {
                lock (_text)
                {
                    return _text.ToString();
                }
            }
        }

        /// <summary>A task that completes when the text contains the marker for the <paramref name="count"/>th time.</summary>
        public Task WaitForAsync(string marker, int count = 1)
        {
            var done = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            lock (_text)
            {
                var token = marker + "\u0000" + count;
                _waiters.Add((token, done));
                Check();
            }

            return done.Task;
        }

        private void Append(string text)
        {
            lock (_text)
            {
                _text.Append(text);
                Check();
            }
        }

        private void Check()
        {
            var all = _text.ToString();
            foreach (var (token, done) in _waiters.ToList())
            {
                var parts = token.Split('\u0000');
                var seen = 0;
                for (var at = all.IndexOf(parts[0], StringComparison.Ordinal); at >= 0; at = all.IndexOf(parts[0], at + 1, StringComparison.Ordinal))
                {
                    seen++;
                }

                if (seen >= int.Parse(parts[1], System.Globalization.CultureInfo.InvariantCulture))
                {
                    done.TrySetResult();
                    _waiters.Remove((token, done));
                }
            }
        }
    }
}
