using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Vocaterra.Game.Core.Content;
using Vocaterra.Nlp.Content;

namespace Vocaterra.Authoring;

/// <summary>Where an id is defined: its kind, the file (bundle-relative, or <c>locale/&lt;code&gt;/…</c>) and the JSON path of the value.</summary>
/// <param name="Kind">What the id names (<c>npc</c>, <c>lesson step</c>, <c>dialogue pool</c>, ...).</param>
/// <param name="Id">The id.</param>
/// <param name="File">The file that defines it.</param>
/// <param name="Path">The JSON path of the defining value (<c>$.steps[3].id</c>).</param>
public sealed record IdDefinition(string Kind, string Id, string File, string Path);

/// <summary>One place an id is used: the kind of file it is in, the file and the JSON path of the value (or of the key, or of the locale string that names it).</summary>
/// <param name="Area">The kind of file: <c>agent</c>, <c>lesson</c>, <c>locale</c>, ...</param>
/// <param name="File">The file.</param>
/// <param name="Path">The JSON path.</param>
public sealed record IdUse(string Area, string File, string Path);

/// <summary>The uses of an id in one kind of file, in file and document order.</summary>
/// <param name="Area">The kind of file.</param>
/// <param name="Uses">The uses.</param>
public sealed record UseGroup(string Area, IReadOnlyList<IdUse> Uses);

/// <summary>The answer to <c>refs &lt;id&gt;</c>: the definitions, the uses grouped by kind of file and, when the id is unknown, the close matches.</summary>
/// <param name="Id">The id asked for.</param>
/// <param name="Definitions">Where it is defined (empty for an id that is only mentioned, or unknown).</param>
/// <param name="Uses">Every other place it appears, grouped by kind of file.</param>
/// <param name="CloseMatches">For an id with no definition and no use, the defined ids that look like it.</param>
public sealed record IdReferences(string Id, IReadOnlyList<IdDefinition> Definitions, IReadOnlyList<UseGroup> Uses, IReadOnlyList<IdDefinition> CloseMatches)
{
    /// <summary>Whether the id is defined or used anywhere.</summary>
    public bool Found => Definitions.Count > 0 || Uses.Count > 0;

    /// <summary>The number of uses over every group.</summary>
    public int UseCount => Uses.Sum(static g => g.Uses.Count);
}

/// <summary>
/// An index of every id of the content and of every place it appears, read from the JSON files themselves (the bundle's and the locale's) so a file the loader would refuse
/// still shows its ids. A definition is a value or a key at a known place (<see cref="Rules"/>: an NPC's <c>id</c>, a lesson step's <c>id</c>, a dialogue pool's key, a locale
/// string's key, ...); a use is any other string value or object key equal to the id, a locale key with the id as a dotted segment (<c>line.baker_greet.1</c> uses
/// <c>baker.greet</c>) and a <c>{npc:&lt;id&gt;}</c> placeholder in a locale string. The register files (<c>manifest.json</c>, <c>provenance.json</c>), the speech folder and the
/// imported lexicon are not read: they list files, not ids. The index is plain data and reads files in ordinal order, so its answers do not change from run to run.
/// </summary>
public sealed partial class IdIndex
{
    private const int MaxCloseMatches = 8;

    // A rule makes a definition: a kind, the files it applies to and the normalized JSON path of the id (array indexes are [*], the keys of a dictionary-like object *).
    private sealed record Rule(string Kind, Func<string, bool> Applies, string Path, bool IsKey = false);

    private static readonly string[] DictionaryParents = ["$.pools", "$.strings"];

