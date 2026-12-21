using CsCheck;
using Vocaterra.Nlp.Core.Determinism;
using Vocaterra.Nlp.Core.Stages;
using Vocaterra.Nlp.Core.Taxonomy;
using Vocaterra.Nlp.Core.Verdicts;
using Vocaterra.Nlp.Fuzzing.Tests.Generation;
using Vocaterra.Nlp.Fuzzing.Tests.Oracles;
using Vocaterra.Nlp.Language.Lexicon;
using Vocaterra.Nlp.Language.Morphology;
using Vocaterra.Nlp.Language.Normalization;
using Xunit.Abstractions;

namespace Vocaterra.Nlp.Fuzzing.Tests;

/// <summary>
/// O17: swap the noun or adjective in «me gusta la manzana roja», make the entire clause plural, or omit an unambiguous noun accent.
/// All remain clean. Keeping the singular verb with the plural subject gives the same correction across substitutions.
/// </summary>
public sealed class GrammarRelationFuzzTests(ITestOutputHelper output)
{
    private const string Oracle = "O17";

    private static readonly PipelineHarness Harness = PipelineHarness.Shared;

    [Fact]
    public void GivenGustarOrEncantar_WhenItsSubjectChanges_ThenAgreementAndCorrectionsFollowTheSubject()
    {
        // Restrict substitutions before sampling, without consulting the analyzer. A duration or quantity can cease to be the
        // subject. Event and money nouns have special readings, and fixed greetings have their own agreement rules.
        var nouns = Harness.Words.PlainNouns
            .Where(static n => n.Lemma is not ("día" or "tarde" or "noche" or "gracia")
                && !LexiconCatalog.PostverbalNonSubjectNouns.Contains(n.Lemma)
                && !LexiconCatalog.MoneyNouns.Contains(n.Lemma) && !LexiconCatalog.EventNouns.Contains(n.Lemma)
                && IsUniqueForm(n.Singular, n.Lemma, LexiconSchema.Noun, n.Gender, LexiconSchema.Singular)
                && IsUniqueForm(n.Plural, n.Lemma, LexiconSchema.Noun, n.Gender, LexiconSchema.Plural))
            .ToArray();
        var groups = nouns.GroupBy(static n => (n.Gender, TakesEl: LexiconCatalog.FeminineNounsTakingEl.Contains(n.Lemma)))
            .Select(static g => g.ToArray()).ToArray();
        var adjectives = Harness.Words.NeutralAdjectives
            .Where(static a => !LexiconCatalog.PrenominalLemmas.Contains(a) && HasDistinctForms(a))
            .ToArray();

        // No spelling collision, even with another accented word. Check the source forms independently of lenient lookup.
        var uniqueSpellings = Harness.Words.AllForms.GroupBy(Accents.Strip, StringComparer.Ordinal)
            .Where(static g => g.Count() == 1).Select(static g => g.Single()).ToHashSet(StringComparer.Ordinal);
        var accented = nouns.Where(n => n.Singular != Accents.Strip(n.Singular) && uniqueSpellings.Contains(n.Singular)).ToArray();

        output.WriteLine($"O17 has {nouns.Length} nouns in {groups.Length} groups, {accented.Length} accented nouns and {adjectives.Length} adjectives.");
        Assert.True(nouns.Length >= 100, "Too few nouns for substitutions.");
        Assert.True(accented.Length >= 10, "Too few unambiguous accented nouns.");
        Assert.True(adjectives.Length >= 10, "Too few adjectives with distinct gender and number forms.");
        Assert.Equal(3, groups.Length); // masculine, feminine with la, feminine with el
        Assert.All(groups, static group => Assert.True(group.Length >= 2));

        Gen.ULong.Sample(
            (ulong seed) =>
            {
                var rng = new SeededRng(seed);
                var (noun, otherNoun) = Pair(rng, rng.Pick(groups));
                var (adjective, otherAdjective) = Pair(rng, adjectives);
                var verb = rng.Pick(LexiconCatalog.LikingVerbs);
                var pronoun = rng.Pick(LexiconCatalog.DativePronouns);
                var singular = Harness.Morphology.Conjugate(verb, "3", LexiconSchema.Singular, LexiconSchema.Present)!;
                var plural = Harness.Morphology.Conjugate(verb, "3", LexiconSchema.Plural, LexiconSchema.Present)!;
                var expected = new ErrorTag(ErrorTags.ConjPerson, new TextSpan(pronoun.Length + 1, singular.Length), plural, singular);

                Check($"{pronoun} {singular} {Phrase(noun, adjective, LexiconSchema.Singular)}");
                string[] subjects =
                [
                    Phrase(noun, adjective, LexiconSchema.Plural),
                    Phrase(otherNoun, adjective, LexiconSchema.Plural),
                    Phrase(noun, otherAdjective, LexiconSchema.Plural),
                ];
                foreach (var subject in subjects)
                {
                    Check($"{pronoun} {plural} {subject}");
                    Check($"{pronoun} {singular} {subject}", expected);
                }

                CheckAccent($"{pronoun} {singular}", rng.Pick(accented), adjective);
            },
            writeLine: output.WriteLine,
            iter: FuzzOptions.Iterations(FuzzOptions.GrammarVar, FuzzOptions.GrammarDefault),
            threads: 1);
    }

