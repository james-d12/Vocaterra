using Vocaterra.Nlp.Core.Stages;
using Vocaterra.Nlp.Core.Taxonomy;
using Vocaterra.Nlp.Core.Verdicts;
using Vocaterra.Nlp.Language.Analysis;
using Vocaterra.Nlp.Language.Lexicon;
using Vocaterra.Nlp.Language.Morphology;
using Vocaterra.Nlp.Language.Normalization;
using Xunit.Abstractions;

namespace Vocaterra.Nlp.Content.Tests;

/// <summary>Introduce one agreement mistake in a real answer and require its prompt to correct exactly the changed word.</summary>
[Trait(TestSpeed.Trait, TestSpeed.Slow)]
public class AnswerMutationTests(ITestOutputHelper output)
{
    [Fact]
    public void GivenAuthoredAnswers_WhenOneAgreementChanges_ThenThePromptRestoresTheOriginalWord()
    {
        var bundle = TestSupport.Bundle;
        var analyzer = new LinguisticAnalyzer(bundle.Lexicon, bundle.LanguageMorphology, bundle.Language, bundle.AnalysisRules);
        var grader = new TextGrader(bundle);
        var examples = new HashSet<(string Tag, string Text)>();
        var failures = new List<string>();
        var graded = 0;
        foreach (var prompt in bundle.Prompts.Values.OrderBy(static p => p.PromptId, StringComparer.Ordinal))
        {
            var grammars = PromptGrammars.For(bundle.Intents, prompt);
            var names = NameFallbacks.For(prompt);
            var answers = bundle.AnswerSets[prompt.AnswerSetId].Answers;
            foreach (var raw in answers.SelectMany(static a => a.Aliases.Prepend(a.Canonical)).Distinct(StringComparer.Ordinal))
            {
                var normalized = bundle.Language.Normalizer.Normalize(raw, NormalizationOptions.Analysis);
                // A normalized string has lost punctuation. Keep only answers that can be graded again without losing clause boundaries.
                if (normalized.Tokens.Count < 2 || normalized.Breaks is not null || normalized.Questions is not null)
                {
                    continue;
                }

                var analysis = analyzer.Analyze(normalized, grammars, names);
                foreach (var (token, slip, tag) in Mutations(analysis, bundle.LanguageMorphology))
                {
                    var text = normalized.Text[..token.Span.Start] + slip + normalized.Text[token.Span.End..];
                    var expected = new ErrorTag(tag, new TextSpan(token.Span.Start, slip.Length), token.Text, slip);
                    var errors = grader.Grade(text, prompt).Errors;
                    graded++;
                    examples.Add((tag, text));
                    if (errors.Count != 1 || errors[0] != expected)
                    {
                        failures.Add($"[{prompt.PromptId}] «{text}» from «{raw}» expected {expected}, got [{string.Join(", ", errors)}]");
                    }
                }
            }
        }

        // Count distinct mutations so reusing the same answer set at more prompts cannot mask lost coverage.
        var person = examples.Count(static e => e.Tag == ErrorTags.ConjPerson);
        var number = examples.Count(static e => e.Tag == ErrorTags.NounNumber);
        var gender = examples.Count(static e => e.Tag == ErrorTags.GenderAgree);
        output.WriteLine($"Graded {graded} prompt mutations. Distinct sentences by error: person {person}, number {number}, gender {gender}.");
        Assert.True(failures.Count == 0, $"{failures.Count} of {graded} mutations failed.\n" + string.Join("\n", failures.Take(25)));
        Assert.True(person >= 85 && number >= 60 && gender >= 360, $"Coverage fell to person {person}, number {number}, gender {gender}.");
    }

    // The analyzer selects a site on the clean line only. The authored token is the expected repair, even for an alias.
    private static IEnumerable<(Token Token, string Slip, string Tag)> Mutations(AnalysisResult analysis, IMorphology morphology)
    {
        var words = analysis.Words!;
        for (var i = 1; i < words.Count; i++)
        {
            var left = words[i - 1];
            var word = words[i];
            if (i == 1 && left.Token.Text is "yo" or "tú" or "él" or "ella"
                && word.Reading is { Pos: LexiconSchema.Verb, Number: LexiconSchema.Singular, Mood: LexiconSchema.Indicative } verb
                && verb.Tense is LexiconSchema.Present or LexiconSchema.Preterite or LexiconSchema.Future)
            {
                // An explicit subject rules out an ordinary change of speaker. Use tú for yo/él/ella and yo for tú.
                var person = left.Token.Text == "tú" ? "1" : "2";
                var slip = morphology.Conjugate(verb.Lemma, person, LexiconSchema.Singular, verb.Tense);
                Assert.NotNull(slip);
                Assert.NotEqual(word.Token.Text, slip);
                yield return (word.Token, slip, ErrorTags.ConjPerson);
            }

            if (word.Reading is not { Pos: LexiconSchema.Noun } noun)
            {
                continue;
            }

            if (left.Reading is { Pos: LexiconSchema.Numeral, Number: LexiconSchema.Plural } && noun.Number == LexiconSchema.Plural)
            {
                // Singularize the written plural to retain gender when both forms share a lemma.
                var singular = morphology.Singularize(word.Token.Text);
                if (singular != word.Token.Text)
                {
                    yield return (word.Token, singular, ErrorTags.NounNumber);
                }
            }

            // Both articles can be valid for a common-gender noun, e.g. el/la estudiante. Un and una can be read as numerals.
            if (left.Reading?.Pos is LexiconSchema.Article or LexiconSchema.Numeral
                && noun.Gender is not null
                && !analysis.Tokens[i].Readings.Any(r => r.Pos == LexiconSchema.Noun && r.Gender != noun.Gender))
            {
                var article = left.Token.Text switch
                {
                    "el" => "la",
                    "la" => "el",
                    "los" => "las",
                    "las" => "los",
                    "un" => "una",
                    "una" => "un",
                    "unos" => "unas",
                    "unas" => "unos",
                    _ => null,
                };
                if (article is not null)
                {
                    yield return (left.Token, article, ErrorTags.GenderAgree);
                }
            }
        }
    }
}
