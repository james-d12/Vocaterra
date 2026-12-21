using Vocaterra.Nlp.Language.Analysis;
using Vocaterra.Nlp.Language.Normalization;

namespace Vocaterra.Nlp.Es.Tests.Analysis;

/// <summary>Food objects, comparisons and approximate quantities after ambiguous Spanish modal complements.</summary>
public class AmbiguousModalTests
{
    [Theory]
    [InlineData("Quiero como pescado con pan.")]
    [InlineData("Necesito como fruta.")]
    [InlineData("Puedo como pan.")]
    [InlineData("Quiero como manzanas.")]
    public void GivenAFoodObject_WhenComoFollowsAModal_ThenSuggestTheInfinitive(string sentence)
    {
        var bundle = GameBundleLocator.Bundle;
        var analyzer = new LinguisticAnalyzer(bundle.Lexicon, bundle.LanguageMorphology, bundle.Language, bundle.AnalysisRules);
        var text = SpanishTextNormalizer.Normalize(sentence, NormalizationOptions.Analysis);
        var error = Assert.Single(analyzer.Analyze(text).Errors);
        Assert.Equal(new ErrorTag(ErrorTags.ConjTense, text.Tokens[1].Span, "comer", "como"), error);
        var corrected = sentence.Replace("como", "comer", StringComparison.Ordinal);
        Assert.Empty(analyzer.Analyze(SpanishTextNormalizer.Normalize(corrected, NormalizationOptions.Analysis)).Errors);
    }

    [Theory]
    [InlineData("Quiero como dos panes.")]
    [InlineData("Necesito como tres manzanas.")]
    [InlineData("Quiero como postre fruta.")]
    [InlineData("Te quiero como a un hermano.")]
    [InlineData("Lo necesito como el aire.")]
    [InlineData("Quiero pescado con pan.")]
    [InlineData("Cuando quiero, como pan.")]
    [InlineData("Yo como pan.")]
    public void GivenAnotherReading_WhenComoIsNotAModalComplement_ThenGiveNoCorrection(string sentence)
    {
        var bundle = GameBundleLocator.Bundle;
        var analyzer = new LinguisticAnalyzer(bundle.Lexicon, bundle.LanguageMorphology, bundle.Language, bundle.AnalysisRules);
        Assert.Empty(analyzer.Analyze(SpanishTextNormalizer.Normalize(sentence, NormalizationOptions.Analysis)).Errors);
    }
}
