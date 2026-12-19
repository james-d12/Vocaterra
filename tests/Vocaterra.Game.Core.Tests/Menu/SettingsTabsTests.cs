using Vocaterra.Game.Core.Input;
using Vocaterra.Game.Core.Menu;
using Vocaterra.Game.Core.Tests.TestSupport;

namespace Vocaterra.Game.Core.Tests.Menu;

/// <summary>The settings page's tabs (Q06): which rows each holds, and how the keys and the pointer move between them.</summary>
public sealed class SettingsTabsTests
{
    // A page where tab i is the box x 10*i .. 10*i+9 on y 0..9 and row k of the shown tab is y 100+10*k.
    private sealed class Metrics : IMenuMetrics
    {
        public int SettingsCapacity { get; set; } = 6;

        public int ControlsMaxScroll => 0;

        public MenuHit? HitAt(MenuPage page, int settingsScroll, int x, int y)
        {
            if (page != MenuPage.Settings)
            {
                return null;
            }

            if (y is >= 0 and < 10)
            {
                return MenuHit.Tab(x / 10);
            }

            return y >= 100 ? new MenuHit(settingsScroll + ((y - 100) / 10)) : null;
        }

        public double TrackFraction(int settingsScroll, int row, int x) => x / 100.0;
    }

    private static TestingHooks Hooks() => new()
    {
        NeedsRunning = static () => true,
        SetNeedsRunning = static _ => { },
        RefillNeeds = static () => { },
        SoundsOff = static () => false,
        SetSoundsOff = static _ => { },
        VoicesMuted = static () => false,
        SetVoicesMuted = static _ => { },
        ShoulderView = static () => false,
        SetShoulderView = static _ => { },
        SaveNow = static () => { },
    };

    private static MenuScreen Open(PlayerSettings? settings = null, bool testing = true, SettingsTabMemory? memory = null, int capacity = 6)
    {
        var menu = new MenuScreen(MenuRows.Tabs(settings ?? new PlayerSettings(), testing ? Hooks() : null), new Metrics { SettingsCapacity = capacity }, static () => { }, memory: memory);
        menu.OpenSettings();
        return menu;
    }

    private static TestInputFrame Press(params GameKey[] keys) => TestInputFrame.Pressing(keys);

    private static TestInputFrame Click(int x, int y) => new() { LeftDown = true, PointerX = x, PointerY = y };

    private static string[] Ids(MenuScreen menu, SettingsTab tab) => [.. menu.Tabs.Single(t => t.Tab == tab).Rows.Select(static row => row.Id)];

    [Fact]
    public void Given_TheSettings_When_TheTabsAreBuilt_Then_EachSettingIsOnExactlyOneTabInTheAgreedOrder()
    {
        var tabs = MenuRows.Tabs(new PlayerSettings(), Hooks());
        Assert.Equal([SettingsTab.Sound, SettingsTab.Graphics, SettingsTab.Distance, SettingsTab.Interface, SettingsTab.Language, SettingsTab.Gameplay, SettingsTab.Testing], tabs.Select(static tab => tab.Tab));
        Assert.Equal(["sound", "graphics", "distance", "interface", "language", "gameplay", "testing"], tabs.Select(static tab => tab.Id));

        var shown = tabs.SelectMany(static tab => tab.Rows).Where(static row => Enum.TryParse<SettingId>(row.Id, out _)).Select(static row => Enum.Parse<SettingId>(row.Id)).ToList();
        Assert.Equal(Enum.GetValues<SettingId>().Order(), shown.Order()); // every setting once, and no setting added or dropped: a new SettingId that no tab shows fails here
        Assert.Equal(shown.Count, shown.Distinct().Count());

        string[] Settings(SettingsTab tab) => [.. tabs.Single(t => t.Tab == tab).Rows.Where(static row => Enum.TryParse<SettingId>(row.Id, out _)).Select(static row => row.Id)];
        Assert.Equal([nameof(SettingId.AmbientVolume), nameof(SettingId.WeatherVolume), nameof(SettingId.VoiceVolume), nameof(SettingId.SfxVolume), nameof(SettingId.UiVolume)], Settings(SettingsTab.Sound));
        Assert.Equal(
            [nameof(SettingId.Quality), nameof(SettingId.FieldOfView), nameof(SettingId.Blur), nameof(SettingId.ViewEffects), nameof(SettingId.Shaders), nameof(SettingId.Msaa), nameof(SettingId.Grass), nameof(SettingId.SunFollowsHour), nameof(SettingId.ClimateColours), nameof(SettingId.WaterShader), nameof(SettingId.HeightFog)],
            Settings(SettingsTab.Graphics));
        Assert.Equal(
            [nameof(SettingId.ViewDistance), nameof(SettingId.FarDistance), nameof(SettingId.FarDetail), nameof(SettingId.FarTrees), nameof(SettingId.FarTextures), nameof(SettingId.FarExact), nameof(SettingId.FarLight), nameof(SettingId.Workers)],
            Settings(SettingsTab.Distance));
        Assert.Equal([nameof(SettingId.TextSize), nameof(SettingId.Font), nameof(SettingId.MouseSensitivity), nameof(SettingId.InvertY)], Settings(SettingsTab.Interface)); // the Font row under Font size (D-game-39)
        Assert.Equal([nameof(SettingId.EnglishTranslations)], Settings(SettingsTab.Language));
        Assert.Equal([nameof(SettingId.NeedsRate), nameof(SettingId.RelaxedNeeds), nameof(SettingId.DiaryAtBedtime), nameof(SettingId.PassCheat), nameof(SettingId.Fly), nameof(SettingId.FlySpeed), nameof(SettingId.BreakAll), nameof(SettingId.CraftAnything)], Settings(SettingsTab.Gameplay)); // DiaryAtBedtime under Needs (DY05); Craft anything right after Break all (J01)
    }

