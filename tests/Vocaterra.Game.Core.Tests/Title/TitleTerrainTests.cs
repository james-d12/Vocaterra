using Vocaterra.Game.Core.Input;
using Vocaterra.Game.Core.Language.Words;
using Vocaterra.Game.Core.Menu;
using Vocaterra.Game.Core.Save;
using Vocaterra.Game.Core.Session;
using Vocaterra.Game.Core.Tests.TestSupport;
using Vocaterra.Game.Core.Title;
using Vocaterra.Game.Core.World;
using Vocaterra.Game.Core.World.Options;
using Vocaterra.Game.Core.Worlds;

namespace Vocaterra.Game.Core.Tests.Title;

/// <summary>
/// The terrain sliders of the New game page (Q03): one slider per row of <c>game/world-options.json</c> (another row set gives other sliders), stepping and clamping, the mouse's click and drag, the Defaults button, the
/// mark of a changed slider, the Load list's summary line, and the way from the page to the world's <c>world.json</c>, the save and back to the Load list.
/// </summary>
public sealed class TitleTerrainTests : IDisposable
{
    private const string TwoRows = """
        {
          "schemaVersion": 1,
          "options": [
            { "id": "alpha", "label": "Alpha", "unit": "x", "min": 0, "max": 4, "step": 2, "default": 2, "effects": [{ "target": "height.peaks", "mode": "scale" }] },
            { "id": "beta", "label": "Beta", "min": 0, "max": 2, "step": 1, "default": 0, "labels": ["Off", "Some", "Lots"], "effects": [{ "target": "climate.continents.seaPerBlock", "mode": "set" }] }
          ]
        }
        """;

    private readonly string _folder = Path.Combine(Path.GetTempPath(), "vocaterra-title-terrain-" + Path.GetRandomFileName());

    private static TerrainOptionData Table => TestGame.Data.TerrainOptions;

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    private sealed class Metrics : ITitleMetrics, IMenuMetrics
    {
        public int Capacity { get; set; } = 99;

        public int? RowUnderPointer { get; set; }

        public int LoadCapacity => 3;

        public int? SlotAt(TitlePage page, int loadScroll, int worldCount, int x, int y) => null;

        public int TerrainCapacity(int rowCount) => Math.Min(rowCount, Capacity);

        public int? TerrainRowAt(int rowCount, int terrainScroll, int x, int y) => RowUnderPointer;

        public bool OnTerrainTrack(int rowCount, int terrainScroll, int row, int x) => x >= 100 && x <= 200;

        public double TerrainFraction(int rowCount, int terrainScroll, int row, int x) => Math.Clamp((x - 100) / 100.0, 0, 1);

        public int SettingsCapacity => 8;

        public int ControlsMaxScroll => 0;

        public MenuHit? HitAt(MenuPage page, int settingsScroll, int x, int y) => null;

        public double TrackFraction(int settingsScroll, int row, int x) => 0;
    }

    private (TitleScreen Title, Metrics Metrics, WorldStore Store) Make(TerrainOptionData? table = null)
    {
        var metrics = new Metrics();
        var store = new WorldStore(_folder, static () => 1_000);
        var menu = new MenuScreen(MenuRows.Tabs(new PlayerSettings(), null), metrics, static () => { });
        var title = new TitleScreen(store, metrics, menu, static () => 5UL, static n => "World " + n, table ?? Table);
        title.Start(TitlePage.New);
        title.Prefill(null, null, "Sam");
        return (title, metrics, store);
    }

    private static void Keys(TitleScreen title, params GameKey[] keys)
    {
        foreach (var key in keys)
        {
            title.HandleInput(TestInputFrame.Pressing(key));
            title.HandleInput(new TestInputFrame());
        }
    }

    private static void FocusSlider(TitleScreen title, int row)
    {
        for (var i = 0; i < 40 && title.Selected != TitleSlot.Terrain(row); i++)
        {
            Keys(title, GameKey.Tab);
        }

        Assert.Equal(TitleSlot.Terrain(row), title.Selected);
    }

