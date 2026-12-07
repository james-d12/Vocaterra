using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Vocaterra.Game.Core.Content;
using Vocaterra.Game.Core.Session;
using Vocaterra.Nlp.Content;
using Vocaterra.Nlp.Core.Prompts;
using Vocaterra.Nlp.Language.Matching;

namespace Vocaterra.Authoring.Migration;

/// <summary>What one migration would write: the files whose text changes or is new, with their whole new text.</summary>
public sealed record DefaultsPlan(IReadOnlyList<FileChange> Changes, DefaultsStatistics Statistics);

/// <summary>A file the migration writes: its path relative to the bundle folder (forward slashes) and its whole new text.</summary>
public sealed record FileChange(string Path, string Text);

/// <summary>What the migration left out or shared, counted over the whole bundle (the command's report).</summary>
/// <param name="PoolIdsLeftOut">Pools whose <c>poolId</c> was their key.</param>
/// <param name="LineIdsLeftOut">Lines whose <c>lineId</c> was <c>&lt;poolId&gt;.&lt;n&gt;</c>.</param>
/// <param name="AnswerDialectListsLeftOut">Answers whose dialect list a set now writes once, beside its id.</param>
/// <param name="IncludesWritten">Answer-set elements that are now an include of a shared list.</param>
/// <param name="SharedListsWritten">Shared list files the migration writes, new or changed.</param>
/// <param name="PromptsWithListEntriesLeftOut">Prompts that lost entries of their list to the file's defaults.</param>
/// <param name="PromptFilesWithDefaults">Prompt files that gained a <c>defaults</c> object.</param>
public sealed record DefaultsStatistics(
    int PoolIdsLeftOut,
    int LineIdsLeftOut,
    int AnswerDialectListsLeftOut,
    int IncludesWritten,
    int SharedListsWritten,
    int PromptsWithListEntriesLeftOut,
    int PromptFilesWithDefaults);

/// <summary>
/// The defaults migration (CL08): rewrites a bundle's dialogue, answer sets and prompts to drop every value CL03's defaults would give anyway, and shares the
/// answer runs that repeat. It loads the bundle and plans every change first, so a plan that finds a problem writes nothing. Its output is a fixed point: a
/// second run over the result plans nothing, and a run after later content merges converts only the new parts, against the lists and defaults already written.
/// </summary>
/// <remarks>
/// The rules:
/// <list type="bullet">
/// <item>Dialogue (each file on its own): a pool's <c>poolId</c> equal to its key, and a line's <c>lineId</c> equal to <c>&lt;poolId&gt;.&lt;n&gt;</c> (n from 1 in
/// the pool), are left out. Keys and the file's order are kept.</item>
/// <item>Answer sets: a run of two or more answers that at least <see cref="MinimumSetsForAList"/> sets repeat, with the same dialects, becomes a list in
/// <c>answer-sets/shared/&lt;listId&gt;.json</c>. Its id is the answer ids joined by hyphens (a list that already holds the run keeps its id). Each set writes the
/// run as an include (<see cref="AnswerSetShorthand.Convert"/>), and writes its most common dialect list once.</item>
/// <item>Prompts: a file with no <c>defaults</c> object gets one, chosen from its own prompts: a value more than half of them share, the
/// <c>slotGrammarIds</c> more than half of them write, and the <c>allowedIntentIds</c> every prompt lists, in the order the first prompt lists them. A file's existing
/// <c>defaults</c> is kept as it is. A prompt whose list does not end with the defaults' entries keeps its list as written.</item>
/// </list>
/// A file whose tree does not change is not written, so its formatting stays as it is. The migrated files are written in the bundle's style
/// (<see cref="ContentJsonWriter"/>). The core's proof of CL08 (the catalogs before and after are identical) is a test of this class.
/// </remarks>
public static class DefaultsMigration
{
    /// <summary>How many sets must repeat a run of answers before it is shared.</summary>
    public const int MinimumSetsForAList = 5;

    private const string SharedFolder = ContentPaths.SharedAnswerFolder;
    private const string ProvenanceFile = "provenance.json";

