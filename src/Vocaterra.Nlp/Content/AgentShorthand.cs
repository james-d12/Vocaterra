using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Vocaterra.Nlp.Core.Determinism;
using Vocaterra.Nlp.Decision.ConversationAgents;
using Vocaterra.Nlp.Response.Templates;

namespace Vocaterra.Nlp.Content;

/// <summary>
/// The agent shorthand (M109): a way to write an agent file shorter that loads to exactly the objects the long form loads to. Today's long form stays valid.
/// <list type="bullet">
/// <item>A transitions list (of a state, of <c>anyState</c>, of a module) may hold <c>{ "include": "&lt;moduleId&gt;", "with": { "name": "value" } }</c>
/// where a transition may stand. It expands, in place and in order, to the transitions of the module <c>behaviours/&lt;moduleId&gt;.json</c> with every
/// <c>{name}</c> in their string values replaced. <c>{npc}</c> is the include's <c>npc</c> value: a <c>with</c> may give it only when the module uses
/// <c>{npc}</c> or includes other modules, and otherwise it is the enclosing include's (the agent's id at the top). <c>{agent}</c> is always the agent's id,
/// and a <c>with</c> key that the module never uses is refused.</item>
/// <item><c>"anyState": { "start": [...], "end": [...], "except": ["stateId"] }</c> puts the <c>start</c> elements before and the <c>end</c> elements after the
/// transitions of every state but the listed ones.</item>
/// <item>An action may be a string, a pool id: <c>"baker_thank"</c> is <c>{ "dialogueIntent": "baker_thank", "variantPoolId": "baker_thank" }</c>.</item>
/// <item>An object action may leave out <c>variantPoolId</c>: it is then the <c>dialogueIntent</c> when the dialogue has a pool of that id, and none when it has not;
/// <c>"variantPoolId": null</c> says none whatever the dialogue has (CL03, M110).</item>
/// <item><c>variantPools</c> may be left out: the pools are the ones the actions name, each as large as the dialogue pool of its action, in ordinal order.</item>
/// </list>
/// Expansion is pure: the same text, modules and dialogue always give the same definition.
/// </summary>
public static partial class AgentShorthand
{
    private const string AgentName = "agent";
    private const string NpcName = "npc";

    /// <summary>Expands an agent file (long form, shorthand, or a mix) to its definition.</summary>
    /// <param name="agentJson">The text of the agent file.</param>
    /// <param name="modules">The behaviour modules by id.</param>
    /// <param name="dialogue">The dialogue catalog the derived <c>variantPools</c> take their sizes from; null derives a count of 1 for every pool.</param>
    /// <param name="where">The file's path in the bundle, which every problem names.</param>
    /// <exception cref="ContentValidationException">A module is unknown, a placeholder has no value, a <c>with</c> key is never used, includes cycle, or <c>anyState</c> is malformed.</exception>
    /// <exception cref="JsonException">The text is not an agent after expansion.</exception>
    public static AgentDefinition Expand(string agentJson, IReadOnlyDictionary<string, BehaviourModule> modules, DialogueCatalog? dialogue, string where)
    {
        ArgumentNullException.ThrowIfNull(agentJson);
        ArgumentNullException.ThrowIfNull(modules);
        ArgumentNullException.ThrowIfNull(where);
        if (JsonNode.Parse(agentJson) is not JsonObject root)
        {
            throw new JsonException("An agent must be a JSON object.");
        }

        var problems = new List<string>();
        var agentId = root["agentId"] is JsonValue idValue && idValue.TryGetValue<string>(out var id) ? id : string.Empty;
        var expander = new Expander(agentId, modules, symbolic: false, where, problems, dialogue);
        expander.ExpandAgent(root);
        if (problems.Count > 0)
        {
            throw new ContentValidationException(problems);
        }

        var definition = CanonicalJson.Deserialize<AgentDefinition>(root.ToJsonString());
        if (definition.VariantPools is null)
        {
            var pools = DerivePools(definition.States, dialogue, out var conflict);
            if (conflict is not null)
            {
                throw new ContentValidationException([$"{where}: {conflict}"]);
            }

            definition = definition with { VariantPools = pools };
        }

        return definition;
    }