    [Fact]
    public void Given_TheBundlesRows_When_TheNewPageOpens_Then_ThereIsOneSliderPerRowInTheFilesOrderAtItsDefault()
    {
        var (title, _, _) = Make();

        Assert.Equal(Table.Options.Select(static o => o.Id), title.TerrainRows.Select(static o => o.Id));
        Assert.True(title.TerrainRows.Count >= 5);
        for (var i = 0; i < title.TerrainRows.Count; i++)
        {
            Assert.Equal(title.TerrainRows[i].Default, title.TerrainValue(i));
            Assert.False(title.IsTerrainChanged(i));
        }

        Assert.False(title.AnyTerrainChanged);
        Assert.True(title.TerrainOptions.IsDefault);
        Assert.Equal([TitleSlot.PlayerField, 0, 1, 2, 3, .. Enumerable.Range(0, title.TerrainRows.Count).Select(TitleSlot.Terrain), TitleSlot.Defaults, TitleSlot.Create, TitleSlot.NewBack], title.NewOrder);
    }

    [Fact]
    public void Given_ABundleWithOtherRows_When_TheNewPageOpens_Then_TheSlidersAreThoseRows()
    {
        var (title, _, _) = Make(TerrainOptionData.Parse(TwoRows));

        Assert.Equal(["alpha", "beta"], title.TerrainRows.Select(static o => o.Id));
        Assert.Equal([TitleSlot.PlayerField, 0, 1, 2, 3, TitleSlot.Terrain(0), TitleSlot.Terrain(1), TitleSlot.Defaults, TitleSlot.Create, TitleSlot.NewBack], title.NewOrder);
        Assert.Equal(2, title.TerrainValue(0));
        Assert.Equal(0, title.TerrainValue(1));
    }

    [Fact]
    public void Given_NoRows_When_TheNewPageOpens_Then_ThereAreNoSlidersAndNoDefaultsButton()
    {
        var (title, _, _) = Make(new TerrainOptionData([]));

        Assert.Equal([TitleSlot.PlayerField, 0, 1, 2, 3, TitleSlot.Create, TitleSlot.NewBack], title.NewOrder);
    }

    [Fact]
    public void Given_ASliderFocused_When_LeftAndRightArePressed_Then_ItStepsByItsStepAndStopsAtItsEnds()
    {
        var (title, _, _) = Make();
        var row = Enumerable.Range(0, title.TerrainRows.Count).First(i => title.TerrainRows[i].Id == "mountains");
        var option = title.TerrainRows[row];
        FocusSlider(title, row);

        Keys(title, GameKey.Right);
        Assert.Equal(option.Default + option.Step, title.TerrainValue(row));
        Assert.True(title.IsTerrainChanged(row));
        for (var i = 0; i < 20; i++)
        {
            Keys(title, GameKey.Right);
        }

        Assert.Equal(option.Max, title.TerrainValue(row));
        for (var i = 0; i < 40; i++)
        {
            Keys(title, GameKey.Left);
        }

        Assert.Equal(option.Min, title.TerrainValue(row));
        Assert.True(option.OnGrid(title.TerrainValue(row)));
    }

    [Fact]
    public void Given_ALabelledRow_When_ItIsStepped_Then_TheStopsLabelIsWhatTheSliderShows()
    {
        var (title, _, _) = Make();
        var row = Enumerable.Range(0, title.TerrainRows.Count).First(i => title.TerrainRows[i].Id == "ocean");
        FocusSlider(title, row);

        Keys(title, GameKey.Right);

        Assert.Equal("Wide seas", title.TerrainRows[row].Show(title.TerrainValue(row)));
    }

    [Fact]
    public void Given_TheKeyboard_When_TabAndShiftTabWalk_Then_TheSlidersAreBetweenTheWorldTypeAndTheButtons()
    {
        var (title, _, _) = Make();
        var seen = new List<int> { title.Selected };
        for (var i = 0; i < title.NewOrder.Count; i++)
        {
            Keys(title, GameKey.Tab);
            seen.Add(title.Selected);
        }

        Assert.Equal([.. title.NewOrder, TitleSlot.PlayerField], seen);
        title.HandleInput(new TestInputFrame { Keys = new HashSet<GameKey> { GameKey.Tab, GameKey.LeftShift } });
        Assert.Equal(TitleSlot.NewBack, title.Selected);
    }

