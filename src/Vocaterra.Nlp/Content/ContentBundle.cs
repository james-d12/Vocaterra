using Vocaterra.Nlp.Core.Determinism;
using Vocaterra.Nlp.Core.Prompts;
using Vocaterra.Nlp.Decision.ConversationAgents;
using Vocaterra.Nlp.Decision.Feedback;
using Vocaterra.Nlp.Evaluation;
using Vocaterra.Nlp.Language.Analysis;
using Vocaterra.Nlp.Language.Intent;
using Vocaterra.Nlp.Language.Matching;
using Vocaterra.Nlp.Language.Morphology;
using Vocaterra.Nlp.Language.Packs;
using Vocaterra.Nlp.Response.Effects;
using Vocaterra.Nlp.Response.Templates;
using NlpLexicon = Vocaterra.Nlp.Language.Lexicon.Lexicon;

namespace Vocaterra.Nlp.Content;

/// <summary>A loaded, hash-verified and cross-checked content bundle exposing every catalog as a typed object; produced by <see cref="ContentLoader"/>.</summary>
public sealed class ContentBundle
{
    internal ContentBundle(
        ContentManifest manifest,
        ILanguagePack language,
        ContentProvenance provenance,
        NlpLexicon lexicon,
        IReadOnlyDictionary<string, LexiconSourceInfo> lexiconSources,
        IReadOnlyDictionary<string, AnswerSet> answerSets,
        IntentCatalog intents,
        IReadOnlyDictionary<string, PromptSpec> prompts,
        IReadOnlyDictionary<string, AgentStateMachine> agents,
        DialogueCatalog dialogue,
        FeedbackPolicy feedbackPolicy,
        EvaluationConfig evaluationConfig,
        EffectTable effects,
        IReadOnlyDictionary<string, IReadOnlySet<string>> cefr,
        IReadOnlyDictionary<string, ReadOnlyMemory<byte>> hostFiles,
        IReadOnlyDictionary<string, StreamedHostFile> streamedHostFiles)
    {
        Manifest = manifest;
        Language = language;
        Provenance = provenance;
        Lexicon = lexicon;
        LexiconSources = lexiconSources;
        LanguageMorphology = language.CreateMorphology(lexicon);
        AnalysisRules = language.CreateAnalysisRules(lexicon, LanguageMorphology);
        TemplateEngine = new TemplateEngine(lexicon, LanguageMorphology, language);
        AnswerSets = answerSets;
        Intents = intents;
        Prompts = prompts;
        Agents = agents;
        Dialogue = dialogue;
        FeedbackPolicy = feedbackPolicy;
        EvaluationConfig = evaluationConfig;
        Effects = effects;
        Cefr = cefr;
        _hostFiles = hostFiles;
        _streamedHostFiles = streamedHostFiles;
        HostFilePaths = [.. hostFiles.Keys.Concat(streamedHostFiles.Keys).Order(StringComparer.Ordinal)];
    }

    // The verified bytes of every host-owned file, kept from the load: the load read each file once and checked it against the manifest, and nothing is read from disk again.
    private readonly IReadOnlyDictionary<string, ReadOnlyMemory<byte>> _hostFiles;

    // The host-owned binary files (pre-rendered speech): hashed as a stream by the load, not kept in memory; a read takes them from the source and checks the digest of the load.
    private readonly IReadOnlyDictionary<string, StreamedHostFile> _streamedHostFiles;

    /// <summary>The manifest the bundle was verified against.</summary>
    public ContentManifest Manifest { get; }

    /// <summary>The language pack the manifest's <c>language</c> resolved to (Spanish when the manifest has none).</summary>
    public ILanguagePack Language { get; }

    /// <summary>The primary language subtag of <see cref="Language"/>, for example <c>es</c> (a manifest language of <c>es-MX</c> gives <c>es</c>).</summary>
    public string LanguageId => Language.LanguageId;

    /// <summary>Who generated and approved each file.</summary>
    public ContentProvenance Provenance { get; }

    /// <summary>The bundle hash from the manifest; goes into every <c>VersionStamp.ContentHash</c>.</summary>
    public string ContentHash => Manifest.BundleHash;

    /// <summary>All <c>lexicon/*.json</c> files merged into one lexicon (see <see cref="ContentLoader"/> for the merge policy).</summary>
    public NlpLexicon Lexicon { get; }

    /// <summary>The sidecars (<c>lexicon/*.source.json</c>) of generated lexicon files by bundle-relative path, in ordinal path order.</summary>
    public IReadOnlyDictionary<string, LexiconSourceInfo> LexiconSources { get; }