    /// <summary>
    /// Checks the modules on their own: an include of a module that does not exist, and a cycle of includes, are reported whether or not an agent uses the
    /// module. Returns one problem per fault, each naming the module's file.
    /// </summary>
    public static IReadOnlyList<string> CheckModules(IReadOnlyDictionary<string, BehaviourModule> modules)
    {
        ArgumentNullException.ThrowIfNull(modules);
        var problems = new List<string>();
        foreach (var module in modules.Values.OrderBy(static module => module.ModuleId, StringComparer.Ordinal))
        {
            var expander = new Expander("agent", modules, symbolic: true, ContentPaths.BehaviourFolder + module.ModuleId + ".json", problems);
            expander.ExpandList(module.Transitions, "{npc}", [module.ModuleId], "transitions");
        }

        return problems;
    }

    /// <summary>
    /// The pools an agent's actions name, each with the size of the dialogue pool of the action that names it, ordered by id. A pool no dialogue pool backs
    /// gets a count of 1 (the validator names the missing dialogue intent).
    /// </summary>
    internal static List<VariantPoolDefinition> DerivePools(IReadOnlyList<AgentStateDefinition> states, DialogueCatalog? dialogue, out string? conflict)
    {
        var sizes = new SortedDictionary<string, int>(StringComparer.Ordinal);
        var unknown = new SortedSet<string>(StringComparer.Ordinal);
        conflict = null;
        foreach (var state in states)
        {
            var actions = (state?.Transitions ?? []).SelectMany(static transition => transition?.Actions ?? [])
                .Concat(state?.Fallback?.Actions ?? []);
            foreach (var action in actions)
            {
                if (action?.VariantPoolId is not { } poolId)
                {
                    continue;
                }

                if (dialogue is null || !dialogue.TryGetPool(action.DialogueIntent ?? string.Empty, out var pool))
                {
                    unknown.Add(poolId);
                    continue;
                }

                if (sizes.TryGetValue(poolId, out var known) && known != pool.Variants.Count)
                {
                    conflict ??= $"variant pool '{poolId}' is named by actions whose dialogue pools have {known} and {pool.Variants.Count} variants; list variantPools to say which count it has.";
                }

                sizes[poolId] = pool.Variants.Count;
            }
        }

        foreach (var poolId in unknown)
        {
            sizes.TryAdd(poolId, 1);
        }

        return sizes.Select(static pair => new VariantPoolDefinition(pair.Key, pair.Value)).ToList();
    }

    [GeneratedRegex(@"\{([A-Za-z_][A-Za-z0-9_]*)\}", RegexOptions.CultureInvariant)]
    private static partial Regex Placeholder();

    private static bool IsInclude(JsonNode? node)
    {
        return node is JsonObject obj && obj.ContainsKey("include");
    }

    private static void CollectNames(JsonNode? node, HashSet<string> names)
    {
        switch (node)
        {
            case JsonObject obj:
                foreach (var pair in obj)
                {
                    CollectNames(pair.Value, names);
                }

                break;
            case JsonArray array:
                foreach (var element in array)
                {
                    CollectNames(element, names);
                }

                break;
            case JsonValue value when value.TryGetValue<string>(out var text):
                foreach (Match match in Placeholder().Matches(text))
                {
                    names.Add(match.Groups[1].Value);
                }

                break;
            default:
                break;
        }
    }

    // A copy of the node with each {name} that has a value replaced; a name without a value stays and is reported through unbound.
    private static JsonNode? Substitute(JsonNode? node, Dictionary<string, string> values, HashSet<string> unbound)
    {
        switch (node)
        {
            case JsonObject obj:
                var copy = new JsonObject();
                foreach (var pair in obj)
                {
                    copy[pair.Key] = Substitute(pair.Value, values, unbound);
                }

                return copy;
            case JsonArray array:
                var items = new JsonArray();
                foreach (var element in array)
                {
                    items.Add(Substitute(element, values, unbound));
                }

                return items;
            case JsonValue value when value.TryGetValue<string>(out var text):
                return JsonValue.Create(Placeholder().Replace(text, match =>
                {
                    var name = match.Groups[1].Value;
                    if (values.TryGetValue(name, out var replacement))
                    {
                        return replacement;
                    }

                    unbound.Add(name);
                    return match.Value;
                }));
            default:
                return node?.DeepClone();
        }
    }

