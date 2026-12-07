using System.Text.Json.Nodes;
using Vocaterra.Nlp.Core.Determinism;
using Vocaterra.Nlp.Decision.ConversationAgents;
using Vocaterra.Nlp.Response.Templates;

namespace Vocaterra.Nlp.Content.Tests;

/// <summary>M120: the agent shorthand (modules and includes, anyState, bare pool actions, derived variantPools), one test per form and per refusal.</summary>
public class AgentShorthandTests
{
    private static readonly DialogueCatalog Dialogue = DialogueOf(
        ("baker.thank", 2), ("baker.hello", 1), ("shopkeeper.thank", 3), ("baker.bye", 2), ("not_understood", 2), ("baker_hi", 1), ("baker.wait", 1), ("small_talk.ok", 1), ("odd", 4));

    private const string Thanks = """
        { "moduleId": "thanks", "transitions": [
          { "on": { "intent": "thank", "communicated": true }, "to": "idle", "actions": [ "{npc}_thank" ] } ] }
        """;

    private static DialogueCatalog DialogueOf(params (string Id, int Count)[] pools)
    {
        var node = new JsonObject();
        foreach (var (id, count) in pools)
        {
            var variants = new JsonArray();
            for (var i = 1; i <= count; i++)
            {
                variants.Add(new JsonObject { ["lineId"] = $"{id}.{i}", ["text"] = "hola" });
            }

            node[id] = new JsonObject { ["poolId"] = id, ["variants"] = variants };
        }

        return DialogueCatalog.FromJson(new JsonObject { ["pools"] = node }.ToJsonString());
    }

    private static Dictionary<string, BehaviourModule> Modules(params string[] json)
    {
        return json.Select(BehaviourModule.FromJson).ToDictionary(static module => module.ModuleId, StringComparer.Ordinal);
    }

    private static AgentDefinition Expand(string agent, Dictionary<string, BehaviourModule>? modules = null, DialogueCatalog? dialogue = null)
    {
        return AgentShorthand.Expand(agent, modules ?? Modules(), dialogue ?? Dialogue, "agents/baker.json");
    }

    private static string Fail(string agent, Dictionary<string, BehaviourModule>? modules = null)
    {
        var exception = Assert.Throws<ContentValidationException>(() => Expand(agent, modules));
        return string.Join("\n", exception.Problems);
    }

    private static string Agent(string states, string extra = "", string id = "baker")
    {
        return $$"""{ "agentId": "{{id}}", "initialState": "idle", {{extra}} "states": [ {{states}} ] }""";
    }

    private static string Canon(AgentDefinition definition)
    {
        return CanonicalJson.Serialize(definition with { VariantPools = definition.VariantPools?.OrderBy(static pool => pool.Id, StringComparer.Ordinal).ToList() });
    }

    private static string Pools(AgentDefinition definition)
    {
        return string.Join(",", definition.VariantPools!.Select(static pool => $"{pool.Id}:{pool.Count}"));
    }

    // A state with a greet transition and the explicit pools of a long-form file.
    private const string LongForm = """
        { "agentId": "baker", "initialState": "idle",
          "variantPools": [ { "id": "baker.hello", "count": 1 }, { "id": "baker.thank", "count": 2 } ],
          "states": [ { "id": "idle", "transitions": [
              { "on": { "intent": "greet" }, "to": "idle", "actions": [ { "dialogueIntent": "baker.hello", "variantPoolId": "baker.hello" } ] },
              { "on": { "intent": "thank", "communicated": true }, "to": "idle", "actions": [ { "dialogueIntent": "baker.thank", "variantPoolId": "baker.thank" } ] } ] } ] }
        """;

    [Fact]
    public void TheLongFormLoadsAsBefore()
    {
        var expanded = Expand(LongForm);

        Assert.Equal(CanonicalJson.Serialize(AgentStateMachine.FromJson(LongForm).Definition), CanonicalJson.Serialize(expanded));
    }

