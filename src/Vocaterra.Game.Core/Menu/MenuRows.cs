using Vocaterra.Game.Core.Language.Speech.Download;
using Vocaterra.Game.Core.Needs;

namespace Vocaterra.Game.Core.Menu;

/// <summary>
/// The settings page (Q06): a row of tabs, each its own short list of <see cref="MenuRow"/>s. Sound, Graphics, Distance, Interface, Language and Gameplay hold what a player changes at runtime; Graphics ends with
/// a note on what needs a restart. The Testing tab holds the testing section: it is left out of a playtest (its tools would change what the playtest measures) and of the title (it needs a world); in
/// every other run it is shown, labelled, and nothing in it is kept in the save.
/// </summary>
public static class MenuRows
{
    /// <summary>Builds the tabs, in the order the tab bar shows them.</summary>
    /// <param name="settings">The settings the rows change.</param>
    /// <param name="testing">The testing section's controls, or <see langword="null"/> for a run that has none (a playtest, the title): the Testing tab is then absent.</param>
    /// <param name="speech">The speech models' download (G03), or <see langword="null"/> for a run that offers none (a scripted run): the Speech tab is then absent.</param>
    public static IReadOnlyList<SettingsTabPage> Tabs(PlayerSettings settings, TestingHooks? testing, SpeechModelsPanel? speech = null)
    {
        ArgumentNullException.ThrowIfNull(settings);
        var tabs = new List<SettingsTabPage>
        {
            new(
                SettingsTab.Sound,
                [
                    MenuRow.Of(settings, SettingId.AmbientVolume),
                    MenuRow.Of(settings, SettingId.WeatherVolume),
                    MenuRow.Of(settings, SettingId.VoiceVolume),
                    MenuRow.Of(settings, SettingId.SfxVolume),
                    MenuRow.Of(settings, SettingId.UiVolume),
                ]),
            new(
                SettingsTab.Graphics,
                [
                    MenuRow.Of(settings, SettingId.Quality),
                    MenuRow.Of(settings, SettingId.FieldOfView),
                    MenuRow.Of(settings, SettingId.Blur),
                    MenuRow.Of(settings, SettingId.ViewEffects),
                    MenuRow.Subheading("subEffects"), // the graphics effects of B17b and B17c: each its own toggle, on by default; B18's grass and B22's antialiasing joined them
                    MenuRow.Of(settings, SettingId.Shaders),
                    MenuRow.Of(settings, SettingId.Msaa),
                    MenuRow.Of(settings, SettingId.Grass),
                    MenuRow.Of(settings, SettingId.SunFollowsHour),
                    MenuRow.Of(settings, SettingId.ClimateColours),
                    MenuRow.Of(settings, SettingId.WaterShader),
                    MenuRow.Of(settings, SettingId.HeightFog),
                    MenuRow.Heading("headingRestart"),
                    MenuRow.Note("restartNote"),
                    MenuRow.Note("restartNote2"),
                    MenuRow.Note("restartNote3"),
                ]),
            new(
                SettingsTab.Distance,
                [
                    MenuRow.Of(settings, SettingId.ViewDistance),
                    MenuRow.Subheading("subFarView"), // B07d: the far view's detail settings (D-game-34 item 43)
                    MenuRow.Of(settings, SettingId.FarDistance),
                    MenuRow.Of(settings, SettingId.FarDetail),
                    MenuRow.Of(settings, SettingId.FarTrees),
                    MenuRow.Of(settings, SettingId.FarTextures),
                    MenuRow.Of(settings, SettingId.FarExact),
                    MenuRow.Of(settings, SettingId.FarLight),
                    MenuRow.Subheading("subPerformance"),
                    MenuRow.Of(settings, SettingId.Workers),
                ]),
            new(
                SettingsTab.Interface,
                [
                    MenuRow.Subheading("subText"),
                    MenuRow.Of(settings, SettingId.TextSize),
                    MenuRow.Of(settings, SettingId.Font),
                    MenuRow.Subheading("headingMouse"),
                    MenuRow.Of(settings, SettingId.MouseSensitivity),
                    MenuRow.Of(settings, SettingId.InvertY),
                ]),
            new(
                SettingsTab.Language,
                [
                    MenuRow.Of(settings, SettingId.EnglishTranslations),
                    MenuRow.Note("translationNote"),
                ]),
            new(
                SettingsTab.Gameplay,
                [
                    MenuRow.Subheading("headingNeeds"),
                    MenuRow.Of(settings, SettingId.NeedsRate),
                    MenuRow.Of(settings, SettingId.RelaxedNeeds),
                    MenuRow.Of(settings, SettingId.DiaryAtBedtime),
                    MenuRow.Subheading("headingCheats"),
                    MenuRow.Of(settings, SettingId.PassCheat),
                    MenuRow.Of(settings, SettingId.Fly),
                    MenuRow.Of(settings, SettingId.FlySpeed),
                    MenuRow.Of(settings, SettingId.BreakAll),
                    MenuRow.Of(settings, SettingId.CraftAnything),
                ]),
        };
        if (speech is not null)
        {
            tabs.Add(new SettingsTabPage(SettingsTab.Speech, SpeechRows(speech)));
        }

        if (testing is not null)
        {
            var rows = new List<MenuRow> { MenuRow.Note("testingNote") };
            AddTesting(rows, testing);
            tabs.Add(new SettingsTabPage(SettingsTab.Testing, rows));
        }

        return tabs;
    }

