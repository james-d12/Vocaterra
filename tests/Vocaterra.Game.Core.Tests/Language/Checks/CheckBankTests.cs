using Vocaterra.Game.Core.Content;
using Vocaterra.Game.Core.Language.Checks;
using Vocaterra.Game.Core.Language.Phrases;
using Vocaterra.Game.Core.Language.Speech;
using Vocaterra.Game.Core.Tests.TestSupport;

namespace Vocaterra.Game.Core.Tests.Language.Checks;

/// <summary>
/// The check battery's items (<c>game/checks.json</c>, S11): what is in the bundle, that a bad item is refused when it is read, and since village-plan V07 the
/// lesson each belongs to.
/// </summary>
public sealed class CheckBankTests
{
    private static IReadOnlyList<CheckItem> Bank => RouteScene.DataOf(TestGame.Bundle).Checks;

    private static PhraseSheet Sheet => RouteScene.DataOf(TestGame.Bundle).Phrases;

    // One comprehension item and one production item, valid on their own; the tests break one thing at a time.
    private const string Comprehension =
        """{"id":"hear.x","kind":"comprehension","phrase":"pedir-agua","lesson":null,"line":"phrase.pedir-agua","spanish":"Quiero agua, por favor.","question":"?","options":[{"label":"a"},{"label":"b"},{"label":"c"}],"correct":0}""";

    private const string Production =
        """{"id":"say.x","kind":"production","phrase":"pedir-agua","lesson":null,"situation":"You want water.","prompt":"shopkeeper.need","intent":"request_item"}""";

    private static string Battery(params string[] items) => """{"schemaVersion":2,"items":[""" + string.Join(",", items) + "]}";