    /// <summary>Plans the migration of the bundle in <paramref name="bundleDirectory"/>, the bundle folder (<c>content/game-v1</c>).</summary>
    /// <exception cref="InvalidOperationException">The content root has a layout file (CL10): the migration does not write through a layout yet.</exception>
    /// <exception cref="ContentValidationException">The bundle does not load (its hashes are not checked, so only the content's own faults).</exception>
    public static DefaultsPlan Plan(string bundleDirectory)
    {
        ArgumentException.ThrowIfNullOrEmpty(bundleDirectory);
        var root = Path.GetFullPath(bundleDirectory);
        if (File.Exists(Path.Combine(GameContentPaths.ContentRoot(root), GameContentPaths.LayoutFileName)))
        {
            throw new InvalidOperationException("This content root has a layout file; the defaults migration does not write through a layout yet.");
        }

        // The hashes are not checked: a bundle that is migrated but not yet re-hashed is what a second run reads.
        var bundle = GameLanguages.Load(new DirectorySource(root), GameLanguages.LoadOptions with { VerifyHashes = false });
        var changes = new List<FileChange>();
        var counts = new Counter();

        PlanDialogue(root, changes, counts);
        var written = PlanAnswerSets(root, bundle, changes, counts);
        PlanPrompts(root, changes, counts);
        PlanProvenance(root, changes, written);
        return new DefaultsPlan(changes, counts.Build());
    }

