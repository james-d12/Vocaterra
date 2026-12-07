using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Vocaterra.Game.Core.Content;

namespace Vocaterra.Authoring.Migration;

/// <summary>A file the names migration moves: the paths are relative to the content root (<c>game-v1/speech/baker/baker_thank.1.wav</c>).</summary>
public sealed record NamesMove(string From, string To);

/// <summary>What the names migration renames and merges, counted over the whole content (the command's report).</summary>
/// <param name="Pools">Pools renamed, shared ones included.</param>
/// <param name="PoolsMerged">Old pools that became one shared pool with others (the shared pools' own count is in <paramref name="SharedPools"/>).</param>
/// <param name="SharedPools">Shared pools.</param>
/// <param name="Lines">Lines of the renamed pools (after the merge).</param>
/// <param name="Prompts">Prompts renamed.</param>
/// <param name="Glosses">Glosses renamed (after the merge).</param>
/// <param name="GlossesDropped">Glosses dropped because their pool merged into another's.</param>
/// <param name="Recordings">Recording files moved.</param>
/// <param name="Npcs">NPC ids renamed.</param>
/// <param name="Speakers">Lesson pools whose speaker moved into a lesson file.</param>
/// <param name="Files">Files rewritten.</param>
public sealed record NamesStatistics(int Pools, int PoolsMerged, int SharedPools, int Lines, int Prompts, int Glosses, int GlossesDropped, int Recordings, int Npcs, int Speakers, int Files);

/// <summary>What the migration would do: the files whose text changes (or is new), the files it moves, the files it removes and the map behind it.</summary>
/// <param name="Map">The names that change.</param>
/// <param name="Changes">The files written, with their whole new text, by path relative to the content root.</param>
/// <param name="Moves">The files moved (recordings), by path relative to the content root.</param>
/// <param name="Deletes">The files removed (the old name of a file that is written under a new one), relative to the content root.</param>
/// <param name="Statistics">The counts.</param>
/// <param name="GlossChoices">The glosses of merged lines that differed: the line, the gloss kept and the ones given up.</param>
public sealed record NamesPlan(NamesMap Map, IReadOnlyList<FileChange> Changes, IReadOnlyList<NamesMove> Moves, IReadOnlyList<string> Deletes, NamesStatistics Statistics, IReadOnlyList<string> GlossChoices)
{
    /// <summary>Whether the migration changes anything.</summary>
    public bool IsEmpty => Changes.Count == 0 && Moves.Count == 0 && Deletes.Count == 0;
}

/// <summary>
/// The names migration (CL09): <c>content migrate names</c> gives every dialogue pool, its lines, its glosses and its recordings, every prompt and the NPC
/// <c>villager</c> the names of the convention <c>&lt;owner&gt;.&lt;name&gt;</c> (<see cref="NamesRules"/>), merges the small talk every NPC says in the same words into shared pools,
/// and rewrites every reference. Nothing else moves: the lines' texts, the pools' sizes and the order of the variants stay, and the recordings are renamed with their bytes unchanged.
/// The plan is a pure function of the files (and <see cref="NamesTable"/>); a second run over its output plans nothing, and a run after content comes in under old names renames only
/// what is old. The manifest is stale after a write: run the hash command.
/// </summary>
public static partial class NamesMigration
{
    private const string ProvenanceFile = "provenance.json";
    private const string SpeechFolder = "speech/";
    private const string AgentsFolder = "agents/";
    private const string BehavioursFolder = "behaviours/";
    private const string GuideNpc = "guide";