    [Fact]
    public void Given_AClickOnATrack_When_ItIsDragged_Then_TheSliderFollowsThePointerUntilTheButtonComesUp()
    {
        var (title, metrics, _) = Make();
        metrics.RowUnderPointer = 0;
        var option = title.TerrainRows[0];

        title.HandleInput(new TestInputFrame { LeftDown = true, PointerX = 200, PointerY = 5 });
        Assert.Equal(option.Max, title.TerrainValue(0));
        Assert.Equal(TitleSlot.Terrain(0), title.Selected);

        title.HandleInput(new TestInputFrame { LeftDown = true, PreviousLeftDown = true, PointerX = 100, PointerY = 500 }); // dragged away from the row
        Assert.Equal(option.Min, title.TerrainValue(0));
        title.HandleInput(new TestInputFrame { LeftDown = false, PreviousLeftDown = true, PointerX = 150, PointerY = 5 });
        title.HandleInput(new TestInputFrame { LeftDown = true, PreviousLeftDown = true, PointerX = 200, PointerY = 5 });
        Assert.Equal(option.Min, title.TerrainValue(0)); // the button came up: no drag is going on
    }

    [Fact]
    public void Given_AClickOffTheTrack_When_ItLandsOnARow_Then_TheRowIsFocusedAndItsValueIsKept()
    {
        var (title, metrics, _) = Make();
        metrics.RowUnderPointer = 1;

        title.HandleInput(new TestInputFrame { LeftDown = true, PointerX = 20, PointerY = 5 });

        Assert.Equal(TitleSlot.Terrain(1), title.Selected);
        Assert.Equal(title.TerrainRows[1].Default, title.TerrainValue(1));
    }

    [Fact]
    public void Given_SlidersMoved_When_DefaultsIsChosen_Then_EverySliderIsBackAndNothingIsMarked()
    {
        var (title, _, _) = Make();
        for (var row = 0; row < title.TerrainRows.Count; row++)
        {
            FocusSlider(title, row);
            Keys(title, GameKey.Right);
        }

        Assert.True(title.AnyTerrainChanged);
        Assert.True(Enumerable.Range(0, title.TerrainRows.Count).All(title.IsTerrainChanged));

        while (title.Selected != TitleSlot.Defaults)
        {
            Keys(title, GameKey.Tab);
        }

        Keys(title, GameKey.Enter);

        Assert.False(title.AnyTerrainChanged);
        Assert.True(title.TerrainOptions.IsDefault);
        Assert.Equal(TitleSlot.Defaults, title.Selected);
    }

    [Fact]
    public void Given_ASliderMovedBackToItsDefault_When_TheMarkIsAsked_Then_ItIsNotChanged()
    {
        var (title, _, _) = Make();
        FocusSlider(title, 0);

        Keys(title, GameKey.Right);
        Assert.True(title.IsTerrainChanged(0));
        Keys(title, GameKey.Left);

        Assert.False(title.IsTerrainChanged(0));
        Assert.False(title.AnyTerrainChanged);
    }

    [Fact]
    public void Given_ATallListOnAShortPage_When_FocusWalksDown_Then_TheGroupScrollsToKeepTheSliderInView()
    {
        var (title, metrics, _) = Make();
        metrics.Capacity = 2;

        FocusSlider(title, 4);

        Assert.Equal(3, title.TerrainScroll);
        FocusSlider(title, 0);
        Assert.Equal(0, title.TerrainScroll);
        title.HandleInput(new TestInputFrame { Wheel = -120 });
        Assert.Equal(1, title.TerrainScroll);
        title.HandleInput(new TestInputFrame { Wheel = -120 });
        title.HandleInput(new TestInputFrame { Wheel = -120 });
        title.HandleInput(new TestInputFrame { Wheel = -120 });
        title.HandleInput(new TestInputFrame { Wheel = -120 });
        Assert.Equal(title.TerrainRows.Count - 2, title.TerrainScroll);
    }

