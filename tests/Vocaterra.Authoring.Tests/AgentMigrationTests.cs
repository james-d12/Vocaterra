using Vocaterra.Authoring.Cli;
using Vocaterra.Game.Core.Session;
using Vocaterra.Nlp.Core.Determinism;
using Vocaterra.Nlp.Decision.ConversationAgents;

namespace Vocaterra.Authoring.Tests;

/// <summary>
/// <c>content migrate agents</c> (CL07). The proof: the agents of a bundle that holds today's long-form files (<c>Fixtures/agents-before/</c>, copied from
/// <c>content/game-v1</c> before the migration) load to exactly the definitions that the migrated bundle loads, the migration run again changes nothing, and the
/// committed content is a migration's output (<c>--check</c> is clean).
/// </summary>
[Trait(TestSpeed.Trait, TestSpeed.Slow)]
public sealed class AgentMigrationTests
{
    private static readonly string FixtureFolder = Path.Combine(AppContext.BaseDirectory, "Fixtures", "agents-before");

    [Fact]
    public async Task TheCommittedAgentsAreAMigrationsOutput()
    {
        var (code, output, _) = await Support.RunAsync("migrate", "agents", "--check");

        Assert.Equal(AuthoringCli.ExitOk, code);
        Assert.Contains("0 to change", output, StringComparison.Ordinal);
    }

    [Fact]
    public void TheCommittedAgentsLoadToTheDefinitionsOfTheLongForm()
    {
        var committed = Definitions(GameBundleLocator.Directory);
        using var bundle = LongFormBundle();
        var before = Definitions(bundle.Directory);

        Assert.Equal(before.Keys.Order(StringComparer.Ordinal), committed.Keys.Order(StringComparer.Ordinal));
        Assert.True(before.Count >= 8, "the fixture should hold every agent of the bundle");
        foreach (var (id, json) in before)
        {
            Assert.True(committed[id] == json, $"agent '{id}' loads to another definition from the committed shorthand than from the long form");
        }
    }

    [Fact]
    public async Task MigratingTheLongFormKeepsEveryDefinitionAndAnotherRunChangesNothing()
    {
        using var bundle = LongFormBundle();
        var before = Definitions(bundle.Directory);
        var (checkCode, _, _) = await Support.RunAsync("migrate", "agents", "--check", "--content", bundle.Directory);
        Assert.Equal(AuthoringCli.ExitProblem, checkCode);
        Assert.Equal(before, Definitions(bundle.Directory));

        var (code, output, error) = await Support.RunAsync("migrate", "agents", "--content", bundle.Directory);
        Assert.True(code == AuthoringCli.ExitOk, output + error);

        var after = Definitions(bundle.Directory);
        Assert.Equal(before.Count, after.Count);
        foreach (var (id, json) in before)
        {
            Assert.True(after[id] == json, $"agent '{id}' changed its definition in the migration");
        }

        Assert.All(Directory.GetFiles(Path.Combine(bundle.Directory, "agents"), "*.json"), file =>
            Assert.Contains("\"include\"", File.ReadAllText(file), StringComparison.Ordinal));

        var files = Directory.GetFiles(Path.Combine(bundle.Directory, "agents"), "*.json").ToDictionary(static f => f, File.ReadAllText);
        var (checkAgain, _, _) = await Support.RunAsync("migrate", "agents", "--check", "--content", bundle.Directory);
        var (second, _, _) = await Support.RunAsync("migrate", "agents", "--content", bundle.Directory);
        Assert.Equal(AuthoringCli.ExitOk, checkAgain);
        Assert.Equal(AuthoringCli.ExitOk, second);
        Assert.All(files, pair => Assert.Equal(pair.Value, File.ReadAllText(pair.Key)));
    }

    [Fact]
    public async Task AnAgentAddedLaterInTheLongFormIsConvertedByTheNextRun()
    {
        using var bundle = LongFormBundle();
        await Support.RunAsync("migrate", "agents", "--content", bundle.Directory);

        // A merge brings an agent in the long form back (here: the baker's original file); the next run converts it and leaves the others as they are.
        var others = Directory.GetFiles(Path.Combine(bundle.Directory, "agents"), "*.json").Where(static f => !f.EndsWith("baker.json", StringComparison.Ordinal)).ToDictionary(static f => f, File.ReadAllText);
        File.Copy(Path.Combine(FixtureFolder, "baker.json"), Path.Combine(bundle.Directory, "agents", "baker.json"), overwrite: true);
        var (check, _, _) = await Support.RunAsync("migrate", "agents", "--check", "--content", bundle.Directory);
        Assert.Equal(AuthoringCli.ExitProblem, check);

        var (code, _, _) = await Support.RunAsync("migrate", "agents", "--content", bundle.Directory);
        Assert.Equal(AuthoringCli.ExitOk, code);
        Assert.Contains("\"include\"", File.ReadAllText(Path.Combine(bundle.Directory, "agents", "baker.json")), StringComparison.Ordinal);
        Assert.All(others, pair => Assert.Equal(pair.Value, File.ReadAllText(pair.Key)));
    }

    [Fact]
    public void TheFormatterKeepsTheDefinition()
    {
        var text = AgentMigration.Format("""{"agentId":"x","initialState":"a","states":[{"id":"a","transitions":[{"on":{"intent":"greet","communicated":true},"to":"a","actions":["x_greet"]}],"fallback":{"actions":["not_understood"]}}]}""");

        Assert.Equal(
            "{\n  \"agentId\": \"x\",\n  \"initialState\": \"a\",\n  \"states\": [\n    {\n      \"id\": \"a\",\n      \"transitions\": [\n"
            + "        { \"on\": { \"intent\": \"greet\", \"communicated\": true }, \"to\": \"a\", \"actions\": [\"x_greet\"] }\n      ],\n"
            + "      \"fallback\": { \"actions\": [\"not_understood\"] }\n    }\n  ]\n}",
            text);
    }

    // The bundle copy with today's long-form agents in place of whatever the repository holds.
    private static TempBundle LongFormBundle()
    {
        var bundle = new TempBundle(rehash: false);
        foreach (var file in Directory.GetFiles(Path.Combine(bundle.Directory, "agents"), "*.json"))
        {
            File.Delete(file);
        }

        foreach (var file in Directory.GetFiles(FixtureFolder, "*.json"))
        {
            File.Copy(file, Path.Combine(bundle.Directory, "agents", Path.GetFileName(file)));
        }

        return bundle;
    }

    // Every agent's definition as canonical JSON, loaded without the hashes (a migration leaves the manifest stale).
    private static SortedDictionary<string, string> Definitions(string bundleDirectory)
    {
        var bundle = GameLanguages.Load(bundleDirectory, GameLanguages.LoadOptions with { VerifyHashes = false });
        return new SortedDictionary<string, string>(bundle.Agents.ToDictionary(static pair => pair.Key, static pair => CanonicalJson.Serialize(Sorted(pair.Value.Definition))), StringComparer.Ordinal);
    }

    // The order of the pool list never reaches a behaviour (the machine looks pools up by id), and the converter does not keep it.
    private static AgentDefinition Sorted(AgentDefinition definition) =>
        definition with { VariantPools = definition.VariantPools?.OrderBy(static pool => pool.Id, StringComparer.Ordinal).ToList() };
}
