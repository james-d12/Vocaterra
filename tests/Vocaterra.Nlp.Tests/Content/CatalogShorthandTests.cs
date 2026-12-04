using System.Text.Json;
using System.Text.Json.Nodes;
using Vocaterra.Nlp.Core.Determinism;
using Vocaterra.Nlp.Core.Prompts;
using Vocaterra.Nlp.Language.Matching;
using Vocaterra.Nlp.Response.Templates;

namespace Vocaterra.Nlp.Content.Tests;

/// <summary>CL03 (M110): the defaults and includes of the dialogue, answer-set and prompt files and their converters, on small files.</summary>
public class CatalogShorthandTests
{
    private static string Canon(DialogueCatalog catalog)
    {
        return catalog.ToJson();
    }

    private static string Canon(IEnumerable<PromptSpec> prompts)
    {
        return CanonicalJson.Serialize(prompts.ToList());
    }

    private static IReadOnlyDictionary<string, string> Lists(params (string Id, string Text)[] lists)
    {
        return lists.ToDictionary(static list => list.Id, static list => list.Text, StringComparer.Ordinal);
    }

    // ---- dialogue

    [Fact]
    public void ADialoguePoolWithoutAPoolIdAndLinesWithoutLineIdsGetTheDefaults()
    {
        var catalog = DialogueShorthand.Expand("""{ "pools": { "hello": { "variants": [ { "text": "Hola" }, { "text": "Buenas" } ] } } }""");

        var pool = catalog.Pools["hello"];
        Assert.Equal("hello", pool.PoolId);
        Assert.Equal(["hello.1", "hello.2"], pool.Variants.Select(static line => line.LineId));
    }

    [Fact]
    public void AGivenPoolIdAndLineIdAreKept_AndTheDefaultLineIdUsesTheGivenPoolId_AndThePositionInTheFile()
    {
        var catalog = DialogueShorthand.Expand("""
            { "pools": { "hello": { "poolId": "greeting", "variants": [ { "lineId": "old.7", "text": "Hola" }, { "text": "Buenas" }, { "lineId": "greeting.3", "text": "Qué tal" } ] } } }
            """);

        var pool = catalog.Pools["hello"];
        Assert.Equal("greeting", pool.PoolId);
        Assert.Equal(["old.7", "greeting.2", "greeting.3"], pool.Variants.Select(static line => line.LineId));
    }

    [Fact]
    public void ALongFormFileLoadsToTheSameCatalogAsBefore()
    {
        const string longForm = """{ "pools": { "a": { "poolId": "a", "variants": [ { "lineId": "a.1", "text": "x" } ] } } }""";

        Assert.Equal(DialogueCatalog.FromJson(longForm), DialogueShorthand.Expand(longForm));
    }