    private static readonly Rule[] Rules =
    [
        new("agent", InFolder(ContentPaths.AgentFolder), "$.agentId"),
        new("agent state", InFolder(ContentPaths.AgentFolder), "$.states[*].id"),
        new("dialogue pool", Is(ContentPaths.Dialogue), "$.pools.*", IsKey: true),
        new("dialogue line", Is(ContentPaths.Dialogue), "$.pools.*.variants[*].lineId"),
        new("prompt", InFolder(ContentPaths.PromptFolder), "$[*].promptId"),
        new("prompt", InFolder(ContentPaths.PromptFolder), "$.prompts[*].promptId"), // the object form of CL08: { "defaults", "prompts" }
        new("answer set", InFolder(ContentPaths.AnswerSetFolder), "$.answerSetId"),
        new("intent", Is(ContentPaths.Intents), "$.intents[*].intentId"),
        new("npc", InFolder(GameFiles.NpcsFolder), "$.id"),
        new("lesson", InFolder(GameFiles.LessonsFolder), "$.id"),
        new("lesson step", InFolder(GameFiles.LessonsFolder), "$.steps[*].id"),
        new("objective", InFolder(GameFiles.ObjectivesFolder), "$.id"),
        new("objective step", InFolder(GameFiles.ObjectivesFolder), "$.steps[*].id"),
        new("procedure", InFolder(GameFiles.ProceduresFolder), "$.id"),
        new("procedure step", InFolder(GameFiles.ProceduresFolder), "$.steps[*].id"),
        new("phrase", Is(GameFiles.Phrases), "$.phrases[*].id"),
        new("noun", Is(GameFiles.Nouns), "$.nouns[*].lemma"),
        new("item", Is(GameFiles.Items), "$.items[*].name"),
        new("station", Is(GameFiles.Stations), "$.stations[*].id"),
        new("check item", Is(GameFiles.Checks), "$.items[*].id"),
        new("tip", Is(GameFiles.Tips), "$.tips[*].id"),
        new("control", Is(GameFiles.Controls), "$.controls[*].id"),
        new("host event", Is(GameFiles.HostEvents), "$.events[*].event"),
        new("weather kind", Is(GameFiles.Weather), "$.kinds[*].id"),
        new("biome", Is(GameFiles.Biomes), "$.biomes[*].id"),
        new("locale string", file => file.StartsWith(GameContentPaths.LocaleFolderName + "/", StringComparison.Ordinal), "$.strings.*", IsKey: true),
    ];

    private sealed record Occurrence(string File, string Path);

    private readonly List<IdDefinition> _definitions = [];
    private readonly Dictionary<string, List<Occurrence>> _occurrences = new(StringComparer.Ordinal);
    private readonly List<(string Key, Occurrence Where)> _localeKeys = [];
    private readonly List<(string File, string Path, string ListId)> _includes = [];
    private readonly Dictionary<string, List<(string AnswerId, string Path)>> _sharedAnswers = new(StringComparer.Ordinal);

    private IdIndex()
    {
    }

    /// <summary>Every definition, in file and document order.</summary>
    public IReadOnlyList<IdDefinition> Definitions => _definitions;

    /// <summary>The number of distinct ids the index defines.</summary>
    public int IdCount => _definitions.Select(static d => d.Id).Distinct(StringComparer.Ordinal).Count();

