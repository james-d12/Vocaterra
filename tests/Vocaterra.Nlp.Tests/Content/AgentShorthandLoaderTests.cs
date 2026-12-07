using System.Text.Json.Nodes;
using Vocaterra.Nlp.Core.Determinism;
using Vocaterra.Nlp.Decision.ConversationAgents;

namespace Vocaterra.Nlp.Content.Tests;

/// <summary>M120: the loader reads <c>behaviours/</c>, expands the shorthand of the agent files and checks the variant pool sizes; a copy of the real bundle is edited.</summary>
public class AgentShorthandLoaderTests
{
    private const string Thanks = """{ "moduleId": "thanks", "transitions": [ { "on": { "intent": "thank", "communicated": true }, "to": "idle", "actions": [ "{npc}_thank" ] } ] }""";

    private static void AddFile(TempBundle bundle, string path, string text)
    {
        bundle.Write(path, text);
        bundle.EditJson(
            "provenance.json",
            root => root["items"]!.AsArray().Add(new JsonObject { ["path"] = path, ["generatedBy"] = "hand-authored", ["approvedBy"] = null, ["approvedOn"] = null }));
    }

    private static string Canon(AgentDefinition definition)
    {
        return CanonicalJson.Serialize(definition with { VariantPools = definition.VariantPools?.OrderBy(static pool => pool.Id, StringComparer.Ordinal).ToList() });
    }

    private static string[] Problems(TempBundle bundle)
    {
        return Assert.Throws<ContentValidationException>(() => bundle.Load()).Problems.ToArray();
    }

    // The idle state's thank transition of an agent, as the long form writes it.
    private static JsonObject ThankTransition(JsonNode root)
    {
        return root["states"]![0]!["transitions"]!.AsArray().Select(static node => node!.AsObject()).Single(static t => t["on"]?["intent"]?.GetValue<string>() == "thank");
    }

    private static void ReplaceThankByInclude(JsonNode root)
    {
        var transitions = root["states"]![0]!["transitions"]!.AsArray();
        var index = transitions.IndexOf(ThankTransition(root));
        transitions[index] = new JsonObject { ["include"] = "thanks" };
    }

    [Fact]
    public void AnAgentThatIncludesAModuleLoadsToTheObjectsOfTheLongForm()
    {
        using var bundle = new TempBundle();
        bundle.ExpandAgents();
        AddFile(bundle, "behaviours/thanks.json", Thanks);
        bundle.EditJson("agents/baker.json", ReplaceThankByInclude);
        bundle.Rehash();

        var loaded = bundle.Load(verifyHashes: true);

        Assert.Equal(Canon(TestSupport.Bundle.Agents["baker"].Definition), Canon(loaded.Agents["baker"].Definition));
        Assert.False(loaded.TryReadHostFile("behaviours/thanks.json", out _), "a module is loader-owned, not a host file");
        Assert.Contains(loaded.Manifest.Files, static file => file.Path == "behaviours/thanks.json");
    }

    [Fact]
    public void AnAgentWithoutVariantPoolsLoadsWithTheSizesTheDialogueHas()
    {
        using var bundle = new TempBundle();
        bundle.ExpandAgents();
        bundle.EditJson("agents/villager.json", static root => root.AsObject().Remove("variantPools"));

        var loaded = bundle.Load();

        Assert.Equal(Canon(TestSupport.Bundle.Agents["villager"].Definition), Canon(loaded.Agents["villager"].Definition));
        Assert.All(loaded.Agents["villager"].Definition.VariantPools!, pool => Assert.Equal(TestSupport.Bundle.Dialogue.Pools[pool.Id].Variants.Count, pool.Count));
    }

    [Fact]
    public void AnAgentWithBareActionsAndNoPoolsDrawsLikeTheLongForm()
    {
        using var bundle = new TempBundle();
        bundle.ExpandAgents();
        bundle.EditJson(
            "agents/innkeeper.json",
            static root =>
            {
                root.AsObject().Remove("variantPools");
                foreach (var state in root["states"]!.AsArray())
                {
                    foreach (var transition in state!["transitions"]!.AsArray())
                    {
                        var actions = transition!["actions"]!.AsArray();
                        for (var i = 0; i < actions.Count; i++)
                        {
                            if (actions[i]!["hostEvent"] is null && actions[i]!["dialogueIntent"]!.GetValue<string>() == actions[i]!["variantPoolId"]?.GetValue<string>())
                            {
                                actions[i] = JsonValue.Create(actions[i]!["dialogueIntent"]!.GetValue<string>());
                            }
                        }
                    }
                }
            });

        var loaded = bundle.Load();

        Assert.Equal(Canon(TestSupport.Bundle.Agents["innkeeper"].Definition), Canon(loaded.Agents["innkeeper"].Definition));
    }

