using System.Collections.Immutable;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Vocaterra.Nlp.Core.Determinism;
using Vocaterra.Nlp.Core.Prompts;
using Vocaterra.Nlp.Decision.ConversationAgents;
using Vocaterra.Nlp.Decision.Feedback;
using Vocaterra.Nlp.Evaluation;
using Vocaterra.Nlp.Language.Intent;
using Vocaterra.Nlp.Language.Lexicon;
using Vocaterra.Nlp.Language.Matching;
using Vocaterra.Nlp.Language.Packs;
using Vocaterra.Nlp.Response.Effects;
using Vocaterra.Nlp.Response.Templates;
using NlpLexicon = Vocaterra.Nlp.Language.Lexicon.Lexicon;

namespace Vocaterra.Nlp.Content;

/// <summary>
/// Loads a content bundle directory: verifies the manifest (schema version, every file hash, the file list and the bundle hash),
/// parses every catalog with the formats owned by the module projects, and cross-checks the references between them.
/// </summary>
/// <remarks>
/// Problems are collected, not thrown one at a time: a <see cref="ContentValidationException"/> lists everything wrong with the bundle.
/// Cross-reference checks: every prompt's answer set, allowed intents, agent and slot grammar ids exist; every agent condition intent and dialogue
/// intent exists, and each variant pool has exactly the size of the dialogue pool it draws from (an agent may leave its variantPools out, see <see cref="AgentShorthand"/>); every effect intent exists; the dialogue catalog
/// has a <c>not_understood</c> pool; every dialogue template renders against a sample slot map (see <c>SampleSlots</c>) using the
/// bundle's own lexicon; provenance covers every file, a language-model draft is approved by a person, and a model output (host-owned only) names its model.
/// </remarks>
public static partial class ContentLoader
{
    /// <summary>Loads and validates the bundle in the directory (a <see cref="DirectorySource"/>); throws <see cref="ContentValidationException"/> listing every problem.</summary>
    public static ContentBundle Load(string bundleDir, ContentLoadOptions? options = null)
    {
        ArgumentException.ThrowIfNullOrEmpty(bundleDir);
        if (!Directory.Exists(bundleDir))
        {
            throw new ContentValidationException([$"Bundle directory '{bundleDir}' does not exist."]);
        }

        return Load(new DirectorySource(bundleDir), options);
    }

    /// <summary>
    /// Loads and validates the bundle a source presents: every file is read through the source, so the bundle may lie in layers (a <see cref="LayoutSource"/>);
    /// the manifest, the hashes and the catalogs speak the virtual paths, and a problem names the physical file behind each (ADR 0013).
    /// Throws <see cref="ContentValidationException"/> listing every problem.
    /// </summary>
    public static ContentBundle Load(IBundleSource source, ContentLoadOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(source);
        options ??= ContentLoadOptions.Default;
        var problems = new List<string>();
        var manifest = ReadManifest(source, problems);
        if (manifest is null)
        {
            throw Refused(source, problems);
        }

        var language = ResolveLanguage(manifest, options, problems);
        if (language is null)
        {
            throw Refused(source, problems);
        }

        var files = new BundleFiles(source);
        if (options.VerifyHashes)
        {
            VerifyHashes(manifest, files, problems);
        }

        var parts = Parse(files, options, language, problems);
        parts.Language = language;
        ContentValidator.Validate(parts, files, problems);
        if (problems.Count > 0)
        {
            throw Refused(source, problems);
        }

        return new ContentBundle(
            manifest,
            language,
            parts.Provenance!,
            parts.Lexicon!,
            parts.LexiconSources,
            parts.AnswerSets,
            parts.Intents!,
            parts.Prompts,
            parts.Agents,
            parts.Dialogue!,
            parts.FeedbackPolicy!,
            parts.EvaluationConfig!,
            parts.Effects!,
            parts.Cefr,
            HostFiles(files, options),
            StreamedHostFiles(files, options));
    }