    [Fact]
    public void TheBundleHoldsThirtyFiveComprehensionItemsAndSixtyThreeProductionItems()
    {
        // The pilot's 31 (sixteen heard, fifteen said) and, since village-plan V10, El pueblo's eight (four of each), since V11 Números y pan's eight, since V12 Gente
        // del pueblo's eight, since V13 ¿Cómo es?'s eight, since V14 Ayer en el pueblo's eight, since V17 Mañana en el pueblo's eight (four of
        // each) since V15 El mercado's eight (three heard, five said) and since W10 En la panadería's eight (four of each); Z03 swapped the first lesson's items for «Hola»'s (three heard, six said); Z04 swapped the first class's eight for seven (one heard, six said) and added the second class's five (one heard, four said).
        var bank = Bank;

        Assert.Equal(98, bank.Count); // Z13 Ayer en el pueblo: two heard items and «tengo que ir» out, two said in (say.fue-a-la-panaderia, say.domingo-compro-madera) // Z12 Ayer: four items (one heard, three said) // Z11 Personas: three items for three (the heard «¿Qué quieren ustedes?» became «Sí, hay pan. Cuesta dos monedas.»; the said «Ella quiere fruta» and «Necesitamos agua» became «Queremos pan y agua» and «Tengo que comprar pan»); before: Z10 Gente del pueblo's eight items became five (two heard dropped with their steps, one heard added for the price of the axe, three said added, three said dropped); before: Z09 Números y pan's eight items became seven (two heard dropped with their steps, the price and the past report dropped, three said added); Z08 El pueblo's eight items became seven; Z07 added the stall class's three said items (mucho-gusto-said, necesito-pan, the whole sentence)
        Assert.Equal(35, bank.Count(static i => i.Kind == CheckItemKind.Comprehension));
        Assert.Equal(
            ["say.pedir-agua", "say.no-gracias", "say.donde-esta-el-rio", "say.hola", "say.me-llamo-player", "say.bien-gracias", "say.que-tal", "say.otra-vez", "say.adios", "say.que-es-esto", "say.si", "say.no", "say.no-se", "say.si-quiero-agua", "say.es-madera-said", "say.no-tengo-agua", "say.necesito-agua", "say.mas-despacio", "say.si-tengo-madera", "say.mucho-gusto-said", "say.necesito-pan", "say.quiero-comprar-pan-pero-no-tengo-monedas", "say.queremos-pan-y-agua", "say.tengo-que-comprar-pan", "say.voy-a-comer-pan", "say.ayer-comi-fruta", "say.necesito-monedas-pero-no-tengo", "say.donde-esta-la-panaderia", "say.voy-a-la-panaderia-del-pueblo", "say.voy-a-comprar-pan", "say.quiero-pan-por-favor", "say.quiero-dos-panes", "say.no-tengo-cuatro-monedas", "say.si-puedo-buscar-madera", "say.voy-a-buscar-madera", "say.como-te-llamas", "say.es-el-herrero", "say.domingo-quiere-madera", "say.quiero-el-hacha-por-favor", "say.me-gusta-la-manzana", "say.la-manzana-es-grande", "say.quiero-una-manzana-roja-por-favor", "say.ayer-compre-pan", "say.ayer-fui-a-la-panaderia", "say.ayer-tuve-que-ir", "say.hizo-pan", "say.fuimos-a-la-panaderia", "say.comieron-pan", "say.fue-a-la-panaderia", "say.domingo-compro-madera", "say.manana-comprare-pan", "say.buscare-madera", "say.ire-a-la-panaderia", "say.hare-pan", "say.vendo-madera", "say.cuanto-es-todo", "say.mas-barato-que", "say.puedo-pagar-con-fruta", "say.manana-vendere-fruta", "say.voy-a-hacer-pan", "say.hice-pan", "say.quiero-harina", "say.vendo-pan"],
            bank.Where(static i => i.Kind == CheckItemKind.Production).Select(static i => i.Id));
        Assert.Equal(
            ["request_item", "deny", "ask_directions", "greet", "ask_name", "state_wellbeing", "ask_wellbeing", "ask_repeat", "farewell", "ask_what", "confirm", "deny", "dont_know", "state_want", "name_object", "state_have", "state_want", "ask_slower", "state_have", "greet", "state_want", "state_want", "state_want", "state_obligation", "state_action", "state_action", "state_want", "ask_directions", "state_action", "state_action", "state_want", "request_item", "state_have", "state_action", "state_action", "ask_name", "name_object", "state_want", "state_want", "state_like", "describe", "request_item", "state_action", "state_action", "state_obligation", "state_action", "state_action", "state_action", "state_action", "state_action", "state_action", "state_action", "state_action", "state_action", "offer_item", "ask_total", "describe", "ask_pay", "state_action", "state_action", "state_action", "request_item", "offer_item"],
            bank.Where(static i => i.Kind == CheckItemKind.Production).Select(static i => i.Intent));
    }

    [Fact]
    public void TheOakPiecesOfTheBuildingSeriesAreLessonFreeSoNoCheckItemSaysThem()
    {
        // K05: the log, stairs, slab, fence, gate, door and trapdoor are items and words with no lesson and no check in this series (building plan 3.7).
        var words = new[] { "tronco", "escalera", "losa", "valla", "portón", "puerta", "trampilla" };
        foreach (var item in Bank)
        {
            var text = string.Join(' ', item.Id, item.Phrase, item.Spanish, item.Line, item.Prompt).ToLowerInvariant();
            Assert.DoesNotContain(words, w => System.Text.RegularExpressions.Regex.IsMatch(text, $@"\b{w}s?\b"));
        }
    }

