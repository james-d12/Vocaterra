using System.Text.Json;
using System.Text.Json.Nodes;
using Vocaterra.Game.Core.Tests.TestSupport;

namespace Vocaterra.Game.Core.Tests.Content;

/// <summary>
/// The design prose stays out of the hashed bundle (CL06, content-layers plan 4.2): every <c>about</c>, <c>notes</c> or <c>description</c> string of
/// <c>content/game-v1</c> is one line of at most 160 characters, and the prose itself lives in <c>content/notes</c> (outside the hash). Editing a sentence
/// of history must not change the bundle's hash, so a longer text is refused here, naming the file and the JSON path.
/// </summary>
public sealed class ProseLengthTests
{
    /// <summary>The longest prose string a bundle file may hold.</summary>
    public const int MaxLength = 160;

    private static readonly string[] ProseKeys = ["about", "notes", "description"];

    private static readonly JsonDocumentOptions Options = new() { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };

    public static TheoryData<string> BundleFiles()
    {
        var data = new TheoryData<string>();
        foreach (var file in Directory.EnumerateFiles(Repo.BundleDirectory, "*.json", SearchOption.AllDirectories).Order(StringComparer.Ordinal))
        {
            if (!string.Equals(Path.GetFileName(file), "manifest.json", StringComparison.Ordinal))
            {
                data.Add(Path.GetRelativePath(Repo.BundleDirectory, file).Replace('\\', '/'));
            }
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(BundleFiles))]
    public void EveryProseFieldIsOneShortLine(string relative)
    {
        var json = JsonNode.Parse(File.ReadAllText(Path.Combine(Repo.BundleDirectory, relative)), documentOptions: Options);
        var problems = ProseProblems(json, relative, string.Empty).ToList();
        Assert.True(problems.Count == 0, "Design prose belongs in content/notes; keep one line of at most 160 characters:\n" + string.Join("\n", problems));
    }

    [Fact]
    public void TheGuardRefusesALongOrBrokenProseField()
    {
        var json = JsonNode.Parse("""{ "about": "x", "items": [ { "notes": "a line\nbreak" } ], "description": "%" }""", documentOptions: Options);
        var tooLong = new string('y', MaxLength + 1);
        json!["description"] = tooLong;

        var problems = ProseProblems(json, "sample.json", string.Empty).ToList();

        Assert.Equal(2, problems.Count);
        Assert.Contains(problems, static p => p.StartsWith("sample.json items[0].notes: a line break", StringComparison.Ordinal));
        Assert.Contains(problems, static p => p.StartsWith($"sample.json description: {MaxLength + 1} characters", StringComparison.Ordinal));
    }

    private static IEnumerable<string> ProseProblems(JsonNode? node, string file, string path)
    {
        switch (node)
        {
            case JsonObject obj:
                foreach (var (key, child) in obj)
                {
                    var childPath = path.Length == 0 ? key : $"{path}.{key}";
                    if (ProseKeys.Contains(key, StringComparer.Ordinal) && child is JsonValue value && value.TryGetValue<string>(out var text))
                    {
                        if (text.Contains('\n') || text.Contains('\r'))
                        {
                            yield return $"{file} {childPath}: a line break";
                        }

                        if (text.Length > MaxLength)
                        {
                            yield return $"{file} {childPath}: {text.Length} characters (over {MaxLength})";
                        }
                    }

                    foreach (var problem in ProseProblems(child, file, childPath))
                    {
                        yield return problem;
                    }
                }

                break;
            case JsonArray array:
                for (var i = 0; i < array.Count; i++)
                {
                    foreach (var problem in ProseProblems(array[i], file, $"{path}[{i}]"))
                    {
                        yield return problem;
                    }
                }

                break;
        }
    }
}
