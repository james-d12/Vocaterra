namespace Vocaterra.Nlp.Pipeline.Tests;

/// <summary>Lines of Spanish graded at the game's own prompts on <c>content/game-v1</c> (the CLI's path): nouns and adjectives agree.</summary>
public class LineGenderAndNumberTests
{
    // Gender and number: nouns, adjectives and predicates after ser and estar agree; correct lines stay clean, a wrong one keeps its tag.
    public static TheoryData<string, string, string, bool, string[]> Rows => new()
    {
        { "villager-open", "yo quiere dos espada", "request_item", true, ["conj.person=quiero", "noun.number=espadas"] },
        { "villager-open", "dos panes es caro", "unknown", false, ["conj.person=son", "noun.number=caros"] },
        { "villager-open", "dos niños es alto", "unknown", false, ["conj.person=son", "noun.number=altos"] },
        { "villager-open", "el ala es muy bonita", "unknown", false, [] },
        { "farmer-open", "las manzanas es roja", "describe", true, ["conj.person=son", "noun.number=rojas"] },
        { "villager-open", "la costa es bonita", "unknown", false, [] },
        { "villager-open", "las casas azuls", "unknown", false, ["noun.number=azules"] },
        { "villager-open", "ellos dónde están", "unknown", false, [] },
        { "stall-need", "el pan es grande", "describe", true, [] },
        { "villager-open", "la tienda está en el pueblo", "unknown", false, [] },
        { "villager-open", "mi casa está cerca del río", "unknown", false, [] },
        { "villager-open", "el pan está en la tienda", "unknown", false, [] },
        { "villager-open", "yo estoy en casa", "unknown", false, [] },
        { "villager-open", "las casas están lejos", "unknown", false, [] },
        { "villager-open", "son cerca de las tres", "unknown", false, [] },
        { "villager-open", "la fiesta es en la plaza", "unknown", false, [] },
        { "villager-open", "la boda es en el pueblo", "unknown", false, [] },
        { "villager-open", "la cena es en mi casa", "unknown", false, [] },
        { "villager-open", "el concierto es en la plaza", "unknown", false, [] },
        { "villager-open", "el examen es en la escuela", "unknown", false, [] },
        { "villager-open", "es en la plaza", "unknown", false, [] },
        { "villager-open", "la casa es de luz", "unknown", false, [] },
        { "villager-open", "esta casa es de madera", "unknown", false, [] },
        { "villager-open", "la tienda es grande", "unknown", false, [] },
        { "villager-open", "estoy cansado", "unknown", false, [] },
        { "villager-open", "yo estoy bien", "state_wellbeing", true, [] }, // #35: the answer to ¿cómo estás?
        { "villager-open", "esto es pan", "name_object", true, [] }, // Z01: a mass noun needs no article
        { "villager-open", "esto de aquí es pan", "unknown", false, [] },
        { "villager-open", "él es alta", "unknown", false, ["gender.agree=alto"] },
        { "villager-open", "ella es bonito", "unknown", false, ["gender.agree=bonita"] },
        { "villager-open", "la casa es bonito", "unknown", false, ["gender.agree=bonita"] },
        { "villager-open", "la casa de los niños es bonito", "unknown", false, ["gender.agree=bonita"] },
        { "villager-open", "la casa de los niños es pequeño", "unknown", false, ["gender.agree=pequeña"] },
        { "villager-open", "la casa de luz es bonito", "unknown", false, ["gender.agree=bonita"] },
        { "villager-open", "el pan de la tienda es buena", "unknown", false, ["gender.agree=bueno"] },
        { "villager-open", "él es alto", "unknown", false, [] },
        { "villager-open", "ella es alta", "unknown", false, [] },
        { "villager-open", "ella es bonita", "unknown", false, [] },
        { "villager-open", "él es médico", "unknown", false, [] },
        { "villager-open", "ella es médico", "unknown", false, [] },
        { "villager-open", "la casa es bonita", "unknown", false, [] },
        { "villager-open", "el pan es comida", "unknown", false, [] },
        { "villager-open", "la casa de los niños es bonita", "unknown", false, [] },
        { "villager-open", "el pan de la tienda es bueno", "unknown", false, [] },
        { "villager-open", "las casas de luz son bonitas", "unknown", false, [] },
        { "villager-open", "el hermano de luz es alto", "unknown", false, [] },
        { "villager-open", "luz es alta", "unknown", false, [] },
        { "villager-open", "domingo es alto", "unknown", false, [] },
        { "villager-open", "ellas son bonitas", "unknown", false, [] },
        { "farmer-open", "cuántos cuestan todo", "ask_total", true, ["noun.number=cuánto", "conj.person=cuesta"] },
        { "farmer-open", "cuántas cuestan todo", "ask_total", true, ["gender.agree=cuánto", "noun.number=cuánto", "conj.person=cuesta"] },
        { "villager-open", "el nino es pequeno", "unknown", false, [] },
        { "villager-open", "el niño es pequeño", "unknown", false, [] },
        { "farmer-open", "dos panes es caro", "unknown", false, ["conj.person=son", "noun.number=caros"] },
        { "farmer-open", "cuántas cuesta todo", "ask_total", true, ["gender.agree=cuánto", "noun.number=cuánto"] },
        { "baker-open", "dos panes es caro", "unknown", false, ["conj.person=son", "noun.number=caros"] },
        { "baker-open", "los panes es caro", "unknown", false, ["conj.person=son", "noun.number=caros"] },
        { "baker-open", "tres manzanas es cara", "unknown", false, ["conj.person=son", "noun.number=caras"] },
        { "farmer-open", "la manzana es roja", "describe", true, [] },
        { "farmer-open", "las manzanas son rojas", "describe", true, [] },
        { "farmer-open", "león es alto", "describe", true, [] },
        { "farmer-open", "ella es alta", "describe", true, [] },
        { "farmer-open", "yo soy alta", "describe", true, [] },
        { "farmer-open", "la luz es bonita", "describe", true, [] },
        { "farmer-open", "el león es grande", "describe", true, [] },
        { "villager-open", "estoy contento", "unknown", false, [] },
        { "villager-open", "mi casa es pequeña", "unknown", false, [] },
        { "villager-open", "esto es agua", "name_object", true, [] }, // Z01
        { "villager-open", "el resto de las manzanas son rojas", "unknown", false, [] },
        { "villager-open", "el pan de las niñas es bueno", "unknown", false, [] },
        { "villager-open", "las manzanas de luz son rojas", "unknown", false, [] },
        { "villager-open", "usted es alta", "unknown", false, [] },
        { "villager-open", "ustedes son altos", "unknown", false, [] },
        { "villager-open", "las niñas están contentas", "unknown", false, [] },
        { "villager-open", "son las tres", "unknown", false, [] },
        { "villager-open", "la gente es amable", "unknown", false, [] },
        { "villager-open", "mar es bonito", "unknown", false, [] },
    };

    [Theory]
    [MemberData(nameof(Rows))]
    public void TheLineIsGradedAsItWas(string prompt, string line, string intent, bool communicated, string[] errors) =>
        LineGrading.Check(prompt, line, intent, communicated, errors);
}
