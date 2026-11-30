using System.Runtime.ExceptionServices;
using Vocaterra.Nlp.Asr;
using Vocaterra.Nlp.Core.Audio;
using Vocaterra.Nlp.Core.Determinism;
using Vocaterra.Nlp.Core.Prompts;
using Vocaterra.Nlp.Core.Replay;
using Vocaterra.Nlp.Core.Stages;
using Vocaterra.Nlp.Core.Verdicts;
using Vocaterra.Nlp.Evaluation;
using Vocaterra.Nlp.Language.Analysis;
using Vocaterra.Nlp.Language.Intent;
using Vocaterra.Nlp.Language.Matching;
using Vocaterra.Nlp.Language.Normalization;
using Vocaterra.Nlp.Language.SlotGrammar;
using Vocaterra.Nlp.Pronunciation;
using Vocaterra.Nlp.Response.Effects;
using Vocaterra.Nlp.Response.Speech;
using Vocaterra.Nlp.Response.Templates;
using MatchType = Vocaterra.Nlp.Core.Stages.MatchType;

namespace Vocaterra.Nlp.Pipeline;

/// <summary>
/// Runs one recorded utterance through every stage in a fixed order: recognition, normalization, answer matching, linguistic analysis,
/// intent resolution, pronunciation scoring, verdict assembly, the decision layer and response realization.
/// </summary>
/// <remarks>
/// Two utterances with the same clip, prompt, context and services give <c>CanonicalJson</c>-identical results. The word and phoneme recognizers may
/// run on separate tasks, but their results are consumed in a fixed order and the stages share no mutable state. Indefinite articles are kept
/// during normalization (<c>una espada</c> stays <c>una espada</c>) because agreement checks and <c>[ART]</c> grammar tokens need them.
/// The pipeline keeps no mutable state of its own between utterances, so one instance may serve many utterances; whether it may be shared
/// across threads then depends only on the injected recognizers.
/// </remarks>
public sealed partial class UtterancePipeline
{
    private static readonly NormalizationOptions Normalization = new(ConvertIndefiniteArticles: false, CaptureBreaks: true);

    // What the intent stage reports for a prompt that does not ask for an intent.
    private static readonly IntentResolution NoIntent = new(IntentId.Unknown, SlotMap.Empty, IntentRung.Unresolved, 0.0, 0.0);

    private readonly PipelineServices _services;
    private readonly PipelineOptions _options;
    private readonly LinguisticAnalyzer _analyzer;
    private readonly IntentResolver _resolver;
    private readonly ResponsePlanner _planner;
    private readonly PronunciationScorer _scorer;
    private readonly DialogueCatalog _catalogWithSilence;

    /// <summary>Creates a pipeline over the services; the options default to <see cref="PipelineOptions.Default"/>.</summary>
    public UtterancePipeline(PipelineServices services, PipelineOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(services);
        _services = services;
        _options = options ?? PipelineOptions.Default;
        if (double.IsNaN(_options.OpenPassWordFloor) || _options.OpenPassWordFloor < 0.0 || _options.OpenPassWordFloor > 1.0)
        {
            throw new ArgumentOutOfRangeException(nameof(options), _options.OpenPassWordFloor, "OpenPassWordFloor must be between 0 and 1.");
        }

        if (double.IsNaN(_options.OpenPassMinCoverage) || _options.OpenPassMinCoverage < 0.0 || _options.OpenPassMinCoverage > 1.0)
        {
            throw new ArgumentOutOfRangeException(nameof(options), _options.OpenPassMinCoverage, "OpenPassMinCoverage must be between 0 and 1.");
        }

        var content = services.Content;
        _analyzer = new LinguisticAnalyzer(content.Lexicon, content.LanguageMorphology, content.Language, content.AnalysisRules);
        _resolver = new IntentResolver(content.Intents, content.Language, services.Embeddings, null, content.AnalysisRules);
        _planner = new ResponsePlanner(content.TemplateEngine);
        _scorer = new PronunciationScorer(errorTags: content.Language.ErrorTags);
        _catalogWithSilence = WithSilentPool(content.Dialogue);
    }

    /// <summary>The services this pipeline runs on.</summary>
    public PipelineServices Services => _services;

    /// <summary>The options this pipeline runs with.</summary>
    public PipelineOptions Options => _options;

