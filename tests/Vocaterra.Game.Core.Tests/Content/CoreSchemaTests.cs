using System.Collections.Concurrent;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using NJsonSchema;
using Vocaterra.Game.Core.Tests.TestSupport;

namespace Vocaterra.Game.Core.Tests.Content;

/// <summary>
/// The JSON Schemas of the core's formats in <c>content/schema/core</c> (content-layers plan CL04). Every JSON file of the game's bundle that the core
/// reads (the bundle's files, but not the game's host files under <c>game/</c> nor the speech) validates against the schema that
/// <c>content/schema/core/mappings.json</c> maps its path to; the first glob that matches a path names its schema. The fixtures check each
/// shorthand form of CL02 and CL03 and each rule the loader enforces, valid and invalid, so a schema that accepted anything would fail. The
/// schemas serve editors through the mapping (<c>json.schemas</c> in VS Code, a JSON schema mapping in JetBrains); the loader stays the authority.
/// </summary>
/// <remarks>
/// Not covered: <c>cefr/*.txt</c> and <c>ATTRIBUTION.md</c> (text, not JSON). Every JSON file of the bundle the core reads has a schema, so there
/// is no exception list.
/// </remarks>
public sealed class CoreSchemaTests
{
    private static readonly Lazy<IReadOnlyList<Mapping>> Mappings = new(ReadMappings);

    // A schema is read once; the theories share the readings.
    private static readonly ConcurrentDictionary<string, Task<JsonSchema>> Loaded = new(StringComparer.Ordinal);

    public static TheoryData<string> CoreFiles()
    {
        var data = new TheoryData<string>();
        foreach (var file in EnumerateCoreFiles())
        {
            data.Add(RelativePath(file));
        }

        return data;
    }

    public static TheoryData<string> CoreSchemas()
    {
        var data = new TheoryData<string>();
        foreach (var file in Directory.EnumerateFiles(CoreFolder, "*.schema.json").Order(StringComparer.Ordinal))
        {
            data.Add(Path.GetFileName(file));
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(CoreFiles))]
    public async Task EveryCoreFileValidatesAgainstTheSchemaItsMappingNames(string relative)
    {
        var mapping = MappingFor(relative);
        Assert.True(mapping is not null, $"No glob in content/schema/core/mappings.json maps {relative}.");
        var problems = await Problems(mapping.Schema, File.ReadAllText(Repo.Path(relative)));
        Assert.True(problems.Count == 0, $"{relative} does not match {mapping.Schema}:\n" + string.Join("\n", problems.Select(static p => "  " + p)));
    }

    [Fact]
    public void EveryMappingNamesAnExistingSchema()
    {
        foreach (var mapping in Mappings.Value)
        {
            Assert.True(File.Exists(Path.Combine(CoreFolder, mapping.Schema)), $"{mapping.Glob} names {mapping.Schema}, which does not exist.");
        }
    }

    [Theory]
    [MemberData(nameof(CoreSchemas))]
    public void EveryCoreSchemaIsDraft07MappedAndDescribed(string schema)
    {
        var path = Path.Combine(CoreFolder, schema);
        var root = ReadJson(path);
        Assert.Equal("http://json-schema.org/draft-07/schema#", root["$schema"]?.GetValue<string>());
        Assert.False(string.IsNullOrEmpty(root["title"]?.GetValue<string>()), $"{schema} has no title.");
        Assert.Contains(Mappings.Value, mapping => mapping.Schema == schema);

        var missing = new List<string>();
        DescribeProperties(root, root, schema, missing);
        Assert.True(missing.Count == 0, "Properties without a description:\n" + string.Join("\n", missing));
    }

