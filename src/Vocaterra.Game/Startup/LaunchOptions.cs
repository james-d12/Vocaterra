using Vocaterra.Game.Core.Language.Book;
using Vocaterra.Game.Core.Language.Checks;
using Vocaterra.Game.Core.Language.Words;
using Vocaterra.Game.Core.Menu;
using Vocaterra.Game.Core.Needs;
using Vocaterra.Game.Core.Reporting;
using Vocaterra.Game.Core.Scripted;
using Vocaterra.Game.Core.Sound;
using Vocaterra.Game.Core.Title;
using Vocaterra.Game.Core.Water;
using Vocaterra.Game.Diagnostics;

namespace Vocaterra.Game.Startup;

/// <summary>
/// The command line of the game (the 3D first-person scene, the prototype's only world since S4): <c>--seed &lt;ulong&gt;</c> (default 42), the
/// content bundle and the scene, and for the scripted run (<c>--screenshot &lt;path.png&gt;</c>) a list of steps in the order given: <c>--look</c>,
/// <c>--walk-to</c>, <c>--interact</c>, <c>--place</c>, <c>--select</c>, <c>--craft</c>, and, since S6, the talk steps <c>--talk &lt;npc&gt;</c> (walk to the
/// NPC, stop about two blocks away facing it, open the panel), <c>--say</c> (type and send one line to the NPC the panel is open on; with no panel
/// open it first talks to the guide, as in S3), <c>--leave</c> (close the panel) and <c>--shot &lt;png&gt;</c> (save the screen now and go on). All of them run in
/// the order given (<see cref="Script"/>); S8 adds <c>--wait &lt;seconds&gt;</c> and <c>--skip &lt;seconds&gt;</c> (the stored time moves on, so a gap passes). <c>--beacon</c> stands the beacon on a named point, <c>--journal</c>, <c>--inventory</c> and <c>--crafting</c>
/// open those screens at the end. <c>--voxel</c> is accepted and ignored (the 3D world is the only one since S4). Since S7 the scripted run also has
/// <c>--speak &lt;line&gt;</c> (synthesize the line with Kokoro and say it to the NPC as if spoken: the scripted spoken path of the demos and tests) and
/// <c>--wav &lt;file&gt;</c> (a recorded WAV said the same way), and the mic check has <c>--mic-check</c> (force it) and <c>--no-mic-check</c> (skip it).
/// </summary>
public sealed partial record LaunchOptions
{
    /// <summary>The seed used when <c>--seed</c> is absent.</summary>
    public const ulong DefaultSeed = 42;

    /// <summary>The frame count used with <c>--screenshot</c> when <c>--frames</c> is absent.</summary>
    public const int DefaultScreenshotFrames = 120;


    /// <summary>The world seed.</summary>
    public ulong Seed { get; init; } = DefaultSeed;

    /// <summary>Whether <c>--seed</c> was given: a load then refuses a save of another seed, and without it the save's seed is taken.</summary>
    public bool SeedGiven { get; init; }

    /// <summary>Whether <c>--world</c> was given (it is a start flag: the run has a world of its own and opens no title screen, Q01).</summary>
    public bool WorldGiven { get; init; }

    /// <summary>Whether <c>--title</c> or <c>--title-page</c> was given: the run opens on the title screen, in a scripted run too (Q01).</summary>
    public bool Title { get; init; }

    /// <summary>Whether <c>--no-title</c> was given (Q05): the run builds its world from the other flags and opens in it, with no title screen, as the start flags did before Q05.</summary>
    public bool NoTitle { get; init; }

    /// <summary>Whether <c>--check</c> was given (Q05): a check battery is automation. The check a playtest implies is not (it is <see cref="Check"/> without this).</summary>
    public bool CheckGiven { get; init; }

    /// <summary>The page <c>--title-page</c> opens the title on, or <see langword="null"/> for the main page (Q01).</summary>
    public TitlePage? TitlePage { get; init; }

    /// <summary>The player's name from <c>--name</c> (Z02, cleaned and valid), or <see langword="null"/>: a run that skips the title then uses <see cref="Core.Worlds.PlayerNames.Default"/>, and a world started from the title takes the name of its own world.</summary>
    public string? PlayerName { get; init; }

    /// <summary>The text <c>--title-player</c> types in the New game page's Your name field (Z02; may be empty), or <see langword="null"/>.</summary>
    public string? TitlePlayer { get; init; }

    /// <summary>The name a world started now is played under (Z02): <c>--name</c>'s, else <see cref="Core.Worlds.PlayerNames.Default"/>. A loaded save and a world chosen on the title bring their own.</summary>
    public string PlayerNameOrDefault => PlayerName ?? Core.Worlds.PlayerNames.Default;

    /// <summary>The text <c>--title-name</c> types in the New game page's name field, or <see langword="null"/> (Q01).</summary>
    public string? TitleName { get; init; }

    /// <summary>The text <c>--title-seed</c> types in the New game page's seed field, or <see langword="null"/> (Q01).</summary>
    public string? TitleSeed { get; init; }