    [Fact]
    public void Given_TheTabs_When_TheirHeadingsAreRead_Then_NoTabBeginsWithAHeadingAndGraphicsEndsWithTheRestartNotes()
    {
        var tabs = MenuRows.Tabs(new PlayerSettings(), Hooks());
        Assert.All(tabs, static tab => Assert.NotEqual(MenuRowKind.Heading, tab.Rows[0].Kind));
        Assert.Equal(["subEffects"], tabs.Single(static t => t.Tab == SettingsTab.Graphics).Rows.Where(static r => r.Kind == MenuRowKind.Subheading).Select(static r => r.LabelKey));
        Assert.Equal(["subFarView", "subPerformance"], tabs.Single(static t => t.Tab == SettingsTab.Distance).Rows.Where(static r => r.Kind == MenuRowKind.Subheading).Select(static r => r.LabelKey));
        Assert.Equal(["subText", "headingMouse"], tabs.Single(static t => t.Tab == SettingsTab.Interface).Rows.Where(static r => r.Kind == MenuRowKind.Subheading).Select(static r => r.LabelKey));
        Assert.Equal(["headingNeeds", "headingCheats"], tabs.Single(static t => t.Tab == SettingsTab.Gameplay).Rows.Where(static r => r.Kind == MenuRowKind.Subheading).Select(static r => r.LabelKey));
        Assert.Equal(["headingRestart", "restartNote", "restartNote2", "restartNote3"], tabs.Single(static t => t.Tab == SettingsTab.Graphics).Rows.TakeLast(4).Select(static r => r.LabelKey));
        Assert.All(tabs, static tab => Assert.Contains(tab.LabelKey, MenuText.UiKeys));
    }

    [Fact]
    public void Given_TheTestingHooks_When_ThereAreNone_Then_TheTestingTabIsAbsent()
    {
        Assert.Contains(MenuRows.Tabs(new PlayerSettings(), Hooks()), static tab => tab.Tab == SettingsTab.Testing);
        Assert.DoesNotContain(MenuRows.Tabs(new PlayerSettings(), null), static tab => tab.Tab == SettingsTab.Testing);
        Assert.Equal(6, MenuRows.Tabs(new PlayerSettings(), null).Count);
    }

    [Theory]
    [InlineData("sound", SettingsTab.Sound)]
    [InlineData("graphics", SettingsTab.Graphics)]
    [InlineData("distance", SettingsTab.Distance)]
    [InlineData("interface", SettingsTab.Interface)]
    [InlineData("language", SettingsTab.Language)]
    [InlineData("gameplay", SettingsTab.Gameplay)]
    [InlineData("testing", SettingsTab.Testing)]
    public void Given_ATabId_When_Parsed_Then_ItIsTheTab(string id, SettingsTab expected)
    {
        Assert.True(SettingsTabs.TryParse(id, out var tab));
        Assert.Equal(expected, tab);
        Assert.False(SettingsTabs.TryParse("Sound", out _));
        Assert.False(SettingsTabs.TryParse(null, out _));
    }

