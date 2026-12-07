using System.Text;
using System.Text.Json;
using Vocaterra.Game.Core.Content;

namespace Vocaterra.Host.Tests;

/// <summary>
/// The grammar check's strings (S23): the host's extractor covers every Spanish source of game-v1 and the game's sheets, with stable unique ids, the
/// right kinds and the learner-error tags of the phrase sheet. The committed strings file must be what the extractor writes now.
/// </summary>
public sealed class GrammarStringsExtractorTests
{
    private static readonly Lazy<IReadOnlyList<GrammarStringLine>> Extracted =
        new(() => GrammarStringsExtractor.Extract(GameContent.Data, GameContent.BundleDirectory()));

    private static IReadOnlyList<GrammarStringLine> All => Extracted.Value;

    private static string ContentDirectory => Directory.GetParent(GameContent.BundleDirectory())!.FullName;

    private static string StringsPath => Path.Combine(ContentDirectory, "grammar", "game-v1-strings.jsonl");

    private static readonly IReadOnlyDictionary<string, string[]> ExpectedLearnerErrors = new Dictionary<string, string[]>(StringComparer.Ordinal)
    {
        ["pedir-agua"] = ["conj.person"],
        ["si-por-favor"] = ["vocab.unknown"],
        ["no-gracias"] = ["gender.agree", "noun.number"],
        ["donde-esta-el-rio"] = ["gender.agree"],
        ["hola"] = ["noun.number"],
        ["gracias"] = ["gender.agree", "noun.number"],
        ["adios"] = ["conj.person"],
        ["que-tal"] = ["conj.person"],
        ["muy-bien"] = ["conj.person"],
        ["no-se"] = ["conj.irregular"],
        ["ayuda"] = ["conj.person"],
        ["si"] = ["gender.agree"],
        ["no"] = ["gender.agree"],
        ["que-es-esto"] = ["vocab.wrong"],
        ["otra-vez"] = ["gender.agree"],
        ["mas-despacio"] = ["vocab.unknown"],
        ["me-llamo-player"] = ["conj.person"], // Z03: yo me llama {player}
        ["bien-gracias"] = ["conj.person"],
        ["hola-me-llamo-player"] = ["conj.person"],
        ["es-madera-said"] = ["gender.agree"], // Z04: Luna's two classes
        ["es-agua"] = ["gender.agree"],
        ["es-una-fruta"] = ["gender.agree"], // Z04b: lesson 3's warm-up
        ["si-quiero-agua"] = ["conj.person"],
        ["si-quiero-madera-por-favor"] = ["conj.person"],
        ["quiero-agua-por-favor"] = ["conj.person"],
        ["quiero-madera-por-favor"] = ["conj.person"],
        ["si-tengo-madera"] = ["conj.irregular"],
        ["no-tengo-agua"] = ["conj.person"],
        ["tengo-madera"] = ["conj.person"],
        ["tengo-madera-y-fruta"] = ["conj.person"],
        ["tengo-madera-pero-no-agua"] = ["conj.person"],
        ["necesito-agua-pero-no-tengo"] = ["conj.person"],
        ["tienes-agua-said"] = ["conj.person"],
        ["mucho-gusto-said"] = ["gender.agree"], // Z07: lesson 4
        ["quiero-comprar-pan-pero-no-tengo-monedas"] = ["conj.person"],
        ["necesito-monedas-pero-no-tengo"] = ["conj.person"], // Z08: lesson 5 (the error example)
        ["si-quiero-comprar-pan"] = ["conj.person"],
        ["voy-a-la-panaderia-del-pueblo"] = ["conj.person"],
        ["quiero-madera"] = ["conj.person"],
        ["tengo-fruta"] = ["conj.irregular"],
        ["necesito-agua"] = ["conj.person"],
        ["necesito-pan"] = ["conj.person"],
        ["queremos-pan-y-agua"] = ["conj.person"], // Z11: lesson 8
        ["tenemos-fruta"] = ["conj.person"],
        ["necesitamos-monedas"] = ["conj.person"],
        ["tengo-que-comprar-pan"] = ["conj.person"],
        ["voy-a-comer-pan"] = ["conj.tense"],
        ["vamos-a-comer-fruta"] = ["conj.tense"],
        ["ayer-comi-fruta"] = ["conj.tense"],
        ["ayer-fui-al-rio"] = ["conj.tense"],
        ["ayer-bebi-agua"] = ["conj.tense"],
        ["ayer-compre-pan"] = ["conj.tense"],
        ["ayer-fui-a-la-panaderia"] = ["conj.tense"],
        ["ayer-comi-una-manzana"] = ["conj.tense"],
        ["ayer-tuve-que-ir"] = ["conj.tense"],
        ["ayer-fui-y-compre-pan"] = ["conj.tense"],
        ["voy-a-ir-al-rio"] = ["conj.tense"],
        ["donde-esta-la-panaderia"] = ["gender.agree"],
        ["donde-esta-la-herreria"] = ["conj.person"],
        ["esta-lejos"] = ["ser_estar"],
        ["hay-un-pozo"] = ["gender.agree"],
        ["voy-a-la-panaderia"] = ["conj.person"],
        ["voy-a-comprar-pan"] = ["conj.tense"],
        ["fui-a-la-panaderia"] = ["conj.tense"],
        ["quiero-dos-panes"] = ["noun.number"],
        ["cuanto-cuesta"] = ["conj.irregular"], // V15: the plan's ¿cuánto costa el pan?, graded since the core's M58
        ["voy-a-buscar-madera"] = ["conj.tense"],
        ["quiero-pan-por-favor"] = ["conj.person"],
        ["no-tengo-cuatro-monedas"] = ["conj.person"],
        ["si-puedo-buscar-madera"] = ["conj.person"],
        ["hay-pan"] = ["noun.number"],
        ["como-te-llamas"] = ["conj.person"],
        ["que-haces"] = ["conj.person"],
        ["es-el-herrero"] = ["gender.agree"],
        ["domingo-quiere-madera"] = ["conj.person"], // Z10
        ["quiero-el-hacha-por-favor"] = ["conj.person"],
        ["me-gusta-la-manzana"] = ["conj.person"], // Z11: lesson 9
        ["me-gusta-mucho"] = ["conj.person"],
        ["la-manzana-es-grande"] = ["conj.person"],
        ["quiero-una-manzana-roja-por-favor"] = ["gender.agree"],
        ["voy-a-buscar-agua"] = ["conj.tense"],
        ["luz-hizo-pan"] = ["conj.tense"],
        ["mar-pesco-en-el-rio"] = ["conj.tense"],
        ["fuimos-al-rio"] = ["conj.person"],
        ["ellos-comieron-pan"] = ["conj.person"],
        ["tengo-que-ir"] = ["conj.person"],
        ["luz-compro-pescado"] = ["conj.tense"],
        ["manana-comprare-pan"] = ["conj.tense"],
        ["buscare-madera"] = ["conj.person"],
        ["ire-al-rio"] = ["conj.person"],
        ["luz-hara-pan"] = ["conj.tense"],
        ["tienes-veinte-panes"] = ["noun.number"],
        ["quiero-vender-madera"] = ["conj.person"],
        ["vendo-madera"] = ["gender.agree"],
        ["cuanto-es-todo"] = ["conj.irregular"],
        ["es-muy-caro"] = ["gender.agree"],
        ["mas-barato-que"] = ["gender.agree"],
        ["puedo-pagar-con-fruta"] = ["conj.irregular"],
        ["manana-vendere-fruta"] = ["conj.tense"],
        ["compre-tres-manzanas"] = ["noun.number"],
        ["voy-a-hacer-pan"] = ["conj.tense"],
        ["hice-pan"] = ["conj.tense"],
        ["quiero-harina"] = ["gender.agree"],
        ["vendo-pan"] = ["gender.agree"],
        ["aqui-tienes-tres-frutas"] = ["noun.number"], // D-game-27: the hand-over
        ["aqui-tienes-cinco-bloques"] = ["gender.agree"],
        ["aqui-tienes-la-madera-y-las-monedas"] = ["gender.agree"],
        ["aqui-tienes-el-agua"] = ["gender.agree"],
        ["quiero-una-habitacion"] = ["gender.agree"], // Y06: the innkeeper's offer
        ["hay-una-habitacion"] = ["gender.agree"],
        ["quiero-un-terreno"] = ["gender.agree"], // Y11: the mayor's sale
        ["cuanto-cuesta-el-terreno"] = ["conj.person"],
    };

