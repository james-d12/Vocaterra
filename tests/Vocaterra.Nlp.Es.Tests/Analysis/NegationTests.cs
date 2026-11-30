namespace Vocaterra.Nlp.Es.Tests.Analysis;

using Vocaterra.Nlp.Language.Analysis;
using Vocaterra.Nlp.Language.Normalization;

/// <summary>
/// Z01b (core M103): which clauses of a line are negated. A clause is a finite verb; it is negated when a negation word stands right before it, clitics between. The
/// typed text's breaks (a comma after a leading <c>no</c>) make that <c>no</c> an answer. Runs on the bundle's lexicon through the Spanish normalizer, as the pipeline does.
/// </summary>
public class NegationTests
{
    private static readonly LinguisticAnalyzer Analyzer = new(TestSupport.Bundle.Lexicon, SpanishLanguagePack.Instance);

    private static readonly NormalizationOptions Options = new(ConvertIndefiniteArticles: false, CaptureBreaks: true);

    private static string Read(string line)
    {
        var result = Analyzer.Analyze(SpanishTextNormalizer.Normalize(line, Options));
        return (result.Negated ? "negated" : "plain") + (result.ClauseNegation is { } clauses ? " " + string.Join(',', clauses.Select(static c => c ? "neg" : "pos")) : string.Empty);
    }

    [Theory]
    [InlineData("no tengo pan")]
    [InlineData("no quiero agua")]
    [InlineData("no necesito madera")]
    [InlineData("no es agua")]
    [InlineData("la manzana no es roja")]
    [InlineData("no me gusta el pan")]
    [InlineData("no te llamas pedro")]
    [InlineData("no lo sé")]
    [InlineData("no puedo ir")]
    [InlineData("no voy a comprar pan")]
    [InlineData("no tengo que ir")]
    [InlineData("yo no tengo agua")]
    [InlineData("nunca tengo pan")]
    [InlineData("yo tampoco quiero agua")]
    [InlineData("no no tengo agua")]
    [InlineData("no, no tengo agua")]
    [InlineData("No, no tengo agua.")]
    [InlineData("no tengo madera")]
    public void ANegationWordBeforeTheFiniteVerbNegatesTheLine(string line)
    {
        Assert.Equal("negated", Read(line));
    }

    [Theory]
    [InlineData("tengo pan")]
    [InlineData("quiero agua")]
    [InlineData("es agua")]
    [InlineData("me gusta el pan")]
    [InlineData("voy a comprar pan")]
    [InlineData("la manzana es roja")]
    [InlineData("hola")]
    public void AnAffirmativeLineIsNotNegated(string line)
    {
        Assert.Equal("plain", Read(line));
    }

    [Theory]
    [InlineData("no")]
    [InlineData("no gracias")]
    [InlineData("no, gracias")]
    [InlineData("gracias, no")]
    public void AnAnswerParticleWithNoVerbNegatesNothing(string line)
    {
        Assert.Equal("plain", Read(line));
    }

    [Theory]
    [InlineData("tengo madera pero no tengo agua", "negated pos,neg")]
    [InlineData("no tengo madera pero tengo agua", "negated neg,pos")]
    [InlineData("no tengo madera ni agua", "negated")]
    [InlineData("no tengo madera pero no tengo agua", "negated neg,neg")]
    [InlineData("tengo madera y tengo agua", "plain pos,pos")]
    [InlineData("tengo madera, pero no tengo agua", "negated pos,neg")]
    [InlineData("quiero pan pero no puedo comprar pan", "negated pos,neg")]
    public void ALineOfTwoClausesReportsEachClause(string line, string expected)
    {
        Assert.Equal(expected, Read(line));
    }

    [Theory]
    [InlineData("No, tengo madera.", "plain")]
    [InlineData("no, tengo madera", "plain")]
    [InlineData("No. Tengo madera.", "plain")]
    [InlineData("¡No! Es agua.", "plain")]
    [InlineData("No, es madera", "plain")]
    [InlineData("No tengo madera.", "negated")]
    [InlineData("No tengo madera, tengo agua.", "negated neg,pos")]
    public void ACommaOrStopAfterALeadingNoMakesItAnAnswer(string line, string expected)
    {
        Assert.Equal(expected, Read(line));
    }

    [Fact]
    public void WithoutTheBreaksTheTypedCommaIsNotSeen()
    {
        var result = Analyzer.Analyze(SpanishTextNormalizer.Normalize("No, tengo madera.", new NormalizationOptions(ConvertIndefiniteArticles: false)));

        Assert.True(result.Negated);
    }

    [Fact]
    public void ANameBetweenTheNoAndTheVerbIsNotAClitic()
    {
        Assert.Equal("plain", Read("no maría tiene pan"));
    }
}