    // The host-owned files: every file the loader does not parse, with the bytes the hash check read. Only a verified load exposes them.
    private static Dictionary<string, ReadOnlyMemory<byte>> HostFiles(BundleFiles files, ContentLoadOptions options)
    {
        var hostFiles = new Dictionary<string, ReadOnlyMemory<byte>>(StringComparer.Ordinal);
        if (!options.VerifyHashes)
        {
            return hostFiles;
        }

        foreach (var path in files.Paths)
        {
            if (!ContentPaths.IsLoaderOwned(path) && !files.IsStreamed(path))
            {
                hostFiles.Add(path, files.Bytes(path));
            }
        }

        return hostFiles;
    }

    // The host-owned binary files (the pre-rendered speech) were hashed as a stream and are not held in memory; the bundle reads one from its source on request and checks it
    // against the digest of the load.
    private static Dictionary<string, StreamedHostFile> StreamedHostFiles(BundleFiles files, ContentLoadOptions options)
    {
        var streamed = new Dictionary<string, StreamedHostFile>(StringComparer.Ordinal);
        if (!options.VerifyHashes)
        {
            return streamed;
        }

        foreach (var path in files.Paths)
        {
            if (files.IsStreamed(path) && !ContentPaths.IsLoaderOwned(path))
            {
                var digest = files.Digest(path);
                streamed.Add(path, new StreamedHostFile(files.Source, path, digest.Sha256, digest.Bytes));
            }
        }

        return streamed;
    }

    // An absent language is Spanish; a present one must be a well-formed BCP-47 tag whose primary subtag has a pack in the registry.
    private static ILanguagePack? ResolveLanguage(ContentManifest manifest, ContentLoadOptions options, List<string> problems)
    {
        var tag = manifest.Language ?? ContentManifest.DefaultLanguage;
        if (!LanguagePacks.TryGetPrimarySubtag(tag, out _))
        {
            problems.Add($"{ContentPaths.Manifest}: language '{tag}' is not a well-formed BCP-47 language tag (for example 'es' or 'de-DE').");
            return null;
        }

        if (!options.LanguagePacks.TryResolve(tag, out var pack))
        {
            problems.Add($"{ContentPaths.Manifest}: no language pack is registered for language '{tag}' (registered: {string.Join(", ", options.LanguagePacks.Languages)}).");
            return null;
        }

        return pack;
    }

    private static ContentManifest? ReadManifest(IBundleSource source, List<string> problems)
    {
        var bytes = source.ReadManifest();
        if (bytes is null)
        {
            problems.Add($"{ContentPaths.Manifest}: file is missing.");
            return null;
        }

        ContentManifest manifest;
        try
        {
            manifest = ContentManifest.FromJson(ContentFiles.DecodeText(bytes) ?? Encoding.UTF8.GetString(bytes));
        }
        catch (JsonException ex)
        {
            problems.Add($"{ContentPaths.Manifest}: {FirstLine(ex.Message)}");
            return null;
        }

        if (manifest.SchemaVersion != ContentManifest.CurrentSchemaVersion)
        {
            problems.Add($"{ContentPaths.Manifest}: unsupported schemaVersion {manifest.SchemaVersion}; expected {ContentManifest.CurrentSchemaVersion}.");
            return null;
        }

        return manifest;
    }

    // The exception for the problems found: each virtual path in them is followed by the physical file behind it when that differs (a layout source), so a
    // problem names the file to edit. A directory source's problems are returned as they are.
    private static ContentValidationException Refused(IBundleSource source, List<string> problems)
    {
        var moved = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var path in source.Paths.Append(ContentPaths.Manifest))
        {
            var physical = source.PhysicalName(path);
            if (!string.Equals(physical, path, StringComparison.Ordinal))
            {
                moved.Add(path, physical);
            }
        }

        if (moved.Count == 0 || problems.Count == 0)
        {
            return new ContentValidationException(problems);
        }

