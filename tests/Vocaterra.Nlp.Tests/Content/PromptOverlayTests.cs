using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Vocaterra.Nlp.Core.Determinism;

namespace Vocaterra.Nlp.Content.Tests;

/// <summary>
/// Composition by id (CL10, M123, ADR 0013): a prompt put together from two files, its structure and its text, by an overlay prompts file. The composed prompt
/// has no hash of its own; each file keeps its own under its own virtual path. A member given twice, an overlay without a prompt and an overlay of an overlay's
/// prompt are refused, with the files named.
/// </summary>
public sealed class PromptOverlayTests
{
    private const string Base = """{ "defaults": { "mode": "Constrained", "difficulty": "Beginner", "answerSetId": "yes-no", "allowedIntentIds": ["confirm"] }, "prompts": [ { "promptId": "p1", "slotGrammarIds": [], "agentId": null }, { "promptId": "p2", "slotGrammarIds": [], "agentId": null, "text": "Ya tiene texto." } ] }""";

    private static List<(string Path, PromptFile File)> Read(params (string Path, string Json)[] files)
    {
        return [.. files.Select(static file => (file.Path, PromptShorthand.Read(file.Json)))];
    }

    private static List<string> Compose(List<(string Path, PromptFile File)> read)
    {
        var problems = new List<string>();
        PromptShorthand.Compose(read, problems);
        return problems;
    }

    // ---- the composition itself

    [Fact]
    public void AnOverlayAddsItsMembersToThePromptOfTheSameId_BeforeTheDefaultsApply()
    {
        var read = Read(("prompts/a.json", Base), ("prompts/text.json", """{ "overlay": true, "prompts": [ { "promptId": "p1", "text": "Hola" } ] }"""));

        var problems = Compose(read);
        var prompts = PromptShorthand.ExpandEntries(read[0].File);

        Assert.Empty(problems);
        Assert.Equal("Hola", prompts[0].Text);
        Assert.Equal("yes-no", prompts[0].AnswerSetId);
        Assert.Equal(["confirm"], prompts[0].AllowedIntentIds);
        Assert.Equal("Ya tiene texto.", prompts[1].Text);
    }

    [Fact]
    public void TheOrderOfTheFilesDoesNotChangeTheComposedPrompts()
    {
        var overlay = ("prompts/text.json", """{ "overlay": true, "prompts": [ { "promptId": "p1", "text": "Hola" } ] }""");

        var overlayFirst = Read(overlay, ("prompts/a.json", Base));
        var baseFirst = Read(("prompts/a.json", Base), overlay);
        Assert.Empty(Compose(overlayFirst));
        Assert.Empty(Compose(baseFirst));

        Assert.Equal(
            CanonicalJson.Serialize(PromptShorthand.ExpandEntries(overlayFirst[1].File).ToList()),
            CanonicalJson.Serialize(PromptShorthand.ExpandEntries(baseFirst[0].File).ToList()));
    }

    [Fact]
    public void AnOverlayMayAddAnyMemberTheStructureDoesNotGive()
    {
        var read = Read(
            ("prompts/a.json", """[ { "promptId": "p1", "mode": "Open", "difficulty": "Beginner", "answerSetId": "yes-no", "allowedIntentIds": [], "slotGrammarIds": [] } ]"""),
            ("prompts/b.json", """{ "overlay": true, "prompts": [ { "promptId": "p1", "agentId": "baker", "text": "Hola" } ] }"""));

        Assert.Empty(Compose(read));
        var prompt = Assert.Single(PromptShorthand.ExpandEntries(read[0].File));
        Assert.Equal(("baker", "Hola"), (prompt.AgentId, prompt.Text));
    }

    [Fact]
    public void AMemberGivenInBothLayersIsRefused_NamingBothFiles()
    {
        var read = Read(("prompts/a.json", Base), ("prompts/text.json", """{ "overlay": true, "prompts": [ { "promptId": "p2", "text": "Otra vez" } ] }"""));

        var problem = Assert.Single(Compose(read));

        Assert.Equal("prompts/text.json: prompt 'p2' gives 'text' twice: it is also in prompts/a.json.", problem);
    }

    [Fact]
    public void AnOverlayWhosePromptNoFileDefinesIsRefused()
    {
        var read = Read(("prompts/a.json", Base), ("prompts/text.json", """{ "overlay": true, "prompts": [ { "promptId": "nope", "text": "x" } ] }"""));

        var problem = Assert.Single(Compose(read));

        Assert.Equal("prompts/text.json: overlay prompt 'nope' has no prompt to add to: no other prompts file defines it.", problem);
    }

    [Fact]
    public void APromptOverlaidTwiceIsRefused()
    {
        var read = Read(
            ("prompts/a.json", Base),
            ("prompts/t1.json", """{ "overlay": true, "prompts": [ { "promptId": "p1", "text": "uno" } ] }"""),
            ("prompts/t2.json", """{ "overlay": true, "prompts": [ { "promptId": "p1", "agentId": "baker" } ] }"""));

        var problem = Assert.Single(Compose(read));

        Assert.Equal("prompts/t2.json: prompt 'p1' is already overlaid by prompts/t1.json.", problem);
    }

