using System.Text;
using System.Text.Json.Nodes;
using Vocaterra.Authoring.Migration;
using Vocaterra.Game.Core.Content;
using Vocaterra.Game.Core.Session;
using Vocaterra.Nlp.Content;
using Vocaterra.Nlp.Core.Determinism;
using Vocaterra.Nlp.Response.Templates;

namespace Vocaterra.Authoring.Tests;

/// <summary>
/// CL09's guard (content-layers-plan 4.2): <c>content migrate names</c> renames and merges without changing what is said. Two proofs: a small bundle in the old names
/// (five NPCs, a lesson, a shared family and an override) goes through the whole tool, and the committed bundle is the old one renamed by the map the tool wrote
/// (<c>Fixtures/names-before</c>: the old dialogue, glosses, agents, modules and recordings' checksums).
/// </summary>
public class NamesMigrationTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "vocaterra-names-" + Guid.NewGuid().ToString("N"));

    private const string Dir = "game-v1";

    private string Bundle => Path.Combine(_root, Dir);

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    private void Write(string relative, string text)
    {
        var path = Path.Combine(_root, relative.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text, new UTF8Encoding(false));
    }

    private string Read(string relative) => File.ReadAllText(Path.Combine(_root, relative.Replace('/', Path.DirectorySeparatorChar)), Encoding.UTF8);

    private static string Pool(params string[] texts) => "{ \"variants\": [ " + string.Join(", ", texts.Select(static t => "{ \"text\": \"" + t + "\" }")) + " ] }";

    // Guide, baker, shopkeeper (pool prefix "shop"), villager and innkeeper. "sun" is word for word the same for the first four and the innkeeper's is not; "greet" is each one's own.
    private void SmallBundle()
    {
        Write(Dir + "/game/npcs.json", """{ "schemaVersion": 1, "npcs": ["guide", "baker", "shopkeeper", "villager", "innkeeper"] }""");
        foreach (var id in new[] { "guide", "baker", "villager", "innkeeper" })
        {
            Write($"{Dir}/game/npcs/{id}.json", $$"""{ "schemaVersion": 2, "id": "{{id}}" }""");
        }

        Write(Dir + "/game/npcs/shopkeeper.json", "{\n  \"schemaVersion\": 2,\n  \"id\": \"shopkeeper\",\n  \"poolPrefix\": \"shop\",\n  \"figure\": \"shopkeeper\"\n}\n");
        Write(Dir + "/game/lessons.json", """{ "schemaVersion": 1, "lessons": ["bread"] }""");
        Write(Dir + "/game/lessons/bread.json", "{\n  \"schemaVersion\": 2,\n  \"id\": \"bread\",\n  \"npc\": \"baker\",\n  \"steps\": [\n    { \"id\": \"s1\", \"type\": \"listen\", \"line\": \"guide.lesson.baker.order.1\", \"prompt\": \"lesson-bread\" }\n  ]\n}\n");
        Write(Dir + "/game/phrases.json", """{ "schemaVersion": 1, "phrases": [] }""");
        Write(Dir + "/game/host-events.json", "{\n  \"events\": [ { \"npc\": \"villager\", \"event\": \"villager.point\" }, { \"npc\": \"baker\", \"event\": \"baker.sell\" } ]\n}\n");
        Write(Dir + "/prompts/prompts.json", """
            { "defaults": { "mode": "Constrained", "difficulty": "Beginner", "allowedIntentIds": ["greet"], "slotGrammarIds": [] },
              "prompts": [
                { "promptId": "baker-open", "answerSetId": "baker-open", "agentId": "baker" },
                { "promptId": "villager-open", "answerSetId": "villager-open", "agentId": "villager" },
                { "promptId": "lesson-bread", "answerSetId": "lesson-bread", "agentId": "baker" } ] }
            """);
        var sun = Pool("Hace sol.", "Qué sol.");
        Write(Dir + "/dialogue/dialogue.json", $$"""
            {
              "pools": {
                "baker_greet": {{Pool("¡Hola!")}},
                "baker_sun": {{sun}},
                "guide_sun": {{sun}},
                "shop_sun": {{sun}},
                "villager_sun": {{sun}},
                "innkeeper_sun": {{Pool("Hay sol.")}},
                "villager_greet": {{Pool("Buenos días.")}},
                "guide.lesson.baker.order": {{Pool("Un pan.")}},
                "farewell_reply": {{Pool("Adiós.")}}
              }
            }
            """);
        foreach (var id in new[] { "baker", "villager" })
        {
            Write($"{Dir}/agents/{id}.json", $$"""{ "agentId": "{{id}}", "initialState": "idle", "states": [ { "id": "idle", "transitions": [ { "on": { "intent": "greet" }, "to": "idle", "actions": ["{{id}}_greet", "{{id}}_sun"] } ] } ] }""");
        }

        Write("locale/en/lines.json", "{\n  \"strings\": {\n    \"line.baker_sun.1\": \"It is sunny.\",\n    \"line.guide_sun.1\": \"It is sunny.\",\n    \"line.shop_sun.1\": \"Sunny.\",\n    \"line.villager_sun.1\": \"It is sunny.\",\n    \"line.baker_greet.1\": \"Hello!\"\n  }\n}\n");
        Write("notes/game/names.json", """{ "npcs": { "villager": "mayor" }, "pools": { "farewell_reply": "guide.farewell" }, "shared": { "sun": "small_talk.sun" } }""");
        Write(Dir + "/manifest.json", "{}");
        foreach (var (folder, file) in new[] { ("baker", "baker_greet.1"), ("baker", "baker_sun.1"), ("guide", "guide_sun.1"), ("shopkeeper", "shop_sun.1"), ("villager", "villager_sun.1"), ("villager", "villager_sun.1.slow") })
        {
            Write($"{Dir}/speech/{folder}/{file}.wav", file);
        }

        Write("speech-index.json", """
            {
              "schemaVersion": 1,
              "files": {
                "speech/baker/baker_sun.1.wav": { "text": "Hace sol.", "speaker": "baker" },
                "speech/villager/villager_sun.1.wav": { "text": "Hace sol.", "speaker": "villager" }
              }
            }
            """);
        Write(Dir + "/provenance.json", "{\n  \"items\": [\n    { \"path\": \"agents/villager.json\", \"generatedBy\": \"hand-authored\", \"approvedBy\": null, \"approvedOn\": null },\n    { \"path\": \"speech/villager/villager_sun.1.wav\", \"generatedBy\": \"model-output\", \"source\": \"villager_sun.1 (speed 1.0)\" }\n  ]\n}\n");
    }

    [Fact]
    public void TheRulesNameEveryPoolByItsOwnerAndMergeTheFamiliesThatAreTheSame()
    {
        SmallBundle();

        var plan = NamesMigration.Plan(Bundle);

        var map = plan.Map;
        Assert.Equal("baker.greet", map.Pools["baker_greet"]);
        Assert.Equal("mayor.greet", map.Pools["villager_greet"]);
        Assert.Equal("guide.farewell", map.Pools["farewell_reply"]); // the table's entry
        Assert.Equal("bread.order", map.Pools["guide.lesson.baker.order"]); // the lesson that uses it, the speaker in its data
        Assert.Equal("baker", map.Speakers["bread.order"]);
        Assert.All(new[] { "baker_sun", "guide_sun", "shop_sun", "villager_sun" }, pool => Assert.Equal("small_talk.sun", map.Pools[pool]));
        Assert.Equal("innkeeper.sun", map.Pools["innkeeper_sun"]); // the override: its words differ
        Assert.Equal("baker.open", map.Prompts["baker-open"]);
        Assert.Equal("mayor.open", map.Prompts["villager-open"]);
        Assert.Equal("bread.bread", map.Prompts["lesson-bread"]); // a lesson's prompt is the lesson's
        Assert.Equal("mayor", map.Npcs["villager"]);
    }

    [Fact]
    public void TheMigrationRenamesMergesAndRewritesEveryReference()
    {
        SmallBundle();

        NamesMigration.Apply(Bundle, NamesMigration.Plan(Bundle));

        var pools = JsonNode.Parse(Read(Dir + "/dialogue/dialogue.json"))!["pools"]!.AsObject().Select(static p => p.Key).ToList();
        Assert.Equal(["baker.greet", "small_talk.sun", "innkeeper.sun", "mayor.greet", "bread.order", "guide.farewell"], pools);
        Assert.Contains("\"actions\": [\"baker.greet\", \"small_talk.sun\"]", Read(Dir + "/agents/baker.json"), StringComparison.Ordinal);
        Assert.False(File.Exists(Path.Combine(Bundle, "agents", "villager.json")));
        Assert.Contains("\"agentId\": \"mayor\"", Read(Dir + "/agents/mayor.json"), StringComparison.Ordinal);
        Assert.DoesNotContain("poolPrefix", Read(Dir + "/game/npcs/shopkeeper.json"), StringComparison.Ordinal);
        Assert.Contains("\"mayor.point\"", Read(Dir + "/game/host-events.json"), StringComparison.Ordinal);
        var lesson = Read(Dir + "/game/lessons/bread.json");
        Assert.Contains("\"bread.order.1\"", lesson, StringComparison.Ordinal);
        Assert.Contains("\"bread.order\": \"baker\"", lesson, StringComparison.Ordinal);
        Assert.Contains("\"bread.bread\"", lesson, StringComparison.Ordinal);
        Assert.Contains("\"promptId\": \"mayor.open\"", Read(Dir + "/prompts/prompts.json"), StringComparison.Ordinal);
        Assert.Contains("\"answerSetId\": \"villager-open\"", Read(Dir + "/prompts/prompts.json"), StringComparison.Ordinal); // an answer set's id is its own

        // the glosses: the merged lines have one, the majority's; the override and the others are renamed
        var glosses = Read("locale/en/lines.json");
        Assert.Contains("\"line.small_talk.sun.1\": \"It is sunny.\"", glosses, StringComparison.Ordinal);
        Assert.Contains("\"line.baker.greet.1\": \"Hello!\"", glosses, StringComparison.Ordinal);
        Assert.DoesNotContain("shop_sun", glosses, StringComparison.Ordinal);

        // the recordings: the bytes move under the new names, the shared line's copy is the NPC's own
        Assert.Equal("baker_sun.1", Read(Dir + "/speech/baker/small_talk.sun.1.baker.wav"));
        Assert.Equal("guide_sun.1", Read(Dir + "/speech/guide/small_talk.sun.1.wav"));
        Assert.Equal("shop_sun.1", Read(Dir + "/speech/shopkeeper/small_talk.sun.1.shopkeeper.wav"));
        Assert.Equal("villager_sun.1", Read(Dir + "/speech/mayor/small_talk.sun.1.mayor.wav"));
        Assert.Equal("villager_sun.1.slow", Read(Dir + "/speech/mayor/small_talk.sun.1.mayor.slow.wav"));
        Assert.False(Directory.Exists(Path.Combine(Bundle, "speech", "villager")));
        var index = Read("speech-index.json");
        Assert.Contains("\"speech/mayor/small_talk.sun.1.mayor.wav\"", index, StringComparison.Ordinal);
        Assert.Contains("\"speaker\": \"mayor\"", index, StringComparison.Ordinal);
        var provenance = Read(Dir + "/provenance.json");
        Assert.Contains("{ \"path\": \"agents/mayor.json\"", provenance, StringComparison.Ordinal);
        Assert.Contains("\"source\": \"small_talk.sun.1.mayor (speed 1.0)\"", provenance, StringComparison.Ordinal);
    }

    [Fact]
    public void ASecondRunPlansNothingAndWritesNothing()
    {
        SmallBundle();
        NamesMigration.Apply(Bundle, NamesMigration.Plan(Bundle));
        var before = Directory.GetFiles(_root, "*", SearchOption.AllDirectories).Order(StringComparer.Ordinal).ToDictionary(static f => f, File.ReadAllText);

        var again = NamesMigration.Plan(Bundle);
        NamesMigration.Apply(Bundle, again);

        Assert.True(again.IsEmpty, string.Join(", ", again.Changes.Select(static c => c.Path)));
        var after = Directory.GetFiles(_root, "*", SearchOption.AllDirectories).Order(StringComparer.Ordinal).ToDictionary(static f => f, File.ReadAllText);
        Assert.Equal(before, after);
    }

    [Fact]
    public void ContentThatComesInUnderTheOldNamesIsRenamedOnTheNextRun()
    {
        SmallBundle();
        NamesMigration.Apply(Bundle, NamesMigration.Plan(Bundle));
        var dialogue = JsonNode.Parse(Read(Dir + "/dialogue/dialogue.json"))!;
        dialogue["pools"]!.AsObject()["baker_new_line"] = JsonNode.Parse(Pool("Nuevo."));
        Write(Dir + "/dialogue/dialogue.json", dialogue.ToJsonString());

        var plan = NamesMigration.Plan(Bundle);

        Assert.Equal(["baker_new_line"], plan.Map.Pools.Keys);
        Assert.Equal("baker.new_line", plan.Map.Pools["baker_new_line"]);
    }

    [Fact]
    public async Task TheCheckWritesNothingAndFailsWhileSomethingWouldChange()
    {
        SmallBundle();
        var before = Read(Dir + "/dialogue/dialogue.json");

        var check = await Support.RunAsync("migrate", "names", "--check", "--content", _root);
        Assert.Equal(1, check.Code);
        Assert.Equal(before, Read(Dir + "/dialogue/dialogue.json"));
        Assert.Contains("would change: " + Dir + "/dialogue/dialogue.json", check.Output, StringComparison.Ordinal);

        var run = await Support.RunAsync("migrate", "names", "--content", _root);
        Assert.Equal(0, run.Code);
        var again = await Support.RunAsync("migrate", "names", "--check", "--content", _root);
        Assert.Equal(0, again.Code);
    }

    [Fact]
    public void AnAmbiguousNameIsAProblemThatNamesTheEntryToWrite()
    {
        SmallBundle();
        var dialogue = JsonNode.Parse(Read(Dir + "/dialogue/dialogue.json"))!;
        dialogue["pools"]!.AsObject()["orphan"] = JsonNode.Parse(Pool("Sola."));
        Write(Dir + "/dialogue/dialogue.json", dialogue.ToJsonString());

        var error = Assert.Throws<NamesException>(() => NamesMigration.Plan(Bundle));

        Assert.Contains("pool 'orphan': no rule names it", error.Message, StringComparison.Ordinal);
        Assert.Contains("notes/game/names.json", error.Message, StringComparison.Ordinal);
    }

    // ---- the committed bundle is the old one renamed

    private static string FixturePath(string relative) => Path.Combine(AppContext.BaseDirectory, "Fixtures", "names-before", relative.Replace('/', Path.DirectorySeparatorChar));

    private static NamesMap FixtureMap()
    {
        var tree = JsonNode.Parse(File.ReadAllText(FixturePath("names-map.json")))!;
        Dictionary<string, string> Of(string name) => tree[name]!.AsObject().ToDictionary(static p => p.Key, static p => p.Value!.GetValue<string>(), StringComparer.Ordinal);
        return new NamesMap(Of("pools"), Of("prompts"), Of("npcs"), new Dictionary<string, IReadOnlyList<string>>(), Of("shared"), new Dictionary<string, string>(), new Dictionary<string, string>(), new Dictionary<string, string>(), [], new HashSet<string>());
    }

    private static Dictionary<string, JsonObject> Pools(string json) =>
        JsonNode.Parse(json)!["pools"]!.AsObject().ToDictionary(static p => p.Key, static p => p.Value!.AsObject(), StringComparer.Ordinal);

    private static List<string> Texts(JsonObject pool) => pool["variants"]!.AsArray().Select(static v => v!["text"]!.GetValue<string>()).ToList();

    private const string LessonTenPools = "ayer.ayer_";

    private static readonly string[] LessonTenPhrases = ["phrase.ayer-compre-pan", "phrase.ayer-fui-a-la-panaderia", "phrase.ayer-comi-una-manzana", "phrase.ayer-tuve-que-ir", "phrase.ayer-fui-y-compre-pan"];

    private static bool IsLessonTenRecording(string path) =>
        path.Contains(LessonTenPools, StringComparison.Ordinal) || LessonTenPhrases.Any(p => path.Contains("/" + p + ".", StringComparison.Ordinal));

    [Fact]
    public void EveryOldPoolIsInTheCommittedBundleUnderItsNewNameWithTheSameLinesInTheSameOrder()
    {
        var rewriter = new NameRewriter(FixtureMap());
        var old = Pools(File.ReadAllText(FixturePath("dialogue.json")));
        var now = Pools(File.ReadAllText(Path.Combine(GameBundleLocator.Directory, "dialogue", "dialogue.json")));

        foreach (var (id, pool) in old)
        {
            var renamed = rewriter.Id(id);
            Assert.True(now.ContainsKey(renamed), $"'{id}' should be '{renamed}', which the bundle does not have");
            Assert.Equal(Texts(pool), Texts(now[renamed]));
        }

        var expected = old.Keys.Select(rewriter.Id).ToHashSet(StringComparer.Ordinal);
        // Nothing else came in but lesson 10 (Z12, merged in CLm4): its nine pools, written in the old names and migrated since.
        Assert.Equal(expected.Order(StringComparer.Ordinal), now.Keys.Where(static k => !k.StartsWith(LessonTenPools, StringComparison.Ordinal)).Order(StringComparer.Ordinal));
        Assert.Equal(9, now.Keys.Count(static k => k.StartsWith(LessonTenPools, StringComparison.Ordinal)));
    }

    [Fact]
    public void EveryLineOfTheCommittedBundleHasAGlossTheOldOnesGaveItsOldLines()
    {
        var rewriter = new NameRewriter(FixtureMap());
        var old = JsonNode.Parse(File.ReadAllText(FixturePath("lines.json")))!["strings"]!.AsObject().ToDictionary(static p => p.Key, static p => p.Value!.GetValue<string>(), StringComparer.Ordinal);
        var now = JsonNode.Parse(File.ReadAllText(Path.Combine(Support.RepoLocale, "en", "lines.json")))!["strings"]!.AsObject().ToDictionary(static p => p.Key, static p => p.Value!.GetValue<string>(), StringComparer.Ordinal);

        var givenTo = old.GroupBy(p => rewriter.Rewrite(p.Key, bareNpc: true), static p => p.Value, StringComparer.Ordinal).ToDictionary(static g => g.Key, static g => g.ToList(), StringComparer.Ordinal);
        foreach (var (key, glosses) in givenTo)
        {
            Assert.True(now.TryGetValue(key, out var gloss), $"'{key}' has no gloss");
            Assert.Contains(gloss, glosses); // the majority's of the merged lines
        }

        // Lesson 10's nine lines (CLm4) and five prompts' glosses came in after the fixture was taken.
        Assert.Equal(givenTo.Count + 14, now.Count(static p => p.Key.StartsWith("line.", StringComparison.Ordinal)));
    }

    [Fact]
    public void EveryOldRecordingIsStillThereWithTheSameBytesUnderANewName()
    {
        var rewriter = new NameRewriter(FixtureMap());
        var old = File.ReadAllLines(FixturePath("recordings.txt")).Select(static l => l.Split(' ')).Select(p => (Sha: p[0], Speaker: rewriter.Npc(p[1]))).OrderBy(static p => p.Sha, StringComparer.Ordinal).ThenBy(static p => p.Speaker, StringComparer.Ordinal).ToList();
        var index = JsonNode.Parse(File.ReadAllText(Path.Combine(GameBundleLocator.Directory, "..", GameContentPaths.SpeechIndexFileName)))!["files"]!.AsObject();
        var now = index.Where(static p => !IsLessonTenRecording(p.Key)).Select(static p => (Sha: p.Value!["sha256"]!.GetValue<string>(), Speaker: p.Value!["speaker"]!.GetValue<string>())).OrderBy(static p => p.Sha, StringComparer.Ordinal).ThenBy(static p => p.Speaker, StringComparer.Ordinal).ToList();

        Assert.Equal(old, now);
        Assert.Equal(38, index.Count(static p => IsLessonTenRecording(p.Key))); // lesson 10: nine lines, five prompts and five phrases, two speeds each
        Assert.DoesNotContain(index, static p => p.Key.Contains("villager", StringComparison.Ordinal));
    }

    // The old dialogue file leaves out the ids CL08's defaults give (<pool> and <pool>.<n>); the catalog wants them written.
    private static string WithDefaultIds(string json)
    {
        var tree = JsonNode.Parse(json)!;
        foreach (var (key, node) in tree["pools"]!.AsObject())
        {
            var variants = node!["variants"]!.AsArray();
            node.AsObject()["poolId"] = key;
            for (var i = 0; i < variants.Count; i++)
            {
                variants[i]!.AsObject()["lineId"] = key + "." + (i + 1).ToString(System.Globalization.CultureInfo.InvariantCulture);
            }
        }

        return tree.ToJsonString();
    }

    private static string SortedPools(string definitionJson)
    {
        var tree = JsonNode.Parse(definitionJson)!.AsObject();
        var key = tree.Select(static p => p.Key).Single(static k => string.Equals(k, "variantPools", StringComparison.OrdinalIgnoreCase));
        var sorted = tree[key]!.AsArray().Select(static n => n!.DeepClone()).OrderBy(static n => n!["id"]!.GetValue<string>(), StringComparer.Ordinal).ToList();
        tree[key] = new JsonArray(sorted.ToArray());
        return tree.ToJsonString();
    }

    [Fact]
    public void TheAgentsAreTheOldOnesUnderTheRenames()
    {
        var map = FixtureMap();
        var rewriter = new NameRewriter(map);
        var oldDialogue = DialogueCatalog.FromJson(WithDefaultIds(File.ReadAllText(FixturePath("dialogue.json"))));
        var modules = Directory.GetFiles(FixturePath("behaviours"), "*.json").Select(static f => BehaviourModule.FromJson(File.ReadAllText(f))).ToDictionary(static m => m.ModuleId, StringComparer.Ordinal);
        var bundle = GameLanguages.Load(GameBundleLocator.Directory, GameLanguages.LoadOptions with { VerifyHashes = false });

        foreach (var file in Directory.GetFiles(FixturePath("agents"), "*.json"))
        {
            var oldDefinition = AgentShorthand.Expand(File.ReadAllText(file), modules, oldDialogue, file);
            var expected = rewriter.Rewrite(CanonicalJson.Serialize(oldDefinition), bareNpc: true);
            var agent = rewriter.Npc(oldDefinition.AgentId);

            // The pools an agent lists are in the order of their ids, and the rename changes that order: the rest is held word for word.
            Assert.Equal(SortedPools(expected), SortedPools(CanonicalJson.Serialize(bundle.Agents[agent].Definition)));
        }

        Assert.Equal(Directory.GetFiles(FixturePath("agents")).Length, bundle.Agents.Count);
    }

    [Fact]
    public void TheCommittedContentIsInTheConventionAlready()
    {
        var plan = NamesMigration.Plan(GameBundleLocator.Directory);

        Assert.True(plan.IsEmpty, string.Join(", ", plan.Changes.Select(static c => c.Path).Concat(plan.Moves.Select(static m => m.From))));
    }
}
