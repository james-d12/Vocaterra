using Vocaterra.Nlp.Core.Determinism;
using Vocaterra.Nlp.Core.Verdicts;

namespace Vocaterra.Nlp.Pipeline.Tests;

/// <summary>
/// Z01b (core M103): whether the line is negated, read at the prompts of <c>content/game-v1</c> through the whole pipeline. Each row is the prompt, the line, the intent
/// and what the verdict says: <c>-</c> for a line that is not negated, <c>neg</c> for a negated one, <c>pos,neg</c> and the like for the clauses of a line of two.
/// The intents are asserted too: nothing but the new field moved.
/// </summary>
public class NegationLinesTests
{
    private static string Heard(Verdict verdict) =>
        $"{verdict.Intent.Value} {(verdict.Negated ? "neg" : "-")}{(verdict.ClauseNegation is { } clauses ? " " + string.Join(',', clauses.Select(static c => c ? "neg" : "pos")) : string.Empty)}";

    private static Verdict Evaluate(string prompt, string line)
    {
        var spec = TestSupport.Bundle.Prompts[prompt];
        return TestSupport.Pipeline(line, spec.Mode).Evaluate(TestSupport.Clip(), spec, TestSupport.Context(agentId: spec.AgentId ?? "player")).Verdict;
    }

    private static void Check(string prompt, string line, string expected) => Assert.Equal(expected, Heard(Evaluate(prompt, line)));

    // The lines of the lessons, each at a prompt that allows its intent.
    public static TheoryData<string, string, string> Negated => new()
    {
        { "tengo-y-necesito.have", "no tengo pan", "state_have neg" },
        { "tengo-y-necesito.have", "no tengo agua", "state_have neg" },
        { "first-class.want", "no quiero agua", "state_want neg" },
        { "guide.open", "no quiero agua", "state_want neg" },
        { "tengo-y-necesito.need", "no necesito madera", "state_want neg" },
        { "guide.open", "no es agua", "name_object neg" },
        { "guide.open", "no es madera", "name_object neg" },
        { "first-class.yesno", "no es agua", "deny neg" },
        { "farmer.lesson_like_bread", "no me gusta el pan", "state_like neg" },
        { "el-pueblo.going", "no puedo ir", "state_action neg" },
        { "el-pueblo.going", "no voy a comprar pan", "state_action neg" },
        { "ayer-en-el-pueblo.must_go", "no tengo que ir", "state_obligation neg" },
        { "guide.open", "no, no tengo agua", "state_have neg" },
        { "guide.open", "no no tengo agua", "state_have neg" },
        { "tengo-y-necesito.have", "no no tengo agua", "state_have neg" },
        { "guide.open", "No, no tengo agua.", "state_have neg" },
        { "guide.open", "nunca tengo pan", "state_have neg" },
        { "guide.open", "tengo madera pero no tengo agua", "state_have neg pos,neg" },
        { "guide.open", "no tengo madera pero tengo agua", "state_have neg neg,pos" },
    };

    public static TheoryData<string, string, string> NotNegated => new()
    {
        { "tengo-y-necesito.have", "tengo pan", "state_have -" },
        { "tengo-y-necesito.have", "tengo agua", "state_have -" },
        { "first-class.want", "quiero agua", "state_want -" },
        { "guide.open", "quiero agua por favor", "state_want -" },
        { "guide.open", "es agua", "name_object -" },
        { "farmer.lesson_like_bread", "me gusta el pan", "state_like -" },
        { "el-pueblo.going", "voy a comprar pan", "state_action -" },
        { "guide.open", "tengo madera y tengo agua", "state_have -" },
    };

    [Theory]
    [MemberData(nameof(Negated))]
    public void ALineWithANegatedClauseIsNegated(string prompt, string line, string expected) => Check(prompt, line, expected);

    [Theory]
    [MemberData(nameof(NotNegated))]
    public void AnAffirmativeLineIsNotNegated(string prompt, string line, string expected) => Check(prompt, line, expected);