    [Fact]
    public void AGivenCountThatIsNotTheDialoguePoolSizeIsRefused()
    {
        using var bundle = new TempBundle();
        bundle.ExpandAgents();
        bundle.EditJson("agents/guide.json", static root => root["variantPools"]!.AsArray().Single(static pool => pool!["id"]!.GetValue<string>() == "farewell_reply")!["count"] = 2);

        Assert.Contains(Problems(bundle), static problem => problem.StartsWith("agents/guide.json: variant pool 'farewell_reply' has 2 variants but dialogue intent 'farewell_reply' has 3", StringComparison.Ordinal));
    }

    [Fact]
    public void AnUnknownModuleIsRefusedNamingTheFileAndTheState()
    {
        using var bundle = new TempBundle();
        bundle.ExpandAgents();
        bundle.EditJson("agents/baker.json", static root => root["states"]![0]!["transitions"]!.AsArray().Insert(0, new JsonObject { ["include"] = "gone" }));

        Assert.Contains(Problems(bundle), static problem => problem == "agents/baker.json: state 'idle': unknown module 'gone' (expected behaviours/gone.json).");
    }

    [Fact]
    public void AModuleIdMustEqualTheFileName()
    {
        using var bundle = new TempBundle();
        bundle.ExpandAgents();
        AddFile(bundle, "behaviours/other.json", Thanks);

        Assert.Contains(Problems(bundle), static problem => problem == "behaviours/other.json: moduleId 'thanks' must equal the file name 'other'.");
    }

    [Fact]
    public void ACycleBetweenModulesIsRefusedNamingTheirFiles()
    {
        using var bundle = new TempBundle();
        bundle.ExpandAgents();
        AddFile(bundle, "behaviours/a.json", """{ "moduleId": "a", "transitions": [ { "include": "b" } ] }""");
        AddFile(bundle, "behaviours/b.json", """{ "moduleId": "b", "transitions": [ { "include": "a" } ] }""");

        Assert.Contains(Problems(bundle), static problem => problem.StartsWith("behaviours/a.json:", StringComparison.Ordinal) && problem.Contains("include cycle", StringComparison.Ordinal));
    }

    [Fact]
    public void AnIncludedModuleSeesTheGamesOwnChecks()
    {
        // A module that says a dialogue intent the bundle does not have is caught where it is used, as the long form is.
        using var bundle = new TempBundle();
        bundle.ExpandAgents();
        AddFile(bundle, "behaviours/bad.json", """{ "moduleId": "bad", "transitions": [ { "on": { "intent": "thank" }, "to": "idle", "actions": [ "{npc}_nowhere" ] } ] }""");
        bundle.EditJson(
            "agents/baker.json",
            static root =>
            {
                root.AsObject().Remove("variantPools");
                root["states"]![0]!["transitions"]!.AsArray().Insert(0, new JsonObject { ["include"] = "bad" });
            });

        Assert.Contains(Problems(bundle), static problem => problem == "agents/baker.json: state 'idle' says unknown dialogue intent 'baker_nowhere'.");
    }

    [Fact]
    public void AnyStateAppliesToEveryStateOfARealAgent()
    {
        using var bundle = new TempBundle();
        bundle.ExpandAgents();
        AddFile(bundle, "behaviours/thanks.json", Thanks);
        bundle.EditJson(
            "agents/baker.json",
            static root =>
            {
                foreach (var state in root["states"]!.AsArray())
                {
                    var transitions = state!["transitions"]!.AsArray();
                    foreach (var thank in transitions.Where(static t => t!["on"]?["intent"]?.GetValue<string>() == "thank").ToList())
                    {
                        transitions.Remove(thank);
                    }
                }

                root.AsObject()["anyState"] = new JsonObject { ["start"] = new JsonArray(new JsonObject { ["include"] = "thanks" }) };
            });

        var loaded = bundle.Load();

        foreach (var state in loaded.Agents["baker"].Definition.States)
        {
            var first = state.Transitions[0];
            Assert.Equal("thank", first.On.Intent);
            Assert.Equal("baker_thank", first.Actions.Single().DialogueIntent);
        }
    }
}
