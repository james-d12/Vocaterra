using Vocaterra.Game.Core.Content;
using Vocaterra.Game.Core.Tests.TestSupport;
using Vocaterra.Game.Core.World.Layout;

namespace Vocaterra.Game.Core.Tests.Content;

/// <summary>
/// The game's content in one load (content-plan C02): every game file read from the bundle's verified bytes, and the checks between the files, which report
/// every problem at once.
/// </summary>
public sealed class GameDataTests
{
    [Fact]
    public void TheBundlesContentLoadsAndHoldsTogether()
    {
        var data = GameData.Load(TestGame.Bundle, TestGame.Locale);

        Assert.Empty(GameDataValidator.Validate(data));
        Assert.Equal(76, data.Nouns.Nouns.Count); // G01 flor, helecho, junco (the undergrowth plants; hierba gained the tall-grass item); K05 six oak nouns (tronco, escalera, losa, valla, portón, trampilla); I08b casco, coraza, greba, bota, anillo, pulsera, cinturón, collar, amuleto, escudo, farol, saco and mochila; I08a tela, cuero, hierro, sombrero, gorro, camisa, chaqueta, abrigo, pantalón and zapato (the materials and the clothes); I04b bolsa, ropa, apariencia (no item); I04 seven for the equipment panel (cabeza, cuerpo, pierna, pie, espalda, armadura, calor; no item); Y12 campamento (the camp, no item); Y11 terreno (the plot, no item) and equipo (the camp kit); W10 six for the bread; V03 added moneda, manzana and hacha, N07 fuego, Y10 estaca
        Assert.Equal(178, data.Phrases.Rows.Count); // Z15: the old lesson 13's six heard rows went; Z14 part B: lesson 13 added six rows (tienes-quince-panes, es-caro, es-barato and three heard lines); Z14: ayer-y-manana deleted (12 rows out) and y2-more added compre-agua; Z13: lesson 11 added three rows (fue-a-la-panaderia, que-compro-domingo, domingo-compro-madera) and removed eight; // Z11: lesson 8 added five rows and removed five (still 195), lesson 9 removed eleven and added four (me-gusta-la-manzana, me-gusta-mucho, la-manzana-es-grande, quiero-una-manzana-roja-por-favor); before: 195. // Z10 lesson 7 removed eleven rows and added three (domingo-quiere-madera, quiero-el-hacha-por-favor, necesito-dos-bloques); before: 203. // Z09 lesson 6 removed eleven rows (uno-a-cinco, seis-a-diez, tengo-diez-panes, cuesta-dos-monedas, necesito-madera-para-el-horno, toma-cuatro-monedas, tengo-cuatro-monedas, ayer-compre-fruta, que-compraste, compre-dos-panes, compraste-dos-panes) and added four (tengo-cinco-panes, quiero-pan-por-favor, no-tengo-cuatro-monedas, si-puedo-buscar-madera); Z08 lesson 5's three said rows (necesito-monedas-pero-no-tengo, si-quiero-comprar-pan, voy-a-la-panaderia-del-pueblo); Z07 lesson 4's two (mucho-gusto-said, quiero-comprar-pan-pero-no-tengo-monedas); Z04 Luna's two classes' fourteen (thirteen said, one heard); Z03 the first lesson's seven (three said, four heard); Y11 the mayor's two (quiero-un-terreno, cuanto-cuesta-el-terreno); // D-game-27 the hand-over's five; V10 added El pueblo's fifteen, V11 Números y pan's sixteen, V12 Gente del pueblo's sixteen, V13 ¿Cómo es?'s sixteen, V14 Ayer en el pueblo's sixteen, V17 Mañana en el pueblo's ten, V15 El mercado's twenty, PR #48 the small talk's two
        Assert.Equal(91, data.Checks.Count); // Z14 part B: El mercado's eight items became five; Z14: ayer-y-manana is deleted with its four items; Z13: lesson 11 lost two heard items and tengo-que-ir and gained two said; Z11: Personas (three for three) and ¿Cómo es? (five for eight); Z10: Gente del pueblo's eight items became five; Z09: the bakery class's check items (one fewer than before); Z08: El pueblo's eight items became seven (three heard, four said); Z07: the stall class's three said items
        Assert.Equal(14, data.Lessons.Lessons.Count); // Z14: ayer-y-manana is deleted; Z07 added the stall class (en-la-tienda); Z04 added Luna's second class; W10 added the bakery class; L01 split Luna's first class from the introduction
        Assert.Equal("prototype-valley", data.Scene.Name);
    }

