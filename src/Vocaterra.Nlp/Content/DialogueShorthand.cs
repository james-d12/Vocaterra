using System.Text.Json;
using System.Text.Json.Nodes;
using Vocaterra.Nlp.Response.Templates;

namespace Vocaterra.Nlp.Content;

/// <summary>
/// The dialogue shorthand (CL03, M121): a dialogue file may leave out what the catalog can work out, and loads to exactly the catalog the long form loads to.
/// <list type="bullet">
/// <item>A pool may leave out <c>poolId</c>: it is the pool's key.</item>
/// <item>A line may leave out <c>lineId</c>: it is <c>&lt;poolId&gt;.&lt;n&gt;</c>, with the pool's id (the one written, or the key) and n counted from 1 in file order.</item>
/// </list>
/// A value that is written is kept as it is. A bundle may split its dialogue over several files (<c>dialogue/*.json</c>, see <see cref="ContentPaths.DialogueFolder"/>).
/// </summary>
public static class DialogueShorthand
{
    /// <summary>Reads one dialogue file (long form, shorthand, or a mix) into its catalog.</summary>
    /// <exception cref="JsonException">The text is not a dialogue catalog after the defaults.</exception>
    /// <exception cref="ArgumentException">A pool id or a line id is used twice.</exception>
    public static DialogueCatalog Expand(string json)
    {
        ArgumentNullException.ThrowIfNull(json);
        return DialogueCatalog.FromJson(new JsonObject { ["pools"] = ReadPools(json) }.ToJsonString());
    }

    /// <summary>Writes a catalog in the shorthand: no <c>poolId</c> that is the key, no <c>lineId</c> that is the default. <see cref="Expand"/> of the result is the catalog.</summary>
    /// <returns>The text of the dialogue file, indented.</returns>
    public static string Convert(DialogueCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        var pools = new JsonObject();
        foreach (var pair in catalog.Pools)
        {
            var pool = new JsonObject();
            if (!string.Equals(pair.Value.PoolId, pair.Key, StringComparison.Ordinal))
            {
                pool["poolId"] = pair.Value.PoolId;
            }

            var variants = new JsonArray();
            for (var i = 0; i < pair.Value.Variants.Count; i++)
            {
                var variant = pair.Value.Variants[i];
                var line = new JsonObject();
                if (!string.Equals(variant.LineId, DefaultLineId(pair.Value.PoolId, i), StringComparison.Ordinal))
                {
                    line["lineId"] = variant.LineId;
                }

                line["text"] = variant.Text;
                variants.Add(line);
            }

            pool["variants"] = variants;
            pools[pair.Key] = pool;
        }

        return new JsonObject { ["pools"] = pools }.ToJsonString(ShorthandJson.Indented);
    }

    internal static string DefaultLineId(string poolId, int zeroBasedIndex)
    {
        return poolId + "." + (zeroBasedIndex + 1).ToString(System.Globalization.CultureInfo.InvariantCulture);
    }

    /// <summary>The <c>pools</c> object of the file with every default written in; the text is checked as far as the defaults need, the catalog's own parser does the rest.</summary>
    internal static JsonObject ReadPools(string json)
    {
        if (ShorthandJson.Parse(json) is not JsonObject root)
        {
            throw new JsonException("A dialogue catalog must be a JSON object.");
        }

        foreach (var key in root.Select(static pair => pair.Key))
        {
            if (!string.Equals(key, "pools", StringComparison.Ordinal))
            {
                throw new JsonException($"Unexpected dialogue catalog property '{key}'.");
            }
        }

        if (!root.TryGetPropertyValue("pools", out var node) || node is not JsonObject pools)
        {
            throw new JsonException(root.ContainsKey("pools") ? "'pools' must be a JSON object." : "Dialogue catalog is missing 'pools'.");
        }

        foreach (var pair in pools)
        {
            if (pair.Value is not JsonObject pool)
            {
                continue;
            }

            if (!pool.ContainsKey("poolId"))
            {
                pool["poolId"] = pair.Key;
            }

            if (ShorthandJson.AsString(pool["poolId"]) is not { } poolId || pool["variants"] is not JsonArray variants)
            {
                continue;
            }

            for (var i = 0; i < variants.Count; i++)
            {
                if (variants[i] is JsonObject line && !line.ContainsKey("lineId"))
                {
                    line["lineId"] = DefaultLineId(poolId, i);
                }
            }
        }

        // The file's own object is handed on: the caller owns it.
        root.Remove("pools");
        return pools;
    }

    /// <summary>
    /// Joins the pools of the files into one catalog. A pool key, a pool id or a line id that two files both use is a problem naming both files; a catalog
    /// the parser refuses is a problem naming the file that holds the fault, or the folder when no one file does.
    /// </summary>
    internal static DialogueCatalog? Merge(IReadOnlyList<(string Path, JsonObject Pools)> files, List<string> problems)
    {
        var keys = new Dictionary<string, string>(StringComparer.Ordinal);
        var poolIds = new Dictionary<string, string>(StringComparer.Ordinal);
        var lineIds = new Dictionary<string, string>(StringComparer.Ordinal);
        var merged = new JsonObject();
        var before = problems.Count;
        foreach (var (path, pools) in files)
        {
            foreach (var (key, node) in pools)
            {
                if (keys.TryGetValue(key, out var first))
                {
                    problems.Add($"{path}: pool '{key}' is already defined in {first}.");
                    continue;
                }

                keys.Add(key, path);
                if (node is JsonObject pool)
                {
                    CheckUnique(poolIds, ShorthandJson.AsString(pool["poolId"]), path, "pool id", problems);
                    if (pool["variants"] is JsonArray variants)
                    {
                        foreach (var line in variants.OfType<JsonObject>())
                        {
                            CheckUnique(lineIds, ShorthandJson.AsString(line["lineId"]), path, "line id", problems);
                        }
                    }
                }

                merged[key] = node?.DeepClone();
            }
        }

        if (problems.Count > before)
        {
            return null;
        }

        try
        {
            return DialogueCatalog.FromJson(new JsonObject { ["pools"] = merged }.ToJsonString());
        }
        catch (Exception ex) when (ContentLoader.IsContentError(ex))
        {
            // Each file alone says which one is damaged; a fault only the whole has is named with the folder.
            foreach (var (path, pools) in files)
            {
                try
                {
                    _ = DialogueCatalog.FromJson(new JsonObject { ["pools"] = pools.DeepClone() }.ToJsonString());
                }
                catch (Exception single) when (ContentLoader.IsContentError(single))
                {
                    problems.Add($"{path}: {ContentLoader.FirstLine(single.Message)}");
                }
            }

            if (problems.Count == before)
            {
                problems.Add($"{ContentPaths.DialogueFolder}: {ContentLoader.FirstLine(ex.Message)}");
            }

            return null;
        }
    }

    private static void CheckUnique(Dictionary<string, string> seen, string? id, string path, string what, List<string> problems)
    {
        if (id is null)
        {
            return;
        }

        // Within one file the catalog's own check words it; across files the problem names both.
        if (!seen.TryAdd(id, path) && !string.Equals(seen[id], path, StringComparison.Ordinal))
        {
            problems.Add($"{path}: {what} '{id}' is already used in {seen[id]}.");
        }
    }
}
