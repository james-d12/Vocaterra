using System.Globalization;
using System.Text;
using Vocaterra.Game.Core.Npc;
using Vocaterra.Nlp.Core.Determinism;
using Vocaterra.Nlp.Pipeline;

namespace Vocaterra.Host.Tests;

/// <summary>
/// <c>content/PHRASES.md</c> is the source of truth for the prototype's Spanish (D-game-10). These tests read the sheet and hold it to the
/// bundle <c>game-v1</c>: the two are one set. A row that drifts from the bundle fails here, whichever side was edited.
/// </summary>
public sealed class PhraseSheetTests
{
    private static readonly StoredTimestamp Now = new(1_760_000_000);

    private static readonly string[] ExpectedIds =
    [
        "que-necesitas", "pedir-agua", "quieres-pan", "si-por-favor", "no-gracias", "donde-esta-el-rio",
        "hola", "gracias", "adios", "que-tal", "muy-bien", "no-se", "ayuda",
        "me-llamo", "es-madera", "si", "no", "que-es-esto", "quieres-fruta", "de-nada", "otra-vez", "mas-despacio", "necesitas-madera",
        "que-quieres", "quiero-madera", "tienes-fruta", "tengo-fruta", "necesito-agua",
        "que-quiere-luna", "ella-quiere-fruta", "necesitamos-agua", "que-necesita-usted", "necesito-pan", "tengo-botella", "que-quieren-ustedes", "queremos-pan",
        "que-vas-a-comer", "voy-a-comer-pan", "que-vamos-a-comer", "vamos-a-comer-fruta", "que-comiste-ayer", "ayer-comi-fruta", "fuiste-al-rio-ayer", "ayer-fui-al-rio", "bebiste-agua-ayer", "ayer-bebi-agua", "que-vas-a-hacer", "voy-a-ir-al-rio",
        "que-buscas", "donde-esta-la-panaderia", "esta-a-la-izquierda", "donde-esta-la-herreria", "esta-lejos", "esta-cerca", "hay-tres-casas", "hay-un-pozo", "adonde-vas", "voy-a-la-panaderia",
        "que-vas-a-hacer-alli", "voy-a-comprar-pan", "el-letrero", "fuiste-a-la-panaderia", "fui-a-la-panaderia",
        "uno-a-cinco", "seis-a-diez", "tengo-diez-panes", "cuantos-panes", "quiero-dos-panes", "cuanto-cuesta", "cuesta-dos-monedas", "necesito-madera-para-el-horno", "voy-a-buscar-madera",
        "toma-cuatro-monedas", "tengo-cuatro-monedas", "ayer-compre-fruta", "que-compraste", "compre-dos-panes", "compraste-dos-panes", "hay-pan",
        "como-te-llamas", "me-llamo-domingo", "que-haces", "soy-el-herrero", "es-el-herrero", "que-va-a-hacer-domingo", "va-a-hacer-un-hacha", "donde-vives",
        "vivo-en-el-campamento", "quieres-un-hacha", "toma-el-hacha", "trabaja-en-la-herreria", "vive-en-la-casa", "que-hizo-domingo", "hizo-un-hacha", "ayer-trabajo-mucho",
        "mis-manzanas-son-rojas", "como-es-la-manzana", "la-manzana-es-roja", "te-gusta-el-pan", "me-gusta-el-pan", "me-gustan-las-manzanas", "quiero-tres-manzanas-rojas", "mis-plantas-necesitan-agua",
        "voy-a-buscar-agua", "es-grande", "el-pan-es-de-luz", "toma-tres-manzanas", "fui-al-rio", "ayer-me-gusto", "te-gusto-el-pan", "me-gusto-el-pan",
        "el-dia-de-ayer", "que-hizo-luz", "luz-hizo-pan", "que-hizo-mar", "mar-pesco-en-el-rio", "comieron-en-la-plaza", "fuimos-a-la-tienda", "adonde-fueron",
        "fuimos-al-rio", "que-comieron", "ellos-comieron-pan", "adonde-tienes-que-ir", "tengo-que-ir", "le-vendi-pescado", "que-compro-luz", "luz-compro-pescado",
        "que-haras-manana", "manana-comprare-pan", "tendre-pan", "luz-necesita-madera", "buscare-madera", "mar-pescara", "ire-al-rio", "el-dia-de-manana", "que-hara-luz", "luz-hara-pan",
        "tienes-veinte-panes", "quiero-vender-madera", "vendo-madera", "cuanto-es-todo", "es-muy-caro", "mas-barato-que", "puedo-pagar-con-fruta", "manana-vendere-fruta", "compre-tres-manzanas",
        "once-a-quince", "dieciseis-a-veinte", "cuantos-panes-tengo", "te-pago-una-moneda", "tengo-quince-manzanas", "quince-monedas", "es-caro-o-barato", "que-es-mas-barato", "te-compro-fruta", "que-venderas-manana", "que-compraste-en-el-mercado",
        "pon-la-harina", "echa-el-agua", "mezcla", "pon-la-madera", "pon-la-masa", "saca-el-pan", "haz-la-masa", "haz-el-pan-horno", "haz-pan", "voy-a-hacer-pan", "hice-pan", "quiero-harina", "vendo-pan", "hoy-vamos-a-hacer-pan", "que-hiciste", "todavia-no", "toma-aqui-tienes", "quieres-hacer-pan",
        "que-tienes-para-mi", "aqui-tienes-tres-frutas", "aqui-tienes-cinco-bloques", "aqui-tienes-la-madera-y-las-monedas", "aqui-tienes-el-agua", // D-game-27: the hand-over (issue #42)
        "quiero-una-habitacion", "hay-una-habitacion", // Y06: the innkeeper's offer
        "quiero-un-terreno", "cuanto-cuesta-el-terreno", // Y11: the mayor's sale
        "me-llamo-player", "bien-gracias", "hola-me-llamo-player", "mucho-gusto", "muy-bien-gracias", "hasta-luego", // Z03: lesson 1, «Hola»
        "es-madera-said", "es-agua", "es-una-fruta", "si-quiero-agua", "si-quiero-madera-por-favor", "quiero-agua-por-favor", "quiero-madera-por-favor", "si-tengo-madera", "no-tengo-agua", "tengo-madera", "tengo-madera-y-fruta", // Z04: Luna's two classes
        "tengo-madera-pero-no-agua", "necesito-agua-pero-no-tengo", "tienes-agua-said", "hay-agua",
        "mucho-gusto-said", "quiero-comprar-pan-pero-no-tengo-monedas", // Z07: lesson 4, «En la tienda»
        "necesito-monedas-pero-no-tengo", "si-quiero-comprar-pan", "voy-a-la-panaderia-del-pueblo", // Z08: lesson 5, «El pueblo»
    ];

