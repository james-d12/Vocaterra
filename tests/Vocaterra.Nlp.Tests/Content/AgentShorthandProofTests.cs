using System.Text.Json.Nodes;
using Vocaterra.Nlp.Core.Determinism;
using Vocaterra.Nlp.Decision.ConversationAgents;
using Xunit.Abstractions;

namespace Vocaterra.Nlp.Content.Tests;

/// <summary>
/// M120's proof, read-only over the real bundle <c>content/game-v1</c>: for each of its agents, <c>Expand(Convert(agent, modules))</c> is the
/// <see cref="AgentDefinition"/> the loader gives today, as canonical JSON. (a) With no modules the shorthand is the bare-action and derived-pool forms alone.
/// (b) With modules built here from transitions that the agents share, the include path runs on real data.
/// The order of an agent's <c>variantPools</c> list does not reach any behaviour (the machine only looks pools up by id), and the long form's order is
/// not one a rule could give (it is neither the order of first use nor the sorted one), so the comparison reads the lists sorted by id.
/// </summary>
public class AgentShorthandProofTests(ITestOutputHelper output)
{
    private static readonly ContentBundle Bundle = TestSupport.Bundle;

    public static TheoryData<string> AgentIds()
    {
        var data = new TheoryData<string>();
        foreach (var id in TestSupport.Bundle.Agents.Keys)
        {
            data.Add(id);
        }

        return data;
    }

    private static string Canon(AgentDefinition definition)
    {
        return CanonicalJson.Serialize(definition with { VariantPools = definition.VariantPools?.OrderBy(static pool => pool.Id, StringComparer.Ordinal).ToList() });
    }

    private static int Transitions(AgentDefinition definition)
    {
        return definition.States.Sum(static state => state.Transitions.Count);
    }

    private static int Elements(JsonNode shorthand)
    {
        return shorthand["states"]!.AsArray().Sum(static state => state!["transitions"]!.AsArray().Count);
    }

    private static int Includes(JsonNode shorthand)
    {
        return shorthand["states"]!.AsArray().Sum(static state => state!["transitions"]!.AsArray().Count(static element => element!["include"] is not null));
    }

    // The modules, built from the baker's real transitions: the weather run (eight transitions of its idle state), the thanks transition, and the
    // "not understood" fallback transition. The baker's pool prefix becomes {npc} and its host event prefix {agent}.
    private static BehaviourModule[] Modules()
    {
        var baker = Bundle.Agents["baker"].Definition;
        var written = JsonNode.Parse(AgentShorthand.Convert(baker, [], Bundle.Dialogue))!;
        var idle = written["states"]!.AsArray().Single(static state => state!["id"]!.GetValue<string>() == "idle")!["transitions"]!.AsArray();
        BehaviourModule Module(string id, Func<JsonNode, bool> first, int count)
        {
            var start = idle.ToList().FindIndex(element => first(element!));
            Assert.True(start >= 0, $"the baker's idle state has no transition for module '{id}'");
            var transitions = new JsonArray(idle.Skip(start).Take(count).Select(static element => element!.DeepClone()).ToArray());
            var text = transitions.ToJsonString().Replace("baker_", "{npc}_", StringComparison.Ordinal).Replace("baker.", "{agent}.", StringComparison.Ordinal);
            return BehaviourModule.FromJson($$"""{ "moduleId": "{{id}}", "transitions": {{text}} }""");
        }

        return
        [
            Module("weather", static element => element["on"]?["intent"]?.GetValue<string>() == "ask_weather", 8),
            Module("thanks", static element => element["on"]?["intent"]?.GetValue<string>() == "thank", 1),
            Module("not-understood", static element => element["on"]?["communicated"]?.GetValue<bool>() == false, 1),
        ];
    }

    [Theory]
    [MemberData(nameof(AgentIds))]
    public void WithNoModulesTheShorthandExpandsToTheLoadedDefinition(string agentId)
    {
        var agent = Bundle.Agents[agentId].Definition;

        var text = AgentShorthand.Convert(agent, [], Bundle.Dialogue);
        var expanded = AgentShorthand.Expand(text, new Dictionary<string, BehaviourModule>(), Bundle.Dialogue, $"agents/{agentId}.json");

        Assert.Equal(Canon(agent), Canon(expanded));
        Assert.Null(JsonNode.Parse(text)!["variantPools"]);
        Assert.Equal(Transitions(agent), Elements(JsonNode.Parse(text)!));
    }

    [Theory]
    [MemberData(nameof(AgentIds))]
    public void WithModulesBuiltFromSharedTransitionsTheShorthandExpandsToTheLoadedDefinition(string agentId)
    {
        var agent = Bundle.Agents[agentId].Definition;
        var modules = Modules();

        var text = AgentShorthand.Convert(agent, modules, Bundle.Dialogue);
        var expanded = AgentShorthand.Expand(text, modules.ToDictionary(static module => module.ModuleId, StringComparer.Ordinal), Bundle.Dialogue, $"agents/{agentId}.json");

        Assert.Equal(Canon(agent), Canon(expanded));
        var shorthand = JsonNode.Parse(text)!;
        output.WriteLine($"{agentId}: {Transitions(agent)} transitions, {Elements(shorthand)} elements after conversion with the test modules, {Includes(shorthand)} includes");
    }

    [Fact]
    public void TheIncludePathRunsOnRealData()
    {
        var modules = Modules();
        var including = Bundle.Agents.Values
            .Select(machine => (machine.AgentId, Shorthand: JsonNode.Parse(AgentShorthand.Convert(machine.Definition, modules, Bundle.Dialogue))!))
            .Where(static pair => Includes(pair.Shorthand) > 0)
            .Select(static pair => pair.AgentId)
            .ToList();

        Assert.True(including.Count >= 6, $"the test modules fit {including.Count} agents: {string.Join(", ", including)}");
    }

    [Fact]
    public void TheShorthandTextIsShorterThanTheLongFormAgent()
    {
        var modules = Modules();
        foreach (var machine in Bundle.Agents.Values)
        {
            var text = AgentShorthand.Convert(machine.Definition, modules, Bundle.Dialogue);

            Assert.True(Elements(JsonNode.Parse(text)!) <= Transitions(machine.Definition), machine.AgentId);
        }
    }
}
