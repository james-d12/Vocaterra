using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Vocaterra.Game.Core.Content;
using Vocaterra.Game.Core.Session;
using Vocaterra.Nlp.Content;

namespace Vocaterra.Authoring;

/// <summary>One agent file and the text it would have after the migration (CL07).</summary>
/// <param name="Path">The file's virtual path in the bundle (<c>agents/baker.json</c>).</param>
/// <param name="PhysicalPath">The file on disk.</param>
/// <param name="Before">The text on disk now.</param>
/// <param name="After">The text the migration writes.</param>
public sealed record AgentFileMigration(string Path, string PhysicalPath, string Before, string After)
{
    /// <summary>Whether the migration changes the file.</summary>
    public bool Changed => !string.Equals(Before, After, StringComparison.Ordinal);

    /// <summary>The number of lines of <see cref="Before"/>.</summary>
    public int LinesBefore => Lines(Before);

    /// <summary>The number of lines of <see cref="After"/>.</summary>
    public int LinesAfter => Lines(After);

    private static int Lines(string text) => text.Length == 0 ? 0 : text.Count(static c => c == '\n') + (text.EndsWith('\n') ? 0 : 1);
}

/// <summary>
/// <c>content migrate agents</c> (CL07): every agent file of the bundle is written again in the shorthand of M120, through the core's
/// <see cref="AgentShorthand.Convert"/>, with the behaviour modules of <c>behaviours/</c>. The converter works from the loaded
/// <see cref="Vocaterra.Nlp.Decision.ConversationAgents.AgentDefinition"/>, so a file already in shorthand, or in the long form, gives the same text: the command can be run
/// again after any later merge. The bundle is loaded without its hashes verified, because a migration (or a run after one) leaves the manifest stale until the next hash.
/// </summary>
public static class AgentMigration
{
    private const string AgentFolder = "agents/";
    private const string BehaviourFolder = "behaviours/";

    private static readonly JsonSerializerOptions Leaf = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    /// <summary>Works out the new text of every agent file; nothing is written.</summary>
    /// <param name="content">The opened content.</param>
    /// <returns>One entry per agent file, in path order.</returns>
    /// <exception cref="Vocaterra.Nlp.Content.ContentValidationException">The bundle does not load (a module or an agent is wrong).</exception>
    public static IReadOnlyList<AgentFileMigration> Plan(GameContentRoot content)
    {
        ArgumentNullException.ThrowIfNull(content);
        var source = content.Bundle;
        var bundle = GameLanguages.Load(source, GameLanguages.LoadOptions with { VerifyHashes = false });
        var modules = source.Paths
            .Where(static path => path.StartsWith(BehaviourFolder, StringComparison.Ordinal) && path.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
            .Select(path => BehaviourModule.FromJson(Text(source.ReadBytes(path))))
            .ToList();

        var result = new List<AgentFileMigration>();
        foreach (var path in source.Paths.Where(static path => path.StartsWith(AgentFolder, StringComparison.Ordinal) && path.EndsWith(".json", StringComparison.OrdinalIgnoreCase)))
        {
            var before = Text(source.ReadBytes(path));
            var id = JsonNode.Parse(before)?["agentId"]?.GetValue<string>() ?? throw new InvalidDataException($"{path}: no agentId.");
            var definition = bundle.Agents[id].Definition;
            var after = Format(AgentShorthand.Convert(definition, modules, bundle.Dialogue)) + "\n";
            result.Add(new AgentFileMigration(path, content.Physical(path), before.Replace("\r\n", "\n", StringComparison.Ordinal), after));
        }

        return result;
    }

    /// <summary>Writes the files the plan changes.</summary>
    /// <returns>The number of files written.</returns>
    public static int Apply(IEnumerable<AgentFileMigration> plan)
    {
        ArgumentNullException.ThrowIfNull(plan);
        var written = 0;
        foreach (var file in plan.Where(static file => file.Changed))
        {
            File.WriteAllText(file.PhysicalPath, file.After, new UTF8Encoding(false));
            written++;
        }

        return written;
    }

    /// <summary>
    /// The house layout of an agent file: one line for each transition, fallback and pool, the states and the keys of the file's top on lines of their own. The
    /// text is the converter's, only laid out again, so a person can read a state at a glance.
    /// </summary>
    /// <param name="json">The converter's output (any layout).</param>
    public static string Format(string json)
    {
        ArgumentNullException.ThrowIfNull(json);
        var root = (JsonObject)JsonNode.Parse(json)!;
        var text = new StringBuilder();
        text.Append("{\n");
        var keys = root.Select(static pair => pair.Key).ToList();
        for (var k = 0; k < keys.Count; k++)
        {
            var key = keys[k];
            text.Append("  ").Append(Quote(key)).Append(": ");
            if (key == "states" && root[key] is JsonArray states)
            {
                Block(text, states, 1, static (builder, node) => State(builder, (JsonObject)node!));
            }
            else if (root[key] is JsonArray list)
            {
                Block(text, list, 1, static (builder, node) => builder.Append(Inline(node)));
            }
            else
            {
                text.Append(Inline(root[key]));
            }

            text.Append(k + 1 < keys.Count ? ",\n" : "\n");
        }

        text.Append('}');
        return text.ToString();
    }

    private static void State(StringBuilder text, JsonObject state)
    {
        text.Append("{\n");
        var keys = state.Select(static pair => pair.Key).ToList();
        for (var k = 0; k < keys.Count; k++)
        {
            text.Append("      ").Append(Quote(keys[k])).Append(": ");
            if (state[keys[k]] is JsonArray list)
            {
                Block(text, list, 3, static (builder, node) => builder.Append(Inline(node)));
            }
            else
            {
                text.Append(Inline(state[keys[k]]));
            }

            text.Append(k + 1 < keys.Count ? ",\n" : "\n");
        }

        text.Append("    }");
    }

    // An array with one element to a line; the elements sit at indent + 2 levels of two spaces.
    private static void Block(StringBuilder text, JsonArray list, int level, Action<StringBuilder, JsonNode?> element)
    {
        if (list.Count == 0)
        {
            text.Append("[]");
            return;
        }

        var pad = new string(' ', (level + 1) * 2);
        text.Append("[\n");
        for (var i = 0; i < list.Count; i++)
        {
            text.Append(pad);
            element(text, list[i]);
            text.Append(i + 1 < list.Count ? ",\n" : "\n");
        }

        text.Append(new string(' ', level * 2)).Append(']');
    }

    private static string Inline(JsonNode? node) => node switch
    {
        null => "null",
        JsonObject o when o.Count == 0 => "{}",
        JsonObject o => "{ " + string.Join(", ", o.Select(static pair => Quote(pair.Key) + ": " + Inline(pair.Value))) + " }",
        JsonArray a => "[" + string.Join(", ", a.Select(Inline)) + "]",
        _ => node.ToJsonString(Leaf),
    };

    private static string Quote(string key) => JsonValue.Create(key)!.ToJsonString(Leaf);

    private static string Text(byte[] bytes) => new UTF8Encoding(false).GetString(bytes).TrimStart('﻿');
}