    [Fact]
    public void TheSceneIsTheBundlesVerifiedFileNotASecondReadFromDisk()
    {
        // The layout is parsed from the bytes the core hashed against the manifest: the same layout as the file on disk, read once.
        var fromDisk = SceneLayout.Load(Repo.Path("content", "game-v1", "game", "scene.json"));

        Assert.Equal(GameData.HostText(TestGame.Bundle, GameData.ScenePath), File.ReadAllText(Repo.Path("content", "game-v1", "game", "scene.json")));
        Assert.Equal(fromDisk.Sites.Select(static s => s.Name), TestGame.Data.Scene.Sites.Select(static s => s.Name));
        Assert.Equal(fromDisk.Npcs, TestGame.Data.Scene.Npcs);
    }

    [Fact]
    public void AFileTheBundleDoesNotHaveIsALoadErrorNamingIt()
    {
        var error = Assert.Throws<InvalidDataException>(() => GameData.HostText(TestGame.Bundle, "game/no-such-file.json"));

        Assert.Contains("game/no-such-file.json", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void EveryProblemIsReportedAtOnceWithItsFile()
    {
        // A missing phrase explanation in the locale and a scene that places another NPC, which the lessons at the villager feel too: every problem is
        // listed, in the files' order.
        var files = Directory.GetFiles(Repo.Path("content", "locale", "en"), "*.json").Order(StringComparer.Ordinal)
            .Select(static f => (Path.GetFileName(f), File.ReadAllText(f).Replace("\"phrase.hola.explain\":", "\"phrase.hola-x.explain\":", StringComparison.Ordinal)));
        var scene = File.ReadAllText(Repo.Path("content", "game-v1", "game", "scene.json"))
            .Replace("\"name\": \"villager\"", "\"name\": \"miller\"", StringComparison.Ordinal);
        var data = TestGame.Data.WithLocale(LocaleText.Parse("en", "h", files)).WithScene(SceneLayout.Parse(scene));

        var problems = GameDataValidator.Validate(data);

        Assert.Collection(
            problems,
            static p => Assert.Equal("locale en: the string 'phrase.hola.explain' is missing.", p),
            static p => Assert.Equal("locale en: the string 'phrase.hola-x.explain' is asked for by no content or code (an orphan).", p),
            static p => Assert.StartsWith("game/scene.json: the scene places the NPC 'miller'", p, StringComparison.Ordinal),
            static p => Assert.Equal("game/scene.json: the scene does not place the NPC 'villager'.", p),
            static p => Assert.Equal("game/lessons.json: the lesson 'gente-del-pueblo' is said at 'villager', whom the scene does not place.", p), // its first and last parts (V12)
            static p => Assert.Equal("game/lessons.json: the lesson 'personas' is said at 'villager', whom the scene does not place.", p), // the book's order since Z07
            static p => Assert.Equal("game/lessons.json: the lesson 'ayer' is said at 'villager', whom the scene does not place.", p), // lesson 10 (Z12)
            static p => Assert.Equal("game/lessons.json: the lesson 'ayer-en-el-pueblo' is said at 'villager', whom the scene does not place.", p)); // the day of the village (V14); Z14: ayer-y-manana is deleted
        var error = Assert.Throws<InvalidDataException>(() => GameData.Checked(data));
        Assert.Contains("(8 problems)", error.Message, StringComparison.Ordinal);
        Assert.Contains("hola-x", error.Message, StringComparison.Ordinal);
    }
}