    /// <summary>Evaluates one utterance; see <see cref="Trace"/> for the variant that also returns the recognizer outputs.</summary>
    /// <param name="clip">The recorded utterance.</param>
    /// <param name="prompt">The prompt it answers.</param>
    /// <param name="context">The conversation context.</param>
    /// <param name="hostPhrases">Extra phrases for a constrained recognition's grammar (Z01), or null; see <see cref="Analyze"/>.</param>
    public PipelineResult Evaluate(PcmClip clip, PromptSpec prompt, ConversationContext context, IReadOnlyList<string>? hostPhrases = null)
    {
        return Trace(clip, prompt, context, hostPhrases).Result;
    }

    /// <summary>Evaluates one utterance and also returns the recognizer outputs, which is what a replay log needs.</summary>
    /// <param name="clip">The recorded utterance.</param>
    /// <param name="prompt">The prompt it answers.</param>
    /// <param name="context">The conversation context.</param>
    /// <param name="hostPhrases">Extra phrases for a constrained recognition's grammar (Z01), or null; see <see cref="Analyze"/>.</param>
    /// <exception cref="ArgumentException">The prompt names an answer set the bundle does not have, or the agent state belongs to another agent.</exception>
    public PipelineTrace Trace(PcmClip clip, PromptSpec prompt, ConversationContext context, IReadOnlyList<string>? hostPhrases = null)
    {
        ArgumentNullException.ThrowIfNull(context);
        return CompleteTrace(Analyze(clip, prompt, hostPhrases), context);
    }

    /// <summary>
    /// Phase 1 of a two-phase evaluation: recognition, normalization, linguistic analysis, intent and slot resolution, answer matching,
    /// pronunciation scoring and verdict assembly. It reads no conversation state, so the host can inspect <see cref="UtteranceAnalysis.Words"/>
    /// (the noun the player named, say) to compute host slots and extra skills before phase 2 (<see cref="Complete(UtteranceAnalysis, ConversationContext)"/>).
    /// The recognizers run here, once; completing the analysis never runs them again.
    /// </summary>
    /// <param name="clip">The recorded utterance.</param>
    /// <param name="prompt">The prompt it answers.</param>
    /// <param name="hostPhrases">
    /// Host phrases (Z01): extra phrases that a constrained recognition adds to its answer set's grammar, for words the answer set cannot hold (the player's chosen name:
    /// <c>me llamo Sam</c>, <c>soy Sam</c>). They are merged with the answer set's phrases before <see cref="GrammarBuilder.BuildList"/>, so they are normalized, de-duplicated and
    /// sorted like the rest, and the same request gives the same grammar. They only widen what the recognizer may hear: the answer match, the stages and the verdict read the
    /// recognized line as before. An open recognition (an open prompt, or the free second pass of M80) has no grammar and ignores them. Null or empty adds nothing.
    /// </param>
    /// <exception cref="ArgumentException">The prompt names an answer set the bundle does not have.</exception>
    /// <exception cref="ArgumentNullException">A host phrase is null.</exception>
    public UtteranceAnalysis Analyze(PcmClip clip, PromptSpec prompt, IReadOnlyList<string>? hostPhrases = null)
    {
        ArgumentNullException.ThrowIfNull(clip);
        ArgumentNullException.ThrowIfNull(prompt);

        var answerSet = AnswerSetFor(prompt);
        var request = BuildRequest(prompt, answerSet, hostPhrases);
        var (asr, posteriors) = Recognize(clip, request);
        var first = Read(clip, prompt, answerSet, asr, posteriors, null);
        var firstTaken = IsTaken(first.Verdict);
        if (!ShouldTryOpenPass(clip, prompt, first, firstTaken))
        {
            return first;
        }

        // M80: the constrained decode forced the sound onto an answer phrase (or dropped it as [unk]) and the line was not taken; decode the clip once more,
        // freely, and read that through the same stages. The second reading wins only when it is taken and its weakest word reaches the floor, otherwise the first stays as it is. The phoneme
        // posteriors are those of the one phoneme pass: they depend on the clip alone.
        // M84: a taken first reading that looks forced (ForcedReading) is checked the same way, and the free reading wins only when its intent is another one.
        var open = _services.WordRecognizer.Recognize(clip, RecognitionRequest.Open(_options.MaxAlternatives));
        var second = Read(clip, prompt, answerSet, open, posteriors, asr);
        var wins = IsTaken(second.Verdict) && ClearsWordFloor(open) && (!firstTaken || TakenIntent(second.Verdict) != TakenIntent(first.Verdict));
        return wins ? second : first.WithOtherPass(open);
    }

