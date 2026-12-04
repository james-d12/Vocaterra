using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Vocaterra.Nlp.Core.Determinism;
using Vocaterra.Nlp.Decision.ConversationAgents;
using Vocaterra.Nlp.Response.Templates;

namespace Vocaterra.Nlp.Content;

public static partial class AgentShorthand
{
    private static readonly JsonSerializerOptions Indented = new() { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    /// <summary>
    /// Writes an agent in the shorthand. Each action that is a pool id (no host event, <c>variantPoolId</c> equal to the <c>dialogueIntent</c>) is written as a
    /// string; <c>variantPools</c> is left out when the pools the dialogue derives are the ones the agent lists (the order of the list does not matter to an
    /// agent, so it is not kept); and each run of a state's transitions that equals the expansion of a module (with some values for its placeholders) becomes
    /// an include, the longest run first and the first module on a tie. It never invents a module and never writes <c>anyState</c>: the modules are the
    /// caller's choice. <see cref="Expand"/> of the result with the same modules and dialogue gives back the agent, apart from the order of the pools.
    /// </summary>
    /// <param name="agent">The agent as loaded.</param>
    /// <param name="modules">The modules that may be included.</param>
    /// <param name="dialogue">The bundle's dialogue catalog (the pool sizes).</param>
    /// <returns>The text of the agent file, indented.</returns>
    public static string Convert(AgentDefinition agent, IReadOnlyCollection<BehaviourModule> modules, DialogueCatalog dialogue)
    {
        ArgumentNullException.ThrowIfNull(agent);
        ArgumentNullException.ThrowIfNull(modules);
        ArgumentNullException.ThrowIfNull(dialogue);
        var byId = new Dictionary<string, BehaviourModule>(StringComparer.Ordinal);
        foreach (var module in modules)
        {
            if (!byId.TryAdd(module.ModuleId, module))
            {
                throw new ArgumentException($"Two modules are called '{module.ModuleId}'.", nameof(modules));
            }
        }

        var templates = modules.Select(module => Template(module, byId)).Where(static template => template is { Transitions.Count: > 0 }).Select(static template => template!).ToList();
        var root = new JsonObject { ["agentId"] = agent.AgentId, ["initialState"] = agent.InitialState };
        var derived = DerivePools(agent.States, dialogue, out var conflict);
        if (conflict is not null || !SamePools(agent.VariantPools, derived))
        {
            var pools = new JsonArray();
            foreach (var pool in agent.VariantPools ?? [])
            {
                pools.Add(new JsonObject { ["id"] = pool.Id, ["count"] = pool.Count });
            }

            root["variantPools"] = pools;
        }

        var states = new JsonArray();
        foreach (var state in agent.States)
        {
            var node = new JsonObject
            {
                ["id"] = state.Id,
                ["transitions"] = ConvertTransitions(agent.AgentId, state.Transitions, templates, byId, dialogue),
            };
            if (state.Fallback is { } fallback)
            {
                var fallbackNode = new JsonObject();
                if (fallback.To is not null)
                {
                    fallbackNode["to"] = fallback.To;
                }

                fallbackNode["actions"] = ActionsNode(fallback.Actions, dialogue);
                node["fallback"] = fallbackNode;
            }

            states.Add(node);
        }

        root["states"] = states;
        return root.ToJsonString(Indented);
    }

    private static bool SamePools(IReadOnlyList<VariantPoolDefinition>? given, List<VariantPoolDefinition> derived)
    {
        var listed = (given ?? []).OrderBy(static pool => pool.Id, StringComparer.Ordinal).ToList();
        return listed.Count == derived.Count && listed.Zip(derived).All(static pair => pair.First == pair.Second);
    }

    private sealed record ModuleTemplate(BehaviourModule Module, IReadOnlyList<JsonNode> Transitions);

    // The module's transitions with its nested includes expanded and its own placeholders kept, in the canonical shape of a serialized AgentTransition.
    private static ModuleTemplate? Template(BehaviourModule module, Dictionary<string, BehaviourModule> modules)
    {
        var problems = new List<string>();
        var expander = new Expander("{agent}", modules, symbolic: true, module.ModuleId, problems);
        var expanded = expander.ExpandList([new JsonObject { ["include"] = module.ModuleId }], "{npc}", [], "template");
        if (problems.Count > 0)
        {
            return null;
        }

        try
        {
            return new ModuleTemplate(module, expanded.Select(static node => Canonical(ToTransition(node))).ToList());
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static AgentTransition ToTransition(JsonNode? node)
    {
        NormalizeActions(node, null);
        return CanonicalJson.Deserialize<AgentTransition>(node!.ToJsonString());
    }

    private static JsonNode Canonical(AgentTransition transition)
    {
        return JsonNode.Parse(CanonicalJson.Serialize(transition))!;
    }

    private static JsonArray ConvertTransitions(string agentId, IReadOnlyList<AgentTransition> transitions, List<ModuleTemplate> templates, Dictionary<string, BehaviourModule> modules, DialogueCatalog dialogue)
    {
        var actual = transitions.Select(Canonical).ToList();
        var result = new JsonArray();
        var i = 0;
        while (i < transitions.Count)
        {
            JsonObject? include = null;
            var length = 0;
            foreach (var template in templates)
            {
                var count = template.Transitions.Count;
                if (count <= length || i + count > transitions.Count)
                {
                    continue;
                }

                var candidate = TryInclude(agentId, template, actual, i, modules);
                if (candidate is not null)
                {
                    include = candidate;
                    length = count;
                }
            }

            if (include is null)
            {
                result.Add(TransitionNode(transitions[i], dialogue));
                i++;
            }
            else
            {
                result.Add(include);
                i += length;
            }
        }

        return result;
    }

    // The include that expands to the run of transitions at the position, or null when the module does not fit there.
    private static JsonObject? TryInclude(string agentId, ModuleTemplate template, List<JsonNode> actual, int start, Dictionary<string, BehaviourModule> modules)
    {
        var binds = new Dictionary<string, string>(StringComparer.Ordinal) { [AgentName] = agentId };
        for (var k = 0; k < template.Transitions.Count; k++)
        {
            if (!Unify(template.Transitions[k], actual[start + k], binds))
            {
                return null;
            }
        }

        var include = new JsonObject { ["include"] = template.Module.ModuleId };
        var with = new JsonObject();
        foreach (var pair in binds.OrderBy(static pair => pair.Key, StringComparer.Ordinal))
        {
            if (pair.Key == AgentName || (pair.Key == NpcName && pair.Value == agentId))
            {
                continue;
            }

            with[pair.Key] = pair.Value;
        }

        if (with.Count > 0)
        {
            include["with"] = with;
        }

        // The unification finds the values; the expansion decides whether they are right.
        var problems = new List<string>();
        var expander = new Expander(agentId, modules, symbolic: false, template.Module.ModuleId, problems);
        var expanded = expander.ExpandList([include.DeepClone()], agentId, [], "convert");
        if (problems.Count > 0 || expanded.Count != template.Transitions.Count)
        {
            return null;
        }

        try
        {
            for (var k = 0; k < expanded.Count; k++)
            {
                if (!JsonNode.DeepEquals(Canonical(ToTransition(expanded[k])), actual[start + k]))
                {
                    return null;
                }
            }
        }
        catch (JsonException)
        {
            return null;
        }

        return include;
    }

    private static bool Unify(JsonNode? template, JsonNode? actual, Dictionary<string, string> binds)
    {
        switch (template)
        {
            case JsonObject templateObject:
                if (actual is not JsonObject actualObject || templateObject.Count != actualObject.Count)
                {
                    return false;
                }

                foreach (var pair in templateObject)
                {
                    if (!actualObject.TryGetPropertyValue(pair.Key, out var value) || !Unify(pair.Value, value, binds))
                    {
                        return false;
                    }
                }

                return true;
            case JsonArray templateArray:
                if (actual is not JsonArray actualArray || templateArray.Count != actualArray.Count)
                {
                    return false;
                }

                for (var i = 0; i < templateArray.Count; i++)
                {
                    if (!Unify(templateArray[i], actualArray[i], binds))
                    {
                        return false;
                    }
                }

                return true;
            case JsonValue templateValue when templateValue.TryGetValue<string>(out var pattern):
                return actual is JsonValue actualValue && actualValue.TryGetValue<string>(out var text) && UnifyString(pattern, text, binds);
            default:
                return JsonNode.DeepEquals(template, actual);
        }
    }

    // The pattern's placeholders match any non-empty text; one already bound (or met earlier in the pattern) must match the same text again.
    private static bool UnifyString(string pattern, string text, Dictionary<string, string> binds)
    {
        var matches = Placeholder().Matches(pattern);
        if (matches.Count == 0)
        {
            return string.Equals(pattern, text, StringComparison.Ordinal);
        }

        var expression = new System.Text.StringBuilder("^");
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var position = 0;
        foreach (Match match in matches)
        {
            expression.Append(Regex.Escape(pattern[position..match.Index]));
            var name = match.Groups[1].Value;
            if (binds.TryGetValue(name, out var bound))
            {
                expression.Append(Regex.Escape(bound));
            }
            else if (seen.Add(name))
            {
                expression.Append("(?<g_").Append(name).Append(">.+?)");
            }
            else
            {
                expression.Append("\\k<g_").Append(name).Append('>');
            }

            position = match.Index + match.Length;
        }

        expression.Append(Regex.Escape(pattern[position..])).Append('$');
        var found = Regex.Match(text, expression.ToString(), RegexOptions.CultureInvariant | RegexOptions.Singleline);
        if (!found.Success)
        {
            return false;
        }

        foreach (var name in seen)
        {
            binds[name] = found.Groups["g_" + name].Value;
        }

        return true;
    }

    private static JsonObject TransitionNode(AgentTransition transition, DialogueCatalog dialogue)
    {
        var node = new JsonObject();
        if (transition.OnHostEvent is null || !IsEmpty(transition.On))
        {
            var on = new JsonObject();
            var condition = transition.On ?? new AgentCondition();
            if (condition.Intent is not null)
            {
                on["intent"] = condition.Intent;
            }

            if (condition.AnyErrorTag is not null)
            {
                on["anyErrorTag"] = new JsonArray(condition.AnyErrorTag.Select(static tag => (JsonNode?)JsonValue.Create(tag)).ToArray());
            }

            if (condition.NoErrorTag is not null)
            {
                on["noErrorTag"] = new JsonArray(condition.NoErrorTag.Select(static tag => (JsonNode?)JsonValue.Create(tag)).ToArray());
            }

            if (condition.Communicated is { } communicated)
            {
                on["communicated"] = communicated;
            }

            if (condition.Negated is { } negated)
            {
                on["negated"] = negated;
            }

            node["on"] = on;
        }

        if (transition.OnHostEvent is not null)
        {
            node["onHostEvent"] = transition.OnHostEvent;
        }

        node["to"] = transition.To;
        node["actions"] = ActionsNode(transition.Actions, dialogue);
        return node;
    }

    private static bool IsEmpty(AgentCondition? condition)
    {
        return condition is null || condition == new AgentCondition();
    }

    // An action that names no pool is written with an explicit null when a dialogue pool of its intent exists (left out, the loader would give it that pool, and a
    // pool adds a draw); a host-event action whose pool is its intent is written without the pool when that pool exists (the loader gives it back).
    private static JsonArray ActionsNode(IReadOnlyList<AgentActionDefinition> actions, DialogueCatalog dialogue)
    {
        var result = new JsonArray();
        foreach (var action in actions)
        {
            if (action.HostEvent is null && action.VariantPoolId is { } pool && string.Equals(pool, action.DialogueIntent, StringComparison.Ordinal))
            {
                result.Add(JsonValue.Create(pool));
                continue;
            }

            var node = new JsonObject { ["dialogueIntent"] = action.DialogueIntent };
            if (action.HostEvent is not null)
            {
                node["hostEvent"] = action.HostEvent;
            }

            var intentHasPool = dialogue.TryGetPool(action.DialogueIntent, out _);
            if (action.VariantPoolId is null)
            {
                if (intentHasPool)
                {
                    node["variantPoolId"] = null;
                }
            }
            else if (!(intentHasPool && string.Equals(action.VariantPoolId, action.DialogueIntent, StringComparison.Ordinal)))
            {
                node["variantPoolId"] = action.VariantPoolId;
            }

            result.Add(node);
        }

        return result;
    }
}
