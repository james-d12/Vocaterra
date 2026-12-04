using Vocaterra.Nlp.Asr;
using Vocaterra.Nlp.Core.Prompts;
using Vocaterra.Nlp.Core.Stages;
using Vocaterra.Nlp.Core.Verdicts;

namespace Vocaterra.Nlp.Pipeline.Tests;

/// <summary>
/// Z01 (core M102): the Spanish of the game's opening, read at the prompts of <c>content/game-v1</c> through the whole pipeline: naming without an article and in the
/// negative, «mucho gusto» and «encantado» as a greeting, «soy» with a name, «¿y tú?» alone, and the lines that must keep the reading they had. Each row is the
/// prompt, the line, the intent, whether it was communicated, the slots as <c>name=value</c> and the errors as <c>tag</c> or <c>tag=expected</c>.
/// </summary>
public class OpeningLinesTests
{
    private static string Describe(string prompt, string line, string intent, bool communicated, string[] slots, string[] errors) =>
        $"{prompt} | {line} => {intent} communicated={communicated} slots=[{string.Join(' ', slots)}] errors=[{string.Join(' ', errors)}]";

    private static void Check(string prompt, string line, string intent, bool communicated, string[] slots, string[] errors)
    {
        var spec = TestSupport.Bundle.Prompts[prompt];
        var verdict = TestSupport.Pipeline(line, spec.Mode).Evaluate(TestSupport.Clip(), spec, TestSupport.Context(agentId: spec.AgentId ?? "player")).Verdict;
        var heard = verdict.Slots.Select(static pair => pair.Key + "=" + pair.Value).ToArray();

        Assert.Equal(Describe(prompt, line, intent, communicated, slots, errors), Describe(prompt, line, verdict.Intent.Value, verdict.Communicated, heard, LineGrading.ErrorsOf(verdict)));
    }

    // Naming a thing without an article (a mass noun takes none), with it, and in the negative; the wrong article is graded as before.
    public static TheoryData<string, string, string, bool, string[], string[]> Naming => new()
    {
        { "guide-open", "es madera", "name_object", true, ["object=madera"], [] },
        { "guide-review", "es madera", "name_object", true, ["object=madera"], [] },
        { "guide-open", "es agua", "name_object", true, ["object=agua"], [] },
        { "villager-open", "es agua", "name_object", true, ["object=agua"], [] },
        { "guide-open", "esto es madera", "name_object", true, ["object=madera"], [] },
        { "guide-review", "esto es madera", "name_object", true, ["object=madera"], [] },
        { "guide-open", "eso es agua", "name_object", true, ["object=agua"], [] },
        { "guide-open", "no es agua", "name_object", true, ["object=agua"], [] },
        { "guide-open", "no es madera", "name_object", true, ["object=madera"], [] },
        { "guide-review", "no es una fruta", "name_object", true, ["object=fruta"], [] },
        { "guide-open", "es la madera", "name_object", true, ["object=madera"], [] },
        { "guide-open", "es una fruta", "name_object", true, ["object=fruta"], [] },
        { "guide-open", "es un agua", "name_object", true, ["object=agua"], [] },
        { "guide-open", "es el fruta", "name_object", true, ["object=fruta"], ["gender.agree=la"] },
        { "guide-open", "es una árbol", "name_object", true, ["object=árbol"], ["gender.agree=un"] },
    };

    // An article-less name is for a mass noun: a word that is also an adjective after «es» is a description, not a naming.
    public static TheoryData<string, string, string, bool, string[], string[]> NotNamings => new()
    {
        { "villager-open", "ella es alta", "unknown", false, [], [] },
        { "villager-open", "luz es alta", "unknown", false, [], [] },
        { "villager-open", "es grande", "unknown", false, [], [] },
        { "villager-open", "esto es caro", "unknown", false, [], [] },
        { "guide-open", "es mi casa", "unknown", false, [], [] },
        { "farmer-open", "es grande", "describe", true, [], [] },
        { "farmer-open", "la manzana es roja", "describe", true, ["object=manzana"], [] },
    };

    [Theory]
    [MemberData(nameof(NotNamings))]
    public void AnAdjectiveAfterEsIsNoNaming(string prompt, string line, string intent, bool communicated, string[] slots, string[] errors) =>
        Check(prompt, line, intent, communicated, slots, errors);

