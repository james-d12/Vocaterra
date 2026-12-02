using Vocaterra.Nlp.Core.Taxonomy;
using Vocaterra.Nlp.Core.Verdicts;

namespace Vocaterra.Nlp.Pipeline.Tests;

/// <summary>
/// M105: the person of each clause, read at the prompts of <c>content/game-v1</c> through the whole pipeline (Z07: «Quiero comprar pan, pero no tengo monedas.» at
/// <c>lesson-want</c>, and the stall's <c>stall-need</c>). Each row is the prompt, the line and what the verdict says: the intent, whether it is negated and the
/// person errors as <c>actual&gt;expected</c>. The correct line and its wrong-person twins read the same intent and the same negation: only the errors differ.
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
        { "lesson-want", "Quiero comprar pan, pero no tengo monedas.", "state_want neg []" },
        { "lesson-want", "quiero comprar pan, pero no tengo monedas", "state_want neg []" },
        { "lesson-want", "quieres comprar pan, pero no tengo monedas", "state_want neg [quieres>quiero]" },
        { "lesson-want", "Quieres comprar pan, pero no tengo monedas.", "state_want neg [quieres>quiero]" },
        { "lesson-want", "quiero comprar pan, pero no tienes monedas", "state_want neg [tienes>tengo]" },
        { "lesson-want", "yo quieres pan y tengo agua", "state_want - [quieres>quiero]" },
        { "lesson-want", "quiero pan y tengo agua", "state_want - []" },
        { "lesson-want", "tengo agua y quiero pan", "state_want - []" },
        { "lesson-want", "quiero pan, ¿y tú?", "state_want - []" },
        { "lesson-want", "¿tienes agua? quiero pan", "state_want - []" },
        { "stall-need", "quiero pan, pero no tengo monedas", "state_have neg []" },
        { "stall-need", "quieres pan, pero no tengo monedas", "state_have neg [quieres>quiero]" },
        { "stall-need", "quiero pan, pero no tienes monedas", "state_have neg [tienes>tengo]" },
        { "stall-need", "tengo pan, ¿tienes agua?", "state_have - []" },
        { "stall-need", "quiero dos espadas", "request_item - []" },
        { "lesson-want", "yo quieres agua", "state_want - [quieres>quiero]" },
        { "lesson-want", "quiero agua, por favor", "state_want - []" },
    };

    [Theory]
    [MemberData(nameof(Lines))]
    public void EachClauseIsReadForItsOwnPerson(string prompt, string line, string expected)
    {
        Assert.Equal(expected, Heard(Evaluate(prompt, line)));
    }
}