    [Fact]
    public async Task TheShorthandsOfTheAgentFormValidate()
    {
        // CL02 (M120): includes with and without placeholders, anyState, bare pool ids as actions, a host-event transition, a null pool.
        Assert.Empty(await Problems("agent.schema.json", """
            { "agentId": "baker", "initialState": "idle",
              "anyState": { "start": [ { "include": "smalltalk" } ], "end": [], "except": ["talking"] },
              "states": [
                { "id": "idle", "transitions": [
                    { "include": "thanks", "with": { "npc": "shop" } },
                    { "include": "thanks" },
                    { "on": { "intent": "greet", "communicated": true }, "to": "idle", "actions": [ "baker.hello", { "dialogueIntent": "baker_wave", "variantPoolId": null, "hostEvent": "baker.wave" } ] },
                    { "onHostEvent": "baker.weather", "to": "idle", "actions": [ "small_talk.weather" ] } ],
                  "fallback": { "actions": [ "not_understood" ], "to": "idle" } },
                { "id": "talking", "transitions": [] } ] }
            """));

        // The long form stays valid, with its variant pools written out.
        Assert.Empty(await Problems("agent.schema.json", """
            { "agentId": "guide", "initialState": "idle", "variantPools": [ { "id": "small_talk.yes", "count": 1 } ],
              "states": [ { "id": "idle", "transitions": [ { "on": { "intent": "state_weather", "communicated": true }, "to": "idle", "actions": [ { "dialogueIntent": "small_talk.yes", "variantPoolId": "small_talk.yes" } ] } ] } ] }
            """));

        Assert.NotEmpty(await Problems("agent.schema.json", """{ "agentId": "baker", "initialState": "idle", "states": [ { "id": "idle", "transitions": [ { "include": "thanks", "to": "idle" } ] } ] }""")); // an include takes no to
        Assert.NotEmpty(await Problems("agent.schema.json", """{ "agentId": "baker", "initialState": "idle", "states": [ { "id": "idle", "transitions": [ { "include": "thanks", "with": { "npc": 3 } } ] } ] }""")); // a with value is a string
        Assert.NotEmpty(await Problems("agent.schema.json", """{ "agentId": "baker", "initialState": "idle", "states": [ { "id": "idle", "transitions": [ { "include": "thanks", "npc": "shop" } ] } ] }""")); // npc goes in with
        Assert.NotEmpty(await Problems("agent.schema.json", """{ "agentId": "baker", "initialState": "idle", "anyState": { "start": [], "stop": [] }, "states": [] }""")); // an unknown anyState key
        Assert.NotEmpty(await Problems("agent.schema.json", """{ "agentId": "baker", "initialState": "idle", "states": [ { "id": "idle", "transitions": [ { "to": "idle", "actions": [] } ] } ] }""")); // a transition with no condition
        Assert.NotEmpty(await Problems("agent.schema.json", """{ "agentId": "baker", "initialState": "idle", "states": [ { "id": "idle", "transitions": [ { "on": {}, "actions": [] } ] } ] }""")); // a transition with no to
        Assert.NotEmpty(await Problems("agent.schema.json", """{ "agentId": "baker", "initialState": "idle", "states": [ { "id": "idle", "transitions": [ { "on": {}, "to": "idle", "actions": [ { "hostEvent": "baker.wave" } ] } ] } ] }""")); // an action with no dialogueIntent
        Assert.NotEmpty(await Problems("agent.schema.json", """{ "agentId": "baker", "initialState": "idle", "variantPools": [ { "id": "x", "count": 0 } ], "states": [] }""")); // a pool of no variants
        Assert.NotEmpty(await Problems("agent.schema.json", """{ "agentId": "baker", "initialState": "idle", "states": [ { "id": "idle" } ] }""")); // a state with no transitions
        Assert.NotEmpty(await Problems("agent.schema.json", """{ "initialState": "idle", "states": [] }""")); // no agentId
    }

    [Fact]
    public async Task TheBehaviourModuleValidatesAndRefusesAnUnknownKey()
    {
        Assert.Empty(await Problems("behaviour.schema.json", """
            { "moduleId": "thanks", "transitions": [
                { "on": { "intent": "thank", "communicated": true }, "to": "idle", "actions": [ "{npc}_thank" ] },
                { "include": "small-talk", "with": { "npc": "shop" } } ] }
            """));
        Assert.NotEmpty(await Problems("behaviour.schema.json", """{ "moduleId": "thanks", "transitions": [], "description": "x" }""")); // the loader refuses an unknown key
        Assert.NotEmpty(await Problems("behaviour.schema.json", """{ "transitions": [] }""")); // no moduleId
        Assert.NotEmpty(await Problems("behaviour.schema.json", """{ "moduleId": "thanks", "transitions": [ { "include": "x", "to": "idle" } ] }"""));
    }

