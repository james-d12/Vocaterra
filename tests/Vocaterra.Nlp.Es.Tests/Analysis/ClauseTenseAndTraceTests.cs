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
    [InlineData("quiero agua porque ayer trabajé")]
    [InlineData("hoy tengo hambre, pero ayer comí pan")]
    [InlineData("hoy tengo hambre pero ayer comí pan")]
    [InlineData("ayer comí pan. tengo hambre.")]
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
    [InlineData("ayer nosotros tenemos pan y agua pero no tengo monedas", "tuvimos")]
    public void PastTimeStillFlagsPresentVerbsInTheSameOrCoordinatedClause(string sentence, string expected)
    {
        var result = Analyze(sentence);

        var tense = Assert.Single(result.Errors, static e => e.Tag == ErrorTags.ConjTense);
        Assert.Equal(expected, tense.Expected);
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
}
