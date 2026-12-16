using Vocaterra.Game.Core.Language.Phrases;
using Vocaterra.Game.Core.Npc;
using Vocaterra.Game.Core.Tests.TestSupport;

namespace Vocaterra.Game.Core.Tests.Language.Phrases;

/// <summary>
/// The run-time phrase sheet (<c>game/phrases.json</c>, S7): what each NPC prompt expects of the learner (the "Esperaba" of the panel's heard-versus-expected
/// line), and the labels of the buttons for the choices the repair ladder offers. That the file agrees with <c>content/PHRASES.md</c> row by row is
/// tested in the host tests (<c>PhraseSheetFileTests</c>).
/// </summary>
public sealed class PhraseSheetLookupTests
{
    private static PhraseSheet Sheet => RouteScene.DataOf(TestGame.Bundle).Phrases;

    [Fact]
    public void ARowWhoseEveryVariantIsInThePluralNamesTheItemAsked()
    {
        // V30: `quiero manzanas` names the item `manzana` (the catalogue's plural), not only a text that says the singular.
        var row = new PhraseRow("quiero-manzanas", "says", "Quiero manzanas.", "I want apples.", "request_item", "baker.open", ["Quiero dos manzanas."], "Quiero manzanas.", []);
        var slots = new Dictionary<string, string> { ["item"] = "manzana" };

        Assert.Equal("quiero-manzanas", PhraseSheet.OfIntent([row], "request_item", slots, TestGame.Nouns));
        Assert.Null(PhraseSheet.OfIntent([row], "request_item", new Dictionary<string, string> { ["item"] = "pan" }, TestGame.Nouns));
    }

