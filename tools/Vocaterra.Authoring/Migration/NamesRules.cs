using System.Globalization;
using System.Text;
using System.Text.Json.Nodes;
using Vocaterra.Nlp.Content;

namespace Vocaterra.Authoring.Migration;

/// <summary>What the rules decided: every name that changes, and the facts the rewriting needs about them (CL09).</summary>
/// <param name="Pools">Old pool id to new pool id, for the pools whose id changes (several old ids may share a new one: a shared pool).</param>
/// <param name="Prompts">Old prompt id to new prompt id.</param>
/// <param name="Npcs">Old NPC id to new NPC id (<c>villager</c> to <c>mayor</c>), for the NPCs the bundle still has under the old id.</param>
/// <param name="Shared">The shared pools: new pool id to the old pools it took in, in the NPC order of the bundle.</param>
/// <param name="SharedFamilies">Family name (<c>nice</c>) to its shared pool, for the families that merged.</param>
/// <param name="Speakers">New lesson pool id to the NPC who speaks it, for the lesson pools whose speaker is not the guide.</param>
/// <param name="SpeakerHome">New lesson pool id to the lesson that owns it (and writes its speaker in its file).</param>
/// <param name="PoolOrigin">Old pool id to the NPC (new id) it was the pool of, for each pool the rules renamed (the voice that recorded it).</param>
/// <param name="NpcOrder">The NPCs' new ids, in the index's order.</param>
/// <param name="Overridden">The shared families (<c>nice</c>) some NPC says in other words, and so keeps its own pool for: a module cannot name them as <c>{npc}_nice</c>.</param>
public sealed record NamesMap(
    IReadOnlyDictionary<string, string> Pools,
    IReadOnlyDictionary<string, string> Prompts,
    IReadOnlyDictionary<string, string> Npcs,
    IReadOnlyDictionary<string, IReadOnlyList<string>> Shared,
    IReadOnlyDictionary<string, string> SharedFamilies,
    IReadOnlyDictionary<string, string> Speakers,
    IReadOnlyDictionary<string, string> SpeakerHome,
    IReadOnlyDictionary<string, string> PoolOrigin,
    IReadOnlyList<string> NpcOrder,
    IReadOnlySet<string> Overridden)
{
    /// <summary>Whether nothing changes.</summary>
    public bool IsEmpty => Pools.Count == 0 && Prompts.Count == 0 && Npcs.Count == 0;

    /// <summary>
    /// Old ids of pools and prompts that are no longer in the bundle, with their new ids (the exceptions table's entries for names an earlier run already renamed): content
    /// that comes in later under old names (CLm4: a merge of lesson 10, written before the naming pass) names them, and they are rewritten like the others. Nothing is renamed or counted for them.
    /// </summary>
    public IReadOnlyDictionary<string, string> Aliases { get; init; } = new Dictionary<string, string>(StringComparer.Ordinal);
}

/// <summary>A problem the rules cannot settle: the names to give the exceptions table.</summary>
public sealed class NamesException(IReadOnlyList<string> problems) : Exception("migrate names: " + string.Join("; ", problems))
{
    /// <summary>The problems, one per name.</summary>
    public IReadOnlyList<string> Problems { get; } = problems;
}

