using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Vocaterra.Nlp.Content;

namespace Vocaterra.Nlp.Testing;

/// <summary>
/// A writable copy of the repository's content bundle (<c>content/game-v1</c>) in a temporary directory; deleted on dispose. The copy never has
/// <c>speech/</c> (433 clips, 33 MB). By default it is the light copy: without the imported lexicon and its sidecar (and their provenance items), so
/// that a test which damages some other file loads a bundle of a few thousand lexicon entries in milliseconds instead of parsing the 40 000 imported
/// entries each time. A test about the imported lexicon asks for the full copy. Linked into every core test project that edits the bundle; one source
/// file, so the copy rules live in one place.
/// </summary>
internal sealed class TempBundle : IDisposable
{
    private const string SpeechFolder = "speech/";

    private readonly bool _rehash;

    private static readonly string[] ImportedFiles = ["lexicon/wiktionary-es.json", "lexicon/wiktionary-es.source.json"];

    /// <param name="full">Keep the imported lexicon and its sidecar (they are 4.7 MB and slow to parse, so most tests leave them out).</param>
    /// <param name="rehash">
    /// Rewrite <c>manifest.json</c> from the copied files. A test that loads the copy with the hashes verified needs it; a test that edits the copy and loads it
    /// without verification can pass <see langword="false"/> to keep the repository bundle's own manifest, and with it the bundle hash that the pipeline stamps on
    /// every result and every replay record.
    /// </param>
    public TempBundle(bool full = false, bool rehash = true)
    {
        _rehash = rehash;
        Directory = Path.Combine(Path.GetTempPath(), "vocaterra-content-tests-" + Guid.NewGuid().ToString("N"));
        CopyDirectory(GameBundleLocator.Directory, Directory, full ? [] : ImportedFiles);
        var provenance = PathOf("provenance.json");
        var kept = File.ReadAllLines(provenance).Where(line =>
            !line.Contains("\"" + SpeechFolder, StringComparison.Ordinal)
            && (full || !ImportedFiles.Any(file => line.Contains("\"" + file + "\"", StringComparison.Ordinal)))).ToList();

        // The speech items are the last ones of the list, so the last kept item may now end in a comma.
        var last = kept.FindLastIndex(line => line.TrimStart().StartsWith("{ \"path\"", StringComparison.Ordinal));
        kept[last] = kept[last].TrimEnd().TrimEnd(',');
        File.WriteAllText(provenance, string.Join('\n', kept) + "\n", new UTF8Encoding(false));
        if (rehash)
        {
            Rehash();
        }
    }

    public string Directory { get; }

    /// <summary>
    /// Writes a file that the loader reads and gives it a hand-authored provenance item, as the core requires of every bundle file (M122: an
    /// effects file is optional, but a present one needs its item). Use it for a file the test adds to the copy.
    /// </summary>
    public void WriteWithProvenance(string relative, string text)
    {
        Write(relative, text);
        var provenance = PathOf("provenance.json");
        var lines = File.ReadAllLines(provenance).ToList();
        if (!lines.Any(line => line.Contains("\"path\": \"" + relative + "\"", StringComparison.Ordinal)))
        {
            // The items are sorted by path (ordinal): the new one goes before the first item that sorts after it.
            var items = lines.Select((line, index) => (line, index)).Where(item => item.line.TrimStart().StartsWith("{ \"path\"", StringComparison.Ordinal)).ToList();
            var at = items.FirstOrDefault(item => string.CompareOrdinal(PathField(item.line), relative) > 0).line is null
                ? items[^1].index + 1
                : items.First(item => string.CompareOrdinal(PathField(item.line), relative) > 0).index;
            var item = $"    {{ \"path\": \"{relative}\", \"generatedBy\": \"hand-authored\", \"approvedBy\": null, \"approvedOn\": null }}";
            if (at > items[^1].index)
            {
                lines[items[^1].index] += ","; // the new last item: the old last item takes the comma
                item = item.TrimEnd(',');
            }
            else
            {
                item += ",";
            }

            lines.Insert(at, item);
            File.WriteAllText(provenance, string.Join('\n', lines) + "\n", new UTF8Encoding(false));
        }
    }

    private static string PathField(string item)
    {
        var start = item.IndexOf("\"path\": \"", StringComparison.Ordinal) + 9;
        return item[start..item.IndexOf('"', start)];
    }

    public string PathOf(string relative)
    {
        return Path.Combine(Directory, relative.Replace('/', Path.DirectorySeparatorChar));
    }

    public string Read(string relative)
    {
        return File.ReadAllText(PathOf(relative), Encoding.UTF8).Replace("\r\n", "\n", StringComparison.Ordinal);
    }