    [Fact]
    public async Task TheIntentCatalogValidatesItsShorthandAndRefusesWhatTheLoaderRefuses()
    {
        Assert.Empty(await Problems("intents.schema.json", """
            { "schemaVersion": 1, "intents": [
                { "intentId": "request_item", "requiredSlots": ["item"], "slotGrammars": ["request-item"],
                  "keywordRules": [ { "lemmas": ["pan"], "requiresSlots": ["item"], "slotFromNoun": "item" } ],
                  "examples": [ "quiero pan", { "text": "yo quiere pan", "errors": ["conj.person"], "prompt": "shopkeeper.need" } ],
                  "lint": { "allowRuleOnly": ["quiero pan"] } } ] }
            """));
        Assert.NotEmpty(await Problems("intents.schema.json", """{ "schemaVersion": 2, "intents": [ { "intentId": "a", "examples": ["hola"] } ] }"""));
        Assert.NotEmpty(await Problems("intents.schema.json", """{ "schemaVersion": 1, "intents": [ { "intentId": "unknown", "examples": ["hola"] } ] }""")); // reserved
        Assert.NotEmpty(await Problems("intents.schema.json", """{ "schemaVersion": 1, "intents": [ { "intentId": "two words", "examples": ["hola"] } ] }"""));
        Assert.NotEmpty(await Problems("intents.schema.json", """{ "schemaVersion": 1, "intents": [ { "intentId": "a" } ] }""")); // nothing can produce it
        Assert.NotEmpty(await Problems("intents.schema.json", """{ "schemaVersion": 1, "intents": [ { "intentId": "a", "examples": [ { "text": "hola", "expect": ["x"] } ] } ] }""")); // an example's unknown member
        Assert.NotEmpty(await Problems("intents.schema.json", """{ "schemaVersion": 1, "intents": [ { "intentId": "a", "keywordRules": [ { "requiresSlots": ["item"] } ] } ] }""")); // a rule with no lemmas
    }

    [Fact]
    public async Task ThePromptsFileValidatesBothFormsAndTheDefaults()
    {
        Assert.Empty(await Problems("prompts.schema.json", """
            [ { "promptId": "baker.open", "mode": "Constrained", "difficulty": "Beginner", "answerSetId": "baker.proc",
                "allowedIntentIds": ["greet"], "agentId": "baker", "slotGrammarIds": [], "text": "¡Buenos días!" } ]
            """));
        Assert.Empty(await Problems("prompts.schema.json", """
            { "defaults": { "mode": "Constrained", "difficulty": "Beginner", "allowedIntentIds": ["ask_help", "dont_know"], "slotGrammarIds": [] },
              "prompts": [
                { "promptId": "baker.open", "answerSetId": "baker.proc", "allowedIntentIds": ["greet"], "agentId": "baker" },
                { "promptId": "baker-free", "defaults": false, "answerSetId": "baker.proc", "mode": "Open", "difficulty": "Intermediate", "allowedIntentIds": ["greet"], "slotGrammarIds": [] },
                { "promptId": "baker-null", "agentId": null, "answerSetId": "baker.proc" } ] }
            """));
        Assert.NotEmpty(await Problems("prompts.schema.json", """[ { "promptId": "x", "allowedIntentIds": [], "slotGrammarIds": [] } ]""")); // no answer set in the plain form
        Assert.NotEmpty(await Problems("prompts.schema.json", """{ "defaults": { "mode": "Constrained", "tone": "warm" }, "prompts": [] }""")); // an unknown default
        Assert.NotEmpty(await Problems("prompts.schema.json", """{ "defaults": {}, "prompts": [], "version": 2 }""")); // an unknown file key
        Assert.NotEmpty(await Problems("prompts.schema.json", """{ "prompts": [ { "promptId": "x", "mode": "Tricky", "answerSetId": "a" } ] }""")); // a mode the enum lacks
        Assert.NotEmpty(await Problems("prompts.schema.json", """{ "prompts": [ { "promptId": "x", "defaults": "no" } ] }""")); // defaults is a boolean
    }

