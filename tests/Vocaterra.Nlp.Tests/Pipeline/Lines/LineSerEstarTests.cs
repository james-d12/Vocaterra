namespace Vocaterra.Nlp.Pipeline.Tests;

/// <summary>Lines of Spanish graded at the game's own prompts on <c>content/game-v1</c> (the CLI's path): ser against estar.</summary>
public class LineSerEstarTests
{
    // Ser and estar: the verb for place and for state; the wrong one keeps ser_estar.
    public static TheoryData<string, string, string, bool, string[]> Rows => new()
    {
        { "mayor.open", "la tienda es cerca del río", "unknown", false, ["ser_estar=está"] },
        { "mayor.open", "son cerca", "unknown", false, ["ser_estar=están"] },
        { "mayor.open", "son lejos", "unknown", false, ["ser_estar=están"] },
        { "mayor.open", "la tienda es en el pueblo", "unknown", false, ["ser_estar=está"] },
        { "mayor.open", "la herrería es en la plaza", "unknown", false, ["ser_estar=está"] },
        { "mayor.open", "mi casa es en el pueblo", "unknown", false, ["ser_estar=está"] },
        { "mayor.open", "el pan es en la tienda", "unknown", false, ["ser_estar=está"] },
        { "mayor.open", "ella es en la tienda", "unknown", false, ["ser_estar=está"] },
        { "mayor.open", "la tienda era en el pueblo", "unknown", false, ["ser_estar=estaba"] },
        { "mayor.open", "yo soy en casa", "unknown", false, ["ser_estar=estoy"] },
        { "mayor.open", "los niños son en el río", "unknown", false, ["ser_estar=están"] },
    };

    [Theory]
    [MemberData(nameof(Rows))]
    public void TheLineIsGradedAsItWas(string prompt, string line, string intent, bool communicated, string[] errors) =>
        LineGrading.Check(prompt, line, intent, communicated, errors);
}
