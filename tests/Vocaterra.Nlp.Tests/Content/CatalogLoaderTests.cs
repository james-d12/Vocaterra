using System.Text.Json.Nodes;
using Vocaterra.Nlp.Core.Determinism;

namespace Vocaterra.Nlp.Content.Tests;

/// <summary>
/// CL03 (M121): the loader reads several files per kind (intents, prompts, dialogue), shared answer lists and the action default; a copy of the real bundle is
/// edited. Each form has a test, each refusal has a test naming the file the author must look at.
/// </summary>
public class CatalogLoaderTests
{
    /// <summary>Everything the core loads from the catalogs and agents, as canonical JSON, in an order that does not depend on the files.</summary>
    internal static string Snapshot(ContentBundle bundle)
    {
        return string.Join(
            "\n",
            [
                bundle.Dialogue.ToJson(),
                bundle.Intents.ToJson(),
                CanonicalJson.Serialize(bundle.Prompts.Values.ToList()),
                .. bundle.AnswerSets.Values.Select(static set => set.ToJson()),
                .. bundle.Agents.Values.Select(static agent => CanonicalJson.Serialize(agent.Definition with { VariantPools = agent.Definition.VariantPools?.OrderBy(static pool => pool.Id, StringComparer.Ordinal).ToList() })),
            ]);
    }

    /// <summary>The prompts of a prompts file: the array, or the object's <c>prompts</c> (CL08 gave the bundle's file its <c>defaults</c> object).</summary>
    internal static JsonArray PromptArray(JsonNode root) => root is JsonObject file ? file["prompts"]!.AsArray() : root.AsArray();

    internal static void AddFile(TempBundle bundle, string path, string text)
    {
        bundle.Write(path, text);
        bundle.EditJson(
            "provenance.json",
            root => root["items"]!.AsArray().Add(new JsonObject { ["path"] = path, ["generatedBy"] = "hand-authored", ["approvedBy"] = null, ["approvedOn"] = null }));
    }

    private static string[] Problems(TempBundle bundle)
    {
        return Assert.Throws<ContentValidationException>(() => bundle.Load()).Problems.ToArray();
    }

    private static string Today => Snapshot(TestSupport.Bundle);

    private static string PoolsFile(JsonObject pools)
    {
        return new JsonObject { ["pools"] = pools }.ToJsonString();
    }

    // Moves the pools whose key starts with the prefix out of dialogue/dialogue.json into the file.
    private static void MovePools(TempBundle bundle, string prefix, string file)
    {
        var moved = new JsonObject();
        bundle.EditJson(
            "dialogue/dialogue.json",
            root =>
            {
                var pools = root["pools"]!.AsObject();
                foreach (var key in pools.Select(static pair => pair.Key).Where(key => key.StartsWith(prefix, StringComparison.Ordinal)).ToList())
                {
                    var node = pools[key];
                    pools.Remove(key);
                    moved[key] = node;
                }
            });
        Assert.NotEmpty(moved);
        AddFile(bundle, file, PoolsFile(moved));
    }

    private static string FirstPoolKey(string prefix)
    {
        return TestSupport.Bundle.Dialogue.Pools.Keys.First(key => key.StartsWith(prefix, StringComparison.Ordinal));
    }

    // ---- dialogue

    [Theory]
    [InlineData("dialogue/aaa-feedback.json")]
    [InlineData("dialogue/zzz-feedback.json")]
    public void TheDialoguePoolsOfSeveralFilesAreOneCatalog_WhateverTheNamesOrderOfTheFiles(string file)
    {
        using var bundle = new TempBundle();
        MovePools(bundle, "feedback.", file);
        bundle.Rehash();

        var loaded = bundle.Load(verifyHashes: true);

        Assert.Equal(Today, Snapshot(loaded));
        Assert.False(loaded.TryReadHostFile(file, out _), "a dialogue file is loader-owned, not a host file");
        Assert.Contains(loaded.Manifest.Files, entry => entry.Path == file);
    }

