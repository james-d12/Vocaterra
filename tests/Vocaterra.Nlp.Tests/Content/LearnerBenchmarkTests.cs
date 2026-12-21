using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Vocaterra.Nlp.Core.Stages;
using Vocaterra.Nlp.Core.Taxonomy;
using Vocaterra.Nlp.Core.Verdicts;
using Vocaterra.Nlp.Language.Analysis;
using Vocaterra.Nlp.Language.Normalization;
using Xunit.Abstractions;

namespace Vocaterra.Nlp.Content.Tests;

/// <summary>Exact correction precision and recall on Spanish regression examples and a separate provisional dialogue sample.</summary>
public class LearnerBenchmarkTests(ITestOutputHelper output)
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        RespectRequiredConstructorParameters = true,
        RespectNullableAnnotations = true,
    };

    private sealed record Example(string Source, string Text, Label[] Errors);
    private sealed record Label(string Tag, string Actual, string Expected);

    [Theory]
    [InlineData("learner-errors", 172, 91, 85)]
    [InlineData("learner-dialogue-draft", 48, 24, 24)]
    public void GivenLabelledSpanish_WhenAnalyzedWithoutAPrompt_ThenEveryChangeInMissesOrFalseCorrectionsIsReviewed(
        string corpus, int size, int cleanCount, int labelCount)
    {
        var bundle = GameBundleLocator.Bundle;
        var analyzer = new LinguisticAnalyzer(bundle.Lexicon, bundle.LanguageMorphology, bundle.Language, bundle.AnalysisRules);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var counts = new Dictionary<string, Counts>(StringComparer.Ordinal);
        var differences = new List<string>();
        var clean = 0;
        var falseAlarms = 0;
        var directory = Path.Combine(AppContext.BaseDirectory, "Data");
        foreach (var line in File.ReadLines(Path.Combine(directory, corpus + ".jsonl")))
        {
            var row = JsonSerializer.Deserialize<Example>(line, Options) ?? throw new InvalidDataException(line);
            Assert.False(string.IsNullOrWhiteSpace(row.Source));
            var normalized = bundle.Language.Normalizer.Normalize(row.Text, NormalizationOptions.Analysis);
            Assert.NotEmpty(normalized.Tokens);
            Assert.True(seen.Add(normalized.Text), $"Duplicate normalized input «{row.Text}»");
            var expected = row.Errors.Select(label => Locate(normalized, label)).ToArray();
            Assert.Distinct(expected);
            var errors = analyzer.Analyze(normalized).Errors;
            if (expected.Length == 0)
            {
                clean++;
                if (errors.Count != 0)
                {
                    falseAlarms++;
                }
            }

            foreach (var tag in expected.Concat(errors).Select(e => e.Tag).Distinct(StringComparer.Ordinal))
            {
                var want = expected.Where(e => e.Tag == tag);
                var got = errors.Where(e => e.Tag == tag);
                var score = Compare(want, got, difference => differences.Add($"{row.Text} | {difference}"));
                counts[tag] = counts.GetValueOrDefault(tag) + score;
            }
        }

        output.WriteLine($"{corpus} — {seen.Count} sentences, {falseAlarms} of {clean} clean sentences flagged");
        foreach (var (tag, score) in counts.OrderBy(pair => pair.Key, StringComparer.Ordinal))
        {
            output.WriteLine($"{tag}  precision {Ratio(score.Hits, score.Reported)}  recall {Ratio(score.Hits, score.Labelled)}");
        }

        // Pin individual misses and extra corrections. Even an improvement cannot mask a regression on a different line.
        var known = File.ReadAllLines(Path.Combine(directory, corpus + "-gaps.txt"));
        Assert.Distinct(known);
        var added = differences.Except(known, StringComparer.Ordinal).Select(d => "+ " + d);
        var removed = known.Except(differences, StringComparer.Ordinal).Select(d => "- " + d);
        var changes = string.Join("\n", added.Concat(removed));
        Assert.True(changes.Length == 0 && known.Length == differences.Count, $"Review {corpus} gaps (including fixes):\n{changes}");
        Assert.Equal(size, seen.Count);
        Assert.Equal(cleanCount, clean);
        Assert.Equal(labelCount, counts.Values.Sum(score => score.Labelled));
    }

    // A label identifies one whole word or contiguous phrase. Reject ambiguous spans instead of guessing an occurrence.
    private static ErrorTag Locate(NormalizedText text, Label label)
    {
        Assert.True(ErrorTags.IsKnown(label.Tag), $"Unknown label {label.Tag} in «{text.Text}»");
        Assert.False(string.IsNullOrWhiteSpace(label.Expected));
        var starts = text.Tokens.Select(t => t.Span.Start).Where(start =>
            text.Text.AsSpan(start).StartsWith(label.Actual, StringComparison.Ordinal)
            && text.Tokens.Any(t => t.Span.End == start + label.Actual.Length)).ToArray();
        Assert.True(starts.Length == 1, $"Expected one «{label.Actual}» in «{text.Text}», got {starts.Length}");
        return new ErrorTag(label.Tag, new TextSpan(starts[0], label.Actual.Length), label.Expected, label.Actual);
    }

    private readonly record struct Counts(int Hits, int Reported, int Labelled)
    {
        public static Counts operator +(Counts a, Counts b) =>
            new(a.Hits + b.Hits, a.Reported + b.Reported, a.Labelled + b.Labelled);
    }

    private static Counts Compare(IEnumerable<ErrorTag> expected, IEnumerable<ErrorTag> reported, Action<string> difference)
    {
        var missing = expected.ToList();
        var hits = 0;
        var total = 0;
        foreach (var error in reported)
        {
            total++;
            if (missing.Remove(error))
            {
                hits++;
            }
            else
            {
                difference("extra " + Describe(error));
            }
        }

        foreach (var error in missing)
        {
            difference("missed " + Describe(error));
        }

        return new Counts(hits, total, hits + missing.Count);
    }

    private static string Describe(ErrorTag error) =>
        $"{error.Tag} [{error.Span.Start},{error.Span.End}) {error.Actual} → {error.Expected}";

    private static string Ratio(int hits, int total) => total == 0
        ? "n/a (0/0)"
        : string.Create(CultureInfo.InvariantCulture, $"{(double)hits / total:P1} ({hits}/{total})");

    [Fact]
    public void GivenRepeatedOrInexactCorrections_WhenScored_ThenOnlyOneExactMatchEarnsCredit()
    {
        var first = new ErrorTag(ErrorTags.ConjPerson, new TextSpan(3, 5), "tengo", "tiene");
        var second = first with { Span = new TextSpan(12, 5) };
        var wrong = second with { Expected = "tienes" };
        var differences = new List<string>();
        var score = Compare([first, second], [first, first, wrong], differences.Add);
        Assert.Equal(new Counts(1, 3, 2), score);
        Assert.Equal(3, differences.Count);
    }
}
