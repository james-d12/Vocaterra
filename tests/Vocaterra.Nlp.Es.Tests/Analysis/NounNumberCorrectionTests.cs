using Vocaterra.Nlp.Language.Analysis;
using Vocaterra.Nlp.Language.Normalization;

namespace Vocaterra.Nlp.Es.Tests.Analysis;

/// <summary>Changing number must keep the learner's gender even when both gender forms are indexed under both lemmas.</summary>
public class NounNumberCorrectionTests
{
    // O4/O5 generated médico → médicas because the shared lemma also indexes a feminine reading of médico.
    [Theory]
    [InlineData("médico", "médicos")]
    [InlineData("médica", "médicas")]
    [InlineData("actriz", "actrices")]
    [InlineData("carácter", "caracteres")]
    public void GivenSeveralLexiconForms_WhenChangingNumber_ThenTheWrittenEndingBreaksTheTie(string singular, string plural)
    {
        var morphology = GameBundleLocator.Bundle.LanguageMorphology;
        Assert.Equal(plural, morphology.Pluralize(singular));
        Assert.Equal(singular, morphology.Singularize(plural));
    }

    [Theory]
    [InlineData("dos", "hermano", "hermanos")]
    [InlineData("dos", "hermana", "hermanas")]
    [InlineData("un", "hermanos", "hermano")]
    [InlineData("una", "hermanas", "hermana")]
    [InlineData("dos", "abuelo", "abuelos")]
    [InlineData("una", "abuelas", "abuela")]
    [InlineData("dos", "alumna", "alumnas")]
    [InlineData("una", "abogadas", "abogada")]
    [InlineData("dos", "médico", "médicos")]
    [InlineData("dos", "médica", "médicas")]
    [InlineData("una", "médicas", "médica")]
    [InlineData("una", "medicas", "médica")]
    [InlineData("un", "médicos", "médico")]
    [InlineData("dos", "nino", "niños")]
    public void GivenANumberMismatch_WhenCorrectingTheNoun_ThenGenderAndSpellingArePreserved(string determiner, string noun, string expected)
    {
        var bundle = GameBundleLocator.Bundle;
        var analyzer = new LinguisticAnalyzer(bundle.Lexicon, bundle.LanguageMorphology, bundle.Language, bundle.AnalysisRules);
        var prefix = $"tengo {determiner} ";
        var text = SpanishTextNormalizer.Normalize(prefix + noun, NormalizationOptions.Analysis);
        var error = Assert.Single(analyzer.Analyze(text).Errors);
        Assert.Equal(new ErrorTag(ErrorTags.NounNumber, text.Tokens[^1].Span, expected, noun), error);
        Assert.Empty(analyzer.Analyze(SpanishTextNormalizer.Normalize(prefix + expected, NormalizationOptions.Analysis)).Errors);
    }
}