    [Fact]
    public void TheBundleHoldsThePhrasesOfTheSheetInOrder()
    {
        var sheet = Sheet;

        Assert.Equal(
            ["que-necesitas", "pedir-agua", "quieres-pan", "si-por-favor", "no-gracias", "donde-esta-el-rio", "hola", "gracias", "adios", "que-tal", "muy-bien", "no-se", "ayuda",
                "me-llamo", "es-madera", "si", "no", "que-es-esto", "quieres-fruta", "de-nada", "otra-vez", "mas-despacio", "necesitas-madera", "vamos-al-pueblo", "hola-luna",
                "que-quieres", "quiero-madera", "tienes-fruta", "tengo-fruta", "necesito-agua",
                "que-quiere-luna", "que-necesita-usted", "necesito-pan",
                "ayer-compre-pan", "compre-agua", "ayer-fui-a-la-panaderia", "ayer-comi-una-manzana", "ayer-tuve-que-ir", "ayer-fui-y-compre-pan", "ayer-queria-pan",
                "que-buscas", "donde-esta-la-panaderia", "esta-a-la-izquierda", "donde-esta-la-herreria", "esta-lejos", "esta-cerca", "hay-tres-casas", "hay-un-pozo", "adonde-vas", "voy-a-la-panaderia",
                "que-vas-a-hacer-alli", "voy-a-comprar-pan", "el-letrero", "fuiste-a-la-panaderia", "fui-a-la-panaderia",
                "cuantos-panes", "tengo-cinco-panes", "quiero-pan-por-favor", "no-tengo-cuatro-monedas", "si-puedo-buscar-madera", "quiero-dos-panes", "cuanto-cuesta", "voy-a-buscar-madera",
                "hay-pan",
                "como-te-llamas", "me-llamo-domingo", "que-haces", "es-el-herrero", "domingo-quiere-madera", "quiero-el-hacha-por-favor", "necesito-dos-bloques", "toma-el-hacha", "queremos-pan-y-agua", "tenemos-fruta", "necesitamos-monedas", "tengo-que-comprar-pan", "si-hay-pan",
                "mis-manzanas-son-rojas", "como-es-la-manzana", "me-gusta-la-manzana", "me-gusta-mucho", "la-manzana-es-grande", "quiero-una-manzana-roja-por-favor", "mis-plantas-necesitan-agua", "voy-a-buscar-agua", "toma-tres-manzanas",
                "el-dia-de-ayer", "que-hizo-luz", "hizo-pan", "adonde-fue-mar", "fue-a-la-panaderia", "adonde-fueron", "fuimos-a-la-panaderia", "que-comieron", "comieron-pan", "que-compro-domingo", "domingo-compro-madera",
                "que-haras-manana", "manana-comprare-pan", "tendre-pan", "luz-necesita-madera", "buscare-madera", "mar-tiene-madera", "ire-a-la-panaderia", "el-dia-de-manana", "que-haras-tu", "hare-pan",
                "tienes-veinte-panes", "tienes-quince-panes", "es-caro", "es-barato", "manzanas-del-mercado", "mas-barata-que-un-pan", "aqui-hay-de-todo", "quiero-vender-madera", "vendo-madera", "cuanto-es-todo", "es-muy-caro", "mas-barato-que", "puedo-pagar-con-fruta", "manana-vendere-fruta", "compre-tres-manzanas",
                "once-a-quince", "dieciseis-a-veinte", "cuantos-panes-tengo", "quince-monedas", "te-compro-fruta",
        "pon-la-harina", "echa-el-agua", "mezcla", "pon-la-madera", "pon-la-masa", "saca-el-pan", "haz-la-masa", "haz-el-pan-horno", "haz-pan", "voy-a-hacer-pan", "hice-pan", "quiero-harina", "vendo-pan", "hoy-vamos-a-hacer-pan", "que-hiciste", "todavia-no", "toma-aqui-tienes", "quieres-hacer-pan",
                "que-tienes-para-mi", "aqui-tienes-tres-frutas", "aqui-tienes-cinco-bloques", "aqui-tienes-la-madera-y-las-monedas", "aqui-tienes-el-agua", "quiero-una-habitacion", "hay-una-habitacion", "quiero-un-terreno", "cuanto-cuesta-el-terreno",
                "me-llamo-player", "bien-gracias", "hola-me-llamo-player", "mucho-gusto", "muy-bien-gracias", "hasta-luego",
                "es-madera-said", "es-agua", "es-una-fruta", "si-quiero-agua", "si-quiero-madera-por-favor", "quiero-agua-por-favor", "quiero-madera-por-favor", "si-tengo-madera", "no-tengo-agua", "tengo-madera", "tengo-madera-y-fruta", "tengo-madera-pero-no-agua",
                "necesito-agua-pero-no-tengo", "tienes-agua-said", "hay-agua",
                "mucho-gusto-said", "quiero-comprar-pan-pero-no-tengo-monedas",
                "necesito-monedas-pero-no-tengo", "si-quiero-comprar-pan", "voy-a-la-panaderia-del-pueblo"],
            sheet.Rows.Select(static r => r.Id));
        Assert.Equal("Quiero agua, por favor.", sheet.Find("pedir-agua")!.CardPhrase);
        Assert.Equal("¿Dónde está el río?", sheet.Find("donde-esta-el-rio")!.CardPhrase);
        Assert.Null(sheet.Find("no-such-phrase"));
    }

    [Fact]
    public void TheStallsQuestionExpectsTheRequestForWaterWhateverWasHeard()
    {
        var sheet = Sheet;

        // Understood: the row of the intent that matched.
        Assert.Equal("pedir-agua", sheet.Expected("shopkeeper.need", "request_item", true, "quiero agua")!.Id);

        // Not understood: the prompt's only learner phrase (help and "no sé" are not what the prompt waits for).
        Assert.Equal("pedir-agua", sheet.Expected("shopkeeper.need", "unknown", false, "quiero agua mesa")!.Id);
        Assert.Equal("pedir-agua", sheet.Expected("shopkeeper.need", "ask_help", true, "ayuda")!.Id);
        Assert.Equal("pedir-agua", sheet.Expected("shopkeeper.need", "dont_know", true, "no sé")!.Id);
    }