/// <summary>
/// The rules of <c>content migrate names</c> (CL09, D-game-41): the new name of every dialogue pool and prompt, derived from the bundle itself. Every name is
/// <c>&lt;owner&gt;.&lt;name&gt;</c>, the owner an NPC id, a lesson id or a shared module.
/// <list type="bullet">
/// <item>A pool <c>&lt;prefix&gt;_&lt;name&gt;</c> of an NPC (its id, or its <c>poolPrefix</c>) is <c>&lt;npc&gt;.&lt;name&gt;</c>.</item>
/// <item>A family (the same <c>&lt;name&gt;</c> over the NPCs) that at least <see cref="MinimumUsers"/> NPCs hold in the same words, order and size, is one shared pool,
/// <c>small_talk.&lt;name&gt;</c> or the table's name; an NPC whose words differ keeps its own pool as the override.</item>
/// <item>A lesson pool <c>guide.lesson.[&lt;npc&gt;.]&lt;name&gt;</c> is <c>&lt;lesson&gt;.&lt;name&gt;</c>: the first lesson (in the lessons' order) whose steps use it, or whose
/// phrases are the ones the phrase sheet gives it as audio or as the review line; the speaker (the NPC in the old name) moves to that lesson's <c>speakers</c>. A pool no lesson
/// uses belongs to its speaker (<c>&lt;npc&gt;.lesson_&lt;name&gt;</c>, the guide's <c>guide.&lt;name&gt;</c>). Two pools that would get one name take their speaker into it (<c>&lt;lesson&gt;.&lt;npc&gt;_&lt;name&gt;</c>), a
/// pool of an NPC that would meet an existing id takes <c>lesson_</c> into it.</item>
/// <item>A prompt of an NPC (<c>&lt;prefix&gt;-&lt;name&gt;</c>) is <c>&lt;agent&gt;.&lt;name&gt;</c> with its hyphens as underscores, the agent being the prompt's own; a
/// <c>lesson-&lt;name&gt;</c> prompt is <c>&lt;lesson&gt;.&lt;name&gt;</c> by the same lesson rule, else <c>&lt;agent&gt;.lesson_&lt;name&gt;</c>.</item>
/// <item>The core's reserved pools (<c>answer_accepted</c>, <c>not_understood</c>, <c>feedback.*</c>, <c>repair.*</c>) and every name already in the convention stay.</item>
/// </list>
/// A name the rules cannot place is a problem that names it: the exceptions table gets an entry for it. The result is a fixed point: on content already in the
/// convention the map is empty.
/// </summary>
public static class NamesRules
{
    /// <summary>The fewest NPCs that must hold a family, all in the same words, for it to become a shared pool.</summary>
    public const int MinimumUsers = 4;

    private const string LessonPoolPrefix = "guide.lesson.";
    private const string Guide = "guide";

    /// <summary>Works out the map from the facts and the exceptions table.</summary>
    /// <exception cref="NamesException">A name has no rule and no entry, or two names meet.</exception>
    public static NamesMap Derive(NamesFacts facts, NamesTable table)
    {
        ArgumentNullException.ThrowIfNull(facts);
        ArgumentNullException.ThrowIfNull(table);
        var problems = new List<string>();
        var npcs = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var id in facts.NpcIds)
        {
            if (table.Npcs.TryGetValue(id, out var renamed) && !string.Equals(renamed, id, StringComparison.Ordinal))
            {
                npcs[id] = renamed;
            }
        }

        // An NPC already renamed whose old id still stands in content that came in later (a lesson written before the rename, CLm4) is renamed there too.
        foreach (var (old, renamed) in table.Npcs)
        {
            if (!facts.NpcIds.Contains(old) && facts.NpcIds.Contains(renamed) && !string.Equals(old, renamed, StringComparison.Ordinal))
            {
                npcs[old] = renamed;
            }
        }

        string NpcNew(string id) => npcs.GetValueOrDefault(id, id);
        var npcOrder = facts.NpcIds.Select((id, index) => (id, index)).ToDictionary(static p => p.id, static p => p.index, StringComparer.Ordinal);
        var owners = new HashSet<string>(StringComparer.Ordinal) { NamesTable.DefaultSharedOwner, "feedback", "repair", Guide };
        owners.UnionWith(facts.NpcIds);
        owners.UnionWith(facts.NpcIds.Select(NpcNew));
        owners.UnionWith(table.Npcs.Values);
        owners.UnionWith(facts.Lessons.Select(static l => l.Id));
        owners.UnionWith(table.Shared.Values.Select(static v => v.Split('.')[0]));

        var pools = new Dictionary<string, string>(StringComparer.Ordinal);
        var existing = facts.Pools.Select(static p => p.Id).ToHashSet(StringComparer.Ordinal);
        var families = new SortedDictionary<string, List<(string Prefix, string Pool)>>(StringComparer.Ordinal);
        var lessonPools = new List<string>();