    [Fact]
    public void Given_TheSettingsPage_When_Opened_Then_TheSoundTabShowsWithItsFirstRowChosen()
    {
        var menu = Open();
        Assert.Equal(0, menu.Tab);
        Assert.False(menu.TabFocused);
        Assert.Equal(nameof(SettingId.AmbientVolume), menu.Rows[menu.SettingsSelected].Id);
    }

    [Fact]
    public void Given_TheTabs_When_TabAndShiftTabArePressed_Then_TheyMoveAndWrap()
    {
        var menu = Open();
        var count = menu.Tabs.Count;
        menu.HandleInput(Press(GameKey.Tab));
        Assert.Equal(1, menu.Tab);
        for (var i = 1; i < count; i++)
        {
            menu.HandleInput(Press(GameKey.Tab));
        }

        Assert.Equal(0, menu.Tab); // a full turn round is back where it began
        menu.HandleInput(Press(GameKey.Tab, GameKey.LeftShift));
        Assert.Equal(count - 1, menu.Tab); // Shift+Tab wraps from the first to the last
        menu.HandleInput(Press(GameKey.Tab, GameKey.RightShift));
        Assert.Equal(count - 2, menu.Tab);
        menu.HandleInput(Press(GameKey.Tab));
        menu.HandleInput(Press(GameKey.Tab));
        Assert.Equal(0, menu.Tab); // and Tab from the last to the first
    }

    [Fact]
    public void Given_ATabSwitch_When_Made_Then_TheFirstRowIsChosenAndTheListIsAtTheTop()
    {
        var menu = Open();
        menu.SelectTab(SettingsTab.Testing);
        menu.ScrollTo(4);
        Assert.True(menu.SettingsScroll > 0);
        menu.HandleInput(Press(GameKey.Tab));
        Assert.Equal(0, menu.SettingsScroll);
        Assert.Equal(nameof(SettingId.AmbientVolume), menu.Rows[menu.SettingsSelected].Id);
        menu.HandleInput(Press(GameKey.Tab));
        Assert.Equal(nameof(SettingId.Quality), menu.Rows[menu.SettingsSelected].Id);
    }

    [Fact]
    public void Given_TheFirstRow_When_UpIsPressed_Then_TheCursorIsOnTheBarWhereLeftAndRightSwitchAndDownReturns()
    {
        var settings = new PlayerSettings();
        var menu = Open(settings);
        var volume = settings.Get(SettingId.AmbientVolume);
        menu.HandleInput(Press(GameKey.Up));
        Assert.True(menu.TabFocused);
        Assert.Equal(0, menu.Tab);

        menu.HandleInput(Press(GameKey.Right));
        Assert.Equal(1, menu.Tab);
        Assert.Equal(volume, settings.Get(SettingId.AmbientVolume)); // the key moved the tab, not a row
        menu.HandleInput(Press(GameKey.Left));
        menu.HandleInput(Press(GameKey.Left));
        Assert.Equal(menu.Tabs.Count - 1, menu.Tab); // wraps
        Assert.True(menu.TabFocused);

        menu.HandleInput(Press(GameKey.Up)); // nothing above the bar
        Assert.True(menu.TabFocused);
        menu.HandleInput(Press(GameKey.Down));
        Assert.False(menu.TabFocused);
        Assert.Equal(0, menu.SettingsScroll);
        Assert.True(menu.Rows[menu.SettingsSelected].Selectable);
        Assert.Equal(menu.Rows.ToList().FindIndex(static row => row.Selectable), menu.SettingsSelected);
    }

    [Fact]
    public void Given_ARowBelowTheFirst_When_UpIsPressed_Then_TheCursorStaysOnTheRows()
    {
        var menu = Open();
        menu.HandleInput(Press(GameKey.Down));
        menu.HandleInput(Press(GameKey.Up));
        Assert.False(menu.TabFocused);
        Assert.Equal(nameof(SettingId.AmbientVolume), menu.Rows[menu.SettingsSelected].Id);
    }

    [Fact]
    public void Given_ASliderRow_When_LeftAndRightArePressed_Then_ItStillChangesTheRow()
    {
        var settings = new PlayerSettings();
        var menu = Open(settings);
        var before = settings.Get(SettingId.AmbientVolume);
        menu.HandleInput(Press(GameKey.Left));
        Assert.True(settings.Get(SettingId.AmbientVolume) < before);
        menu.HandleInput(Press(GameKey.Right));
        Assert.Equal(before, settings.Get(SettingId.AmbientVolume));
        Assert.Equal(0, menu.Tab);
    }

