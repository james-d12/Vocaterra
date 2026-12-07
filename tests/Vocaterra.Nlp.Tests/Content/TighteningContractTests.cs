using Vocaterra.Nlp.Core.Prompts;
using Vocaterra.Nlp.Core.Taxonomy;
using Vocaterra.Nlp.Core.Verdicts;
using Vocaterra.Nlp.Language.Analysis;
using Vocaterra.Nlp.Language.Normalization;
using Vocaterra.Nlp.Response.Templates;

namespace Vocaterra.Nlp.Content.Tests;

/// <summary>
/// Tightening contract &amp; parity tests (T1 &amp; T10): answer-set canonicals/aliases graded in their actual prompt context, cross-prompt contamination checks,
/// span/expected sanity on tagged intent examples, and <see cref="ContentLinter"/> vs. <see cref="TextGrader"/> parity.
/// </summary>
[Trait(TestSpeed.Trait, TestSpeed.Slow)]
public class TighteningContractTests
{
    private static readonly ContentBundle Bundle = TestSupport.Bundle;

    // Intentional prefix fragments in answer sets (player appends their name after the prefix).
    private static readonly HashSet<string> PrefixWaivers = new(StringComparer.Ordinal)
    {
        "me llamo",
        "yo me llamo",
        "soy",
    };

    // Error tags that must always supply a non-empty expected replacement word.
    private static readonly HashSet<string> ExpectedRequiredTags = new(StringComparer.Ordinal)
    {
        ErrorTags.GenderAgree,
        ErrorTags.NounNumber,
        ErrorTags.ConjPerson,
        ErrorTags.ConjTense,
        ErrorTags.ConjIrregular,
        ErrorTags.SerEstar,
        ErrorTags.WordOrder,
    };

    [Fact]
    public void EveryAnswerSetCanonicalAndAliasGradesCleanlyInItsPromptContext()
    {
        var grader = new TextGrader(Bundle);
        var analyzer = new LinguisticAnalyzer(Bundle.Lexicon, Bundle.LanguageMorphology, Bundle.Language, Bundle.AnalysisRules);
        var failures = new List<string>();
        var checkedPairs = 0;

        foreach (var prompt in Bundle.Prompts.Values.OrderBy(static p => p.PromptId, StringComparer.Ordinal))
        {
            var set = Bundle.AnswerSets[prompt.AnswerSetId];
            var grammars = PromptGrammars.For(Bundle.Intents, prompt);
            var names = NameFallbacks.For(prompt);
            foreach (var answer in set.Answers)
            {
                foreach (var raw in answer.Aliases.Prepend(answer.Canonical))
                {
                    if (PrefixWaivers.Contains(raw))
                    {
                        continue;
                    }

                    checkedPairs++;
                    var verdict = grader.Grade(raw, prompt);
                    if (!verdict.Communicated)
                    {
                        failures.Add($"{prompt.PromptId}/{set.AnswerSetId}/{answer.AnswerId} «{raw}»: not communicated (resolvedBy={verdict.ResolvedBy})");
                        continue;
                    }

                    if (verdict.Errors.Count > 0)
                    {
                        var tags = string.Join(", ", verdict.Errors.Select(static e => $"{e.Tag}({e.Actual}->{e.Expected})"));
                        failures.Add($"{prompt.PromptId}/{set.AnswerSetId}/{answer.AnswerId} «{raw}»: unexpected errors [{tags}]");
                        continue;
                    }

                    if (verdict.ResolvedBy is ResolvedBy.Fuzzy or ResolvedBy.Unresolved)
                    {
                        failures.Add($"{prompt.PromptId}/{set.AnswerSetId}/{answer.AnswerId} «{raw}»: unexpected resolvedBy={verdict.ResolvedBy}");
                        continue;
                    }

                    // Recast idempotence: digits in normalized text are intentionally spelled back out for speech, and unaccented
                    // aliases legitimately gain accents, so re-normalizing the recast must match the normalized input up to accents.
                    var normalized = Bundle.Language.Normalizer.Normalize(raw, NormalizationOptions.Analysis);
                    var analysis = analyzer.Analyze(normalized, grammars, names);
                    var recast = RecastBuilder.Build(normalized, analysis, Bundle.Lexicon, Bundle.Language, verdict.Errors);
                    var recastNormalized = Bundle.Language.Normalizer.Normalize(recast, NormalizationOptions.Analysis);
                    var accentOnly = string.Equals(
                        Bundle.Language.Folding.MatchingKey(recastNormalized.Text),
                        Bundle.Language.Folding.MatchingKey(normalized.Text),
                        StringComparison.Ordinal);
                    if (!accentOnly)
                    {
                        failures.Add($"{prompt.PromptId}/{set.AnswerSetId}/{answer.AnswerId} «{raw}»: recast «{recast}» changed words of «{normalized.Text}»");
                    }
                }
            }
        }

        Assert.True(checkedPairs > 2000, $"expected >2000 answer-prompt pairs, checked {checkedPairs}");
        Assert.True(
            failures.Count == 0,
            $"{failures.Count} of {checkedPairs} answer-set phrases failed prompt grading (first 25):\n" + string.Join("\n", failures.Take(25)));
    }

