namespace Vocaterra.Nlp.Es.Tests.Analysis;

using Vocaterra.Nlp.Core.Taxonomy;

/// <summary>M113: two subjects joined by «y» or «e» take the place of the implicit subject pronoun of every grammar, so the names are not the line's items.</summary>
public class CompoundSubjectGrammarTests
{
    private const string Pattern = "[VERB:tener] [NUM:qty] [NOUN:item]";

    [Theory]
    [InlineData("tengo dos espadas")]
    [InlineData("yo tengo dos espadas")]
    [InlineData("ana y yo tenemos dos espadas")]
    [InlineData("tú y yo tenemos dos espadas")]
    [InlineData("ana y tbqz tenemos dos espadas")]
    [InlineData("hola ana y tbqz tenemos dos espadas")]
    public void TwoSubjectsBeforeTheVerbAreNoSlotAndNoUnknownWord(string line)
    {
        var analysis = Fixtures.Analyze(line, Pattern);

        Assert.NotNull(analysis.MatchedGrammarId);
        Assert.Equal("qty=2,item=espada", string.Join(",", analysis.Slots.Select(s => $"{s.Name}={s.Value}")));
        Assert.DoesNotContain(analysis.Errors, static e => e.Tag == ErrorTags.VocabUnknown);
    }

    [Theory]
    [InlineData("tengo ana y tbqz")]
    [InlineData("ana y tengo dos espadas")]
    [InlineData("tengo y ana dos espadas")]
    public void ASubjectAnywhereButBeforeTheVerbAndWithoutItsPartnerIsNotOne(string line) =>
        Assert.Null(Fixtures.Analyze(line, Pattern).MatchedGrammarId);
}
