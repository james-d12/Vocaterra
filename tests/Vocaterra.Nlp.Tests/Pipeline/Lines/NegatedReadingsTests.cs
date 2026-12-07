using Vocaterra.Nlp.Core.Verdicts;

namespace Vocaterra.Nlp.Pipeline.Tests;

/// <summary>
/// M106: a negated clause with a verb reads its verb's intent with <c>Negated</c> true while <c>deny</c> is allowed on the prompt beside the others, and a bare «no»
/// or «no, gracias» still reads <c>deny</c>. Z07 found «no quiero pan» unknown at <c>shopkeeper.need</c>, and «no quiero comprar pan» unknown once <c>deny</c> was allowed
/// (deny's bare <c>no</c> rule tied the verb's rule and the rung was ambiguous). The test prompts are the game's with <c>deny</c> (and <c>state_want</c>) added.
/// </summary>
public class NegatedReadingsTests
{
    private static Verdict Evaluate(string prompt, string line, params string[] extraIntents)
    {
        var spec = TestSupport.Bundle.Prompts[prompt];
        spec = spec with { AllowedIntentIds = [.. spec.AllowedIntentIds, .. extraIntents] };
        return TestSupport.Pipeline(line, spec.Mode).Evaluate(TestSupport.Clip(), spec, TestSupport.Context(agentId: spec.AgentId ?? "player")).Verdict;
    }

    private static string Heard(Verdict v) =>
        $"{v.Intent.Value} item={(v.Slots.TryGetValue("item", out var item) ? item : "-")} {(v.Negated ? "neg" : "-")} [{string.Join(' ', LineGrading.ErrorsOf(v))}]";

    public static TheoryData<string, string, string> Rows => new()
    {
        { "shopkeeper.need", "no quiero pan", "request_item item=pan neg []" },
        { "shopkeeper.need", "no quiero comprar pan", "request_item item=pan neg []" },
        { "shopkeeper.need", "no necesito pan", "request_item item=pan neg []" },
        { "shopkeeper.need", "no necesito comprar pan", "request_item item=pan neg []" },
        { "shopkeeper.need", "no tengo monedas", "state_have item=moneda neg []" },
        { "shopkeeper.need", "no", "deny item=- - []" },
        { "shopkeeper.need", "no, gracias", "deny item=- - []" },
        { "shopkeeper.need", "no gracias", "deny item=- - []" },
        { "shopkeeper.need", "quiero pan", "request_item item=pan - []" },
        { "shopkeeper.need", "quiero comprar pan", "request_item item=pan - []" },
        { "shopkeeper.need", "no quiero", "deny item=- neg []" },
        { "numeros-y-pan.wood_plan", "no puedo buscar madera", "state_action item=madera neg []" },
        { "numeros-y-pan.wood_plan", "puedo buscar madera", "state_action item=madera - []" },
    };

    [Theory]
    [MemberData(nameof(Rows))]
    public void ADenyAllowedBesideTheOthersLeavesTheNegatedClauseItsVerbsIntent(string prompt, string line, string expected) =>
        Assert.Equal($"{prompt} | {line} => {expected}", $"{prompt} | {line} => {Heard(Evaluate(prompt, line, "deny", "state_want"))}");

    [Theory]
    [InlineData("first-class.yesno", "no", "deny item=- - []")]
    [InlineData("first-class.yesno", "no es agua", "deny item=- neg []")]
    [InlineData("first-class.yesno", "no, es madera", "deny item=- - []")]
    [InlineData("first-class.yesno", "sí", "confirm item=- - []")]
    public void TheLessonYesNoAnswersReadAsBefore(string prompt, string line, string expected) =>
        Assert.Equal($"{prompt} | {line} => {expected}", $"{prompt} | {line} => {Heard(Evaluate(prompt, line))}");
}