    [Fact]
    public async Task ThePromptsFileValidatesTheOverlayForm_AndRefusesWhatTheReaderRefuses()
    {
        // CL10 (M123): a file with "overlay": true adds members to prompts another file defines; PromptShorthand.Read is what it matches.
        Assert.Empty(await Problems("prompts.schema.json", """{ "overlay": true, "prompts": [ { "promptId": "baker.open", "text": "¡Buenos días!" } ] }"""));
        Assert.Empty(await Problems("prompts.schema.json", """{ "overlay": true, "prompts": [ { "promptId": "baker.open", "agentId": "baker", "slotGrammarIds": [], "text": "Hola" }, { "promptId": "baker-free", "mode": "Open" } ] }"""));
        Assert.Empty(await Problems("prompts.schema.json", """{ "overlay": true, "prompts": [] }"""));
        Assert.Empty(await Problems("prompts.schema.json", """{ "overlay": false, "defaults": { "mode": "Open" }, "prompts": [ { "promptId": "x", "answerSetId": "a", "allowedIntentIds": [], "slotGrammarIds": [] } ] }""")); // false is the usual form
        Assert.NotEmpty(await Problems("prompts.schema.json", """{ "overlay": true, "prompts": [ { "text": "no id" } ] }""")); // an entry without promptId
        Assert.NotEmpty(await Problems("prompts.schema.json", """{ "overlay": true, "prompts": [ { "promptId": "", "text": "x" } ] }""")); // an empty promptId
        Assert.NotEmpty(await Problems("prompts.schema.json", """{ "overlay": true, "defaults": { "mode": "Open" }, "prompts": [ { "promptId": "x" } ] }""")); // an overlay takes no defaults
        Assert.NotEmpty(await Problems("prompts.schema.json", """{ "overlay": true, "prompts": [ { "promptId": "x", "defaults": false } ] }""")); // an entry cannot opt out of defaults
        Assert.NotEmpty(await Problems("prompts.schema.json", """{ "overlay": "yes", "prompts": [] }""")); // overlay is a boolean
        Assert.NotEmpty(await Problems("prompts.schema.json", """{ "overlay": true }""")); // needs a prompts array
        Assert.NotEmpty(await Problems("prompts.schema.json", """{ "overlay": true, "prompts": [ "x" ] }""")); // an entry is an object
        Assert.NotEmpty(await Problems("prompts.schema.json", """{ "overlays": true, "prompts": [] }""")); // an unknown file key
        Assert.NotEmpty(await Problems("prompts.schema.json", """{ "overlay": true, "prompts": [ { "promptId": "x", "mode": "Tricky" } ] }""")); // a mode the enum lacks
    }

    [Fact]
    public async Task TheDialogueCatalogValidatesItsShorthand()
    {
        Assert.Empty(await Problems("dialogue.schema.json", """
            { "pools": { "baker.thank": { "variants": [ { "text": "Gracias." }, { "text": "De nada." } ] },
                         "baker.hello": { "poolId": "baker.hello", "variants": [ { "lineId": "hello.1", "text": "¡Hola!" } ] } } }
            """));
        Assert.NotEmpty(await Problems("dialogue.schema.json", """{ "pools": { "x": { "variants": [] } } }""")); // a pool needs a variant
        Assert.NotEmpty(await Problems("dialogue.schema.json", """{ "pools": { "x": { "variants": [ { "lineId": "x.1" } ] } } }""")); // a line needs text
        Assert.NotEmpty(await Problems("dialogue.schema.json", """{ "pools": {}, "poolz": {} }""")); // the loader refuses another root key
        Assert.NotEmpty(await Problems("dialogue.schema.json", """{ "variants": [] }""")); // no pools
    }

    [Fact]
    public async Task TheAnswerSetAndTheSharedListValidateTheirShorthand()
    {
        Assert.Empty(await Problems("answer-set.schema.json", """
            { "answerSetId": "baker.proc", "dialects": ["es-MX", "es-CO", "es-AR"],
              "answers": [ { "answerId": "again", "canonical": "otra vez por favor", "aliases": ["otra vez"] }, { "include": "help-and-dont-know" } ] }
            """));
        Assert.Empty(await Problems("answer-set.schema.json", """
            { "answerSetId": "yes-no", "answers": [ { "answerId": "yes", "canonical": "sí", "dialects": [] } ] }
            """));
        Assert.NotEmpty(await Problems("answer-set.schema.json", """{ "answerSetId": "x", "answers": [ { "answerId": "a" } ] }""")); // a canonical is needed
        Assert.NotEmpty(await Problems("answer-set.schema.json", """{ "answerSetId": "x", "answers": [], "listId": "x" }""")); // the loader refuses the key
        Assert.NotEmpty(await Problems("answer-set.schema.json", """{ "answerSetId": "x", "answers": [ { "include": "help", "with": {} } ] }""")); // an include takes no with
        Assert.Empty(await Problems("shared-answers.schema.json", """
            { "listId": "help-and-dont-know", "answers": [ { "answerId": "dont-know", "canonical": "no sé", "aliases": ["no lo sé"] }, { "include": "more-help" } ] }
            """));
        Assert.NotEmpty(await Problems("shared-answers.schema.json", """{ "answers": [] }""")); // no listId
        Assert.NotEmpty(await Problems("shared-answers.schema.json", """{ "listId": "x", "dialects": ["es-MX"], "answers": [] }""")); // a list takes no set-level dialects
    }

