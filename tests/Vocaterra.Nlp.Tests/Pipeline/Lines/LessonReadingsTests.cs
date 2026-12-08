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
        { "baker-open", "no haré pan", "state_action item=pan neg comm []" },
        { "baker-open", "haré pan", "state_action item=pan - comm []" },
        { "baker-open", "mañana no haré pan", "state_action item=pan neg comm []" },
        { "lesson-will-bake", "no haré pan", "state_action item=pan neg comm []" },
        { "farmer-open", "no es caro", "describe  neg comm []" },
        { "farmer-open", "es caro", "describe  - comm []" },
        { "farmer-open", "el pan no es caro", "describe object=pan neg comm []" },
        { "lesson-dear", "no es caro", "describe  neg comm []" },
        { "lesson-dear", "es caro", "describe  - comm []" },
        { "baker-open", "no quiero pan", "request_item item=pan neg comm []" },
        { "baker-open", "no tengo pan", "state_have item=pan neg comm []" },

        // A compound subject (item 5): the names are the subject, the item is the noun after the verb.
        { "lesson-they-ate", "luz y mar comieron pan", "state_action item=pan - comm []" },
        { "lesson-they-ate", "mateo y luz comieron pan", "state_action item=pan - comm []" },
        { "lesson-they-ate", "ellos comieron pan", "state_action item=pan - comm []" },
        { "lesson-they-ate", "luz y mar comió pan", "state_action item=pan - comm [conj.person=comieron]" },
        { "baker-open", "tú y yo comemos pan", "state_action item=pan - comm []" },
        { "baker-open", "hola, mateo y luz comieron pan", "state_action item=pan - comm []" },
        { "villager-open", "mar y yo fuimos a la panadería", "state_action place=panadería - comm []" },

        // Not a compound subject: two items stay two items, and a line with no subject is read as before.
        { "baker-open", "tengo pan y agua", "state_have item=pan - comm []" },
        { "baker-open", "luz quiero pan", "unknown  - NOTcomm []" },

        // «Me llamo X» at an open prompt (item 3) is the name exchange.
        { "baker-open", "me llamo mateo", "ask_name name=mateo - comm []" },
        { "farmer-open", "me llamo mateo", "ask_name name=mateo - comm []" },
        { "villager-open", "me llamo mateo", "ask_name name=mateo - comm []" },

        // M115: «buenas tardes» opens the line as one greeting, so a name and «por favor» after it do not make the line a request for «tardes» (O7, seed 9b58SDMSLkA1).
        { "smith-receive", "buenas tardes amor por favor", "greet  - comm []" },
    };

    [Theory]
    [MemberData(nameof(Rows))]
    public void TheLinesTheLessonsMetAreReadAsTheyShouldBe(string prompt, string line, string expected) =>
        Assert.Equal($"{prompt} | {line} => {expected}", $"{prompt} | {line} => {Heard(Evaluate(prompt, line))}");

    [Fact]
    public void OnlyTheLongestGreetingOpensTheLine_SoTheAnalyzerAndTheResolverAgree()
    {
        // M115 (the O7 seed 9b58SDMSLkA1): «buenas» alone, with «tardes» as the name after it and «amor» as an adjective, read the request grammar's
        // [NOUN:item] [ADJ]? por favor in the analyzer while the resolver read the greeting. The greeting grammar wins whichever order the grammars come in.
        const string Greet = "(buenos|buenas) (día|días|tardes|noches) [NOUN]?";
        const string Request = "[ART]? [NUM:qty]? [NOUN:item] [ADJ]? por favor";
        var bundle = TestSupport.Bundle;
        var normalized = bundle.Language.Normalizer.Normalize("buenas tardes amor por favor", Vocaterra.Nlp.Language.Tests.Intent.IntentFixtures.KeepArticles);
        var analyzer = new Vocaterra.Nlp.Language.Analysis.LinguisticAnalyzer(bundle.Lexicon, bundle.LanguageMorphology, bundle.Language, bundle.AnalysisRules);
        var grammars = bundle.Intents.Intents.SelectMany(static i => i.Grammars).Where(static g => g.Pattern is Greet or Request).ToArray();

        Assert.Equal(2, grammars.Length);
        Assert.Equal(Greet, analyzer.Analyze(normalized, grammars).MatchedGrammarId);
        Assert.Equal(Greet, analyzer.Analyze(normalized, [.. grammars.Reverse()]).MatchedGrammarId);
    }
}
