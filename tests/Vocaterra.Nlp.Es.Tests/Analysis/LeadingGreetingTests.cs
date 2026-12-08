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

    private const string Greet = "(buenos|buenas) (día|días|tardes|noches) [NOUN]?";
    private const string HolaGreet = "hola [NOUN]?";
    private const string Thanks = "gracias";
    private const string Request = "[ART]? [NUM:qty]? [NOUN:item] [ADJ]? por favor";

    [Theory]
    [InlineData("buenos días gracias", Thanks)]
    [InlineData("buenas tardes gracias", Thanks)]
    [InlineData("hola gracias", Thanks)]
    [InlineData("buenos días pan por favor", Request)]
    [InlineData("buenas tardes agua por favor", Request)]
    [InlineData("hola agua por favor", Request)]
    [InlineData("buenas tardes dos panes por favor", Request)]
    public void AGreetingBeforeWordsAnotherGrammarReadsIsTheLeadingGreetingOfThatGrammar(string line, string expected)
    {
        // M116: the greeting grammar's optional [NOUN] takes any noun, so a clause after the greeting must not keep the line as a greeting; the grammar that reads the
        // clause wins whichever order the grammars come in.
        Assert.Equal(expected, Fixtures.Analyze(line, Greet, HolaGreet, Thanks, Request).MatchedGrammarId);
        Assert.Equal(expected, Fixtures.Analyze(line, Request, Thanks, HolaGreet, Greet).MatchedGrammarId);
    }

    [Theory]
    [InlineData("buenas tardes luz", Greet)]
    [InlineData("buenos días león", Greet)]
    [InlineData("buenas tardes señor", Greet)]
    [InlineData("hola luz", HolaGreet)]
    [InlineData("hola amigo", HolaGreet)]
    [InlineData("hola pan", HolaGreet)]
    [InlineData("buenos días", Greet)]
    [InlineData("hola", HolaGreet)]
    public void AGreetingWithOnlyANameOrAFormOfAddressAfterItStaysAGreeting(string line, string expected)
    {
        // The word after the greeting is a vocative when no other grammar reads it (a bare noun is no request without «por favor»), whichever order the grammars come in.
        Assert.Equal(expected, Fixtures.Analyze(line, Greet, HolaGreet, Thanks, Request).MatchedGrammarId);
        Assert.Equal(expected, Fixtures.Analyze(line, Request, Thanks, HolaGreet, Greet).MatchedGrammarId);
    }
}
