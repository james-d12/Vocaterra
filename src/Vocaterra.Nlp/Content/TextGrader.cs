using System.Collections.Immutable;
using Vocaterra.Nlp.Core.Prompts;
using Vocaterra.Nlp.Core.Stages;
using Vocaterra.Nlp.Core.Verdicts;
using Vocaterra.Nlp.Language.Analysis;
using Vocaterra.Nlp.Language.Intent;
using Vocaterra.Nlp.Language.SlotGrammar;

namespace Vocaterra.Nlp.Content;

/// <summary>
/// Grades a written utterance against a prompt with the real language stages: normalization, answer matching, linguistic analysis with the prompt's grammars,
/// intent resolution (no embedding model) and verdict assembly. It is the text path of <c>UtterancePipeline</c> with a recognizer that returns the text
/// as it is and no pronunciation scoring, so its verdict carries the same grammar, vocabulary and answer errors as the pipeline's for the same text
/// (a test in the pipeline test project compares the two). The content lint uses it to check example expectations; a host can use it to grade typed input.
/// </summary>
public sealed class TextGrader
{
    /// <summary>The model hash a scripted transcript carries, as in the command-line tool's <c>--transcript</c> mode.</summary>
    public const string ScriptedModelHash = "scripted-transcript";

    private readonly ContentBundle _bundle;
    private readonly Func<NormalizedText, PromptSpec, AnalysisResult> _analyze;
    private readonly IntentResolver _resolver;
    private readonly VersionStamp _versions;

    /// <summary>Creates a grader over a bundle's lexicon, morphology, intents, answer sets and evaluation configuration.</summary>
    public TextGrader(ContentBundle bundle)
        : this(bundle, null)
    {
    }

    /// <summary>
    /// Creates a grader whose linguistic analysis is <paramref name="analyze"/>, which must give what the bundle's analyzer gives for the text with the prompt's grammars
    /// (<see cref="PromptGrammars"/>) and the pipeline's name reading (M78; the content lint reads no name where no grammar binds it, so an example with a word nobody knows is flagged); the content lint passes the analyses it has made already. Null analyzes each text afresh.
    /// </summary>
    internal TextGrader(ContentBundle bundle, Func<NormalizedText, PromptSpec, AnalysisResult>? analyze)
    {
        ArgumentNullException.ThrowIfNull(bundle);
        _bundle = bundle;
        if (analyze is null)
        {
            var analyzer = new LinguisticAnalyzer(bundle.Lexicon, bundle.LanguageMorphology, bundle.Language, bundle.AnalysisRules);
            analyze = (normalized, prompt) => analyzer.Analyze(normalized, PromptGrammars.For(bundle.Intents, prompt), NameFallbacks.For(prompt));
        }

        _analyze = analyze;
        _resolver = new IntentResolver(bundle.Intents, bundle.Language, null, null, bundle.AnalysisRules);
        _versions = new VersionStamp(bundle.ContentHash, ImmutableSortedDictionary<string, string>.Empty);
    }

    /// <summary>Grades the text as the answer to the prompt.</summary>
    /// <exception cref="ArgumentException">The prompt names an answer set the bundle does not have.</exception>
    public Verdict Grade(string text, PromptSpec prompt)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(prompt);
        if (!_bundle.AnswerSets.TryGetValue(prompt.AnswerSetId, out var answerSet))
        {
            throw new ArgumentException($"Prompt '{prompt.PromptId}' names unknown answer set '{prompt.AnswerSetId}'.", nameof(prompt));
        }

        var asr = new AsrResult(text, [new AsrHypothesis(text, 1.0)], [], 1.0, ScriptedModelHash, prompt.Mode);
        return TextEvaluator.Evaluate(_bundle, prompt, answerSet, asr, _versions, _analyze, _resolver).Verdict;
    }
}

/// <summary>The grammars the analyzer is given for a prompt: the prompt's own first (they win ties), then every other grammar of the allowed intents.</summary>
internal static class PromptGrammars
{
    public static List<SlotGrammar> For(IntentCatalog catalog, PromptSpec prompt)
    {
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
}