    [Theory]
    [InlineData("""{ "overlay": true, "defaults": { "mode": "Open" }, "prompts": [ { "promptId": "p1" } ] }""", "takes no 'defaults'")]
    [InlineData("""{ "overlay": true, "prompts": [ { "text": "no id" } ] }""", "needs a promptId")]
    [InlineData("""{ "overlay": true, "prompts": [ { "promptId": "p1", "defaults": false } ] }""", "'defaults' has no meaning")]
    [InlineData("""{ "overlay": "yes", "prompts": [] }""", "'overlay' must be true or false")]
    [InlineData("""{ "overlay": true }""", "needs a 'prompts' array")]
    [InlineData("""{ "overlays": true, "prompts": [] }""", "unknown key 'overlays'")]
    public void AMalformedOverlayFileIsRefused(string json, string reason)
    {
        var ex = Assert.Throws<JsonException>(() => PromptShorthand.Read(json));

        Assert.Contains(reason, ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AnOverlayFileAloneDoesNotExpand_AndAFileWithoutTheKeyIsTodaysFile()
    {
        Assert.Throws<JsonException>(() => PromptShorthand.Expand("""{ "overlay": true, "prompts": [ { "promptId": "p1", "text": "x" } ] }"""));
        Assert.False(PromptShorthand.Read(Base).Overlay);
        Assert.False(PromptShorthand.Read("[]").Overlay);
        Assert.Equal(2, PromptShorthand.Expand(Base).Count);
    }

    // ---- through the loader and a layout

    // The real prompts as two flat virtual files: the structure of every prompt, and the text of those that have one as an overlay.
    private static void SplitStructureAndText(TempBundle copy)
    {
        var prompts = TestSupport.Bundle.Prompts.Values.ToList();
        var structure = JsonNode.Parse(PromptShorthand.Convert(prompts, null))!.AsArray();
        var text = new JsonArray();
        foreach (var node in structure)
        {
            var entry = node!.AsObject();
            if (entry["text"] is { } value)
            {
                entry.Remove("text");
                text.Add(new JsonObject { ["promptId"] = entry["promptId"]!.GetValue<string>(), ["text"] = value });
            }
        }

        Assert.NotEmpty(text);
        copy.Write("prompts/prompts.json", structure.ToJsonString());
        CatalogLoaderTests.AddFile(copy, "prompts/prompts-text.json", new JsonObject { ["overlay"] = true, ["prompts"] = text }.ToJsonString());
        copy.Rehash();
    }

    [Fact]
    public void TheRealPromptsSplitIntoStructureAndText_LoadToTheSamePrompts_AndEachFileKeepsItsOwnHash()
    {
        using var copy = new TempBundle();
        SplitStructureAndText(copy);

        var loaded = copy.Load(verifyHashes: true);

        Assert.Equal(CatalogLoaderTests.Snapshot(TestSupport.Bundle), CatalogLoaderTests.Snapshot(loaded));
        Assert.Equal(TestSupport.Bundle.Prompts.Values.Count(static prompt => prompt.Text is not null), loaded.Prompts.Values.Count(static prompt => prompt.Text is not null));
        Assert.Contains(loaded.Manifest.Files, static file => file.Path == "prompts/prompts-text.json");
        Assert.False(loaded.TryReadHostFile("prompts/prompts-text.json", out _), "an overlay file is loader-owned");
        var overlay = loaded.Manifest.Files.Single(static file => file.Path == "prompts/prompts-text.json");
        Assert.Equal(ContentFiles.Digest("prompts/prompts-text.json", File.ReadAllBytes(copy.PathOf("prompts/prompts-text.json"))), overlay);
    }

    [Fact]
    public void TheStructureInOneLayerAndTheTextInAnother_ComposeThroughALayout_WithTheHashOfTheFlatFiles()
    {
        using var copy = new TempBundle();
        SplitStructureAndText(copy);
        var flat = copy.Load(verifyHashes: true);

        // One structure file per agent in the game layer, one overlay per agent in the course; the flat pair is replaced.
        var structure = JsonNode.Parse(copy.Read("prompts/prompts.json"))!.AsArray();
        var overlay = JsonNode.Parse(copy.Read("prompts/prompts-text.json"))!["prompts"]!.AsArray();
        var owners = flat.Prompts.Values.ToDictionary(static prompt => prompt.PromptId, static prompt => prompt.AgentId ?? "shared", StringComparer.Ordinal);
        var structureBy = new SortedDictionary<string, JsonArray>(StringComparer.Ordinal);
        var textBy = new SortedDictionary<string, JsonArray>(StringComparer.Ordinal);
        foreach (var node in structure.ToList())
        {
            structure.Remove(node);
            var owner = owners[node!["promptId"]!.GetValue<string>()];
            (structureBy.TryGetValue(owner, out var list) ? list : structureBy[owner] = new JsonArray()).Add(node);
        }

        foreach (var node in overlay.ToList())
        {
            overlay.Remove(node);
            var owner = owners[node!["promptId"]!.GetValue<string>()];
            (textBy.TryGetValue(owner, out var list) ? list : textBy[owner] = new JsonArray()).Add(node);
        }

        copy.Delete("prompts/prompts.json");
        copy.Delete("prompts/prompts-text.json");
        foreach (var (owner, list) in structureBy)
        {
            copy.Write($"prompts/{owner}.json", list.ToJsonString());
        }

        foreach (var (owner, list) in textBy)
        {
            copy.Write($"prompts/{owner}-text.json", new JsonObject { ["overlay"] = true, ["prompts"] = list }.ToJsonString());
        }

        copy.EditJson("provenance.json", root =>
        {
            var items = root["items"]!.AsArray();
            foreach (var gone in items.Where(static item => item!["path"]!.GetValue<string>() is "prompts/prompts.json" or "prompts/prompts-text.json").ToList())
            {
                items.Remove(gone);
            }

            foreach (var path in structureBy.Keys.Select(static owner => $"prompts/{owner}.json").Concat(textBy.Keys.Select(static owner => $"prompts/{owner}-text.json")))
            {
                items.Add(new JsonObject { ["path"] = path, ["generatedBy"] = "hand-authored", ["approvedBy"] = null, ["approvedOn"] = null });
            }
        });
        var split = copy.Rehash();
        Assert.NotEqual(flat.ContentHash, split.BundleHash);

        // The prompts' files move into the layers; the rest of the copy is layered as before.
        foreach (var owner in structureBy.Keys)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(copy.PathOf($"layers/game/npcs/{owner}/prompts.json"))!);
            File.Move(copy.PathOf($"prompts/{owner}.json"), copy.PathOf($"layers/game/npcs/{owner}/prompts.json"));
        }

        foreach (var owner in textBy.Keys)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(copy.PathOf($"layers/languages/es/npcs/{owner}/prompts.json"))!);
            File.Move(copy.PathOf($"prompts/{owner}-text.json"), copy.PathOf($"layers/languages/es/npcs/{owner}/prompts.json"));
        }

        Directory.Delete(copy.PathOf("prompts"));
        var layered = BundleSourceProofTests.Layer(copy);
        var layout = new LayoutFile([.. layered.Mappings, new LayoutMapping("prompts/{id}.json", "layers/game/npcs/{id}/prompts.json"), new LayoutMapping("prompts/{id}-text.json", "layers/languages/es/npcs/{id}/prompts.json")]);
        File.WriteAllText(copy.PathOf(LayoutFile.FileName), layout.ToJson(), new UTF8Encoding(false));

        var source = LayoutSource.Open(copy.PathOf(LayoutFile.FileName));
        var loaded = SpanishContent.Load(source, new ContentLoadOptions { VerifyHashes = true });

        Assert.Equal(split.BundleHash, loaded.ContentHash);
        Assert.Equal(CatalogLoaderTests.Snapshot(TestSupport.Bundle), CatalogLoaderTests.Snapshot(loaded));
        Assert.Equal("layers/languages/es/npcs/baker/prompts.json", source.PhysicalName("prompts/baker-text.json"));
        Assert.Equal("layers/game/npcs/baker/prompts.json", source.PhysicalName("prompts/baker.json"));
    }

    [Fact]
    public void ATextGivenInBothLayersIsRefusedByTheLoader_NamingBothPhysicalFiles()
    {
        using var copy = new TempBundle();
        CatalogLoaderTests.AddFile(copy, "prompts/prompts-text.json", """{ "overlay": true, "prompts": [ { "promptId": "guide.open", "text": "Otra vez" } ] }""");
        copy.Rehash();

        var problems = Assert.Throws<ContentValidationException>(() => copy.Load(verifyHashes: true)).Problems;

        Assert.Contains("prompts/prompts-text.json: prompt 'guide.open' gives 'text' twice: it is also in prompts/prompts.json.", problems);
    }

    [Fact]
    public void AnOverlayWithoutAPromptIsRefusedByTheLoader()
    {
        using var copy = new TempBundle();
        CatalogLoaderTests.AddFile(copy, "prompts/prompts-text.json", """{ "overlay": true, "prompts": [ { "promptId": "no-such-prompt", "text": "x" } ] }""");
        copy.Rehash();

        var problems = Assert.Throws<ContentValidationException>(() => copy.Load(verifyHashes: true)).Problems;

        Assert.Contains("prompts/prompts-text.json: overlay prompt 'no-such-prompt' has no prompt to add to: no other prompts file defines it.", problems);
    }

    [Fact]
    public void AFileWithoutTheOverlayKeyThatRepeatsAPromptIsStillRefused()
    {
        using var copy = new TempBundle();
        CatalogLoaderTests.AddFile(copy, "prompts/prompts-more.json", """[ { "promptId": "guide.open", "answerSetId": "yes-no", "allowedIntentIds": [], "slotGrammarIds": [] } ]""");
        copy.Rehash();

        var problems = Assert.Throws<ContentValidationException>(() => copy.Load(verifyHashes: true)).Problems;

        Assert.Contains(problems, static problem => problem.Contains("promptId 'guide.open' is already defined in prompts/prompts", StringComparison.Ordinal));
    }
}
