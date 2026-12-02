using System.Text.Json;
using System.Text.Json.Nodes;

namespace Vocaterra.Nlp.Content;

/// <summary>
/// One mapping of a layout file (CL10, M108, ADR 0013): the virtual path or paths the core sees, and the physical file or files they are read from.
/// </summary>
/// <remarks>
/// Three forms, told apart by their text, each side written like the other:
/// <list type="bullet">
/// <item><b>A file:</b> <c>"agents/baker.json"</c> to <c>"game/npcs/baker/behaviour.json"</c>.</item>
/// <item><b>A folder</b> (both end in <c>/</c>): every file below the physical folder, at any depth, appears at the same relative path below the virtual
/// folder; a file or folder whose name starts with a dot is left out, as in a directory bundle.</item>
/// <item><b>A pattern</b> (<c>{name}</c> placeholders, the same names on both sides, each once): every physical file whose path fits the pattern appears at the
/// virtual path with the same pieces. A placeholder stands for one or more characters of one path segment, never a <c>/</c>:
/// <c>"agents/{id}.json"</c> to <c>"game/npcs/{id}/behaviour.json"</c>.</item>
/// </list>
/// </remarks>
/// <param name="Virtual">The virtual path, folder or pattern.</param>
/// <param name="Physical">The physical path, folder or pattern, relative to the content root, with '/' separators.</param>
/// <param name="Optional">True when the mapping may match no file; any other mapping that matches nothing is refused.</param>
public sealed record LayoutMapping(string Virtual, string Physical, bool Optional = false);

/// <summary>
/// The layout file (<c>layout.json</c>): an ordered list of <see cref="LayoutMapping"/>s and the place of the manifest. It is read by
/// <see cref="LayoutSource"/>, lives at the content root beside the layers, and is not itself part of the bundle: it is not listed in the manifest and is not
/// hashed (ADR 0013), because moving a file changes the layout and must not change the hash.
/// </summary>
/// <param name="Mappings">The mappings, in file order. The order decides the order problems are reported in and nothing else: the result is a set.</param>
/// <param name="Manifest">The physical path of the manifest relative to the content root; <c>manifest.json</c> at the root when the file says nothing.</param>
public sealed record LayoutFile(IReadOnlyList<LayoutMapping> Mappings, string Manifest = ContentPaths.Manifest)
{
    /// <summary>The only layout schema version this library reads and writes.</summary>
    public const int CurrentSchemaVersion = 1;

    /// <summary>The usual file name, at the content root.</summary>
    public const string FileName = "layout.json";

    private static readonly string[] RootKeys = ["schemaVersion", "manifest", "mappings"];
    private static readonly string[] MappingKeys = ["virtual", "physical", "optional"];

    /// <summary>A layout that maps each path to itself, one file mapping per path: what a directory source is, written as a layout.</summary>
    /// <param name="paths">The virtual paths, which are also the physical paths.</param>
    public static LayoutFile Identity(IEnumerable<string> paths)
    {
        ArgumentNullException.ThrowIfNull(paths);
        return new LayoutFile([.. paths.Select(static path => new LayoutMapping(path, path))]);
    }

    /// <summary>Parses a layout file's text.</summary>
    /// <exception cref="JsonException">The text is not a layout file: bad JSON, an unknown key, a wrong type, an unsupported schema version.</exception>
    public static LayoutFile FromJson(string json)
    {
        ArgumentNullException.ThrowIfNull(json);
        if (ShorthandJson.Parse(json) is not JsonObject root)
        {
            throw new JsonException("A layout file must be a JSON object.");
        }

        CheckKeys(root, RootKeys, "the layout");
        if (root["schemaVersion"] is not JsonValue version || !version.TryGetValue<int>(out var number) || number != CurrentSchemaVersion)
        {
            throw new JsonException($"Unsupported layout schemaVersion {root["schemaVersion"]?.ToJsonString() ?? "(missing)"}; expected {CurrentSchemaVersion}.");
        }

        var manifest = ContentPaths.Manifest;
        if (root.ContainsKey("manifest"))
        {
            manifest = ShorthandJson.AsString(root["manifest"]) is { Length: > 0 } text ? text : throw new JsonException("The layout's manifest must be a non-empty string.");
        }

        if (root["mappings"] is not JsonArray array)
        {
            throw new JsonException("A layout file needs a 'mappings' array.");
        }

        var mappings = new List<LayoutMapping>(array.Count);
        for (var i = 0; i < array.Count; i++)
        {
            var where = $"mapping {i + 1}";
            if (array[i] is not JsonObject entry)
            {
                throw new JsonException($"{where} must be an object.");
            }

            CheckKeys(entry, MappingKeys, where);
            var from = ShorthandJson.AsString(entry["virtual"]);
            var to = ShorthandJson.AsString(entry["physical"]);
            if (string.IsNullOrEmpty(from) || string.IsNullOrEmpty(to))
            {
                throw new JsonException($"{where} needs a 'virtual' and a 'physical' string.");
            }

            var optional = false;
            if (entry.ContainsKey("optional"))
            {
                optional = entry["optional"] is JsonValue flag && flag.TryGetValue<bool>(out var on) ? on : throw new JsonException($"{where}: 'optional' must be true or false.");
            }

            mappings.Add(new LayoutMapping(from, to, optional));
        }

        return new LayoutFile(mappings, manifest);
    }

    /// <summary>The layout as indented JSON, ending in a line feed; <see cref="FromJson"/> reads it back.</summary>
    public string ToJson()
    {
        var array = new JsonArray();
        foreach (var mapping in Mappings)
        {
            var entry = new JsonObject { ["virtual"] = mapping.Virtual, ["physical"] = mapping.Physical };
            if (mapping.Optional)
            {
                entry["optional"] = true;
            }

            array.Add(entry);
        }

        var root = new JsonObject { ["schemaVersion"] = CurrentSchemaVersion };
        if (!string.Equals(Manifest, ContentPaths.Manifest, StringComparison.Ordinal))
        {
            root["manifest"] = Manifest;
        }

        root["mappings"] = array;
        return root.ToJsonString(ShorthandJson.Indented) + "\n";
    }

    private static void CheckKeys(JsonObject obj, string[] known, string where)
    {
        foreach (var key in obj.Select(static pair => pair.Key))
        {
            if (!known.Contains(key, StringComparer.Ordinal))
            {
                throw new JsonException($"{where} has an unknown key '{key}' (expected {string.Join(", ", known)}).");
            }
        }
    }
}