    /// <summary>The text of <c>--title-terrain</c> (Q03): the terrain sliders the New game page is opened with, <c>id=value,id=value</c>, or <see langword="null"/> for the defaults. <see cref="CheckTitleTerrain"/> reads it against the bundle's options.</summary>
    public string? TitleTerrain { get; init; }

    /// <summary>The folder of the worlds from <c>--saves-dir</c>, or <see langword="null"/> for the default (<see cref="UserFolders.Saves"/>; Q01).</summary>
    public string? SavesDir { get; init; }

    /// <summary>The settings file from <c>--settings-file</c>, or <see langword="null"/> for the default (<see cref="UserFolders.SettingsPath"/>; Q01).</summary>
    public string? SettingsFile { get; init; }

    /// <summary>
    /// The folder of the world this run plays, when it was started from the title screen (Q01): not a flag, set by the program. The world's save is <c>world.save</c> in it, which the autosave, the Exit save and
    /// F6 write; the run's session log stays under <c>sessions/</c> as for any run.
    /// </summary>
    public string? WorldFolder { get; init; }

    /// <summary>The save file to write (on quit, on F6 and at the end of a scripted run), or <see langword="null"/>.</summary>
    public string? SavePath { get; init; }

    /// <summary>The save file to load into the new session (S10), or <see langword="null"/> to start a new game.</summary>
    public string? LoadPath { get; init; }

    /// <summary>The check battery to run (<c>--check</c>), or <see langword="null"/> for none.</summary>
    public CheckKind? Check { get; init; }

    /// <summary>Whether <c>--no-autosave</c> was given: the game writes no autosave (X05).</summary>
    public bool NoAutosave { get; init; }

    /// <summary>Whether <c>--needs off</c> was given: the needs are frozen full (or at the <c>--set-need</c> values) and nothing moves them (N01).</summary>
    public bool NeedsOff { get; init; }

    /// <summary>Whether <c>--relaxed-needs</c> was given: the drives fall at half their rates and zero health faints instead of dying (N05, design decision 17). A save's settings may ask for it too.</summary>
    public bool RelaxedNeeds { get; init; }

    /// <summary>Which world the run plays in (<c>--world</c>, B07): the streamed tall world by default, or the bounded valley alone.</summary>
    public WorldChoice World { get; init; } = WorldChoice.Streamed;

    /// <summary>The text of <c>--terrain</c> (Q02): the terrain options, <c>id=value,id=value</c>, or <see langword="null"/> for the defaults (or, under <c>--load</c>, the save's). <see cref="CheckTerrain"/> reads it against the bundle's options.</summary>
    public string? Terrain { get; init; }

    /// <summary>
    /// Reads <c>--terrain</c> against the bundle's terrain options, once the data has loaded, as <see cref="CheckWeather"/> does for the weather kinds: an id the bundle lacks and a value off an option's grid are refused with
    /// a message that names the ids or the grid.
    /// </summary>
    /// <param name="table">The bundle's terrain options (<c>game/world-options.json</c>).</param>
    /// <param name="options">The options <c>--terrain</c> asked for (the defaults for none moved), or <see langword="null"/> when <c>--terrain</c> was not given.</param>
    /// <param name="error">The message for the first id or value that is refused, or empty.</param>
    /// <returns>Whether <c>--terrain</c> is absent or names options of the bundle on their grids.</returns>
    public bool CheckTerrain(Vocaterra.Game.Core.World.Options.TerrainOptionData table, out Vocaterra.Game.Core.World.Options.WorldOptions? options, out string error)
    {
        return CheckTerrainText("--terrain", Terrain, table, out options, out error);
    }

    /// <summary>Reads <c>--title-terrain</c> against the bundle's terrain options as <see cref="CheckTerrain"/> reads <c>--terrain</c> (Q03).</summary>
    /// <param name="table">The bundle's terrain options (<c>game/world-options.json</c>).</param>
    /// <param name="options">The options <c>--title-terrain</c> asked for, or <see langword="null"/> when it was not given.</param>
    /// <param name="error">The message for the first id or value that is refused, or empty.</param>
    /// <returns>Whether <c>--title-terrain</c> is absent or names options of the bundle on their grids.</returns>
    public bool CheckTitleTerrain(Vocaterra.Game.Core.World.Options.TerrainOptionData table, out Vocaterra.Game.Core.World.Options.WorldOptions? options, out string error) =>
        CheckTerrainText("--title-terrain", TitleTerrain, table, out options, out error);

    private static bool CheckTerrainText(string flag, string? text, Vocaterra.Game.Core.World.Options.TerrainOptionData table, out Vocaterra.Game.Core.World.Options.WorldOptions? options, out string error)
    {
        ArgumentNullException.ThrowIfNull(table);
        options = null;
        error = string.Empty;
        if (text is null)
        {
            return true;
        }

        if (!table.TryParse(text, out var parsed, out var problem))
        {
            error = $"{flag}: {problem}";
            return false;
        }

        options = parsed;
        return true;
    }