    // The stages after recognition: normalization, answer matching, linguistic analysis, intent resolution, pronunciation scoring and verdict assembly.
    private UtteranceAnalysis Read(PcmClip clip, PromptSpec prompt, AnswerSet answerSet, AsrResult asr, PhonePosteriors? posteriors, AsrResult? otherPass)
    {
        var language = _services.Content.Language;
        var normalized = language.Normalizer.Normalize(CleanTranscript(asr.Transcript), Normalization);
        var match = AnswerMatcher.Match(normalized, answerSet, prompt.Difficulty, language, Normalization);
        var analysis = AnswerCorrections.WithCanonicalWords(
            _analyzer.Analyze(normalized, GrammarsFor(prompt), NameFallbacks.For(prompt)),
            normalized,
            match,
            answerSet,
            language,
            Normalization);
        var intent = IsAnswerOnly(prompt) ? NoIntent : _resolver.Resolve(normalized, analysis, prompt);
        var pronunciation = ScorePronunciation(normalized, posteriors, prompt);

        var content = _services.Content;
        var verdict = VerdictAssembler.Assemble(new VerdictInputs(
            prompt,
            asr,
            match,
            analysis,
            intent,
            pronunciation,
            content.Intents.RequiredSlots(intent.Intent),
            KnownWords(analysis),
            content.EvaluationConfig,
            _services.Versions,
            CanonicalAnswersOf(answerSet),
            content.Language.ErrorTags,
            NearMissOf(normalized, match, answerSet, prompt),
            content.Intents.CarriesNegation(intent)));
        var notes = AccentNotes.Merge(analysis.Notes, AccentNotes.FromAnswer(normalized, analysis, match, answerSet, content.Lexicon, language, Normalization));
        return new UtteranceAnalysis(clip.ClipHash, prompt, asr, posteriors, normalized, analysis, match, answerSet, verdict, notes, otherPass);
    }

    // The second pass runs only when the host turned it on, the prompt is constrained and the first recognition really was constrained (a recorded free
    // recognition replays as it was chosen), and the first reading either was not taken (M80) or was taken but looks forced (M84).
    private bool ShouldTryOpenPass(PcmClip clip, PromptSpec prompt, UtteranceAnalysis first, bool firstTaken)
    {
        return _options.OpenRecognitionFallback
            && prompt.Mode == RecognitionMode.Constrained
            && first.Asr.Mode == RecognitionMode.Constrained
            && (!firstTaken || ForcedReading.LooksForced(clip, first, _options));
    }

    // The free pass's floor: the weakest word of the recognition must reach it. No words means no weakest word, which fails any floor above 0.
    private bool ClearsWordFloor(AsrResult open)
    {
        var floor = _options.OpenPassWordFloor;
        if (floor <= 0.0)
        {
            return true;
        }

        return open.Words.Count > 0 && open.Words.Min(static word => word.Confidence) >= floor;
    }

    // The meaning a taken reading gives the line: the intent it was understood as, or the off-prompt intent M72 read from it.
    private static IntentId TakenIntent(Verdict verdict)
    {
        return verdict.Communicated ? verdict.Intent : verdict.OffPromptIntent ?? IntentId.Unknown;
    }

    // A reading is taken when the line was understood, or it was not but its meaning is known (M72's off-prompt intent).
    private static bool IsTaken(Verdict verdict)
    {
        return verdict.Communicated || verdict.OffPromptIntent is not null;
    }

    /// <summary>
    /// Phase 2 of a two-phase evaluation: decision, response planning, effects, repair and the replay record, in the conversation context.
    /// <c>Evaluate(clip, prompt, context)</c> is exactly <c>Complete(Analyze(clip, prompt), context)</c>: the same result, replay record and hashes.
    /// Host slots and extra skills come from the context (<see cref="ConversationContext.HostSlots"/>, <see cref="ConversationContext.ExtraSkills"/>;
    /// see <see cref="Complete(UtteranceAnalysis, ConversationContext, SlotMap?, IReadOnlyList{string}?)"/> to set them here).
    /// </summary>
    /// <exception cref="ArgumentException">The agent state belongs to another agent, or the analysis came from a pipeline over other content or models.</exception>
    public PipelineResult Complete(UtteranceAnalysis analysis, ConversationContext context)
    {
        return CompleteTrace(analysis, context).Result;
    }