        foreach (var pool in facts.Pools)
        {
            var id = pool.Id;
            if (table.Pools.TryGetValue(id, out var given))
            {
                pools[id] = given;
            }
            else if (IsReserved(id))
            {
                // the core's: its names are code
            }
            else if (id.StartsWith(LessonPoolPrefix, StringComparison.Ordinal))
            {
                lessonPools.Add(id);
            }
            else if (SplitPrefix(id, facts.PrefixOf) is { } split)
            {
                if (!families.TryGetValue(split.Name, out var members))
                {
                    families[split.Name] = members = [];
                }

                members.Add((split.Prefix, id));
            }
            else if (!(id.Contains('.', StringComparison.Ordinal) && owners.Contains(id[..id.IndexOf('.', StringComparison.Ordinal)])))
            {
                problems.Add($"pool '{id}': no rule names it; give it an entry in {NamesTable.RelativePath} (\"pools\")");
            }
        }

        var shared = new SortedDictionary<string, List<string>>(StringComparer.Ordinal);
        var sharedFamilies = new SortedDictionary<string, string>(StringComparer.Ordinal);
        var overridden = new SortedSet<string>(StringComparer.Ordinal);
        var origin = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var (name, members) in families)
        {
            members.Sort((a, b) => npcOrder[facts.PrefixOf[a.Prefix]].CompareTo(npcOrder[facts.PrefixOf[b.Prefix]]));
            var texts = members.ToDictionary(static m => m.Pool, m => facts.Pool(m.Pool)!.Value.Key, StringComparer.Ordinal);
            string? target = table.Shared.TryGetValue(name, out var named) ? named : null;
            if (target is null && members.Count >= MinimumUsers && members.Select(m => texts[m.Pool]).Distinct(StringComparer.Ordinal).Count() == 1)
            {
                target = NamesTable.DefaultSharedOwner + "." + name;
            }

            if (target is null)
            {
                foreach (var (prefix, pool) in members)
                {
                    pools[pool] = NpcNew(facts.PrefixOf[prefix]) + "." + name;
                }

                continue;
            }

            // The shared pool says what most of its NPCs said (the first NPC's when none leads); an NPC that said otherwise keeps its own pool, the override.
            var reference = facts.Pool(target) is { } already
                ? already.Key
                : members.GroupBy(m => texts[m.Pool], StringComparer.Ordinal)
                    .OrderByDescending(static g => g.Count())
                    .ThenBy(g => g.Min(m => npcOrder[facts.PrefixOf[m.Prefix]]))
                    .First().Key;
            foreach (var (prefix, pool) in members)
            {
                if (string.Equals(texts[pool], reference, StringComparison.Ordinal))
                {
                    pools[pool] = target;
                    if (!shared.TryGetValue(target, out var taken))
                    {
                        shared[target] = taken = [];
                    }

                    taken.Add(pool);
                    sharedFamilies[name] = target;
                }
                else
                {
                    pools[pool] = NpcNew(facts.PrefixOf[prefix]) + "." + name;
                    overridden.Add(name);
                }
            }
        }

        foreach (var (pool, owner) in pools)
        {
            if (SplitPrefix(pool, facts.PrefixOf) is { } split)
            {
                origin[pool] = NpcNew(facts.PrefixOf[split.Prefix]);
            }
        }

        var speakers = new Dictionary<string, string>(StringComparer.Ordinal);
        var speakerHome = new Dictionary<string, string>(StringComparer.Ordinal);
        PlaceLessonPools(facts, table, lessonPools, pools, existing, NpcNew, speakers, speakerHome, origin);

        var prompts = PlacePrompts(facts, table, NpcNew, problems);
        foreach (var key in pools.Keys.Where(k => prompts.ContainsKey(k)))
        {
            problems.Add($"'{key}' is both a pool and a prompt, and the two would be renamed alike");
        }

        // Two names that meet. A shared pool is one name by design.
        foreach (var group in pools.GroupBy(static p => p.Value, StringComparer.Ordinal).Where(g => g.Count() > 1 && !shared.ContainsKey(g.Key)))
        {
            problems.Add($"pools {string.Join(", ", group.Select(static p => "'" + p.Key + "'"))} would all be '{group.Key}'");
        }

        foreach (var pair in pools.Where(p => existing.Contains(p.Value) && !pools.ContainsKey(p.Value) && !shared.ContainsKey(p.Value)))
        {
            problems.Add($"pool '{pair.Key}' would be '{pair.Value}', which another pool already is");
        }

        foreach (var group in prompts.GroupBy(static p => p.Value, StringComparer.Ordinal).Where(static g => g.Count() > 1))
        {
            problems.Add($"prompts {string.Join(", ", group.Select(static p => "'" + p.Key + "'"))} would all be '{group.Key}'");
        }

        foreach (var pair in prompts.Where(p => facts.Prompts.ContainsKey(p.Value) && !prompts.ContainsKey(p.Value)))
        {
            problems.Add($"prompt '{pair.Key}' would be '{pair.Value}', which another prompt already is");
        }

        if (problems.Count > 0)
        {
            throw new NamesException(problems);
        }

        var aliases = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var (old, given) in table.Pools.Where(p => !existing.Contains(p.Key) && !pools.ContainsKey(p.Key)))
        {
            aliases[old] = given;
        }

        foreach (var (old, given) in table.Prompts.Where(p => !facts.Prompts.ContainsKey(p.Key) && !prompts.ContainsKey(p.Key)))
        {
            aliases[old] = given;
        }

        return new NamesMap(
            pools.Where(static p => p.Key != p.Value).ToDictionary(static p => p.Key, static p => p.Value, StringComparer.Ordinal),
            prompts.Where(static p => p.Key != p.Value).ToDictionary(static p => p.Key, static p => p.Value, StringComparer.Ordinal),
            npcs,
            shared.ToDictionary(static p => p.Key, static p => (IReadOnlyList<string>)p.Value, StringComparer.Ordinal),
            sharedFamilies,
            speakers,
            speakerHome,
            origin,
            facts.NpcIds.Select(NpcNew).ToList(),
            overridden)
        {
            Aliases = aliases,
        };
    }

    private static void PlaceLessonPools(
        NamesFacts facts,
        NamesTable table,
        List<string> lessonPools,
        Dictionary<string, string> pools,
        HashSet<string> existing,
        Func<string, string> npcNew,
        Dictionary<string, string> speakers,
        Dictionary<string, string> speakerHome,
        Dictionary<string, string> origin)
    {
        var placed = new List<(string Old, string Who, string Name, string? Lesson)>();
        foreach (var id in lessonPools)
        {
            var rest = id[LessonPoolPrefix.Length..];
            var segments = rest.Split('.');
            var speaks = segments.Length > 1 && facts.PrefixOf.TryGetValue(segments[0], out var npc);
            placed.Add((id, speaks ? facts.PrefixOf[segments[0]] : Guide, speaks ? string.Join('.', segments.Skip(1)) : rest, facts.LessonOwnerOfPool(id)));
        }

        // Names in use outside the lesson pools: every id the rules left as it is and every name already given.
        var taken = new HashSet<string>(existing.Except(lessonPools), StringComparer.Ordinal);
        taken.ExceptWith(pools.Keys);
        taken.UnionWith(pools.Values);

        // A pool no lesson uses is its speaker's, marked lesson_ as the host's teaching line (code says it, no agent does): <npc>.lesson_<name>; the guide's keep <guide>.<name>.
        string Candidate((string Old, string Who, string Name, string? Lesson) p) =>
            p.Lesson is not null ? p.Lesson + "." + p.Name : p.Who == Guide ? Guide + "." + p.Name : npcNew(p.Who) + ".lesson_" + p.Name;
        var count = placed.GroupBy(Candidate, StringComparer.Ordinal).ToDictionary(static g => g.Key, static g => g.Count(), StringComparer.Ordinal);
        foreach (var p in placed)
        {
            var given = table.Pools.GetValueOrDefault(p.Old);
            var assigned = given ?? Candidate(p);
            if (given is null && (count[assigned] > 1 || taken.Contains(assigned)))
            {
                assigned = p.Lesson is null ? npcNew(p.Who) + ".lesson_" + p.Name : p.Lesson + "." + npcNew(p.Who) + "_" + p.Name;
            }

            pools[p.Old] = assigned;
            origin[p.Old] = npcNew(p.Who);
            if (p.Lesson is not null && p.Who != Guide && assigned.StartsWith(p.Lesson + ".", StringComparison.Ordinal))
            {
                speakers[assigned] = npcNew(p.Who);
                speakerHome[assigned] = p.Lesson;
            }
        }
    }

    private static Dictionary<string, string> PlacePrompts(NamesFacts facts, NamesTable table, Func<string, string> npcNew, List<string> problems)
    {
        var prompts = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var (id, agent) in facts.Prompts)
        {
            if (table.Prompts.TryGetValue(id, out var given))
            {
                prompts[id] = given;
            }
            else if (id.Contains('.', StringComparison.Ordinal))
            {
                // already <owner>.<name>
            }
            else if (id.StartsWith("lesson-", StringComparison.Ordinal))
            {
                var name = id["lesson-".Length..].Replace('-', '_');
                prompts[id] = facts.LessonOwnerOfPrompt(id) is { } lesson ? lesson + "." + name : npcNew(agent ?? Guide) + ".lesson_" + name;
            }
            else if (id.IndexOf('-', StringComparison.Ordinal) is var cut and > 0)
            {
                prompts[id] = npcNew(agent ?? Guide) + "." + id[(cut + 1)..].Replace('-', '_');
            }
            else
            {
                problems.Add($"prompt '{id}': no rule names it; give it an entry in {NamesTable.RelativePath} (\"prompts\")");
            }
        }

        return prompts;
    }

    private static bool IsReserved(string id) =>
        id is "answer_accepted" or "not_understood"
        || id.StartsWith("feedback.", StringComparison.Ordinal)
        || id.StartsWith("repair.", StringComparison.Ordinal);

    /// <summary>The NPC prefix and the rest of a pool id <c>&lt;prefix&gt;_&lt;name&gt;</c>, the longest prefix that is some NPC's, or <see langword="null"/>.</summary>
    internal static (string Prefix, string Name)? SplitPrefix(string id, IReadOnlyDictionary<string, string> prefixOf)
    {
        string? best = null;
        foreach (var prefix in prefixOf.Keys)
        {
            if (id.Length > prefix.Length + 1 && id.StartsWith(prefix + "_", StringComparison.Ordinal) && (best is null || prefix.Length > best.Length))
            {
                best = prefix;
            }
        }

        return best is null ? null : (best, id[(best.Length + 1)..]);
    }
}

