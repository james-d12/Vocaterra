namespace Vocaterra.Nlp.Es.Tests.Analysis;

using System.Collections.Immutable;
using Vocaterra.Nlp.Content;
using Vocaterra.Nlp.Core.Stages;
using Vocaterra.Nlp.Es.Morphology;
using Vocaterra.Nlp.Language.Analysis;
using Vocaterra.Nlp.Language.Lexicon;
using Vocaterra.Nlp.Language.Morphology;
using Vocaterra.Nlp.Language.SlotGrammar;
using Vocaterra.Nlp.Response.Templates;

/// <summary>
/// M141 (DY02, the diary): the present perfect. <c>haber</c> + a past participle is read as one verb, reported in <c>result.Words</c>; <c>conj.tense</c> for the time
/// markers; the recasts of a misformed perfect. Runs on the lexicon of the bundle.
/// </summary>
public class PresentPerfectTests
{
    private static readonly Lazy<Lexicon> BundleLexicon = new(LoadLexicon);

    private static readonly Lazy<LinguisticAnalyzer> Analyzer = new(static () => new LinguisticAnalyzer(BundleLexicon.Value, SpanishLanguagePack.Instance));

    private static Lexicon LoadLexicon()
    {
        var folder = Path.Combine(AppContext.BaseDirectory, "content", "lexicon");
        var entries = new List<LexiconEntry>();
        foreach (var path in Directory.GetFiles(folder, "*.json").Order(StringComparer.Ordinal))
        {
            entries.AddRange(Lexicon.ReadFile(File.ReadAllBytes(path)).Entries);
        }

        return SpanishLexicon.FromEntries(entries);
    }

    private static AnalysisResult Analyze(string sentence, params string[] grammars)
    {
        return Analyzer.Value.Analyze(TestTokens.From(sentence), [.. grammars.Select(static g => SlotGrammar.Parse(g))]);
    }

    private static string[] Described(string sentence)
    {
        return [.. Analyze(sentence).Errors.Select(static e => $"{e.Tag}|{e.Actual}|{e.Expected}")];
    }

    private static string Reading(AnalysisResult result, int index)
    {
        var r = result.Words![index].Reading!;
        return $"{r.Lemma}|{r.Pos}|{r.Person}|{r.Number}|{r.Tense}|{r.Mood}|{r.VerbForm}";
    }

    // ---- the morphology ----------------------------------------------------------------------------------------------------------------------------------

    private static readonly Lazy<MorphologyGenerator> BundleMorphology = new(static () => new MorphologyGenerator(BundleLexicon.Value));

    [Theory]
    [InlineData("comer", "comido")]
    [InlineData("hablar", "hablado")]
    [InlineData("vivir", "vivido")]
    [InlineData("leer", "leído")]
    [InlineData("traer", "traído")]
    [InlineData("oír", "oído")]
    [InlineData("reír", "reído")]
    [InlineData("ser", "sido")]
    [InlineData("ir", "ido")]
    [InlineData("tener", "tenido")]
    [InlineData("abrir", "abierto")]
    [InlineData("cubrir", "cubierto")]
    [InlineData("descubrir", "descubierto")]
    [InlineData("decir", "dicho")]
    [InlineData("predecir", "predicho")]
    [InlineData("escribir", "escrito")]
    [InlineData("describir", "descrito")]
    [InlineData("hacer", "hecho")]
    [InlineData("deshacer", "deshecho")]
    [InlineData("poner", "puesto")]
    [InlineData("suponer", "supuesto")]
    [InlineData("ver", "visto")]
    [InlineData("prever", "previsto")]
    [InlineData("volver", "vuelto")]
    [InlineData("devolver", "devuelto")]
    [InlineData("resolver", "resuelto")]
    [InlineData("romper", "roto")]
    [InlineData("morir", "muerto")]
    [InlineData("freír", "frito")]
    [InlineData("mover", "movido")]
    [InlineData("maldecir", "maldecido")]
    [InlineData("bendecir", "bendecido")]
    [InlineData("corromper", "corrompido")]
    public void ThePastParticipleOfAVerbIsRegularOrTheIrregularOne(string lemma, string expected)
    {
        Assert.Equal(expected, Fixtures.Morphology.PastParticiple(lemma));
    }

