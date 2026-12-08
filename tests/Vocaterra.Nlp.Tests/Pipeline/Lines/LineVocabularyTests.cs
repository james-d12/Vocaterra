namespace Vocaterra.Nlp.Pipeline.Tests;

/// <summary>Lines of Spanish graded at the game's own prompts on <c>content/game-v1</c> (the CLI's path): near misses and unknown words.</summary>
public class LineVocabularyTests
{
    // Near misses and unknown words: the word the line should have had, and a typed n for ñ.
    public static TheoryData<string, string, string, bool, string[]> Rows => new()
    {
        { "farmer.open", "¿cuántos son todo?", "ask_total", true, ["noun.number=cuánto", "conj.person=es"] }, // M75: no answer phrase is one slip away; the grammar errors name the words
        { "mayor.open", "tengo diez anos", "unknown", false, ["vocab.unknown"] },
        { "shopkeeper.need", "compré three manzanas", "state_action", true, ["vocab.unknown=tres"] },
        { "manana-en-el-pueblo.will_go", "mañana iré al glorp", "state_action", true, ["vocab.unknown=río"] },
        { "manana-en-el-pueblo.will_go", "glorp iré al río", "state_action", false, ["vocab.unknown"] },
        { "shopkeeper.need", "compré tres glorps", "unknown", false, ["vocab.unknown"] },
        { "first-words.hello", "me llamo ana", "unknown", false, [] }, // M78: a name after me llamo is no unknown word, at any prompt
        { "first-words.hello", "hola me llamo marta", "greet", true, [] },
        { "first-words.hello", "Pedro", "unknown", false, [] }, // M78: a lone capitalised word of a free line is a name
        { "first-words.hello", "soy pedro", "unknown", false, [] },
        { "first-words.hello", "hola, soy pedro", "greet", true, [] },
        { "first-words.hello", "hola pedro", "greet", true, [] },
        { "smith.open", "buenos días pedro", "unknown", false, [] }, // no intent takes a name the lexicon lacks after buenos días, but it is no unknown word
        { "first-words.hello", "quiero pedro", "unknown", false, ["vocab.unknown"] }, // M78: an unknown word anywhere else stays unknown
        { "first-words.hello", "hace pedro", "unknown", false, ["vocab.unknown"] },
        { "manana-en-el-pueblo.will_go", "pasado mañana iré al río con Mar", "state_action", true, [] }, // M75: correct Spanish, a word added to the answer: no near miss
        { "first-class.what", "cuál es esto", "ask_what", true, ["vocab.wrong=qué"] }, // M75: the near miss names its word
        { "farmer.open", "mi amigo se llama pedro", "ask_name", false, ["vocab.unknown"] },
        { "guide.lesson_name", "me llamo pedro", "unknown", false, [] }, // M78: a name after me llamo is no unknown word
    };

    [Theory]
    [MemberData(nameof(Rows))]
    public void TheLineIsGradedAsItWas(string prompt, string line, string intent, bool communicated, string[] errors) =>
        LineGrading.Check(prompt, line, intent, communicated, errors);
}