    [Fact]
    public void AnOfferHasTwoPhrasesAndTheMatchedIntentPicksOneAndTheClosestOneWhenNothingMatched()
    {
        var sheet = Sheet;

        Assert.Equal("si-por-favor", sheet.Expected("shopkeeper.offer", "confirm", true, "claro")!.Id);
        Assert.Equal("no-gracias", sheet.Expected("shopkeeper.offer", "deny", true, "no gracias")!.Id);
        Assert.Equal("no-gracias", sheet.Expected("shopkeeper.offer", "unknown", false, "no gracia")!.Id);
        Assert.Equal("si-por-favor", sheet.Expected("shopkeeper.offer", "unknown", false, "si por favo")!.Id);
        Assert.Equal("si-por-favor", sheet.Expected("shopkeeper.offer", "unknown", false, string.Empty)!.Id); // nothing heard: the first row

        // The guide's offer at the camp is answered with the same two phrases.
        Assert.Equal("no-gracias", sheet.Expected("guide.offer", "deny", true, "no")!.Id);
        Assert.Equal(["si-por-favor", "no-gracias"], sheet.PhrasesAt("guide.offer").Select(static r => r.Id));
    }

    [Fact]
    public void APromptAnNpcWaitsOnWithNoRowsIsAnsweredLikeAnotherNpcPromptThatAcceptsTheSame()
    {
        // V01: the guide's offer took the stall's offer rows by name in the code. Now any prompt an NPC file names (guide.offer: the yes-no answer set, confirm, deny,
        // help, "no sé") that no row names takes the rows of another NPC's prompt that accepts exactly the same answers (shopkeeper.offer). The guide's open prompt
        // and her review share an answer set with the mayor's but not its intents, so they stay without rows; a lesson's prompt is not an NPC's.
        Assert.Empty(Sheet.PhrasesAt("guide.open"));
        Assert.Empty(Sheet.PhrasesAt("guide.review"));
        Assert.Empty(Sheet.PhrasesAt("guide.lesson_name"));

        // The rule comes from the data: NPCs that waited on guide.lesson_name and first-words.unstuck (one answer set, the same intents) would share first-words.unstuck's rows.
        var npcs = TestGame.Data.Npcs;
        var roster = NpcRoster.Of(
        [
            npcs.Find("guide")! with { Prompts = new Dictionary<string, string>(StringComparer.Ordinal) { ["idle"] = "guide.lesson_name" }, ReviewPrompt = null },
            npcs.Find("mayor")! with { Prompts = new Dictionary<string, string>(StringComparer.Ordinal) { ["idle"] = "first-words.unstuck" } },
        ]);
        var sheet = PhraseSheet.Load(TestGame.Bundle, TestGame.Locale, roster, TestGame.Nouns);
        Assert.Equal(["otra-vez", "mas-despacio"], sheet.PhrasesAt("guide.lesson_name").Select(static r => r.Id));
        Assert.Empty(sheet.PhrasesAt("guide.offer")); // no NPC waits on it here
    }

    [Fact]
    public void AcceptedSpeechUsesTheUtteranceWhenSeveralModelsShareAnIntent()
    {
        Assert.Equal("hola", Sheet.Expected("first-words.hello", "greet", true, "hola")!.Id);
        Assert.Equal("mucho-gusto-said", Sheet.Expected("first-words.hello", "greet", true, "mucho gusto")!.Id);
        Assert.Equal("donde-esta-la-herreria", Sheet.Expected("fisher.open", "ask_directions", true, "donde esta la herreria")!.Id);
    }

    [Fact]
    public void TheMayorsOpenPromptTakesTheRowOfTheIntentThatMatchedAndElseTheClosestRow()
    {
        var sheet = Sheet;

        Assert.Equal("donde-esta-el-rio", sheet.Expected("mayor.open", "ask_directions", true, "dónde está el río")!.Id);
        Assert.Equal("hola", sheet.Expected("mayor.open", "greet", true, "buenos días")!.Id);
        Assert.Equal("hola", sheet.Expected("mayor.open", "unknown", false, "gola")!.Id);
        Assert.Equal("adios", sheet.Expected("mayor.open", "unknown", false, "adiós")!.Id);
        Assert.Equal("donde-esta-el-rio", sheet.Expected("mayor.open", "unknown", false, "donde esta rio")!.Id);
    }