    [Theory]
    [InlineData("comido", "comer", "comido", false)]
    [InlineData("leído", "leer", "leído", false)]
    [InlineData("leido", "leer", "leído", false)]
    [InlineData("sido", "ser", "sido", false)]
    [InlineData("ido", "ir", "ido", false)]
    [InlineData("abierto", "abrir", "abierto", false)]
    [InlineData("descubierto", "descubrir", "descubierto", false)]
    [InlineData("descrito", "describir", "descrito", false)]
    [InlineData("deshecho", "deshacer", "deshecho", false)]
    [InlineData("devuelto", "devolver", "devuelto", false)]
    [InlineData("resuelto", "resolver", "resuelto", false)]
    [InlineData("supuesto", "suponer", "supuesto", false)]
    [InlineData("visto", "ver", "visto", false)]
    [InlineData("abrido", "abrir", "abierto", true)]
    [InlineData("hacido", "hacer", "hecho", true)]
    [InlineData("escribido", "escribir", "escrito", true)]
    [InlineData("descubrido", "descubrir", "descubierto", true)]
    [InlineData("vido", "ver", "visto", true)]
    public void AWordIsReadAsTheParticipleOfALexiconVerb(string form, string lemma, string expected, bool regularized)
    {
        Assert.True(BundleMorphology.Value.TryGetParticiple(form, out var participle));
        Assert.Equal(new ParticipleForm(lemma, expected, regularized), participle);
    }

    [Theory]
    [InlineData("comí")]
    [InlineData("rotó")]
    [InlineData("vistó")]
    [InlineData("decido")]
    [InlineData("comida")]
    [InlineData("puestos")]
    [InlineData("pan")]
    [InlineData("xyzzado")]
    [InlineData("")]
    public void AWordThatIsNoParticipleOfALexiconVerbIsNotOne(string form)
    {
        Assert.False(BundleMorphology.Value.TryGetParticiple(form, out _));
    }

    // ---- the reading ------------------------------------------------------------------------------------------------------------------------------------

    [Theory]
    [InlineData("he comido pan", "comer|verb|1|sg|perf|ind|", "comer|verb|||||part")]
    [InlineData("has comido pan", "comer|verb|2|sg|perf|ind|", "comer|verb|||||part")]
    [InlineData("ha comido pan", "comer|verb|3|sg|perf|ind|", "comer|verb|||||part")]
    [InlineData("hemos comido pan", "comer|verb|1|pl|perf|ind|", "comer|verb|||||part")]
    [InlineData("habéis comido pan", "comer|verb|2|pl|perf|ind|", "comer|verb|||||part")]
    [InlineData("han comido pan", "comer|verb|3|pl|perf|ind|", "comer|verb|||||part")]
    [InlineData("he hablado con luna", "hablar|verb|1|sg|perf|ind|", "hablar|verb|||||part")]
    [InlineData("he vivido aquí", "vivir|verb|1|sg|perf|ind|", "vivir|verb|||||part")]
    [InlineData("he tenido pan", "tener|verb|1|sg|perf|ind|", "tener|verb|||||part")]
    [InlineData("he sido feliz", "ser|verb|1|sg|perf|ind|", "ser|verb|||||part")]
    [InlineData("he ido al río", "ir|verb|1|sg|perf|ind|", "ir|verb|||||part")]
    [InlineData("he leído un libro", "leer|verb|1|sg|perf|ind|", "leer|verb|||||part")]
    public void AnAuxiliaryAndARegularParticipleAreOneVerbInThePresentPerfect(string sentence, string auxiliary, string participle)
    {
        var result = Analyze(sentence);

        Assert.Equal(auxiliary, Reading(result, 0));
        Assert.Equal(participle, Reading(result, 1));
        Assert.Empty(result.Errors);
    }

