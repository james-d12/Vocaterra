using System.Text.Json.Nodes;
using Vocaterra.Nlp.Core.Determinism;
using Vocaterra.Nlp.Decision.ConversationAgents;
using Vocaterra.Nlp.Response.Templates;

namespace Vocaterra.Nlp.Content.Tests;

/// <summary>M120: the converter from the long form to the shorthand (<see cref="AgentShorthand.Convert"/>), on small agents.</summary>
public class AgentShorthandConvertTests
{
    private static readonly DialogueCatalog Dialogue = DialogueCatalog.FromJson(
        """
        { "pools": {
          "baker.thank": { "poolId": "baker.thank", "variants": [ { "lineId": "a.1", "text": "x" }, { "lineId": "a.2", "text": "x" } ] },
          "shopkeeper.thank": { "poolId": "shopkeeper.thank", "variants": [ { "lineId": "b.1", "text": "x" } ] },
          "baker.hello": { "poolId": "baker.hello", "variants": [ { "lineId": "c.1", "text": "x" } ] },
          "baker.bye": { "poolId": "baker.bye", "variants": [ { "lineId": "d.1", "text": "x" } ] },
          "not_understood": { "poolId": "not_understood", "variants": [ { "lineId": "e.1", "text": "x" } ] } } }
        """);

    private const string Thanks = """{ "moduleId": "thanks", "transitions": [ { "on": { "intent": "thank", "communicated": true }, "to": "idle", "actions": [ "{npc}_thank" ] } ] }""";
    private const string Pair = """
        { "moduleId": "pair", "transitions": [
          { "on": { "intent": "thank", "communicated": true }, "to": "idle", "actions": [ "{npc}_thank" ] },
          { "onHostEvent": "{agent}.hi", "to": "idle", "actions": [ "{npc}_hello" ] } ] }
        """;

    private static AgentDefinition Load(string json)
    {
        return AgentShorthand.Expand(json, new Dictionary<string, BehaviourModule>(), Dialogue, "agents/x.json");
    }

    private static BehaviourModule[] Modules(params string[] json)
    {
        return json.Select(BehaviourModule.FromJson).ToArray();
    }

    private static Dictionary<string, BehaviourModule> ById(BehaviourModule[] modules)
    {
        return modules.ToDictionary(static module => module.ModuleId, StringComparer.Ordinal);
    }

    private static string Canon(AgentDefinition definition)
    {
        return CanonicalJson.Serialize(definition with { VariantPools = definition.VariantPools?.OrderBy(static pool => pool.Id, StringComparer.Ordinal).ToList() });
    }

    private static JsonNode Written(AgentDefinition agent, params BehaviourModule[] modules)
    {
        return JsonNode.Parse(AgentShorthand.Convert(agent, modules, Dialogue))!;
    }

    private static void AssertRoundTrips(AgentDefinition agent, params BehaviourModule[] modules)
    {
        var text = AgentShorthand.Convert(agent, modules, Dialogue);

        Assert.Equal(Canon(agent), Canon(AgentShorthand.Expand(text, ById(modules), Dialogue, "agents/x.json")));
    }

    private static string Agent(string transitions, string id = "baker", string extra = "")
    {
        return $$"""{ "agentId": "{{id}}", "initialState": "idle", "variantPools": [ {{extra}} ], "states": [ { "id": "idle", "transitions": [ {{transitions}} ] } ] }""";
    }

    private const string ThankLong = """{ "on": { "intent": "thank", "communicated": true }, "to": "idle", "actions": [ { "dialogueIntent": "baker.thank", "variantPoolId": "baker.thank" } ] }""";
    private const string HelloEvent = """{ "onHostEvent": "baker.hi", "to": "idle", "actions": [ { "dialogueIntent": "baker.hello", "variantPoolId": "baker.hello" } ] }""";
    private const string Pools = """{ "id": "baker.thank", "count": 2 }, { "id": "baker.hello", "count": 1 }""";