    // A string action becomes the pair; an object action that leaves out variantPoolId gets its dialogueIntent when the dialogue has a pool of that id
    // (an explicit null stays null, and with no dialogue to ask nothing is added: an action that names no pool keeps none).
    private static void NormalizeActions(JsonNode? holder, DialogueCatalog? dialogue)
    {
        if (holder is JsonObject obj && obj["actions"] is JsonArray actions)
        {
            for (var i = 0; i < actions.Count; i++)
            {
                if (actions[i] is JsonValue value && value.TryGetValue<string>(out var poolId))
                {
                    actions[i] = new JsonObject { ["dialogueIntent"] = poolId, ["variantPoolId"] = poolId };
                }
                else if (dialogue is not null
                    && actions[i] is JsonObject action
                    && !action.ContainsKey("variantPoolId")
                    && action["dialogueIntent"] is JsonValue intent
                    && intent.TryGetValue<string>(out var dialogueIntent)
                    && dialogue.TryGetPool(dialogueIntent, out _))
                {
                    action["variantPoolId"] = dialogueIntent;
                }
            }
        }
    }

    private sealed class Expander(string agentId, IReadOnlyDictionary<string, BehaviourModule> modules, bool symbolic, string where, List<string> problems, DialogueCatalog? dialogue = null)
    {
        // A symbolic expansion (the converter's templates) keeps the built-in names as placeholders instead of filling them in.
        private string AgentValue => symbolic ? "{agent}" : agentId;

        public void ExpandAgent(JsonObject root)
        {
            if (root["states"] is not JsonArray states)
            {
                root.Remove("anyState");
                return;
            }

            List<JsonNode?> start = [];
            List<JsonNode?> end = [];
            HashSet<string> except = new(StringComparer.Ordinal);
            if (root["anyState"] is { } any)
            {
                ReadAnyState(any, states, start, end, except);
            }

            root.Remove("anyState");
            foreach (var node in states)
            {
                if (node is not JsonObject state || state["transitions"] is not JsonArray transitions)
                {
                    continue;
                }

                var stateId = state["id"] is JsonValue idValue && idValue.TryGetValue<string>(out var id) ? id : string.Empty;
                var context = $"state '{stateId}'";
                var expanded = new JsonArray();
                var skip = except.Contains(stateId);
                if (!skip)
                {
                    foreach (var element in start)
                    {
                        expanded.Add(element?.DeepClone());
                    }
                }

                foreach (var element in ExpandList(transitions, agentId, [], context))
                {
                    expanded.Add(element);
                }

                if (!skip)
                {
                    foreach (var element in end)
                    {
                        expanded.Add(element?.DeepClone());
                    }
                }

                foreach (var transition in expanded)
                {
                    NormalizeActions(transition, dialogue);
                }

                state["transitions"] = expanded;
                NormalizeActions(state["fallback"], dialogue);
            }
        }

        private void ReadAnyState(JsonNode any, JsonArray states, List<JsonNode?> start, List<JsonNode?> end, HashSet<string> except)
        {
            if (any is not JsonObject obj)
            {
                problems.Add($"{where}: anyState must be an object with start, end and except.");
                return;
            }

            foreach (var key in obj.Select(static pair => pair.Key))
            {
                if (key is not ("start" or "end" or "except"))
                {
                    problems.Add($"{where}: anyState has an unknown key '{key}' (expected start, end and except).");
                }
            }

            ReadAnyStateList(obj, "start", start);
            ReadAnyStateList(obj, "end", end);
            if (obj["except"] is { } exceptNode)
            {
                var stateIds = states.Select(static node => node is JsonObject s && s["id"] is JsonValue v && v.TryGetValue<string>(out var id) ? id : null).ToHashSet(StringComparer.Ordinal);
                if (exceptNode is not JsonArray list)
                {
                    problems.Add($"{where}: anyState.except must be an array of state ids.");
                    return;
                }

                foreach (var element in list)
                {
                    if (element is JsonValue value && value.TryGetValue<string>(out var stateId))
                    {
                        except.Add(stateId);
                        if (!stateIds.Contains(stateId))
                        {
                            problems.Add($"{where}: anyState.except names unknown state '{stateId}'.");
                        }
                    }
                    else
                    {
                        problems.Add($"{where}: anyState.except must be an array of state ids.");
                    }
                }
            }
        }