    [Fact]
    public void OffPromptCanonicalAnswersDoNotTriggerBogusVocabWrongAtOtherConstrainedPrompts()
    {
        var grader = new TextGrader(Bundle);
        var distinctCanonicals = Bundle.AnswerSets.Values
            .SelectMany(static set => set.Answers.Select(static a => a.Canonical))
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)
            .ToList();

        var failures = new List<string>();
        foreach (var prompt in Bundle.Prompts.Values.Where(static p => p.Mode == RecognitionMode.Constrained && p.AllowedIntentIds.Count > 0))
        {
            var ownSet = Bundle.AnswerSets[prompt.AnswerSetId];
            var ownKeys = ownSet.Answers
                .SelectMany(static a => a.Aliases.Prepend(a.Canonical))
                .Select(p => Bundle.Language.Folding.MatchingKey(Bundle.Language.Normalizer.Normalize(p, NormalizationOptions.Analysis).Text))
                .ToHashSet(StringComparer.Ordinal);

            foreach (var canonical in distinctCanonicals)
            {
                var key = Bundle.Language.Folding.MatchingKey(Bundle.Language.Normalizer.Normalize(canonical, NormalizationOptions.Analysis).Text);
                if (ownKeys.Contains(key))
                {
                    continue;
                }

                var verdict = grader.Grade(canonical, prompt);
                if (verdict.OffPromptIntent is not null && verdict.Errors.Any(static e => e.Tag == ErrorTags.VocabWrong))
                {
                    var wrong = verdict.Errors.First(static e => e.Tag == ErrorTags.VocabWrong);
                    failures.Add($"{prompt.PromptId} «{canonical}» (off-prompt {verdict.OffPromptIntent.Value}): bogus vocab.wrong {wrong.Actual}->{wrong.Expected}");
                }
            }
        }

        Assert.True(
            failures.Count == 0,
            $"Cross-prompt contamination found ({failures.Count}, first 20):\n" + string.Join("\n", failures.Take(20)));
    }

    [Fact]
    public void TaggedIntentExamplesProduceValidSpansAndExpectedReplacements()
    {
        var grader = new TextGrader(Bundle);
        var checkedExamples = 0;
        var failures = new List<string>();

        foreach (var intent in Bundle.Intents.Intents)
        {
            foreach (var example in intent.ExampleSpecs.Where(static e => e.ExpectedErrors is { Count: > 0 }))
            {
                var prompt = example.Prompt is { } id && Bundle.Prompts.TryGetValue(id, out var named)
                    ? named
                    : Bundle.Prompts.Values
                        .Where(p => p.AllowedIntentIds.Contains(intent.Id.Value, StringComparer.Ordinal))
                        .OrderBy(static p => p.Mode == RecognitionMode.Open ? 0 : 1)
                        .ThenBy(static p => p.PromptId, StringComparer.Ordinal)
                        .FirstOrDefault();
                if (prompt is null)
                {
                    continue;
                }

                checkedExamples++;
                var normalized = Bundle.Language.Normalizer.Normalize(example.Text, NormalizationOptions.Analysis);
                var verdict = grader.Grade(example.Text, prompt);
                foreach (var error in verdict.Errors)
                {
                    if (error.Span.Start < 0 || error.Span.Length <= 0 || error.Span.End > normalized.Text.Length)
                    {
                        failures.Add($"{intent.Id.Value} «{example.Text}»: invalid span {error.Span} for text length {normalized.Text.Length}");
                    }

                    if (ExpectedRequiredTags.Contains(error.Tag) && string.IsNullOrWhiteSpace(error.Expected))
                    {
                        failures.Add($"{intent.Id.Value} «{example.Text}»: {error.Tag} on «{error.Actual}» has empty Expected");
                    }
                }
            }
        }

        Assert.True(checkedExamples > 100, $"expected >100 tagged examples, checked {checkedExamples}");
        Assert.True(failures.Count == 0, string.Join("\n", failures.Take(20)));
    }

    [Theory]
    [InlineData("No, tengo madera.", false)]
    [InlineData("No tengo madera.", true)]
    [InlineData("No, gracias.", false)]
    [InlineData("Tengo pan, pero no tengo agua.", true)]
    public void ContentLinterAndTextGraderAgreeOnBreaksNegationAndIntent(string text, bool expectedNegated)
    {
        var context = new LintContext(Bundle, LintOptions.Default);
        var prompt = Bundle.Prompts.Values.First(static p => p.Mode == RecognitionMode.Open);
        var evaluated = context.Evaluate(text, prompt);
        var graded = new TextGrader(Bundle).Grade(text, prompt);

        Assert.Equal(expectedNegated, evaluated.Analysis.Negated);
        Assert.Equal(graded.Negated, evaluated.Analysis.Negated);
        Assert.Equal(graded.Intent, evaluated.Resolution.Intent);
    }
}