    [Fact]
    public void AnIncludeWithoutWithTakesTheAgentIdAsNpc()
    {
        var agent = Agent("""{ "id": "idle", "transitions": [ { "on": { "intent": "greet" }, "to": "idle", "actions": [ "baker.hello" ] }, { "include": "thanks" } ] }""");

        var expanded = Expand(agent, Modules(Thanks));

        Assert.Equal(Canon(AgentStateMachine.FromJson(LongForm).Definition), Canon(expanded));
        Assert.Equal("baker.hello:1,baker.thank:2", Pools(expanded));
    }

    [Fact]
    public void AnIncludeWithNpcFillsThePlaceholder()
    {
        var agent = Agent("""{ "id": "idle", "transitions": [ { "include": "thanks", "with": { "npc": "shop" } } ] }""", id: "shopkeeper");

        var expanded = Expand(agent, Modules(Thanks));

        var action = expanded.States[0].Transitions.Single().Actions.Single();
        Assert.Equal(new AgentActionDefinition("shopkeeper.thank", null, "shopkeeper.thank"), action);
        Assert.Equal("shopkeeper.thank:3", Pools(expanded));
    }

    [Fact]
    public void AnIncludeExpandsInPlaceAndInOrder()
    {
        var module = """{ "moduleId": "pair", "transitions": [ { "on": { "intent": "a" }, "to": "idle", "actions": [ "baker_hi" ] }, { "on": { "intent": "b" }, "to": "idle", "actions": [ "baker.wait" ] } ] }""";
        var agent = Agent("""{ "id": "idle", "transitions": [ { "on": { "intent": "first" }, "to": "idle", "actions": [ "small_talk.ok" ] }, { "include": "pair" }, { "on": { "intent": "last" }, "to": "idle", "actions": [ "small_talk.ok" ] } ] }""");

        var intents = Expand(agent, Modules(module)).States[0].Transitions.Select(static transition => transition.On.Intent);

        Assert.Equal(["first", "a", "b", "last"], intents);
    }

    [Fact]
    public void ANestedIncludeInheritsNpcAndPassesItsOwnValues()
    {
        var inner = """{ "moduleId": "inner", "transitions": [ { "on": { "intent": "thank" }, "to": "idle", "actions": [ "{pool}" ] } ] }""";
        var outer = """{ "moduleId": "outer", "transitions": [ { "include": "inner", "with": { "pool": "{npc}_thank" } }, { "include": "thanks" } ] }""";
        var agent = Agent("""{ "id": "idle", "transitions": [ { "include": "outer" } ] }""");

        var transitions = Expand(agent, Modules(inner, outer, Thanks)).States[0].Transitions;

        Assert.Equal(["baker.thank", "baker.thank"], transitions.Select(static transition => transition.Actions.Single().DialogueIntent));
        Assert.Equal(["thank", "thank"], transitions.Select(static transition => transition.On.Intent));
    }

    [Fact]
    public void ANestedIncludeCanOverrideNpc()
    {
        var outer = """{ "moduleId": "outer", "transitions": [ { "include": "thanks", "with": { "npc": "shop" } } ] }""";
        var agent = Agent("""{ "id": "idle", "transitions": [ { "include": "outer" } ] }""");

        var transitions = Expand(agent, Modules(outer, Thanks)).States[0].Transitions;

        Assert.Equal("shopkeeper.thank", transitions.Single().Actions.Single().DialogueIntent);
    }

    [Fact]
    public void TheAgentPlaceholderIsTheAgentIdWhateverNpcIs()
    {
        var module = """{ "moduleId": "events", "transitions": [ { "onHostEvent": "{agent}.thanked", "to": "idle", "actions": [ "{npc}_thank" ] } ] }""";
        var agent = Agent("""{ "id": "idle", "transitions": [ { "include": "events", "with": { "npc": "shop" } } ] }""", id: "shopkeeper");

        var transition = Expand(agent, Modules(module)).States[0].Transitions.Single();

        Assert.Equal("shopkeeper.thanked", transition.OnHostEvent);
        Assert.Equal("shopkeeper.thank", transition.Actions.Single().DialogueIntent);
    }