/// <summary>What the rules read from a bundle (CL09): the pools, the NPCs, the lessons, the phrases and the prompts, by raw JSON, so a bundle in any state of the migration reads.</summary>
public sealed class NamesFacts
{
    private readonly Dictionary<string, (string Id, string Key, int Count)> _pools = new(StringComparer.Ordinal);

    private NamesFacts(IReadOnlyList<string> npcIds, Dictionary<string, string> prefixOf, IReadOnlyList<LessonFacts> lessons, IReadOnlyList<PhraseFacts> phrases, IReadOnlyDictionary<string, string?> prompts)
    {
        NpcIds = npcIds;
        PrefixOf = prefixOf;
        Lessons = lessons;
        Phrases = phrases;
        Prompts = prompts;
    }

    /// <summary>The NPC ids, in the index's order.</summary>
    public IReadOnlyList<string> NpcIds { get; }

    /// <summary>Pool prefix (an NPC's <c>poolPrefix</c>, else its id) to NPC id.</summary>
    public IReadOnlyDictionary<string, string> PrefixOf { get; }

    /// <summary>The lessons, in their order.</summary>
    public IReadOnlyList<LessonFacts> Lessons { get; }

    /// <summary>The phrase sheet's rows.</summary>
    public IReadOnlyList<PhraseFacts> Phrases { get; }

