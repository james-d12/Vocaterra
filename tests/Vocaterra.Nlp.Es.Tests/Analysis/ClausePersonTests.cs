namespace Vocaterra.Nlp.Es.Tests.Analysis;

using Vocaterra.Nlp.Core.Taxonomy;
using Vocaterra.Nlp.Language.Analysis;
using Vocaterra.Nlp.Language.Normalization;

/// <summary>
/// M105: the person of each clause of a line of several. A second-person verb with no subject of its own beside a first-person clause is a person error
/// (<c>quieres comprar pan, pero no tengo monedas</c>), as <c>yo quieres pan</c> is; a clause put to the listener, one with its own subject and one a subordinator opens are not.
/// </summary>
public class ClausePersonTests
{
    private static readonly LinguisticAnalyzer Analyzer = new(TestSupport.Bundle.Lexicon, SpanishLanguagePack.Instance);

    private static readonly NormalizationOptions Options = new(ConvertIndefiniteArticles: false, CaptureBreaks: true);

    private static string Person(string line)
    {
        var result = Analyzer.Analyze(SpanishTextNormalizer.Normalize(line, Options));
        return string.Join(',', result.Errors.Where(static e => e.Tag == ErrorTags.ConjPerson).Select(static e => $"{e.Actual}>{e.Expected}"));
    }

    [Theory]
    [InlineData("quieres comprar pan, pero no tengo monedas", "quieres>quiero")]
    [InlineData("Quieres comprar pan, pero no tengo monedas.", "quieres>quiero")]
    [InlineData("quieres comprar pan pero no tengo monedas", "quieres>quiero")]
    [InlineData("quiero comprar pan, pero no tienes monedas", "tienes>tengo")]
    [InlineData("quiero comprar pan, pero no tienes monedas.", "tienes>tengo")]
    [InlineData("quiero pan y tienes agua", "tienes>tengo")]
    [InlineData("tienes agua y quiero pan", "tienes>tengo")]
    [InlineData("yo quieres pan y tengo agua", "quieres>quiero")]
    [InlineData("yo quiero pan y quieres agua", "quieres>quiero")]
    public void ASecondPersonVerbBesideAFirstPersonClauseIsAPersonError(string line, string expected)
    {
        Assert.Equal(expected, Person(line));
    }

    [Theory]
    [InlineData("quiero comprar pan, pero no tengo monedas")]
    [InlineData("quiero comprar pan pero no tengo monedas")]
    [InlineData("tengo agua y quiero pan")]
    [InlineData("¿tienes agua? quiero pan")]
    [InlineData("¿Tienes agua? Quiero pan.")]
    [InlineData("tengo pan, ¿tienes agua?")]
    [InlineData("quiero pan, ¿y tú?")]
    [InlineData("quiero pan y tú tienes agua")]
    [InlineData("quiero pan y tienes tú agua")]
    [InlineData("quiero pan, pero tú no tienes monedas")]
    [InlineData("quiero que tengas pan")]
    [InlineData("quiero pan porque tienes agua")]
    [InlineData("quiero saber cuánto tienes")]
    [InlineData("quiero pan, compra pan")]
    [InlineData("quiero pan, ten agua")]
    [InlineData("comes pan o yo como fruta")]
    [InlineData("como te llamas")]
    [InlineData("abusáis, lata, objeto, por, favor")]
    [InlineData("proceso rayas tina por favor")]
    [InlineData("alertas, pesado, borro")]
    public void ACorrectLineHasNoPersonError(string line)
    {
        Assert.Equal(string.Empty, Person(line));
    }

    [Theory]
    [InlineData("quieres agua")]
    [InlineData("quieres comprar pan")]
    [InlineData("tienes pan y quieres agua")]
    [InlineData("¿quieres agua?")]
    [InlineData("quiero agua")]
    public void ALineWithNoFirstPersonClauseIsReadAsBefore(string line)
    {
        Assert.Equal(string.Empty, Person(line));
    }

    [Theory]
    [InlineData("yo quieres agua", "quieres>quiero")]
    [InlineData("yo quieres comprar pan", "quieres>quiero")]
    [InlineData("tú quiero agua", "quiero>quieres")]
    public void AOneClauseLineIsCheckedAsBefore(string line, string expected)
    {
        Assert.Equal(expected, Person(line));
    }

    [Fact]
    public void AWordWithAPersonErrorAlreadyGetsNoSecond()
    {
        Assert.Equal("quieres>quiero", Person("yo quieres pan y tengo agua"));
    }
}