    /// <summary>Reads the bundle's and the locale's JSON files.</summary>
    /// <param name="workspace">The workspace (its two folders are read; its load result is not needed, so a damaged bundle is indexed too).</param>
    public static IdIndex Build(Workspace workspace)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        return Build(workspace.BundleSource, workspace.LocaleSource);
    }

    /// <summary>Reads the JSON files a bundle source and a locale source present (CL11: a folder or a layout, through the virtual paths).</summary>
    /// <param name="bundle">The bundle's source.</param>
    /// <param name="locale">The locale bundle's source, or <see langword="null"/> when there is none.</param>
    public static IdIndex Build(IBundleSource bundle, IBundleSource? locale)
    {
        ArgumentNullException.ThrowIfNull(bundle);
        var index = new IdIndex();
        index.ReadFolder(bundle, string.Empty);
        if (locale is not null)
        {
            index.ReadFolder(locale, GameContentPaths.LocaleFolderName + "/");
        }

        index.ResolveIncludes();
        return index;
    }

    /// <summary>Reads the JSON files of a bundle folder and a locale folder.</summary>
    /// <param name="bundleDirectory">The bundle's folder.</param>
    /// <param name="localeDirectory">The locale bundle's folder.</param>
    public static IdIndex Build(string bundleDirectory, string localeDirectory)
    {
        ArgumentNullException.ThrowIfNull(bundleDirectory);
        ArgumentNullException.ThrowIfNull(localeDirectory);
        return Build(new DirectorySource(bundleDirectory), Directory.Exists(localeDirectory) ? new DirectorySource(localeDirectory) : null);
    }

    /// <summary>Where an id is defined and used.</summary>
    /// <param name="id">The id, compared exactly.</param>
    public IdReferences Find(string id)
    {
        ArgumentNullException.ThrowIfNull(id);
        var definitions = _definitions.Where(d => string.Equals(d.Id, id, StringComparison.Ordinal)).ToList();
        var defined = definitions.Select(static d => (d.File, d.Path)).ToHashSet();
        var uses = new List<IdUse>();
        if (_occurrences.TryGetValue(id, out var places))
        {
            uses.AddRange(places.Where(p => !defined.Contains((p.File, p.Path))).Select(static p => new IdUse(AreaOf(p.File), p.File, p.Path)));
        }

        var dotted = "." + id + ".";
        foreach (var (key, where) in _localeKeys)
        {
            if (!defined.Contains((where.File, where.Path)) && (("." + key + ".").Contains(dotted, StringComparison.Ordinal)))
            {
                uses.Add(new IdUse(AreaOf(where.File), where.File, where.Path));
            }
        }

        var groups = uses
            .Distinct()
            .GroupBy(static u => u.Area, StringComparer.Ordinal)
            .OrderBy(static g => g.Key == "locale" ? 1 : 0).ThenBy(static g => g.Key, StringComparer.Ordinal)
            .Select(static g => new UseGroup(g.Key, g.OrderBy(static u => u.File, StringComparer.Ordinal).ToList()))
            .ToList();
        var close = definitions.Count == 0 && uses.Count == 0 ? CloseTo(id) : [];
        return new IdReferences(id, definitions, groups, close);
    }

    private IReadOnlyList<IdDefinition> CloseTo(string id)
    {
        var wanted = id.ToLowerInvariant();
        var scored = new List<(int Score, IdDefinition Definition)>();
        foreach (var definition in _definitions.GroupBy(static d => d.Id, StringComparer.Ordinal).Select(static g => g.First()))
        {
            var other = definition.Id.ToLowerInvariant();
            var distance = Distance(wanted, other);
            if (other.Contains(wanted, StringComparison.Ordinal))
            {
                scored.Add((0, definition)); // the id asked for is the start of a longer one: a likely match
            }
            else if (distance <= Math.Max(2, wanted.Length / 3))
            {
                scored.Add((distance, definition));
            }
        }

        return scored.OrderBy(static s => s.Score).ThenBy(static s => s.Definition.Id.Length).ThenBy(static s => s.Definition.Id, StringComparer.Ordinal)
            .Take(MaxCloseMatches).Select(static s => s.Definition).ToList();
    }

    private static int Distance(string a, string b)
    {
        var previous = new int[b.Length + 1];
        var current = new int[b.Length + 1];
        for (var j = 0; j <= b.Length; j++)
        {
            previous[j] = j;
        }

        for (var i = 1; i <= a.Length; i++)
        {
            current[0] = i;
            for (var j = 1; j <= b.Length; j++)
            {
                var cost = a[i - 1] == b[j - 1] ? 0 : 1;
                current[j] = Math.Min(Math.Min(current[j - 1] + 1, previous[j] + 1), previous[j - 1] + cost);
            }

            (previous, current) = (current, previous);
        }

        return previous[b.Length];
    }

    private void ReadFolder(IBundleSource source, string prefix)
    {
        var files = source.Paths
            .Where(relative => relative.EndsWith(".json", StringComparison.Ordinal) && !IsSkipped(relative))
            .Order(StringComparer.Ordinal);
        foreach (var relative in files)
        {
            JsonDocument document;
            try
            {
                document = JsonDocument.Parse(source.ReadBytes(relative), new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
            }
            catch (JsonException)
            {
                continue; // a damaged file is the check's to report; the index reads the others
            }

            using (document)
            {
                Walk(document.RootElement, prefix + relative, "$", "$", property: null);
                ReadShapes(document.RootElement, prefix + relative);
            }
        }
    }

    private static bool IsSkipped(string relative) =>
        relative is ContentPaths.Manifest or ContentPaths.Provenance
        || relative.StartsWith("speech/", StringComparison.Ordinal)
        || relative.StartsWith(ContentPaths.LexiconFolder + "wiktionary-es", StringComparison.Ordinal);

    private void Walk(JsonElement element, string file, string path, string normalized, string? property)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Object:
                foreach (var member in element.EnumerateObject())
                {
                    if (member.Name is "$schema")
                    {
                        continue;
                    }

                    if (member.Name == "include" && member.Value.ValueKind == JsonValueKind.String && file.StartsWith(ContentPaths.AnswerSetFolder, StringComparison.Ordinal))
                    {
                        _includes.Add((file, path, member.Value.GetString()!)); // an include stands for its shared list's answers (see ResolveIncludes)
                    }

                    var childPath = path + Segment(member.Name);
                    var childNormalized = normalized + "." + (Array.IndexOf(DictionaryParents, normalized) >= 0 ? "*" : member.Name);
                    if (Array.IndexOf(DictionaryParents, normalized) >= 0)
                    {
                        Note(member.Name, file, childPath, childNormalized, isKey: true);
                    }
                    else
                    {
                        AddOccurrence(member.Name, file, childPath); // a key of a map (a prompt table's states, a price list's nouns) is an id too
                    }

                    Walk(member.Value, file, childPath, childNormalized, member.Name);
                }

                break;
            case JsonValueKind.Array:
                var i = 0;
                foreach (var item in element.EnumerateArray())
                {
                    Walk(item, file, path + "[" + i.ToString(CultureInfo.InvariantCulture) + "]", normalized + "[*]", property);
                    i++;
                }

                break;
            case JsonValueKind.String:
                var text = element.GetString() ?? string.Empty;
                if (property is "about" or "generated_by" or "source")
                {
                    break;
                }

                var inLocale = file.StartsWith(GameContentPaths.LocaleFolderName + "/", StringComparison.Ordinal);
                if (inLocale)
                {
                    foreach (Match match in NpcPlaceholder().Matches(text))
                    {
                        AddOccurrence(match.Groups[1].Value, file, path);
                    }

                    break;
                }

                Note(text, file, path, normalized, isKey: false);
                break;
        }
    }

    // What CL03's defaults imply, read from the file itself: a dialogue line without its lineId is defined where it stands, as <poolId>.<n> (n from 1 in the pool,
    // the core's rule); a shared list defines its answers; a prompts file's defaults define the entries that the prompts without their own list take.
    private void ReadShapes(JsonElement root, string file)
    {
        if (root.ValueKind != JsonValueKind.Object)
        {
            return;
        }

        if (file.StartsWith(ContentPaths.DialogueFolder, StringComparison.Ordinal) && root.TryGetProperty("pools", out var pools) && pools.ValueKind == JsonValueKind.Object)
        {
            foreach (var pool in pools.EnumerateObject())
            {
                if (pool.Value.ValueKind != JsonValueKind.Object || !pool.Value.TryGetProperty("variants", out var variants) || variants.ValueKind != JsonValueKind.Array)
                {
                    continue;
                }

                var poolId = pool.Value.TryGetProperty("poolId", out var written) && written.ValueKind == JsonValueKind.String ? written.GetString()! : pool.Name;
                var index = 0;
                foreach (var line in variants.EnumerateArray())
                {
                    if (line.ValueKind == JsonValueKind.Object && !line.TryGetProperty("lineId", out _))
                    {
                        var path = "$.pools" + Segment(pool.Name) + ".variants[" + index.ToString(CultureInfo.InvariantCulture) + "]";
                        _definitions.Add(new IdDefinition("dialogue line (lineId implied)", poolId + "." + (index + 1).ToString(CultureInfo.InvariantCulture), file, path));
                    }

                    index++;
                }
            }
        }

        if (file.StartsWith(ContentPaths.SharedAnswerFolder, StringComparison.Ordinal) && root.TryGetProperty("listId", out var listId) && listId.ValueKind == JsonValueKind.String
            && root.TryGetProperty("answers", out var answers) && answers.ValueKind == JsonValueKind.Array)
        {
            var list = new List<(string AnswerId, string Path)>();
            var index = 0;
            foreach (var answer in answers.EnumerateArray())
            {
                if (answer.ValueKind == JsonValueKind.Object && answer.TryGetProperty("answerId", out var answerId) && answerId.ValueKind == JsonValueKind.String)
                {
                    var path = "$.answers[" + index.ToString(CultureInfo.InvariantCulture) + "].answerId";
                    _definitions.Add(new IdDefinition("shared answer", answerId.GetString()!, file, path));
                    list.Add((answerId.GetString()!, path));
                }

                index++;
            }

            _sharedAnswers[listId.GetString()!] = list;
        }

        if (file.StartsWith(ContentPaths.PromptFolder, StringComparison.Ordinal) && root.TryGetProperty("defaults", out var defaults) && defaults.ValueKind == JsonValueKind.Object)
        {
            foreach (var member in new[] { "allowedIntentIds", "slotGrammarIds" })
            {
                if (!defaults.TryGetProperty(member, out var entries) || entries.ValueKind != JsonValueKind.Array)
                {
                    continue;
                }

                var index = 0;
                foreach (var entry in entries.EnumerateArray())
                {
                    if (entry.ValueKind == JsonValueKind.String)
                    {
                        _definitions.Add(new IdDefinition("prompt default", entry.GetString()!, file, "$.defaults." + member + "[" + index.ToString(CultureInfo.InvariantCulture) + "]"));
                    }

                    index++;
                }
            }
        }
    }

    // An include stands for the answers of its shared list: the list defines them (ReadShapes) and the including set uses them at the include.
    private void ResolveIncludes()
    {
        foreach (var (file, path, listId) in _includes)
        {
            if (_sharedAnswers.TryGetValue(listId, out var answers))
            {
                foreach (var (answerId, _) in answers)
                {
                    AddOccurrence(answerId, file, path);
                }
            }
        }
    }

    private void Note(string id, string file, string path, string normalized, bool isKey)
    {
        foreach (var rule in Rules)
        {
            if (rule.IsKey == isKey && string.Equals(rule.Path, normalized, StringComparison.Ordinal) && rule.Applies(file))
            {
                _definitions.Add(new IdDefinition(rule.Kind, id, file, path));
                break;
            }
        }

        if (file.StartsWith(GameContentPaths.LocaleFolderName + "/", StringComparison.Ordinal) && isKey)
        {
            _localeKeys.Add((id, new Occurrence(file, path)));
            AddOccurrence(id, file, path);
        }
        else if (id.Length > 0)
        {
            AddOccurrence(id, file, path);
        }
    }

    private void AddOccurrence(string id, string file, string path)
    {
        if (!_occurrences.TryGetValue(id, out var list))
        {
            _occurrences[id] = list = [];
        }

        list.Add(new Occurrence(file, path));
    }

    private static string Segment(string name) =>
        name.All(static c => char.IsLetterOrDigit(c) || c == '_') ? "." + name : "['" + name + "']";

    private static Func<string, bool> Is(string file) => path => string.Equals(path, file, StringComparison.Ordinal);

    private static Func<string, bool> InFolder(string folder) => path => path.StartsWith(folder, StringComparison.Ordinal);

    /// <summary>The kind of file a path belongs to, as <c>refs</c> groups its uses.</summary>
    /// <param name="file">The file, bundle-relative or <c>locale/…</c>.</param>
    public static string AreaOf(string file)
    {
        var locale = GameContentPaths.LocaleFolderName + "/";
        if (file.StartsWith(locale, StringComparison.Ordinal))
        {
            return "locale";
        }

        (string Folder, string Area)[] folders =
        [
            (ContentPaths.AgentFolder, "agent"), (ContentPaths.BehaviourFolder, "behaviour"), (ContentPaths.AnswerSetFolder, "answer set"),
            (GameFiles.NpcsFolder, "npc"), (GameFiles.LessonsFolder, "lesson"), (GameFiles.ObjectivesFolder, "objective"), (GameFiles.ProceduresFolder, "procedure"),
            (ContentPaths.LexiconFolder, "lexicon"),
        ];
        foreach (var (folder, area) in folders)
        {
            if (file.StartsWith(folder, StringComparison.Ordinal))
            {
                return area;
            }
        }

        return file switch
        {
            ContentPaths.Dialogue => "dialogue",
            ContentPaths.Prompts => "prompt",
            ContentPaths.Intents => "intent",
            GameFiles.Lessons => "lesson index",
            GameFiles.Npcs => "npc index",
            GameFiles.Procedures => "procedure index",
            _ when file.StartsWith(GameFiles.HostFolder, StringComparison.Ordinal) => Path.GetFileNameWithoutExtension(file),
            _ => Path.GetDirectoryName(file)?.Replace(Path.DirectorySeparatorChar, '/') is { Length: > 0 } folder ? folder : Path.GetFileNameWithoutExtension(file),
        };
    }

    [GeneratedRegex(@"\{npc:([^}]+)\}", RegexOptions.CultureInvariant)]
    private static partial Regex NpcPlaceholder();
}