    private static readonly Lazy<IReadOnlyList<PhraseRow>> LoadedRows = new(ReadRows);

    private static IReadOnlyList<PhraseRow> Rows => LoadedRows.Value;

    private static IEnumerable<PhraseRow> LearnerRows => Rows.Where(static r => r.Says is "says" or "both");

    private static IEnumerable<PhraseRow> HeardRows => Rows.Where(static r => r.Says is "hears" or "both");

    [Fact]
    public void TheSheetHoldsExactlyTheHundredAndEightyPhrasesInOrder()
    {
        Assert.Equal(ExpectedIds, Rows.Select(static r => r.Id));
        foreach (var row in Rows)
        {
            Assert.Matches("^[a-z]+(-[a-z]+)*$", row.Id);
            Assert.Contains(row.Says, new[] { "says", "hears", "both", "does" });
            Assert.False(string.IsNullOrWhiteSpace(row.English), $"{row.Id} has no English.");
            Assert.False(string.IsNullOrWhiteSpace(row.Card), $"{row.Id} has no support card.");
            Assert.False(string.IsNullOrWhiteSpace(row.Situation), $"{row.Id} has no NPC and situation.");
            Assert.True(row.Reviewer == "pending" || row.Reviewer.StartsWith("llm-opus (provisional)", StringComparison.Ordinal) || row.Reviewer.StartsWith("native:", StringComparison.Ordinal),
                $"{row.Id}: reviewer '{row.Reviewer}'.");
            Assert.True(DateOnly.TryParseExact(row.Date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _), $"{row.Id}: date '{row.Date}'.");
        }
    }