    [Fact]
    public void APoolKeyTwoFilesBothDefineIsRefused_NamingBothFiles()
    {
        using var bundle = new TempBundle();
        var key = FirstPoolKey("feedback.");
        var pool = TestSupport.Bundle.Dialogue.Pools[key];
        AddFile(bundle, "dialogue/extra.json", $$"""{ "pools": { "{{key}}": { "poolId": "{{pool.PoolId}}x", "variants": [ { "text": "otra" } ] } } }""");

        var problems = Problems(bundle);

        Assert.Contains($"dialogue/extra.json: pool '{key}' is already defined in dialogue/dialogue.json.", problems);
    }

    [Fact]
    public void APoolIdAndALineIdTwoFilesBothUseAreRefused_NamingBothFiles()
    {
        using var bundle = new TempBundle();
        var key = FirstPoolKey("feedback.");
        var pool = TestSupport.Bundle.Dialogue.Pools[key];
        AddFile(bundle, "dialogue/extra.json", $$"""{ "pools": { "another": { "poolId": "{{pool.PoolId}}", "variants": [ { "lineId": "{{pool.Variants[0].LineId}}", "text": "otra" } ] } } }""");

        var problems = Problems(bundle);

        Assert.Contains($"dialogue/extra.json: pool id '{pool.PoolId}' is already used in dialogue/dialogue.json.", problems);
        Assert.Contains($"dialogue/extra.json: line id '{pool.Variants[0].LineId}' is already used in dialogue/dialogue.json.", problems);
    }

    [Fact]
    public void ADamagedDialogueFileIsNamed_AndADefaultedLineIdTwiceInOneFileIsRefusedInThatFile()
    {
        using var bundle = new TempBundle();
        AddFile(bundle, "dialogue/extra.json", """{ "pools": { "odd": { "variants": [ { "lineId": "odd.2", "text": "a" }, { "text": "b" } ] } } }""");

        var problems = Problems(bundle);

        Assert.Contains(problems, static problem => problem.StartsWith("dialogue/extra.json: ", StringComparison.Ordinal) && problem.Contains("Duplicate line id 'odd.2'", StringComparison.Ordinal));
    }

    [Fact]
    public void ABundleWithNoDialogueFileIsRefusedAsBefore()
    {
        using var bundle = new TempBundle();
        bundle.Delete("dialogue/dialogue.json");

        Assert.Contains("dialogue/dialogue.json: required file is missing.", Problems(bundle));
    }

    // ---- prompts

    [Fact]
    public void ThePromptsOfSeveralFilesAreOneList()
    {
        using var bundle = new TempBundle();
        var moved = new JsonArray();
        JsonNode? defaults = null;
        bundle.EditJson(
            "prompts/prompts.json",
            root =>
            {
                // CL08: the file may be the object { defaults, prompts }; the moved prompts then keep the defaults of their new file, so they load the same.
                defaults = (root as JsonObject)?["defaults"]?.DeepClone();
                var array = PromptArray(root);
                while (array.Count > 40)
                {
                    var node = array[^1];
                    array.RemoveAt(array.Count - 1);
                    moved.Insert(0, node);
                }
            });
        AddFile(bundle, "prompts/aaa-more.json", defaults is null ? moved.ToJsonString() : new JsonObject { ["defaults"] = defaults, ["prompts"] = moved }.ToJsonString());

        Assert.Equal(Today, Snapshot(bundle.Load()));
    }

    [Fact]
    public void APromptTwoFilesBothDefineIsRefused_NamingBothFiles_AndOneFileTwiceIsRefusedInThatFile()
    {
        using var bundle = new TempBundle();
        var prompt = TestSupport.Bundle.Prompts.Values.First();
        AddFile(bundle, "prompts/zextra.json", CanonicalJson.Serialize(new[] { prompt }));

        Assert.Contains($"prompts/zextra.json: promptId '{prompt.PromptId}' is already defined in prompts/prompts.json.", Problems(bundle));

        bundle.Write("prompts/zextra.json", CanonicalJson.Serialize(new[] { prompt with { PromptId = "twice" }, prompt with { PromptId = "twice" } }));

        Assert.Contains("prompts/zextra.json: Duplicate promptId 'twice'.", Problems(bundle));
    }