    [Fact]
    public void ActionsThatArePoolIdsAreWrittenAsStrings()
    {
        var agent = Load(Agent($$"""{ "on": {}, "to": "idle", "actions": [ { "dialogueIntent": "baker.thank", "variantPoolId": "baker.thank" }, { "dialogueIntent": "baker.bye", "variantPoolId": null }, { "dialogueIntent": "baker.bye", "hostEvent": "wave", "variantPoolId": "baker.bye" } ] }""", extra: """{ "id": "baker.thank", "count": 2 }, { "id": "baker.bye", "count": 1 }"""));

        var actions = Written(agent)["states"]![0]!["transitions"]![0]!["actions"]!.AsArray();

        Assert.Equal("baker.thank", actions[0]!.GetValue<string>());
        Assert.Equal("baker.bye", actions[1]!["dialogueIntent"]!.GetValue<string>());

        // CL03: the dialogue has a pool baker.bye, so an action that names none says so (left out, the loader would give it that pool); a host-event action
        // whose pool is its intent leaves the pool out (the loader gives it back).
        Assert.True(actions[1]!.AsObject().ContainsKey("variantPoolId"));
        Assert.Null(actions[1]!["variantPoolId"]);
        Assert.Equal("wave", actions[2]!["hostEvent"]!.GetValue<string>());
        Assert.False(actions[2]!.AsObject().ContainsKey("variantPoolId"));
        AssertRoundTrips(agent);
    }

    [Fact]
    public void VariantPoolsAreLeftOutWhenTheDialogueGivesTheSameOnesAndKeptWhenItDoesNot()
    {
        var derivable = Load(Agent(ThankLong, extra: """{ "id": "baker.thank", "count": 2 }"""));
        var withUnusedPool = Load(Agent(ThankLong, extra: """{ "id": "baker.thank", "count": 2 }, { "id": "baker.hello", "count": 1 }"""));

        Assert.Null(Written(derivable)["variantPools"]);
        Assert.Equal(2, Written(withUnusedPool)["variantPools"]!.AsArray().Count);
        AssertRoundTrips(derivable);
        AssertRoundTrips(withUnusedPool);
    }

    [Fact]
    public void AnAgentWithNoModulesKeepsItsTransitionsAndTheLongFormIsTheShorthandOfItself()
    {
        var agent = Load(Agent($"{ThankLong}, {HelloEvent}", extra: Pools));

        var written = Written(agent);

        Assert.Equal(2, written["states"]![0]!["transitions"]!.AsArray().Count);
        Assert.Null(written["states"]![0]!["transitions"]![0]!["include"]);
        Assert.Null(written["states"]![0]!["transitions"]![1]!["on"]);
        AssertRoundTrips(agent);
    }

    [Fact]
    public void ARunThatEqualsAModulesExpansionBecomesAnInclude()
    {
        var agent = Load(Agent($"{ThankLong}, {HelloEvent}", extra: Pools));

        var transitions = Written(agent, Modules(Pair))["states"]![0]!["transitions"]!.AsArray();

        Assert.Equal("""[{"include":"pair"}]""", transitions.ToJsonString());
        AssertRoundTrips(agent, Modules(Pair));
    }

    [Fact]
    public void TheNpcValueIsFoundAndWrittenOnlyWhenItIsNotTheAgentId()
    {
        var shop = Load(Agent(
            """{ "on": { "intent": "thank", "communicated": true }, "to": "idle", "actions": [ { "dialogueIntent": "shopkeeper.thank", "variantPoolId": "shopkeeper.thank" } ] }""",
            id: "shopkeeper",
            extra: """{ "id": "shopkeeper.thank", "count": 1 }"""));

        var transitions = Written(shop, Modules(Thanks))["states"]![0]!["transitions"]!.AsArray();

        Assert.Equal("""[{"include":"thanks","with":{"npc":"shop"}}]""", transitions.ToJsonString());
        AssertRoundTrips(shop, Modules(Thanks));
    }