    [Theory]
    [MemberData(nameof(Naming))]
    public void ANamedThingReadsAsNameObject(string prompt, string line, string intent, bool communicated, string[] slots, string[] errors) =>
        Check(prompt, line, intent, communicated, slots, errors);

    // The questions stay questions, whatever the new statements read as.
    public static TheoryData<string, string, string, bool, string[], string[]> Questions => new()
    {
        { "guide-open", "qué es esto", "ask_what", true, [], [] },
        { "guide-open", "qué es eso", "ask_what", true, [], [] },
        { "guide-review", "cómo se llama esto", "ask_what", true, [], [] },
        { "guide-open", "cómo se llama eso", "ask_what", true, [], [] },
        { "guide-open", "y esto", "ask_what", true, [], [] },
    };

    [Theory]
    [MemberData(nameof(Questions))]
    public void TheQuestionsStayAskWhat(string prompt, string line, string intent, bool communicated, string[] slots, string[] errors) =>
        Check(prompt, line, intent, communicated, slots, errors);

    // At a prompt that allows deny and not name_object, the negative stays a plain no.
    public static TheoryData<string, string, string, bool, string[], string[]> YesNo => new()
    {
        { "lesson-yesno", "no es agua", "deny", true, [], [] },
        { "lesson-yesno", "no es madera", "deny", true, [], [] },
        { "lesson-yesno", "no", "deny", true, [], [] },
        { "lesson-yesno", "sí", "confirm", true, [], [] },
    };

    [Theory]
    [MemberData(nameof(YesNo))]
    public void TheNegativeStaysDenyWhereNameObjectIsNotAllowed(string prompt, string line, string intent, bool communicated, string[] slots, string[] errors) =>
        Check(prompt, line, intent, communicated, slots, errors);

    // «Mucho gusto» and «encantado», said by anyone, are a greeting; liking something stays state_like.
    public static TheoryData<string, string, string, bool, string[], string[]> Pleasantries => new()
    {
        { "farmer-open", "mucho gusto", "greet", true, [], [] },
        { "smith-open", "mucho gusto", "greet", true, [], [] },
        { "guide-open", "mucho gusto", "greet", true, [], [] },
        { "villager-open", "mucho gusto", "greet", true, [], [] },
        { "villager-open", "encantado", "greet", true, [], [] },
        { "villager-open", "encantada", "greet", true, [], [] },
        { "smith-open", "encantado", "greet", true, [], [] },
        { "farmer-open", "encantada", "greet", true, [], [] },
        { "guide-open", "mucho gusto luna", "greet", true, [], [] },
        { "farmer-open", "mucho gusto luz", "greet", true, [], [] },
        { "villager-open", "encantado luna", "greet", true, [], [] },
        { "farmer-open", "me gusta el pan", "state_like", true, ["item=pan"], [] },
        { "farmer-open", "me gustan las manzanas", "state_like", true, ["item=manzana"], [] },
        { "farmer-open", "me gustó el pan", "state_like", true, ["item=pan"], [] },
    };

    [Theory]
    [MemberData(nameof(Pleasantries))]
    public void NiceToMeetYouIsAGreeting(string prompt, string line, string intent, bool communicated, string[] slots, string[] errors) =>
        Check(prompt, line, intent, communicated, slots, errors);

    // «Soy» with a name reads like «me llamo»; «soy» with an article, a place, an adjective or a state keeps the reading it had.
    public static TheoryData<string, string, string, bool, string[], string[]> SoyWithAName => new()
    {
        { "farmer-open", "soy james", "ask_name", true, ["name=james"], [] },
        { "farmer-open", "yo soy ana", "ask_name", true, ["name=ana"], [] },
        { "smith-open", "soy siobhan", "ask_name", true, ["name=siobhan"], [] },
        { "smith-open", "soy sam", "ask_name", true, ["name=sam"], [] },
        { "farmer-open", "soy maría", "ask_name", true, ["name=maría"], [] },
        { "farmer-open", "me llamo james", "ask_name", true, ["name=james"], [] },
        { "farmer-open", "me llamo siobhan", "ask_name", true, ["name=siobhan"], [] },
        { "farmer-open", "me llamo", "ask_name", true, [], [] },
        { "farmer-open", "soy", "unknown", false, [], [] },
        { "villager-open", "soy el herrero", "name_object", true, ["object=herrero"], [] },
        { "guide-open", "soy el granjero", "name_object", true, ["object=granjero"], [] },
        { "lesson-who", "soy el herrero", "name_object", true, ["object=herrero"], [] },
        { "farmer-open", "soy alto", "describe", true, [], [] },
        { "farmer-open", "soy cansado", "describe", true, [], ["ser_estar=estoy"] },
        { "farmer-open", "estoy bien", "state_wellbeing", true, [], [] },
    };