    private static void CheckAccent(string prefix, NounLexeme noun, string adjective)
    {
        var original = $"{prefix} {Phrase(noun, adjective, LexiconSchema.Singular)}";
        var typed = $"{prefix} {Phrase(noun, adjective, LexiconSchema.Singular, stripAccent: true)}";
        var before = Check(original);
        var after = Check(typed);
        if (original == typed || before.Words![3].Reading?.Lemma != noun.Lemma
            || !before.Words.Select(w => w.Reading).SequenceEqual(after.Words!.Select(w => w.Reading)))
        {
            throw Determinism.Fail(Oracle, "Expected identical readings with and without the noun accent.", new { original, typed, before.Words, Changed = after.Words });
        }
    }

    private static bool IsUniqueForm(string form, string lemma, string pos, string gender, string number)
    {
        return Harness.Lexicon.Lookup(form) is [var reading] && reading.Lemma == lemma && reading.Pos == pos && reading.Gender == gender && reading.Number == number;
    }

    private static bool HasDistinctForms(string adjective)
    {
        foreach (var gender in new[] { LexiconSchema.Masculine, LexiconSchema.Feminine })
        {
            foreach (var number in new[] { LexiconSchema.Singular, LexiconSchema.Plural })
            {
                var form = Harness.Morphology.AgreeAdjective(adjective, gender, number);
                if (!IsUniqueForm(form, adjective, LexiconSchema.Adjective, gender, number))
                {
                    return false;
                }
            }
        }

        return true;
    }

    private static (T First, T Second) Pair<T>(SeededRng rng, T[] options)
    {
        var first = rng.NextInt(options.Length);
        var second = rng.NextInt(options.Length - 1);
        return (options[first], options[second >= first ? second + 1 : second]);
    }

    private static string Phrase(NounLexeme noun, string adjective, string number, bool stripAccent = false)
    {
        var article = Harness.Morphology.Article(Definiteness.Definite, noun.Gender, number, noun.Lemma);
        var head = Harness.Morphology.InflectNoun(noun.Lemma, number);
        var modifier = Harness.Morphology.AgreeAdjective(adjective, noun.Gender, number);
        return $"{article} {(stripAccent ? Accents.Strip(head) : head)} {modifier}";
    }

    private static AnalysisResult Check(string sentence, ErrorTag? expected = null)
    {
        var normalized = SpanishTextNormalizer.Normalize(sentence, NormalizationOptions.Analysis);
        var result = Harness.Analyzer.Analyze(normalized, []);
        if (expected is null ? result.Errors.Count != 0 : result.Errors is not [var error] || error != expected)
        {
            throw Determinism.Fail(Oracle, $"Unexpected feedback for «{sentence}».", new { sentence, expected, result.Errors });
        }

        return result;
    }
}
