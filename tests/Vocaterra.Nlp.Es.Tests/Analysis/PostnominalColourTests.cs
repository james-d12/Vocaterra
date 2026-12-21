namespace Vocaterra.Nlp.Es.Tests.Analysis;

using Vocaterra.Nlp.Language.Analysis;
using Vocaterra.Nlp.Language.Lexicon;
using Vocaterra.Nlp.Language.Normalization;
using Vocaterra.Nlp.Language.SlotGrammar;

/// <summary>On the full lexicon, the noun reading of a colour such as «roja» can hide an adjective number error.</summary>
public class PostnominalColourTests
{
    private static readonly LinguisticAnalyzer Analyzer = new(TestSupport.Bundle.Lexicon, SpanishLanguagePack.Instance);

    private static AnalysisResult Analyze(string text, params SlotGrammar[] grammars)
    {
        return Analyzer.Analyze(SpanishTextNormalizer.Normalize(text, NormalizationOptions.Analysis), grammars);
    }

    [Theory]
    [InlineData("las espadas roja", "roja", "rojas")]
    [InlineData("la espada rojas", "rojas", "roja")]
    [InlineData("2 espadas roja", "roja", "rojas")]
    [InlineData("quiero las manzanas blanca", "blanca", "blancas")]
    [InlineData("una espada negras", "negras", "negra")]
    public void GivenAnAgreedNounPhrase_WhenTheColourHasTheWrongNumber_ThenCorrectOnlyTheColour(string text, string actual, string expected)
    {
        var result = Analyze(text);
        var span = new TextSpan(text.Length - actual.Length, actual.Length);
        Assert.Equal(new ErrorTag(ErrorTags.NounNumber, span, expected, actual), Assert.Single(result.Errors));
        Assert.Equal(LexiconSchema.Adjective, result.Words![^1].Reading?.Pos);
    }

    [Theory]
    [InlineData("las espadas rojas")]
    [InlineData("la espada roja")]
    [InlineData("una espada negra")]
    [InlineData("las espadas naranja")]
    [InlineData("las espadas rosa")]
    [InlineData("las espadas, roja")]
    [InlineData("quiero la roja")]
    [InlineData("las espadas y la roja")]
    public void GivenAnAgreedColourOrSeparateNoun_WhenAnalyzed_ThenNoCorrection(string text)
    {
        Assert.Empty(Analyze(text).Errors);
    }

    [Fact]
    public void GivenTwoNounSlots_WhenTheGrammarBindsTheColourAsANoun_ThenKeepTheBinding()
    {
        var result = Analyze("las espadas roja", SlotGrammar.Parse("[ART] [NOUN:item] [NOUN:other]"));
        Assert.NotNull(result.MatchedGrammarId);
        Assert.Equal(LexiconSchema.Noun, result.Words![^1].Reading?.Pos);
        Assert.Empty(result.Errors);
    }
}
