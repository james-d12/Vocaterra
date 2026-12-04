using System.Text.Json;
using System.Text.Json.Nodes;

namespace Vocaterra.Nlp.Content;

/// <summary>
/// A transition module: a named list of agent transitions that an agent includes by name (<c>behaviours/&lt;moduleId&gt;.json</c>, M109). The transitions are
/// kept as JSON, because their string values may hold <c>{name}</c> placeholders that an include fills in; see <see cref="AgentShorthand"/>.
/// </summary>
public sealed class BehaviourModule
{
    /// <summary>Creates a module from its id and its transitions (a JSON array whose elements are transitions or includes of other modules).</summary>
    public BehaviourModule(string moduleId, JsonArray transitions)
    {
        ArgumentException.ThrowIfNullOrEmpty(moduleId);
        ArgumentNullException.ThrowIfNull(transitions);
        ModuleId = moduleId;
        Transitions = transitions;
    }

    /// <summary>The id; it equals the file's name without its extension.</summary>
    public string ModuleId { get; }

    /// <summary>The transitions, in order; an element may be <c>{ "include": "&lt;moduleId&gt;", "with": { ... } }</c> instead of a transition.</summary>
    public JsonArray Transitions { get; }

    /// <summary>Reads a module file: <c>{ "moduleId": "...", "transitions": [ ... ] }</c>.</summary>
    /// <exception cref="JsonException">The text is not a module.</exception>
    public static BehaviourModule FromJson(string json)
    {
        ArgumentNullException.ThrowIfNull(json);
        if (JsonNode.Parse(json) is not JsonObject root)
        {
            throw new JsonException("A behaviour module must be a JSON object.");
        }

        if (root["moduleId"] is not JsonValue idValue || !idValue.TryGetValue<string>(out var id) || string.IsNullOrEmpty(id))
        {
            throw new JsonException("A behaviour module needs a non-empty moduleId.");
        }

        if (root["transitions"] is not JsonArray transitions)
        {
            throw new JsonException($"The behaviour module '{id}' needs a transitions array.");
        }

        foreach (var element in transitions)
        {
            if (element is not JsonObject)
            {
                throw new JsonException($"The behaviour module '{id}' has a transitions element that is not an object.");
            }
        }

        foreach (var key in root.Select(static pair => pair.Key))
        {
            if (key is not ("moduleId" or "transitions"))
            {
                throw new JsonException($"The behaviour module '{id}' has an unknown key '{key}'.");
            }
        }

        return new BehaviourModule(id, transitions);
    }
}
