using System.Text.Json.Nodes;
using Vocaterra.Nlp.Core.Determinism;
using Vocaterra.Nlp.Core.Prompts;
using Vocaterra.Nlp.Language.Matching;
using Xunit.Abstractions;

namespace Vocaterra.Nlp.Content.Tests;

/// <summary>
/// CL03's proof (M110), over the real bundle <c>content/game-v1</c>, read-only: the dialogue, answer-set, prompt and intent catalogs the loader gives today are,
/// as canonical JSON, the ones it gives after <c>Convert</c> and the loader's expansion, (a) with nothing shared and (b) with the «ayuda» and «no sé» answers as a
/// shared list and the prompts' common values as <c>defaults</c>, both built here so that the include and defaults paths run on real data. And the real files, split
/// into several files per kind in a temporary copy, load to the same catalogs (the agents too, whose derived pools and action defaults read the dialogue).
/// </summary>
public class CatalogProofTests(ITestOutputHelper output)
{
    private static readonly ContentBundle Bundle = TestSupport.Bundle;

    private static readonly PromptDefaults Defaults = new(RecognitionMode.Constrained, Difficulty.Beginner, AllowedIntentIds: ["ask_help", "dont_know"], SlotGrammarIds: []);

    // The two answers every set repeats: the most common reading of each.
    private static SharedAnswerList HelpAndDontKnow()
    {
        Answer Most(string canonical)
        {
            return Bundle.AnswerSets.Values.SelectMany(static set => set.Answers).Where(answer => answer.Canonical == canonical)
                .GroupBy(static answer => answer.AnswerId + "|" + string.Join(",", answer.Aliases)).OrderByDescending(static group => group.Count()).First().First() with
            { Dialects = [] };
        }

        return new SharedAnswerList("help-and-dont-know", [Most("ayuda"), Most("no sé")]);
    }

    private static string ListText(SharedAnswerList list)
    {
        var answers = new JsonArray();
        foreach (var answer in list.Answers)
        {
            var node = new JsonObject { ["answerId"] = answer.AnswerId, ["canonical"] = answer.Canonical, ["aliases"] = ShorthandJson.StringArray(answer.Aliases) };
            answers.Add(node);
        }

        return new JsonObject { ["listId"] = list.ListId, ["answers"] = answers }.ToJsonString();
    }

    private static string Canon(IEnumerable<PromptSpec> prompts)
    {
        return CanonicalJson.Serialize(prompts.ToList());
    }

    private static int Count(JsonNode? node, string key)
    {
        return node switch
        {
            JsonObject obj => obj.Sum(pair => (pair.Key == key ? 1 : 0) + Count(pair.Value, key)),
            JsonArray array => array.Sum(element => Count(element, key)),
            _ => 0,
        };
    }

    [Fact]
    public void TheDialogueLoadsToTheSameCatalog_AfterConvertAndExpand()
    {
        var text = DialogueShorthand.Convert(Bundle.Dialogue);

        var again = DialogueShorthand.Expand(text);

        Assert.Equal(Bundle.Dialogue.ToJson(), again.ToJson());
        var longForm = JsonNode.Parse(Bundle.Dialogue.ToJson())!;
        var shorthand = JsonNode.Parse(text)!;
        var lineIds = Count(longForm, "lineId") - Count(shorthand, "lineId");
        var poolIds = Count(longForm, "poolId") - Count(shorthand, "poolId");
        output.WriteLine($"dialogue: {lineIds} of {Count(longForm, "lineId")} lineId and {poolIds} of {Count(longForm, "poolId")} poolId left out");
        Assert.Equal(Bundle.Dialogue.Pools.Values.Sum(static pool => pool.Variants.Count), lineIds);
        Assert.Equal(Bundle.Dialogue.Count, poolIds);
    }