    [Fact]
    public void Given_Options_When_TheSummaryIsMade_Then_ItNamesTheChangedOnesInTheFilesOrderAndWordsAndNothingForTheDefaults()
    {
        Assert.Null(TerrainSummary.Of(Table, null));
        Assert.Null(TerrainSummary.Of(Table, new Dictionary<string, int>()));
        Assert.Null(TerrainSummary.Of(Table, new Dictionary<string, int> { ["mountains"] = 100 })); // the default
        Assert.Null(TerrainSummary.Of(Table, new Dictionary<string, int> { ["gone"] = 3, ["mountains"] = 110 })); // an option this bundle lacks, a value off the grid
        Assert.Equal("Mountain height 150%", TerrainSummary.Of(Table, new Dictionary<string, int> { ["mountains"] = 150 }));
        Assert.Equal("Mountain height 150%, Wide seas", TerrainSummary.Of(Table, new Dictionary<string, int> { ["ocean"] = 2, ["mountains"] = 150 }));
        Assert.Equal("Hill roughness 0%, Mostly ocean, Rivers 25%", TerrainSummary.Of(Table, new Dictionary<string, int> { ["rivers"] = 25, ["ocean"] = 3, ["hills"] = 0 }));
    }

    [Fact]
    public void Given_SlidersMoved_When_CreateIsChosen_Then_WorldJsonHoldsThemAndTheLoadListNamesThem()
    {
        var (title, _, store) = Make();
        SetByKeys(title, "mountains", 150);
        SetByKeys(title, "ocean", 3);

        while (title.Selected != TitleSlot.Create)
        {
            Keys(title, GameKey.Tab);
        }

        Keys(title, GameKey.Enter);

        var made = title.Choice!.World!;
        Assert.Equal(new Dictionary<string, int> { ["mountains"] = 150, ["ocean"] = 3 }, made.Meta!.Terrain);
        var text = File.ReadAllText(made.MetaPath);
        Assert.Contains("\"terrain\":{\"mountains\":150,\"ocean\":3}", text, StringComparison.Ordinal);

        var listed = Assert.Single(store.List());
        Assert.Equal(made.Meta.Terrain, listed.Meta!.Terrain);
        Assert.Equal(Table.Create(listed.Meta.Terrain!), Table.Create(made.Meta.Terrain!)); // the options the world starts with are the ones the page had
        Assert.Equal("Mountain height 150%, Mostly ocean", title.SummaryOf(listed));
    }

    [Fact]
    public void Given_NewGameDefaultsFromTheCommandLine_When_TheNewPageOpensAndCreateIsChosen_Then_TheFieldsHoldThemAndTheWorldIsTheOneTheyName()
    {
        var (title, _, _) = Make();
        title.SetNewGameDefaults("42", WorldKind.Streamed, Table.Create([new("mountains", 150)]));
        title.Start(TitlePage.Main);
        title.Start(TitlePage.New);
        title.Prefill(null, null, "Sam");

        Assert.Equal("42", title.Seed.Text);
        Assert.Equal(WorldKind.Streamed, title.WorldType);
        var row = Enumerable.Range(0, title.TerrainRows.Count).First(i => title.TerrainRows[i].Id == "mountains");
        Assert.Equal(150, title.TerrainValue(row));

        while (title.Selected != TitleSlot.Create)
        {
            Keys(title, GameKey.Tab);
        }

        Keys(title, GameKey.Enter);

        var made = title.Choice!.World!;
        Assert.Equal(42UL, made.Meta!.Seed);
        Assert.Equal(WorldKind.Streamed, made.Meta.World);
        Assert.Equal(new Dictionary<string, int> { ["mountains"] = 150 }, made.Meta.Terrain);
    }

    [Fact]
    public void Given_NewGameDefaults_When_TheNewPageOpensASecondTime_Then_ItIsBlankAgain()
    {
        var (title, _, _) = Make();
        title.SetNewGameDefaults("42", WorldKind.Valley, null);
        title.Start(TitlePage.New);
        title.Prefill(null, null, "Sam");
        Assert.Equal(WorldKind.Valley, title.WorldType);

        title.Start(TitlePage.Main);
        title.Start(TitlePage.New);
        title.Prefill(null, null, "Sam");

        Assert.Equal(string.Empty, title.Seed.Text);
    }