    [Fact]
    public void TheGuidesOpenPromptHasNoRowsOfItsOwnSoOnlyAnIntentThatIsInTheSheetGivesAnExpectedPhrase()
    {
        var sheet = Sheet;

        Assert.Equal("donde-esta-el-rio", sheet.Expected("guide.open", "ask_directions", true, "dónde está el río")!.Id);
        Assert.Null(sheet.Expected("guide.open", "ask_craft", true, "cómo hago una antorcha"));
        Assert.Null(sheet.Expected("guide.open", "unknown", false, "mesa"));
    }

    [Fact]
    public void ChoicesBecomeButtonsLabelledWithTheSheetsPhraseAndTwoPhrasesOfOneRowAreOneButton()
    {
        var sheet = Sheet;

        // What the core offers at the stall's question: the first three of the answer set's phrases in ordinal order.
        var options = sheet.OptionsFor(["agua por favor", "ayuda", "ayuda por favor"]);

        Assert.Equal(["Quiero agua, por favor.", "Ayuda."], options.Select(static o => o.Label));
        Assert.Equal(["agua por favor", "ayuda"], options.Select(static o => o.Line)); // the choice sends the phrase the NPC offered

        var offer = sheet.OptionsFor(["ayuda", "ayuda por favor", "claro"]);
        Assert.Equal(["Ayuda.", "Sí, por favor."], offer.Select(static o => o.Label));

        var unknown = sheet.OptionsFor(["mesa por favor"]);
        Assert.Equal("Mesa por favor.", unknown.Single().Label); // a phrase that is no row: itself, capitalized
    }

    [Fact]
    public void ThePlainFormIgnoresCaseAccentsAndPunctuation()
    {
        Assert.Equal("donde esta el rio", PhraseSheet.Plain("¿Dónde está el río?"));
        Assert.Equal("si por favor", PhraseSheet.Plain("Sí, por favor."));
        Assert.Equal(string.Empty, PhraseSheet.Plain(" ¿? "));
    }

    [Fact]
    public void AMalformedSheetIsRefusedWithAMessage()
    {
        var locale = TestGame.Locale.With(new Dictionary<string, string>(StringComparer.Ordinal) { ["phrase.a.meaning"] = "A", ["phrase.a.card"] = "A = A" });
        Assert.Throws<InvalidDataException>(() => PhraseSheet.Parse("{ \"schemaVersion\": 2, \"phrases\": [] }", locale));
        Assert.Throws<InvalidDataException>(() => PhraseSheet.Parse("not json", locale));
        Assert.Throws<InvalidDataException>(() => PhraseSheet.Parse(
            "{ \"schemaVersion\": 1, \"phrases\": [ { \"id\": \"a\", \"says\": \"says\", \"spanish\": \"A\" }, { \"id\": \"a\", \"says\": \"says\", \"spanish\": \"A\" } ] }", locale));
        var one = PhraseSheet.Parse("{ \"schemaVersion\": 1, \"phrases\": [ { \"id\": \"a\", \"says\": \"says\", \"spanish\": \"A\" } ] }", locale);
        Assert.Equal(("A", "A = A"), (one.Rows[0].English, one.Rows[0].Card)); // the meaning and the card are the locale's (C03)
        var noText = Assert.Throws<InvalidDataException>(() => PhraseSheet.Parse("{ \"schemaVersion\": 1, \"phrases\": [ { \"id\": \"b\", \"says\": \"says\", \"spanish\": \"B\" } ] }", locale));
        Assert.Contains("phrase.b.meaning", noText.Message, StringComparison.Ordinal);
    }
}