    [Fact]
    public async Task TheFeedbackPolicyEvaluationAndEffectTablesValidate()
    {
        Assert.Empty(await Problems("feedback-policy.schema.json", """
            { "rules": [ { "tagPattern": "*", "minRepeat": 1, "maxRepeat": 1, "difficulty": null, "type": "Recast" },
                         { "tagPattern": "pron.*", "minRepeat": 2, "maxRepeat": 2147483647, "type": "ModelPronunciation" } ],
              "notCommunicatedType": "SlowRepeat" }
            """));
        Assert.NotEmpty(await Problems("feedback-policy.schema.json", """{ "rules": [ { "tagPattern": "a*b", "minRepeat": 1, "maxRepeat": 1, "type": "Recast" } ] }"""));
        Assert.NotEmpty(await Problems("feedback-policy.schema.json", """{ "rules": [ { "tagPattern": "*", "minRepeat": 0, "maxRepeat": 1, "type": "Recast" } ] }"""));
        Assert.NotEmpty(await Problems("feedback-policy.schema.json", """{ "rules": [ { "tagPattern": "*", "minRepeat": 1, "maxRepeat": 1, "type": "Praise" } ] }"""));
        Assert.NotEmpty(await Problems("feedback-policy.schema.json", """{ "rules": [], "notCommunicatedType": "Praise" }"""));

        var tier = """{ "errorWeights": { "conj.tense": 0.25, "pron.r": 0 }, "communicatedConfidenceThreshold": 0.6, "correctnessThreshold": 0.7, "pronunciationThreshold": 0.5, "epsilon": 0.02, "unknownTagWeight": 0.3 }""";
        Assert.Empty(await Problems("evaluation-config.schema.json", $$"""{ "beginner": {{tier}}, "intermediate": {{tier}}, "advanced": {{tier}} }"""));
        Assert.NotEmpty(await Problems("evaluation-config.schema.json", $$"""{ "beginner": {{tier}}, "intermediate": {{tier}} }""")); // no advanced tier
        Assert.NotEmpty(await Problems("evaluation-config.schema.json", $$"""{ "beginner": {{tier.Replace("0.25", "-0.25", StringComparison.Ordinal)}}, "intermediate": {{tier}}, "advanced": {{tier}} }"""));
        Assert.NotEmpty(await Problems("evaluation-config.schema.json", $$"""{ "beginner": {{tier.Replace("conj.tense", "Conj Tense", StringComparison.Ordinal)}}, "intermediate": {{tier}}, "advanced": {{tier}} }"""));

        Assert.Empty(await Problems("effects.schema.json", """{ "effects": [] }"""));
        Assert.Empty(await Problems("effects.schema.json", """
            { "effects": [ { "effectId": "bread_price", "intent": "request_item", "kind": "trade_price", "curve": [ { "correctness": 0, "value": 1 }, { "correctness": 1, "value": 2 } ], "requiresCommunicated": true } ] }
            """));
        Assert.NotEmpty(await Problems("effects.schema.json", """{ "effects": [ { "effectId": "x", "intent": "i", "kind": "k", "curve": [] } ] }""")); // a curve needs a point
        Assert.NotEmpty(await Problems("effects.schema.json", """{ "effects": [ { "effectId": "x", "intent": "i", "curve": [ { "correctness": 0, "value": 1 } ] } ] }""")); // a kind is needed
    }