    [Fact]
    public void EveryItemBelongsToALessonOrIsOneOfTheFreeRunsEight()
    {
        // village-plan V07: read from each item's phrase and the lessons' steps. Eight belong to no lesson: the stall's exchange and the mayor's directions of the
        // first session's free run (que-necesitas, quieres-pan, pedir-agua, no-gracias, donde-esta-el-rio), which no lesson's step practises.
        var bank = RouteScene.DataOf(TestGame.Bundle).Checks;
        Assert.Equal(3, bank.CoreSessions);
        Assert.Equal(
            ["hear.que-necesitas", "hear.quieres-pan", "hear.pedir-agua", "hear.no-gracias", "hear.donde-esta-el-rio", "say.pedir-agua", "say.no-gracias", "say.donde-esta-el-rio"],
            bank.Where(static i => i.Lesson is null).Select(static i => i.Id));
        Assert.Equal(["hear.necesitas-madera", "hear.me-llamo", "hear.mucho-gusto", "say.hola", "say.me-llamo-player", "say.bien-gracias", "say.que-tal", "say.otra-vez", "say.adios"], bank.Where(static i => i.Lesson == "first-words").Select(static i => i.Id)); // «Hola» (Z03)
        Assert.Equal(["hear.es-madera", "say.que-es-esto", "say.si", "say.no", "say.no-se", "say.si-quiero-agua", "say.es-madera-said"], bank.Where(static i => i.Lesson == "first-class").Select(static i => i.Id)); // Luna's first class (Z04)
        Assert.Equal(["say.no-tengo-agua", "say.necesito-agua", "say.mas-despacio", "say.si-tengo-madera", "hear.hay-agua"], bank.Where(static i => i.Lesson == "tengo-y-necesito").Select(static i => i.Id)); // her second class (Z04)
        Assert.Equal(["say.queremos-pan-y-agua", "say.tengo-que-comprar-pan", "hear.si-hay-pan"], bank.Where(static i => i.Lesson == "personas").Select(static i => i.Id));
        Assert.Equal(["hear.que-vas-a-comer", "hear.que-comiste-ayer", "say.voy-a-comer-pan", "say.ayer-comi-fruta"], bank.Where(static i => i.Lesson == "ayer-y-manana").Select(static i => i.Id));
        Assert.Equal(
            ["hear.que-buscas", "hear.esta-a-la-izquierda", "hear.adonde-vas", "say.necesito-monedas-pero-no-tengo", "say.donde-esta-la-panaderia", "say.voy-a-la-panaderia-del-pueblo", "say.voy-a-comprar-pan"],
            bank.Where(static i => i.Lesson == "el-pueblo").Select(static i => i.Id));
        Assert.Equal(
            ["hear.tengo-cinco-panes", "hear.cuantos-panes", "say.quiero-pan-por-favor", "say.quiero-dos-panes", "say.no-tengo-cuatro-monedas", "say.si-puedo-buscar-madera", "say.voy-a-buscar-madera"],
            bank.Where(static i => i.Lesson == "numeros-y-pan").Select(static i => i.Id));
        Assert.Equal(
            ["hear.necesito-dos-bloques", "say.como-te-llamas", "say.es-el-herrero", "say.domingo-quiere-madera", "say.quiero-el-hacha-por-favor"],
            bank.Where(static i => i.Lesson == "gente-del-pueblo").Select(static i => i.Id));
        Assert.Equal(
            ["hear.mis-manzanas-son-rojas", "hear.mis-plantas-necesitan-agua", "say.me-gusta-la-manzana", "say.la-manzana-es-grande", "say.quiero-una-manzana-roja-por-favor"],
            bank.Where(static i => i.Lesson == "como-es").Select(static i => i.Id));
        Assert.Equal(
            ["hear.el-dia-de-ayer", "hear.adonde-fueron", "say.hizo-pan", "say.fuimos-a-la-panaderia", "say.comieron-pan", "say.fue-a-la-panaderia", "say.domingo-compro-madera"],
            bank.Where(static i => i.Lesson == "ayer-en-el-pueblo").Select(static i => i.Id));
        Assert.Equal(
            ["hear.que-haras-manana", "hear.tendre-pan", "hear.mar-tiene-madera", "hear.el-dia-de-manana", "say.manana-comprare-pan", "say.buscare-madera", "say.ire-a-la-panaderia", "say.hare-pan"],
            bank.Where(static i => i.Lesson == "manana-en-el-pueblo").Select(static i => i.Id));
        Assert.Equal(
            ["hear.once-a-quince", "hear.tengo-quince-manzanas", "hear.que-venderas-manana", "say.vendo-madera", "say.cuanto-es-todo", "say.mas-barato-que", "say.puedo-pagar-con-fruta", "say.manana-vendere-fruta"],
            bank.Where(static i => i.Lesson == "el-mercado").Select(static i => i.Id));
        Assert.Equal(
            ["hear.mezcla", "hear.saca-el-pan", "hear.hoy-vamos-a-hacer-pan", "hear.que-hiciste", "say.voy-a-hacer-pan", "say.hice-pan", "say.quiero-harina", "say.vendo-pan"],
            bank.Where(static i => i.Lesson == "en-la-panaderia").Select(static i => i.Id));

        // An item of a lesson checks a phrase or a line of that lesson's steps.
        var lessons = RouteScene.DataOf(TestGame.Bundle).Lessons;
        foreach (var item in bank.Where(static i => i.Lesson is not null))
        {
            var steps = lessons.Find(item.Lesson!)!.Steps;
            Assert.True(steps.Any(s => s.Phrase == item.Phrase || (item.Line.Length > 0 && s.Line?.LineId == item.Line)), $"{item.Id} checks nothing of {item.Lesson}");
        }
    }

