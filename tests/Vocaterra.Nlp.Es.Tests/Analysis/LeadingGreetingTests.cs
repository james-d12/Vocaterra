namespace Vocaterra.Nlp.Es.Tests.Analysis;

using Vocaterra.Nlp.Core.Taxonomy;

/// <summary>M113: a greeting that opens a line, and the name that may follow it, are read by every grammar, so the clause after them keeps its own reading.</summary>
public class LeadingGreetingTests
{
    private const string Pattern = "[VERB:tener] [NUM:qty] [NOUN:item]";

    [Theory]
    [InlineData("tengo dos espadas")]
    [InlineData("hola tengo dos espadas")]
    [InlineData("buenos días tengo dos espadas")]
    [InlineData("buenas tardes tengo dos espadas")]
    [InlineData("buen día tengo dos espadas")]
    [InlineData("hola yo tengo dos espadas")]
    public void AGreetingBeforeTheClauseLeavesTheClausesGrammarAndSlots(string line)
    {
        var analysis = Fixtures.Analyze(line, Pattern);

        Assert.Equal(Pattern, analysis.MatchedGrammarId);
        Assert.Equal("qty=2,item=espada", string.Join(",", analysis.Slots.Select(s => $"{s.Name}={s.Value}")));
        Assert.Empty(analysis.Errors);
    }

    [Theory]
    [InlineData("hola luz tengo dos espadas")]
    [InlineData("buenas tardes luz tengo dos espadas")]
    [InlineData("buenos días amigo tengo dos espadas")]
    public void ANameAfterTheGreetingIsNotAnErrorAndNotASlot(string line)
    {
        var analysis = Fixtures.Analyze(line, Pattern);

        Assert.Equal(Pattern, analysis.MatchedGrammarId);
        Assert.Equal("qty=2,item=espada", string.Join(",", analysis.Slots.Select(s => $"{s.Name}={s.Value}")));
        Assert.DoesNotContain(analysis.Errors, static e => e.Tag == ErrorTags.VocabUnknown);
    }

    [Fact]
    public void AWordTheLexiconLacksAfterTheGreetingIsStillAnUnknownWord()
    {
        // A name nobody knows is the host's to take out (or the pack's name position); the grammar does not make it a name, so the fuzz oracle for unknown words holds.
        var analysis = Fixtures.Analyze("hola tbqz tengo dos espadas", Pattern);

        Assert.Null(analysis.MatchedGrammarId);
        Assert.Contains(analysis.Errors, static e => e.Tag == ErrorTags.VocabUnknown && e.Actual == "tbqz");
    }

    [Fact]
    public void AMistakeAfterTheGreetingIsStillFound()
    {
        var analysis = Fixtures.Analyze("hola yo tiene dos espadas", Pattern);

        Assert.Contains(analysis.Errors, static e => e.Tag == ErrorTags.ConjPerson);
    }

    [Fact]
    public void AGreetingInTheMiddleOfALineIsNotOneAndTheLineStaysUnmatched()
    {
        Assert.Null(Fixtures.Analyze("tengo hola dos espadas", Pattern).MatchedGrammarId);
        Assert.Null(Fixtures.Analyze("hola hola tengo dos espadas", Pattern).MatchedGrammarId);
    }

    [Fact]
    public void OnlyTheLongestGreetingOpensTheLine()
    {
        // «buenas» alone, with «tardes» as the name after it, is no reading of «buenas tardes»: the greeting grammar and a noun grammar that ends in «por favor» (the
        // [NOUN:item] taking «tardes») must not be told apart by the order they are given (M115, the O7 seed 9b58SDMSLkA1).
        const string Greet = "(buenos|buenas) (día|días|tardes|noches) [NOUN]?";
        const string Request = "[ART]? [NUM:qty]? [NOUN:item] [ADJ]? por favor";

        Assert.Equal(Greet, Fixtures.Analyze("buenas tardes amor por favor", Greet, Request).MatchedGrammarId);
        Assert.Equal(Greet, Fixtures.Analyze("buenas tardes amor por favor", Request, Greet).MatchedGrammarId);
    }
}