    [Theory]
    [MemberData(nameof(SoyWithAName))]
    public void SoyWithANameReadsLikeMeLlamo(string prompt, string line, string intent, bool communicated, string[] slots, string[] errors) =>
        Check(prompt, line, intent, communicated, slots, errors);

    // «¿Y tú?» alone is the question back, where the prompt allows it; «y tú» after an answer still is.
    public static TheoryData<string, string, string, bool, string[], string[]> AndYou => new()
    {
        { "farmer-open", "y tú", "ask_wellbeing", true, [], [] },
        { "farmer-open", "¿y tú?", "ask_wellbeing", true, [], [] },
        { "smith-open", "y usted", "ask_wellbeing", true, [], [] },
        { "villager-open", "y tú", "ask_wellbeing", true, [], [] },
        { "guide-open", "y tú", "ask_wellbeing", true, [], [] },
        { "farmer-open", "bien gracias y tú", "ask_wellbeing", true, [], [] },
        { "farmer-open", "muy bien y tú", "ask_wellbeing", true, [], [] },
        { "farmer-open", "qué tal", "ask_wellbeing", true, [], [] },
    };

    [Theory]
    [MemberData(nameof(AndYou))]
    public void AndYouAloneIsAskWellbeing(string prompt, string line, string intent, bool communicated, string[] slots, string[] errors) =>
        Check(prompt, line, intent, communicated, slots, errors);

    // The natural lines of the NPC prompts keep the reading they had.
    public static TheoryData<string, string, string, bool, string[], string[]> Unchanged => new()
    {
        { "villager-open", "hola", "greet", true, [], [] },
        { "villager-open", "buenos días", "greet", true, [], [] },
        { "villager-open", "hola luna", "greet", true, [], [] },
        { "farmer-open", "me llamo domingo", "ask_name", true, ["name=domingo"], [] },
        { "smith-open", "cómo te llamas", "ask_name", true, [], [] },
        { "guide-open", "quiero agua por favor", "state_want", true, ["item=agua"], [] },
        { "guide-open", "no tengo pan", "state_have", true, ["item=pan"], [] },
        { "guide-open", "tengo madera", "state_have", true, ["item=madera"], [] },
    };

    [Theory]
    [MemberData(nameof(Unchanged))]
    public void ANaturalLineKeepsItsReading(string prompt, string line, string intent, bool communicated, string[] slots, string[] errors) =>
        Check(prompt, line, intent, communicated, slots, errors);
}

/// <summary>
/// Z01 (core M102): host phrases. A turn may carry extra phrases that a constrained recognition adds to its answer set's grammar (the game passes «me llamo Sam» and
/// «soy Sam»). They are merged before <see cref="GrammarBuilder.BuildList"/>, normalized like the rest, ignored in open mode, and the same request gives the same grammar.
/// </summary>
public class HostPhraseTests
{
    private const string Constrained = "lesson-yesno";

    private static (ScriptedWordRecognizer Recognizer, UtterancePipeline Pipeline) Scripted(RecognitionMode mode)
    {
        var recognizer = new ScriptedWordRecognizer(TestSupport.Asr("sí", mode));
        var pipeline = new UtterancePipeline(new PipelineServices(recognizer, null, null, null, TestSupport.Bundle));
        return (recognizer, pipeline);
    }

    private static PromptSpec Prompt(string id) => TestSupport.Bundle.Prompts[id];

    private static IReadOnlyList<string> GrammarOf(RecognitionRequest? request) => request!.GrammarPhrases;

    [Fact]
    public void HostPhrasesJoinTheAnswerSetsGrammarNormalizedAndSorted()
    {
        var (recognizer, pipeline) = Scripted(RecognitionMode.Constrained);
        var prompt = Prompt(Constrained);
        pipeline.Analyze(TestSupport.Clip(), prompt);
        var without = GrammarOf(recognizer.LastRequest);

        pipeline.Analyze(TestSupport.Clip(), prompt, ["Me llamo Siobhan.", "soy  SIOBHAN", "me llamo siobhan"]);
        var with = GrammarOf(recognizer.LastRequest);

        Assert.Contains("me llamo siobhan", with);
        Assert.Contains("soy siobhan", with);
        Assert.Equal(1, with.Count(static phrase => phrase == "me llamo siobhan"));
        Assert.Equal(without.Count + 2, with.Count);
        Assert.Equal(GrammarBuilder.UnknownToken, with[^1]);
        Assert.Equal(with.Take(with.Count - 1).Order(StringComparer.Ordinal), with.Take(with.Count - 1));
        Assert.True(without.All(with.Contains));
    }