    [Fact]
    public void EveryAnswerSetLoadsToTheSameSet_WithNothingShared_AndWithTheHelpAndDontKnowAnswersAsAList()
    {
        var list = HelpAndDontKnow();
        var lists = new Dictionary<string, string> { [list.ListId] = ListText(list) };
        var included = 0;
        var answersSaved = 0;
        var dialectLists = 0;
        foreach (var set in Bundle.AnswerSets.Values)
        {
            var path = $"answer-sets/{set.AnswerSetId}.json";
            var plain = AnswerSetShorthand.Convert(set, []);
            Assert.Equal(set.ToJson(), AnswerSetShorthand.Expand(plain, new Dictionary<string, string>(), path).ToJson());

            var shared = AnswerSetShorthand.Convert(set, [list]);
            Assert.Equal(set.ToJson(), AnswerSetShorthand.Expand(shared, lists, path).ToJson());
            var root = JsonNode.Parse(shared)!;
            var includes = root["answers"]!.AsArray().Count(static node => node!["include"] is not null);
            included += includes;
            answersSaved += includes * list.Answers.Count;
            dialectLists += Count(JsonNode.Parse(set.ToJson()), "dialects") - Count(root, "dialects");
        }

        output.WriteLine($"answer sets: {Bundle.AnswerSets.Count}; {included} includes of the shared list ({answersSaved} answers written once instead of per set); {dialectLists} dialect lists left out");
        Assert.True(included >= 60, $"only {included} sets could include the list");
    }

    [Fact]
    public void ThePromptsLoadToTheSamePrompts_WithNoDefaults_AndWithTheCommonValuesAsDefaults()
    {
        var prompts = Bundle.Prompts.Values.ToList();

        var plain = PromptShorthand.Convert(prompts, null);
        var withDefaults = PromptShorthand.Convert(prompts, Defaults);

        Assert.Equal(Canon(prompts), Canon(PromptShorthand.Expand(plain)));
        Assert.Equal(Canon(prompts), Canon(PromptShorthand.Expand(withDefaults)));
        var written = JsonNode.Parse(withDefaults)!["prompts"]!.AsArray();
        var original = JsonNode.Parse(plain)!.AsArray();
        var difficulty = Count(original, "difficulty") - Count(written, "difficulty");
        var slots = Count(original, "slotGrammarIds") - Count(written, "slotGrammarIds");
        var modes = Count(original, "mode") - Count(written, "mode");
        var entries = original.Sum(static node => node!["allowedIntentIds"]!.AsArray().Count) - written.Sum(static node => node!["allowedIntentIds"]?.AsArray().Count ?? 0);
        var optedOut = Count(written, "defaults");
        output.WriteLine($"prompts: {prompts.Count}; left out: {difficulty} difficulty, {modes} mode, {slots} slotGrammarIds, {entries} allowedIntentIds entries; {optedOut} prompts opted out");
        Assert.Equal(prompts.Count, difficulty);
        Assert.Equal(prompts.Count, slots);
        Assert.Equal(0, optedOut);
        Assert.True(entries >= 2 * 50, $"only {entries} entries left out");
    }

    [Fact]
    public void TheRealFilesSplitIntoSeveralFilesPerKind_AndWrittenInTheShorthand_LoadToTheSameCatalogs()
    {
        using var copy = new TempBundle();
        var list = HelpAndDontKnow();

        // dialogue: three files of the shorthand
        var pools = JsonNode.Parse(DialogueShorthand.Convert(Bundle.Dialogue))!["pools"]!.AsObject();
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

        // prompts: two files, the defaults written in each
        var prompts = Bundle.Prompts.Values.ToList();
        copy.Write("prompts/prompts.json", PromptShorthand.Convert(prompts.Take(30).ToList(), Defaults));
        CatalogLoaderTests.AddFile(copy, "prompts/prompts-b.json", PromptShorthand.Convert(prompts.Skip(30).ToList(), Defaults));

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

        // answer sets: the shorthand, with the shared list
        CatalogLoaderTests.AddFile(copy, "answer-sets/shared/" + list.ListId + ".json", ListText(list));
        foreach (var set in Bundle.AnswerSets.Values)
        {
            copy.Write($"answer-sets/{set.AnswerSetId}.json", AnswerSetShorthand.Convert(set, [list]));
        }

        copy.Rehash();
        var loaded = copy.Load(verifyHashes: true);

        Assert.Equal(CatalogLoaderTests.Snapshot(Bundle), CatalogLoaderTests.Snapshot(loaded));
        Assert.Equal(Bundle.Dialogue.ToJson(), loaded.Dialogue.ToJson());
        Assert.Equal(Bundle.Intents.ToJson(), loaded.Intents.ToJson());
        output.WriteLine($"split copy: {loaded.Manifest.Files.Count(static file => file.Path.StartsWith("dialogue/", StringComparison.Ordinal))} dialogue, {loaded.Manifest.Files.Count(static file => file.Path.StartsWith("prompts/", StringComparison.Ordinal))} prompt and {loaded.Manifest.Files.Count(static file => file.Path.StartsWith("intents/", StringComparison.Ordinal))} intent files");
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