    public void Write(string relative, string text)
    {
        var path = PathOf(relative);
        System.IO.Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text, new UTF8Encoding(false));
    }

    public void Delete(string relative)
    {
        File.Delete(PathOf(relative));
    }

    /// <summary>Replaces the one occurrence of <paramref name="oldText"/> (line endings compared as LF).</summary>
    public void Edit(string relative, string oldText, string newText)
    {
        var text = Read(relative);
        var first = text.IndexOf(oldText, StringComparison.Ordinal);
        Assert.True(first >= 0, $"'{oldText}' not found in {relative}");
        Assert.True(text.IndexOf(oldText, first + 1, StringComparison.Ordinal) < 0, $"'{oldText}' occurs more than once in {relative}");
        Write(relative, text.Remove(first, oldText.Length).Insert(first, newText));
    }

    /// <summary>
    /// Edits a JSON file of the copy through its parsed tree, so the edit does not depend on the text layout of the file (and breaks only when the
    /// structure it names changes). The file is written back indented; run <see cref="Rehash"/> afterwards if the load verifies hashes.
    /// </summary>
    public void EditJson(string relative, Action<JsonNode> edit)
    {
        var node = JsonNode.Parse(Read(relative))!;
        edit(node);
        Write(relative, node.ToJsonString(new JsonSerializerOptions { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping }) + "\n");
    }

    /// <summary>
    /// Rewrites every agent file of the copy as long-form JSON (object actions, positional transitions, <c>variantPools</c> listed), the form a test that
    /// edits an agent through its parsed tree expects, whichever form the bundle's agents are in (the agent shorthand since CL07, or long form): the copy is
    /// loaded, and each agent's expanded definition is written back, a form the loader accepts. Call it before the test's other edits (the copy must load),
    /// then <see cref="EditJson"/> the agents. The behaviour modules stay in the copy, unused.
    /// </summary>
    /// <param name="dropModules">Also delete the behaviour modules and their provenance items (a test that walks the files of the copy should not reach a module no agent includes).</param>
    public void ExpandAgents(bool dropModules = false)
    {
        var bundle = Load();
        foreach (var file in System.IO.Directory.EnumerateFiles(PathOf("agents"), "*.json").ToList())
        {
            var agent = bundle.Agents[JsonNode.Parse(File.ReadAllText(file, Encoding.UTF8))!["agentId"]!.GetValue<string>()];
            File.WriteAllText(file, LongFormAgent(agent.Definition), new UTF8Encoding(false));
        }

        if (dropModules && System.IO.Directory.Exists(PathOf("behaviours")))
        {
            System.IO.Directory.Delete(PathOf("behaviours"), recursive: true);
            var kept = File.ReadAllLines(PathOf("provenance.json")).Where(static line => !line.Contains("\"behaviours/", StringComparison.Ordinal));
            File.WriteAllText(PathOf("provenance.json"), string.Join('\n', kept) + "\n", new UTF8Encoding(false));
        }

        if (_rehash)
        {
            Rehash();
        }
    }

    /// <summary>
    /// The long-form file text of an agent's definition: what the hand-written long form looked like. The serializer writes every unset optional field as
    /// <c>null</c>; those are left out (a host-event transition's empty <c>on</c> too; an explicit <c>null</c> stays only for a transition's <c>to</c> and an action's <c>variantPoolId</c>, which the long form
    /// wrote for a host-voiced pool and a state that stays), so a test or a fuzz walk that removes a field removes a field that was there.
    /// </summary>
    public static string LongFormAgent(Vocaterra.Nlp.Decision.ConversationAgents.AgentDefinition definition)
    {
        var node = JsonNode.Parse(Vocaterra.Nlp.Core.Determinism.CanonicalJson.Serialize(definition))!;
        DropNulls(node);
        return node.ToJsonString(new JsonSerializerOptions { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping }) + "\n";
    }

    private static void DropNulls(JsonNode? node)
    {
        switch (node)
        {
            case JsonObject obj:
                foreach (var key in obj.Select(static pair => pair.Key).ToList())
                {
                    if (obj[key] is null && key is not ("to" or "variantPoolId"))
                    {
                        obj.Remove(key);
                    }
                    else
                    {
                        DropNulls(obj[key]);
                    }
                }

                // A host-event transition's empty condition is what the loader gives one that writes none.
                if (obj["onHostEvent"] is not null && obj["on"] is JsonObject { Count: 0 })
                {
                    obj.Remove("on");
                }

                break;
            case JsonArray array:
                foreach (var item in array)
                {
                    DropNulls(item);
                }

                break;
        }
    }

    /// <summary>Appends a newline to the file: changes its bytes (so its hash) and nothing else.</summary>
    public void Touch(string relative)
    {
        Write(relative, Read(relative) + "\n");
    }

    /// <summary>Rewrites manifest.json from the files on disk, as the hash command does.</summary>
    public ContentManifest Rehash()
    {
        var manifest = ContentManifest.Compute(Directory);
        File.WriteAllText(PathOf(ContentPaths.Manifest), manifest.ToJson(), new UTF8Encoding(false));
        return manifest;
    }

    /// <summary>Loads the copy. By default the hashes are not verified, because the copy is usually edited and not rehashed.</summary>
    public ContentBundle Load(bool verifyHashes = false)
    {
        return SpanishContent.Load(Directory, new ContentLoadOptions { VerifyHashes = verifyHashes });
    }

    public void Dispose()
    {
        try
        {
            System.IO.Directory.Delete(Directory, recursive: true);
        }
        catch (IOException)
        {
            // A leftover temporary directory must not fail a test.
        }
    }

    private static void CopyDirectory(string source, string target, string[] skip, string relative = "")
    {
        System.IO.Directory.CreateDirectory(target);
        foreach (var file in System.IO.Directory.EnumerateFiles(source))
        {
            if (!skip.Contains(relative + Path.GetFileName(file), StringComparer.Ordinal))
            {
                File.Copy(file, Path.Combine(target, Path.GetFileName(file)));
            }
        }

        foreach (var directory in System.IO.Directory.EnumerateDirectories(source))
        {
            var name = Path.GetFileName(directory);
            if ((relative + name + "/") == SpeechFolder)
            {
                continue;
            }

            CopyDirectory(directory, Path.Combine(target, name), skip, relative + name + "/");
        }
    }
}