    [Fact]
    public void AnyStateStartGoesBeforeAndEndAfterTheStatesOwnTransitions()
    {
        var agent = Agent(
            """
            { "id": "idle", "transitions": [ { "on": { "intent": "greet" }, "to": "idle", "actions": [ "baker.hello" ] } ] },
            { "id": "busy", "transitions": [] }
            """,
            """ "anyState": { "start": [ { "include": "thanks" } ], "end": [ { "on": { "communicated": false }, "to": "idle", "actions": [ "not_understood" ] } ] }, """);

        var definition = Expand(agent, Modules(Thanks));

        Assert.Equal(["thank", "greet", null], definition.States[0].Transitions.Select(static transition => transition.On.Intent));
        Assert.Equal(["thank", null], definition.States[1].Transitions.Select(static transition => transition.On.Intent));
        Assert.False(definition.States[1].Transitions[1].On.Communicated);
    }

    [Fact]
    public void AnyStateExceptLeavesTheListedStatesAlone()
    {
        var agent = Agent(
            """
            { "id": "idle", "transitions": [] },
            { "id": "teaching", "transitions": [ { "on": { "intent": "greet" }, "to": "idle", "actions": [ "baker.hello" ] } ] }
            """,
            """ "anyState": { "start": [ { "include": "thanks" } ], "except": [ "teaching" ] }, """);

        var definition = Expand(agent, Modules(Thanks));

        Assert.Single(definition.States[0].Transitions);
        Assert.Equal(["greet"], definition.States[1].Transitions.Select(static transition => transition.On.Intent));
    }

    [Fact]
    public void AnyStateLeavesFallbacksAlone()
    {
        var agent = Agent(
            """{ "id": "idle", "transitions": [], "fallback": { "actions": [ "not_understood" ] } }""",
            """ "anyState": { "end": [ { "include": "thanks" } ] }, """);

        var state = Expand(agent, Modules(Thanks)).States[0];

        Assert.Single(state.Transitions);
        Assert.Equal("not_understood", state.Fallback!.Actions.Single().VariantPoolId);
        Assert.Null(state.Fallback.To);
    }

    [Fact]
    public void ABarePoolIdIsAnActionWithThatDialogueIntentAndPool()
    {
        var agent = Agent("""{ "id": "idle", "transitions": [ { "onHostEvent": "baker.hi", "to": "idle", "actions": [ "baker.hello", { "dialogueIntent": "baker.bye", "hostEvent": "wave", "variantPoolId": null } ] } ], "fallback": { "to": "idle", "actions": [ "not_understood" ] } }""");

        var state = Expand(agent).States[0];

        Assert.Equal(
            [new AgentActionDefinition("baker.hello", null, "baker.hello"), new AgentActionDefinition("baker.bye", "wave", null)],
            state.Transitions.Single().Actions);
        Assert.Equal(new AgentActionDefinition("not_understood", null, "not_understood"), state.Fallback!.Actions.Single());
    }

    [Fact]
    public void VariantPoolsAreDerivedFromTheDialogueInOrdinalOrder()
    {
        var agent = Agent("""{ "id": "idle", "transitions": [ { "on": { "intent": "x" }, "to": "idle", "actions": [ "baker.thank", "baker.bye", "baker.thank", { "dialogueIntent": "odd", "variantPoolId": null } ] } ], "fallback": { "actions": [ "not_understood" ] } }""");

        var definition = Expand(agent);

        Assert.Equal("baker.bye:2,baker.thank:2,not_understood:2", Pools(definition));
    }

    [Fact]
    public void GivenVariantPoolsAreKeptAsWritten()
    {
        var definition = Expand(LongForm);

        Assert.Equal("baker.hello:1,baker.thank:2", Pools(definition));
    }

    [Fact]
    public void ADerivedPoolCountIsTheDialoguePoolSizeNotOne()
    {
        var agent = Agent("""{ "id": "idle", "transitions": [ { "on": { "intent": "x" }, "to": "idle", "actions": [ { "dialogueIntent": "odd", "variantPoolId": "odd" } ] } ] }""");

        Assert.Equal("odd:4", Pools(Expand(agent)));
    }

    [Fact]
    public void APoolNamedByActionsOfDifferentSizesCannotBeDerived()
    {
        var agent = Agent("""{ "id": "idle", "transitions": [ { "on": { "intent": "x" }, "to": "idle", "actions": [ { "dialogueIntent": "baker.thank", "variantPoolId": "shared" }, { "dialogueIntent": "baker.hello", "variantPoolId": "shared" } ] } ] }""");

        var problems = Fail(agent);

        Assert.Contains("agents/baker.json: variant pool 'shared'", problems, StringComparison.Ordinal);
    }

