using CsCheck;
using Vocaterra.Nlp.Core.Determinism;
using Vocaterra.Nlp.Core.Taxonomy;
using Vocaterra.Nlp.Es.Analysis;
using Vocaterra.Nlp.Fuzzing.Tests.Generation;
using Vocaterra.Nlp.Fuzzing.Tests.Oracles;
using Vocaterra.Nlp.Language.Lexicon;
using Vocaterra.Nlp.Language.Normalization;
using Vocaterra.Nlp.Response.Templates;
using Xunit.Abstractions;

namespace Vocaterra.Nlp.Fuzzing.Tests;

/// <summary>
/// O3p (M141, DY02, the diary): the present perfect. The sentence generator of O3 draws sentences from the game's grammars, none of which holds a perfect, so this oracle
/// draws its own from the lexicon: a subject, a time marker of the pack's table (<see cref="SpanishTimeMarkers"/>) or none, the present of <c>haber</c> and the participle of
/// a lexicon verb (<c>MorphologyGenerator.PastParticiple</c>). It states the contract of the checks independently of the checker's code: a perfect with no marker or a present marker
/// (<c>hoy</c>, <c>esta mañana</c>, <c>esta semana</c>, <c>este año</c>, <c>ya</c>, <c>todavía no</c>) analyzes clean; with a past marker it is one <c>conj.tense</c> whose expected form is
/// the preterite of the same person, with a future marker one whose expected form is <c>ir a</c> and the infinitive; a finite verb after the auxiliary expects the participle, the regular
/// participle of a verb with an irregular one is <c>conj.irregular</c> with the irregular one expected, and the wrong person of <c>haber</c> after a pronoun is <c>conj.person</c> with the
/// right one. Every recast then closes the loop: it re-analyzes clean. A verb the checks cannot be held to (a participle that is also a lexicon word the resolver may read otherwise)
/// is counted, never silently skipped, and the counts are bounded.
/// </summary>
public sealed class PresentPerfectFuzzTests(ITestOutputHelper output)
{
    private const string Oracle = "O3p";

    private static readonly NormalizationOptions Permissive = new(ConvertIndefiniteArticles: true);

    private static readonly PipelineHarness Harness = PipelineHarness.Shared;

    // The subjects with the person and number they take, as they stand before the auxiliary.
    private static readonly (string? Pronoun, string Person, string Number)[] Subjects =
    [
        (null, "1", "sg"), (null, "3", "sg"), ("yo", "1", "sg"), ("tú", "2", "sg"), ("él", "3", "sg"), ("ella", "3", "sg"), ("usted", "3", "sg"),
        ("nosotros", "1", "pl"), ("ellos", "3", "pl"), ("ellas", "3", "pl"), ("ustedes", "3", "pl"),
    ];

    private static readonly string?[] PresentMarkers = [null, "hoy", "esta mañana", "esta semana", "este año", "ya", "todavía no", "ahora"];

    private static readonly string[] PastMarkers = ["ayer", "anoche", "anteayer", "la semana pasada", "el año pasado", "el mes pasado"];

    private static readonly string[] FutureMarkers = ["mañana", "pasado mañana", "la próxima semana", "el próximo año", "la semana que viene"];

    private static readonly string[] WrongAuxiliaries = ["he", "has", "ha", "hemos", "han"];