    [Fact]
    public void Given_ATab_When_Clicked_Then_ItIsShownWithItsFirstRow()
    {
        var menu = Open();
        menu.HandleInput(Click(25, 5)); // the third tab (Distance)
        Assert.Equal(2, menu.Tab);
        Assert.Equal(nameof(SettingId.ViewDistance), menu.Rows[menu.SettingsSelected].Id);
        Assert.Equal(0, menu.SettingsScroll);
    }

    [Fact]
    public void Given_ThePointerOnATab_When_ItMoves_Then_ThatTabIsHoveredAndNoRowIs()
    {
        var menu = Open();
        menu.HandleInput(new TestInputFrame { PointerX = 15, PointerY = 5 });
        Assert.Equal(1, menu.HoverTab);
        Assert.Null(menu.Hover);
        menu.HandleInput(new TestInputFrame { PointerX = 15, PointerY = 125 });
        Assert.Null(menu.HoverTab);
        Assert.Equal(2, menu.Hover);
    }

    [Fact]
    public void Given_AScrolledTab_When_ARowIsClicked_Then_TheRowUnderThePointerIsChosen()
    {
        var settings = new PlayerSettings();
        var menu = Open(settings, capacity: 5);
        menu.SelectTab(SettingsTab.Graphics);
        menu.ScrollTo(3);
        Assert.Equal(3, menu.SettingsScroll);
        Assert.True(settings.Shaders);
        menu.HandleInput(Click(50, 120)); // the third shown row is index 3 + 2: Shaders (index 4 is the subheading)
        Assert.Equal(nameof(SettingId.Shaders), menu.Rows[menu.SettingsSelected].Id);
        Assert.False(settings.Shaders); // the click flipped the toggle it landed on
    }

    [Fact]
    public void Given_TheLastTab_When_TheMenuIsClosedAndReopenedOrRebuilt_Then_ItIsRemembered()
    {
        var memory = new SettingsTabMemory();
        var menu = Open(memory: memory);
        menu.SelectTab(SettingsTab.Gameplay);
        menu.Close();
        menu.OpenSettings();
        Assert.Equal(SettingsTab.Gameplay, menu.Tabs[menu.Tab].Tab);
        Assert.Equal(nameof(SettingId.NeedsRate), menu.Rows[menu.SettingsSelected].Id);

        var other = Open(memory: memory, testing: false); // the title's menu, built apart over the same memory
        Assert.Equal(SettingsTab.Gameplay, other.Tabs[other.Tab].Tab);
        other.HandleInput(Press(GameKey.Tab));
        var third = Open(memory: memory);
        Assert.Equal(SettingsTab.Sound, third.Tabs[third.Tab].Tab); // Tab from the last tab wrapped to Sound
    }

    [Fact]
    public void Given_ARememberedTestingTab_When_TheMenuHasNoTestingTab_Then_ItOpensOnTheFirst()
    {
        var memory = new SettingsTabMemory { Last = SettingsTab.Testing };
        var menu = Open(memory: memory, testing: false);
        Assert.Equal(SettingsTab.Sound, menu.Tabs[menu.Tab].Tab);
    }

    [Fact]
    public void Given_ASettingsTabOnTheMenu_When_EscIsPressed_Then_TheMenuGoesBackAsBefore()
    {
        var menu = Open();
        menu.SelectTab(SettingsTab.Graphics);
        menu.HandleInput(Press(GameKey.Escape));
        Assert.False(menu.IsOpen); // opened directly: Esc closes
        menu.Open();
        menu.HandleInput(Press(GameKey.Down));
        menu.HandleInput(Press(GameKey.Enter));
        Assert.Equal(MenuPage.Settings, menu.Page);
        menu.HandleInput(Press(GameKey.Escape));
        Assert.Equal(MenuPage.Main, menu.Page);
    }

    [Fact]
    public void Given_AMenuWithATestingTab_When_SelectTabNamesAMissingOne_Then_NothingChanges()
    {
        var menu = Open(testing: false);
        menu.SelectTab(SettingsTab.Distance);
        menu.SelectTab(SettingsTab.Testing);
        Assert.Equal(SettingsTab.Distance, menu.Tabs[menu.Tab].Tab);
        Assert.Equal(["Quality"], Ids(Open(), SettingsTab.Graphics).Take(1));
    }
}