    [Fact]
    public void TheSpanishKeepsItsAccentsAndInvertedMarks()
    {
        Assert.Equal("¿Qué necesitas?", Rows.Single(static r => r.Id == "que-necesitas").Spanish);
        Assert.Equal("Quiero agua, por favor.", Rows.Single(static r => r.Id == "pedir-agua").Spanish);
        Assert.Equal("¿Quieres pan?", Rows.Single(static r => r.Id == "quieres-pan").Spanish);
        Assert.Equal("Sí, por favor.", Rows.Single(static r => r.Id == "si-por-favor").Spanish);
        Assert.Equal("No, gracias.", Rows.Single(static r => r.Id == "no-gracias").Spanish);
        Assert.Equal("¿Dónde está el río?", Rows.Single(static r => r.Id == "donde-esta-el-rio").Spanish);
        Assert.Equal("Adiós.", Rows.Single(static r => r.Id == "adios").Spanish);
        Assert.Equal("No sé.", Rows.Single(static r => r.Id == "no-se").Spanish);
        Assert.All(Rows, static row => Assert.True(row.Spanish.IsNormalized(NormalizationForm.FormC), $"{row.Id} is not in NFC."));
    }

    [Fact]
    public void EveryLearnerPhraseAndVariantIsAnExampleOfItsIntent()
    {
        var bundle = GameContent.Bundle;
        foreach (var row in LearnerRows)
        {
            var intent = bundle.Intents.Intents.SingleOrDefault(i => i.Id.Value == row.Intent);
            Assert.True(intent is not null, $"{row.Id}: the bundle has no intent '{row.Intent}'.");
            var examples = intent.Examples.Select(Plain).ToHashSet(StringComparer.Ordinal);
            foreach (var text in row.Texts)
            {
                // A line that opens with a greeting and says more is read as its rest (Greeting.Rest, Z03), so the rest is the example.
                var rest = RestAfterGreeting(row, text);
                Assert.True(examples.Contains(Plain(text)) || rest is not null && examples.Contains(Plain(rest)), $"{row.Id}: '{text}' is not an example of intent {row.Intent} in intents.json.");
            }
        }
    }

    [Fact]
    public void EveryLearnerPhraseAndVariantResolvesToItsIntentAtItsPromptWithNoError()
    {
        foreach (var row in LearnerRows)
        {
            var prompt = GameContent.Bundle.Prompts[row.Prompt];
            Assert.Contains(row.Intent, prompt.AllowedIntentIds);
            foreach (var text in row.Texts)
            {
                var result = ReadAsTheGameDoes(row, text);

                Assert.True(result.Verdict.Intent.Value == row.Intent, $"{row.Id}: '{text}' resolved to {result.Verdict.Intent.Value}, not {row.Intent}.");
                Assert.True(result.Verdict.Communicated, $"{row.Id}: '{text}' was not communicated.");
                Assert.True(result.Verdict.Errors.Count == 0,
                    $"{row.Id}: '{text}' has errors {string.Join(", ", result.Verdict.Errors.Select(static e => e.Tag))}.");
            }
        }
    }

    [Fact]
    public void EveryLearnerErrorExampleGivesExactlyTheCodesTheSheetNames()
    {
        foreach (var row in LearnerRows)
        {
            Assert.True(row.ErrorText is not null && row.ErrorCodes.Count > 0, $"{row.Id} has no learner error example.");
            var result = ReadAsTheGameDoes(row, row.ErrorText!);

            var given = result.Verdict.Errors.Select(static e => e.Tag).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToList();
            Assert.True(row.ErrorCodes.Order(StringComparer.Ordinal).SequenceEqual(given), $"{row.Id}: '{row.ErrorText}' at {row.Prompt} gives [{string.Join(", ", given)}], the sheet names [{string.Join(", ", row.ErrorCodes)}].");
            Assert.True(result.Verdict.Intent.Value == row.Intent, $"{row.Id}: '{row.ErrorText}' resolved to {result.Verdict.Intent.Value}, not {row.Intent}.");
        }
    }

    [Fact]
    public void EveryHeardPhraseIsTheTextOfItsPromptOrOfADialogueLine()
    {
        foreach (var row in HeardRows)
        {
            var prompt = GameContent.Bundle.Prompts[row.Prompt];
            var lineTexts = row.AudioLineIds.Select(LineText).ToList();
            Assert.True(
                Plain(prompt.Text ?? string.Empty) == Plain(row.Spanish) || lineTexts.Any(t => Plain(t) == Plain(row.Spanish)),
                $"{row.Id}: '{row.Spanish}' is neither the text of prompt {row.Prompt} nor of a line in {string.Join(", ", row.AudioLineIds)}.");
            Assert.True(row.AudioLineIds.Count > 0, $"{row.Id} is heard but names no audio line.");
            Assert.True(lineTexts.Any(t => Plain(t) == Plain(row.Spanish)), $"{row.Id}: no audio line says exactly '{row.Spanish}'.");
        }
    }