    [Theory]
    [InlineData("he abierto la puerta", "abrir")]
    [InlineData("he dicho la verdad", "decir")]
    [InlineData("he escrito un libro", "escribir")]
    [InlineData("he hecho pan", "hacer")]
    [InlineData("he puesto el pan", "poner")]
    [InlineData("he visto el río", "ver")]
    [InlineData("he vuelto a casa", "volver")]
    [InlineData("he roto la espada", "romper")]
    [InlineData("ha muerto el rey", "morir")]
    [InlineData("he cubierto el pan", "cubrir")]
    [InlineData("he descubierto el río", "descubrir")]
    public void TheCommonIrregularParticiplesAreTheirVerbs(string sentence, string lemma)
    {
        var result = Analyze(sentence);

        Assert.Equal(lemma, result.Words![1].Reading!.Lemma);
        Assert.Equal(lemma, result.Words![0].Reading!.Lemma);
        Assert.Equal("perf", result.Words![0].Reading!.Tense);
        Assert.Empty(result.Errors);
    }

    [Fact]
    public void TheParticipleIsNeitherAnAdjectiveNorAWordOfItsOwn()
    {
        // comido is an adjective of the lexicon: before a noun it was a word_order error (comido pan -> pan comido). As the perfect's participle it is the verb.
        var result = Analyze("hoy he comido pan");

        Assert.Empty(result.Errors);
        Assert.All(result.Words!, static w => Assert.NotEqual("adj", w.Reading!.Pos));
        Assert.Equal(["hoy", "comer", "comer", "pan"], result.Words!.Select(static w => w.Reading!.Lemma));
        Assert.DoesNotContain(result.Tokens.SelectMany(static t => t.Readings), static r => r is { Lemma: "haber", Person: "1" } && r.Mood == "imp");
    }

    [Fact]
    public void AnAuxiliaryWithNoParticipleStaysHaber()
    {
        var result = Analyze("ha pan");

        Assert.NotEqual("perf", result.Words![0].Reading!.Tense);
        Assert.Equal("haber", result.Words![0].Reading!.Lemma);
    }

    [Fact]
    public void AParticipleOfAVerbTheLexiconLacksIsNoParticiple()
    {
        Assert.Contains(Described("he xyzzado pan"), static e => e.StartsWith("vocab.unknown|xyzzado", StringComparison.Ordinal));
    }

    [Fact]
    public void TheNamesAGrammarBindsAreNotParticiples()
    {
        var result = Analyze("he comido pan", "he [WORD:thing] pan");

        Assert.Empty(result.Errors);
        Assert.Equal(WordRole.Name, result.Words![1].Role);
    }

    // ---- pronouns before haber ---------------------------------------------------------------------------------------------------------------------------

    [Theory]
    [InlineData("me he levantado")]
    [InlineData("lo he comprado")]
    [InlineData("la he visto")]
    [InlineData("te he visto")]
    [InlineData("se ha levantado")]
    [InlineData("nos hemos levantado")]
    [InlineData("yo me he levantado")]
    [InlineData("yo lo he comprado hoy")]
    [InlineData("ya lo he comprado")]
    [InlineData("todavía no he comido")]
    [InlineData("no he comido pan")]
    [InlineData("nunca he comido pan")]
    [InlineData("tú has comido pan")]
    [InlineData("ella ha comido pan")]
    [InlineData("usted ha comido pan")]
    [InlineData("nosotros hemos comido pan")]
    [InlineData("ustedes han comido pan")]
    [InlineData("ellos han comido pan")]
    [InlineData("los niños han comido pan")]
    [InlineData("el niño ha comido pan")]
    public void PronounsAndAdverbsBeforeTheAuxiliaryAreClean(string sentence)
    {
        Assert.Empty(Described(sentence));
    }

    [Theory]
    [InlineData("he leido un libro")]
    [InlineData("he vino")]
    [InlineData("he pago")]
    [InlineData("he aquí el pan")]
    [InlineData("han sido buenos")]
    public void TheNeighboursOfAPerfectAreNotMisread(string sentence)
    {
        // he leido (no accent) is the participle; he vino and he pago are no finite verb in every reading, so they are left alone; he aquí is no perfect.
        Assert.Empty(Described(sentence));
    }