    [Fact]
    public void ThePresentPerfectIsCleanWithItsMarkers_AndFlaggedAsNamedWithTheOthers()
    {
        var diagnostics = new FuzzDiagnostics();
        var verbs = Harness.Words.Verbs
            .Where(static v => v.Lemma != "haber" && Harness.Morphology.PastParticiple(v.Lemma) is not null)
            .Select(static v => v.Lemma)
            .ToList();
        Assert.True(verbs.Count >= 50, $"Only {verbs.Count} verbs have a participle.");
        var iterations = FuzzOptions.Iterations(FuzzOptions.GrammarVar, FuzzOptions.GrammarDefault);

        Gen.UInt[1, 1_000_000].Sample(
            (uint number) =>
            {
                var rng = new SeededRng(number);
                var lemma = rng.Pick(verbs);
                var participle = Harness.Morphology.PastParticiple(lemma)!;
                var (pronoun, person, grammaticalNumber) = rng.Pick(Subjects);
                var auxiliary = Harness.Morphology.Conjugate("haber", person, grammaticalNumber, LexiconSchema.Present)!;
                var perfect = $"{auxiliary} {participle}";
                var context = $"lemma={lemma} subject={pronoun ?? "-"} person={person}{grammaticalNumber} seed={number}";

                // A participle the lexicon also has as another word, or that the analyzer reads as an unknown word, is no case the contract can be held to; count it.
                if (!Harness.Morphology.TryGetParticiple(participle, out var read) || read.Lemma != lemma || read.Regularized)
                {
                    diagnostics.Count("excused:participle-not-read-back");
                    return;
                }

                string Sentence(string? marker, string? subject = null, string? text = null)
                {
                    return string.Join(' ', new[] { marker, subject ?? pronoun, text ?? perfect }.Where(static s => !string.IsNullOrEmpty(s)));
                }

                // No marker or a present marker: clean, and the participle is the verb of the lemma in the words.
                var present = rng.Pick(PresentMarkers);
                var clean = Sentence(present);
                var analysis = Analyze(clean);
                if (analysis.Errors.Count > 0)
                {
                    throw Determinism.Fail(Oracle, $"'{clean}' is correct but gives {Describe(analysis.Errors)}.", context);
                }

                var words = analysis.Words!;
                var auxiliaryIndex = words.ToList().FindIndex(w => w.Token.Text == auxiliary);
                if (words[auxiliaryIndex].Reading is not { Tense: LexiconSchema.PresentPerfect } reported
                    || reported.Lemma != lemma || reported.Person != person || reported.Number != grammaticalNumber
                    || words[auxiliaryIndex + 1].Reading is not { VerbForm: LexiconSchema.Participle, Person: null, Tense: null } second || second.Lemma != lemma)
                {
                    throw Determinism.Fail(Oracle, $"'{clean}' is not reported as one verb in the perfect: {words[auxiliaryIndex].Reading}, {words[auxiliaryIndex + 1].Reading}.", context);
                }

                diagnostics.Count("perfect:clean");
                diagnostics.Count($"perfect:person-{person}{grammaticalNumber}");

                // A past marker: one conj.tense, the preterite of the same person expected, the pair as actual.
                var past = rng.Pick(PastMarkers);
                var preterite = Harness.Morphology.Conjugate(lemma, person, grammaticalNumber, LexiconSchema.Preterite);
                var pastSentence = Sentence(past);
                ExpectOne(pastSentence, ErrorTags.ConjTense, preterite, perfect, context, diagnostics, "perfect:past-marker");

                // A future marker: one conj.tense, ir a and the infinitive expected.
                var future = rng.Pick(FutureMarkers);
                var goer = Harness.Morphology.Conjugate("ir", person, grammaticalNumber, LexiconSchema.Present);
                ExpectOne(Sentence(future), ErrorTags.ConjTense, $"{goer} a {lemma}", perfect, context, diagnostics, "perfect:future-marker");

                // A finite verb after the auxiliary: the participle expected.
                // (a form of two verbs, fui of ser and ir, expects the participle of the one the analyzer reads; a form that is also a noun is no verb after the auxiliary)
                if (Harness.Morphology.Conjugate(lemma, person, grammaticalNumber, LexiconSchema.Preterite) is { } finite && Harness.Lexicon.Lookup(finite).All(r => r.Pos == LexiconSchema.Verb && r.Lemma == lemma))
                {
                    ExpectOne(Sentence(present, text: $"{auxiliary} {finite}"), ErrorTags.ConjTense, participle, finite, context, diagnostics, "perfect:finite-after-auxiliary");
                }

                // The wrong person of the auxiliary after a pronoun: the right one expected.
                if (pronoun is not null)
                {
                    var wrong = rng.Pick(WrongAuxiliaries.Where(w => w != auxiliary).ToList());
                    ExpectOne(Sentence(present, text: $"{wrong} {participle}"), ErrorTags.ConjPerson, auxiliary, wrong, context, diagnostics, "perfect:wrong-person");
                }

                // The regular participle of a verb with an irregular one: conj.irregular, the irregular participle expected.
                var regular = RegularParticiple(lemma);
                if (regular is not null && Accents.Strip(regular) != Accents.Strip(participle) && !Harness.Lexicon.Lookup(regular).Any())
                {
                    ExpectOne(Sentence(present, text: $"{auxiliary} {regular}"), ErrorTags.ConjIrregular, participle, regular, context, diagnostics, "perfect:regularized-participle");
                }
            },
            writeLine: output.WriteLine,
            iter: iterations,
            threads: 1);

        output.WriteLine("Present perfect diagnostics:\n" + diagnostics.Report());
        Assert.True(diagnostics.Get("perfect:clean") >= iterations * 9 / 10, $"Only {diagnostics.Get("perfect:clean")} of {iterations} perfects were read back.\n{diagnostics.Report()}");
        foreach (var key in new[] { "past-marker", "future-marker", "finite-after-auxiliary", "wrong-person", "regularized-participle" })
        {
            Assert.True(diagnostics.Get($"perfect:{key}") >= 20, $"The perfect oracle reached {key} fewer than 20 times.\n{diagnostics.Report()}");
        }
    }