    /// <summary>Every row of every tab, in tab order (the tabs flattened: for what looks at the rows, not at how they are paged).</summary>
    /// <param name="settings">The settings the rows change.</param>
    /// <param name="testing">The testing section's controls, or <see langword="null"/> for a run that has none.</param>
    public static IReadOnlyList<MenuRow> Settings(PlayerSettings settings, TestingHooks? testing) => [.. Tabs(settings, testing).SelectMany(static tab => tab.Rows)];

    // The Speech tab (G03): what the models give, one status row for each, the progress and the one button; with no manifest the tab says there is nothing to download.
    private static List<MenuRow> SpeechRows(SpeechModelsPanel speech)
    {
        var rows = new List<MenuRow> { MenuRow.Subheading("subSpeech"), MenuRow.Note("speechNote") };
        if (speech.Models.Count == 0)
        {
            rows.Add(MenuRow.Note("speechNoManifest"));
            return rows;
        }

        for (var i = 0; i < speech.Models.Count; i++)
        {
            var index = i;
            rows.Add(MenuRow.Status("speechModel." + speech.Models[i].Id, SpeechModelCatalogue.RoleKey(speech.Models[i].Role), () => speech.StatusText(index)));
        }

        rows.Add(MenuRow.DynamicNote("speechProgress", "speechProgressLabel", () => speech.ProgressText));
        rows.Add(MenuRow.Button("speechDownload", "speechActionLabel", speech.Act, () => speech.ActionLabel));
        return rows;
    }