    [Fact]
    public void AReflexiveClitiAndTheAuxiliaryAreReportedAsOneVerbWithTheClitic()
    {
        var result = Analyze("me he levantado");

        Assert.Equal("pron", result.Words![0].Reading!.Pos);
        Assert.Equal("levantar|verb|1|sg|perf|ind|", Reading(result, 1));
        Assert.Equal("levantar", result.Words![2].Reading!.Lemma);
    }

    // ---- conj.tense with a time marker -------------------------------------------------------------------------------------------------------------------

    [Theory]
    [InlineData("hoy he comido pan")]
    [InlineData("esta mañana he comido pan")]
    [InlineData("esta semana he comido pan")]
    [InlineData("este año he comido pan")]
    [InlineData("todavía no he comido pan")]
    [InlineData("ya he comido pan")]
    [InlineData("he comido pan hoy")]
    [InlineData("hoy hemos hablado con luna")]
    [InlineData("ahora he comido pan")]
    [InlineData("hoy he comido pan y he bebido agua")]
    [InlineData("ayer comí pan y hoy he comido fruta")]
    public void APresentMarkerWithAPerfectIsCorrect(string sentence)
    {
        Assert.Empty(Described(sentence));
    }

    [Theory]
    [InlineData("hoy comí pan")]
    [InlineData("esta mañana comí pan")]
    [InlineData("esta semana compré pan")]
    [InlineData("este año fui a la tienda")]
    [InlineData("hoy hablé con luna")]
    public void APreteriteWithAPresentMarkerStaysCorrect(string sentence)
    {
        Assert.Empty(Described(sentence));
    }

    [Theory]
    [InlineData("ayer he comido pan", "conj.tense|he comido|comí")]
    [InlineData("anoche he comido pan", "conj.tense|he comido|comí")]
    [InlineData("anteayer hemos comido pan", "conj.tense|hemos comido|comimos")]
    [InlineData("la semana pasada he comido pan", "conj.tense|he comido|comí")]
    [InlineData("el año pasado has comido pan", "conj.tense|has comido|comiste")]
    [InlineData("ayer ha hablado con luna", "conj.tense|ha hablado|habló")]
    [InlineData("ayer han hablado con luna", "conj.tense|han hablado|hablaron")]
    [InlineData("ayer he abierto la puerta", "conj.tense|he abierto|abrí")]
    [InlineData("ayer he ido al río", "conj.tense|he ido|fui")]
    public void APastMarkerWithAPerfectExpectsThePreteriteOfTheSamePerson(string sentence, string expected)
    {
        Assert.Equal([expected], Described(sentence));
    }

    [Theory]
    [InlineData("mañana he comido", "conj.tense|he comido|voy a comer")]
    [InlineData("mañana hemos comido pan", "conj.tense|hemos comido|vamos a comer")]
    [InlineData("pasado mañana ha comido pan", "conj.tense|ha comido|va a comer")]
    [InlineData("la próxima semana he comido pan", "conj.tense|he comido|voy a comer")]
    [InlineData("la semana que viene han comido pan", "conj.tense|han comido|van a comer")]
    [InlineData("mañana he ido al río", "conj.tense|he ido|voy a ir")]
    public void AFutureMarkerWithAPerfectExpectsIrAAndTheInfinitive(string sentence, string expected)
    {
        Assert.Equal([expected], Described(sentence));
    }

    [Theory]
    [InlineData("ayer como pan", "conj.tense|como|comí")]
    [InlineData("mañana comí pan", "conj.tense|comí|voy a comer")]
    public void TheCasesWithNoPerfectAreAsTheyWere(string sentence, string expected)
    {
        Assert.Equal([expected], Described(sentence));
    }

    // ---- the recasts -------------------------------------------------------------------------------------------------------------------------------------