    private static readonly JsonSerializerOptions IndexJson = new() { WriteIndented = true };
    private static readonly JsonSerializerOptions Scalars = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    /// <summary>Plans the migration of the content that holds the bundle folder <paramref name="bundleDirectory"/> (<c>content/game-v1</c>).</summary>
    /// <exception cref="InvalidOperationException">The content root has a layout file (CL10): the migration does not write through a layout yet.</exception>
    /// <exception cref="NamesException">A name has no rule and no entry in the table, or two names meet.</exception>
    public static NamesPlan Plan(string bundleDirectory)
    {
        ArgumentException.ThrowIfNullOrEmpty(bundleDirectory);
        var bundle = Path.GetFullPath(bundleDirectory);
        var root = GameContentPaths.ContentRoot(bundle);
        if (File.Exists(Path.Combine(root, GameContentPaths.LayoutFileName)))
        {
            throw new InvalidOperationException("This content root has a layout file; the names migration does not write through a layout yet.");
        }

        var bundleRel = Path.GetFileName(bundle);
        var table = NamesTable.Read(root);
        var facts = NamesFacts.Read(bundle, table.Npcs);
        var map = NamesRules.Derive(facts, table);
        var rewriter = new NameRewriter(map);
        var plan = new Builder(root, bundleRel, facts, map, rewriter);
        plan.Run();
        return plan.Build();
    }

    /// <summary>Writes the plan: the new texts, then the moves, then the removals.</summary>
    public static void Apply(string bundleDirectory, NamesPlan plan)
    {
        ArgumentNullException.ThrowIfNull(plan);
        var root = GameContentPaths.ContentRoot(Path.GetFullPath(bundleDirectory));
        foreach (var change in plan.Changes)
        {
            var path = PathOf(root, change.Path);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, change.Text, new UTF8Encoding(false));
        }

        foreach (var move in plan.Moves)
        {
            var to = PathOf(root, move.To);
            Directory.CreateDirectory(Path.GetDirectoryName(to)!);
            File.Move(PathOf(root, move.From), to);
        }

        foreach (var delete in plan.Deletes)
        {
            var path = PathOf(root, delete);
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }

