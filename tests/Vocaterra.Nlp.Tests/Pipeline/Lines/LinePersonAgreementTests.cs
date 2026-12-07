namespace Vocaterra.Nlp.Pipeline.Tests;

/// <summary>Lines of Spanish graded at the game's own prompts on <c>content/game-v1</c> (the CLI's path): the verb agrees with its subject.</summary>
public class LinePersonAgreementTests
{
    // Person agreement: the verb agrees with its subject, coordinated, inverted or implied; correct lines stay clean, a wrong person keeps its tag.
    public static TheoryData<string, string, string, bool, string[]> Rows => new()
    {
        { "mayor.open", "luz hizo pan y yo fuimos al río", "state_action", true, ["conj.person=fui"] },
        { "mayor.open", "tú y yo fui al río", "state_action", true, ["conj.person=fuimos"] },
        { "mayor.open", "luz y yo somos amigas", "unknown", false, [] },
        { "mayor.open", "ella y yo somos altas", "unknown", false, [] },
        { "mayor.open", "tú y ella son altas", "unknown", false, [] },
        { "mayor.open", "usted y yo vamos al río", "state_action", true, [] },
        { "farmer.open", "usted vender manzanas", "state_action", true, ["conj.person=vende"] },
        { "baker.open", "yo comprar pan", "state_action", true, ["conj.person=compro"] },
        { "mayor.open", "tú o yo vamos", "state_action", true, [] },
        { "mayor.open", "tú o yo voy", "state_action", true, [] },
        { "mayor.open", "luz o mar va", "state_action", true, [] },
        { "mayor.open", "luz o mar van", "state_action", true, [] },
        { "baker.open", "los panes costa dos monedas", "ask_price", true, ["conj.person=cuestan", "conj.irregular=cuesta"] },
        { "mayor.open", "ellas dónde está", "unknown", false, ["conj.person=están"] },
        { "mayor.open", "ella qué quieres", "unknown", false, ["conj.person=quiere"] },
        { "mayor.open", "¿dónde estás yo?", "unknown", false, ["conj.person=estoy"] },
        { "mayor.open", "¿dónde está tú?", "unknown", false, ["conj.person=estás"] },
        { "mayor.open", "¿cómo está tú?", "ask_wellbeing", true, ["conj.person=estás"] },
        { "mayor.open", "¿cómo estás usted?", "ask_wellbeing", true, ["conj.person=está"] },
        { "mayor.open", "¿qué quiere tú?", "unknown", false, ["conj.person=quieres"] },
        { "mayor.open", "¿dónde estás la herrería?", "ask_directions", true, ["conj.person=está"] },
        { "mayor.open", "yo podo ir al río", "state_action", true, ["conj.irregular=puedo"] },
        { "mayor.open", "no podo ir", "state_action", true, ["conj.irregular=puedo"] },
        { "mayor.open", "tú podes venir", "unknown", false, ["conj.irregular=puedes"] },
        { "mayor.open", "él pode venir mañana", "unknown", false, ["conj.irregular=puede"] },
        { "mayor.open", "yo esto cansado", "unknown", false, ["conj.irregular=estoy"] },
        { "mayor.open", "esto cansado", "unknown", false, ["conj.irregular=estoy"] },
        { "mayor.open", "yo esto en casa", "unknown", false, ["conj.irregular=estoy"] },
        { "mayor.open", "yo esto bien", "state_wellbeing", true, ["conj.irregular=estoy"] }, // PR #48: state_wellbeing reads [PRON] [VERB:estar] bien, so the slip is understood (it was unknown)
        { "mayor.open", "luz son alta", "unknown", false, ["conj.person=es"] },
        { "mayor.open", "pan son caro", "unknown", false, ["conj.person=es"] },
        { "mayor.open", "ella compro pan", "state_action", true, ["conj.person=compra"] },
        { "farmer.lesson_like_bread", "yo gusto el pan", "state_like", true, ["conj.person=me gusta"] },
        { "farmer.lesson_like_bread", "me gusto el pan", "state_like", true, ["conj.person=gusta"] },
        { "farmer.lesson_like_apples", "me gusta las manzanas", "state_like", true, ["conj.person=gustan"] },
        { "farmer.open", "yo gusto el pan", "state_like", true, ["conj.person=me gusta"] },
        { "farmer.open", "me gusto el pan", "state_like", true, ["conj.person=gusta"] },
        { "mayor.open", "me encanto el pan", "unknown", false, ["conj.person=encanta"] },
        { "mayor.open", "yo encanto el pan", "unknown", false, ["conj.person=me encanta"] },
        { "manana-en-el-pueblo.will_fetch", "buscé madera", "state_action", true, ["conj.irregular=busqué"] },
        { "ayer-en-el-pueblo.mar_fished", "mar pescé en el río", "state_action", true, ["conj.irregular=pesqué"] },
        { "mayor.open", "ayer llegé al río", "unknown", false, ["conj.irregular=llegué"] },
        { "mayor.open", "ayer empezé a trabajar", "unknown", false, ["conj.irregular=empecé"] },
        { "mayor.open", "ayer pagé dos monedas", "unknown", false, ["conj.irregular=pagué"] },
        { "mayor.open", "ayer jugé en el río", "unknown", false, ["conj.irregular=jugué"] },
        { "mayor.open", "ayer tocé la puerta", "unknown", false, ["conj.irregular=toqué"] },
        { "smith.open", "qué tú hace", "ask_activity", true, ["conj.person=haces"] },
        { "mayor.open", "él y yo somos altos", "unknown", false, [] },
        { "mayor.open", "tú y ella sois altas", "unknown", false, [] },
        { "mayor.open", "ella y él son altos", "unknown", false, [] },
        { "mayor.open", "ella y yo estamos cansadas", "unknown", false, [] },
        { "mayor.open", "tú y yo somos amigos", "unknown", false, [] },
        { "mayor.open", "luz y yo estamos cansados", "unknown", false, [] },
        { "mayor.open", "la casa y la tienda son bonitas", "unknown", false, [] },
        { "mayor.open", "los niños y las niñas son altos", "unknown", false, [] },
    };

    [Theory]
    [MemberData(nameof(Rows))]
    public void TheLineIsGradedAsItWas(string prompt, string line, string intent, bool communicated, string[] errors) =>
        LineGrading.Check(prompt, line, intent, communicated, errors);
}
