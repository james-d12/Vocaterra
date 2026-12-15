using Vocaterra.Nlp.Language.Analysis;
using Vocaterra.Nlp.Language.Lexicon;
using Vocaterra.Nlp.Language.Normalization;
using NlpLexicon = Vocaterra.Nlp.Language.Lexicon.Lexicon;
using SlotGrammarType = Vocaterra.Nlp.Language.SlotGrammar.SlotGrammar;

namespace Vocaterra.Nlp.Es.Tests.Analysis;

/// <summary>
/// M151 (nightly fuzz soak, O3, seeds <c>aAu-OotmHrma</c>, <c>9Qg5-IjKvq66</c>, <c>0l5PeV81S6h6</c>, <c>6aeBpu318Jk3</c>, <c>525DSFTpB1c4</c>; M29d's earlier finding): a name
/// the lexicon lacks that has the form of an irregular verb with its stem change left out (<c>Dole</c>, <c>More</c>, <c>Neva</c>, <c>Moro</c>) was read as that verb's
/// slip, a verb reading <c>[NAME]</c> does not take, so <c>soy Moro</c> got <c>conj.irregular</c> and no name. A name element that can bind the word does, and the slip is
/// then not reported; real slips stay.
/// </summary>
public class NameReadAsVerbSlipTests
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

    private static AnalysisResult Analyze(string sentence, string? grammar, NameFallback fallback = NameFallback.None)
    {
        var text = SpanishTextNormalizer.Normalize(sentence, NormalizationOptions.Analysis);
        return Analyzer.Value.Analyze(text, grammar is null ? [] : [SlotGrammarType.Parse(grammar)], fallback, null);
    }

    [Theory]
    [InlineData("soy Dole", "dole")]
    [InlineData("soy More", "more")]
    [InlineData("¡soy Neva!", "neva")]
    [InlineData("soy Moro", "moro")]
    [InlineData("SoY MoRo", "moro")]
    [InlineData("soy moro", "moro")]
    [InlineData("\u00A1soy Moro!", "moro")]
    public void ANameThatLooksLikeAVerbFormWithoutItsStemChange_IsTheNameTheGrammarBinds(string sentence, string name)
    {
        var result = Analyze(sentence, "soy [NAME:name]");

        Assert.Empty(result.Errors);
        Assert.Equal(name, Assert.Single(result.Slots, static s => s.Name == "name").Value);
    }

    [Theory]
    [InlineData("soy Moro")]
    [InlineData("soy moro")]
    [InlineData("soy Dole")]
    [InlineData("me llamo More")]
    public void WithoutAGrammar_TheNameFallbackReadsItAfterTheWordsThatIntroduceAName(string sentence)
    {
        var result = Analyze(sentence, null, NameFallback.Introduced);

        Assert.Empty(result.Errors);
    }

    [Fact]
    public void AWordSlotBindsTheSameWord_M29dsName()
    {
        var result = Analyze("conejos Movo", "[NOUN] [WORD:name]");

        Assert.DoesNotContain(result.Errors, static e => e.Tag == ErrorTags.ConjIrregular && e.Actual == "movo");
    }

    [Theory]
    [InlineData("yo podo ir", "puedo")]
    [InlineData("él move la mesa", "mueve")]
    [InlineData("yo dormo", "duermo")]
    [InlineData("ella quere pan", "quiere")]
    public void RealSlipsAreStillFound(string sentence, string expected)
    {
        var result = Analyze(sentence, null, NameFallback.Introduced);

        Assert.Contains(result.Errors, e => e.Tag == ErrorTags.ConjIrregular && e.Expected == expected);
    }

    [Fact]
    public void ASlipIsStillASlipWhereNoNameIsBound()
    {
        var result = Analyze("yo dormo", "soy [NAME:name]", NameFallback.None);

        Assert.Contains(result.Errors, static e => e.Tag == ErrorTags.ConjIrregular);
    }

    // The sentence of M29d's seed parses with the name as the grammar's own [VERB]: the analyzer is right, and the fuzz generator no longer draws such a name where
    // the pattern has a [VERB] element (skip name-read-as-verb-slip).
    [Fact]
    public void WhereTheGrammarHasAVerbElementTheNameMayBeThatVerbsSlip_M29d()
    {
        var result = Analyze("gemelos Movo una cuestiono por favor", "[NOUN:item] [WORD:qty]? [VERB]? [DET] [VERB]");

        Assert.Contains(result.Errors, static e => e.Tag == ErrorTags.ConjIrregular && e.Expected == "muevo");
    }
}