    [Fact]
    public async Task TheLexiconFilesValidateTheSpanishProfile()
    {
        Assert.Empty(await Problems("lexicon.schema.json", """
            { "schemaVersion": 1, "generated_by": "hand-authored", "entries": [
                { "form": "hablo", "lemma": "hablar", "pos": "verb", "features": { "person": "1", "number": "sg", "tense": "pres", "mood": "ind" } },
                { "form": "pan", "lemma": "pan", "pos": "noun", "features": { "number": "sg", "gender": "m" } },
                { "form": "y", "lemma": "y", "pos": "conj", "features": { "case": null } } ] }
            """));
        const string Entry = """{ "form": "pan", "lemma": "pan", "pos": "noun", "features": { "gender": "m" } }""";
        Assert.NotEmpty(await Problems("lexicon.schema.json", $$"""{ "schemaVersion": 1, "entries": [ {{Entry.Replace("\"noun\"", "\"nombre\"", StringComparison.Ordinal)}} ] }""")); // an unknown pos
        Assert.NotEmpty(await Problems("lexicon.schema.json", $$"""{ "schemaVersion": 1, "entries": [ {{Entry.Replace("\"gender\": \"m\"", "\"gender\": \"m\", \"case\": \"nom\"", StringComparison.Ordinal)}} ] }""")); // Spanish has no case
        Assert.NotEmpty(await Problems("lexicon.schema.json", $$"""{ "schemaVersion": 1, "entries": [ {{Entry.Replace("\"gender\": \"m\"", "\"tense\": \"futur\"", StringComparison.Ordinal)}} ] }"""));
        Assert.NotEmpty(await Problems("lexicon.schema.json", $$"""{ "schemaVersion": 1, "entries": [ {{Entry.Replace(", \"features\": { \"gender\": \"m\" }", string.Empty, StringComparison.Ordinal)}} ] }""")); // features must be present
        Assert.NotEmpty(await Problems("lexicon.schema.json", $$"""{ "schemaVersion": 1, "entries": [ {{Entry.Replace("\"form\": \"pan\"", "\"form\": \"  \"", StringComparison.Ordinal)}} ] }"""));
        Assert.NotEmpty(await Problems("lexicon.schema.json", $$"""{ "schemaVersion": 2, "entries": [ {{Entry}} ] }"""));
    }

    [Fact]
    public async Task TheLexiconSidecarValidatesItsSourcesAndChecksums()
    {
        const string Source = """{ "id": "kaikki-es", "file": "kaikki.org-dictionary-Spanish.jsonl", "url": "https://kaikki.org/dictionary/Spanish/kaikki.org-dictionary-Spanish.jsonl", "sha256": "7b23a5dc004a47b63edc2e79a34b246bbf59d1a3067a1843a5c554c0e252b97c", "bytes": 1054565723, "lines": 811049, "retrievedOn": "2026-10-20", "license": "CC-BY-SA-4.0" }""";
        var document = """
            { "schemaVersion": 1, "importerVersion": "1.1.0", "generatedFile": "wiktionary-es.json", "outputEntries": 1, "outputLemmas": 1,
              "sources": [ __SOURCE__ ],
              "parameters": { "top": 3000, "maxEntries": null, "frequencySourceId": "frequency-es-50k", "handAuthoredFiles": ["game.json"] },
              "report": { "kaikkiLinesRead": 1, "spanishEntries": 1, "importedEntries": 1, "skippedEntries": 0, "skippedByReason": {}, "frequencyWords": 1,
                          "pluralLookalikeLemmas": 0, "lemmasConsidered": 1, "lemmasWithFrequency": 1, "lemmasKept": 1, "lemmasDroppedNoFrequency": 0,
                          "lemmasDroppedUnattestedHeadWord": 0, "lemmasDroppedBelowCutoff": 0, "cutoffFrequency": 1, "entriesByPartOfSpeech": {}, "lemmasByPartOfSpeech": {} } }
            """;
        Assert.Empty(await Problems("lexicon-source.schema.json", document.Replace("__SOURCE__", Source, StringComparison.Ordinal)));
        Assert.NotEmpty(await Problems("lexicon-source.schema.json", document.Replace("__SOURCE__", Source.Replace("7b23a5", "7B23A5", StringComparison.Ordinal), StringComparison.Ordinal))); // hex in lower case
        Assert.NotEmpty(await Problems("lexicon-source.schema.json", document.Replace("__SOURCE__", Source.Replace("\"license\": \"CC-BY-SA-4.0\"", string.Empty, StringComparison.Ordinal), StringComparison.Ordinal)));
        Assert.NotEmpty(await Problems("lexicon-source.schema.json", document.Replace("\"report\"", "\"reports\"", StringComparison.Ordinal).Replace("__SOURCE__", Source, StringComparison.Ordinal)));
    }