    /// <summary>The worker threads of <c>--prefetch</c> (0 to 2), or <see langword="null"/> for the default of two.</summary>
    public int? Prefetch { get; init; }

    /// <summary>The worker threads of <c>--workers</c> (B07d): 0 for <c>auto</c>, or 1 to 8; <see langword="null"/> leaves the saved setting (Auto for a new game).</summary>
    public int? Workers { get; init; }

    /// <summary>The far view's distance in km from <c>--far-distance</c> (B07d; 0 for <c>auto</c>), or <see langword="null"/> for the saved setting.</summary>
    public int? FarDistance { get; init; }

    /// <summary>The far view's detail in percent from <c>--far-detail</c> (B07d), or <see langword="null"/> for the saved setting.</summary>
    public int? FarDetail { get; init; }

    /// <summary>The far view's single trees from <c>--far-trees</c>, as the setting counts it (B07d: 0 auto, 1 off, 2 to 6 for 256 to 4,096 blocks), or <see langword="null"/>.</summary>
    public int? FarTrees { get; init; }

    /// <summary>The far view's textured levels from <c>--far-textures</c> (B07d), or <see langword="null"/>.</summary>
    public int? FarTextures { get; init; }

    /// <summary>How far the far view is made from real chunks, from <c>--far-exact</c> as the setting counts it (B07d: 0 auto, 1 off, 2 to 5 for 500 to 2,000 blocks), or <see langword="null"/>.</summary>
    public int? FarExact { get; init; }

    /// <summary>The radius in blocks of <c>--pregen</c> (B07d): the far view's real sections are made out to it, round <see cref="PregenAt"/>, and the run exits; <see langword="null"/> for a normal run.</summary>
    public int? Pregen { get; init; }

    /// <summary>The column <c>--pregen</c> works round (<c>--pregen-at</c>), or <see langword="null"/> for where the run starts.</summary>
    public (int X, int Z)? PregenAt { get; init; }

    /// <summary>The far view's range in blocks from <c>--far-view</c> (0 for <c>off</c>), or <see langword="null"/> for the quality preset's.</summary>
    public int? FarViewRange { get; init; }

    /// <summary>The decorative grass's density in percent from <c>--grass</c> (B18: 0 to 100 in steps of 10; 0 is no grass, the look of before); <see langword="null"/> leaves the saved setting (the default for a new game).</summary>
    public int? Grass { get; init; }

    /// <summary>Whether <c>--pass open</c> was given: the pass cheat is on for the run (B08b), so the pass through the east ring is open from the start. The settings menu has the same switch.</summary>
    public bool PassOpen { get; init; }

    /// <summary>The <c>--needs-rate</c> value (N09): the drive rate multiplier, 0.5 to 4 in steps of 0.25; <see langword="null"/> leaves the saved setting (1 for a new game).</summary>
    public double? NeedsRate { get; init; }

    /// <summary>Whether <c>--view-effects on|off</c> was given, and which: the needs' effects on the view (N05); <see langword="null"/> leaves the saved setting (on for a new game).</summary>
    public bool? ViewEffects { get; init; }

    /// <summary>The needs <c>--set-need</c> set at launch, in the order given (N01).</summary>
    public IReadOnlyList<(NeedMeter Meter, double Value)> SetNeeds { get; init; } = [];

    /// <summary>The tick at which the game throws on purpose (<c>--debug-crash-after</c>, a test-only hook of X05, not in the usage), or <see langword="null"/>.</summary>
    public long? DebugCrashAfter { get; init; }

    /// <summary>The folder the session log is written to (<c>--session-dir</c>), or <see langword="null"/> for a new folder under the sessions folder.</summary>
    public string? SessionDir { get; init; }

    /// <summary>The folder the reports are written to (<c>--report-dir</c>), or <see langword="null"/> for <c>reports/</c> in the session folder (S21).</summary>
    public string? ReportDir { get; init; }

    /// <summary>The kind a report starts with (<c>--report-kind</c>): Bug unless given (S21).</summary>
    public ReportKind ReportKind { get; init; } = ReportKind.Bug;

    /// <summary>The content bundle folder, or <see langword="null"/> to search for <c>content/game-v1</c>.</summary>
    public string? ContentDirectory { get; init; }

    /// <summary>The support-language locale named by <c>--locale</c> (content-plan C03), or <see langword="null"/> for the bundle's <c>supportLanguage</c>.</summary>
    public string? Locale { get; init; }

    /// <summary>The scene layout file named by <c>--scene</c>, or <see langword="null"/> for the bundle's <c>game/scene.json</c>.</summary>
    public string? SceneFile { get; init; }

    /// <summary>Where to save the screenshot, or <see langword="null"/> for an interactive run.</summary>
    public string? ScreenshotPath { get; init; }

    /// <summary>The ticks to run before the screenshot (only used with <see cref="ScreenshotPath"/>).</summary>
    public int Frames { get; init; } = DefaultScreenshotFrames;