    [Fact]
    public void EveryInstructionIsALineOfItsNpcWithNoIntentPromptVariantOrLearnerError()
    {
        // W05: a does row is an instruction an NPC gives while a procedure is done. It has no intent, no prompt, no variant and no learner error (the
        // columns say -), and its audio lines say it. W10 added the bread's nine; the rule holds for each one.
        foreach (var row in Rows.Where(static r => r.Says == "does"))
        {
            Assert.True(row.Intent == "-" && row.Prompt == "-", $"{row.Id}: a does row names an intent or a prompt.");
            Assert.Empty(row.Variants);
            Assert.Null(row.ErrorText);
            Assert.True(row.AudioLineIds.Count > 0, $"{row.Id} is an instruction and names no audio line.");
            Assert.True(row.AudioLineIds.Select(LineText).Any(t => Plain(t) == Plain(row.Spanish)), $"{row.Id}: no audio line says exactly '{row.Spanish}'.");
        }
    }

    [Fact]
    public void EveryAudioLineIdExistsInTheBundleAndSaysItsPhrase()
    {
        foreach (var row in Rows)
        {
            foreach (var id in row.AudioLineIds)
            {
                var text = LineText(id);
                Assert.Contains(Plain(row.Spanish), Plain(text), StringComparison.Ordinal);
            }
        }
    }

    [Fact]
    public void EveryAudioLineIsSlotFree()
    {
        foreach (var id in Rows.SelectMany(static r => r.AudioLineIds))
        {
            Assert.DoesNotContain('{', LineText(id));
        }
    }

    [Fact]
    public void TheRuntimeCopyOfTheSheetAgreesWithThisFileRowByRow()
    {
        // game/phrases.json is the machine-readable copy the game reads (S7, S8), with each row's meaning and card from the locale since C03
        // (content/locale/en/phrases.json); content/PHRASES.md stays the source of truth.
        var runtime = GameContent.Data.Phrases;

        Assert.Equal(Rows.Select(static r => r.Id), runtime.Rows.Select(static r => r.Id));
        foreach (var row in Rows)
        {
            var copy = runtime.Find(row.Id)!;
            Assert.True(copy.Says == row.Says, $"{row.Id}: says '{copy.Says}' in phrases.json, '{row.Says}' in PHRASES.md.");
            // A row that carries the player's name (Z02) is filled for the default player at run time; the sheet keeps {player}.
            string Raw(string value) => copy.NamesPlayer ? value.Replace(GameContent.Data.Locale.Player, "{player}", StringComparison.Ordinal) : value;
            Assert.True(Raw(copy.Spanish) == row.Spanish, $"{row.Id}: Spanish '{copy.Spanish}' in phrases.json, '{row.Spanish}' in PHRASES.md.");
            Assert.True(Raw(copy.English) == row.English, $"{row.Id}: English '{copy.English}' in phrases.json, '{row.English}' in PHRASES.md.");
            Assert.True(copy.Intent == (row.Intent == "-" ? null : row.Intent), $"{row.Id}: intent '{copy.Intent}' in phrases.json, '{row.Intent}' in PHRASES.md.");
            Assert.True(copy.Prompt == (row.Prompt == "-" ? null : row.Prompt), $"{row.Id}: prompt '{copy.Prompt}' in phrases.json, '{row.Prompt}' in PHRASES.md.");
            Assert.True(copy.Variants.Select(Raw).SequenceEqual(row.Variants), $"{row.Id}: variants differ: [{string.Join(" ; ", copy.Variants)}] against [{string.Join(" ; ", row.Variants)}].");
            Assert.True(Raw(copy.Card) == row.Card, $"{row.Id}: card '{copy.Card}' in phrases.json, '{row.Card}' in PHRASES.md.");
            Assert.True(copy.AudioLineIds.SequenceEqual(row.AudioLineIds), $"{row.Id}: audio line ids differ: [{string.Join(" ; ", copy.AudioLineIds)}] against [{string.Join(" ; ", row.AudioLineIds)}].");
        }
    }

    [Fact]
    public void ThePhraseOfEachCardIsThePhraseAndTheRuntimeFileIsListedAsHandAuthoredInTheProvenance()
    {
        var runtime = GameContent.Data.Phrases;
        Assert.All(runtime.Rows, row => Assert.Equal(row.Spanish, row.CardPhrase));

        var provenance = File.ReadAllText(Path.Combine(GameContent.BundleDirectory(), "provenance.json"));
        Assert.Contains("\"path\": \"game/phrases.json\", \"generatedBy\": \"hand-authored\"", provenance, StringComparison.Ordinal);
    }