    [Fact]
    public void ADefaultsObjectAppliesToThePromptsOfItsOwnFileOnly()
    {
        using var bundle = new TempBundle();
        var prompt = TestSupport.Bundle.Prompts.Values.First(static p => p.AgentId is not null);
        bundle.EditJson("prompts/prompts.json", root => PromptArray(root).Remove(PromptArray(root).Single(node => node!["promptId"]!.GetValue<string>() == prompt.PromptId)));
        var written = JsonNode.Parse(CanonicalJson.Serialize(prompt with { Difficulty = Core.Prompts.Difficulty.Intermediate }))!.AsObject();
        written.Remove("difficulty");
        AddFile(bundle, "prompts/more.json", new JsonObject { ["defaults"] = new JsonObject { ["difficulty"] = "Intermediate" }, ["prompts"] = new JsonArray(written) }.ToJsonString());

        var loaded = bundle.Load();

        Assert.Equal(Core.Prompts.Difficulty.Intermediate, loaded.Prompts[prompt.PromptId].Difficulty);
        Assert.Equal(Core.Prompts.Difficulty.Beginner, loaded.Prompts.Values.First(p => p.PromptId != prompt.PromptId).Difficulty);
    }

    [Fact]
    public void ADamagedPromptFileIsNamed()
    {
        using var bundle = new TempBundle();
        AddFile(bundle, "prompts/extra.json", """{ "defaults": { "bogus": 1 }, "prompts": [] }""");

        Assert.Contains(Problems(bundle), static problem => problem.StartsWith("prompts/extra.json: defaults has an unknown key 'bogus'", StringComparison.Ordinal));
    }

    // ---- intents

    private static void MoveIntents(TempBundle bundle, int count, string file)
    {
        var moved = new JsonArray();
        bundle.EditJson(
            "intents/intents.json",
            root =>
            {
                var array = root["intents"]!.AsArray();
                for (var i = 0; i < count; i++)
                {
                    var node = array[^1];
                    array.RemoveAt(array.Count - 1);
                    moved.Insert(0, node);
                }
            });
        AddFile(bundle, file, new JsonObject { ["schemaVersion"] = 1, ["intents"] = moved }.ToJsonString());
    }

    [Theory]
    [InlineData("intents/aaa-more.json")]
    [InlineData("intents/zzz-more.json")]
    public void TheIntentsOfSeveralFilesAreOneCatalog_WhateverTheNamesOrderOfTheFiles(string file)
    {
        using var bundle = new TempBundle();
        MoveIntents(bundle, 5, file);

        Assert.Equal(Today, Snapshot(bundle.Load()));
    }

    [Fact]
    public void AnIntentTwoFilesBothDefineIsRefused_NamingBothFiles()
    {
        using var bundle = new TempBundle();
        var intent = TestSupport.Bundle.Intents.Intents[0].Id.Value;
        AddFile(bundle, "intents/zextra.json", $$"""{ "schemaVersion": 1, "intents": [ { "intentId": "{{intent}}" } ] }""");

        Assert.Contains($"intents/zextra.json: intentId '{intent}' is already defined in intents/intents.json.", Problems(bundle));
    }

    [Fact]
    public void ADamagedIntentFileIsNamed_WhetherTheDamageIsInTheVersionOrInAnIntent()
    {
        using var bundle = new TempBundle();
        AddFile(bundle, "intents/extra.json", """{ "schemaVersion": 2, "intents": [] }""");

        Assert.Contains(Problems(bundle), static problem => problem.StartsWith("intents/extra.json: Unsupported intent catalog schemaVersion 2", StringComparison.Ordinal));

        bundle.Write("intents/extra.json", """{ "schemaVersion": 1, "intents": [ { "intentId": "extra_one", "slotGrammars": ["(("] } ] }""");

        Assert.Contains(Problems(bundle), static problem => problem.StartsWith("intents/extra.json: ", StringComparison.Ordinal));
    }

