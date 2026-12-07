using Vocaterra.Nlp.Content;
using Vocaterra.Nlp.Language.Analysis;
using Vocaterra.Nlp.Language.Normalization;
using Vocaterra.Nlp.Language.SlotGrammar;

namespace Vocaterra.Nlp.Language.Tests.Analysis;

/// <summary>
/// Deterministic ceilings on resolver candidate search and slot-grammar backtracking (T9), catching search blowups and silent <c>MaxSteps</c> parse truncation.
/// </summary>
[Trait(TestSpeed.Trait, TestSpeed.Slow)]
public class SearchAndBacktrackingCeilingTests
{
    private const int MaxBacktrackingStepsCeiling = 10_000;

    private static readonly ContentBundle Bundle = GameBundleLocator.Bundle;

    [Fact]
    public void ResolverSearchAndGrammarBacktrackingStayWithinDeterministicCeilings()
    {
        var analyzer = new LinguisticAnalyzer(Bundle.Lexicon, Bundle.LanguageMorphology, Bundle.Language, Bundle.AnalysisRules);
        var texts = Bundle.Intents.Intents
            .SelectMany(static i => i.Examples)
            .Concat(Bundle.AnswerSets.Values.SelectMany(static s => s.Answers.SelectMany(static a => a.Aliases.Prepend(a.Canonical))))
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)
            .ToList();

        var maxSearchEvaluations = 0;
        var maxBacktrackSteps = 0;
        var truncatedCases = new List<string>();
        var exceededSearch = new List<string>();

        foreach (var raw in texts)
        {
            var normalized = Bundle.Language.Normalizer.Normalize(raw, NormalizationOptions.Analysis);
            var trace = new AnalysisTrace();
            var analysis = analyzer.Analyze(normalized, Bundle.Intents.Grammars, NameFallback.None, trace);
            if (trace.SearchEvaluations > maxSearchEvaluations)
            {
                maxSearchEvaluations = trace.SearchEvaluations;
            }

            if (trace.SearchEvaluations > ReadingResolver.MaxExhaustiveCombinations)
            {
                exceededSearch.Add($"«{raw}»: {trace.SearchEvaluations} evaluations");
            }

            var facts = TokenFacts.Of(analysis.Tokens, Bundle.Language, Bundle.AnalysisRules);
            foreach (var grammar in Bundle.Intents.Grammars)
            {
                if (!facts.CanMatch(grammar))
                {
                    continue;
                }

                _ = SlotGrammarMatcher.SearchWithSteps(facts, grammar, out var steps, out var truncated);
                if (steps > maxBacktrackSteps)
                {
                    maxBacktrackSteps = steps;
                }

                if (truncated)
                {
                    truncatedCases.Add($"«{raw}» against \"{grammar.Pattern}\" ({steps} steps)");
                }
            }
        }

        Assert.True(texts.Count > 1_000, $"expected >1000 unique texts, checked {texts.Count}");
        Assert.Empty(truncatedCases);
        Assert.Empty(exceededSearch);
        Assert.True(maxBacktrackSteps <= MaxBacktrackingStepsCeiling, $"max backtracking steps {maxBacktrackSteps} exceeded ceiling {MaxBacktrackingStepsCeiling}");
        Assert.True(maxSearchEvaluations <= ReadingResolver.MaxExhaustiveCombinations, $"max resolver search evaluations {maxSearchEvaluations} exceeded {ReadingResolver.MaxExhaustiveCombinations}");
    }
}
