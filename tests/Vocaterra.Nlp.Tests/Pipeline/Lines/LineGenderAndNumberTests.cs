namespace Vocaterra.Nlp.Pipeline.Tests;

/// <summary>Lines of Spanish graded at the game's own prompts on <c>content/game-v1</c> (the CLI's path): nouns and adjectives agree.</summary>
public class LineGenderAndNumberTests
{
    // Gender and number: nouns, adjectives and predicates after ser and estar agree; correct lines stay clean, a wrong one keeps its tag.
    public static TheoryData<string, string, string, bool, string[]> Rows => new()
    {
        { "mayor.open", "yo quiere dos espada", "request_item", true, ["conj.person=quiero", "noun.number=espadas"] },
        { "mayor.open", "dos panes es caro", "unknown", false, ["conj.person=son", "noun.number=caros"] },
        { "mayor.open", "dos niños es alto", "unknown", false, ["conj.person=son", "noun.number=altos"] },
        { "mayor.open", "el ala es muy bonita", "unknown", false, [] },
        { "farmer.open", "las manzanas es roja", "describe", true, ["conj.person=son", "noun.number=rojas"] },
        { "mayor.open", "la costa es bonita", "unknown", false, [] },
        { "mayor.open", "las casas azuls", "unknown", false, ["noun.number=azules"] },
        { "mayor.open", "ellos dónde están", "unknown", false, [] },
        { "shopkeeper.need", "el pan es grande", "describe", true, [] },
        { "mayor.open", "la tienda está en el pueblo", "unknown", false, [] },
        { "mayor.open", "mi casa está cerca del río", "unknown", false, [] },
        { "mayor.open", "el pan está en la tienda", "unknown", false, [] },
        { "mayor.open", "yo estoy en casa", "unknown", false, [] },
        { "mayor.open", "las casas están lejos", "unknown", false, [] },
        { "mayor.open", "son cerca de las tres", "unknown", false, [] },
        { "mayor.open", "la fiesta es en la plaza", "unknown", false, [] },
        { "mayor.open", "la boda es en el pueblo", "unknown", false, [] },
        { "mayor.open", "la cena es en mi casa", "unknown", false, [] },
        { "mayor.open", "el concierto es en la plaza", "unknown", false, [] },
        { "mayor.open", "el examen es en la escuela", "unknown", false, [] },
        { "mayor.open", "es en la plaza", "unknown", false, [] },
        { "mayor.open", "la casa es de luz", "unknown", false, [] },
        { "mayor.open", "esta casa es de madera", "unknown", false, [] },
        { "mayor.open", "la tienda es grande", "unknown", false, [] },
        { "mayor.open", "estoy cansado", "unknown", false, [] },
        { "mayor.open", "yo estoy bien", "state_wellbeing", true, [] }, // #35: the answer to ¿cómo estás?
        { "mayor.open", "esto es pan", "name_object", true, [] }, // Z01: a mass noun needs no article
        { "mayor.open", "esto de aquí es pan", "unknown", false, [] },
        { "mayor.open", "él es alta", "unknown", false, ["gender.agree=alto"] },
        { "mayor.open", "ella es bonito", "unknown", false, ["gender.agree=bonita"] },
        { "mayor.open", "la casa es bonito", "unknown", false, ["gender.agree=bonita"] },
        { "mayor.open", "la casa de los niños es bonito", "unknown", false, ["gender.agree=bonita"] },
        { "mayor.open", "la casa de los niños es pequeño", "unknown", false, ["gender.agree=pequeña"] },
        { "mayor.open", "la casa de luz es bonito", "unknown", false, ["gender.agree=bonita"] },
        { "mayor.open", "el pan de la tienda es buena", "unknown", false, ["gender.agree=bueno"] },
        { "mayor.open", "él es alto", "unknown", false, [] },
        { "mayor.open", "ella es alta", "unknown", false, [] },
        { "mayor.open", "ella es bonita", "unknown", false, [] },
        { "mayor.open", "él es médico", "unknown", false, [] },
        { "mayor.open", "ella es médico", "unknown", false, [] },
        { "mayor.open", "la casa es bonita", "unknown", false, [] },
        { "mayor.open", "el pan es comida", "unknown", false, [] },
        { "mayor.open", "la casa de los niños es bonita", "unknown", false, [] },
        { "mayor.open", "el pan de la tienda es bueno", "unknown", false, [] },
        { "mayor.open", "las casas de luz son bonitas", "unknown", false, [] },
        { "mayor.open", "el hermano de luz es alto", "unknown", false, [] },
        { "mayor.open", "luz es alta", "unknown", false, [] },
        { "mayor.open", "domingo es alto", "unknown", false, [] },
        { "mayor.open", "ellas son bonitas", "unknown", false, [] },
        { "farmer.open", "cuántos cuestan todo", "ask_total", true, ["noun.number=cuánto", "conj.person=cuesta"] },
        { "farmer.open", "cuántas cuestan todo", "ask_total", true, ["gender.agree=cuánto", "noun.number=cuánto", "conj.person=cuesta"] },
        { "mayor.open", "el nino es pequeno", "unknown", false, [] },
        { "mayor.open", "el niño es pequeño", "unknown", false, [] },
        { "farmer.open", "dos panes es caro", "unknown", false, ["conj.person=son", "noun.number=caros"] },
        { "farmer.open", "cuántas cuesta todo", "ask_total", true, ["gender.agree=cuánto", "noun.number=cuánto"] },
        { "baker.open", "dos panes es caro", "unknown", false, ["conj.person=son", "noun.number=caros"] },
        { "baker.open", "los panes es caro", "unknown", false, ["conj.person=son", "noun.number=caros"] },
        { "baker.open", "tres manzanas es cara", "unknown", false, ["conj.person=son", "noun.number=caras"] },
        { "farmer.open", "la manzana es roja", "describe", true, [] },
        { "farmer.open", "las manzanas son rojas", "describe", true, [] },
        { "farmer.open", "león es alto", "describe", true, [] },
        { "farmer.open", "ella es alta", "describe", true, [] },
        { "farmer.open", "yo soy alta", "describe", true, [] },
        { "farmer.open", "la luz es bonita", "describe", true, [] },
        { "farmer.open", "el león es grande", "describe", true, [] },
        { "mayor.open", "estoy contento", "unknown", false, [] },
        { "mayor.open", "mi casa es pequeña", "unknown", false, [] },
        { "mayor.open", "esto es agua", "name_object", true, [] }, // Z01
        { "mayor.open", "el resto de las manzanas son rojas", "unknown", false, [] },
        { "mayor.open", "el pan de las niñas es bueno", "unknown", false, [] },
        { "mayor.open", "las manzanas de luz son rojas", "unknown", false, [] },
        { "mayor.open", "usted es alta", "unknown", false, [] },
        { "mayor.open", "ustedes son altos", "unknown", false, [] },
        { "mayor.open", "las niñas están contentas", "unknown", false, [] },
        { "mayor.open", "son las tres", "unknown", false, [] },
        { "mayor.open", "la gente es amable", "unknown", false, [] },
        { "mayor.open", "mar es bonito", "unknown", false, [] },
    };

    [Theory]
    [MemberData(nameof(Rows))]
    public void TheLineIsGradedAsItWas(string prompt, string line, string intent, bool communicated, string[] errors) =>
        LineGrading.Check(prompt, line, intent, communicated, errors);
}