    [Fact]
    public void AnItemMustSayItsLessonAndTheLessonMustExist()
    {
        Assert.Throws<InvalidDataException>(() => Parse(Battery(Production.Replace("\"lesson\":null,", string.Empty, StringComparison.Ordinal))));
        Assert.Equal("first-words", Parse(Battery(Production.Replace("\"lesson\":null", "\"lesson\":\"first-words\"", StringComparison.Ordinal)))[0].Lesson);
        Assert.Empty(Problems(Battery(Production.Replace("\"lesson\":null", "\"lesson\":\"first-words\"", StringComparison.Ordinal))));

        var problems = Problems(Battery(Production.Replace("\"lesson\":null", "\"lesson\":\"no-such-lesson\"", StringComparison.Ordinal)));

        Assert.Contains("game/checks.json: item 'say.x' belongs to the lesson 'no-such-lesson', which is not a lesson (first-words, first-class, tengo-y-necesito, en-la-tienda, el-pueblo, numeros-y-pan, gente-del-pueblo, personas, como-es, ayer, ayer-en-el-pueblo, manana-en-el-pueblo, el-mercado, en-la-panaderia, ayer-y-manana).", problems);
    }

    [Fact]
    public void EveryComprehensionItemHasThreeOptionsAndAnAnswerAmongThem()
    {
        foreach (var item in Bank.Where(static i => i.Kind == CheckItemKind.Comprehension))
        {
            Assert.Equal(3, item.Options.Count);
            Assert.InRange(item.Correct, 0, 2);
            Assert.All(item.Options, static option => Assert.False(string.IsNullOrWhiteSpace(option.Label)));
        }
    }

    [Fact]
    public void EveryComprehensionLineIsAPrerenderedSpeechLine()
    {
        var lines = SpeechLines.Enumerate(TestGame.Bundle, TestGame.Nouns, Sheet, TestGame.Data.Npcs).Select(static l => l.LineId).ToHashSet(StringComparer.Ordinal);

        foreach (var item in Bank.Where(static i => i.Kind == CheckItemKind.Comprehension))
        {
            Assert.Contains(item.Line, lines);
        }
    }

    [Fact]
    public void EveryProductionItemIsGradedAtItsRowsPrompt()
    {
        var sheet = Sheet;

        foreach (var item in Bank.Where(static i => i.Kind == CheckItemKind.Production))
        {
            Assert.Equal(sheet.Find(item.Phrase)!.Prompt, item.Prompt);
            Assert.True(sheet.Find(item.Phrase)!.IsLearnerPhrase);
        }
    }

    [Fact]
    public void AnItemThatNamesNoPhraseOfTheSheetIsRefused()
    {
        var json = Battery(Comprehension.Replace("\"pedir-agua\"", "\"no-such-phrase\"", StringComparison.Ordinal));

        Assert.Contains(Problems(json), static p => p.Contains("no-such-phrase", StringComparison.Ordinal));
    }