    private static void AddTesting(List<MenuRow> rows, TestingHooks testing)
    {
        // The needs.
        rows.Add(MenuRow.Subheading("subNeeds"));
        rows.Add(MenuRow.Switch("needsRunning", "testNeedsRun", testing.NeedsRunning, testing.SetNeedsRunning));
        if (testing.NeedValue is { } needValue && testing.SetNeed is { } setNeed)
        {
            (NeedMeter Meter, string Label)[] needs =
            [
                (NeedMeter.Hunger, "testNeedHunger"),
                (NeedMeter.Thirst, "testNeedThirst"),
                (NeedMeter.Sleep, "testNeedSleep"),
                (NeedMeter.Health, "testNeedHealth"),
                (NeedMeter.Stamina, "testNeedStamina"),
            ];
            foreach (var (meter, label) in needs)
            {
                rows.Add(MenuRow.Slider("need." + meter, label, 0, 100, 5, () => needValue(meter), value => setNeed(meter, value)));
            }
        }

        rows.Add(MenuRow.Button("refillNeeds", "testRefill", testing.RefillNeeds));

        // The world and the view.
        rows.Add(MenuRow.Subheading("subView"));
        if (testing.DebugOverlay is { } overlay && testing.SetDebugOverlay is { } setOverlay)
        {
            rows.Add(MenuRow.Switch("debugOverlay", "testDebug", overlay, setOverlay));
        }

        rows.Add(MenuRow.Switch("shoulderView", "testShoulder", testing.ShoulderView, testing.SetShoulderView));
        AddTimeAndWeather(rows, testing);
        AddSwitch(rows, "greyscale", "testGreyscale", testing.Greyscale, testing.SetGreyscale);
        AddSwitch(rows, "assumeAllKnown", "testAssumeKnown", testing.AssumeAllKnown, testing.SetAssumeAllKnown);
        AddSwitch(rows, "tips", "testTips", testing.TipsShown, testing.SetTipsShown);
        var places = testing.Places ?? [];
        if (places.Count > 0 && testing.BeaconPlace is { } beaconPlace && testing.SetBeacon is { } setBeacon)
        {
            rows.Add(MenuRow.Picker(
                "beacon",
                "testBeacon",
                places,
                "settingsOff",
                () => beaconPlace() is { } name ? Math.Max(0, IndexOf(places, name) + 1) : 0,
                value => setBeacon(value <= 0 ? null : places[value - 1])));
        }

        // The teleport: a place chosen here (not kept anywhere), then the button.
        if (places.Count > 0 && testing.TeleportTo is { } teleport)
        {
            var chosen = 0;
            rows.Add(MenuRow.Subheading("subTeleport"));
            rows.Add(MenuRow.Picker("teleportPlace", "testPlace", places, null, () => chosen, value => chosen = Math.Clamp(value, 0, places.Count - 1)));
            rows.Add(MenuRow.Button("teleportGo", "testGo", () => teleport(places[chosen])));
        }

        // The sound.
        rows.Add(MenuRow.Subheading("subSound"));
        rows.Add(MenuRow.Switch("soundsOff", "testSoundsOff", testing.SoundsOff, testing.SetSoundsOff));
        rows.Add(MenuRow.Switch("voicesMuted", "testVoicesMuted", testing.VoicesMuted, testing.SetVoicesMuted));

        // The scoring rule.
        if (testing.FullTypedCredit is { } credit && testing.SetFullTypedCredit is { } setCredit)
        {
            rows.Add(MenuRow.Subheading("subScoring"));
            rows.Add(MenuRow.Switch("typedCredit", "testCredit", credit, setCredit, "testCreditHalf", "testCreditFull"));
        }

        // The files.
        rows.Add(MenuRow.Subheading("subFiles"));
        AddSwitch(rows, "autosave", "testAutosave", testing.AutosaveOn, testing.SetAutosaveOn);
        rows.Add(MenuRow.Button("saveNow", "testSave", testing.SaveNow));
    }

    // The time of day: "Running", then the hours 0 to 23 (a held hour holds the clock; Running lets it run on). The weather: "Running", then the loaded kinds by their ids.
    // Each shows what the simulation holds, so a clock held by --time shows its hour.
    private static void AddTimeAndWeather(List<MenuRow> rows, TestingHooks testing)
    {
        if (testing.TimeHeld is { } timeHeld && testing.SetTimeHeld is { } setTimeHeld)
        {
            rows.Add(MenuRow.Slider(
                "timeOfDay",
                "testTimeOfDay",
                -1,
                23,
                1,
                () => timeHeld() is { } hour ? (int)Math.Floor(hour) : -1,
                value => setTimeHeld(value < 0 ? null : value),
                ":00",
                "testRunning"));
        }

        var weather = testing.WeatherIds ?? [];
        if (weather.Count > 0 && testing.WeatherHeld is { } weatherHeld && testing.SetWeatherHeld is { } setWeatherHeld)
        {
            rows.Add(MenuRow.Picker(
                "weather",
                "testWeather",
                weather,
                "testRunning",
                () => weatherHeld() is { } id ? IndexOf(weather, id) + 1 : 0,
                value => setWeatherHeld(value <= 0 ? null : weather[value - 1])));
        }
    }

    private static void AddSwitch(List<MenuRow> rows, string id, string labelKey, Func<bool>? get, Action<bool>? set)
    {
        if (get is not null && set is not null)
        {
            rows.Add(MenuRow.Switch(id, labelKey, get, set));
        }
    }

    private static int IndexOf(IReadOnlyList<string> names, string name)
    {
        for (var i = 0; i < names.Count; i++)
        {
            if (string.Equals(names[i], name, StringComparison.Ordinal))
            {
                return i;
            }
        }

        return -1;
    }
}
