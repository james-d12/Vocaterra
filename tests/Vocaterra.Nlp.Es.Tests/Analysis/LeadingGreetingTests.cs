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
}
