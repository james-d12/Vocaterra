using System.Text.Json.Nodes;
using Vocaterra.Nlp.Core.Determinism;
using Vocaterra.Nlp.Core.Prompts;

namespace Vocaterra.Nlp.Content.Tests;

/// <summary>
/// Read-only over the real bundle <c>content/game-v1</c>: the dialogue, answer-set and prompt files as committed expand, through the shorthand readers alone,
/// to the catalogs the loader gives (as canonical JSON). And the real dialogue and intent files, split into several files per kind in a temporary copy, load to
/// the same catalogs.
/// </summary>
public class CatalogProofTests
{
    private static readonly ContentBundle Bundle = TestSupport.Bundle;

    private static string Canon(IEnumerable<PromptSpec> prompts)
    {
        return CanonicalJson.Serialize(prompts.OrderBy(static prompt => prompt.PromptId, StringComparer.Ordinal).ToList());
    }

    [Fact]
    public void TheCommittedDialogueExpandsToTheLoadedCatalog()
    {
        var text = File.ReadAllText(Path.Combine(TestSupport.BundleDir, "dialogue", "dialogue.json"));

        Assert.Equal(Bundle.Dialogue.ToJson(), DialogueShorthand.Expand(text).ToJson());
    }

    [Fact]
    public void EveryCommittedAnswerSetExpandsToTheLoadedSet()
    {
        var sharedFolder = Path.Combine(TestSupport.BundleDir, "answer-sets", "shared");
        var lists = Directory.GetFiles(sharedFolder, "*.json")
            .ToDictionary(static path => Path.GetFileNameWithoutExtension(path), File.ReadAllText, StringComparer.Ordinal);
        foreach (var set in Bundle.AnswerSets.Values)
        {
            var path = $"answer-sets/{set.AnswerSetId}.json";
            var text = File.ReadAllText(Path.Combine(TestSupport.BundleDir, path.Replace('/', Path.DirectorySeparatorChar)));

            Assert.Equal(set.ToJson(), AnswerSetShorthand.Expand(text, lists, path).ToJson());
        }
    }

    [Fact]
    public void TheCommittedPromptsExpandToTheLoadedPrompts()
    {
        var prompts = Bundle.Prompts.Values.ToList();
        var text = File.ReadAllText(Path.Combine(TestSupport.BundleDir, "prompts", "prompts.json"));

        Assert.Equal(Canon(prompts), Canon(PromptShorthand.Expand(text)));
    }

    [Fact]
    public void TheRealFilesSplitIntoSeveralFilesPerKind_AndLoadToTheSameCatalogs()
    {
        using var copy = new TempBundle();

        // dialogue: three files, the committed pools divided among them
        var pools = JsonNode.Parse(File.ReadAllText(Path.Combine(TestSupport.BundleDir, "dialogue", "dialogue.json")))!["pools"]!.AsObject();
        var dialogue = new[] { new JsonObject(), new JsonObject(), new JsonObject() };
        var index = 0;
        foreach (var key in pools.Select(static pair => pair.Key).ToList())
        {
            var node = pools[key];
            pools.Remove(key);
            dialogue[index++ % 3][key] = node;
        }

        copy.Write("dialogue/dialogue.json", new JsonObject { ["pools"] = dialogue[0] }.ToJsonString());
        CatalogLoaderTests.AddFile(copy, "dialogue/pools-b.json", new JsonObject { ["pools"] = dialogue[1] }.ToJsonString());
        CatalogLoaderTests.AddFile(copy, "dialogue/pools-c.json", new JsonObject { ["pools"] = dialogue[2] }.ToJsonString());

        // prompts: two files of the long form (the array), the prompts divided between them
        var prompts = Bundle.Prompts.Values.ToList();
        copy.Write("prompts/prompts.json", CanonicalJson.Serialize(prompts.Take(30).ToList()));
        CatalogLoaderTests.AddFile(copy, "prompts/prompts-b.json", CanonicalJson.Serialize(prompts.Skip(30).ToList()));

        // intents: three files
        var intents = JsonNode.Parse(copy.Read("intents/intents.json"))!["intents"]!.AsArray();
        var parts = new[] { new JsonArray(), new JsonArray(), new JsonArray() };
        var at = 0;
        foreach (var intent in intents.ToList())
        {
            intents.Remove(intent);
            parts[at++ % 3].Add(intent);
        }

        copy.Write("intents/intents.json", new JsonObject { ["schemaVersion"] = 1, ["intents"] = parts[0] }.ToJsonString());
        CatalogLoaderTests.AddFile(copy, "intents/intents-b.json", new JsonObject { ["schemaVersion"] = 1, ["intents"] = parts[1] }.ToJsonString());
        CatalogLoaderTests.AddFile(copy, "intents/intents-c.json", new JsonObject { ["schemaVersion"] = 1, ["intents"] = parts[2] }.ToJsonString());

        copy.Rehash();
        var loaded = copy.Load(verifyHashes: true);

        Assert.Equal(CatalogLoaderTests.Snapshot(Bundle), CatalogLoaderTests.Snapshot(loaded));
        Assert.Equal(Bundle.Dialogue.ToJson(), loaded.Dialogue.ToJson());
        Assert.Equal(Bundle.Intents.ToJson(), loaded.Intents.ToJson());
    }

    [Fact]
    public void TheOrderOfTheFilesOfAKindDoesNotChangeTheCatalogs()
    {
        using var forward = new TempBundle();
        using var backward = new TempBundle();
        foreach (var (copy, names) in new[] { (forward, new[] { "a", "z" }), (backward, new[] { "z", "a" }) })
        {
            var intents = JsonNode.Parse(copy.Read("intents/intents.json"))!["intents"]!.AsArray();
            var half = new JsonArray();
            var rest = new JsonArray();
            var total = intents.Count;
            foreach (var intent in intents.ToList())
            {
                intents.Remove(intent);
                (half.Count < total / 2 ? half : rest).Add(intent);
            }

            copy.Write("intents/intents.json", new JsonObject { ["schemaVersion"] = 1, ["intents"] = half }.ToJsonString());
            CatalogLoaderTests.AddFile(copy, $"intents/{names[0]}-rest.json", new JsonObject { ["schemaVersion"] = 1, ["intents"] = rest }.ToJsonString());
        }

        Assert.Equal(CatalogLoaderTests.Snapshot(forward.Load()), CatalogLoaderTests.Snapshot(backward.Load()));
    }
}