    [Fact]
    public void ADefaultLineIdThatMeetsAGivenOneIsADuplicate()
    {
        var ex = Assert.Throws<ArgumentException>(() => DialogueShorthand.Expand("""{ "pools": { "a": { "variants": [ { "lineId": "a.2", "text": "x" }, { "text": "y" } ] } } }"""));

        Assert.Contains("Duplicate line id 'a.2'", ex.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("""{ "pools": { "a": { "variants": [ { "text": "x" } ] }, "a": { "variants": [ { "text": "y" } ] } } }""")]
    [InlineData("""{ "pools": { "a": { "variants": [ { "text": "x" } ] } }, "other": 1 }""")]
    [InlineData("""{ "pools": [] }""")]
    [InlineData("""{ }""")]
    public void AMalformedDialogueFileIsRefused(string json)
    {
        Assert.Throws<JsonException>(() => DialogueShorthand.Expand(json));
    }

    [Fact]
    public void TheDialogueConverterDropsTheDefaultedIdsAndKeepsTheOthers_AndTheResultLoadsBack()
    {
        var catalog = DialogueCatalog.FromJson("""
            { "pools": {
              "a": { "poolId": "a", "variants": [ { "lineId": "a.1", "text": "x" }, { "lineId": "a.2", "text": "y" } ] },
              "b": { "poolId": "other", "variants": [ { "lineId": "other.1", "text": "x" }, { "lineId": "b.9", "text": "y" } ] } } }
            """);

        var text = DialogueShorthand.Convert(catalog);
        var pools = JsonNode.Parse(text)!["pools"]!;

        Assert.Null(pools["a"]!["poolId"]);
        Assert.Null(pools["a"]!["variants"]![0]!["lineId"]);
        Assert.Null(pools["a"]!["variants"]![1]!["lineId"]);
        Assert.Equal("other", pools["b"]!["poolId"]!.GetValue<string>());
        Assert.Null(pools["b"]!["variants"]![0]!["lineId"]);
        Assert.Equal("b.9", pools["b"]!["variants"]![1]!["lineId"]!.GetValue<string>());
        Assert.Equal(Canon(catalog), Canon(DialogueShorthand.Expand(text)));
    }

    // ---- answer sets

    private const string Help = """{ "listId": "help", "answers": [ { "answerId": "help", "canonical": "ayuda", "aliases": ["ayuda por favor"] }, { "answerId": "dont-know", "canonical": "no sé" } ] }""";

    [Fact]
    public void TheDialectsOfASetAreInheritedByTheAnswersThatWriteNone_AndAnAnswersOwnWin()
    {
        var set = AnswerSetShorthand.Expand(
            """
            { "answerSetId": "s", "dialects": ["es-MX", "es-AR"], "answers": [
              { "answerId": "a", "canonical": "uno" },
              { "answerId": "b", "canonical": "dos", "dialects": ["es-CO"] },
              { "answerId": "c", "canonical": "tres", "dialects": [] } ] }
            """,
            Lists(),
            "answer-sets/s.json");

        Assert.Equal(["es-MX", "es-AR"], set.Answers[0].Dialects);
        Assert.Equal(["es-CO"], set.Answers[1].Dialects);
        Assert.Empty(set.Answers[2].Dialects);
    }

    [Fact]
    public void AnIncludeStandsForTheAnswersOfTheList_InPlace_WithTheDialectsOfTheSet()
    {
        var set = AnswerSetShorthand.Expand(
            """{ "answerSetId": "s", "dialects": ["es-MX"], "answers": [ { "answerId": "a", "canonical": "uno" }, { "include": "help" }, { "answerId": "z", "canonical": "fin" } ] }""",
            Lists(("help", Help)),
            "answer-sets/s.json");

        Assert.Equal(["a", "help", "dont-know", "z"], set.Answers.Select(static answer => answer.AnswerId));
        Assert.Equal(["ayuda por favor"], set.Answers[1].Aliases);
        Assert.All(set.Answers, static answer => Assert.Equal(["es-MX"], answer.Dialects));
    }

    [Fact]
    public void AListMayIncludeAList_AndKeepsTheDialectsItWritesItself()
    {
        var lists = Lists(
            ("outer", """{ "listId": "outer", "answers": [ { "include": "inner" }, { "answerId": "o", "canonical": "oh", "dialects": ["es-CO"] } ] }"""),
            ("inner", """{ "listId": "inner", "answers": [ { "answerId": "i", "canonical": "ay" } ] }"""));

        var set = AnswerSetShorthand.Expand("""{ "answerSetId": "s", "dialects": ["es-MX"], "answers": [ { "include": "outer" } ] }""", lists, "answer-sets/s.json");

        Assert.Equal(["i", "o"], set.Answers.Select(static answer => answer.AnswerId));
        Assert.Equal(["es-MX"], set.Answers[0].Dialects);
        Assert.Equal(["es-CO"], set.Answers[1].Dialects);
    }

    [Fact]
    public void AnUnknownListIsRefused_NamingTheSetFileAndTheListFile()
    {
        var ex = Assert.Throws<ContentValidationException>(() => AnswerSetShorthand.Expand(
            """{ "answerSetId": "s", "answers": [ { "include": "nope" } ] }""",
            Lists(),
            "answer-sets/s.json"));

        var problem = Assert.Single(ex.Problems);
        Assert.StartsWith("answer-sets/s.json:", problem, StringComparison.Ordinal);
        Assert.Contains("unknown answer list 'nope'", problem, StringComparison.Ordinal);
        Assert.Contains("answer-sets/shared/nope.json", problem, StringComparison.Ordinal);
    }

    [Fact]
    public void AnIncludeCycleIsRefused_NamingTheListFile_WhetherOrNotASetUsesIt()
    {
        var lists = Lists(
            ("a", """{ "listId": "a", "answers": [ { "include": "b" } ] }"""),
            ("b", """{ "listId": "b", "answers": [ { "include": "a" } ] }"""));

        var problems = AnswerSetShorthand.CheckLists(lists);

        Assert.Contains(problems, static problem => problem.StartsWith("answer-sets/shared/a.json:", StringComparison.Ordinal) && problem.Contains("include cycle a -> b -> a", StringComparison.Ordinal));
        Assert.Throws<ContentValidationException>(() => AnswerSetShorthand.Expand("""{ "answerSetId": "s", "answers": [ { "include": "a" } ] }""", lists, "answer-sets/s.json"));
    }

    [Fact]
    public void AnAnswerIdTwiceAfterTheExpansionIsRefused()
    {
        var ex = Assert.Throws<JsonException>(() => AnswerSetShorthand.Expand(
            """{ "answerSetId": "s", "answers": [ { "answerId": "help", "canonical": "socorro" }, { "include": "help" } ] }""",
            Lists(("help", Help)),
            "answer-sets/s.json"));

        Assert.Contains("Duplicate answerId 'help'", ex.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("""{ "answerSetId": "s", "answers": [ { "include": "help", "with": {} } ] }""", "unknown key 'with'")]
    [InlineData("""{ "answerSetId": "s", "answers": [ { "include": 3 } ] }""", "must name an answer list")]
    [InlineData("""{ "answerSetId": "s", "extra": 1, "answers": [] }""", "unknown key 'extra'")]
    [InlineData("""{ "answerSetId": "s", "dialects": "es-MX", "answers": [] }""", "dialects must be an array of strings")]
    public void AMalformedShorthandIsRefusedWithAMessageNamingTheFile(string json, string expected)
    {
        var ex = Assert.Throws<ContentValidationException>(() => AnswerSetShorthand.Expand(json, Lists(("help", Help)), "answer-sets/s.json"));

        Assert.Contains(ex.Problems, problem => problem.StartsWith("answer-sets/s.json:", StringComparison.Ordinal) && problem.Contains(expected, StringComparison.Ordinal));
    }

    [Fact]
    public void ALongFormSetStillLoadsToTheSameSet()
    {
        const string longForm = """{"answerSetId": "s", "answers": [{"answerId": "a", "canonical": "uno", "aliases": ["u"], "dialects": ["es-MX"]}]}""";

        Assert.Equal(AnswerSet.FromJson(longForm), AnswerSetShorthand.Expand(longForm, Lists(), "answer-sets/s.json"));
    }

    private static AnswerSet LongSet()
    {
        return AnswerSet.FromJson("""
            { "answerSetId": "s", "answers": [
              { "answerId": "a", "canonical": "uno", "aliases": ["u"], "dialects": ["es-MX", "es-AR"] },
              { "answerId": "help", "canonical": "ayuda", "aliases": ["ayuda por favor"], "dialects": ["es-MX", "es-AR"] },
              { "answerId": "dont-know", "canonical": "no sé", "aliases": [], "dialects": ["es-MX", "es-AR"] },
              { "answerId": "b", "canonical": "dos", "dialects": ["es-CO"] },
              { "answerId": "c", "canonical": "tres" } ] }
            """);
    }

    [Fact]
    public void TheAnswerSetConverterLiftsTheCommonDialects_AndReplacesARunEqualToAListByAnInclude()
    {
        var set = LongSet();
        var list = SharedAnswerList.FromJson(Help);

        var text = AnswerSetShorthand.Convert(set, [list]);
        var root = JsonNode.Parse(text)!;

        Assert.Equal(["es-MX", "es-AR"], root["dialects"]!.AsArray().Select(static node => node!.GetValue<string>()));
        var answers = root["answers"]!.AsArray();
        Assert.Equal("a", answers[0]!["answerId"]!.GetValue<string>());
        Assert.Null(answers[0]!["dialects"]);
        Assert.Equal("help", answers[1]!["include"]!.GetValue<string>());
        Assert.Equal(["es-CO"], answers[2]!["dialects"]!.AsArray().Select(static node => node!.GetValue<string>()));
        Assert.Empty(answers[3]!["dialects"]!.AsArray());
        Assert.Equal(set, AnswerSetShorthand.Expand(text, Lists(("help", Help)), "answer-sets/s.json"));
    }

    [Fact]
    public void TheAnswerSetConverterNeverInventsAList_AndWithNoListsTheResultLoadsBack()
    {
        var set = LongSet();

        var text = AnswerSetShorthand.Convert(set, []);

        Assert.DoesNotContain("include", text, StringComparison.Ordinal);
        Assert.Equal(set, AnswerSetShorthand.Expand(text, Lists(), "answer-sets/s.json"));
    }

    [Fact]
    public void TheAnswerSetConverterDoesNotIncludeAListWhoseAnswersDiffer()
    {
        var set = AnswerSet.FromJson("""{ "answerSetId": "s", "answers": [ { "answerId": "help", "canonical": "ayuda", "aliases": [] }, { "answerId": "dont-know", "canonical": "no sé" } ] }""");

        var text = AnswerSetShorthand.Convert(set, [SharedAnswerList.FromJson(Help)]);

        Assert.DoesNotContain("include", text, StringComparison.Ordinal);
        Assert.Equal(set, AnswerSetShorthand.Expand(text, Lists(("help", Help)), "answer-sets/s.json"));
    }

    [Fact]
    public void AListWithDialectsOfItsOwnIsIncludedOnlyWhereTheSetHasThem()
    {
        const string withDialects = """{ "listId": "own", "answers": [ { "answerId": "x", "canonical": "equis", "dialects": ["es-CO"] } ] }""";
        var matching = AnswerSet.FromJson("""{ "answerSetId": "s", "answers": [ { "answerId": "x", "canonical": "equis", "dialects": ["es-CO"] } ] }""");
        var other = AnswerSet.FromJson("""{ "answerSetId": "s", "answers": [ { "answerId": "x", "canonical": "equis", "dialects": ["es-MX"] } ] }""");
        var list = SharedAnswerList.FromJson(withDialects);

        Assert.Contains("include", AnswerSetShorthand.Convert(matching, [list]), StringComparison.Ordinal);
        Assert.DoesNotContain("include", AnswerSetShorthand.Convert(other, [list]), StringComparison.Ordinal);
        Assert.Equal(other, AnswerSetShorthand.Expand(AnswerSetShorthand.Convert(other, [list]), Lists(("own", withDialects)), "answer-sets/s.json"));
    }

    // ---- prompts

    private const string Defaults = """{ "mode": "Constrained", "difficulty": "Beginner", "allowedIntentIds": ["ask_help", "dont_know"], "slotGrammarIds": [] }""";

    private static string File(string prompts, string defaults = Defaults)
    {
        return $$"""{ "defaults": {{defaults}}, "prompts": [ {{prompts}} ] }""";
    }

    [Fact]
    public void APromptTakesTheDefaultsItWritesNoValueFor_AndItsOwnValuesWin()
    {
        var prompts = PromptShorthand.Expand(File(
            """
            { "promptId": "p", "answerSetId": "s", "allowedIntentIds": ["greet"], "agentId": "baker" },
            { "promptId": "q", "mode": "Open", "difficulty": "Advanced", "answerSetId": "s", "allowedIntentIds": ["greet"], "agentId": "baker", "slotGrammarIds": ["g"] }
            """));

        Assert.Equal(RecognitionMode.Constrained, prompts[0].Mode);
        Assert.Equal(Difficulty.Beginner, prompts[0].Difficulty);
        Assert.Empty(prompts[0].SlotGrammarIds);
        Assert.Equal(RecognitionMode.Open, prompts[1].Mode);
        Assert.Equal(Difficulty.Advanced, prompts[1].Difficulty);
        Assert.Equal(["g"], prompts[1].SlotGrammarIds);
    }

    [Fact]
    public void ListsAreAddedTo_TheOwnEntriesFirstThenTheDefaultsTheyDoNotListYet_AndAPromptWithoutAListGetsTheDefaultsList()
    {
        var prompts = PromptShorthand.Expand(File(
            """
            { "promptId": "p", "answerSetId": "s", "allowedIntentIds": ["greet", "dont_know", "thank"], "agentId": null },
            { "promptId": "q", "answerSetId": "s", "agentId": null }
            """));

        Assert.Equal(["greet", "dont_know", "thank", "ask_help"], prompts[0].AllowedIntentIds);
        Assert.Equal(["ask_help", "dont_know"], prompts[1].AllowedIntentIds);
    }

    [Fact]
    public void ANullAgentIdIsAValue_ItIsNotTheDefault()
    {
        var prompts = PromptShorthand.Expand(File(
            """{ "promptId": "p", "answerSetId": "s", "allowedIntentIds": [], "agentId": null }, { "promptId": "q", "answerSetId": "s", "allowedIntentIds": [] }""",
            """{ "mode": "Open", "difficulty": "Beginner", "agentId": "baker", "slotGrammarIds": [] }"""));

        Assert.Null(prompts[0].AgentId);
        Assert.Equal("baker", prompts[1].AgentId);
    }

    [Fact]
    public void APromptCanOptOutOfTheDefaults_AndIsThenReadAsWritten()
    {
        var prompts = PromptShorthand.Expand(File(
            """{ "promptId": "p", "defaults": false, "mode": "Open", "difficulty": "Beginner", "answerSetId": "s", "allowedIntentIds": ["greet"], "agentId": null, "slotGrammarIds": [] }"""));

        Assert.Equal(["greet"], prompts[0].AllowedIntentIds);
    }

    [Fact]
    public void APromptThatOptsOutAndLeavesOutAMemberNothingSuppliesIsRefused()
    {
        Assert.Throws<JsonException>(() => PromptShorthand.Expand(File(
            """{ "promptId": "p", "defaults": false, "answerSetId": "s", "allowedIntentIds": [], "agentId": null }""")));
    }

    [Theory]
    [InlineData("""{ "promptId": "p", "defaults": true, "answerSetId": "s", "agentId": null }""", true)]
    [InlineData("""{ "promptId": "p", "defaults": "no", "answerSetId": "s", "agentId": null }""", false)]
    [InlineData("""{ "promptId": "p", "defaults": null, "answerSetId": "s", "agentId": null }""", false)]
    public void TheDefaultsFlagOfAPromptIsFalseOrTrueOrLeftOut(string prompt, bool accepted)
    {
        if (accepted)
        {
            Assert.Single(PromptShorthand.Expand(File(prompt)));
        }
        else
        {
            Assert.Throws<JsonException>(() => PromptShorthand.Expand(File(prompt)));
        }
    }

    [Theory]
    [InlineData("""{ "promptId": "x" }""")]
    [InlineData("""{ "text": "hola" }""")]
    [InlineData("""{ "mode": "Open", "bogus": 1 }""")]
    [InlineData("""{ "allowedIntentIds": "greet" }""")]
    public void DefaultsThatAreNotMembersOfADefaultsObjectAreRefused(string defaults)
    {
        Assert.Throws<JsonException>(() => PromptShorthand.Expand(File("""{ "promptId": "p", "answerSetId": "s", "allowedIntentIds": [], "agentId": null }""", defaults)));
    }

    [Fact]
    public void AnArrayOfPromptsStillLoadsAsBefore_AndAFileWithoutDefaultsKeyIsTheArrayOnly()
    {
        const string array = """[ { "promptId": "p", "mode": "Open", "difficulty": "Beginner", "answerSetId": "s", "allowedIntentIds": ["greet"], "agentId": null, "slotGrammarIds": [], "text": "Hola" } ]""";

        var plain = PromptShorthand.Expand(array);
        var object_ = PromptShorthand.Expand("{ \"prompts\": " + array + " }");

        Assert.Equal(Canon(plain), Canon(object_));
        Assert.Equal("Hola", plain[0].Text);
        Assert.Throws<JsonException>(() => PromptShorthand.Expand("""{ "defaults": {} }"""));
        Assert.Throws<JsonException>(() => PromptShorthand.Expand("""{ "prompts": [], "extra": 1 }"""));
    }

    private static List<PromptSpec> SomePrompts()
    {
        return
        [
            new PromptSpec("end", RecognitionMode.Constrained, Difficulty.Beginner, "s", ["greet", "ask_help", "dont_know"], "baker", [], "Hola"),
            new PromptSpec("middle", RecognitionMode.Constrained, Difficulty.Beginner, "s", ["ask_help", "dont_know", "greet"], "baker", []),
            new PromptSpec("only", RecognitionMode.Constrained, Difficulty.Beginner, "s", ["ask_help", "dont_know"], null, []),
            new PromptSpec("lacks", RecognitionMode.Constrained, Difficulty.Beginner, "s", ["greet", "dont_know"], "baker", []),
            new PromptSpec("open", RecognitionMode.Open, Difficulty.Advanced, "t", ["greet", "ask_help", "dont_know"], "baker", ["g"]),
        ];
    }

    [Fact]
    public void ThePromptConverterDropsWhatTheDefaultsSupply_AndTheResultLoadsBack()
    {
        var prompts = SomePrompts();
        var defaults = PromptDefaults.FromJson(Defaults);

        var text = PromptShorthand.Convert(prompts, defaults);
        var written = JsonNode.Parse(text)!["prompts"]!.AsArray();

        Assert.Equal(["greet"], written[0]!["allowedIntentIds"]!.AsArray().Select(static node => node!.GetValue<string>()));
        Assert.Null(written[0]!["mode"]);
        Assert.Null(written[0]!["difficulty"]);
        Assert.Null(written[0]!["slotGrammarIds"]);
        Assert.Equal(3, written[1]!["allowedIntentIds"]!.AsArray().Count);
        Assert.Null(written[2]!["allowedIntentIds"]);
        Assert.True(written[2]!.AsObject().ContainsKey("agentId"));
        Assert.False(written[3]!["defaults"]!.GetValue<bool>());
        Assert.Equal("Open", written[4]!["mode"]!.GetValue<string>());
        Assert.Equal(["g"], written[4]!["slotGrammarIds"]!.AsArray().Select(static node => node!.GetValue<string>()));
        Assert.Equal(Canon(prompts), Canon(PromptShorthand.Expand(text)));
    }

    [Fact]
    public void ThePromptConverterWithNoDefaultsWritesTheArray_AndWithAnAgentDefaultKeepsANullAgentExplicit()
    {
        var prompts = SomePrompts();

        var plain = PromptShorthand.Convert(prompts, null);
        var withAgent = PromptShorthand.Convert(prompts, new PromptDefaults(AgentId: "baker"));

        Assert.IsType<JsonArray>(JsonNode.Parse(plain));
        Assert.Equal(Canon(prompts), Canon(PromptShorthand.Expand(plain)));
        Assert.Equal(Canon(prompts), Canon(PromptShorthand.Expand(withAgent)));
        var only = JsonNode.Parse(withAgent)!["prompts"]![2]!.AsObject();
        Assert.True(only.ContainsKey("agentId"));
        Assert.Null(only["agentId"]);
        Assert.False(JsonNode.Parse(withAgent)!["prompts"]![0]!.AsObject().ContainsKey("agentId"));
    }
}