    /// <summary>The morphology of <see cref="Language"/> over <see cref="Lexicon"/> (M34, additive). The engine uses this one; it is the type every pack gives.</summary>
    public IMorphology LanguageMorphology { get; }

    /// <summary>The analysis rules of <see cref="Language"/> over <see cref="Lexicon"/> and <see cref="LanguageMorphology"/> (M34, additive).</summary>
    public IAnalysisRules AnalysisRules { get; }

    /// <summary>A template engine over <see cref="Lexicon"/> and <see cref="LanguageMorphology"/>; use it for the response planner so templates inflect with bundle words.</summary>
    public TemplateEngine TemplateEngine { get; }

    /// <summary>The answer sets by id, enumerating in ordinal id order.</summary>
    public IReadOnlyDictionary<string, AnswerSet> AnswerSets { get; }

    /// <summary>The intent catalog.</summary>
    public IntentCatalog Intents { get; }

    /// <summary>The prompts by id, enumerating in ordinal id order.</summary>
    public IReadOnlyDictionary<string, PromptSpec> Prompts { get; }

    /// <summary>The agent state machines by agent id, enumerating in ordinal id order.</summary>
    public IReadOnlyDictionary<string, AgentStateMachine> Agents { get; }

    /// <summary>The dialogue catalog (dialogue intent to variant pool).</summary>
    public DialogueCatalog Dialogue { get; }

    /// <summary>The feedback rule table.</summary>
    public FeedbackPolicy FeedbackPolicy { get; }

    /// <summary>The evaluation weights and thresholds per difficulty.</summary>
    public EvaluationConfig EvaluationConfig { get; }

    /// <summary>The effect table.</summary>
    public EffectTable Effects { get; }

    /// <summary>The CEFR lemma lists by lower-case level (<c>a1</c>, <c>a2</c>); each set enumerates in ordinal order and lists only that level's own lemmas.</summary>
    public IReadOnlyDictionary<string, IReadOnlySet<string>> Cefr { get; }

    /// <summary>
    /// The bundle-relative paths of the host-owned files: every manifest-listed file the loader does not parse or validate (for example
    /// <c>game/nouns.json</c>), in ordinal order. Empty when the bundle was loaded with <see cref="ContentLoadOptions.VerifyHashes"/> off.
    /// </summary>
    public IReadOnlyList<string> HostFilePaths { get; }

    /// <summary>
    /// Returns the bytes of a host-owned file. The path must be relative with '/' separators and no empty, '.' or '..' segment, and it must name a host-owned file
    /// of this bundle; any other path (unlisted, loader-owned such as <c>lexicon/game.json</c>, absolute, or with <c>..</c>) returns false.
    /// </summary>
    /// <remarks>
    /// The bytes are the ones the load hashed against the manifest: a text file is kept in memory from the load, so the read does not touch the disk and cannot
    /// return bytes that changed after the load. Any other file (the pre-rendered speech) was hashed as a stream and is not held; its read takes the file from the source
    /// and returns it only while it still has the length and SHA-256 of the load, so a changed or removed file returns false. A bundle loaded with hash
    /// verification off returns false for every path.
    /// </remarks>
    /// <param name="path">The bundle-relative path, for example <c>game/nouns.json</c>.</param>
    /// <param name="bytes">The file's verified bytes when the method returns true; otherwise empty.</param>
    /// <returns>True when the path names a host-owned file of this bundle.</returns>
    public bool TryReadHostFile(string path, out ReadOnlyMemory<byte> bytes)
    {
        if (ContentPaths.IsWellFormedHostPath(path) && _hostFiles.TryGetValue(path, out var found))
        {
            bytes = found;
            return true;
        }

        if (ContentPaths.IsWellFormedHostPath(path) && _streamedHostFiles.TryGetValue(path, out var streamed))
        {
            return streamed.TryRead(out bytes);
        }

        bytes = default;
        return false;
    }
}

/// <summary>A host-owned binary file that the load hashed as a stream: the source it comes from and its path there, and the SHA-256 and length the load found.</summary>
internal sealed record StreamedHostFile(IBundleSource Source, string VirtualPath, string Sha256, long Bytes)
{
    /// <summary>Reads the file and returns it only when it still has the digest of the load (a file changed, removed or unreadable since returns false).</summary>
    public bool TryRead(out ReadOnlyMemory<byte> bytes)
    {
        bytes = default;
        try
        {
            var data = Source.ReadBytes(VirtualPath);
            if (data.LongLength != Bytes || !string.Equals(DeterministicHash.Sha256Hex(data), Sha256, StringComparison.Ordinal))
            {
                return false;
            }

            bytes = data;
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