    /// <summary>The lines the scripted run says (<c>--say</c>), in order.</summary>
    public IReadOnlyList<string> Says { get; init; } = [];

    /// <summary>The body's scripted steps (<c>--look</c>, <c>--walk-to</c>, <c>--interact</c>, <c>--place</c>, <c>--select</c>, <c>--craft</c>) in the order given.</summary>
    public IReadOnlyList<VoxelStep> VoxelSteps { get; init; } = [];

    /// <summary>Every step of the scripted run in the order given: the body's steps, <c>--talk</c>, <c>--say</c>, <c>--leave</c> and <c>--shot</c>.</summary>
    public IReadOnlyList<ScriptStep> Script { get; init; } = [];

    /// <summary>
    /// Checks the NPCs the <c>--talk</c> steps name against the bundle's NPCs, once the roster has loaded (village-plan V01; a fixed list of three before): a fourth NPC
    /// in <c>game/npcs.json</c> can be talked to with no code change.
    /// </summary>
    /// <param name="npcs">The NPCs' ids, in the roster's order.</param>
    /// <param name="error">The message for the first unknown NPC, or empty.</param>
    /// <returns>Whether every <c>--talk</c> names one of the NPCs.</returns>
    public bool CheckTalkTargets(IReadOnlyList<string> npcs, out string error)
    {
        ArgumentNullException.ThrowIfNull(npcs);
        var unknown = Script.FirstOrDefault(step => step.Kind == ScriptStepKind.Talk && !npcs.Contains(step.Value, StringComparer.Ordinal));
        error = unknown is null ? string.Empty : $"--talk needs an NPC ({string.Join(", ", npcs)}), got '{unknown.Value}'.";
        return unknown is null;
    }

    /// <summary>The credit a correct use earns per kind of input (<c>--typed-credit</c>); typed input earns half by default.</summary>
    public CreditRules Credit { get; init; } = CreditRules.Default;

    /// <summary>Whether <c>--no-speech</c> was given: Vosk is not loaded.</summary>
    public bool NoSpeech { get; init; }

    /// <summary>Whether the NPCs' voices are off (<c>--mute</c>): the panel shows the lines and nothing plays (S9).</summary>
    public bool Muted { get; init; }

    /// <summary>The effects' volume asked for with <c>--sfx-volume</c> (0 to 1), or <see langword="null"/> to take the save's or the default (S24).</summary>
    public double? SfxVolume { get; init; }

    /// <summary>The ambient beds' volume asked for with <c>--ambient-volume</c> (0 to 1), or <see langword="null"/> to take the save's or the default (S24).</summary>
    public double? AmbientVolume { get; init; }

    /// <summary>The volume of the NPCs' voices (<c>--voice-volume</c>), 0 to 1, or <see langword="null"/>.</summary>
    public double? VoiceVolume { get; init; }

    /// <summary>The volume of the weather's own sounds (<c>--weather-volume</c>, the rain), 0 to 1, or <see langword="null"/> to take the save's or the default (E09).</summary>
    public double? WeatherVolume { get; init; }

    /// <summary>The volume of the interface and progress sounds (<c>--ui-volume</c>), 0 to 1, or <see langword="null"/>.</summary>
    public double? UiVolume { get; init; }

    /// <summary>Whether <c>--no-sounds</c> was given: every sound but the NPCs' voices is off (S24).</summary>
    public bool NoSounds { get; init; }

    /// <summary>The file <c>--sound-log</c> names: a text log of every cue played, with its tick and category (S24), or <see langword="null"/>.</summary>
    public string? SoundLogPath { get; init; }

    /// <summary>Whether the journal is opened once the script is done (<c>--journal</c>, or <c>--journal-phrases</c>).</summary>
    public bool Journal { get; init; }

    /// <summary>Whether the journal opens on its phrases page (<c>--journal-phrases</c>, S8); otherwise on its words page.</summary>
    public bool JournalPhrases { get; init; }

    /// <summary>The play session the run starts as (<c>--session</c>, S26), or <see langword="null"/> for the game's own (1 for a new game, the save's plus one for a load).</summary>
    public int? Session { get; init; }

    /// <summary>
    /// The play session a new game is skipped to (<c>--skip-to-session</c>, V12c, a test aid: the earlier sessions counted as done, <c>SessionSkip</c>), or <see langword="null"/>.
    /// The bundle's last session that has a lesson is checked once the content has loaded.
    /// </summary>
    public int? SkipToSession { get; init; }

    /// <summary>The page the book opens on in a scripted run (<c>--book-page</c>, or the phrases page for <c>--journal-phrases</c>); <see langword="null"/> for the nouns page (S20).</summary>
    public BookPage? BookStart { get; init; }

    /// <summary>The verb whose table the book opens on, with the verbs page (<c>--book-verb</c>, S28), or <see langword="null"/>.</summary>
    public string? BookVerb { get; init; }

    /// <summary>The lines the right page is scrolled down when the book opens (<c>--book-detail</c>, X03), so a scripted run can show a long block scrolled; 0 for none.</summary>
    public int BookDetailLines { get; init; }