    [Fact]
    public void AComprehensionAnswerOutsideItsOptionsIsRefused()
    {
        var json = Battery(Comprehension.Replace("\"correct\":0", "\"correct\":3", StringComparison.Ordinal));

        Assert.Throws<InvalidDataException>(() => Parse(json));
    }

    [Fact]
    public void AComprehensionItemNeedsThreeOptions()
    {
        var json = Battery(Comprehension.Replace(",{\"label\":\"c\"}", string.Empty, StringComparison.Ordinal));

        Assert.Throws<InvalidDataException>(() => Parse(json));
    }

    [Fact]
    public void AProductionItemIsGradedAtAPromptTheBundleHas()
    {
        var json = Battery(Production.Replace("\"shopkeeper.need\"", "\"no-such-prompt\"", StringComparison.Ordinal));

        Assert.Contains(Problems(json), static p => p.Contains("no-such-prompt", StringComparison.Ordinal));
    }

    [Fact]
    public void AProductionItemOnAPhraseTheLearnerDoesNotSayIsRefused()
    {
        var json = Battery(Production.Replace("\"pedir-agua\"", "\"que-necesitas\"", StringComparison.Ordinal));

        Assert.Contains(Problems(json), static p => p.Contains("a phrase the learner does not say", StringComparison.Ordinal));
    }

    [Fact]
    public void AComprehensionItemThatPlaysNoSpeechLineIsRefused()
    {
        var json = Battery(Comprehension.Replace("\"phrase.pedir-agua\"", "\"phrase.no-such-line\"", StringComparison.Ordinal));

        Assert.Contains(Problems(json), static p => p.Contains("phrase.no-such-line", StringComparison.Ordinal));
    }

    [Fact]
    public void AValidBatteryHasNoProblemsWithTheBundle()
    {
        Assert.Empty(Problems(Battery(Comprehension, Production)));
    }

    // The references of the items are checked against the other files by the validator (content-plan C02), as the game's load does.
    // The shipped battery's locale strings are orphans once a fixture replaces the battery, so those are left out.
    private static IReadOnlyList<string> Problems(string json) =>
        GameDataValidator.Validate(TestGame.Data.WithChecks(Parse(json))).Where(static p => !p.EndsWith("(an orphan).", StringComparison.Ordinal)).ToList();

    // The fixtures keep their text inline; it is split into locale strings as the shipped battery's is (C03).
    private static CheckBank Parse(string json)
    {
        var (file, strings) = LocaleFixture.SplitChecks(json);
        return CheckBank.Parse(file, TestGame.Locale.With(strings));
    }

    [Fact]
    public void TwoItemsWithOneIdAreRefused()
    {
        var json = Battery(Production, Production);

        Assert.Throws<InvalidDataException>(() => Parse(json));
    }

    [Fact]
    public void AnEmptyBatteryAndAnUnknownSchemaAreRefused()
    {
        Assert.Throws<InvalidDataException>(() => Parse("""{"schemaVersion":2,"items":[]}"""));
        Assert.Throws<InvalidDataException>(() => Parse(Battery(Production).Replace("\"schemaVersion\":2", "\"schemaVersion\":1", StringComparison.Ordinal))); // before V07's lessons
        Assert.Throws<InvalidDataException>(() => Parse(Battery(Production).Replace("\"schemaVersion\":2", "\"schemaVersion\":3", StringComparison.Ordinal)));
        Assert.Throws<InvalidDataException>(() => Parse(Battery(Production).Replace("\"schemaVersion\":2,", "\"schemaVersion\":2,\"coreSessions\":0,", StringComparison.Ordinal)));
        Assert.Throws<InvalidDataException>(() => CheckBank.Parse("not json", TestGame.Locale));
    }

    [Fact]
    public void AValidBatteryParses()
    {
        var items = Parse(Battery(Comprehension, Production));

        Assert.Equal(["hear.x", "say.x"], items.Select(static i => i.Id));
        Assert.Equal("Quiero agua, por favor.", items[0].Spanish);
        Assert.Equal("request_item", items[1].Intent);
    }
}