    [Fact]
    public void Given_TheDefaults_When_CreateIsChosen_Then_WorldJsonLeavesTerrainOutAndTheLoadListSaysDefaultTerrain()
    {
        var (title, _, store) = Make();
        SetByKeys(title, "mountains", 150);
        SetByKeys(title, "mountains", 100); // moved and moved back

        while (title.Selected != TitleSlot.Create)
        {
            Keys(title, GameKey.Tab);
        }

        Keys(title, GameKey.Enter);

        var made = title.Choice!.World!;
        Assert.Null(made.Meta!.Terrain);
        Assert.DoesNotContain("terrain", File.ReadAllText(made.MetaPath), StringComparison.Ordinal);
        Assert.Null(title.SummaryOf(Assert.Single(store.List())));
    }

    [Fact]
    public void Given_ANewPageOpenedAgain_When_ItIsShown_Then_TheSlidersAreAtTheirDefaults()
    {
        var (title, _, _) = Make();
        SetByKeys(title, "hills", 50);

        title.Start(TitlePage.Main);
        title.Start(TitlePage.New);
        title.Prefill(null, null, "Sam");

        Assert.False(title.AnyTerrainChanged);
    }

    [Fact]
    public void Given_ScriptedOptions_When_TheSlidersAreSet_Then_TheyMoveAndTheRestAreAtTheirDefaults()
    {
        var (title, _, _) = Make();
        SetByKeys(title, "hills", 50);

        title.SetTerrain(Table.Create([new("mountains", 150), new("ocean", 3)]));

        Assert.Equal("mountains=150;ocean=3", title.TerrainOptions.Canonical);
    }

    [Fact]
    [Trait(TestSpeed.Trait, TestSpeed.Slow)]
    public void Given_AWorldMadeOnThePage_When_ItIsStartedSavedAndListedAgain_Then_TheSaveAndTheLoadListCarryTheSameOptions()
    {
        var (title, _, store) = Make();
        SetByKeys(title, "mountains", 150);
        SetByKeys(title, "ocean", 3);
        while (title.Selected != TitleSlot.Create)
        {
            Keys(title, GameKey.Tab);
        }

        Keys(title, GameKey.Enter);
        var entry = title.Choice!.World!;

        // The program starts the world with the options world.json holds (TerrainChoices.Format -> --terrain), writes the save, and a later Load reads the options back from it.
        var options = Table.Create(entry.Meta!.Terrain!);
        var scene = WorldFactory.Create(TestGame.Data, entry.Meta.Seed, WorldMode.Streamed, null, null, options);
        var session = new VoxelSession(TestGame.Data, entry.Meta.Seed, GuideSession.DefaultStartedAt, scene, CreditRules.FullTyped);
        SaveFile.Write(entry.SavePath, SaveGame.Save(session));

        var listed = Assert.Single(store.List(probeSaves: true));
        Assert.True(listed.HasSave);
        Assert.True(listed.Loadable, listed.Problem);
        var document = SaveGame.Parse(SaveFile.Read(listed.SavePath));
        Assert.Equal(options, SaveGame.TerrainOptionsOf(document, TestGame.Data));
        Assert.Equal(Table.Create(listed.Meta!.Terrain!), SaveGame.TerrainOptionsOf(document, TestGame.Data)); // world.json and the save agree
        Assert.Equal("Mountain height 150%, Mostly ocean", title.SummaryOf(listed));
    }

    // Puts a slider at a value with the keyboard (focus it, then Left or Right the steps it takes).
    private static void SetByKeys(TitleScreen title, string id, int value)
    {
        var row = Enumerable.Range(0, title.TerrainRows.Count).First(i => title.TerrainRows[i].Id == id);
        FocusSlider(title, row);
        var option = title.TerrainRows[row];
        var steps = (value - title.TerrainValue(row)) / option.Step;
        for (var i = 0; i < Math.Abs(steps); i++)
        {
            Keys(title, steps > 0 ? GameKey.Right : GameKey.Left);
        }

        Assert.Equal(value, title.TerrainValue(row));
    }
}