        var pattern = string.Join('|', moved.Keys.OrderByDescending(static key => key.Length).ThenBy(static key => key, StringComparer.Ordinal).Select(Regex.Escape));
        var regex = new Regex(
            "(?<![\\w/.-])(?:" + pattern + ")(?![\\w/-])",
            RegexOptions.CultureInvariant);
        return new ContentValidationException(problems.Select(problem => regex.Replace(problem, match => $"{moved[match.Value]} (as {match.Value})")));
    }

    private static void VerifyHashes(ContentManifest manifest, BundleFiles files, List<string> problems)
    {
        var listed = new HashSet<string>(StringComparer.Ordinal);
        string? previous = null;
        foreach (var entry in manifest.Files)
        {
            if (previous is not null && string.CompareOrdinal(previous, entry.Path) > 0)
            {
                problems.Add($"{ContentPaths.Manifest}: files are not sorted by path ('{entry.Path}' follows '{previous}').");
            }

            previous = entry.Path;
            if (!listed.Add(entry.Path))
            {
                problems.Add($"{ContentPaths.Manifest}: '{entry.Path}' is listed twice.");
                continue;
            }

            if (!files.Contains(entry.Path))
            {
                problems.Add($"{entry.Path}: file is missing (listed in {ContentPaths.Manifest}).");
                continue;
            }

            var actual = files.Digest(entry.Path);
            if (!string.Equals(actual.Sha256, entry.Sha256, StringComparison.Ordinal))
            {
                problems.Add($"{entry.Path}: hash mismatch (manifest {entry.Sha256}, actual {actual.Sha256}).");
            }
            else if (actual.Bytes != entry.Bytes)
            {
                problems.Add($"{entry.Path}: size mismatch (manifest {entry.Bytes} bytes, actual {actual.Bytes}).");
            }
        }

        foreach (var path in files.Paths)
        {
            if (!listed.Contains(path))
            {
                problems.Add($"{path}: file is not listed in {ContentPaths.Manifest}.");
            }
        }

        var computed = ContentManifest.ComputeBundleHash(manifest.Files, manifest.Language);
        if (!string.Equals(computed, manifest.BundleHash, StringComparison.Ordinal))
        {
            problems.Add($"{ContentPaths.Manifest}: bundleHash mismatch (manifest {manifest.BundleHash}, computed {computed}).");
        }
    }

    private static LoadedParts Parse(BundleFiles files, ContentLoadOptions options, ILanguagePack language, List<string> problems)
    {
        var parts = new LoadedParts
        {
            Provenance = ParseRequired(files, ContentPaths.Provenance, ContentProvenance.FromJson, problems),
            Intents = ParseIntentFiles(files, language, problems),
            Dialogue = ParseDialogueFiles(files, problems),
            FeedbackPolicy = ParseRequired(files, ContentPaths.FeedbackPolicy, FeedbackPolicy.FromJson, problems),
            EvaluationConfig = ParseRequired(files, ContentPaths.EvaluationConfig, ParseEvaluationConfig, problems),
            Effects = ParseOptional(files, ContentPaths.Effects, EffectTable.FromJson, problems) ?? new EffectTable([]),
        };

        parts.Lexicon = ParseLexicon(files, parts, options, language, problems);
        parts.Prompts = ParsePromptFiles(files, problems);
        parts.AnswerSets = ParseAnswerSets(files, problems);
        var modules = ParseFolder(files, ContentPaths.BehaviourFolder, ".json", BehaviourModule.FromJson, static module => module.ModuleId, "moduleId", problems);
        problems.AddRange(AgentShorthand.CheckModules(modules));
        parts.Agents = ParseFolder(
            files,
            ContentPaths.AgentFolder,
            ".json",
            (path, text) => new AgentStateMachine(AgentShorthand.Expand(text, modules, parts.Dialogue, path)),
            static machine => machine.AgentId,
            "agentId",
            problems);
        parts.Cefr = ParseCefr(files, problems);
        return parts;
    }

    /// <summary>
    /// Builds the bundle lexicon from every <c>lexicon/*.json</c> file except the sidecars (<c>*.source.json</c>, which describe a generated file and hold
    /// no entries). The merge policy: the files are unioned; entries with the same form, lemma, part of speech and features are one reading and are
    /// stored once, so a word the hand-authored seed and an import both list is not duplicated; entries that differ in any of those four members are
    /// different readings of the form, they coexist, and the analyzer reads a token as all of them. File order does not matter: the merged entries are
    /// sorted ordinally. A file that fails to parse is reported with its path and left out.
    /// </summary>
    private static NlpLexicon? ParseLexicon(BundleFiles files, LoadedParts parts, ContentLoadOptions options, ILanguagePack language, List<string> problems)
    {
        var paths = files.InFolder(ContentPaths.LexiconFolder, ".json").Where(static path => !LexiconSourceInfo.IsSidecarPath(path)).ToList();
        string? key = null;
        LoadedLexicons? loaded = null;
        Dictionary<string, string>? hashes = null;
        if (options.LexiconCache is { } cache && paths.Count > 0)
        {
            hashes = paths.ToDictionary(static path => path, path => DeterministicHash.Sha256Hex(files.Bytes(path)), StringComparer.Ordinal);

            // The same bytes read under another language's profile and folding are another lexicon, so the language is part of both keys.
            key = DeterministicHash.Combine([language.LanguageId, .. paths.SelectMany(path => new[] { path, hashes[path] })]);
            loaded = cache.Find(key);
        }

        if (loaded is null)
        {
            var before = problems.Count;
            loaded = ReadLexicons(files, paths, options.LexiconCache, hashes, language, problems);
            if (loaded?.Lexicon is not null && key is not null && problems.Count == before)
            {
                options.LexiconCache!.Add(key, loaded);
            }
        }

        parts.LexiconGeneratedBy = (loaded?.Files ?? new Dictionary<string, LexiconFileSummary>())
            .ToImmutableSortedDictionary(static pair => pair.Key, static pair => pair.Value.GeneratedBy, StringComparer.Ordinal);
        ParseLexiconSidecars(files, loaded?.Files ?? new Dictionary<string, LexiconFileSummary>(), parts, problems);
        if (loaded is null)
        {
            if (!problems.Exists(static problem => problem.StartsWith(ContentPaths.LexiconFolder, StringComparison.Ordinal)))
            {
                problems.Add($"{ContentPaths.LexiconFolder}: no lexicon file (*.json) found.");
            }

            return null;
        }

        return loaded.Lexicon;
    }

    private static LoadedLexicons? ReadLexicons(BundleFiles files, List<string> paths, LexiconCache? cache, Dictionary<string, string>? hashes, ILanguagePack language, List<string> problems)
    {
        var before = problems.Count;
        var entries = new List<LexiconEntry>();
        var summaries = new SortedDictionary<string, LexiconFileSummary>(StringComparer.Ordinal);
        foreach (var path in paths)
        {
            var sha = hashes?[path] is { } fileHash ? language.LanguageId + ":" + fileHash : null;
            var file = sha is null ? null : cache!.FindFile(sha);
            if (file is null)
            {
                file = ParseBytes(files, path, bytes => NlpLexicon.ReadFile(bytes, language.LexiconProfile), problems);
                if (file is null)
                {
                    continue;
                }

                if (sha is not null)
                {
                    cache!.AddFile(sha, file);
                }
            }

            summaries.Add(path, new LexiconFileSummary(file.GeneratedBy, file.Entries.Count, DistinctLemmas(file)));
            entries.AddRange(file.Entries);
        }

        // A damaged file is already reported with its path; merging and indexing the rest would only cost time and invite follow-on problems about a lexicon that is incomplete.
        return summaries.Count == 0 ? null : new LoadedLexicons(problems.Count > before ? null : NlpLexicon.FromEntries(entries, language.Folding, language.LexiconProfile), summaries);
    }

    // A sidecar belongs to exactly one generated lexicon file in the same folder, and its entry and lemma counts must match that file.
    private static void ParseLexiconSidecars(BundleFiles files, IReadOnlyDictionary<string, LexiconFileSummary> parsed, LoadedParts parts, List<string> problems)
    {
        var sidecars = ImmutableSortedDictionary.CreateBuilder<string, LexiconSourceInfo>(StringComparer.Ordinal);
        foreach (var path in files.InFolder(ContentPaths.LexiconFolder, ".json").Where(LexiconSourceInfo.IsSidecarPath))
        {
            var info = ParseText(files, path, LexiconSourceInfo.FromJson, problems);
            if (info is null)
            {
                continue;
            }

            sidecars.Add(path, info);
            var folder = path[..(path.LastIndexOf('/') + 1)];
            long? actualEntries = null;
            long? actualLemmas = null;
            if (info.GeneratedFile is { Length: > 0 } name)
            {
                if (name.Contains('/', StringComparison.Ordinal) || name.Contains('\\', StringComparison.Ordinal)
                    || !parsed.TryGetValue(folder + name, out var lexicon))
                {
                    problems.Add($"{path}: generatedFile '{name}' is not a lexicon file next to the sidecar.");
                }
                else
                {
                    actualEntries = lexicon.Entries;
                    actualLemmas = lexicon.Lemmas;
                    if (!string.Equals(Path.GetFileName(path), LexiconSourceInfo.SidecarNameFor(name), StringComparison.Ordinal))
                    {
                        problems.Add($"{path}: a sidecar must be named '{LexiconSourceInfo.SidecarNameFor(name)}' after the file it describes.");
                    }
                }
            }

            foreach (var problem in info.Problems(actualEntries, actualLemmas))
            {
                problems.Add($"{path}: {problem}");
            }
        }

        parts.LexiconSources = sidecars.ToImmutable();
    }

    private static int DistinctLemmas(LexiconFile file)
    {
        var lemmas = new HashSet<string>(StringComparer.Ordinal);
        foreach (var entry in file.Entries)
        {
            lemmas.Add(entry.Lemma.Normalize(NormalizationForm.FormC).ToLowerInvariant());
        }

        return lemmas.Count;
    }

    private static EvaluationConfig ParseEvaluationConfig(string json)
    {
        var config = CanonicalJson.Deserialize<EvaluationConfig>(json);
        if ((object?)config.Beginner is null || (object?)config.Intermediate is null || (object?)config.Advanced is null)
        {
            throw new JsonException("The evaluation config needs beginner, intermediate and advanced.");
        }

        return config;
    }

    private static ImmutableSortedDictionary<string, IReadOnlySet<string>> ParseCefr(BundleFiles files, List<string> problems)
    {
        var builder = ImmutableSortedDictionary.CreateBuilder<string, IReadOnlySet<string>>(StringComparer.Ordinal);
        foreach (var path in files.InFolder(ContentPaths.CefrFolder, ".txt"))
        {
            var level = Path.GetFileNameWithoutExtension(path).ToLowerInvariant();
            var lemmas = ParseText(files, path, ParseLemmaList, problems);
            if (lemmas is null)
            {
                continue;
            }

            if (lemmas.Count == 0)
            {
                problems.Add($"{path}: the lemma list is empty.");
            }

            if (!builder.TryAdd(level, lemmas))
            {
                problems.Add($"{path}: duplicate CEFR level '{level}'.");
            }
        }

        return builder.ToImmutable();
    }

    private static ImmutableSortedSet<string> ParseLemmaList(string text)
    {
        var set = ImmutableSortedSet.CreateBuilder<string>(StringComparer.Ordinal);
        foreach (var raw in text.Split('\n'))
        {
            var line = raw.Trim();
            if (line.Length > 0 && line[0] != '#')
            {
                set.Add(line.Normalize(NormalizationForm.FormC).ToLowerInvariant());
            }
        }

        return set.ToImmutable();
    }

    private static ImmutableSortedDictionary<string, T> ParseFolder<T>(
        BundleFiles files,
        string folder,
        string extension,
        Func<string, T> parse,
        Func<T, string> idOf,
        string idName,
        List<string> problems)
        where T : class
    {
        return ParseFolder(files, folder, extension, (_, text) => parse(text), idOf, idName, problems);
    }

    // The parser also gets the file's path, for a problem that names more than the file (an agent's include of a module that does not exist).
    private static ImmutableSortedDictionary<string, T> ParseFolder<T>(
        BundleFiles files,
        string folder,
        string extension,
        Func<string, string, T> parse,
        Func<T, string> idOf,
        string idName,
        List<string> problems)
        where T : class
    {
        var builder = ImmutableSortedDictionary.CreateBuilder<string, T>(StringComparer.Ordinal);
        var owners = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var path in files.InFolder(folder, extension))
        {
            var item = ParseText(files, path, text => parse(path, text), problems);
            if (item is null)
            {
                continue;
            }

            var id = idOf(item);
            var stem = Path.GetFileNameWithoutExtension(path);
            if (!string.Equals(id, stem, StringComparison.Ordinal))
            {
                problems.Add($"{path}: {idName} '{id}' must equal the file name '{stem}'.");
            }
            else if (!owners.TryAdd(id, path))
            {
                problems.Add($"{path}: {idName} '{id}' is already defined in {owners[id]}.");
            }
            else
            {
                builder.Add(id, item);
            }
        }

        return builder.ToImmutable();
    }

    private static T? ParseRequired<T>(BundleFiles files, string path, Func<string, T> parse, List<string> problems)
        where T : class
    {
        if (!files.Contains(path))
        {
            problems.Add($"{path}: required file is missing.");
            return null;
        }

        return ParseText(files, path, parse, problems);
    }

    // An optional file (M122: effects/effects.json): absent is not a problem; a present file is parsed and validated like a required one.
    private static T? ParseOptional<T>(BundleFiles files, string path, Func<string, T> parse, List<string> problems)
        where T : class
    {
        return files.Contains(path) ? ParseText(files, path, parse, problems) : null;
    }

    private static T? ParseText<T>(BundleFiles files, string path, Func<string, T> parse, List<string> problems)
        where T : class
    {
        var text = files.Text(path);
        if (text is null)
        {
            problems.Add($"{path}: the file is not valid UTF-8 text.");
            return null;
        }

        try
        {
            return parse(text);
        }
        catch (ContentValidationException ex)
        {
            // Already worded as problems that name the file (and the state).
            problems.AddRange(ex.Problems);
            return null;
        }
        catch (Exception ex) when (IsContentError(ex))
        {
            problems.Add($"{path}: {FirstLine(ex.Message)}");
            return null;
        }
    }

    private delegate T BytesParser<out T>(ReadOnlySpan<byte> utf8);

    // Like ParseText for a parser that reads UTF-8 bytes directly, which saves decoding and encoding a multi-megabyte file; invalid UTF-8 is the parser's JsonException.
    private static T? ParseBytes<T>(BundleFiles files, string path, BytesParser<T> parse, List<string> problems)
        where T : class
    {
        try
        {
            return parse(files.Bytes(path));
        }
        catch (Exception ex) when (IsContentError(ex))
        {
            problems.Add($"{path}: {FirstLine(ex.Message)}");
            return null;
        }
    }

    internal static bool IsContentError(Exception ex)
    {
        return ex is JsonException or FormatException or ArgumentException or InvalidDataException
            or InvalidOperationException or KeyNotFoundException or NotSupportedException or TemplateException;
    }

    internal static string FirstLine(string message)
    {
        var end = message.IndexOf('\n', StringComparison.Ordinal);
        return (end < 0 ? message : message[..end]).TrimEnd('\r');
    }
}

