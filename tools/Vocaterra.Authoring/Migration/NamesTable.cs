using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Vocaterra.Authoring.Migration;

/// <summary>
/// The committed exceptions of <c>content migrate names</c> (CL09): only what the rules cannot derive, in a file outside the bundle's hash
/// (<c>content/notes/game/names.json</c>). Every table maps an old name to its new one; a name the rules derive needs no entry.
/// </summary>
/// <param name="Npcs">NPC ids that change (<c>villager</c> to <c>mayor</c>): the id, the figure, the agent and NPC files, the host events <c>&lt;id&gt;.&lt;event&gt;</c>, the recordings' folder.</param>
/// <param name="Pools">Dialogue pools the rules cannot place (a pool of no NPC and no lesson, or a name the rules would make twice): old id to new id.</param>
/// <param name="Shared">The pool of a family that every NPC holding it says in the same words, by the family's name (<c>nice</c>): the shared pool's id, where it is not <c>small_talk.&lt;family&gt;</c>.</param>
/// <param name="Prompts">Prompts the rules cannot place: old id to new id.</param>
public sealed record NamesTable(
    IReadOnlyDictionary<string, string> Npcs,
    IReadOnlyDictionary<string, string> Pools,
    IReadOnlyDictionary<string, string> Shared,
    IReadOnlyDictionary<string, string> Prompts)
{
    /// <summary>The table's path under the content root.</summary>
    public const string RelativePath = "notes/game/names.json";

    /// <summary>The owner of a shared pool the table does not name: <c>small_talk.&lt;family&gt;</c>.</summary>
    public const string DefaultSharedOwner = "small_talk";

    /// <summary>A table with no exception.</summary>
    public static NamesTable Empty { get; } = new(Map(), Map(), Map(), Map());

    /// <summary>Reads the table from a content root; a root without the file has an empty table.</summary>
    /// <param name="contentRoot">The content root (the folder that holds <c>game-v1</c>).</param>
    /// <exception cref="InvalidDataException">The file is not a table.</exception>
    public static NamesTable Read(string contentRoot)
    {
        var path = Path.Combine(contentRoot, RelativePath.Replace('/', Path.DirectorySeparatorChar));
        if (!File.Exists(path))
        {
            return Empty;
        }

        JsonNode? root;
        try
        {
            root = JsonNode.Parse(File.ReadAllText(path, Encoding.UTF8));
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException($"{RelativePath}: {ex.Message}", ex);
        }

        if (root is not JsonObject table)
        {
            throw new InvalidDataException($"{RelativePath} must be an object.");
        }

        return new NamesTable(Section(table, "npcs"), Section(table, "pools"), Section(table, "shared"), Section(table, "prompts"));
    }

    private static Dictionary<string, string> Map() => new(StringComparer.Ordinal);

    private static Dictionary<string, string> Section(JsonObject table, string name)
    {
        var result = Map();
        if (table[name] is not { } node)
        {
            return result;
        }

        if (node is not JsonObject section)
        {
            throw new InvalidDataException($"{RelativePath}: '{name}' must be an object of old name to new name.");
        }

        foreach (var (key, value) in section)
        {
            result[key] = value is JsonValue text && text.TryGetValue<string>(out var s) && s.Length > 0
                ? s
                : throw new InvalidDataException($"{RelativePath}: '{name}.{key}' must be a name.");
        }

        return result;
    }
}
