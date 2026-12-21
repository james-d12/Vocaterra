using Vocaterra.Nlp.Language.Analysis;
using Vocaterra.Nlp.Language.Lexicon;
using Vocaterra.Nlp.Language.Normalization;
using Vocaterra.Nlp.Language.SlotGrammar;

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
    [InlineData("cuando puedo como pan")]
    [InlineData("si quieres como pescado")]
    [InlineData("Quiero como fruta una manzana.")]
    public void GivenAnotherReading_WhenComoIsNotAModalComplement_ThenGiveNoCorrection(string sentence)
    {
        var bundle = GameBundleLocator.Bundle;
        var analyzer = new LinguisticAnalyzer(bundle.Lexicon, bundle.LanguageMorphology, bundle.Language, bundle.AnalysisRules);
        Assert.Empty(analyzer.Analyze(SpanishTextNormalizer.Normalize(sentence, NormalizationOptions.Analysis)).Errors);
    }

    [Fact]
    public void GivenAnExplicitConjunction_WhenFoodFollowsComo_ThenPreserveTheGrammarBinding()
    {
        var bundle = GameBundleLocator.Bundle;
        var analyzer = new LinguisticAnalyzer(bundle.Lexicon, bundle.LanguageMorphology, bundle.Language, bundle.AnalysisRules);
        var text = SpanishTextNormalizer.Normalize("quiero como pescado", NormalizationOptions.Analysis);
        var result = analyzer.Analyze(text, [SlotGrammar.Parse("[VERB:querer] [CONJ] [NOUN:item]")]);
        Assert.NotNull(result.MatchedGrammarId);
        Assert.Equal(LexiconSchema.Conjunction, result.Words![1].Reading?.Pos);
        Assert.Empty(result.Errors);
    }
}