/// <summary>Everything parsed from the bundle; members are null or empty when their file failed to parse.</summary>
internal sealed class LoadedParts
{
    public ContentProvenance? Provenance { get; set; }

    /// <summary>The language pack the manifest resolved to; set before validation.</summary>
    public ILanguagePack? Language { get; set; }

    public NlpLexicon? Lexicon { get; set; }

    /// <summary>The <c>generated_by</c> marker of each lexicon file by bundle-relative path (null when the file has none); sidecars are not listed.</summary>
    public IReadOnlyDictionary<string, string?> LexiconGeneratedBy { get; set; } = EmptyMap<string?>();

    /// <summary>The parsed sidecars by bundle-relative path.</summary>
    public IReadOnlyDictionary<string, LexiconSourceInfo> LexiconSources { get; set; } = EmptyMap<LexiconSourceInfo>();

    public IntentCatalog? Intents { get; set; }

    public DialogueCatalog? Dialogue { get; set; }

    public FeedbackPolicy? FeedbackPolicy { get; set; }

    public EvaluationConfig? EvaluationConfig { get; set; }

    public EffectTable? Effects { get; set; }

    public IReadOnlyDictionary<string, PromptSpec> Prompts { get; set; } = EmptyMap<PromptSpec>();

    public IReadOnlyDictionary<string, AnswerSet> AnswerSets { get; set; } = EmptyMap<AnswerSet>();

