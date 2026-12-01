using Vocaterra.Nlp.Core.Verdicts;

namespace Vocaterra.Nlp.Pipeline.Tests;

/// <summary>
/// M104: the spine's readings for the village lessons' phase 2, graded at the game's own prompts on <c>content/game-v1</c>. A shop order with the spine
/// (<c>quiero comprar pan</c>) is <c>request_item</c> where that is allowed; the infinitives <c>buscar</c>, <c>hacer</c> and <c>vender</c> work after the modals
/// like <c>comprar</c>; a person's name before <c>quiere</c>, <c>necesita</c> or <c>tiene</c> is not the item. Each row is the prompt, the line, the intent, the
/// <c>item</c> slot and whether the line is negated; the negative cases (a plan, a slip, a negation) are here too.
/// </summary>
public class SpineReadingsTests
{
    private static Verdict Evaluate(string prompt, string line)
    {
        var spec = TestSupport.Bundle.Prompts[prompt];
        return TestSupport.Pipeline(line, spec.Mode).Evaluate(TestSupport.Clip(), spec, TestSupport.Context(agentId: spec.AgentId ?? "player")).Verdict;
    }

    private static string Heard(Verdict v) =>
        $"{v.Intent.Value} item={(v.Slots.TryGetValue("item", out var item) ? item : "-")} {(v.Negated ? "neg" : "-")} [{string.Join(' ', LineGrading.ErrorsOf(v))}]";

    public static TheoryData<string, string, string> Rows => new()
    {
        // G1: buying with the spine
        { "stall-need", "quiero comprar pan", "request_item item=pan - []" },
        { "stall-need", "necesito comprar pan", "request_item item=pan - []" },
        { "stall-need", "puedo comprar pan", "request_item item=pan - []" },
        { "stall-need", "quiero comprar el pan", "request_item item=pan - []" },
        { "stall-need", "quiero comprar dos panes, por favor", "request_item item=pan - []" },
        { "stall-need", "necesito comprar pan por favor", "request_item item=pan - []" },
        { "baker-open", "quiero comprar pan", "request_item item=pan - []" },
        { "baker-open", "necesito comprar pan", "request_item item=pan - []" },
        { "baker-open", "puedo comprar pan", "request_item item=pan - []" },
        { "baker-open", "quiero pan, por favor", "request_item item=pan - []" },
        { "stall-need", "voy a comprar pan", "state_action item=pan - []" },
        { "baker-open", "voy a comprar pan", "state_action item=pan - []" },
        { "lesson-want", "quiero comprar pan", "state_want item=pan - []" },
        { "stall-need", "yo quiere comprar pan", "request_item item=pan - [conj.person=quiero]" },
        { "stall-need", "no quiero comprar pan", "state_action item=pan neg []" },
        // G2: more infinitives after the spine
        { "lesson-wood-plan", "puedo buscar madera", "state_action item=madera - []" },
        { "lesson-wood-plan", "quiero buscar madera", "state_action item=madera - []" },
        { "lesson-wood-plan", "necesito buscar madera", "state_action item=madera - []" },
        { "lesson-wood-plan", "voy a buscar madera", "state_action item=madera - []" },
        { "lesson-wood-plan", "puedo hacer pan", "state_action item=pan - []" },
        { "lesson-wood-plan", "quiero hacer pan", "state_action item=pan - []" },
        { "lesson-wood-plan", "quiero vender fruta", "state_action item=fruta - []" },
        { "lesson-wood-plan", "no puedo buscar madera", "state_action item=madera neg []" },
        { "lesson-wood-plan", "yo quiere buscar madera", "state_action item=madera - [conj.person=quiero]" },
        { "villager-open", "puedo buscar madera", "state_action item=madera - []" },
        { "villager-open", "puedo hacer pan", "state_action item=pan - []" },
        { "villager-open", "quiero vender fruta", "state_action item=fruta - []" },
        { "lesson-wood-plan", "puedo vender fruta", "state_action item=fruta - []" },
        // at a shop prompt an offer to sell stays an offer
        { "baker-open", "quiero vender fruta", "offer_item item=fruta - []" },
        // a place after buscar is still a question for directions
        { "villager-open", "puedo buscar el río", "ask_directions item=- - []" },
        { "villager-open", "quiero buscar el río", "ask_directions item=- - []" },
        { "villager-open", "busco el río", "ask_directions item=- - []" },
        // G4: a person's name as the subject
        { "lesson-she", "domingo quiere madera", "state_want item=madera - []" },
        { "lesson-she", "luz necesita pan", "state_want item=pan - []" },
        { "lesson-she", "luna quiere fruta", "state_want item=fruta - []" },
        { "lesson-she", "ella quiere madera", "state_want item=madera - []" },
        { "lesson-have", "domingo tiene madera", "state_have item=madera - []" },
        { "lesson-have", "mar tiene fruta", "state_have item=fruta - []" },
        { "lesson-have", "él tiene madera", "state_have item=madera - []" },
        { "lesson-have", "no tengo madera", "state_have item=madera neg []" },
    };

    [Theory]
    [MemberData(nameof(Rows))]
    public void TheLineIsReadAsTheSpineSays(string prompt, string line, string expected) =>
        Assert.Equal($"{prompt} | {line} => {expected}", $"{prompt} | {line} => {Heard(Evaluate(prompt, line))}");
}