    [Fact]
    public void AnIntentTwiceInOneFileIsRefusedAmongSeveral()
    {
        using var bundle = new TempBundle();
        AddFile(bundle, "intents/extra.json", """{ "schemaVersion": 1, "intents": [ { "intentId": "extra_one", "slotGrammars": ["hola"] }, { "intentId": "extra_one", "slotGrammars": ["hola"] } ] }""");

        Assert.Contains(Problems(bundle), static problem => problem.StartsWith("intents/extra.json: Duplicate intentId 'extra_one'", StringComparison.Ordinal));
    }

    // ---- answer sets

    private const string Help = """{ "listId": "help", "answers": [ { "answerId": "help", "canonical": "ayuda", "aliases": ["ayuda por favor"] } ] }""";

    [Fact]
    public void ASharedListIsIncludedByName_IsNotAnAnswerSet_AndIsLoaderOwned()
    {
        using var bundle = new TempBundle();
        AddFile(bundle, "answer-sets/shared/extra-list.json", """{ "listId": "extra-list", "answers": [ { "answerId": "extra", "canonical": "extra" } ] }""");
        bundle.EditJson(
            "answer-sets/yes-no.json",
            root =>
            {
                root["dialects"] = new JsonArray("es-MX");
                var answers = root["answers"]!.AsArray();
                foreach (var answer in answers.OfType<JsonObject>())
                {
                    answer.Remove("dialects");
                }

                answers.Add(new JsonObject { ["include"] = "extra-list" });
            });
        bundle.Rehash();

        var loaded = bundle.Load(verifyHashes: true);

        Assert.DoesNotContain("extra-list", loaded.AnswerSets.Keys);
        Assert.Equal(TestSupport.Bundle.AnswerSets.Count, loaded.AnswerSets.Count);
        var answers = loaded.AnswerSets["yes-no"].Answers;
        Assert.Equal("extra", answers[^1].AnswerId);
        // The list's own answer, which writes no dialects, takes the including set's. (The answers of the migrated lists carry their own dialects, so only this one is checked.)
        Assert.All(answers.Where(static answer => answer.AnswerId == "extra"), static answer => Assert.Equal(["es-MX"], answer.Dialects));
        Assert.False(loaded.TryReadHostFile("answer-sets/shared/extra-list.json", out _));
    }

    [Fact]
    public void AnUnknownListACycleAndAListThatDoesNotMatchItsFileNameAreRefused_NamingTheFile()
    {
        using var bundle = new TempBundle();
        AddFile(bundle, "answer-sets/shared/a.json", """{ "listId": "a", "answers": [ { "include": "b" } ] }""");
        AddFile(bundle, "answer-sets/shared/b.json", """{ "listId": "b", "answers": [ { "include": "a" }, { "include": "missing" } ] }""");
        AddFile(bundle, "answer-sets/shared/c.json", """{ "listId": "other", "answers": [] }""");
        AddFile(bundle, "answer-sets/uses-missing.json", """{ "answerSetId": "uses-missing", "answers": [ { "include": "nope" } ] }""");

        var problems = Problems(bundle);

        Assert.Contains(problems, static problem => problem.StartsWith("answer-sets/shared/a.json:", StringComparison.Ordinal) && problem.Contains("include cycle a -> b -> a", StringComparison.Ordinal));
        Assert.Contains(problems, static problem => problem.StartsWith("answer-sets/shared/b.json:", StringComparison.Ordinal) && problem.Contains("unknown answer list 'missing'", StringComparison.Ordinal));
        Assert.Contains(problems, static problem => problem.StartsWith("answer-sets/shared/c.json: listId 'other' must equal the file name 'c'", StringComparison.Ordinal));
        Assert.Contains(problems, static problem => problem.StartsWith("answer-sets/uses-missing.json:", StringComparison.Ordinal) && problem.Contains("unknown answer list 'nope'", StringComparison.Ordinal));
    }