    [Fact]
    public void AnUnknownModuleIsRefusedNamingTheFileAndTheState()
    {
        var problems = Fail(Agent("""{ "id": "idle", "transitions": [ { "include": "nope" } ] }"""));

        Assert.Equal("agents/baker.json: state 'idle': unknown module 'nope' (expected behaviours/nope.json).", problems);
    }

    [Fact]
    public void APlaceholderWithoutAValueIsRefused()
    {
        var module = """{ "moduleId": "m", "transitions": [ { "on": { "intent": "{what}" }, "to": "idle", "actions": [ "{npc}_thank" ] } ] }""";

        var problems = Fail(Agent("""{ "id": "idle", "transitions": [ { "include": "m" } ] }"""), Modules(module));

        Assert.Equal("agents/baker.json: state 'idle': include 'm' has no value for '{what}' (pass it in 'with').", problems);
    }

    [Fact]
    public void AWithKeyTheModuleNeverUsesIsRefused()
    {
        var problems = Fail(Agent("""{ "id": "idle", "transitions": [ { "include": "thanks", "with": { "typo": "x" } } ] }"""), Modules(Thanks));

        Assert.Equal("agents/baker.json: state 'idle': include 'thanks' passes 'typo', which module 'thanks' never uses.", problems);
    }

    [Fact]
    public void AnIncludeCycleIsRefused()
    {
        var a = """{ "moduleId": "a", "transitions": [ { "include": "b" } ] }""";
        var b = """{ "moduleId": "b", "transitions": [ { "include": "a" } ] }""";

        var problems = Fail(Agent("""{ "id": "idle", "transitions": [ { "include": "a" } ] }"""), Modules(a, b));

        Assert.Contains("state 'idle' (in module 'b'): include cycle a -> b -> a.", problems, StringComparison.Ordinal);
    }

    [Fact]
    public void AModuleThatIncludesItselfIsRefused()
    {
        var self = """{ "moduleId": "self", "transitions": [ { "include": "self" } ] }""";

        var problems = Fail(Agent("""{ "id": "idle", "transitions": [ { "include": "self" } ] }"""), Modules(self));

        Assert.Contains("include cycle self -> self.", problems, StringComparison.Ordinal);
    }

    [Fact]
    public void CheckModulesFindsACycleAndAnUnknownModuleWhetherOrNotAnAgentUsesThem()
    {
        var problems = AgentShorthand.CheckModules(Modules(
            """{ "moduleId": "a", "transitions": [ { "include": "b" } ] }""",
            """{ "moduleId": "b", "transitions": [ { "include": "a" } ] }""",
            """{ "moduleId": "c", "transitions": [ { "include": "gone" } ] }"""));

        Assert.Contains(problems, static problem => problem.StartsWith("behaviours/a.json:", StringComparison.Ordinal) && problem.Contains("include cycle", StringComparison.Ordinal));
        Assert.Contains(problems, static problem => problem.StartsWith("behaviours/c.json:", StringComparison.Ordinal) && problem.Contains("unknown module 'gone'", StringComparison.Ordinal));
    }

    [Fact]
    public void AnAgentCannotSetTheAgentPlaceholder()
    {
        var module = """{ "moduleId": "m", "transitions": [ { "onHostEvent": "{agent}.x", "to": "idle", "actions": [ "small_talk.ok" ] } ] }""";

        var problems = Fail(Agent("""{ "id": "idle", "transitions": [ { "include": "m", "with": { "agent": "other" } } ] }"""), Modules(module));

        Assert.Contains("sets 'agent'", problems, StringComparison.Ordinal);
    }

    [Fact]
    public void AnyStateWithAnUnknownExceptStateOrKeyIsRefused()
    {
        var states = """{ "id": "idle", "transitions": [] }""";

        Assert.Contains("anyState.except names unknown state 'gone'", Fail(Agent(states, """ "anyState": { "except": [ "gone" ] }, """)), StringComparison.Ordinal);
        Assert.Contains("anyState has an unknown key 'strt'", Fail(Agent(states, """ "anyState": { "strt": [] }, """)), StringComparison.Ordinal);
    }