    /// <summary>The window's width in pixels (<c>--size</c>, S28), or <see langword="null"/> for the default.</summary>
    public int? WindowWidth { get; init; }

    /// <summary>The window's height in pixels (<c>--size</c>, S28), or <see langword="null"/> for the default.</summary>
    public int? WindowHeight { get; init; }

    /// <summary>The interface text size in percent (<c>--text-scale</c>, X08): 100, 125 or 150; <see langword="null"/> to take the save's, else 100.</summary>
    public int? TextScale { get; init; }

    /// <summary>Whether the inventory screen is opened once the script is done (<c>--inventory</c>).</summary>
    public bool ShowInventory { get; init; }

    /// <summary>Whether the diary is opened once the script is done (<c>--diary</c>, DY01).</summary>
    public bool ShowDiary { get; init; }

    /// <summary>Whether the diary opens on its Entries tab (<c>--diary-entries</c>, DY05).</summary>
    public bool ShowDiaryEntries { get; init; }

    /// <summary>The menu page opened once the script is done (<c>--menu</c>, <c>--settings</c>, <c>--controls</c>: a test aid for its screenshots), or <see langword="null"/>.</summary>
    public MenuPage? ShowMenu { get; init; }

    /// <summary>The rows the menu's settings or controls page is scrolled down when it opens (<c>--menu-scroll</c>).</summary>
    public int MenuScroll { get; init; }

    /// <summary>The tab the settings page opens on (<c>--settings-tab</c>, Q06), or <see langword="null"/> for the last one shown (the first, Sound, before any).</summary>
    public Core.Menu.SettingsTab? SettingsTab { get; init; }

    /// <summary>Whether the crafting panel is opened once the script is done (<c>--crafting</c>).</summary>
    public bool ShowCrafting { get; init; }

    /// <summary>Whether the Craft anything screen is opened once the script is done (<c>--craft-anything-open</c>, J01).</summary>
    public bool ShowCraftAnything { get; init; }

    /// <summary>What the Craft anything screen's search box holds when it opens (<c>--craft-anything-open &lt;query&gt;</c>), or <see langword="null"/> for an empty box.</summary>
    public string? CraftAnythingQuery { get; init; }

    /// <summary>The item the Craft anything screen's pane shows with no pointer (<c>--craft-anything-hover</c>), as the noun or key the script gave, or <see langword="null"/>.</summary>
    public string? CraftAnythingHover { get; init; }

    /// <summary>The named point of the scene the beacon starts on (<c>--beacon</c>), or <see langword="null"/>.</summary>
    public string? Beacon { get; init; }

    /// <summary>The graphics quality <c>--quality</c> gave, or <see langword="null"/> to take the saved setting (high for a new game); the menu changes it during the run.</summary>
    public QualityLevel? Quality { get; init; }

    /// <summary>How much the view softens under water (<c>--underwater-blur</c>, H05); the saved setting (low by default) when not given.</summary>
    public UnderwaterBlur? UnderwaterBlur { get; init; }

    /// <summary>The vertical field of view in degrees given by <c>--fov</c>, or <see langword="null"/> for the save's.</summary>
    public int? FieldOfView { get; init; }

    /// <summary>The mouse sensitivity in percent given by <c>--mouse-sensitivity</c>, or <see langword="null"/> for the save's.</summary>
    public int? MouseSensitivity { get; init; }

    /// <summary><c>--invert-y</c>: whether moving the mouse up looks down, or <see langword="null"/> for the save's.</summary>
    public bool? InvertY { get; init; }

    /// <summary>The view distance in blocks given by <c>--view-distance</c>, or <see langword="null"/> for the save's (else the quality's own); the run's draw distance is the menu setting <see cref="SettingId.ViewDistance"/>.</summary>
    public int? ViewDistance { get; init; }

    /// <summary>The samples per pixel given by <c>--msaa</c> (0, 2, 4 or 8), or <see langword="null"/> for the quality's own (B22).</summary>
    public int? Msaa { get; init; }

    /// <summary>The typeface given by <c>--font</c>, as <see cref="SettingId.Font"/> counts it, or <see langword="null"/> for the save's (Lexend for a new game).</summary>
    public int? Font { get; init; }

    /// <summary>Whether <c>--greyscale</c> was given: blocks whose noun is not known are drawn grey (the playtest A/B, D-game-6).</summary>
    public bool Greyscale { get; init; }

    /// <summary>Whether <c>--tips</c> was given: a scripted run draws the first-time tips too (S16).</summary>
    public bool Tips { get; init; }

    /// <summary>Whether <c>--third-person</c> was given: the run starts in the behind-the-shoulder view (S15; F5 flips it in an interactive run).</summary>
    public bool ThirdPerson { get; init; }

    /// <summary>Whether <c>--dusk</c> was given (S15): the day clock is held at the dusk hour (<c>SkyLook.DuskHour</c>), the sun is low and warm and the lanterns glow at full strength.</summary>
    public bool Dusk { get; init; }

