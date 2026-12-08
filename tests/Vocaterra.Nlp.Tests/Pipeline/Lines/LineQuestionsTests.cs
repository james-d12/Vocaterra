namespace Vocaterra.Nlp.Pipeline.Tests;

/// <summary>Lines of Spanish graded at the game's own prompts on <c>content/game-v1</c> (the CLI's path): questions.</summary>
public class LineQuestionsTests
{
    // Questions: a question is understood at the prompts that take it, with or without its marks and accents; a wrong person keeps its tag.
    public static TheoryData<string, string, string, bool, string[]> Rows => new()
    {
        { "baker.open", "¿quiere usted comprar pan?", "state_action", true, [] },
        { "farmer.open", "¿va usted a comprar fruta?", "state_action", true, [] },
        { "mayor.open", "ellas adónde van", "ask_how", true, [] },
        { "smith.open", "¿cómo se llama usted?", "ask_name", true, [] },
        { "fisher.open", "¿dónde está la panadería?", "ask_directions", true, [] },
        { "mayor.open", "¿dónde es la fiesta?", "ask_directions", true, [] },
        { "mayor.open", "¿es en serio?", "unknown", false, [] },
        { "mayor.open", "¿dónde estás tú?", "unknown", false, [] },
        { "mayor.open", "¿qué quieres tú?", "unknown", false, [] },
        { "mayor.open", "¿dónde vive usted?", "unknown", false, [] },
        { "first-words.hello", "¿qué haces tú?", "unknown", false, [] },
        { "mayor.open", "¿dónde están ustedes?", "unknown", false, [] },
        { "first-words.hello", "¿cómo te llamas tú?", "unknown", false, [] },
        { "mayor.open", "¿quién eres tú?", "unknown", false, [] },
        { "mayor.open", "¿dónde están tú y luz?", "ask_directions", true, [] },
        { "mayor.open", "qué quieres yo te doy pan", "unknown", false, [] },
        { "mayor.open", "¿cómo es tu casa?", "unknown", false, [] },
        { "mayor.open", "¿dónde está la herrería?", "ask_directions", true, [] },
        { "mayor.open", "¿qué es esto?", "unknown", false, [] },
        { "farmer.lesson_like_bread", "¿te gusta?", "state_like", true, [] },
        { "farmer.open", "me llamo ana", "ask_name", true, [] },
        { "smith.open", "me llamo luis", "ask_name", true, [] },
        { "farmer.open", "¿te gustan las manzanas?", "state_like", true, [] },
        { "smith.open", "cómo te llamas", "ask_name", true, [] },
        { "smith.open", "qué haces", "ask_activity", true, [] },
        { "smith.open", "qué haces tú", "ask_activity", true, [] },
        { "smith.open", "qué hace usted", "ask_activity", true, [] },
        { "smith.open", "en qué trabajas", "ask_activity", true, [] },
        { "farmer.open", "qué haces", "ask_activity", true, [] },
        { "first-words.hello", "qué haces", "unknown", false, [] },
        { "smith.open", "me llamo ana", "ask_name", true, [] },
        { "smith.open", "dónde trabajas", "ask_activity", true, [] },
        { "farmer.open", "en qué trabaja usted", "ask_activity", true, [] },
        { "guide.open", "cómo hago una antorcha", "ask_craft", true, [] },
        { "guide.open", "cómo se hace una antorcha", "ask_craft", true, [] },
        { "guide.open", "quiero hacer una antorcha", "ask_craft", true, [] },
        { "guide.open", "qué necesito para una antorcha", "ask_craft", true, [] },
        { "mayor.open", "cómo es la manzana", "ask_how", true, [] },
        { "mayor.open", "dónde está la herrería", "ask_directions", true, [] },
        { "first-words.hello", "cómo te llamas", "unknown", false, [] },
        { "first-words.hello", "cómo se llama usted", "unknown", false, [] },
        { "mayor.open", "qué compró luz", "state_action", true, [] },
        { "mayor.open", "qué vas a hacer mañana", "ask_activity", true, [] }, // Z06d: a core gap: the mayor takes ask_activity now, and «qué vas a hacer mañana» (a question about tomorrow) reads as «qué haces»; the smith and the farmer already read it so
    };

    [Theory]
    [MemberData(nameof(Rows))]
    public void TheLineIsGradedAsItWas(string prompt, string line, string intent, bool communicated, string[] errors) =>
        LineGrading.Check(prompt, line, intent, communicated, errors);
}