    public IReadOnlyDictionary<string, AgentStateMachine> Agents { get; set; } = EmptyMap<AgentStateMachine>();

    public IReadOnlyDictionary<string, IReadOnlySet<string>> Cefr { get; set; } = EmptyMap<IReadOnlySet<string>>();

    /// <summary>An empty map with the ordinal key comparer (the default comparer of an immutable sorted dictionary is culture-aware).</summary>
    public static ImmutableSortedDictionary<string, T> EmptyMap<T>()
    {
        return ImmutableSortedDictionary.Create<string, T>(StringComparer.Ordinal);
    }
}

/// <summary>
/// The files of a bundle source, addressed by virtual path. Text files (every file the loader parses, and the host's JSON) are read into memory; any other file
/// (the pre-rendered speech, 190 MB and growing) is hashed as a stream and never held, so a load costs the text and one buffer, not the size of the bundle.
/// </summary>
internal sealed class BundleFiles
{
    private readonly Dictionary<string, byte[]> _bytes = new(StringComparer.Ordinal);
    private readonly Dictionary<string, ManifestFile?> _streamed = new(StringComparer.Ordinal);
    private readonly IBundleSource _source;

    public BundleFiles(IBundleSource source)
    {
        var paths = source.Paths;
        _source = source;
        foreach (var path in paths)
        {
            if (ContentFiles.IsText(path))
            {
                _bytes.Add(path, source.ReadBytes(path));
            }
            else
            {
                // Digested on first use; the placeholder marks the file as streamed.
                _streamed.Add(path, null);
            }
        }

        Paths = paths;
    }

