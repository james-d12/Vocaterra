namespace Vocaterra.Nlp.Pipeline.Tests;

/// <summary>Lines of Spanish graded at the game's own prompts on <c>content/game-v1</c> (the CLI's path): greetings and names.</summary>
public class LineGreetingsAndNamesTests
{
    // Greetings and names: correct lines stay clean; a name or a greeting the core alone does not take out of the line (the host does) is the host cases of the same topic.
    public static TheoryData<string, string, string, bool, string[]> Rows => new()
    {
        { "baker-open", "hola luz quiero dos panes", "request_item", true, [] }, // M113: the greeting and the name before a request leave the request
        { "farmer-open", "puedo pagar con fruta y con pan", "unknown", false, [] },
        { "smith-open", "me llamo domingo", "ask_name", true, [] },
        { "baker-open", "buenos días, quiero un pan", "request_item", true, [] }, // M113
        { "villager-open", "¿cómo está usted?", "ask_wellbeing", true, [] },
        { "villager-open", "¿cómo estáis vosotros?", "ask_wellbeing", true, [] },
        { "villager-open", "buenas tardes", "greet", true, [] },
        { "villager-open", "hola buenas tardes", "greet", true, [] },
        { "villager-open", "buenos días", "greet", true, [] },
        { "villager-open", "buenas noches", "greet", true, [] },
        { "villager-open", "buenos días senor", "greet", true, [] }, // M113: senor is read as señor (the accent restored), a noun, so a name after the greeting
        { "villager-open", "buenos días, señor", "greet", true, [] }, // M113
        { "farmer-open", "buenos días", "greet", true, [] },
        { "baker-open", "buenas tardes", "greet", true, [] },
        { "fisher-open", "cómo está usted", "ask_wellbeing", true, [] },
        { "lesson-hello", "buenos días", "greet", true, [] },
        { "villager-open", "cómo está usted", "ask_wellbeing", true, [] },
        { "villager-open", "cómo estás", "ask_wellbeing", true, [] },
        { "smith-open", "cómo está usted", "ask_wellbeing", true, [] },
        { "baker-open", "cómo estás", "ask_wellbeing", true, [] },
        { "lesson-hello", "cómo estás", "ask_wellbeing", true, [] },
        { "villager-open", "hola", "greet", true, [] },
        { "baker-open", "luz quiero pan", "unknown", false, [] },
        { "baker-open", "buenos días luz", "greet", true, [] }, // M113
        { "baker-open", "luz hará pan", "state_action", true, [] },
        { "baker-open", "luz y mar compraron pan", "state_action", true, [] },
        { "baker-open", "ayer compré pan para luz", "state_action", true, [] },
        { "baker-open", "gracias luz", "thank", true, [] },
        { "fisher-open", "mar pescaste en el río", "state_action", true, [] },
        { "fisher-open", "hola mar", "greet", true, [] },
        { "fisher-open", "mar está en el río", "unknown", false, [] },
        { "fisher-open", "mañana vendrá mar", "unknown", false, [] },
        { "smith-open", "domingo trabaja en la herrería", "state_action", true, [] },
        { "smith-open", "domingo tengo madera", "state_have", true, [] },
        { "smith-open", "qué hace domingo", "ask_activity", true, [] },

        // M113: a greeting that opens a line, and the name after it, leave the clause that follows its own reading; a greeting alone and the greetings that ask are as before.
        { "baker-open", "buenas tardes, luz", "greet", true, [] },
        { "farmer-open", "hola, león", "greet", true, [] },
        { "farmer-open", "buenos días, domingo", "greet", true, [] },
        { "baker-open", "hola, mateo", "greet", true, [] }, // greet's own keyword rule, as before
        { "baker-open", "buenas tardes, mateo, quiero pan", "unknown", false, [] }, // a name the lexicon lacks before a clause is the host's to take out
        { "baker-open", "hola, quiero pan", "request_item", true, [] },
        { "baker-open", "hola, luz, quiero pan", "request_item", true, [] },
        { "farmer-open", "buenos días, quiero una manzana", "request_item", true, [] },
        { "baker-open", "hola, quiero vender madera", "offer_item", true, [] },
        { "baker-open", "hola, ¿qué tal?", "ask_wellbeing", true, [] },
        { "baker-open", "hola, me llamo mateo", "ask_name", true, [] },
        { "baker-open", "hola", "greet", true, [] },
        { "farmer-open", "hola, yo quiere pan", "request_item", true, ["conj.person=quiero"] },
    };

    [Theory]
    [MemberData(nameof(Rows))]
    public void TheLineIsGradedAsItWas(string prompt, string line, string intent, bool communicated, string[] errors) =>
        LineGrading.Check(prompt, line, intent, communicated, errors);
}