    /// <summary>
    /// Phase 2 with the host facts computed from phase 1: the context is rebuilt with <paramref name="hostSlots"/> and <paramref name="extraSkills"/>
    /// (<see cref="ConversationContext.WithHost"/>, so the host state hash covers them) and then completed. Per utterance, as in M26d: a verdict slot
    /// wins over a host slot of the same name, and the skills join the one learner update.
    /// </summary>
    public PipelineResult Complete(UtteranceAnalysis analysis, ConversationContext context, SlotMap? hostSlots, IReadOnlyList<string>? extraSkills = null)
    {
        ArgumentNullException.ThrowIfNull(context);
        return Complete(analysis, context.WithHost(hostSlots, extraSkills));
    }

    /// <summary>Phase 2 that also returns the recognizer outputs of phase 1, which is what a replay log needs (<see cref="ReplayEnvelope.From"/>).</summary>
    /// <exception cref="ArgumentException">The agent state belongs to another agent, or the analysis came from a pipeline over other content or models.</exception>
    public PipelineTrace CompleteTrace(UtteranceAnalysis analysis, ConversationContext context)
    {
        ArgumentNullException.ThrowIfNull(analysis);
        ArgumentNullException.ThrowIfNull(context);
        var verdict = analysis.Verdict;
        if (!string.Equals(CanonicalJson.Serialize(verdict.Versions), CanonicalJson.Serialize(_services.Versions), StringComparison.Ordinal))
        {
            throw new ArgumentException("The analysis was made by a pipeline over other content or models.", nameof(analysis));
        }

        var prompt = analysis.Prompt;
        var content = _services.Content;

        // The context carries the counts before this utterance; the counts after it are what the feedback policy and the repair ladder read.
        var counts = RepeatCounts.Next(context.RepeatCountsByTag, verdict);
        var decision = Decide(verdict, prompt, context, counts);
        var response = Respond(verdict, prompt, decision, analysis.Normalized, analysis.Analysis, analysis.Match, context);
        var effects = EffectResolver.Resolve(verdict, content.Effects);
        var repair = RepairFor(verdict, prompt, analysis.AnswerSet, counts, context);
        var replay = new ReplayRecord(analysis.ClipHash, prompt.PromptId, context.HostStateHash, _services.Versions, verdict);
        var result = new PipelineResult(verdict, decision, response, effects, repair, replay, analysis.Words, analysis.Match, analysis.Notes);
        return new PipelineTrace(result, analysis.Asr, analysis.Posteriors);
    }

    /// <summary>Synthesizes every line of a response with the pipeline's speech synthesizer, in line order.</summary>
    /// <exception cref="InvalidOperationException">The pipeline has no speech synthesizer.</exception>
    public IReadOnlyList<AudioBuffer> Synthesize(ResponsePlan plan, string voiceId)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(voiceId);
        var synthesizer = _services.Synthesizer ?? throw new InvalidOperationException("The pipeline has no speech synthesizer.");
        var buffers = new List<AudioBuffer>(plan.Lines.Count);
        foreach (var line in plan.Lines)
        {
            buffers.Add(synthesizer.Synthesize(SpeechRequests.Create(line.Text, voiceId, _services.Content.Language)));
        }