    // Answer particles and the fixed phrase of «I do not know» are reported as what they are, not as a negated verb.
    public static TheoryData<string, string, string> Particles => new()
    {
        { "guide.open", "no sé", "dont_know -" },
        { "guide.open", "no lo sé", "dont_know -" },
        { "mayor.open", "no entiendo", "dont_know -" },
        { "guide.open", "yo no sé", "dont_know -" },
        { "shopkeeper.offer", "no", "deny -" },
        { "shopkeeper.offer", "no gracias", "deny -" },
        { "shopkeeper.offer", "no, gracias", "deny -" },
        { "first-class.yesno", "no", "deny -" },
        { "first-class.yesno", "sí", "confirm -" },
    };

    [Theory]
    [MemberData(nameof(Particles))]
    public void AnAnswerParticleAndAFixedPhraseAreNotNegated(string prompt, string line, string expected) => Check(prompt, line, expected);

    // The ambiguity: a spoken transcript has no comma, so «no tengo madera» and «No, tengo madera» are one line and read as negated. A typed comma after a leading «no»
    // makes it an answer, and the clause after it is affirmative.
    [Theory]
    [InlineData("guide.open", "no tengo madera", "state_have neg")]
    [InlineData("guide.open", "No tengo madera.", "state_have neg")]
    [InlineData("guide.open", "No, tengo madera.", "state_have -")]
    [InlineData("guide.open", "no, tengo madera", "state_have -")]
    [InlineData("tengo-y-necesito.have", "No, tengo madera.", "state_have -")]
    [InlineData("tengo-y-necesito.have", "No. Tengo madera.", "state_have -")]
    public void ASpokenNoBeforeTheVerbIsNegatedAndATypedCommaMakesItAnAnswer(string prompt, string line, string expected) => Check(prompt, line, expected);

    // The negation does not move the intent, the slots or the errors of a line.
    [Theory]
    [InlineData("tengo-y-necesito.have", "no tengo pan", "tengo pan")]
    [InlineData("first-class.want", "no quiero agua", "quiero agua")]
    [InlineData("guide.open", "no es agua", "es agua")]
    [InlineData("farmer.lesson_like_bread", "no me gusta el pan", "me gusta el pan")]
    public void TheNegatedLineReadsLikeTheAffirmativeOne(string prompt, string negated, string plain)
    {
        var no = Evaluate(prompt, negated);
        var yes = Evaluate(prompt, plain);

        Assert.Equal(yes.Intent, no.Intent);
        Assert.Equal(yes.Slots, no.Slots);
        Assert.Equal(yes.Communicated, no.Communicated);
        Assert.Equal(yes.Errors, no.Errors);
        Assert.True(no.Negated);
        Assert.False(yes.Negated);
    }

    [Fact]
    public void AnAffirmativeVerdictSerializesWithoutTheField()
    {
        var plain = CanonicalJson.Serialize(Evaluate("tengo-y-necesito.have", "tengo pan"));
        var negated = CanonicalJson.Serialize(Evaluate("tengo-y-necesito.have", "no tengo pan"));
        var clauses = CanonicalJson.Serialize(Evaluate("guide.open", "tengo madera pero no tengo agua"));

        Assert.DoesNotContain("negated", plain, StringComparison.Ordinal);
        Assert.DoesNotContain("clauseNegation", plain, StringComparison.Ordinal);
        Assert.Contains("\"negated\":true", negated, StringComparison.Ordinal);
        Assert.DoesNotContain("clauseNegation", negated, StringComparison.Ordinal);
        Assert.Contains("\"clauseNegation\":[false,true]", clauses, StringComparison.Ordinal);
    }

    [Fact]
    public void TheSameLineGivesTheSameNegationEveryTime()
    {
        var first = Evaluate("guide.open", "tengo madera pero no tengo agua");
        var second = Evaluate("guide.open", "tengo madera pero no tengo agua");

        Assert.Equal(first, second);
        Assert.Equal(CanonicalJson.Hash(first), CanonicalJson.Hash(second));
    }
}