    [Theory]
    [InlineData("he comí pan", "conj.tense|comí|comido")]
    [InlineData("hoy he compré pan", "conj.tense|compré|comprado")]
    [InlineData("hemos comemos pan", "conj.tense|comemos|comido")]
    [InlineData("han hablaron con luna", "conj.tense|hablaron|hablado")]
    [InlineData("has fuiste al río", "conj.tense|fuiste|ido")]
    [InlineData("he hice pan", "conj.tense|hice|hecho")]
    public void AFiniteVerbAfterTheAuxiliaryExpectsTheParticiple(string sentence, string expected)
    {
        Assert.Equal([expected], Described(sentence));
    }

    [Theory]
    [InlineData("yo ha comido pan", "conj.person|ha|he")]
    [InlineData("yo has comido pan", "conj.person|has|he")]
    [InlineData("tú he comido pan", "conj.person|he|has")]
    [InlineData("ella he comido pan", "conj.person|he|ha")]
    [InlineData("nosotros he comido pan", "conj.person|he|hemos")]
    [InlineData("ellos ha comido pan", "conj.person|ha|han")]
    [InlineData("ustedes ha comido pan", "conj.person|ha|han")]
    [InlineData("los niños ha comido pan", "conj.person|ha|han")]
    [InlineData("el niño han comido pan", "conj.person|han|ha")]
    public void TheWrongPersonOfTheAuxiliaryExpectsTheRightOne(string sentence, string expected)
    {
        Assert.Equal([expected], Described(sentence));
    }

    [Theory]
    [InlineData("he abrido la puerta", "conj.irregular|abrido|abierto")]
    [InlineData("he hacido pan", "conj.irregular|hacido|hecho")]
    [InlineData("he escribido un libro", "conj.irregular|escribido|escrito")]
    [InlineData("he decido la verdad", "conj.tense|decido|decidido")]
    [InlineData("he ponido el pan", "conj.irregular|ponido|puesto")]
    [InlineData("he volvido a casa", "conj.irregular|volvido|vuelto")]
    [InlineData("he rompido la espada", "conj.irregular|rompido|roto")]
    [InlineData("han morido", "conj.irregular|morido|muerto")]
    [InlineData("he cubrido el pan", "conj.irregular|cubrido|cubierto")]
    [InlineData("he descubrido el río", "conj.irregular|descubrido|descubierto")]
    [InlineData("he vido el río", "conj.irregular|vido|visto")]
    public void ARegularizedIrregularParticipleExpectsTheIrregularOne(string sentence, string expected)
    {
        Assert.Equal([expected], Described(sentence));
    }

    [Fact]
    public void ARegularizedParticipleIsStillTheVerbInTheWords()
    {
        var result = Analyze("he abrido la puerta");

        Assert.Equal("abrir", result.Words![1].Reading!.Lemma);
        Assert.Equal("abrir", result.Words![0].Reading!.Lemma);
    }

    [Fact]
    public void ThePreteriteAndPresentCasesOfTheDocsAreUnchanged()
    {
        Assert.Equal(["conj.tense|canto|canté"], Described("ayer canto"));
        Assert.Equal(["conj.tense|comeré|comí"], Described("ayer comeré"));
        Assert.Equal(["conj.tense|comí|voy a comer"], Described("mañana comí"));
        Assert.Empty(Described("ayer comí pan"));
        Assert.Empty(Described("mañana como pan"));
        Assert.Empty(Described("hay pan"));
        Assert.Empty(Described("ha sido un buen día"));
    }

    // The CEFR check has no tense ceiling, only lemmas, so the present perfect (A2) is accepted wherever its verb is: he comido is haber and comer, where comido was an adjective
    // of its own lemma, above any level's list.
    [Fact]
    public void TheCefrCheckCoversThePresentPerfectByTheLemmasOfItsVerb()
    {
        var catalog = new DialogueCatalog([KeyValuePair.Create("diary", new VariantPool("diary", [new DialogueTemplate("diary.1", "Hoy he comido pan, he abierto la puerta.")]))]);
        var allowed = ImmutableSortedSet.CreateRange(StringComparer.Ordinal, ["hoy", "haber", "comer", "pan", "abrir", "el", "puerta"]);

        var report = CefrChecker.Check(catalog, BundleLexicon.Value, SpanishLanguagePack.Instance, allowed, "a2");

        Assert.Empty(report.Missing);
    }
}