        return buffers;
    }

    private static string CleanTranscript(string transcript)
    {
        return transcript.Replace(GrammarBuilder.UnknownToken, " ", StringComparison.Ordinal);
    }

    private static List<string> KnownWords(AnalysisResult analysis)
    {
        var words = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var token in analysis.Tokens)
        {
            if (token.Readings.Count > 0)
            {
                words.Add(token.Token.Text);
            }
        }

        return [.. words];
    }

    // The answer set's canonical answers; a derived vocab.wrong names its word only when there is exactly one.
    private static IReadOnlyList<string> CanonicalAnswersOf(AnswerSet answerSet)
    {
        return [.. answerSet.Answers.Select(static answer => answer.Canonical)];
    }

    // M75: the one word by which a line that matched no answer of a constrained prompt misses the nearest answer phrase, which a derived vocab.wrong names. The
    // verdict uses it nowhere else, so it is looked for only there.
    private AnswerNearMiss? NearMissOf(NormalizedText normalized, MatchResult match, AnswerSet answerSet, PromptSpec prompt)
    {
        if (match.Type != MatchType.None || prompt.Mode != RecognitionMode.Constrained)
        {
            return null;
        }

        var content = _services.Content;
        return AnswerNearMisses.Find(normalized, answerSet, prompt.Difficulty, content.Language, content.Lexicon, content.AnalysisRules, Normalization);
    }

    private AnswerSet AnswerSetFor(PromptSpec prompt)
    {
        return _services.Content.AnswerSets.TryGetValue(prompt.AnswerSetId, out var set)
            ? set
            : throw new ArgumentException($"Prompt '{prompt.PromptId}' names unknown answer set '{prompt.AnswerSetId}'.", nameof(prompt));
    }

    private RecognitionRequest BuildRequest(PromptSpec prompt, AnswerSet answerSet, IReadOnlyList<string>? hostPhrases)
    {
        if (prompt.Mode != RecognitionMode.Constrained)
        {
            return RecognitionRequest.Open(_options.MaxAlternatives);
        }

        // Z01: the host's phrases join the answer set's before the grammar is built, so they are normalized, de-duplicated and sorted with them.
        var phrases = answerSet.GrammarPhrases(_services.Content.Language);
        if (hostPhrases is { Count: > 0 })
        {
            phrases = [.. phrases, .. hostPhrases];
        }

        return RecognitionRequest.Constrained(GrammarBuilder.BuildList(phrases), _options.MaxAlternatives);
    }

    // A prompt that allows no intent (a quiz) only asks for an answer: the answer match is its resolution, so no intent grammar may claim the
    // utterance (a bare noun would otherwise fit a verb-optional grammar such as cast_spell) and the intent stage is skipped.
    private static bool IsAnswerOnly(PromptSpec prompt)
    {
        return prompt.AllowedIntentIds.Count == 0;
    }

    // The prompt's own grammars come first (they win ties), followed by every other grammar of the allowed intents.
    private List<SlotGrammar> GrammarsFor(PromptSpec prompt)
    {
        var catalog = _services.Content.Intents;
        var grammars = new List<SlotGrammar>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        if (prompt.SlotGrammarIds.Count > 0)
        {
            var wanted = new HashSet<string>(prompt.SlotGrammarIds, StringComparer.Ordinal);
            foreach (var grammar in catalog.Grammars)
            {
                if (wanted.Contains(grammar.Id) && seen.Add(grammar.Id))
                {
                    grammars.Add(grammar);
                }
            }
        }

        var allowed = new HashSet<string>(prompt.AllowedIntentIds, StringComparer.Ordinal);
        foreach (var intent in catalog.Intents)
        {
            if (!allowed.Contains(intent.Id.Value))
            {
                continue;
            }

            foreach (var grammar in intent.Grammars)
            {
                if (seen.Add(grammar.Id))
                {
                    grammars.Add(grammar);
                }
            }
        }

        return grammars;
    }

    private (AsrResult Asr, PhonePosteriors? Posteriors) Recognize(PcmClip clip, RecognitionRequest request)
    {
        var words = _services.WordRecognizer;
        var phonemes = _services.PhonemeRecognizer;
        if (phonemes is null)
        {
            return (words.Recognize(clip, request), null);
        }

        if (!_options.RunRecognizersConcurrently)
        {
            var asr = words.Recognize(clip, request);
            return (asr, phonemes.Recognize(clip));
        }

        var asrTask = Task.Run(() => words.Recognize(clip, request));
        var phonemeTask = Task.Run(() => phonemes.Recognize(clip));
        try
        {
            Task.WaitAll(asrTask, phonemeTask);
        }
        catch (AggregateException ex)
        {
            ExceptionDispatchInfo.Capture(ex.InnerExceptions[0]).Throw();
        }

        return (asrTask.Result, phonemeTask.Result);
    }

    private PronunciationResult? ScorePronunciation(NormalizedText normalized, PhonePosteriors? posteriors, PromptSpec prompt)
    {
        var recognizer = _services.PhonemeRecognizer;
        var language = _services.Content.Language;
        if (recognizer is null || posteriors is null || posteriors.FrameCount == 0 || language.G2p is not { } g2p)
        {
            // A language without a G2p has no pronunciation scoring (ILanguagePack.G2p is null).
            return null;
        }

        // The G2P drops digits, so numerals are spelled out before phonemizing.
        var spoken = language.Numbers.DigitsToWords(normalized.Text);
        if (spoken.Length == 0)
        {
            return null;
        }

        var variants = g2p.PhonemizeAll(spoken);
        var predicted = PronunciationScorer.PredictedErrorsFor(variants);
        return _scorer.Score(posteriors, variants, predicted, prompt.Difficulty, _options.PronunciationMode, recognizer.ModelHash);
    }
}