    [Fact]
    public async Task TheProvenanceRulesOfTheLoaderAreTheSchemasRules()
    {
        Assert.Empty(await Problems("provenance.schema.json", """
            { "items": [
                { "path": "lexicon/game.json", "generatedBy": "hand-authored", "approvedBy": null, "approvedOn": null },
                { "path": "speech/shop.1.wav", "generatedBy": "model-output", "approvedBy": null, "approvedOn": null, "model": "kokoro", "voice": "af_bella", "speaker": "3", "source": "shop.1" },
                { "path": "agents/x.json", "generatedBy": "llm-draft", "approvedBy": "Reviewer", "approvedOn": "2026-11-02" } ] }
            """));
        Assert.NotEmpty(await Problems("provenance.schema.json", """{ "items": [ { "path": "a.json", "generatedBy": "hand-authored", "approvedBy": null, "approvedOn": null, "model": "m" } ] }""")); // only model-output names a model
        Assert.NotEmpty(await Problems("provenance.schema.json", """{ "items": [ { "path": "speech/a.wav", "generatedBy": "model-output", "approvedBy": null, "approvedOn": null } ] }""")); // model-output needs its model
        Assert.NotEmpty(await Problems("provenance.schema.json", """{ "items": [ { "path": "a.json", "generatedBy": "llm-draft", "approvedBy": null, "approvedOn": null } ] }""")); // an unapproved draft
        Assert.NotEmpty(await Problems("provenance.schema.json", """{ "items": [ { "path": "a.json", "generatedBy": "hand-authored", "approvedBy": "Reviewer", "approvedOn": null } ] }""")); // approved together
        Assert.NotEmpty(await Problems("provenance.schema.json", """{ "items": [ { "path": "a.json", "generatedBy": "hand-authored", "approvedBy": "Reviewer", "approvedOn": "02/11/2026" } ] }""")); // a date
        Assert.NotEmpty(await Problems("provenance.schema.json", """{ "items": [ { "path": "a.json", "generatedBy": "ai-draft", "approvedBy": null, "approvedOn": null } ] }""")); // an unknown kind
    }

    [Fact]
    public async Task TheManifestValidatesAndNamesItsHashes()
    {
        const string Hash = "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef";
        Assert.Empty(await Problems("manifest.schema.json", $$"""{ "schemaVersion": 1, "bundleId": "game-v1", "contentVersion": "1.0.0", "supportLanguage": "en", "files": [ { "path": "agents/x.json", "sha256": "{{Hash}}", "bytes": 10 } ], "bundleHash": "{{Hash}}" }"""));
        Assert.NotEmpty(await Problems("manifest.schema.json", $$"""{ "schemaVersion": 2, "bundleId": "game-v1", "contentVersion": "1.0.0", "files": [], "bundleHash": "{{Hash}}" }"""));
        Assert.NotEmpty(await Problems("manifest.schema.json", $$"""{ "schemaVersion": 1, "bundleId": "game-v1", "contentVersion": "1.0.0", "files": [ { "path": "a.json", "sha256": "abc", "bytes": 1 } ], "bundleHash": "{{Hash}}" }"""));
    }

    private static string CoreFolder { get; } = Repo.Schema("core");

    // The bundle's JSON files the core reads: every .json file of the bundle except the game's host files (game/) and the speech.
    private static IEnumerable<string> EnumerateCoreFiles()
    {
        var host = Repo.Bundle(Vocaterra.Game.Core.Content.GameFiles.HostFolder);
        var speech = Repo.Bundle("speech") + Path.DirectorySeparatorChar;
        return Directory.EnumerateFiles(Repo.BundleDirectory, "*.json", SearchOption.AllDirectories)
            .Where(file => !file.StartsWith(host, StringComparison.Ordinal) && !file.StartsWith(speech, StringComparison.Ordinal))
            .Order(StringComparer.Ordinal);
    }