    /// <summary>The hour <c>--time</c> holds the day clock at (E02), 0 to 24, or <see langword="null"/> when the clock runs (or <c>--dusk</c> holds it).</summary>
    public double? TimeHour { get; init; }

    /// <summary>The temperature <c>--temperature</c> holds the place at (I06), in tenths of a degree Celsius, or <see langword="null"/> when it is worked out from the world. Not saved.</summary>
    public int? TemperatureTenths { get; init; }

    /// <summary>The showcase <c>--showcase</c> writes before the first frame (K04: <see cref="BuildingShowcase.Name"/>), or <see langword="null"/> for none (the default).</summary>
    public string? Showcase { get; init; }

    /// <summary>The block column (x, z) the showcase's row starts at, or <see langword="null"/> for a place beside the spawn.</summary>
    public (int X, int Z)? ShowcaseAt { get; init; }

    /// <summary>The id of the weather kind <c>--weather</c> holds (E05), or <see langword="null"/> when the weather runs. Which ids exist is the bundle's: <see cref="CheckWeather"/> checks it once the data has loaded.</summary>
    public string? WeatherId { get; init; }

    /// <summary>
    /// Checks the weather kinds the options name against the bundle's kinds, once the data has loaded, as <see cref="CheckTalkTargets"/> does for the NPCs: the one <c>--weather</c> holds (E05)
    /// and those the <c>--set-weather</c> steps set (E03). A bundle with another set of kinds takes its own ids with no code change.
    /// </summary>
    /// <param name="kinds">The kinds' ids, in the data's order.</param>
    /// <param name="error">The message that lists the ids for the first unknown one, or empty.</param>
    /// <returns>Whether <c>--weather</c> is absent or names one of the kinds, and every <c>--set-weather</c> names one of them (or <c>run</c>).</returns>
    public bool CheckWeather(IReadOnlyList<string> kinds, out string error)
    {
        ArgumentNullException.ThrowIfNull(kinds);
        var known = string.Join(", ", kinds);
        if (WeatherId is not null && !kinds.Contains(WeatherId, StringComparer.Ordinal))
        {
            error = $"--weather needs a weather kind ({known}), got '{WeatherId}'.";
            return false;
        }

        var unknown = Script.FirstOrDefault(step => step.Kind == ScriptStepKind.Move && step.Step?.Kind == VoxelStepKind.SetWeather && !kinds.Contains(step.Step.Item, StringComparer.Ordinal));
        error = unknown is null ? string.Empty : $"--set-weather needs a weather kind ({known}) or 'run', got '{unknown.Step!.Item}'.";
        return unknown is null;
    }

    /// <summary>Whether the first-time tips are drawn: an interactive run always shows them, a scripted run only with <c>--tips</c>.</summary>
    public bool ShowsTips => !IsScreenshotRun || Tips;

    /// <summary>The catalogue nouns that count as known from the start (<c>--assume-known</c>, a test aid); empty by default.</summary>
    public IReadOnlyList<string> AssumeKnown { get; init; } = [];

    /// <summary>Whether the mic check is forced (<c>--mic-check</c>), skipped (<c>--no-mic-check</c>) or left to the default.</summary>
    public MicCheckMode MicCheck { get; init; } = MicCheckMode.Auto;

    /// <summary>
    /// Whether the run is the playtest profile (<c>--playtest</c>, S12): no debug overlay, the mic check on, the pre-check before the world (or the
    /// recall check on a load), the post-check at the end, a save in the session folder and a thank-you screen.
    /// </summary>
    public bool Playtest { get; init; }

    /// <summary>
    /// Whether <c>--dev</c> was given (U01): the debug overlay and the dialogue's developer note (the grey "intent, understood, 100 %, 12 ms" line) start on. Without it
    /// both start off, in a playtest too; F3 toggles both (not in a playtest).
    /// </summary>
    public bool Dev { get; init; }

    /// <summary>Whether <c>--stream-stats</c> was given: a scripted run prints the streamed world's residency, mesh and far-view counts and timings on a line of their own (B07). They are left out otherwise, so the compared output of a run does not hold them.</summary>
    public bool StreamStats { get; init; }

    /// <summary>Whether <c>--no-settle</c> was given: a scripted run streams the world as a live one does (a few chunks and tiles a frame, the far land standing in), and does not wait for everything to be in place before a picture (B07, a test aid for the live path).</summary>
    public bool NoSettle { get; init; }

    /// <summary>
    /// What <c>--gl-shaders [on|off]</c> said (B17a, B17b): every chunk pass drawn through the game's own GLSL program on MonoGame's OpenGL context (on), or through MonoGame's effects (off); <see langword="null"/> leaves the saved
    /// setting (on for a new game). Either way the effects draw when the context cannot run the program (the log says why).
    /// </summary>
    public bool? GlShaders { get; init; }

