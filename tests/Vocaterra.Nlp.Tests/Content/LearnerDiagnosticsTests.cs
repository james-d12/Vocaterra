using System.Text.RegularExpressions;
using Vocaterra.Nlp.ContentBuilder;
using Vocaterra.Nlp.Core.Taxonomy;
using Vocaterra.Nlp.Language.Analysis;
using Vocaterra.Nlp.Language.Normalization;
using Vocaterra.Nlp.Tests.Architecture;
using Xunit.Abstractions;

namespace Vocaterra.Nlp.Content.Tests;

/// <summary>Report rules unreached by learner content and disagreements with the offline LanguageTool cache.</summary>
[Trait(TestSpeed.Trait, TestSpeed.Slow)]
public class LearnerDiagnosticsTests(ITestOutputHelper output)
{
    [Fact]
    public void GivenLearnerContent_WhenAnalyzedWithTracing_ThenReportRuleCoverageAndPossibleMissedAgreement()
    {
        var bundle = GameBundleLocator.Bundle;
        var analyzer = new LinguisticAnalyzer(bundle.Lexicon, bundle.LanguageMorphology, bundle.Language, bundle.AnalysisRules);
        var root = SpanishCallSiteTests.RepositoryRoot();
        var cache = GrammarCache.Load(Path.Combine(root, "content", "grammar", "game-v1-cache.json"));
        var settings = LanguageToolClient.SettingsFor("picky");
        var reached = new HashSet<string>(StringComparer.Ordinal);
        var comparisons = 0;
        var flagged = 0;
        var disagreements = 0;
        var texts = GrammarStrings.FromBundle(bundle).Where(item => item.Kind == GrammarKind.Learner)
            .DistinctBy(item => item.Original, StringComparer.Ordinal).OrderBy(item => item.Original, StringComparer.Ordinal).ToList();

        foreach (var item in texts)
        {
            var normalized = bundle.Language.Normalizer.Normalize(item.Original, NormalizationOptions.Analysis);
            var trace = new AnalysisTrace();
            var analysis = analyzer.Analyze(normalized, bundle.Intents.Grammars, NameFallback.None, trace);
            reached.UnionWith(trace.Events.Select(e => e.RuleId));

            var key = GrammarCache.KeyFor(LanguageToolClient.PinnedVersion, settings, item.CheckText);
            if (!cache.TryGet(key, out var entry))
            {
                continue;
            }

            comparisons++;
            var agreement = entry.Matches.Where(match => RuleTags.For(match.Rule)
                .Any(tag => tag is ErrorTags.ConjPerson or ErrorTags.GenderAgree or ErrorTags.NounNumber)).ToList();
            if (agreement.Count > 0)
            {
                flagged++;
                if (analysis.Errors.Count == 0)
                {
                    disagreements++;
                    output.WriteLine($"Review «{item.Original}» ({item.Id}) — {string.Join(", ", agreement.Select(m => m.Rule))}");
                }
            }
        }

        var rules = RuleIds(root);
        var uncovered = rules.Except(reached).Order(StringComparer.Ordinal);
        output.WriteLine($"Learner strings {texts.Count}, cache hits {comparisons}, agreement flags {flagged}, analyzer clean on {disagreements} flagged strings.");
        output.WriteLine($"Traced {reached.Count} of {rules.Count} rule IDs. Unreached — {string.Join(", ", uncovered)}");
        // Either judge can be wrong. Only an empty or broken comparison is a test failure.
        Assert.True(texts.Count > 1000);
        Assert.True(comparisons > 1000 && flagged > 0, "Expected cached LanguageTool results for the game bundle, including agreement warnings.");
        Assert.Contains(reached, id => id.StartsWith("C.", StringComparison.Ordinal));
        Assert.Contains(reached, id => id.StartsWith("R.", StringComparison.Ordinal));
        Assert.Subset(rules, reached);
    }

    // Literal trace IDs in the analysis source, including accent recovery and the checker's partial files.
    private static HashSet<string> RuleIds(string root)
    {
        var src = Path.Combine(root, "src");
        var files = Directory.EnumerateFiles(Path.Combine(src, "Vocaterra.Nlp.Es", "Analysis"), "*.cs")
            .Concat(Directory.EnumerateFiles(Path.Combine(src, "Vocaterra.Nlp", "Language", "Analysis"), "*.cs"));
        return files.SelectMany(File.ReadLines)
            .Where(line => !line.TrimStart().StartsWith("//", StringComparison.Ordinal))
            .SelectMany(line => Regex.Matches(line, "\"([RC]\\.[a-z0-9-]+)\""))
            .Select(match => match.Groups[1].Value)
            .ToHashSet(StringComparer.Ordinal);
    }
}
