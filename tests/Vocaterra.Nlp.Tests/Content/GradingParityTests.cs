using Vocaterra.Nlp.Core.Prompts;
using Vocaterra.Nlp.Core.Stages;
using Vocaterra.Nlp.Core.Verdicts;
using Vocaterra.Nlp.Language.Analysis;
using Vocaterra.Nlp.Language.Normalization;

namespace Vocaterra.Nlp.Content.Tests;

/// <summary>
/// Parity of the three readers of a line (M140, review T10): the content lint (<c>LintContext</c>), the identity guard's analysis path (the Spanish normalizer with the
/// production options, then the analyzer with the prompt's grammars; <c>SpanishIdentityTests</c>) and <see cref="TextGrader"/> (the production grading). Over every intent example of
/// the bundle, at the prompt the lint grades it at (the example's own, else the first open prompt that allows its intent, else the first of any mode), the three must
/// agree on the normalized text, <c>Negated</c>, the resolved intent and the error tags. The one design difference is the name fallback: the lint reads no name where no grammar
/// binds it (<see cref="NameFallback.None"/>), the grader reads the prompt's (<see cref="NameFallbacks.For"/>). Where that alone separates the analyses, the test asserts only
/// that, and nothing else about the example.
/// </summary>
[Trait(TestSpeed.Trait, TestSpeed.Slow)]
public class GradingParityTests
{
    [Fact]
    public void LintIdentityGuardAndGraderAgreeOnEveryIntentExample()
    {
        var bundle = TestSupport.Bundle;
        var context = new LintContext(bundle, LintOptions.Default);
        var analyzer = new LinguisticAnalyzer(bundle.Lexicon, bundle.SpanishMorphology(), SpanishLanguagePack.Instance, bundle.AnalysisRules);
        var lintGrader = new TextGrader(bundle, context.Analyze);
        var grader = new TextGrader(bundle);
        var failures = new List<string>();
        var compared = 0;
        var nameFallbackDifferences = 0;

        foreach (var intent in bundle.Intents.Intents)
        {
            foreach (var example in intent.ExampleSpecs)
            {
                var prompt = ChoosePrompt(context, intent.Id.Value, example);
                if (prompt is null)
                {
                    continue;
                }

                compared++;
                var label = $"[{intent.Id.Value} @ {prompt.PromptId}] \"{example.Text}\"";

                // The lint's evaluation and the identity guard's analysis (the pack's normalizer, production options, the prompt's grammars, no name fallback).
                var lint = context.Evaluate(example.Text, prompt);
                var normalized = SpanishTextNormalizer.Normalize(example.Text, NormalizationOptions.Analysis);
                var guarded = analyzer.Analyze(normalized, PromptGrammars.For(bundle.Intents, prompt));
                if (guarded != lint.Analysis)
                {
                    failures.Add(label + ": the lint's analysis differs from the identity guard's.");
                    continue;
                }

                if (!NormalizedTexts(lint.Analysis).SequenceEqual(normalized.Tokens.Select(static token => token.Text)))
                {
                    failures.Add(label + ": the analysis tokens are not the normalized text's tokens.");
                    continue;
                }

                // The two graders: the lint's own (its analyses, no name fallback) and the production one.
                var linted = lintGrader.Grade(example.Text, prompt);
                var graded = grader.Grade(example.Text, prompt);
                if (linted.Intent != lint.Resolution.Intent)
                {
                    failures.Add(label + $": the lint resolves '{lint.Resolution.Intent.Value}' but its grader gives '{linted.Intent.Value}'.");
                }

                var production = analyzer.Analyze(normalized, PromptGrammars.For(bundle.Intents, prompt), NameFallbacks.For(prompt));
                if (production != lint.Analysis)
                {
                    // The name fallback alone explains it: the analysis with the prompt's fallback is the only one that differs. Nothing more is asserted.
                    nameFallbackDifferences++;
                    continue;
                }

                if (linted.Negated != graded.Negated
                    || linted.Intent != graded.Intent
                    || linted.Communicated != graded.Communicated
                    || !Tags(linted).SequenceEqual(Tags(graded)))
                {
                    failures.Add(label + $": the lint's grader gives negated={linted.Negated} intent={linted.Intent.Value} tags=[{string.Join(",", Tags(linted))}], the production grader negated={graded.Negated} intent={graded.Intent.Value} tags=[{string.Join(",", Tags(graded))}].");
                }
            }
        }

        Assert.True(compared > bundle.Intents.Intents.Count, $"only {compared} examples were compared.");
        Assert.True(failures.Count == 0, $"{failures.Count} of {compared} examples differ ({nameFallbackDifferences} more differ by the name fallback alone):\n" + string.Join("\n", failures.Take(40)));
    }

    // The lint's rule for the prompt an example is graded at (LintExpectations.Choose).
    private static PromptSpec? ChoosePrompt(LintContext context, string intentId, Language.Intent.IntentExample example)
    {
        if (example.Prompt is { } promptId)
        {
            return context.Bundle.Prompts.TryGetValue(promptId, out var named) ? named : null;
        }

        return context.PromptsAllowing(intentId).OrderBy(static prompt => prompt.Mode == RecognitionMode.Open ? 0 : 1).FirstOrDefault();
    }

    private static IEnumerable<string> NormalizedTexts(AnalysisResult analysis)
    {
        return analysis.Tokens.Select(static token => token.Token.Text);
    }

    private static string[] Tags(Verdict verdict)
    {
        return [.. verdict.Errors.Select(static error => error.Tag).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal)];
    }
}