        private void ReadAnyStateList(JsonObject obj, string key, List<JsonNode?> target)
        {
            if (obj[key] is not { } node)
            {
                return;
            }

            if (node is not JsonArray list)
            {
                problems.Add($"{where}: anyState.{key} must be an array of transitions and includes.");
                return;
            }

            // Expanded once: the result does not depend on the state, so each state gets a copy.
            target.AddRange(ExpandList(list, agentId, [], $"anyState.{key}"));
        }

        /// <summary>Expands the elements in order: an include becomes its module's transitions (recursively), any other element is copied.</summary>
        public List<JsonNode?> ExpandList(JsonArray elements, string npc, List<string> stack, string context)
        {
            var result = new List<JsonNode?>();
            foreach (var element in elements)
            {
                if (!IsInclude(element))
                {
                    result.Add(element?.DeepClone());
                    continue;
                }

                ExpandInclude((JsonObject)element!, npc, stack, context, result);
            }

            return result;
        }

        private void Report(string context, List<string> stack, string message)
        {
            var via = stack.Count > 0 ? $" (in module '{stack[^1]}')" : string.Empty;
            problems.Add($"{where}: {context}{via}: {message}");
        }

        private void ExpandInclude(JsonObject include, string inheritedNpc, List<string> stack, string context, List<JsonNode?> result)
        {
            foreach (var key in include.Select(static pair => pair.Key))
            {
                if (key is not ("include" or "with"))
                {
                    Report(context, stack, $"an include has an unknown key '{key}' (expected include and with).");
                }
            }

            if (include["include"] is not JsonValue nameValue || !nameValue.TryGetValue<string>(out var name) || name.Length == 0)
            {
                Report(context, stack, "an include must name a module as a string.");
                return;
            }

            var values = new Dictionary<string, string>(StringComparer.Ordinal);
            if (include["with"] is { } with)
            {
                if (with is not JsonObject withObject)
                {
                    Report(context, stack, $"the 'with' of include '{name}' must be an object of string values.");
                    return;
                }

                foreach (var pair in withObject)
                {
                    if (pair.Value is JsonValue value && value.TryGetValue<string>(out var text))
                    {
                        values[pair.Key] = text;
                    }
                    else
                    {
                        Report(context, stack, $"the value of '{pair.Key}' in the 'with' of include '{name}' must be a string.");
                        return;
                    }
                }
            }

            if (!modules.TryGetValue(name, out var module))
            {
                Report(context, stack, $"unknown module '{name}' (expected {ContentPaths.BehaviourFolder}{name}.json).");
                return;
            }

            if (stack.Contains(name, StringComparer.Ordinal))
            {
                Report(context, stack, $"include cycle {string.Join(" -> ", stack.SkipWhile(item => !string.Equals(item, name, StringComparison.Ordinal)).Append(name))}.");
                return;
            }

            if (values.ContainsKey(AgentName))
            {
                Report(context, stack, $"include '{name}' sets 'agent', which is always the agent's id.");
                return;
            }

            var used = new HashSet<string>(StringComparer.Ordinal);
            CollectNames(module.Transitions, used);
            var nests = module.Transitions.Any(IsInclude);
            foreach (var key in values.Keys.Order(StringComparer.Ordinal))
            {
                if (!used.Contains(key) && !(nests && key == NpcName))
                {
                    Report(context, stack, $"include '{name}' passes '{key}', which module '{name}' never uses.");
                }
            }

            var npc = values.TryGetValue(NpcName, out var given) ? given : inheritedNpc;
            values[NpcName] = npc;
            values[AgentName] = AgentValue;
            var unbound = new HashSet<string>(StringComparer.Ordinal);
            var body = (JsonArray)Substitute(module.Transitions, values, unbound)!;
            if (!symbolic)
            {
                foreach (var missing in unbound.Order(StringComparer.Ordinal))
                {
                    Report(context, stack, $"include '{name}' has no value for '{{{missing}}}' (pass it in 'with').");
                }
            }

            result.AddRange(ExpandList(body, npc, [.. stack, name], context));
        }
    }
}