    /// <summary>Prompt id to its agent id (<see langword="null"/> for the guide), in the bundle's order.</summary>
    public IReadOnlyDictionary<string, string?> Prompts { get; }

    /// <summary>Every dialogue pool: id, the words of its variants (one key) and its size.</summary>
    public IReadOnlyList<(string Id, string Key, int Count)> Pools => _pools.Values.ToList();

    /// <summary>The pool with this id as (id, key), or <see langword="null"/>.</summary>
    public (string Id, string Key, int Count)? Pool(string id) => _pools.TryGetValue(id, out var pool) ? pool : null;

    /// <summary>A lesson: its id and every string value of its file, and the phrases its steps teach.</summary>
    public sealed record LessonFacts(string Id, IReadOnlySet<string> Strings, IReadOnlySet<string> Phrases);

    /// <summary>A phrase row: its id, its prompt and every string value of its row.</summary>
    public sealed record PhraseFacts(string Id, string? Prompt, IReadOnlySet<string> Strings);

    /// <summary>Reads the facts from a bundle folder.</summary>
    /// <param name="bundle">The bundle folder (<c>content/game-v1</c>).</param>
    /// <exception cref="InvalidDataException">A file the rules need is missing or is not what it should be.</exception>
    /// <param name="retiredNpcs">Old NPC id to new NPC id (the table's <c>npcs</c>): content that comes in after the rename (CLm4, a merge of lesson 10 written when the mayor was still <c>villager</c>) names pools <c>guide.lesson.villager.&lt;name&gt;</c>; the old id then stands for the new NPC as a pool prefix.</param>
    public static NamesFacts Read(string bundle, IReadOnlyDictionary<string, string>? retiredNpcs = null)
    {
        var npcIds = StringList(Tree(bundle, "game/npcs.json")?["npcs"], "game/npcs.json: npcs");
        var prefixOf = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var id in npcIds)
        {
            var npc = Tree(bundle, "game/npcs/" + id + ".json") as JsonObject ?? throw new InvalidDataException($"game/npcs/{id}.json is missing.");
            prefixOf[npc["poolPrefix"]?.GetValue<string>() ?? id] = id;
        }