    private static string LineText(string lineId)
    {
        foreach (var pool in GameContent.Bundle.Dialogue.Pools.Values)
        {
            foreach (var variant in pool.Variants)
            {
                if (variant.LineId == lineId)
                {
                    return variant.Text;
                }
            }
        }

        throw new Xunit.Sdk.XunitException($"The bundle has no dialogue line '{lineId}'.");
    }

    // Case, punctuation and the inverted marks do not matter when a sheet text meets a bundle text; accents do.
    private static string Plain(string text)
    {
        var builder = new StringBuilder();
        foreach (var c in text.Normalize(NormalizationForm.FormC).ToLowerInvariant())
        {
            builder.Append(char.IsLetterOrDigit(c) ? c : ' ');
        }

        return string.Join(' ', builder.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }

    // A row's text for the core: {player} is a name the lexicon knows (Luz), since the intents' examples are held to the lexicon (Z03).
    private static string Fill(string text) => text.Replace("{player}", "Luz", StringComparison.Ordinal);

    // The words after a greeting a line opens with, for a row whose intent is not the greeting itself (the game reads the rest as a second line, Greeting.Rest).
    private static string? RestAfterGreeting(PhraseRow row, string text) =>
        row.Intent == "greet" ? null : Greeting.Rest(text, GameContent.Data.Words);

    // What the game reads: the line, or, when the line is not the row's intent and opens with a greeting, its rest.
    private static PipelineResult ReadAsTheGameDoes(PhraseRow row, string text)
    {
        var whole = new ConversationSession(GameContent.Bundle).Evaluate(text, row.Prompt, Now);
        if (whole.Verdict.Intent.Value != row.Intent && RestAfterGreeting(row, text) is { Length: > 0 } rest)
        {
            return new ConversationSession(GameContent.Bundle).Evaluate(rest, row.Prompt, Now);
        }

        return whole;
    }

    private static string SheetPath()
    {
        var content = Directory.GetParent(GameContent.BundleDirectory())!.FullName;
        return Path.Combine(content, "PHRASES.md");
    }

    private static IReadOnlyList<PhraseRow> ReadRows()
    {
        var rows = new List<PhraseRow>();
        var inTable = false;
        foreach (var line in File.ReadAllLines(SheetPath(), Encoding.UTF8))
        {
            if (!line.StartsWith('|'))
            {
                if (inTable && rows.Count > 0)
                {
                    break;
                }

                continue;
            }

            var cells = line.Trim().Trim('|').Split('|').Select(static c => c.Trim()).ToArray();
            if (cells[0] == "id")
            {
                Assert.Equal(13, cells.Length);
                inTable = true;
                continue;
            }

            if (!inTable || cells[0].StartsWith("---", StringComparison.Ordinal))
            {
                continue;
            }

            Assert.Equal(13, cells.Length);
            rows.Add(new PhraseRow(
                cells[0], cells[1], cells[2], cells[3], cells[4], cells[5], List(cells[6]), cells[7], cells[8], cells[9], List(cells[10]), cells[11], cells[12]));
        }

        return rows;
    }

    private static IReadOnlyList<string> List(string cell)
    {
        return cell == "-" ? [] : cell.Split(" ; ", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }

    private sealed record PhraseRow(
        string Id,
        string Says,
        string Spanish,
        string English,
        string Intent,
        string Prompt,
        IReadOnlyList<string> Variants,
        string LearnerError,
        string Situation,
        string Card,
        IReadOnlyList<string> AudioLineIds,
        string Reviewer,
        string Date)
    {
        /// <summary>The phrase and its accepted variants.</summary>
        public IEnumerable<string> Texts => Variants.Prepend(Spanish).Select(Fill);

        /// <summary>The text of the learner error example: <c>text (code, code)</c>.</summary>
        public string? ErrorText => LearnerError == "-" ? null : Fill(LearnerError[..LearnerError.LastIndexOf('(')].Trim());

        /// <summary>The error codes of the learner error example.</summary>
        public IReadOnlyList<string> ErrorCodes => LearnerError == "-"
            ? []
            : LearnerError[(LearnerError.LastIndexOf('(') + 1)..].TrimEnd(')').Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }
}