    /// <summary>What <c>--sun-follows-hour [on|off]</c> said (B17c), or <see langword="null"/> for the saved setting (on for a new game).</summary>
    public bool? SunFollowsHour { get; init; }

    /// <summary>What <c>--climate-colours [on|off]</c> said (B17c), or <see langword="null"/> for the saved setting.</summary>
    public bool? ClimateColours { get; init; }

    /// <summary>What <c>--water-shader [on|off]</c> said (B17c), or <see langword="null"/> for the saved setting.</summary>
    public bool? WaterShader { get; init; }

    /// <summary>What <c>--height-fog [on|off]</c> said (B17c), or <see langword="null"/> for the saved setting.</summary>
    public bool? HeightFog { get; init; }

    /// <summary>What <c>--far-light [on|off]</c> said (B17c), or <see langword="null"/> for the saved setting.</summary>
    public bool? FarLight { get; init; }

    /// <summary>The west-north corner (x, z) of the plot <c>--own-plot</c> gives the player at the start (Y09, a dev aid, allowed only with <c>--dev</c>), or <see langword="null"/>.</summary>
    public (int X, int Z)? OwnPlot { get; init; }

    /// <summary>The column (x, z) <c>--mark-plot</c> uses the stake on at the start (Y10, a dev aid, allowed only with <c>--dev</c>), or <see langword="null"/>.</summary>
    public (int X, int Z)? MarkPlot { get; init; }

    /// <summary>Whether <c>--lodging</c> was given (Y05, a dev aid, allowed only with <c>--dev</c>): the player starts with lodging, so the inn's bed can be slept at.</summary>
    public bool Lodging { get; init; }

    /// <summary>
    /// Whether a save of another content bundle is refused (<c>--strict-save</c>, or <c>--playtest</c>, X01). Off, a <c>--load</c> across bundles keeps the progress where its ids still
    /// exist and logs what was dropped. A playtest is strict because its recall check needs the bundle frozen between the sessions (D-game-10).
    /// </summary>
    public bool StrictSave { get; init; }

    /// <summary>Whether the run is the next-day recall of a playtest (<c>--playtest --load</c>): it runs the recall check and saves nothing.</summary>
    public bool IsPlaytestRecall => Playtest && Check == CheckKind.Recall;

    /// <summary>The save file of the world this run plays when it was started from the title screen (<c>world.save</c> in <see cref="WorldFolder"/>), or <see langword="null"/>.</summary>
    public string? WorldSavePath => WorldFolder is null ? null : Path.Combine(WorldFolder, Core.Worlds.WorldFiles.SaveFileName);

    /// <summary>The settings the command line fixed for this run, each over the settings file's value (a flag wins for the run).</summary>
    public LaunchSettings ToLaunchSettings() => new(IsScreenshotRun, SfxVolume, AmbientVolume, TextScale, Quality, UnderwaterBlur, ViewEffects, NeedsRate, RelaxedNeeds, ViewDistance, FieldOfView, MouseSensitivity, InvertY, VoiceVolume, UiVolume, WeatherVolume, PassOpen, Grass, Workers, FarDistance, FarDetail, FarTrees, FarTextures, FarExact, GlShaders, SunFollowsHour, ClimateColours, WaterShader, HeightFog, FarLight, Msaa, Font);

    /// <summary>The options of a playtest's world chosen on the title (Q05), with the check the playtest implies: the pre-check for a new world, the recall check for a saved one. Any other run is unchanged.</summary>
    /// <param name="loadsASave">Whether the world has a save to load.</param>
    public LaunchOptions WithPlaytestCheck(bool loadsASave) => Playtest ? this with { Check = loadsASave ? CheckKind.Recall : CheckKind.Pre } : this;

    /// <summary>
    /// Whether the run has an automation flag (Q05): one that starts the run as a script or a battery and so has no use for the title screen: <c>--no-title</c>, a session (<c>--session</c>, <c>--skip-to-session</c>), a check battery (<c>--check</c>),
    /// the pregeneration (<c>--pregen</c>), a session folder (<c>--session-dir</c>) and <c>--debug-crash-after</c>. A run with none of them, and not scripted (<c>--screenshot</c>), is a person starting the game and gets the title.
    /// </summary>
    public bool HasAutomationFlag =>
        NoTitle || Session is not null || SkipToSession is not null || CheckGiven || Pregen is not null || SessionDir is not null || DebugCrashAfter is not null;

    /// <summary>
    /// The options without the ones that start a world in a way of its own (the seed, the world, the terrain, a save, a session and the like), for a world chosen on the title screen after Main menu (Q01): the world comes from the title, so a save to load, a seed, a session, a
    /// check battery and the like of the run's first world must not start it again. The settings flags (volume, quality, text size and the rest) stay: they are for the whole run.
    /// </summary>
    public LaunchOptions WithoutStartFlags() => this with
    {
        Seed = DefaultSeed,
        SeedGiven = false,
        World = WorldChoice.Streamed,
        WorldGiven = false,
        Terrain = null,
        LoadPath = null,
        SavePath = null,
        Session = null,
        SkipToSession = null,
        Check = null,
        CheckGiven = false,
        StrictSave = Playtest, // a playtest keeps its frozen bundle; its pre-check or recall check comes back with WithPlaytestCheck
        Pregen = null,
        SessionDir = null,
        OwnPlot = null,
        MarkPlot = null,
        Lodging = false,
        SetNeeds = [],
        NeedsOff = false,
        AssumeKnown = [],
        DebugCrashAfter = null,
        Title = false,
        TitlePage = null,
        TitleName = null,
        TitleSeed = null,
        TitlePlayer = null,
        PlayerName = null,
        TitleTerrain = null,
        WorldFolder = null,
    };

