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
        { "shopkeeper.need", "quiero comprar pan", "request_item item=pan - []" },
        { "shopkeeper.need", "necesito comprar pan", "request_item item=pan - []" },
        { "shopkeeper.need", "puedo comprar pan", "request_item item=pan - []" },
        { "shopkeeper.need", "quiero comprar el pan", "request_item item=pan - []" },
        { "shopkeeper.need", "quiero comprar dos panes, por favor", "request_item item=pan - []" },
        { "shopkeeper.need", "necesito comprar pan por favor", "request_item item=pan - []" },
        { "baker.open", "quiero comprar pan", "request_item item=pan - []" },
        { "baker.open", "necesito comprar pan", "request_item item=pan - []" },
        { "baker.open", "puedo comprar pan", "request_item item=pan - []" },
        { "baker.open", "quiero pan, por favor", "request_item item=pan - []" },
        { "shopkeeper.need", "voy a comprar pan", "state_action item=pan - []" },
        { "baker.open", "voy a comprar pan", "state_action item=pan - []" },
        { "first-class.want", "quiero comprar pan", "state_want item=pan - []" },
        { "shopkeeper.need", "yo quiere comprar pan", "request_item item=pan - [conj.person=quiero]" },
        { "shopkeeper.need", "no quiero comprar pan", "request_item item=pan neg []" },
        // G2: more infinitives after the spine
        { "numeros-y-pan.wood_plan", "puedo buscar madera", "state_action item=madera - []" },
        { "numeros-y-pan.wood_plan", "quiero buscar madera", "state_action item=madera - []" },
        { "numeros-y-pan.wood_plan", "necesito buscar madera", "state_action item=madera - []" },
        { "numeros-y-pan.wood_plan", "voy a buscar madera", "state_action item=madera - []" },
        { "numeros-y-pan.wood_plan", "puedo hacer pan", "state_action item=pan - []" },
        { "numeros-y-pan.wood_plan", "quiero vender fruta", "state_action item=fruta - []" },
        { "numeros-y-pan.wood_plan", "no puedo buscar madera", "state_action item=madera neg []" },
        { "numeros-y-pan.wood_plan", "yo quiere buscar madera", "state_action item=madera - [conj.person=quiero]" },
        { "mayor.open", "puedo buscar madera", "state_action item=madera - []" },
        { "mayor.open", "puedo hacer pan", "state_action item=pan - []" },
        { "mayor.open", "quiero vender fruta", "state_action item=fruta - []" },
        { "numeros-y-pan.wood_plan", "puedo vender fruta", "state_action item=fruta - []" },
        // at a shop prompt an offer to sell stays an offer
        { "baker.open", "quiero vender fruta", "offer_item item=fruta - []" },
        // a place after buscar is still a question for directions
        { "mayor.open", "puedo buscar el río", "ask_directions item=- - []" },
        { "mayor.open", "quiero buscar el río", "ask_directions item=- - []" },
        { "mayor.open", "busco el río", "ask_directions item=- - []" },
        // G4: a person's name as the subject
        { "gente-del-pueblo.she", "domingo quiere madera", "state_want item=madera - []" },
        { "gente-del-pueblo.she", "luz necesita pan", "state_want item=pan - []" },
        { "gente-del-pueblo.she", "luna quiere fruta", "state_want item=fruta - []" },
        { "gente-del-pueblo.she", "ella quiere madera", "state_want item=madera - []" },
        { "tengo-y-necesito.have", "domingo tiene madera", "state_have item=madera - []" },
        { "tengo-y-necesito.have", "mar tiene fruta", "state_have item=fruta - []" },
        { "tengo-y-necesito.have", "él tiene madera", "state_have item=madera - []" },
        { "tengo-y-necesito.have", "no tengo madera", "state_have item=madera neg []" },
    };

    [Theory]
    [MemberData(nameof(Rows))]
    public void TheLineIsReadAsTheSpineSays(string prompt, string line, string expected) =>
        Assert.Equal($"{prompt} | {line} => {expected}", $"{prompt} | {line} => {Heard(Evaluate(prompt, line))}");
}