    [Fact]
    public void IdsAreUniqueAndTheExtractionIsStable()
    {
        var ids = All.Select(static line => line.Id).ToList();
        Assert.Equal(ids.Count, ids.Distinct(StringComparer.Ordinal).Count());
        Assert.All(ids, static id => Assert.Matches("^[^:\\s]+:\\S+$", id));

        var again = GrammarStringsExtractor.Extract(GameContent.Data, GameContent.BundleDirectory());
        Assert.Equal(GrammarStringsExtractor.ToJsonl(All), GrammarStringsExtractor.ToJsonl(again));
    }

    [Fact]
    public void TheCommittedStringsFileIsWhatTheExtractorWritesNow()
    {
        var committed = File.ReadAllText(StringsPath, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        Assert.True(
            committed == GrammarStringsExtractor.ToJsonl(All),
            $"content/grammar/game-v1-strings.jsonl is out of date: run dotnet run --project src/Vocaterra.Host -- --content {GameContentPaths.RelativeBundleDirectory} --grammar-strings content/grammar/game-v1-strings.jsonl");
    }

    [Fact]
    public void EveryBundleSourceFileContributesItsStrings()
    {
        var bundle = GameContent.Bundle;
        var ids = All.Select(static line => line.Id).ToHashSet(StringComparer.Ordinal);

        foreach (var pool in bundle.Dialogue.Pools.Values)
        {
            foreach (var variant in pool.Variants)
            {
                Assert.Contains("dialogue:" + variant.LineId, ids);
            }
        }

        foreach (var prompt in bundle.Prompts.Values.Where(static prompt => prompt.Text is not null))
        {
            Assert.Contains("prompts:" + prompt.PromptId, ids);
        }

        foreach (var set in bundle.AnswerSets.Values)
        {
            Assert.True(File.Exists(Path.Combine(GameContent.BundleDirectory(), "answer-sets", set.AnswerSetId + ".json")), $"{set.AnswerSetId} is not a file.");
            foreach (var answer in set.Answers)
            {
                Assert.Contains($"answer-sets/{set.AnswerSetId}:{answer.AnswerId}", ids);
            }
        }

        foreach (var intent in bundle.Intents.Intents)
        {
            for (var i = 0; i < intent.ExampleSpecs.Count; i++)
            {
                Assert.Contains($"intents:{intent.Id.Value}.ex{i}", ids);
            }
        }

        // Each game file the strings come from has at least one line in the file. The support language (the locale, C03) is not checked, so no
        // english.json line is listed: its Spanish keys repeated the dialogue's and the prompts' texts.
        foreach (var prefix in new[] { "checks.json:", "PHRASES.md:", "speech:" })
        {
            Assert.Contains(All, line => line.Id.StartsWith(prefix, StringComparison.Ordinal));
        }

        Assert.DoesNotContain(All, static line => line.Id.StartsWith("english.json:", StringComparison.Ordinal));
    }

    [Fact]
    public void EverySpeechLineTextIsChecked()
    {
        var texts = All.Select(static line => line.Text).ToHashSet(StringComparer.Ordinal);
        using var index = JsonDocument.Parse(File.ReadAllText(Path.Combine(ContentDirectory, "speech-index.json"), Encoding.UTF8));
        foreach (var file in index.RootElement.GetProperty("files").EnumerateObject())
        {
            var text = file.Value.GetProperty("text").GetString()!.Normalize(NormalizationForm.FormC);
            Assert.Contains(text, texts);
        }
    }

    [Fact]
    public void EveryLessonLineIsADialogueLineSoItIsCheckedWithTheDialogue()
    {
        // The lessons (one file each since C06, game/lessons/<id>.json) name their spoken lines by dialogue id; their text is checked once, as the dialogue
        // line (no second copy in the strings file).
        var lineIds = GameContent.Bundle.Dialogue.Pools.Values.SelectMany(static pool => pool.Variants).Select(static variant => variant.LineId).ToHashSet(StringComparer.Ordinal);
        var spoken = 0;
        foreach (var file in Directory.GetFiles(Path.Combine(GameContent.BundleDirectory(), "game", "lessons"), "*.json").Order(StringComparer.Ordinal))
        {
            using var lesson = JsonDocument.Parse(File.ReadAllText(file, Encoding.UTF8));
            foreach (var step in lesson.RootElement.GetProperty("steps").EnumerateArray())
            {
                if (step.TryGetProperty("line", out var line))
                {
                    spoken++;
                    Assert.Contains(line.GetString()!, lineIds);
                }
            }
        }

        Assert.True(spoken > 0, "lessons.json names no spoken line.");
    }

    [Fact]
    public void TheKindsFollowTheirSource()
    {
        foreach (var line in All)
        {
            if (line.Kind == GrammarStringsExtractor.Template)
            {
                Assert.Contains('{', line.Text);
            }
            else
            {
                Assert.DoesNotContain('{', line.Text);
            }
        }

        Assert.All(All.Where(static line => line.Id.StartsWith("answer-sets/", StringComparison.Ordinal)), static line => Assert.Equal("learner", line.Kind));
        Assert.All(All.Where(static line => line.Id.StartsWith("prompts:", StringComparison.Ordinal)), static line => Assert.Equal("npc", line.Kind));
        Assert.All(All.Where(static line => line.Id.StartsWith("intents:", StringComparison.Ordinal)), static line => Assert.Equal("learner", line.Kind));

        var byId = All.ToDictionary(static line => line.Id, StringComparer.Ordinal);
        Assert.Equal("npc", byId["PHRASES.md:quieres-pan.text"].Kind);
        Assert.Equal("learner", byId["PHRASES.md:pedir-agua.text"].Kind);
        Assert.Equal("learner", byId["PHRASES.md:pedir-agua.variant1"].Kind);
        Assert.Equal("npc", byId["checks.json:hear.que-necesitas"].Kind);
    }

    [Fact]
    public void EveryLearnerErrorExampleCarriesItsTags()
    {
        var errors = All.Where(static line => line.Id.StartsWith("PHRASES.md:", StringComparison.Ordinal) && line.Id.EndsWith(".error", StringComparison.Ordinal)).ToList();
        Assert.Equal(ExpectedLearnerErrors.Count, errors.Count);
        foreach (var (id, tags) in ExpectedLearnerErrors)
        {
            var line = errors.Single(e => e.Id == "PHRASES.md:" + id + ".error");
            Assert.Equal(id.EndsWith("-player", StringComparison.Ordinal) ? "template" : "learner", line.Kind); // a row that carries the player's name is a template (Z02)
            Assert.Equal(tags, line.Errors!.ToArray());
        }
    }

    [Fact]
    public void EveryIntentExampleCarriesItsExpectedTags()
    {
        // An example with no tags is an oracle example that expects no error (an empty list), so every example has an errors array.
        foreach (var intent in GameContent.Bundle.Intents.Intents)
        {
            for (var i = 0; i < intent.ExampleSpecs.Count; i++)
            {
                var line = All.Single(l => l.Id == $"intents:{intent.Id.Value}.ex{i}");
                Assert.Equal(intent.ExampleSpecs[i].ExpectedErrors ?? [], line.Errors ?? []);
                Assert.NotNull(line.Errors);
            }
        }
    }

    [Fact]
    public void ThePhraseSheetLinesAreTheRuntimePhrasesAndVariants()
    {
        var runtime = GameContent.Data.Phrases;
        var byId = All.ToDictionary(static line => line.Id, StringComparer.Ordinal);
        foreach (var row in runtime.Rows)
        {
            var text = byId["PHRASES.md:" + row.Id + ".text"];
            // A row that carries the player's name (Z02) is a template in the strings, whose names the extractor tries one by one.
            string Raw(string value) => row.NamesPlayer ? value.Replace(GameContent.Data.Locale.Player, "{player}", StringComparison.Ordinal) : value;
            Assert.Equal(Raw(row.Spanish).Normalize(NormalizationForm.FormC), text.Text);
            for (var i = 0; i < row.Variants.Count; i++)
            {
                Assert.Equal(Raw(row.Variants[i]).Normalize(NormalizationForm.FormC), byId[$"PHRASES.md:{row.Id}.variant{i + 1}"].Text);
            }
        }
    }

    [Fact]
    public void TheWaiverFileOnlyNamesStringsThatExist()
    {
        // A waiver for an id the strings file no longer has would be reported unused by the core; this keeps the file honest in the test run too. A waiver may name
        // a text instead of an id (the core's grammar waivers take either): every string with that text, which must be one of them (V12: the smith's name, Domingo,
        // in six lines).
        var ids = All.Select(static line => line.Id).ToHashSet(StringComparer.Ordinal);
        var texts = All.Select(static line => line.Text).ToHashSet(StringComparer.Ordinal);
        using var waivers = JsonDocument.Parse(File.ReadAllText(Path.Combine(ContentDirectory, "grammar", "game-v1-waivers.json"), Encoding.UTF8));
        foreach (var waiver in waivers.RootElement.GetProperty("waivers").EnumerateArray())
        {
            if (waiver.TryGetProperty("id", out var id))
            {
                Assert.Contains(id.GetString()!, ids);
            }
            else
            {
                Assert.Contains(waiver.GetProperty("text").GetString()!, texts);
            }

            Assert.False(string.IsNullOrWhiteSpace(waiver.GetProperty("reason").GetString()));
        }
    }

    [Fact]
    public void TheHostTakesTheGrammarStringsOption()
    {
        Assert.Equal("out.jsonl", HostOptions.Parse(["--grammar-strings", "out.jsonl"]).GrammarStringsOut);
        Assert.Null(HostOptions.Parse([]).GrammarStringsOut);
    }
}
