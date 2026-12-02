using Vocaterra.Game.Core.Input;
using Vocaterra.Game.Core.Menu;
using Vocaterra.Game.Core.Save;
using Vocaterra.Game.Core.Tests.TestSupport;
using Vocaterra.Game.Core.Title;
using Vocaterra.Game.Core.Worlds;

namespace Vocaterra.Game.Core.Tests.Title;

/// <summary>
/// The main menu's fixes (Q04), one check per bug of the QA pass: the first highlighted row is the same in identical runs (a pointer that has not moved takes nothing), a refused save is told in plain words with the parser's
/// text kept apart, the terrain sliders are off for a Valley world and come back, the buttons a scripted run presses, and the Load page's detail lines that keep a row's whole text.
/// </summary>
public sealed class TitleMenuFixesTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "vocaterra-title-q04-" + Path.GetRandomFileName());
    private long _now = 1_000;

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    private sealed class Metrics : ITitleMetrics, IMenuMetrics
    {
        public Func<TitlePage, int, int, int?> Slot { get; set; } = static (_, _, _) => null;

        public int? RowUnderPointer { get; set; }

        public int LoadCapacity => 3;

        public int? SlotAt(TitlePage page, int loadScroll, int worldCount, int x, int y) => Slot(page, x, y);

        public int TerrainCapacity(int rowCount) => rowCount;

        public int? TerrainRowAt(int rowCount, int terrainScroll, int x, int y) => RowUnderPointer;

        public bool OnTerrainTrack(int rowCount, int terrainScroll, int row, int x) => x >= 100 && x <= 200;

        public double TerrainFraction(int rowCount, int terrainScroll, int row, int x) => Math.Clamp((x - 100) / 100.0, 0, 1);

        public int SettingsCapacity => 8;

        public int ControlsMaxScroll => 0;

        public MenuHit? HitAt(MenuPage page, int settingsScroll, int x, int y) => null;

        public double TrackFraction(int settingsScroll, int row, int x) => 0;
    }

    private (TitleScreen Title, Metrics Metrics, WorldStore Store, List<string> Diagnostics) Make()
    {
        var metrics = new Metrics();
        var store = new WorldStore(_folder, () => _now);
        var menu = new MenuScreen(MenuRows.Tabs(new PlayerSettings(), null), metrics, static () => { });
        var title = new TitleScreen(store, metrics, menu, static () => 5UL, static n => "World " + n, TestGame.Data.TerrainOptions);
        var lines = new List<string>();
        title.Diagnostics = lines.Add;
        return (title, metrics, store, lines);
    }

    private static void Keys(TitleScreen title, params GameKey[] keys)
    {
        foreach (var key in keys)
        {
            title.HandleInput(TestInputFrame.Pressing(key));
            title.HandleInput(new TestInputFrame());
        }
    }

    private void ThreeWorlds(WorldStore store)
    {
        _now = 100;
        _ = store.Create("Oldest", 1UL, WorldKind.Streamed);
        _now = 200;
        _ = store.Create("Middle", 2UL, WorldKind.Valley);
        _now = 300;
        _ = store.Create("Newest", 3UL, WorldKind.Streamed);
    }

    // ---- QA-2026-11-28-ui-1: the first highlighted row ----

    [Fact]
    public void Given_WorldsOnDisk_When_TheMainPageOpens_Then_ItIsOnLoadGame_AndOnNewGameWhenThereAreNone()
    {
        var (empty, _, _, _) = Make();
        empty.Start(TitlePage.Main);
        Assert.Equal(TitleSlot.NewGame, empty.Selected);

        var (title, _, store, _) = Make();
        ThreeWorlds(store);
        title.Start(TitlePage.Main);

        Assert.Equal(TitleSlot.LoadGame, title.Selected);
    }

    [Fact]
    public void Given_WorldsOnDisk_When_TheLoadPageOpens_Then_TheNewestWorldIsChosen()
    {
        var (title, _, store, _) = Make();
        ThreeWorlds(store);

        title.Start(TitlePage.Load);

        Assert.Equal("Newest", title.Worlds[title.Selected].Name);
        Assert.Equal(0, title.Selected);
    }

    [Fact]
    public void Given_APointerThatHasNotMoved_When_APageOpens_Then_NothingIsHoveredOrChosen_AndTwoIdenticalRunsAgree()
    {
        var picks = new List<(int Selected, int? Hover)>();
        for (var run = 0; run < 2; run++)
        {
            var (title, metrics, store, _) = Make();
            if (run == 0)
            {
                ThreeWorlds(store);
            }

            metrics.Slot = static (page, _, _) => page == TitlePage.Main ? TitleSlot.NewGame : 2; // the pointer stands over New game, and over the third world
            title.Start(TitlePage.Main);
            for (var frame = 0; frame < 5; frame++)
            {
                title.HandleInput(new TestInputFrame { PointerX = 40, PointerY = 60 }); // the same place every frame: never moves
            }

            picks.Add((title.Selected, title.Hover));
        }

        Assert.Equal(picks[0], picks[1]);
        Assert.Equal((TitleSlot.LoadGame, (int?)null), picks[0]);
    }

    [Fact]
    public void Given_APointerThatMovesAfterThePageOpened_When_ItIsOverARow_Then_ItIsHoveredAndChosen()
    {
        var (title, metrics, store, _) = Make();
        ThreeWorlds(store);
        metrics.Slot = static (page, _, _) => page == TitlePage.Main ? TitleSlot.NewGame : null;
        title.Start(TitlePage.Main);

        title.HandleInput(new TestInputFrame { PointerX = 40, PointerY = 60 }); // noted, not a choice
        Assert.Null(title.Hover);
        title.HandleInput(new TestInputFrame { PointerX = 41, PointerY = 60 }); // moved

        Assert.Equal(TitleSlot.NewGame, title.Hover);
        Assert.Equal(TitleSlot.NewGame, title.Selected);
    }

    [Fact]
    public void Given_TheLoadPage_When_ThePointerMovesOverAnotherWorld_Then_ItIsHoveredButTheChosenWorldStaysUntilAClick()
    {
        var (title, metrics, store, _) = Make();
        ThreeWorlds(store);
        metrics.Slot = static (page, _, _) => page == TitlePage.Load ? 2 : null;
        title.Start(TitlePage.Load);

        title.HandleInput(new TestInputFrame { PointerX = 10, PointerY = 10 });
        title.HandleInput(new TestInputFrame { PointerX = 10, PointerY = 10 });
        Assert.Equal(0, title.Selected);

        title.HandleInput(new TestInputFrame { PointerX = 12, PointerY = 10 }); // moved over the third world
        Assert.Equal(2, title.Hover);
        Assert.Equal(0, title.Selected);

        title.HandleInput(new TestInputFrame { LeftDown = true, PointerX = 12, PointerY = 10 }); // clicked
        Assert.Equal(2, title.Selected);
    }

    [Fact]
    public void Given_AWorldClickedOnTheLoadPage_When_ThePointerCrossesOtherWorldsToTheLoadButton_Then_TheClickedWorldIsLoaded()
    {
        var (title, metrics, store, _) = Make();
        ThreeWorlds(store);
        metrics.Slot = static (page, x, _) => page == TitlePage.Load ? x : null; // the x of the pointer names the slot
        title.Start(TitlePage.Load);

        title.HandleInput(new TestInputFrame { PointerX = 1 });
        title.HandleInput(new TestInputFrame { LeftDown = true, PointerX = 1 }); // the second world is clicked
        title.HandleInput(new TestInputFrame { PointerX = 2 }); // the pointer crosses the third world
        title.HandleInput(new TestInputFrame { PointerX = TitleSlot.LoadAction });
        Assert.Equal(1, title.Selected);
        title.HandleInput(new TestInputFrame { LeftDown = true, PointerX = TitleSlot.LoadAction });

        Assert.Equal("Middle", title.Choice!.World!.Name);
    }

    [Fact]
    public void Given_AClickThatChangedThePage_When_ThePointerStandsStill_Then_TheNewPageHighlightsNothing()
    {
        var (title, metrics, store, _) = Make();
        ThreeWorlds(store);
        metrics.Slot = static (page, _, _) => page == TitlePage.Main ? TitleSlot.NewGame : TitleSlot.Create;
        title.Start(TitlePage.Main);
        title.HandleInput(new TestInputFrame { PointerX = 5, PointerY = 5 });
        title.HandleInput(new TestInputFrame { PointerX = 6, PointerY = 5 });
        title.HandleInput(new TestInputFrame { LeftDown = true, PointerX = 6, PointerY = 5 });
        Assert.Equal(TitlePage.New, title.Page);

        title.HandleInput(new TestInputFrame { PointerX = 6, PointerY = 5 });

        Assert.Null(title.Hover);
    }

    [Fact]
    public void Given_AScriptedFrame_When_ItIsWrappedInNoPointer_Then_ThePointerIsAwayAndNoButtonIsDown()
    {
        var wrapped = new NoPointerInput(new TestInputFrame { LeftDown = true, RightDown = true, Wheel = 120, PointerX = 40, PointerY = 40, Keys = new HashSet<GameKey> { GameKey.Down } });

        Assert.Equal(NoPointerInput.Away, wrapped.PointerX);
        Assert.Equal(NoPointerInput.Away, wrapped.PointerY);
        Assert.False(wrapped.LeftDown);
        Assert.False(wrapped.LeftClicked);
        Assert.False(wrapped.RightDown);
        Assert.Equal(0, wrapped.Wheel);
        Assert.True(wrapped.Down(GameKey.Down)); // the keys are the frame's
    }

    // ---- QA-2026-11-28-ui-3: a save that cannot be read ----

    [Fact]
    public void Given_ATextThatIsNotASave_When_ItIsParsed_Then_TheMessageIsPlainAndTheParsersWordsAreTheDetail()
    {
        var ex = Assert.Throws<SaveException>(() => SaveGame.Parse("not a save at all"));

        Assert.Equal("This save cannot be read: the file is damaged or is not a Vocaterra save.", ex.Message);
        Assert.DoesNotContain("JSON", ex.Message, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("literal", ex.Message, StringComparison.OrdinalIgnoreCase);
        Assert.False(string.IsNullOrEmpty(ex.Detail));
        Assert.Contains("literal", ex.Detail, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Given_ABrokenSave_When_TheLoadPageListsIt_Then_TheRowIsPlain_TheConsoleHasTheDetail_AndLoadSaysSoInPlainWords()
    {
        var (title, _, store, console) = Make();
        var world = store.Create("Broken", 7UL, WorldKind.Streamed);
        File.WriteAllText(world.SavePath, "not a save at all");

        title.Start(TitlePage.Load);
        Keys(title, GameKey.Enter);

        Assert.Equal(SaveGame.UnreadableMessage, title.Worlds[0].Problem);
        Assert.DoesNotContain("JSON", title.Worlds[0].Problem!, StringComparison.OrdinalIgnoreCase);
        Assert.Equal("titleCannotLoad", title.Notice!.Key);
        Assert.Equal(SaveGame.UnreadableMessage, title.Notice.Detail); // what the page shows
        Assert.DoesNotContain("LineNumber", title.Notice.Detail, StringComparison.Ordinal);
        Assert.Single(console);
        Assert.Contains("LineNumber", console[0], StringComparison.Ordinal); // the console has the parser's text
        Assert.Contains("Broken", console[0], StringComparison.Ordinal);
    }

    [Fact]
    public void Given_ABrokenSave_When_ThePageIsRefreshedAgain_Then_TheConsoleLineIsNotRepeated()
    {
        var (title, _, store, console) = Make();
        File.WriteAllText(store.Create("Broken", 7UL, WorldKind.Streamed).SavePath, "garbage");

        title.Start(TitlePage.Load);
        title.Start(TitlePage.Load);
        title.Start(TitlePage.Main);

        Assert.Single(console);
    }

    [Fact]
    public void Given_ABrokenWorldFile_When_TheWorldsAreListed_Then_TheProblemIsPlainAndTheParsersTextIsApart()
    {
        var (_, _, store, _) = Make();
        Directory.CreateDirectory(Path.Combine(_folder, "aaa"));
        File.WriteAllText(Path.Combine(_folder, "aaa", "world.json"), "{ nope");

        var entry = Assert.Single(store.List());

        Assert.Equal("world.json cannot be read: the file is damaged.", entry.Problem);
        Assert.False(string.IsNullOrEmpty(entry.ProblemDetail));
    }

    [Fact]
    public void Given_ARefusalNotice_When_TheChoiceMoves_Then_ItIsCleared()
    {
        var (title, _, store, _) = Make();
        ThreeWorlds(store);
        File.WriteAllText(store.List().First(static w => w.Name == "Newest").SavePath, "garbage");
        title.Start(TitlePage.Load);
        Keys(title, GameKey.Enter);
        Assert.NotNull(title.Notice);

        Keys(title, GameKey.Down);

        Assert.Null(title.Notice);
    }

    // ---- the sliders for a Valley world ----

    private static void ChooseValley(TitleScreen title)
    {
        while (title.Selected != TitleSlot.WorldType)
        {
            Keys(title, GameKey.Down);
        }

        Keys(title, GameKey.Right);
        Assert.Equal(WorldKind.Valley, title.WorldType);
    }

    [Fact]
    public void Given_AValleyWorld_When_TheKeyboardWalks_Then_TheSlidersAndDefaultsAreSkipped()
    {
        var (title, _, _, _) = Make();
        title.Start(TitlePage.New);
        title.Prefill(null, null, "Sam");
        Assert.Contains(TitleSlot.Terrain(0), title.NewOrder);

        ChooseValley(title);

        Assert.False(title.TerrainEnabled);
        Assert.Equal([TitleSlot.PlayerField, 0, 1, 2, 3, TitleSlot.Create, TitleSlot.NewBack], title.NewOrder);
        Keys(title, GameKey.Tab);
        Assert.Equal(TitleSlot.Create, title.Selected);
        Keys(title, GameKey.Tab, GameKey.Tab, GameKey.Tab, GameKey.Tab, GameKey.Tab);
        Assert.DoesNotContain(title.Selected, Enumerable.Range(0, title.TerrainRows.Count).Select(TitleSlot.Terrain));
    }

    [Fact]
    public void Given_AValleyWorld_When_ASliderIsClickedOrDragged_Then_NothingMoves()
    {
        var (title, metrics, _, _) = Make();
        title.Start(TitlePage.New);
        title.Prefill(null, null, "Sam");
        ChooseValley(title);
        metrics.RowUnderPointer = 0;
        var before = title.TerrainValue(0);
        title.HandleInput(new TestInputFrame { PointerX = 150, PointerY = 5 });

        title.HandleInput(new TestInputFrame { LeftDown = true, PointerX = 200, PointerY = 5 });
        title.HandleInput(new TestInputFrame { LeftDown = true, PreviousLeftDown = true, PointerX = 100, PointerY = 5 });

        Assert.Equal(before, title.TerrainValue(0));
        Assert.Equal(TitleSlot.WorldType, title.Selected);
        Assert.Null(title.Hover);
        Assert.False(title.Press(TitleAction.Defaults));
    }

    [Fact]
    public void Given_SlidersMovedThenAValleyWorld_When_CreateIsChosen_Then_TheWorldFileHasNoTerrain()
    {
        var (title, _, _, _) = Make();
        title.Start(TitlePage.New);
        title.Prefill(null, null, "Sam");
        title.StepTerrain(0, 1);
        Assert.True(title.AnyTerrainChanged);
        ChooseValley(title);

        Assert.True(title.Press(TitleAction.Create));

        var world = title.Choice!.World!;
        Assert.Equal(WorldKind.Valley, world.Meta!.World);
        Assert.Null(world.Meta.Terrain);
        Assert.Null(new WorldStore(_folder, () => _now).List().Single().Meta!.Terrain);
    }

    [Fact]
    public void Given_SlidersMovedThenValleyThenStreamedAgain_When_CreateIsChosen_Then_TheValuesTheyHadAreBack()
    {
        var (title, _, _, _) = Make();
        title.Start(TitlePage.New);
        title.Prefill(null, null, "Sam");
        title.StepTerrain(0, 1);
        var moved = title.TerrainValue(0);
        ChooseValley(title);
        Keys(title, GameKey.Right); // back to Streamed

        Assert.True(title.TerrainEnabled);
        Assert.Equal(moved, title.TerrainValue(0));
        Assert.Contains(TitleSlot.Terrain(0), title.NewOrder);
        Assert.True(title.Press(TitleAction.Create));
        Assert.Equal(moved, title.Choice!.World!.Meta!.Terrain![title.TerrainRows[0].Id]);
    }

    // ---- the buttons a scripted run presses ----

    [Fact]
    public void Given_TheMainPage_When_TheScriptPressesNewCreateBack_Then_TheWorldIsMadeAndOnlyTheRightPagesTakeEachButton()
    {
        var (title, _, _, _) = Make();
        title.Start(TitlePage.Main);

        Assert.False(title.Press(TitleAction.Create)); // not on this page
        Assert.False(title.Press(TitleAction.LoadGame)); // greyed: no worlds
        Assert.True(title.Press(TitleAction.NewGame));
        Assert.Equal(TitlePage.New, title.Page);
        Assert.True(title.Press(TitleAction.Back));
        Assert.Equal(TitlePage.Main, title.Page);
        Assert.True(title.Press(TitleAction.NewGame));
        Assert.True(title.Press(TitleAction.Create)); // refused: Your name is empty (Z02), and the page stays
        Assert.Null(title.Choice);
        title.Prefill(null, null, "Sam");
        Assert.True(title.Press(TitleAction.Create));

        Assert.Equal(TitleChoiceKind.NewWorld, title.Choice!.Kind);
        Assert.False(title.Press(TitleAction.Back)); // the screen has chosen
    }

    [Fact]
    public void Given_ThreeWorlds_When_TheScriptSelectsAndLoadsOrDeletes_Then_TheChosenWorldIsTheOneActedOn()
    {
        var (title, _, store, _) = Make();
        ThreeWorlds(store);
        title.Start(TitlePage.Main);

        Assert.True(title.Press(TitleAction.LoadGame));
        Assert.False(title.SelectWorld(3));
        Assert.True(title.SelectWorld(2));
        Assert.True(title.Press(TitleAction.Delete));
        Assert.Equal(TitlePage.ConfirmDelete, title.Page);
        Assert.Equal("Oldest", title.PendingDelete!.Name);
        Assert.True(title.Press(TitleAction.Confirm));

        Assert.Equal(["Newest", "Middle"], store.List().Select(static w => w.Name));
        Assert.Equal(TitlePage.Load, title.Page);
        Assert.True(title.SelectWorld(1));
        Assert.True(title.Press(TitleAction.Load));
        Assert.Equal("Middle", title.Choice!.World!.Name);
    }

    [Fact]
    public void Given_TheNewPage_When_TheScriptSelectsASliderAndStepsTheType_Then_TheSliderHasTheFocusAndValleyTakesItAway()
    {
        var (title, _, _, _) = Make();
        title.Start(TitlePage.New);
        title.Prefill(null, null, "Sam");

        Assert.True(title.SelectWorld(2));
        Assert.Equal(TitleSlot.Terrain(2), title.Selected);
        Assert.False(title.SelectWorld(title.TerrainRows.Count)); // no such slider
        Assert.True(title.Press(TitleAction.WorldType));
        Assert.Equal(WorldKind.Valley, title.WorldType);
        Assert.False(title.SelectWorld(2)); // a Valley world's sliders take no focus
    }

    [Theory]
    [InlineData("new", true)]
    [InlineData("load-game", true)]
    [InlineData("create", true)]
    [InlineData("defaults", true)]
    [InlineData("type", true)]
    [InlineData("load", true)]
    [InlineData("delete", true)]
    [InlineData("confirm", true)]
    [InlineData("keep", true)]
    [InlineData("back", true)]
    [InlineData("Back", true)]
    [InlineData("quit", false)]
    [InlineData("", false)]
    public void TheScriptsButtonNamesAreTheDocumentedOnes(string name, bool valid) => Assert.Equal(valid, TitleActions.TryParse(name, out _));

    // ---- the Load page's detail lines ----

    private static float Seven(string text) => text.Length * 7f;

    [Fact]
    public void Given_PartsThatFitTheirRow_When_TheDetailIsAsked_Then_ThereAreNoLines()
    {
        var lines = LoadDetail.Lines(["seed 5  Streamed", "default terrain"], rowWidth: 400, boxWidth: 400, maxLines: 4, Seven);

        Assert.Empty(lines);
    }

    [Fact]
    public void Given_ALongTerrainSummary_When_TheDetailIsAsked_Then_AllOfItIsInTheLinesWrappedToTheBox()
    {
        const string summary = "Mountain height 150%, Hill roughness 0%, Mostly ocean, Continent size 150%, Rivers 25%";

        var lines = LoadDetail.Lines(["seed 5  Streamed", summary], rowWidth: 400, boxWidth: 400, maxLines: 4, Seven);

        Assert.True(lines.Count >= 2);
        Assert.All(lines, line => Assert.True(Seven(line) <= 400));
        Assert.Equal(summary, string.Join(' ', lines)); // nothing lost
        Assert.DoesNotContain("...", string.Join(' ', lines), StringComparison.Ordinal);
    }

    [Fact]
    public void Given_MoreTextThanTheBoxHasLines_When_TheDetailIsAsked_Then_TheLastLineSaysSo()
    {
        var lines = LoadDetail.Lines([string.Join(' ', Enumerable.Repeat("wordword", 80))], rowWidth: 100, boxWidth: 100, maxLines: 3, Seven);

        Assert.Equal(3, lines.Count);
        Assert.EndsWith(" ...", lines[^1], StringComparison.Ordinal);
    }
}