    /// <summary>
    /// Whether the run opens on the title screen before any world is built (Q01, Q05): <c>--title</c> (or <c>--title-page</c>) asks for it, and every run a person starts opens it, with or without a seed, a world, a terrain, a save, <c>--playtest</c>, <c>--dev</c> or a
    /// settings flag. Only automation skips it: a scripted run (<c>--screenshot</c>), a run with an automation flag (<see cref="HasAutomationFlag"/>) and <c>--no-title</c>.
    /// </summary>
    public bool ShowsTitle => Title || (!IsScreenshotRun && !HasAutomationFlag);

    /// <summary>Whether the run is the scripted screenshot run.</summary>
    public bool IsScreenshotRun => ScreenshotPath is not null;

    /// <summary>Whether the script has steps of the title (<c>--title-do</c>, <c>--title-select</c>) or a <c>--main-menu</c>, so the run goes between the title and its worlds and each world takes only its own steps (Q04).</summary>
    public bool HasTitleSteps => Script.Any(static step => step.Kind is ScriptStepKind.Title or ScriptStepKind.MainMenu);

    /// <summary>The place after the steps of the world that starts at <paramref name="from"/>: after the next <c>--main-menu</c>, or the script's end (Q04).</summary>
    /// <param name="from">The place of the world's first step.</param>
    public int SegmentEnd(int from)
    {
        for (var i = Math.Max(0, from); i < Script.Count; i++)
        {
            if (Script[i].Kind == ScriptStepKind.MainMenu)
            {
                return i + 1;
            }
        }

        return Script.Count;
    }

    /// <summary>The options of the world whose steps start at <paramref name="from"/>: the script is its own steps only, up to and with the <c>--main-menu</c> that ends it (Q04).</summary>
    /// <param name="from">The place of the world's first step.</param>
    public LaunchOptions ForWorldAt(int from) => this with { Script = [.. Script.Skip(from).Take(SegmentEnd(from) - from)] };

    /// <summary>
    /// Whether the game starts in borderless full screen at the display's size: an interactive run does, unless <c>--size</c> asks for a window; a scripted run
    /// keeps its window so its pictures have a fixed size. F11 switches between the two while the game runs.
    /// </summary>
    public bool StartsFullScreen => !IsScreenshotRun && WindowWidth is null;

    /// <summary>
    /// The clock the turn worker times its turns with (the latency the dialogue's developer note shows). A scripted run gives none, so its
    /// turns report zero and its pictures do not move with the machine (T8); the play gives the real monotonic clock.
    /// </summary>
    public Func<double>? TurnClock => IsScreenshotRun && Script.Count > 0 ? null : MonotonicClock.Milliseconds;

    /// <summary>The options the sound side's start-up reads (<see cref="SoundSetup"/>).</summary>
    public SoundOptions Sound => new(IsScreenshotRun, NoSounds, SfxVolume, AmbientVolume, VoiceVolume, UiVolume, WeatherVolume);

    /// <summary>Whether the script has a spoken step (<c>--speak</c> or <c>--wav</c>): it needs Vosk, and Kokoro for <c>--speak</c>.</summary>
    public bool HasSpokenSteps => Script.Any(static step => step.Kind is ScriptStepKind.Speak or ScriptStepKind.Wav);

    /// <summary>
    /// Whether the run loads the speech models: an interactive run does, unless <c>--no-speech</c>; a scripted run does only when it speaks
    /// (<c>--speak</c>, <c>--wav</c>) or checks the microphone (<c>--mic-check</c>).
    /// </summary>
    public bool NeedsSpeech => !NoSpeech && (!IsScreenshotRun || HasSpokenSteps || MicCheck == MicCheckMode.Force);

    /// <summary>Whether the run records from the real microphone (an interactive run that loads speech).</summary>
    public bool UsesMicrophone => NeedsSpeech && !IsScreenshotRun;

    /// <summary>
    /// Whether the mic check screen is shown at the start (D-game-9): <c>--mic-check</c> always (it needs the speech models), <c>--no-mic-check</c>
    /// never, otherwise in an interactive run that loads speech and in no scripted run.
    /// </summary>
    public bool ShowsMicCheck => MicCheck switch
    {
        MicCheckMode.Force => !NoSpeech,
        MicCheckMode.Skip => false,
        _ => NeedsSpeech && !IsScreenshotRun,
    };

}