    /// <summary>Every relative path, in ordinal order.</summary>
    public IReadOnlyList<string> Paths { get; }

    public bool Contains(string path)
    {
        return _bytes.ContainsKey(path) || _streamed.ContainsKey(path);
    }

    /// <summary>True for a file that is hashed as a stream and not held in memory.</summary>
    public bool IsStreamed(string path)
    {
        return _streamed.ContainsKey(path);
    }

    /// <summary>The source the files come from; a streamed file's bytes are read from it again when asked for.</summary>
    public IBundleSource Source => _source;

    /// <summary>The manifest entry the file's bytes give; a streamed file is read once, in blocks, and its digest is kept.</summary>
    public ManifestFile Digest(string path)
    {
        if (_bytes.TryGetValue(path, out var data))
        {
            return ContentFiles.Digest(path, data);
        }

        if (_streamed[path] is { } known)
        {
            return known;
        }

        var digest = ContentFiles.DigestSource(_source, path);
        _streamed[path] = digest;
        return digest;
    }

    public byte[] Bytes(string path)
    {
        // A streamed file is not a file the loader parses; reading one whole is the rare, explicit case.
        return _bytes.TryGetValue(path, out var data) ? data : _source.ReadBytes(path);
    }

    /// <summary>Returns the decoded text, or null when the file is not valid UTF-8.</summary>
    public string? Text(string path)
    {
        return ContentFiles.DecodeText(Bytes(path));
    }

    /// <summary>Returns the paths below the folder (any depth) with the extension, in ordinal order.</summary>
    public IEnumerable<string> InFolder(string folder, string extension)
    {
        return Paths.Where(path => path.StartsWith(folder, StringComparison.Ordinal)
            && path.EndsWith(extension, StringComparison.OrdinalIgnoreCase));
    }
}