    /// <summary>Writes the plan's files under the bundle folder.</summary>
    public static void Apply(string bundleDirectory, DefaultsPlan plan)
    {
        ArgumentNullException.ThrowIfNull(plan);
        var root = Path.GetFullPath(bundleDirectory);
        foreach (var change in plan.Changes)
        {
            var path = PathOf(root, change.Path);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, change.Text, new UTF8Encoding(false));
        }
    }

    // ---- dialogue

    private static void PlanDialogue(string root, List<FileChange> changes, Counter counts)
    {
        foreach (var relative in FilesOf(root, ContentPaths.DialogueFolder))
        {
            var original = ReadTree(root, relative);
            var migrated = original.DeepClone();
            if (migrated["pools"] is not JsonObject pools)
            {
                continue;
            }

            foreach (var (key, node) in pools)
            {
                if (node is not JsonObject pool)
                {
                    continue;
                }

                var poolId = Text(pool["poolId"]) ?? key;
                if (poolId == key && pool.ContainsKey("poolId"))
                {
                    pool.Remove("poolId");
                    counts.PoolIdsLeftOut++;
                }

                if (pool["variants"] is not JsonArray variants)
                {
                    continue;
                }

                for (var i = 0; i < variants.Count; i++)
                {
                    if (variants[i] is JsonObject line && Text(line["lineId"]) == DefaultLineId(poolId, i))
                    {
                        line.Remove("lineId");
                        counts.LineIdsLeftOut++;
                    }
                }
            }

            AddIfChanged(changes, relative, original, migrated);
        }
    }

    private static string DefaultLineId(string poolId, int index) => poolId + "." + (index + 1).ToString(CultureInfo.InvariantCulture);

    // ---- answer sets: the shared lists first, then every set in the shorthand against them.

    // Returns the lists written (those a set includes), so the provenance can name them.
    private static IReadOnlyList<SharedAnswerList> PlanAnswerSets(string root, ContentBundle bundle, List<FileChange> changes, Counter counts)
    {
        var existing = FilesOf(root, SharedFolder)
            .Select(relative => SharedAnswerList.FromJson(File.ReadAllText(PathOf(root, relative), Encoding.UTF8)))
            .OrderBy(static list => list.ListId, StringComparer.Ordinal)
            .ToList();
        var sets = bundle.AnswerSets.Values.OrderBy(static set => set.AnswerSetId, StringComparer.Ordinal).ToList();
        var lists = new List<SharedAnswerList>(existing);
        lists.AddRange(NewLists(sets, existing));

        var used = new HashSet<string>(StringComparer.Ordinal);
        var setById = sets.ToDictionary(static set => set.AnswerSetId, StringComparer.Ordinal);
        foreach (var relative in FilesOf(root, ContentPaths.AnswerSetFolder).Where(static path => !path.StartsWith(SharedFolder, StringComparison.Ordinal)))
        {
            var original = ReadTree(root, relative);
            var id = Path.GetFileNameWithoutExtension(relative);
            if (!setById.TryGetValue(id, out var set))
            {
                throw new InvalidOperationException($"{relative} is not a loaded answer set.");
            }

            var migrated = JsonNode.Parse(AnswerSetShorthand.Convert(set, lists))!;
            foreach (var element in migrated["answers"]!.AsArray().OfType<JsonObject>().Where(static element => element.ContainsKey("include")))
            {
                used.Add(element["include"]!.GetValue<string>());
                counts.IncludesWritten++;
            }

            counts.AnswerDialectListsLeftOut += CountDialects(original) - CountDialects(migrated);
            AddIfChanged(changes, relative, original, migrated);
        }

        var written = new List<SharedAnswerList>();
        foreach (var list in lists.Where(list => used.Contains(list.ListId)).OrderBy(static list => list.ListId, StringComparer.Ordinal))
        {
            var relative = SharedFolder + list.ListId + ".json";
            var tree = ListTree(list);
            if (!File.Exists(PathOf(root, relative)) || !JsonNode.DeepEquals(ReadTree(root, relative), tree))
            {
                changes.Add(new FileChange(relative, ContentJsonWriter.Write(tree)));
                counts.SharedListsWritten++;
            }

            written.Add(list);
        }

        return written;
    }

    // The lists the sets repeat: each run of two or more answers that at least MinimumSetsForAList sets have, and that no longer run of the same sets holds.
    // A run an existing list already holds is not made again; the new lists take ids no existing list has.
    private static List<SharedAnswerList> NewLists(IReadOnlyList<AnswerSet> sets, IReadOnlyList<SharedAnswerList> existing)
    {
        var runs = new Dictionary<string, (List<Answer> Answers, HashSet<string> Sets)>(StringComparer.Ordinal);
        foreach (var set in sets)
        {
            for (var start = 0; start < set.Answers.Count; start++)
            {
                for (var length = 2; start + length <= set.Answers.Count; length++)
                {
                    var window = set.Answers.Skip(start).Take(length).ToList();
                    var key = RunKey(window);
                    if (!runs.TryGetValue(key, out var run))
                    {
                        run = (window, []);
                        runs[key] = run;
                    }

                    run.Sets.Add(set.AnswerSetId);
                }
            }
        }

        var repeated = runs.Where(pair => pair.Value.Sets.Count >= MinimumSetsForAList).ToList();
        var maximal = repeated.Where(pair => !repeated.Any(other => other.Key != pair.Key
            && other.Value.Sets.Count == pair.Value.Sets.Count
            && other.Key.Contains(pair.Key, StringComparison.Ordinal)));
        var ordered = maximal
            .OrderByDescending(static pair => pair.Value.Sets.Count)
            .ThenByDescending(static pair => pair.Value.Answers.Count)
            .ThenBy(static pair => pair.Key, StringComparer.Ordinal);

        var taken = existing.Select(static list => list.ListId).ToHashSet(StringComparer.Ordinal);
        var held = existing.Select(static list => RunKey(list.Answers)).ToHashSet(StringComparer.Ordinal);
        var result = new List<SharedAnswerList>();
        foreach (var pair in ordered)
        {
            if (held.Contains(pair.Key))
            {
                continue;
            }

            var id = string.Join('-', pair.Value.Answers.Select(static answer => answer.AnswerId));
            var unique = id;
            for (var n = 2; !taken.Add(unique); n++)
            {
                unique = id + "-" + n.ToString(CultureInfo.InvariantCulture);
            }

            result.Add(new SharedAnswerList(unique, pair.Value.Answers));
        }

        return result;
    }

    // The identity of a run of answers: each answer's id, canonical form, aliases and dialects, with a delimiter that no content uses.
    private static string RunKey(IEnumerable<Answer> answers)
    {
        return string.Concat(answers.Select(static answer =>
            "\u0002" + answer.AnswerId + "\u0001" + answer.Canonical + "\u0001" + string.Join("\u0003", answer.Aliases) + "\u0001" + string.Join("\u0003", answer.Dialects)));
    }

    // A shared list's answers carry their own dialects: an include then matches exactly what the list says, whatever set includes it.
    private static JsonObject ListTree(SharedAnswerList list)
    {
        var answers = new JsonArray();
        foreach (var answer in list.Answers)
        {
            answers.Add(new JsonObject
            {
                ["answerId"] = answer.AnswerId,
                ["canonical"] = answer.Canonical,
                ["aliases"] = StringArray(answer.Aliases),
                ["dialects"] = StringArray(answer.Dialects),
            });
        }

        return new JsonObject { ["listId"] = list.ListId, ["answers"] = answers };
    }

    private static JsonArray StringArray(IEnumerable<string> values)
    {
        var array = new JsonArray();
        foreach (var value in values)
        {
            array.Add(value);
        }

        return array;
    }

    private static int CountDialects(JsonNode? node)
    {
        return node switch
        {
            JsonObject obj => obj.Sum(pair => (pair.Key == "dialects" ? 1 : 0) + CountDialects(pair.Value)),
            JsonArray array => array.Sum(CountDialects),
            _ => 0,
        };
    }

    // ---- prompts: a file's defaults, kept if it has them and chosen from its own prompts if not; then every prompt in the shorthand against them.

    private static void PlanPrompts(string root, List<FileChange> changes, Counter counts)
    {
        foreach (var relative in FilesOf(root, ContentPaths.PromptFolder))
        {
            var text = File.ReadAllText(PathOf(root, relative), Encoding.UTF8);
            var original = JsonNode.Parse(text)!;
            var prompts = PromptShorthand.Expand(text);
            var existing = original is JsonObject file && file["defaults"] is { } node ? PromptDefaults.FromJson(node.ToJsonString()) : null;
            var defaults = existing ?? ChooseDefaults(prompts);

            var migrated = JsonNode.Parse(PromptShorthand.Convert(prompts, defaults))!;
            var before = EntryCounts(original);
            var after = EntryCounts(migrated);
            counts.PromptsWithListEntriesLeftOut += before.Zip(after, static (was, now) => now < was ? 1 : 0).Sum();
            if (existing is null && defaults is not null)
            {
                counts.PromptFilesWithDefaults++;
            }

            AddIfChanged(changes, relative, original, migrated);
        }
    }

    // The entries of a file's prompt lists (allowedIntentIds and slotGrammarIds), per prompt, in the file's order.
    private static IEnumerable<int> EntryCounts(JsonNode root)
    {
        var prompts = root is JsonObject obj ? obj["prompts"]!.AsArray() : root.AsArray();
        foreach (var prompt in prompts.OfType<JsonObject>())
        {
            yield return ((prompt["allowedIntentIds"] as JsonArray)?.Count ?? 0) + ((prompt["slotGrammarIds"] as JsonArray)?.Count ?? 0);
        }
    }

    /// <summary>
    /// The defaults a file's prompts are written against: the mode, difficulty and slot grammars that more than half of them share, and the intents every
    /// prompt lists, in the order the first prompt lists them. Null when the prompts share nothing (the file then keeps no defaults object).
    /// </summary>
    internal static PromptDefaults? ChooseDefaults(IReadOnlyList<PromptSpec> prompts)
    {
        if (prompts.Count == 0)
        {
            return null;
        }

        var mode = Majority(prompts, static prompt => prompt.Mode.ToString());
        var difficulty = Majority(prompts, static prompt => prompt.Difficulty.ToString());
        var slots = Majority(prompts, static prompt => string.Join('\u0001', prompt.SlotGrammarIds));
        var slotGrammarIds = slots is null ? null : prompts.First(prompt => string.Join('\u0001', prompt.SlotGrammarIds) == slots).SlotGrammarIds.ToList();
        var common = prompts.Select(static prompt => prompt.AllowedIntentIds.ToHashSet(StringComparer.Ordinal)).Aggregate(static (all, next) => { all.IntersectWith(next); return all; });
        var intents = prompts[0].AllowedIntentIds.Where(common.Contains).Distinct(StringComparer.Ordinal).ToList();
        if (mode is null && difficulty is null && slotGrammarIds is null && intents.Count == 0)
        {
            return null;
        }

        return new PromptDefaults(
            mode is null ? null : Enum.Parse<RecognitionMode>(mode),
            difficulty is null ? null : Enum.Parse<Difficulty>(difficulty),
            AllowedIntentIds: intents.Count == 0 ? null : intents,
            SlotGrammarIds: slotGrammarIds);
    }

    // The value more than half the prompts share (the first of the most common on a tie); null when none is that common.
    private static string? Majority(IReadOnlyList<PromptSpec> prompts, Func<PromptSpec, string> value)
    {
        var top = prompts.GroupBy(value).OrderByDescending(static group => group.Count()).First();
        return top.Count() * 2 > prompts.Count ? top.Key : null;
    }

    // ---- provenance: a new shared list is a file of the bundle, so it needs its item (hand-authored: the lists are made from the answers the sets give).

    private static void PlanProvenance(string root, List<FileChange> changes, IReadOnlyList<SharedAnswerList> written)
    {
        var provenance = ReadTree(root, ProvenanceFile);
        var covered = provenance["items"]!.AsArray().Select(static item => Text(item!["path"])).ToHashSet(StringComparer.Ordinal);
        var missing = written.Select(static list => SharedFolder + list.ListId + ".json").Where(path => !covered.Contains(path)).ToList();
        if (missing.Count == 0)
        {
            return;
        }

        // The file's own lines are kept: the new items go after the last item, one per line, as the rest are written.
        var lines = File.ReadAllText(PathOf(root, ProvenanceFile), Encoding.UTF8).Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n').ToList();
        var last = lines.FindLastIndex(static line => line.TrimStart().StartsWith("{ \"path\"", StringComparison.Ordinal));
        if (last < 0)
        {
            throw new InvalidOperationException($"{ProvenanceFile} has no item to add the shared lists after.");
        }

        if (!lines[last].TrimEnd().EndsWith(",", StringComparison.Ordinal))
        {
            lines[last] = lines[last].TrimEnd() + ",";
        }

        var items = missing.Select(path => $"    {{ \"path\": \"{path}\", \"generatedBy\": \"hand-authored\", \"approvedBy\": null, \"approvedOn\": null }}").ToList();
        for (var i = 0; i < items.Count - 1; i++)
        {
            items[i] += ",";
        }

        lines.InsertRange(last + 1, items);
        changes.Add(new FileChange(ProvenanceFile, string.Join('\n', lines)));
    }

    // ---- helpers

    // The JSON files under a folder of the bundle, by their path relative to the bundle, in ordinal order.
    private static IReadOnlyList<string> FilesOf(string root, string folder)
    {
        var directory = PathOf(root, folder.TrimEnd('/'));
        if (!Directory.Exists(directory))
        {
            return [];
        }

        return Directory.EnumerateFiles(directory, "*.json", SearchOption.AllDirectories)
            .Select(path => Path.GetRelativePath(root, path).Replace(Path.DirectorySeparatorChar, '/'))
            .Order(StringComparer.Ordinal)
            .ToList();
    }

    private static string PathOf(string root, string relative) => Path.Combine(root, relative.Replace('/', Path.DirectorySeparatorChar));

    private static JsonNode ReadTree(string root, string relative)
    {
        return JsonNode.Parse(File.ReadAllText(PathOf(root, relative), Encoding.UTF8)) ?? throw new JsonException($"{relative} is empty.");
    }

    private static string? Text(JsonNode? node) => node is JsonValue value && value.TryGetValue<string>(out var text) ? text : null;

    // A file whose tree changes is planned with its new text, in the bundle's style; a file whose tree does not change is left alone.
    private static void AddIfChanged(List<FileChange> changes, string relative, JsonNode original, JsonNode migrated)
    {
        if (!JsonNode.DeepEquals(original, migrated))
        {
            changes.Add(new FileChange(relative, ContentJsonWriter.Write(migrated)));
        }
    }

    private sealed class Counter
    {
        public int PoolIdsLeftOut;
        public int LineIdsLeftOut;
        public int AnswerDialectListsLeftOut;
        public int IncludesWritten;
        public int SharedListsWritten;
        public int PromptsWithListEntriesLeftOut;
        public int PromptFilesWithDefaults;

        public DefaultsStatistics Build() => new(
            PoolIdsLeftOut,
            LineIdsLeftOut,
            AnswerDialectListsLeftOut,
            IncludesWritten,
            SharedListsWritten,
            PromptsWithListEntriesLeftOut,
            PromptFilesWithDefaults);
    }
}