        foreach (var (old, renamed) in retiredNpcs ?? new Dictionary<string, string>())
        {
            if (!npcIds.Contains(old) && npcIds.Contains(renamed) && !prefixOf.ContainsKey(old))
            {
                prefixOf[old] = renamed;
            }
        }

        var lessons = new List<LessonFacts>();
        if (Tree(bundle, "game/lessons.json") is { } index)
        {
            foreach (var id in StringList(index["lessons"], "game/lessons.json: lessons"))
            {
                var tree = Tree(bundle, "game/lessons/" + id + ".json") ?? throw new InvalidDataException($"game/lessons/{id}.json is missing.");
                var phrases = new HashSet<string>(StringComparer.Ordinal);
                foreach (var step in tree["steps"]?.AsArray().OfType<JsonObject>() ?? [])
                {
                    AddText(phrases, step["phrase"]);
                    foreach (var candidate in step["candidates"]?.AsArray().OfType<JsonObject>() ?? [])
                    {
                        AddText(phrases, candidate["phrase"]);
                    }
                }

                lessons.Add(new LessonFacts(id, Strings(tree), phrases));
            }
        }

        var sheet = new List<PhraseFacts>();
        if (Tree(bundle, "game/phrases.json")?["phrases"] is JsonArray rows)
        {
            foreach (var row in rows.OfType<JsonObject>())
            {
                sheet.Add(new PhraseFacts(row["id"]?.GetValue<string>() ?? string.Empty, row["prompt"] is JsonValue p && p.TryGetValue<string>(out var prompt) ? prompt : null, Strings(row)));
            }
        }

        var prompts = new Dictionary<string, string?>(StringComparer.Ordinal);
        var promptFile = Path.Combine(bundle, "prompts");
        if (Directory.Exists(promptFile))
        {
            foreach (var file in Directory.EnumerateFiles(promptFile, "*.json").Order(StringComparer.Ordinal))
            {
                foreach (var spec in PromptShorthand.Expand(File.ReadAllText(file, Encoding.UTF8)))
                {
                    prompts[spec.PromptId] = spec.AgentId;
                }
            }
        }