    [Fact]
    public void ARunIsOnlyReplacedWhereItEqualsTheExpansionExactly()
    {
        // The same thank transition with another target, then the pair's first transition once: only the exact run is replaced.
        var other = ThankLong.Replace("\"to\": \"idle\"", "\"to\": \"away\"", StringComparison.Ordinal);
        var agent = Load("""{ "agentId": "baker", "initialState": "idle", "states": [ { "id": "idle", "transitions": [ """ + other + ", " + ThankLong + """ ] }, { "id": "away", "transitions": [] } ] }""");

        var transitions = Written(agent, Modules(Thanks))["states"]![0]!["transitions"]!.AsArray();

        Assert.Equal("away", transitions[0]!["to"]!.GetValue<string>());
        Assert.Equal("thanks", transitions[1]!["include"]!.GetValue<string>());
        AssertRoundTrips(agent, Modules(Thanks));
    }

    [Fact]
    public void TheLongestModuleWinsAndTheFirstOnATie()
    {
        var agent = Load(Agent($"{ThankLong}, {HelloEvent}", extra: Pools));

        var longest = Written(agent, Modules(Thanks, Pair))["states"]![0]!["transitions"]!;
        var tie = Written(agent, Modules(Pair, Pair.Replace("\"pair\"", "\"pair2\"", StringComparison.Ordinal)))["states"]![0]!["transitions"]!;

        Assert.Equal("""[{"include":"pair"}]""", longest.ToJsonString());
        Assert.Equal("""[{"include":"pair"}]""", tie.ToJsonString());
    }

    [Fact]
    public void AModuleThatIncludesAnotherMatchesAsItsExpansion()
    {
        var outer = """{ "moduleId": "outer", "transitions": [ { "include": "pair" } ] }""";
        var agent = Load(Agent($"{ThankLong}, {HelloEvent}", extra: Pools));

        var transitions = Written(agent, Modules(outer, Pair))["states"]![0]!["transitions"]!;

        Assert.Equal("""[{"include":"outer"}]""", transitions.ToJsonString());
        AssertRoundTrips(agent, Modules(outer, Pair));
    }

    [Fact]
    public void AModuleThatDoesNotFitIsNeverUsed()
    {
        var agent = Load(Agent(HelloEvent, extra: """{ "id": "baker.hello", "count": 1 }"""));

        Assert.Null(Written(agent, Modules(Thanks, Pair))["states"]![0]!["transitions"]![0]!["include"]);
    }

    [Fact]
    public void ARepeatedRunBecomesAnIncludeEachTime()
    {
        var agent = Load("""{ "agentId": "baker", "initialState": "a", "states": [ { "id": "a", "transitions": [ """ + ThankLong + """ ] }, { "id": "b", "transitions": [ """ + ThankLong.Replace("\"idle\"", "\"a\"", StringComparison.Ordinal) + "," + ThankLong.Replace("\"idle\"", "\"b\"", StringComparison.Ordinal) + """ ] } ] }""".Replace("\"to\": \"idle\"", "\"to\": \"a\"", StringComparison.Ordinal));

        AssertRoundTrips(agent, Modules(Thanks));
    }

    [Fact]
    public void FallbacksAndHostEventTransitionsRoundTrip()
    {
        var agent = Load("""{ "agentId": "baker", "initialState": "idle", "states": [ { "id": "idle", "transitions": [ """ + HelloEvent + """ ], "fallback": { "to": "idle", "actions": [ { "dialogueIntent": "not_understood", "variantPoolId": "not_understood" } ] } } ] }""");

        var written = Written(agent);

        Assert.Equal("not_understood", written["states"]![0]!["fallback"]!["actions"]![0]!.GetValue<string>());
        AssertRoundTrips(agent);
    }

    [Fact]
    public void TheConverterNeverWritesAnyState()
    {
        var agent = Load(Agent($"{ThankLong}, {HelloEvent}", extra: Pools));

        Assert.Null(Written(agent, Modules(Thanks, Pair))["anyState"]);
    }

    [Fact]
    public void TwoModulesWithTheSameIdAreRefused()
    {
        var agent = Load(Agent(ThankLong, extra: """{ "id": "baker.thank", "count": 2 }"""));

        Assert.Throws<ArgumentException>(() => AgentShorthand.Convert(agent, Modules(Thanks, Thanks), Dialogue));
    }
}
