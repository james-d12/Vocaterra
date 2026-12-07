using Vocaterra.Nlp.Core.Determinism;
using Vocaterra.Nlp.Language.Analysis;
using Vocaterra.Nlp.Language.Lexicon;
using Vocaterra.Nlp.Language.Normalization;
using NlpLexicon = Vocaterra.Nlp.Language.Lexicon.Lexicon;

namespace Vocaterra.Nlp.Es.Tests.Analysis;

/// <summary>Tests for clause-scoped tense checking (lexical + punctuation breaks) and opt-in final-pass <see cref="AnalysisTrace"/>.</summary>
public class ClauseTenseAndTraceTests
{
    private static readonly Lazy<LinguisticAnalyzer> Analyzer = new(BuildAnalyzer);

    private static LinguisticAnalyzer BuildAnalyzer()
    {
        var folder = Path.Combine(AppContext.BaseDirectory, "content", "lexicon");
        var entries = new List<LexiconEntry>();
        foreach (var path in Directory.GetFiles(folder, "*.json").Order(StringComparer.Ordinal))
        {
            entries.AddRange(NlpLexicon.ReadFile(File.ReadAllBytes(path)).Entries);
        }

        return new LinguisticAnalyzer(SpanishLexicon.FromEntries(entries), SpanishLanguagePack.Instance);
    }

    private static AnalysisResult Analyze(string sentence, AnalysisTrace? trace = null)
    {
        var text = SpanishTextNormalizer.Normalize(sentence, NormalizationOptions.Analysis);
        return Analyzer.Value.Analyze(text, [], NameFallback.None, trace);
    }

    [Theory]
    [InlineData("ayer comí pan y ahora tengo hambre")]
    [InlineData("ayer comí pan, y ahora tengo hambre")]
    [InlineData("ayer comí pan, ahora tengo hambre")]
    [InlineData("ayer fui al mercado pero ahora no tengo dinero")]
    [InlineData("quiero agua porque ayer trabajé")]
    [InlineData("hoy tengo hambre, pero ayer comí pan")]
    [InlineData("hoy tengo hambre pero ayer comí pan")]
    [InlineData("hoy compro pan y ayer comí queso")]
    [InlineData("ayer comí pan. tengo hambre.")]
    [InlineData("ayer comí pan ¿tienes hambre?")]
    [InlineData("ayer comí pan y mañana voy al río")]
    public void MultiClauseLinesWithDifferentTimeFramesAreClean(string sentence)
    {
        var result = Analyze(sentence);

        Assert.DoesNotContain(result.Errors, static e => e.Tag == ErrorTags.ConjTense);
    }

    [Theory]
    [InlineData("ayer compro pan", "compré")]
    [InlineData("ayer, compro pan", "compré")]
    [InlineData("ayer comí pan y compro agua", "compré")]
    [InlineData("ayer fui al mercado, compro pan", "compré")]
    [InlineData("ayer fui al mercado pero no compro pan", "compré")]
    [InlineData("ayer comí pan y compro agua por la mañana", "compré")]
    [InlineData("ayer el Sr. López compra pan", "compró")]
    [InlineData("ayer compré 1.000 panes y compro agua", "compré")]
    [InlineData("ayer comí pan. mañana comí queso.", "voy a comer")]
    [InlineData("ayer comí pan y mañana comí queso", "voy a comer")]
    public void PastTimeStillFlagsPresentVerbsInTheSameOrCoordinatedClause(string sentence, string expected)
    {
        var result = Analyze(sentence);

        var tense = Assert.Single(result.Errors, static e => e.Tag == ErrorTags.ConjTense);
        Assert.Equal(expected, tense.Expected);
    }

    [Theory]
    [InlineData("compro pan y tengo hambre ayer", new[] { "compré", "tuve" })]
    [InlineData("yo compro pan y yo como queso ayer", new[] { "compré", "comí" })]
    [InlineData("ayer nosotros tenemos pan y agua pero no tengo monedas", new[] { "tuvimos", "tuve" })]
    public void PastTimeCarriesAcrossCoordinatedAndConjoinedClauses(string sentence, string[] expectedForms)
    {
        var result = Analyze(sentence);

        var actual = result.Errors.Where(static e => e.Tag == ErrorTags.ConjTense).Select(static e => e.Expected).ToArray();
        Assert.Equal(expectedForms, actual);
    }

    [Fact]
    public void AnalysisTraceRecordsFinalPassRulesWithoutChangingTheResult()
    {
        var plain = Analyze("yo tiene dos espada");
        var trace = new AnalysisTrace();
        var traced = Analyze("yo tiene dos espada", trace);

        Assert.Equal(CanonicalJson.Serialize(plain), CanonicalJson.Serialize(traced));
        Assert.Contains(trace.Events, static e => e.RuleId == "C.subject-verb");
        Assert.Contains(trace.Events, static e => e.RuleId == "C.determiner-agree");
        Assert.True(trace.Events.Count(static e => e.RuleId.StartsWith("C.", StringComparison.Ordinal)) == traced.Errors.Count);
    }

    [Theory]
    [InlineData("ayer comí pan. hoy no me gustamos los perros", "gustan")]
    [InlineData("ayer no me gustamos los perros", "gustaron")]
    public void LikingVerbTenseFollowsItsOwnClauseRatherThanAnEarlierSentence(string sentence, string expected)
    {
        var result = Analyze(sentence);

        var person = Assert.Single(result.Errors, static e => e.Tag == ErrorTags.ConjPerson);
        Assert.Equal(expected, person.Expected);
    }

    [Fact]
    public void AnalysisTraceDropsSupersededTenseErrorWhenReadAccentedVerbsResolvesIt()
    {
        var trace = new AnalysisTrace();
        var traced = Analyze("ayer compre pan", trace);

        Assert.Empty(traced.Errors);
        Assert.Contains(trace.Events, static e => e.RuleId == "R.accent-verb");
        Assert.DoesNotContain(trace.Events, static e => e.RuleId.StartsWith("C.", StringComparison.Ordinal));
    }
}