    [Fact]
    public void AnUnknownModuleInAnyStateIsNamedOnceNotOncePerState()
    {
        var agent = Agent("""{ "id": "idle", "transitions": [] }, { "id": "busy", "transitions": [] }""", """ "anyState": { "start": [ { "include": "nope" } ] }, """);

        Assert.Equal("agents/baker.json: anyState.start: unknown module 'nope' (expected behaviours/nope.json).", Fail(agent));
    }

    [Fact]
    public void AnIncludeWithAnUnknownKeyIsRefused()
    {
        var problems = Fail(Agent("""{ "id": "idle", "transitions": [ { "include": "thanks", "wiht": {} } ] }"""), Modules(Thanks));

        Assert.Contains("an include has an unknown key 'wiht'", problems, StringComparison.Ordinal);
    }

    [Fact]
    public void AModuleFileMustHaveAnIdAndTransitions()
    {
        Assert.ThrowsAny<System.Text.Json.JsonException>(() => BehaviourModule.FromJson("""{ "transitions": [] }"""));
        Assert.ThrowsAny<System.Text.Json.JsonException>(() => BehaviourModule.FromJson("""{ "moduleId": "m" }"""));
        Assert.ThrowsAny<System.Text.Json.JsonException>(() => BehaviourModule.FromJson("""{ "moduleId": "m", "transitions": [ 3 ] }"""));
        Assert.ThrowsAny<System.Text.Json.JsonException>(() => BehaviourModule.FromJson("""{ "moduleId": "m", "transitions": [], "extra": 1 }"""));
    }

    [Fact]
    public void ExpansionIsDeterministic()
    {
        var agent = Agent("""{ "id": "idle", "transitions": [ { "include": "thanks" } ] }""");

        Assert.Equal(Canon(Expand(agent, Modules(Thanks))), Canon(Expand(agent, Modules(Thanks))));
    }

    // ---- CL03 (M121): the action default

    private static string OneAction(string action)
    {
        return Agent($$"""{ "id": "idle", "transitions": [ { "on": { "intent": "x" }, "to": "idle", "actions": [ {{action}} ] } ] }""");
    }

    [Fact]
    public void AnActionThatLeavesOutVariantPoolIdGetsItsDialogueIntent_WhenTheDialogueHasAPoolOfThatId()
    {
        var definition = Expand(OneAction("""{ "dialogueIntent": "baker.bye", "hostEvent": "wave" }"""));

        Assert.Equal(new AgentActionDefinition("baker.bye", "wave", "baker.bye"), definition.States[0].Transitions.Single().Actions.Single());
        Assert.Equal("baker.bye:2", Pools(definition));
    }

    [Fact]
    public void AnActionThatLeavesOutVariantPoolIdKeepsNone_WhenTheDialogueHasNoPoolOfThatId()
    {
        var definition = Expand(OneAction("""{ "dialogueIntent": "host_only", "hostEvent": "wave" }"""));

        Assert.Null(definition.States[0].Transitions.Single().Actions.Single().VariantPoolId);
        Assert.Equal(string.Empty, Pools(definition));
    }

    [Fact]
    public void ANullVariantPoolIdMeansNone_EvenWhenTheDialogueHasThePool()
    {
        var definition = Expand(OneAction("""{ "dialogueIntent": "baker.bye", "hostEvent": "wave", "variantPoolId": null }"""));

        Assert.Null(definition.States[0].Transitions.Single().Actions.Single().VariantPoolId);
        Assert.Equal(string.Empty, Pools(definition));
    }

    [Fact]
    public void AWrittenVariantPoolIdIsKept_AndWithoutADialogueNoActionGetsAPool()
    {
        var written = Expand(OneAction("""{ "dialogueIntent": "baker.bye", "variantPoolId": "baker.thank" }"""));
        var noDialogue = AgentShorthand.Expand(OneAction("""{ "dialogueIntent": "baker.bye" }"""), Modules(), null, "agents/x.json");

        Assert.Equal("baker.thank", written.States[0].Transitions.Single().Actions.Single().VariantPoolId);
        Assert.Null(noDialogue.States[0].Transitions.Single().Actions.Single().VariantPoolId);
    }
}