    [Fact]
    public void TheSameRequestGivesTheSameGrammarWhateverTheOrderOfThePhrases()
    {
        var (recognizer, pipeline) = Scripted(RecognitionMode.Constrained);
        var prompt = Prompt(Constrained);

        pipeline.Analyze(TestSupport.Clip(), prompt, ["soy sam", "me llamo sam"]);
        var first = GrammarOf(recognizer.LastRequest);
        pipeline.Analyze(TestSupport.Clip(), prompt, ["me llamo sam", "soy sam"]);
        var second = GrammarOf(recognizer.LastRequest);
        pipeline.Analyze(TestSupport.Clip(), prompt, ["soy sam", "me llamo sam"]);

        Assert.Equal(first, second);
        Assert.Equal(first, GrammarOf(recognizer.LastRequest));
    }

    [Fact]
    public void NoHostPhrasesOrEmptyOnesLeaveTheGrammarAsItWas()
    {
        var (recognizer, pipeline) = Scripted(RecognitionMode.Constrained);
        var prompt = Prompt(Constrained);

        pipeline.Analyze(TestSupport.Clip(), prompt);
        var plain = GrammarOf(recognizer.LastRequest);
        pipeline.Analyze(TestSupport.Clip(), prompt, []);
        var empty = GrammarOf(recognizer.LastRequest);
        pipeline.Analyze(TestSupport.Clip(), prompt, ["", "  ", "[unk]", "...", "?"]);
        var blank = GrammarOf(recognizer.LastRequest);

        Assert.Equal(plain, empty);
        Assert.Equal(plain, blank);
    }

    [Fact]
    public void AnOpenRecognitionIgnoresThem()
    {
        var (recognizer, pipeline) = Scripted(RecognitionMode.Open);
        var prompt = Prompt("villager-open");

        pipeline.Analyze(TestSupport.Clip(), prompt, ["me llamo sam"]);

        Assert.Equal(RecognitionMode.Open, recognizer.LastRequest!.Mode);
        Assert.Empty(recognizer.LastRequest.GrammarPhrases);
    }

    [Fact]
    public void EvaluateAndTraceCarryThemToo()
    {
        var (recognizer, pipeline) = Scripted(RecognitionMode.Constrained);
        var prompt = Prompt(Constrained);
        var context = TestSupport.Context(agentId: prompt.AgentId ?? "player");

        pipeline.Evaluate(TestSupport.Clip(), prompt, context, ["soy sam"]);
        Assert.Contains("soy sam", GrammarOf(recognizer.LastRequest));

        pipeline.Trace(TestSupport.Clip(), prompt, context, ["me llamo sam"]);
        Assert.Contains("me llamo sam", GrammarOf(recognizer.LastRequest));
    }

    [Fact]
    public void AHostPhraseOnlyWidensTheGrammarTheVerdictIsTheLineRecognized()
    {
        var (_, pipeline) = Scripted(RecognitionMode.Constrained);
        var prompt = Prompt(Constrained);
        var context = TestSupport.Context(agentId: prompt.AgentId ?? "player");

        var plain = pipeline.Evaluate(TestSupport.Clip(), prompt, context).Verdict;
        var widened = pipeline.Evaluate(TestSupport.Clip(), prompt, context, ["me llamo sam"]).Verdict;

        Assert.Equal(CanonicalJsonOf(plain), CanonicalJsonOf(widened));
    }

    [Fact]
    public void ANullHostPhraseIsRefused()
    {
        var (_, pipeline) = Scripted(RecognitionMode.Constrained);

        Assert.Throws<ArgumentNullException>(() => pipeline.Analyze(TestSupport.Clip(), Prompt(Constrained), [null!]));
    }

    private static string CanonicalJsonOf(Verdict verdict) => Vocaterra.Nlp.Core.Determinism.CanonicalJson.Serialize(verdict);
}
