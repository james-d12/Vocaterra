using Vocaterra.Nlp.Core.Verdicts;

namespace Vocaterra.Nlp.Pipeline.Tests;

/// <summary>
/// M113: the readings the game's lessons 11 to 13 met at the open prompts and the lesson prompts. A negated future and a negated description read as their plain
/// intents with <c>Negated</c> true (as M106 does for «no quiero comprar pan»); two names joined by «y» before the verb are the subject, not the item (the item of
/// «Luz y Mar comieron pan» is <c>pan</c>); «me llamo X» at an open prompt is <c>ask_name</c>, the name exchange the lesson 1 phrases give it.
/// </summary>
public class LessonReadingsTests
{
    private static Verdict Evaluate(string prompt, string line)
    {
        var spec = TestSupport.Bundle.Prompts[prompt];
        return TestSupport.Pipeline(line, spec.Mode).Evaluate(TestSupport.Clip(), spec, TestSupport.Context(agentId: spec.AgentId ?? "player")).Verdict;
    }

    private static string Heard(Verdict v) =>
        $"{v.Intent.Value} {string.Join(',', v.Slots.Select(static slot => slot.Key + "=" + slot.Value))} {(v.Negated ? "neg" : "-")} {(v.Communicated ? "comm" : "NOTcomm")} [{string.Join(' ', LineGrading.ErrorsOf(v))}]";

    public static TheoryData<string, string, string> Rows => new()
    {
        // The negated future and description (item 4), and their plain forms as before.
        { "baker.open", "no haré pan", "state_action item=pan neg comm []" },
        { "baker.open", "haré pan", "state_action item=pan - comm []" },
        { "baker.open", "mañana no haré pan", "state_action item=pan neg comm []" },
        { "manana-en-el-pueblo.will_bake", "no haré pan", "state_action item=pan neg comm []" },
        { "farmer.open", "no es caro", "describe  neg comm []" },
        { "farmer.open", "es caro", "describe  - comm []" },
        { "farmer.open", "el pan no es caro", "describe object=pan neg comm []" },
        { "el-mercado.dear", "no es caro", "describe  neg comm []" },
        { "el-mercado.dear", "es caro", "describe  - comm []" },
        { "baker.open", "no quiero pan", "request_item item=pan neg comm []" },
        { "baker.open", "no tengo pan", "state_have item=pan neg comm []" },

        // A compound subject (item 5): the names are the subject, the item is the noun after the verb.
        { "ayer-en-el-pueblo.they_ate", "luz y mar comieron pan", "state_action item=pan - comm []" },
        { "ayer-en-el-pueblo.they_ate", "mateo y luz comieron pan", "state_action item=pan - comm []" },
        { "ayer-en-el-pueblo.they_ate", "ellos comieron pan", "state_action item=pan - comm []" },
        { "ayer-en-el-pueblo.they_ate", "luz y mar comió pan", "state_action item=pan - comm [conj.person=comieron]" },
        { "baker.open", "tú y yo comemos pan", "state_action item=pan - comm []" },
        { "baker.open", "hola, mateo y luz comieron pan", "state_action item=pan - comm []" },
        { "mayor.open", "mar y yo fuimos a la panadería", "state_action place=panadería - comm []" },

        // Not a compound subject: two items stay two items, and a line with no subject is read as before.
        { "baker.open", "tengo pan y agua", "state_have item=pan - comm []" },
        { "baker.open", "luz quiero pan", "unknown  - NOTcomm []" },

        // «Me llamo X» at an open prompt (item 3) is the name exchange.
        { "baker.open", "me llamo mateo", "ask_name name=mateo - comm []" },
        { "farmer.open", "me llamo mateo", "ask_name name=mateo - comm []" },
        { "mayor.open", "me llamo mateo", "ask_name name=mateo - comm []" },

        // M115: «buenas tardes» opens the line as one greeting, so a name and «por favor» after it do not make the line a request for «tardes» (O7, seed 9b58SDMSLkA1).
        { "smith.receive", "buenas tardes amor por favor", "greet  - comm []" },

        // M116: a greeting followed by words another intent reads is read as that intent (the greeting taken as the leading greeting); greet keeps the line only when
        // a name or a form of address is all that follows it.
        { "mayor.open", "buenos días, gracias", "thank  - comm []" },
        { "mayor.open", "buenas tardes, gracias", "thank  - comm []" },
        { "mayor.open", "buen día, gracias", "thank  - comm []" },
        { "mayor.open", "hola, gracias", "thank  - comm []" },
        { "shopkeeper.need", "buenos días, pan por favor", "request_item item=pan - comm []" },
        { "mayor.open", "buenas tardes, agua por favor", "request_item item=agua - comm []" },
        { "shopkeeper.need", "hola, agua por favor", "request_item item=agua - comm []" },
        { "baker.open", "buenas tardes, dos panes por favor", "request_item item=pan,qty=2 - comm []" },
        { "baker.open", "buenas tardes, Luz", "greet  - comm []" },
        { "farmer.open", "buenos días, León", "greet  - comm []" },
        { "mayor.open", "hola, Luna", "greet  - comm []" },
        { "mayor.open", "hola amigo", "greet  - comm []" },
        { "mayor.open", "buenas tardes, señor", "greet  - comm []" },
        { "mayor.open", "buenos días", "greet  - comm []" },
        { "mayor.open", "buenas", "greet  - comm []" },
        { "mayor.open", "buen día", "greet  - comm []" },
        { "mayor.open", "buenos día", "greet  - comm [noun.number=días]" },
        { "shopkeeper.need", "hola, pan", "greet  - comm []" },
        { "shopkeeper.need", "hola, señor", "greet  - comm []" },
        { "el-mercado.sell", "Hola, quiero vender madera", "offer_item item=madera - comm []" },
    };