    // The regular participle of an -ar, -er or -ir verb as a learner would regularize it (abrido, hacido, escribido), or null.
    private static string? RegularParticiple(string lemma)
    {
        var stem = lemma[..^2];
        return lemma.EndsWith("ar", StringComparison.Ordinal) ? stem + "ado"
            : lemma.EndsWith("er", StringComparison.Ordinal) || lemma.EndsWith("ir", StringComparison.Ordinal) ? stem + "ido"
            : null;
    }

    private static Vocaterra.Nlp.Core.Stages.AnalysisResult Analyze(string sentence)
    {
        return Harness.Analyzer.Analyze(PipelineHarness.Normalize(sentence), []);
    }

    private static string Describe(IEnumerable<Vocaterra.Nlp.Core.Verdicts.ErrorTag> errors)
    {
        return string.Join("; ", errors.Select(static e => $"{e.Tag}@{e.Span.Start}+{e.Span.Length} expected '{e.Expected}' actual '{e.Actual}'"));
    }

    // The sentence has exactly one error, with this tag, expected form and actual text; and the recast of it analyzes clean.
    private static void ExpectOne(string sentence, string tag, string? expected, string actual, string context, FuzzDiagnostics diagnostics, string counter)
    {
        var normalized = PipelineHarness.Normalize(sentence);
        var analysis = Harness.Analyzer.Analyze(normalized, []);
        var errors = analysis.Errors.Where(static e => !ErrorTags.IsPronunciation(e.Tag)).ToList();
        if (errors.Count != 1 || errors[0].Tag != tag || errors[0].Expected != expected || errors[0].Actual != actual)
        {
            throw Determinism.Fail(Oracle, $"'{sentence}' should give exactly {tag} expected '{expected}' actual '{actual}', and gives: {Describe(errors)}.", context);
        }

        var recast = RecastBuilder.Build(normalized, analysis, SpanishLexicon.Empty, SpanishLanguagePack.Instance);
        var again = Harness.Analyzer.Analyze(PipelineHarness.Normalize(recast), []);
        if (again.Errors.Count > 0)
        {
            throw Determinism.Fail(Oracle, $"The recast '{recast}' of '{sentence}' still has errors: {Describe(again.Errors)}.", context);
        }

        _ = SpanishTextNormalizer.Normalize(recast, Permissive);
        diagnostics.Count(counter);
    }
}