        var facts = new NamesFacts(npcIds, prefixOf, lessons, sheet, prompts);
        var dialogue = Path.Combine(bundle, "dialogue");
        if (Directory.Exists(dialogue))
        {
            foreach (var file in Directory.EnumerateFiles(dialogue, "*.json").Order(StringComparer.Ordinal))
            {
                if (JsonNode.Parse(File.ReadAllText(file, Encoding.UTF8))?["pools"] is not JsonObject pools)
                {
                    continue;
                }

                foreach (var (id, node) in pools)
                {
                    var variants = (node as JsonObject)?["variants"]?.AsArray().OfType<JsonObject>().ToList() ?? [];
                    if (node is JsonObject pool && (pool.ContainsKey("poolId") || variants.Any(static v => v.ContainsKey("lineId"))))
                    {
                        throw new InvalidDataException($"{Path.GetFileName(file)}: pool '{id}' names its own pool or line ids; run 'migrate defaults' first.");
                    }

                    facts._pools[id] = (id, string.Join('\u0001', variants.Select(static v => v["text"]?.GetValue<string>() ?? string.Empty)) + "\u0002" + variants.Count.ToString(CultureInfo.InvariantCulture), variants.Count);
                }
            }
        }

        return facts;
    }

    /// <summary>The first lesson (in order) whose steps use the pool's lines, or whose phrases the sheet gives the pool's lines to; <see langword="null"/> when none.</summary>
    public string? LessonOwnerOfPool(string pool)
    {
        bool Names(string text) => text == pool || (text.Length > pool.Length + 1 && text.StartsWith(pool + ".", StringComparison.Ordinal) && text[(pool.Length + 1)..].All(char.IsAsciiDigit));
        if (Lessons.FirstOrDefault(l => l.Strings.Any(Names)) is { } direct)
        {
            return direct.Id;
        }

        var phrases = Phrases.Where(p => p.Strings.Any(Names)).Select(static p => p.Id).ToHashSet(StringComparer.Ordinal);
        return Lessons.FirstOrDefault(l => l.Phrases.Overlaps(phrases))?.Id;
    }

    /// <summary>The first lesson (in order) whose steps name the prompt, or that teaches a phrase whose row names it; <see langword="null"/> when none.</summary>
    public string? LessonOwnerOfPrompt(string prompt)
    {
        if (Lessons.FirstOrDefault(l => l.Strings.Contains(prompt)) is { } direct)
        {
            return direct.Id;
        }

        var phrases = Phrases.Where(p => string.Equals(p.Prompt, prompt, StringComparison.Ordinal)).Select(static p => p.Id).ToHashSet(StringComparer.Ordinal);
        return Lessons.FirstOrDefault(l => l.Phrases.Overlaps(phrases))?.Id;
    }

    private static JsonNode? Tree(string bundle, string relative)
    {
        var path = Path.Combine(bundle, relative.Replace('/', Path.DirectorySeparatorChar));
        return File.Exists(path) ? JsonNode.Parse(File.ReadAllText(path, Encoding.UTF8)) : null;
    }

    private static List<string> StringList(JsonNode? node, string what) =>
        node is JsonArray array ? array.Select(static n => n?.GetValue<string>() ?? string.Empty).ToList() : throw new InvalidDataException($"{what} is missing.");

    private static void AddText(HashSet<string> set, JsonNode? node)
    {
        if (node is JsonValue value && value.TryGetValue<string>(out var text))
        {
            set.Add(text);
        }
    }

    private static HashSet<string> Strings(JsonNode node)
    {
        var all = new HashSet<string>(StringComparer.Ordinal);
        Collect(node, all);
        return all;
    }

    private static void Collect(JsonNode? node, HashSet<string> into)
    {
        switch (node)
        {
            case JsonValue value when value.TryGetValue<string>(out var text):
                into.Add(text);
                break;
            case JsonObject obj:
                foreach (var (_, child) in obj)
                {
                    Collect(child, into);
                }

                break;
            case JsonArray array:
                foreach (var child in array)
                {
                    Collect(child, into);
                }

                break;
        }
    }
}