    [Theory]
    [MemberData(nameof(Rows))]
    public void TheLinesTheLessonsMetAreReadAsTheyShouldBe(string prompt, string line, string expected) =>
        Assert.Equal($"{prompt} | {line} => {expected}", $"{prompt} | {line} => {Heard(Evaluate(prompt, line))}");

    [Fact]
    public void OnlyTheLongestGreetingOpensTheLine_SoTheAnalyzerAndTheResolverAgree()
    {
        // M115 (the O7 seed 9b58SDMSLkA1): «buenas» alone, with «tardes» as the name after it and «amor» as an adjective, read the request grammar's
        // [NOUN:item] [ADJ]? por favor in the analyzer while the resolver read the greeting. One grammar wins whichever order the grammars come in. M116: with the two grammars alone it is the request, whose clause «amor por favor» the greeting grammar's name
        // does not count (at a prompt that allows no request, «smith.receive» above, the line is still the greeting).
        const string Greet = "(buenos|buenas) (día|días|tardes|noches) [NOUN]?";
        const string Request = "[ART]? [NUM:qty]? [NOUN:item] [ADJ]? por favor";
        var bundle = TestSupport.Bundle;
        var normalized = bundle.Language.Normalizer.Normalize("buenas tardes amor por favor", Vocaterra.Nlp.Language.Tests.Intent.IntentFixtures.KeepArticles);
        var analyzer = new Vocaterra.Nlp.Language.Analysis.LinguisticAnalyzer(bundle.Lexicon, bundle.LanguageMorphology, bundle.Language, bundle.AnalysisRules);
        var grammars = bundle.Intents.Intents.SelectMany(static i => i.Grammars).Where(static g => g.Pattern is Greet or Request).ToArray();

        Assert.Equal(2, grammars.Length);
        Assert.Equal(Request, analyzer.Analyze(normalized, grammars).MatchedGrammarId);
        Assert.Equal(Request, analyzer.Analyze(normalized, [.. grammars.Reverse()]).MatchedGrammarId);
    }
}