        foreach (var folder in plan.Moves.Select(static m => Path.GetDirectoryName(m.From)!).Distinct(StringComparer.Ordinal))
        {
            var path = PathOf(root, folder);
            if (Directory.Exists(path) && !Directory.EnumerateFileSystemEntries(path).Any())
            {
                Directory.Delete(path);
            }
        }
    }

    /// <summary>The map as JSON: the old names to the new ones, for the code's own rename (CL09).</summary>
    public static string MapJson(NamesMap map)
    {
        ArgumentNullException.ThrowIfNull(map);
        var tree = new JsonObject
        {
            ["npcs"] = Sorted(map.Npcs),
            ["pools"] = Sorted(map.Pools),
            ["prompts"] = Sorted(map.Prompts),
            ["shared"] = Sorted(map.SharedFamilies),
        };
        return tree.ToJsonString(IndexJson) + "\n";
    }

    private static JsonObject Sorted(IReadOnlyDictionary<string, string> map)
    {
        var result = new JsonObject();
        foreach (var (key, value) in map.OrderBy(static p => p.Key, StringComparer.Ordinal))
        {
            result[key] = value;
        }

        return result;
    }

    private static string PathOf(string root, string relative) => Path.Combine(root, relative.Replace('/', Path.DirectorySeparatorChar));

    private sealed partial class Builder(string root, string bundleRel, NamesFacts facts, NamesMap map, NameRewriter rewriter)
    {
        private readonly List<FileChange> _changes = [];
        private readonly List<NamesMove> _moves = [];
        private readonly List<string> _deletes = [];
        private readonly List<string> _glossChoices = [];
        private readonly Dictionary<string, string> _renamedFiles = new(StringComparer.Ordinal);
        private int _pools;
        private int _merged;
        private int _lines;
        private int _glosses;
        private int _glossesDropped;

        public void Run()
        {
            foreach (var (old, @new) in map.Npcs)
            {
                _renamedFiles[bundleRel + "/" + AgentsFolder + old + ".json"] = bundleRel + "/" + AgentsFolder + @new + ".json";
                _renamedFiles[bundleRel + "/game/npcs/" + old + ".json"] = bundleRel + "/game/npcs/" + @new + ".json";
            }

            if (map.IsEmpty)
            {
                return;
            }

            PlanDialogue();
            PlanTextFiles();
            PlanLocale();
            PlanSpeech();
        }

        public NamesPlan Build()
        {
            var statistics = new NamesStatistics(
                map.Pools.Count,
                map.Shared.Sum(static p => p.Value.Count),
                map.Shared.Count,
                _lines,
                map.Prompts.Count,
                _glosses,
                _glossesDropped,
                _moves.Count(static m => m.From.EndsWith(".wav", StringComparison.Ordinal)),
                map.Npcs.Count,
                map.Speakers.Count,
                _changes.Count);
            return new NamesPlan(map, _changes, _moves, _deletes, statistics, _glossChoices);
        }

        // ---- dialogue: the pools renamed in place, the pools of a shared one merged into the first (the same variants, by the rules' own test).

        private void PlanDialogue()
        {
            var firstOf = new Dictionary<string, string>(StringComparer.Ordinal);
            var dialogue = Path.Combine(root, bundleRel, "dialogue");
            if (!Directory.Exists(dialogue))
            {
                return;
            }

            foreach (var file in Directory.EnumerateFiles(dialogue, "*.json").Order(StringComparer.Ordinal))
            {
                var relative = bundleRel + "/dialogue/" + Path.GetFileName(file);
                var original = JsonNode.Parse(File.ReadAllText(file, Encoding.UTF8))!;
                var migrated = original.DeepClone();
                if (migrated["pools"] is not JsonObject pools)
                {
                    continue;
                }

                var kept = new List<KeyValuePair<string, JsonNode?>>();
                foreach (var (id, node) in pools.ToList())
                {
                    var @new = rewriter.Id(id);
                    if (firstOf.TryGetValue(@new, out var first) && map.Shared.ContainsKey(@new))
                    {
                        var words = Key(node);
                        if (!string.Equals(words, first, StringComparison.Ordinal))
                        {
                            throw new NamesException([$"pool '{id}' is not in the words of the shared pool '{@new}'"]);
                        }

                        _merged++;
                        continue;
                    }

                    firstOf[@new] = Key(node);
                    if (!string.Equals(@new, id, StringComparison.Ordinal))
                    {
                        _pools++;
                    }

                    kept.Add(new KeyValuePair<string, JsonNode?>(@new, node));
                    if (@new != id || map.Shared.ContainsKey(@new))
                    {
                        _lines += (node as JsonObject)?["variants"]?.AsArray().Count ?? 0;
                    }
                }

                var rebuilt = new JsonObject();
                foreach (var (id, node) in kept)
                {
                    pools.Remove(id);
                }

                pools.Clear();
                foreach (var (id, node) in kept)
                {
                    pools.Add(id, node?.DeepClone());
                }

                _ = rebuilt;
                if (!JsonNode.DeepEquals(original, migrated))
                {
                    Add(relative, ContentJsonWriter.Write(migrated));
                }
            }
        }

        private static string Key(JsonNode? pool) => string.Join('\u0001', (pool as JsonObject)?["variants"]?.AsArray().OfType<JsonObject>().Select(static v => v["text"]?.GetValue<string>() ?? string.Empty) ?? []);

        // ---- every text file of the content that names an id.

        private void PlanTextFiles()
        {
            var bundle = Path.Combine(root, bundleRel);
            foreach (var path in Files(bundle, SkippedBundleFolders).Concat(Files(Path.Combine(root, "locale"), [])).Concat(Files(Path.Combine(root, "notes"), [])).Concat(Files(Path.Combine(root, "grammar"), [])))
            {
                var relative = Path.GetRelativePath(root, path).Replace(Path.DirectorySeparatorChar, '/');
                var name = Path.GetFileName(path);
                if (relative.StartsWith(bundleRel + "/dialogue/", StringComparison.Ordinal)
                    || name is "manifest.json" or ProvenanceFile or "names.json" or "lines.json"
                    || name.EndsWith("-cache.json", StringComparison.Ordinal) || name.EndsWith("-strings.jsonl", StringComparison.Ordinal))
                {
                    continue;
                }

                var original = File.ReadAllText(path, Encoding.UTF8).Replace("\r\n", "\n", StringComparison.Ordinal);
                var text = relative.EndsWith(".json", StringComparison.Ordinal) ? RewriteJson(original, relative) : RewriteMarkdown(original);
                text = Structural(relative, text);
                if (_renamedFiles.TryGetValue(relative, out var renamed))
                {
                    Add(renamed, text);
                    _deletes.Add(relative);
                }
                else if (!string.Equals(text, original, StringComparison.Ordinal))
                {
                    Add(relative, text);
                }
            }

            foreach (var top in new[] { "README.md", "PHRASES.md" })
            {
                var path = Path.Combine(root, top);
                if (File.Exists(path))
                {
                    var original = File.ReadAllText(path, Encoding.UTF8).Replace("\r\n", "\n", StringComparison.Ordinal);
                    var text = RewriteMarkdown(original);
                    if (!string.Equals(text, original, StringComparison.Ordinal))
                    {
                        Add(top, text);
                    }
                }
            }
        }

        private static readonly string[] SkippedBundleFolders = ["speech", "lexicon", "cefr"];

        private static IEnumerable<string> Files(string folder, string[] skippedNames)
        {
            if (!Directory.Exists(folder))
            {
                return [];
            }

            return Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories)
                .Where(path => path.EndsWith(".json", StringComparison.Ordinal) || path.EndsWith(".md", StringComparison.Ordinal) || path.EndsWith(".txt", StringComparison.Ordinal))
                .Where(path => !skippedNames.Any(skip => Path.GetRelativePath(folder, path).Replace(Path.DirectorySeparatorChar, '/').StartsWith(skip + "/", StringComparison.Ordinal)))
                .Order(StringComparer.Ordinal);
        }

        // The file's own changes beyond the renamed ids: the shopkeeper's pool prefix and include parameter go, a module names the shared pools, a lesson writes its speakers.
        private string Structural(string relative, string text)
        {
            var inBundle = relative.StartsWith(bundleRel + "/", StringComparison.Ordinal) ? relative[(bundleRel.Length + 1)..] : null;
            if (inBundle is null)
            {
                return text;
            }

            if (inBundle.StartsWith(BehavioursFolder, StringComparison.Ordinal) && inBundle.EndsWith(".json", StringComparison.Ordinal))
            {
                return ModulePool().Replace(text, match =>
                {
                    var family = match.Groups[1].Value;
                    if (map.Overridden.Contains(family))
                    {
                        throw new NamesException([$"{inBundle}: the module names '{{npc}}_{family}', but some NPC keeps its own pool of that family (an override): write that family's actions in the agents"]);
                    }

                    if (map.SharedFamilies.TryGetValue(family, out var shared))
                    {
                        return shared;
                    }

                    return "{npc}." + family;
                });
            }

            if (inBundle.StartsWith("game/npcs/", StringComparison.Ordinal) && inBundle.EndsWith(".json", StringComparison.Ordinal))
            {
                var id = Path.GetFileNameWithoutExtension(inBundle);
                var prefix = facts.PrefixOf.FirstOrDefault(p => p.Value == id).Key;
                return prefix is not null && prefix != id ? PoolPrefixLine().Replace(text, string.Empty) : text;
            }

            if (inBundle.StartsWith(AgentsFolder, StringComparison.Ordinal) && inBundle.EndsWith(".json", StringComparison.Ordinal))
            {
                var id = Path.GetFileNameWithoutExtension(inBundle);
                foreach (var prefix in facts.PrefixOf.Where(p => p.Value == id && p.Key != id).Select(static p => p.Key))
                {
                    text = text.Replace("\"npc\": \"" + prefix + "\", ", string.Empty, StringComparison.Ordinal).Replace(", \"npc\": \"" + prefix + "\"", string.Empty, StringComparison.Ordinal);
                }

                return text;
            }

            if (inBundle.StartsWith("game/lessons/", StringComparison.Ordinal) && inBundle.EndsWith(".json", StringComparison.Ordinal))
            {
                var lesson = Path.GetFileNameWithoutExtension(inBundle);
                var speakers = map.SpeakerHome.Where(p => p.Value == lesson).Select(p => (Pool: p.Key, Npc: map.Speakers[p.Key])).ToList();
                return speakers.Count == 0 ? text : WithSpeakers(text, speakers);
            }

            return text;
        }

        // A lesson's speakers (new pool id to the NPC who says it), written before its steps and merged with the ones it has: sorted by pool id, so a rerun writes the same text.
        private static string WithSpeakers(string text, List<(string Pool, string Npc)> added)
        {
            var all = new SortedDictionary<string, string>(StringComparer.Ordinal);
            var existing = ExistingSpeakers().Match(text);
            if (existing.Success)
            {
                foreach (Match entry in SpeakerEntry().Matches(existing.Groups[1].Value))
                {
                    all[entry.Groups[1].Value] = entry.Groups[2].Value;
                }

                text = text.Remove(existing.Index, existing.Length);
            }

            foreach (var (pool, npc) in added)
            {
                all[pool] = npc;
            }

            var block = new StringBuilder("  \"speakers\": {\n");
            var rows = all.ToList();
            for (var i = 0; i < rows.Count; i++)
            {
                block.Append("    ").Append(Quote(rows[i].Key)).Append(": ").Append(Quote(rows[i].Value)).Append(i + 1 < rows.Count ? ",\n" : "\n");
            }

            block.Append("  },\n");
            var steps = text.IndexOf("\n  \"steps\": [", StringComparison.Ordinal);
            if (steps < 0)
            {
                throw new InvalidDataException("a lesson file has no steps.");
            }

            return text.Insert(steps + 1, block.ToString());
        }

        private static string Quote(string text) => JsonSerializer.Serialize(text, Scalars);

        [GeneratedRegex("  \"speakers\": \\{\\n((?:    .*\\n)*)  \\},\\n", RegexOptions.CultureInvariant)]
        private static partial Regex ExistingSpeakers();

        [GeneratedRegex("\"([^\"]+)\": \"([^\"]+)\"", RegexOptions.CultureInvariant)]
        private static partial Regex SpeakerEntry();

        [GeneratedRegex("\\{npc\\}_([A-Za-z0-9_]+)", RegexOptions.CultureInvariant)]
        private static partial Regex ModulePool();

        [GeneratedRegex("^[ \\t]*\"poolPrefix\"[ \\t]*:[ \\t]*\"[^\"]*\",?[ \\t]*\\n", RegexOptions.CultureInvariant | RegexOptions.Multiline)]
        private static partial Regex PoolPrefixLine();

        [GeneratedRegex("\"(?:[^\"\\\\\\n]|\\\\.)*\"|//[^\\n]*", RegexOptions.CultureInvariant)]
        private static partial Regex JsonLiteral();

        [GeneratedRegex("\"answerSetId\"[ \\t]*:[ \\t]*\"[^\"]*\"", RegexOptions.CultureInvariant)]
        private static partial Regex AnswerSetField();

        // A JSON file with every string literal that names an id rewritten. A comment is left as it is, an answer set's id (it may equal a prompt's) too.
        private string RewriteJson(string text, string relative)
        {
            _ = relative;
            var masked = new List<string>();
            var protectedText = AnswerSetField().Replace(text, match =>
            {
                masked.Add(match.Value);
                return "\u0000" + (masked.Count - 1).ToString(CultureInfo.InvariantCulture) + "\u0000";
            });
            var result = JsonLiteral().Replace(protectedText, match =>
            {
                var literal = match.Value;
                if (literal[0] != '"')
                {
                    return literal;
                }

                var inner = literal[1..^1];
                return "\"" + rewriter.Rewrite(inner, NameRewriter.IsValue(inner)) + "\"";
            });
            return MaskedField().Replace(result, match => masked[int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture)]);
        }

        [GeneratedRegex("\u0000(\\d+)\u0000", RegexOptions.CultureInvariant)]
        private static partial Regex MaskedField();

        private string RewriteMarkdown(string text)
        {
            var result = rewriter.Rewrite(text, bareNpc: false);
            foreach (var (old, @new) in map.Npcs)
            {
                result = result.Replace("`" + old + "`", "`" + @new + "`", StringComparison.Ordinal);
            }

            return result;
        }

        // ---- the glosses: every locale's lines.json, the keys renamed and the glosses of merged lines one.

        private void PlanLocale()
        {
            var locale = Path.Combine(root, "locale");
            if (!Directory.Exists(locale))
            {
                return;
            }

            var npcIndex = map.NpcOrder.Select((id, i) => (id, i)).ToDictionary(static p => p.id, static p => p.i, StringComparer.Ordinal);
            foreach (var path in Directory.EnumerateFiles(locale, "lines.json", SearchOption.AllDirectories).Order(StringComparer.Ordinal))
            {
                var relative = Path.GetRelativePath(root, path).Replace(Path.DirectorySeparatorChar, '/');
                var lines = File.ReadAllText(path, Encoding.UTF8).Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n').ToList();
                var rows = new List<(int Index, string Key, string Value)>();
                for (var i = 0; i < lines.Count; i++)
                {
                    if (GlossRow().Match(lines[i]) is { Success: true } row)
                    {
                        rows.Add((i, row.Groups[1].Value, row.Groups[2].Value));
                    }
                }

                if (rows.Count == 0)
                {
                    continue;
                }

                var groups = new List<(string Key, List<(string Old, string Value, int Origin)> Values)>();
                var byKey = new Dictionary<string, int>(StringComparer.Ordinal);
                foreach (var (_, key, value) in rows)
                {
                    var @new = rewriter.Rewrite(key, bareNpc: true);
                    var origin = OriginOf(key) is { } npc && npcIndex.TryGetValue(npc, out var rank) ? rank : int.MaxValue;
                    if (!byKey.TryGetValue(@new, out var at))
                    {
                        byKey[@new] = at = groups.Count;
                        groups.Add((@new, []));
                    }

                    groups[at].Values.Add((key, value, origin));
                }

                var output = new List<string>();
                var first = rows[0].Index;
                var last = rows[^1].Index;
                output.AddRange(lines.Take(first));
                for (var g = 0; g < groups.Count; g++)
                {
                    var (key, values) = groups[g];
                    var kept = values.GroupBy(static v => v.Value, StringComparer.Ordinal)
                        .OrderByDescending(static v => v.Count())
                        .ThenBy(static v => v.Min(x => x.Origin))
                        .First().Key;
                    if (values.Select(static v => v.Value).Distinct(StringComparer.Ordinal).Count() > 1)
                    {
                        _glossChoices.Add($"{key}: \"{kept}\" kept, given up: {string.Join("; ", values.Select(static v => v.Value).Distinct(StringComparer.Ordinal).Where(v => v != kept).Select(static v => "\"" + v + "\""))}");
                    }

                    _glossesDropped += values.Count - 1;
                    if (values[0].Old != key)
                    {
                        _glosses++;
                    }

                    output.Add("    \"" + key + "\": \"" + kept + "\"" + (g + 1 < groups.Count ? "," : string.Empty));
                }

                output.AddRange(lines.Skip(last + 1));
                var text = string.Join('\n', output);
                if (!string.Equals(text, string.Join('\n', lines), StringComparison.Ordinal))
                {
                    Add(relative, text);
                }
            }
        }

        // The NPC (new id) whose pool a gloss key names, from the old pool.
        private string? OriginOf(string key)
        {
            var id = key.StartsWith("line.", StringComparison.Ordinal) ? key["line.".Length..] : key;
            for (var cut = id.Length; cut > 0; cut = id.LastIndexOf('.', cut - 1) is var dot && dot > 0 ? dot : 0)
            {
                if (map.PoolOrigin.TryGetValue(id[..cut], out var npc))
                {
                    return npc;
                }

                if (id.LastIndexOf('.', cut - 1) <= 0)
                {
                    break;
                }
            }

            return null;
        }

        [GeneratedRegex("^    \"((?:[^\"\\\\]|\\\\.)*)\": \"((?:[^\"\\\\]|\\\\.)*)\",?$", RegexOptions.CultureInvariant)]
        private static partial Regex GlossRow();

        // ---- the recordings: the files moved (bytes unchanged), the index and the provenance written under the new names.

        private void PlanSpeech()
        {
            var speech = Path.Combine(root, bundleRel, "speech");
            PlanSharedSpeakers(speech);
            var targets = new Dictionary<string, string>(StringComparer.Ordinal);
            if (Directory.Exists(speech))
            {
                foreach (var file in Directory.EnumerateFiles(speech, "*.wav", SearchOption.AllDirectories).Order(StringComparer.Ordinal))
                {
                    var relative = Path.GetRelativePath(Path.Combine(root, bundleRel), file).Replace(Path.DirectorySeparatorChar, '/');
                    var target = SpeechPath(relative);
                    if (!string.Equals(relative, target, StringComparison.Ordinal))
                    {
                        if (targets.TryGetValue(target, out var other))
                        {
                            throw new NamesException([$"recordings '{other}' and '{relative}' would both be '{target}'"]);
                        }

                        targets[target] = relative;
                        _moves.Add(new NamesMove(bundleRel + "/" + relative, bundleRel + "/" + target));
                    }
                }

                foreach (var move in _moves.Where(m => File.Exists(PathOf(root, m.To)) && !_moves.Any(other => other.From == m.To)))
                {
                    throw new NamesException([$"recording '{move.From}' would be '{move.To}', which exists"]);
                }
            }

            var index = Path.Combine(root, GameContentPaths.SpeechIndexFileName);
            if (File.Exists(index) && _moves.Count + map.Npcs.Count > 0)
            {
                var original = File.ReadAllText(index, Encoding.UTF8).Replace("\r\n", "\n", StringComparison.Ordinal);
                var tree = JsonNode.Parse(original)!.AsObject();
                if (tree["files"] is JsonObject files)
                {
                    var entries = new SortedDictionary<string, JsonNode?>(StringComparer.Ordinal);
                    foreach (var (path, entry) in files)
                    {
                        var target = path.StartsWith(SpeechFolder, StringComparison.Ordinal) ? SpeechPath(path) : path;
                        var node = entry?.DeepClone();
                        if (node is JsonObject obj && obj["speaker"] is JsonValue speaker && speaker.TryGetValue<string>(out var who))
                        {
                            obj["speaker"] = rewriter.Npc(who);
                        }

                        entries[target] = node;
                    }

                    files.Clear();
                    foreach (var (path, entry) in entries)
                    {
                        files.Add(path, entry);
                    }

                    var text = tree.ToJsonString(IndexJson) + "\n";
                    if (!string.Equals(text, original, StringComparison.Ordinal))
                    {
                        Add(GameContentPaths.SpeechIndexFileName, text);
                    }
                }
            }

            PlanProvenance();
        }

        // The provenance's items, one to a line: a renamed file's item takes its new path, a recording's its new id as its source; the file's order stays.
        private void PlanProvenance()
        {
            var path = Path.Combine(root, bundleRel, ProvenanceFile);
            if (!File.Exists(path))
            {
                return;
            }

            var original = File.ReadAllText(path, Encoding.UTF8).Replace("\r\n", "\n", StringComparison.Ordinal);
            var lines = original.Split('\n');
            for (var i = 0; i < lines.Length; i++)
            {
                if (!lines[i].TrimStart().StartsWith("{ \"path\"", StringComparison.Ordinal))
                {
                    continue;
                }

                var comma = lines[i].TrimEnd().EndsWith(',');
                var item = (JsonObject)JsonNode.Parse(lines[i].Trim().TrimEnd(','))!;
                var itemPath = item["path"]!.GetValue<string>();
                var renamed = itemPath.StartsWith(SpeechFolder, StringComparison.Ordinal)
                    ? SpeechPath(itemPath)
                    : _renamedFiles.GetValueOrDefault(bundleRel + "/" + itemPath) is { } to ? to[(bundleRel.Length + 1)..] : itemPath;
                if (renamed == itemPath)
                {
                    continue;
                }

                item["path"] = renamed;
                if (item["source"] is JsonValue source && source.TryGetValue<string>(out var text) && renamed.StartsWith(SpeechFolder, StringComparison.Ordinal))
                {
                    var name = Path.GetFileName(renamed)[..^".wav".Length];
                    name = name.EndsWith(".slow", StringComparison.Ordinal) ? name[..^".slow".Length] : name;
                    var space = text.IndexOf(' ', StringComparison.Ordinal);
                    item["source"] = space < 0 ? name : name + text[space..];
                }

                lines[i] = "    " + Inline(item) + (comma ? "," : string.Empty);
            }

            var result = string.Join('\n', lines);
            if (!string.Equals(result, original, StringComparison.Ordinal))
            {
                Add(bundleRel + "/" + ProvenanceFile, result);
            }
        }

        private static string Inline(JsonObject item) =>
            "{ " + string.Join(", ", item.Select(static p => Quote(p.Key) + ": " + (p.Value?.ToJsonString(Scalars) ?? "null"))) + " }";

        // The new path of a recording (relative to the bundle): its folder (the speaker's) and its line id renamed, and a shared pool's line under the speaker's copy name.
        private string SpeechPath(string path)
        {
            var parts = path.Split('/');
            if (parts.Length != 3 || parts[0] != "speech" || !parts[2].EndsWith(".wav", StringComparison.Ordinal))
            {
                return path;
            }

            var slow = parts[2].EndsWith(".slow.wav", StringComparison.Ordinal);
            var id = parts[2][..^(slow ? ".slow.wav" : ".wav").Length];
            var folder = rewriter.Npc(parts[1]);
            return "speech/" + folder + "/" + SpeechId(parts[1], id) + (slow ? ".slow.wav" : ".wav");
        }

        // The voice that has a shared pool's base line (the line itself, the others' being copies): the guide's when the guide had one of the merged pools, else the first NPC
        // (the index's order) that had one; and for a line with a slot's value, the first NPC that has a recording of one.
        private readonly Dictionary<string, string> _baseSpeaker = new(StringComparer.Ordinal);
        private readonly Dictionary<string, string> _valueSpeaker = new(StringComparer.Ordinal);

        private void PlanSharedSpeakers(string speech)
        {
            var rank = map.NpcOrder.Select((id, i) => (id, i)).ToDictionary(static p => p.id, static p => p.i, StringComparer.Ordinal);
            foreach (var (pool, olds) in map.Shared)
            {
                var origins = olds.Select(old => map.PoolOrigin.GetValueOrDefault(old, GuideNpc)).Distinct(StringComparer.Ordinal).OrderBy(id => rank.GetValueOrDefault(id, int.MaxValue)).ToList();
                _baseSpeaker[pool] = origins.Contains(GuideNpc) ? GuideNpc : origins[0];
            }

            if (!Directory.Exists(speech))
            {
                return;
            }

            foreach (var file in Directory.EnumerateFiles(speech, "*.wav", SearchOption.AllDirectories))
            {
                var parts = Path.GetRelativePath(speech, file).Replace(Path.DirectorySeparatorChar, '/').Split('/');
                var id = parts[1][..^".wav".Length];
                id = id.EndsWith(".slow", StringComparison.Ordinal) ? id[..^".slow".Length] : id;
                if (rewriter.Head(id) is { } head && map.Shared.ContainsKey(head.New) && head.Tail.TrimStart('.').Split('.').Length > 1 && !head.Tail.EndsWith("." + rewriter.Npc(parts[0]), StringComparison.Ordinal))
                {
                    var npc = rewriter.Npc(parts[0]);
                    if (!_valueSpeaker.TryGetValue(head.New, out var known) || rank.GetValueOrDefault(npc, int.MaxValue) < rank.GetValueOrDefault(known, int.MaxValue))
                    {
                        _valueSpeaker[head.New] = npc;
                    }
                }
            }
        }

        private string SpeechId(string folder, string id)
        {
            if (rewriter.Head(id) is { } head && map.Shared.ContainsKey(head.New))
            {
                var segments = head.Tail.TrimStart('.').Split('.');
                var speaker = rewriter.Npc(folder);
                var line = head.New + "." + segments[0];
                if (segments.Length > 1)
                {
                    var withValue = line + "." + string.Join('.', segments.Skip(1));
                    return string.Equals(_valueSpeaker.GetValueOrDefault(head.New), speaker, StringComparison.Ordinal) ? withValue : withValue + "." + speaker;
                }

                return string.Equals(_baseSpeaker[head.New], speaker, StringComparison.Ordinal) ? line : line + "." + speaker;
            }

            return rewriter.Rewrite(id, bareNpc: false);
        }

        private void Add(string relative, string text) => _changes.Add(new FileChange(relative, text));
    }
}