    [Fact]
    public void AnAnswerThatTheExpansionRepeatsIsRefused_NamingTheSetFile()
    {
        using var bundle = new TempBundle();
        AddFile(bundle, "answer-sets/shared/help.json", Help);
        AddFile(bundle, "answer-sets/twice.json", """{ "answerSetId": "twice", "answers": [ { "answerId": "help", "canonical": "socorro" }, { "include": "help" } ] }""");

        Assert.Contains(Problems(bundle), static problem => problem.StartsWith("answer-sets/twice.json: Duplicate answerId 'help'", StringComparison.Ordinal));
    }

    // M127: a file in a subfolder can share a stem with another file; each kind of file reports the pair instead of overwriting or throwing.
    [Fact]
    public void ASharedListWithTheSameFileNameInASubfolderIsRefused_NamingBothFiles()
    {
        using var bundle = new TempBundle();
        const string list = """{ "listId": "m127-list", "answers": [ { "answerId": "m127", "canonical": "uno" } ] }""";
        AddFile(bundle, "answer-sets/shared/m127-list.json", list);
        AddFile(bundle, "answer-sets/shared/nested/m127-list.json", list);

        var duplicate = Assert.Single(Problems(bundle), static problem => problem.Contains("listId 'm127-list' is already defined in", StringComparison.Ordinal));
        Assert.Contains("answer-sets/shared/m127-list.json", duplicate, StringComparison.Ordinal);
        Assert.Contains("answer-sets/shared/nested/m127-list.json", duplicate, StringComparison.Ordinal);
    }

    [Fact]
    public void AnAnswerSetWithTheSameFileNameInASubfolderIsRefused_NamingBothFiles()
    {
        using var bundle = new TempBundle();
        AddFile(bundle, "answer-sets/nested/yes-no.json", bundle.Read("answer-sets/yes-no.json"));

        var duplicate = Assert.Single(Problems(bundle), static problem => problem.Contains("answerSetId 'yes-no' is already defined in", StringComparison.Ordinal));
        Assert.Contains("answer-sets/yes-no.json", duplicate, StringComparison.Ordinal);
        Assert.Contains("answer-sets/nested/yes-no.json", duplicate, StringComparison.Ordinal);
    }

    [Fact]
    public void ABehaviourModuleWithTheSameFileNameInASubfolderIsRefused_NamingBothFiles()
    {
        using var bundle = new TempBundle();
        AddFile(bundle, "behaviours/nested/courtesy-closing.json", bundle.Read("behaviours/courtesy-closing.json"));

        var duplicate = Assert.Single(Problems(bundle), static problem => problem.Contains("moduleId 'courtesy-closing' is already defined in", StringComparison.Ordinal));
        Assert.Contains("behaviours/courtesy-closing.json", duplicate, StringComparison.Ordinal);
        Assert.Contains("behaviours/nested/courtesy-closing.json", duplicate, StringComparison.Ordinal);
    }

    // ---- the action default

    [Fact]
    public void AnAgentWhoseActionsLeaveOutVariantPoolIdLoadsToTheSameAgentWhenThePoolsExist()
    {
        using var bundle = new TempBundle();
        bundle.ExpandAgents();
        bundle.EditJson(
            "agents/baker.json",
            root =>
            {
                root.AsObject().Remove("variantPools"); // M129: the default applies only where the pools are derived
                foreach (var state in root["states"]!.AsArray())
                {
                    foreach (var transition in state!["transitions"]!.AsArray())
                    {
                        DropPoolIds(transition!["actions"]!.AsArray());
                    }

                    if (state["fallback"] is { } fallback)
                    {
                        DropPoolIds(fallback["actions"]!.AsArray());
                    }
                }
            });

        Assert.Equal(Today, Snapshot(bundle.Load()));
    }

    private static void DropPoolIds(JsonArray actions)
    {
        foreach (var action in actions.OfType<JsonObject>())
        {
            action.Remove("variantPoolId");
        }
    }
}