    private static string RelativePath(string file) => Path.GetRelativePath(Repo.Root, file).Replace('\\', '/');

    private static Mapping? MappingFor(string relative) => Mappings.Value.FirstOrDefault(mapping => mapping.Pattern.IsMatch(relative));

    private static IReadOnlyList<Mapping> ReadMappings()
    {
        var text = File.ReadAllText(Path.Combine(CoreFolder, "mappings.json"));
        return JsonNode.Parse(text)!.AsArray()
            .Select(static node => new Mapping(node!["glob"]!.GetValue<string>(), node["schema"]!.GetValue<string>()))
            .ToList();
    }

    private static Task<JsonSchema> SchemaAsync(string schema) =>
        Loaded.GetOrAdd(schema, static name => JsonSchema.FromFileAsync(Path.Combine(CoreFolder, name)));

    private static async Task<List<string>> Problems(string schema, string json)
    {
        var loaded = await SchemaAsync(schema);
        return loaded.Validate(json).Select(static error => $"{error.Path}: {error.Kind}").ToList();
    }

    private static JsonNode ReadJson(string path) => JsonNode.Parse(File.ReadAllText(path))!;

    // Every property of a schema (and of its sub-schemas) carries a description, directly or through the definition it references.
    private static void DescribeProperties(JsonNode node, JsonNode root, string schema, List<string> missing, bool constraint = false)
    {
        switch (node)
        {
            case JsonObject obj:
                if (!constraint && obj["properties"] is JsonObject properties)
                {
                    foreach (var pair in properties)
                    {
                        if (pair.Value is not JsonObject property)
                        {
                            missing.Add($"{schema}: property {pair.Key} is not an object");
                            continue;
                        }

                        var described = property["description"] is not null
                            || (property["$ref"]?.GetValue<string>() is { } reference && Resolve(root, reference)["description"] is not null);
                        if (!described)
                        {
                            missing.Add($"{schema}: property {pair.Key} has no description");
                        }
                    }
                }

                foreach (var pair in obj)
                {
                    if (pair.Value is not null)
                    {
                        // anyOf, allOf and not hold constraints on properties the schema already describes (provenance's rules), not new properties.
                        var inConstraint = constraint || pair.Key is "anyOf" or "allOf" or "not";
                        DescribeProperties(pair.Value, root, schema, missing, inConstraint);
                    }
                }

                break;
            case JsonArray array:
                foreach (var element in array)
                {
                    if (element is not null)
                    {
                        DescribeProperties(element, root, schema, missing, constraint);
                    }
                }

                break;
        }
    }

    // A reference "#/definitions/<name>" into the same schema.
    private static JsonNode Resolve(JsonNode root, string reference)
    {
        const string Prefix = "#/definitions/";
        if (!reference.StartsWith(Prefix, StringComparison.Ordinal))
        {
            throw new InvalidDataException($"Only local definitions are referenced: {reference}");
        }

        return root["definitions"]![reference[Prefix.Length..]] ?? throw new InvalidDataException($"No definition for {reference}.");
    }

    private static Regex GlobToRegex(string glob)
    {
        var pattern = new StringBuilder("^");
        for (var i = 0; i < glob.Length; i++)
        {
            var c = glob[i];
            if (c == '*' && i + 1 < glob.Length && glob[i + 1] == '*')
            {
                // "**/" is any number of folders (none included); a "**" at the end is anything.
                if (i + 2 < glob.Length && glob[i + 2] == '/')
                {
                    pattern.Append("(?:.*/)?");
                    i += 2;
                }
                else
                {
                    pattern.Append(".*");
                    i += 1;
                }
            }
            else if (c == '*')
            {
                pattern.Append("[^/]*");
            }
            else
            {
                pattern.Append(Regex.Escape(c.ToString()));
            }
        }

        return new Regex(pattern.Append('$').ToString(), RegexOptions.CultureInvariant);
    }

    private sealed class Mapping
    {
        public Mapping(string glob, string schema)
        {
            Glob = glob;
            Schema = schema;
            Pattern = GlobToRegex(glob);
        }

        public string Glob { get; }

        public string Schema { get; }

        public Regex Pattern { get; }
    }
}
