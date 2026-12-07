using Vocaterra.Nlp.Core.Taxonomy;
using Vocaterra.Nlp.Core.Verdicts;

namespace Vocaterra.Nlp.Pipeline.Tests;

/// <summary>
/// M107: the clause's person, read at the prompts of <c>content/game-v1</c> through the whole pipeline. The core flags no unstated «tú» beside a first-person clause (M105's
/// rule is removed; the game's lesson step checks the person itself); a pronoun subject (<c>yo quieres pan</c>) is still flagged. Each row is the prompt, the line and the intent,
/// whether it is negated and the person errors as <c>actual&gt;expected</c>.
/// </summary>
public class ClausePersonLinesTests
{
    private static string Heard(Verdict verdict)
    {
        var errors = string.Join(',', verdict.Errors.Where(static e => e.Tag == ErrorTags.ConjPerson).Select(static e => $"{e.Actual}>{e.Expected}"));
        return $"{verdict.Intent.Value} {(verdict.Negated ? "neg" : "-")} [{errors}]";
    }

    private static Verdict Evaluate(string prompt, string line)
    {
        var spec = TestSupport.Bundle.Prompts[prompt];
        return TestSupport.Pipeline(line, spec.Mode).Evaluate(TestSupport.Clip(), spec, TestSupport.Context(agentId: spec.AgentId ?? "player")).Verdict;
    }

    public static TheoryData<string, string, string> Lines => new()
    {
        { "first-class.want", "Quiero comprar pan, pero no tengo monedas.", "state_want neg []" },
        { "first-class.want", "quiero comprar pan, pero no tengo monedas", "state_want neg []" },
        { "first-class.want", "quieres comprar pan, pero no tengo monedas", "state_want neg []" },
        { "first-class.want", "Quieres comprar pan, pero no tengo monedas.", "state_want neg []" },
        { "first-class.want", "quiero comprar pan, pero no tienes monedas", "state_want neg []" },
        { "first-class.want", "yo quieres pan y tengo agua", "state_want - [quieres>quiero]" },
        { "first-class.want", "no necesito comprar las veintidós prácticas pero no tienes cantidad", "state_want neg []" },
        { "first-class.want", "quiero pan y tengo agua", "state_want - []" },
        { "first-class.want", "tengo agua y quiero pan", "state_want - []" },
        { "first-class.want", "quiero pan, ¿y tú?", "state_want - []" },
        { "first-class.want", "¿tienes agua? quiero pan", "state_want - []" },
        { "shopkeeper.need", "quiero pan, pero no tengo monedas", "state_have neg []" },
        { "shopkeeper.need", "quieres pan, pero no tengo monedas", "state_have neg []" },
        { "shopkeeper.need", "quiero pan, pero no tienes monedas", "state_have neg []" },
        { "shopkeeper.need", "tengo pan, ¿tienes agua?", "state_have - []" },
        { "shopkeeper.need", "quiero dos espadas", "request_item - []" },
        { "first-class.want", "yo quieres agua", "state_want - [quieres>quiero]" },
        { "first-class.want", "quiero agua, por favor", "state_want - []" },
    };

    /// <summary>
    /// M107 (O14, seed 2Lndju2Lj-B4): «no sabe por favor» at <c>first-words.wellbeing</c> reads an intent that carries its own negation, so the verdict reports no negation (Z01b);
    /// the fuzz's by-hand composition had left <c>InherentNegation</c> out and saw <c>negated</c> true.
    /// </summary>
    [Fact]
    public void AnIntentThatCarriesItsOwnNegationReportsNoNegation()
    {
        var spec = TestSupport.Bundle.Prompts["first-words.wellbeing"];
        var result = TestSupport.Pipeline("no sabe por favor", spec.Mode).Evaluate(TestSupport.Clip(), spec, TestSupport.Context(agentId: "innkeeper"));
        var carries = TestSupport.Bundle.Intents.Find(result.Verdict.Intent.Value)?.InherentNegation == true;
        Assert.Equal("dont_know True False", $"{result.Verdict.Intent.Value} {carries} {result.Verdict.Negated}");
    }

    [Theory]
    [MemberData(nameof(Lines))]
    public void EachClauseIsReadForItsOwnPerson(string prompt, string line, string expected)
    {
        Assert.Equal(expected, Heard(Evaluate(prompt, line)));
    }
}
