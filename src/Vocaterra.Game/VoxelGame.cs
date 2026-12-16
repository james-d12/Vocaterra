using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Vocaterra.Game.Core.Activities;
using Vocaterra.Game.Core.Dialogue;
using Vocaterra.Game.Core.Diary;
using Vocaterra.Game.Core.Event;
using Vocaterra.Game.Core.Input;
using Vocaterra.Game.Core.Items;
using Vocaterra.Game.Core.Items.Crafting;
using Vocaterra.Game.Core.Items.Creative;
using Vocaterra.Game.Core.Language.Book;
using Vocaterra.Game.Core.Language.Checks;
using Vocaterra.Game.Core.Language.Learner;
using Vocaterra.Game.Core.Language.Lessons;
using Vocaterra.Game.Core.Language.Speech;
using Vocaterra.Game.Core.Language.Speech.Download;
using Vocaterra.Game.Core.Language.Words;
using Vocaterra.Game.Core.Menu;
using Vocaterra.Game.Core.Navigation;
using Vocaterra.Game.Core.Needs;
using Vocaterra.Game.Core.Reporting;
using Vocaterra.Game.Core.Save;
using Vocaterra.Game.Core.Screens;
using Vocaterra.Game.Core.Scripted;
using Vocaterra.Game.Core.Session;
using Vocaterra.Game.Core.Simulation;
using Vocaterra.Game.Core.Sound;
using Vocaterra.Game.Core.Tip;
using Vocaterra.Game.Core.Voxel;
using Vocaterra.Game.Core.Water;
using Vocaterra.Game.Core.World;
using Vocaterra.Game.Core.World.Layout;
using Vocaterra.Game.Diagnostics;
using Vocaterra.Game.Flow;
using Vocaterra.Game.Graphics;
using Vocaterra.Game.Graphics.Blocks;
using Vocaterra.Game.Graphics.Camera;
using Vocaterra.Game.Graphics.Figures;
using Vocaterra.Game.Input;
using Vocaterra.Game.Scripted;
using Vocaterra.Game.Sound;
using Vocaterra.Game.Startup;
using Vocaterra.Game.UI.Checks;
using Vocaterra.Game.UI.Common;
using Vocaterra.Game.UI.Dialogue;
using Vocaterra.Game.UI.Hud;
using Vocaterra.Game.UI.Inventory;
using Vocaterra.Game.UI.Lesson;
using Vocaterra.Game.UI.Menu;
using Vocaterra.Game.UI.Report;

namespace Vocaterra.Game;

/// <summary>
/// The engine host of the 3D first-person scene, the prototype's only world (S2 to S4), and the composition root of the front-end (R16): the
/// constructor makes the components and wires them, and MonoGame's loop calls them in the frame's order. <see cref="Update"/> turns the real clock
/// into whole ticks, reads the input (<see cref="InputDevices"/>: the report panel, the global keys, the top screen of the
/// <see cref="ScreenStack"/> or the world's keys, then <see cref="WorldInput"/>), applies the finished turns (<see cref="TurnPresenter"/>) and
/// steps the world (<see cref="WorldStepper"/> and its tick observers); <see cref="Draw"/> places the <see cref="PlayerCamera"/> and draws through
/// the <see cref="SceneDrawer"/>. The rules live in <c>Vocaterra.Game.Core</c> and in the components under <c>Screens/</c>, <c>Flow/</c>,
/// <c>Frame/</c>, <c>Input/</c>, <c>Persistence/</c>, <c>Reporting/</c> and <c>Scripted/</c>.
/// </summary>
/// <remarks>
/// <para>
/// <b>What works in 3D.</b> Walking (WASD or the arrows, Space to jump), mouse look in relative mode (Esc lets the mouse go, a click takes it
/// again), gathering by holding the left button on a trunk or a berry bush, placing with the right button, the hotbar, the inventory (I, or E
/// when the crosshair is not on an NPC), the journal (J), the debug overlay (F3), toasts, the NPC figures with their names, the beacon column
/// and its edge arrow, and the NPCs: aim the crosshair at the guide, the shopkeeper, the mayor or one of the village's four and press E (or T to type, V to talk) to open
/// the panel, which shows the NPC's name. The guide's answers point the beacon at the named noun's nearest block; "¿qué es esto?" names the block
/// under the crosshair; the shopkeeper hands over a bottle that the left button fills at the river; the mayor points the beacon at the river.
/// The panel takes the keyboard and frees the mouse while it is open. The sign reads <c>Tienda / Río</c>.
/// </para>
/// <para>
/// <b>Script steps.</b> <c>--look</c>, <c>--walk-to</c>, <c>--interact</c>, <c>--place</c>, <c>--select</c>, <c>--craft</c>, <c>--talk</c> (walk to an NPC and
/// open the panel), <c>--say</c> (type and send a line; the scripted run waits for each reply), <c>--leave</c>, <c>--shot</c>, then <c>--beacon</c>,
/// <c>--journal</c>, <c>--inventory</c> and <c>--crafting</c> at the end (<see cref="ScenarioScript"/>).
/// </para>
/// </remarks>
public sealed partial class VoxelGame : IDisposable
{
    private const int StartWidth = 1280;
    private const int StartHeight = 720;

    /// <summary>The save file F6 writes when the run has no <c>--save</c> file.</summary>
    private const string DefaultSavePath = "vocaterra.save.json";

    private readonly LaunchOptions _options;
    private readonly VoxelSession _session;
    private readonly Scene _scene;
    private readonly SaveService _saves;
    private readonly VoxelSimulation _sim;
    private readonly IGameHost _host;
    private readonly TickAccumulator _accumulator = new(VoxelSimulation.TicksPerSecond);
    private readonly FrameStats _stats = new();
    private readonly IFrameClock _clock;
    private readonly LookControl _look = new();
    private readonly ViewModeState _viewMode = new();
    private readonly Func<int, int, int, bool> _isSolid;
    private readonly UiCanvas _canvas;
    private readonly PlayerCamera _camera;
    private readonly FigureDirector _figures;
    private readonly ArmPresenter _arm;
    private readonly BeaconDirector _beacon;
    private readonly EventPrinter _events;
    private readonly LiveVoxelInput _live = new();
    private readonly ScenarioScript? _scenario;
    private readonly InputFocus _focus = new();
    private readonly DialogueModel _dialogue;
    private readonly TurnPump _pump;
    private readonly ListenSession _listen;
    private readonly SoundFrontend _sound;
    private readonly ISoundOutput _soundOutput;
    private readonly SoundLogWriter? _soundLog;
    private readonly SoundFrame _soundFrame;
    private readonly SpeechActionRunner _actions;
    private readonly SupportFrontend _support;
    private readonly SessionEnding _ending = new();
    private readonly GuideGreeting _greeting;
    private readonly SessionEndingFlow _endingFlow;
    private readonly LessonFrontend _lesson;
    private readonly PlayerSettings _settings;
    private readonly MenuScreen _menu;
    private readonly SettingsPersistence? _settingsFile;
    private readonly ControlsPageCache _controlLines;
    private readonly NpcVoice _voice;
    private readonly MicCheckModel? _micCheck;
    private readonly MicCheckScreen _micScreen;
    private readonly SpeechModelsPanel? _speechModels; // the speech models' download (G03): the mic check offers it and the Speech tab shows it; null in a run that offers none
    private readonly InputDevices _devices;
    private readonly TextEditKeys _textEdits = new();
    private readonly OpenKeySwallow _swallow = new();
    private readonly BookModel _book = new();
    private readonly BookRecordings _recordings;
    private readonly BookSpeechControls _bookControls;
    private readonly BookScreen _bookScreen;
    private readonly DiaryModel _diary = new();
    private readonly DiaryScreen _diaryScreen;
    private readonly BedtimeOfferScreen _bedtimeOffer = new();
    private int _bedtimeOfferedDay;
    private readonly ToastQueue _toasts = new();
    private readonly InventoryScreen _inventory = new();
    private readonly FrameTimings _timings = new();
    private readonly WorldStepper _stepper;
    private readonly TurnPresenter _turns;
    private readonly VoxelDebugOverlay _debug = new();
    private readonly SceneDrawer _drawer;
    private bool _firstUpdateSeen;

    // The window's members, as the run's one window gives them (Q01: a world is played in the window the title screen opened).
    private GraphicsDevice GraphicsDevice => _host.GraphicsDevice;

    private GameWindow Window => _host.Window;

    private bool IsActive => _host.IsActive;

    private bool IsMouseVisible
    {
        set => _host.IsMouseVisible = value;
    }

    // The player left the world (the menu's Exit or Main menu, the playtest's end, a scripted run's end, or the window closed): the host ends it.
    private void Exit() => IsFinished = true;
    private NpcFigure? _aimed;
    private readonly WordCardQueue _cards = new();
    private readonly CraftingScreen _crafting = new();
    private readonly InventoryPanel _inventoryPanel;
    private readonly CraftingPanel _craftingPanel;
    private readonly CreativeScreen _creative;
    private readonly CreativePanel _creativePanel;
    private readonly StationScreen _station = new();
    private readonly StationPanel _stationPanel;
    private int _loadingFrames;
    private readonly ShotRequest _shots = new();
    private readonly ScriptedRunEnd _runEnd;
    private readonly CheckBattery _checks;
    private readonly SessionLog _log;

    // The report panel (S21, D-game-17): F8 pauses the world and the next frame is kept in memory (the picture the player saw); nothing is written
    // until Ctrl+Enter, and Esc keeps nothing. A scripted report (--report, --report-open) is typed and saved by the script's frame.
    private readonly ReportPanel _report = new();
    private readonly ReportScreen _reportScreen;
    private readonly DialogueScreen _dialogueScreen;
    private string _sessionDirectory = string.Empty;
    private bool _microphoneFound;

    // The playtest profile (S12): the post-check starts by itself or with F10, its save goes to the session folder, and the thank-you
    // screen waits for Esc. A screenshot waits for the wanted window size before it is taken (ScreenshotGate).
    private readonly bool _playtest;
    private readonly PlaytestFlow _playtestFlow;
    private readonly ScreenStack _screens;
    private readonly KeyBindings _globalKeys;
    private readonly KeyBindings _worldKeys;
    private readonly WorldInput _worldInput;

    // The autosave (X05, R04): the policy decides the frames; the file is the playtest's playtest.save, else autosave.save in the session folder.
    // A run with --no-autosave starts with it off (the menu's Autosave row switches it).
    private readonly AutosaveController? _autosave;
    private bool _showTips; // the first-time tips are drawn (an interactive run, or --tips; the menu's First-time tips row)

    /// <summary>
    /// Creates the 3D game for a started session (its simulation is the scene's), the built scene, the NPCs' voices (S9) and the builder of a fresh
    /// scene of the session's seed (a save is taken against it, S10).
    /// </summary>
    /// <param name="host">The window the world is played in.</param>
    /// <param name="options">The launch options.</param>
    /// <param name="session">The started session.</param>
    /// <param name="scene">The built scene.</param>
    /// <param name="voice">The NPCs voices.</param>
    /// <param name="layout">The scene's layout, whose places the ambient beds listen to (S25), or <see langword="null"/> (a run without one has no places).</param>
    /// <param name="savedSettings">The settings the global settings file holds (the volumes, the text size, the graphics and the mouse: the menu's settings), or <see langword="null"/> for the defaults; the command line's options override them for the run.</param>
    /// <param name="savedDialogue">The NPCs' conversation pages a loaded save holds (U08), or <see langword="null"/> for a new game.</param>
    /// <param name="settingsPath">The settings file the menu's settings page keeps its changes in (Q01), or <see langword="null"/> for none (a scripted run).</param>
    /// <param name="tabMemory">Where the settings page's last tab is kept while the game runs (Q06), or <see langword="null"/> for a menu that remembers it only for itself.</param>
    public VoxelGame(IGameHost host, LaunchOptions options, VoxelSession session, Scene scene, NpcVoice voice, SceneLayout? layout = null, SaveSettings? savedSettings = null, IReadOnlyList<DialoguePageSave>? savedDialogue = null, string? settingsPath = null, SettingsTabMemory? tabMemory = null, ISpeechModelDownloads? speechDownloads = null)
    {
        _host = host;
        _options = options;
        _showTips = options.ShowsTips;
        // The player's settings (the menu issue): the save's, or a new game's defaults (high quality, the text at its largest), then the command line's over them for this run.
        _settings = PlayerSettings.Resolve(savedSettings, options.ToLaunchSettings());
        _canvas = new UiCanvas(_settings.TextPercent, () => (GraphicsDevice.Viewport.Width, GraphicsDevice.Viewport.Height));
        _devices = new InputDevices(_canvas);
        _session = session;
        session.NeedsEnabled = !options.NeedsOff; // --needs off freezes the needs (N01, a test aid)
        session.RelaxedNeeds = _settings.RelaxedNeeds; // half the rates, a faint for a death (N05, design decision 17)
        session.NeedsRate = _settings.NeedsRate; // the drive rate (N09)
        session.PassCheat = _settings.PassCheat; // the pass cheat (B08b): on, the pass through the east ring opens at once
        _needsHud = new NeedsHud(session) { EffectsOn = _settings.ViewEffects };
        foreach (var (meter, value) in options.SetNeeds)
        {
            session.SetNeed(meter, value); // --set-need (N01, a test aid)
        }

        session.SleepOffered = !options.Playtest; // a playtest plays one session per run: its post-check follows the ending, and no sleep is offered (V12c)
        _scene = scene;
        _voice = voice;
        _sim = session.Simulation;
        ApplyFly(); // the fly cheat and its speed (the settings' Cheats group)
        _sim.BreakAll = _settings.BreakAll; // the break-all cheat: the gather button breaks any block but bedrock and the liquids
        _sim.CraftAnything = _settings.CraftAnything; // the craft-anything cheat (J01): the simulation refuses a give while it is off
        HoldTheClock(options);
        PlaceShowcase(options, scene);
        (_sound, _soundOutput, _soundLog) = SoundBootstrap.Create(options, session, _settings.Volumes, layout, scene.Places);
        _isSolid = (x, y, z) => _sim.Grid.IsSolid(x, y, z);
        // The book's speaker buttons (S20b): a row plays the recording the speech folder has for it (the files are read once, here).
        _recordings = new BookRecordings(SpeechLines.Enumerate(session.Bundle, session.Nouns, session.Phrases, session.Data.Npcs).Select(static l => l.LineId).Where(voice.HasRecording), session.Phrases);
        _bookControls = new BookSpeechControls(_book, new BookSpeaker(voice, _sound.Mixer), session, _recordings);
        _dialogue = new DialogueModel(_focus, session.OpeningLine, session.Data, session.Phrases, session.Locale, showVerdictNotes: options.Dev);
        _dialogue.RestorePages(savedDialogue); // U08: the panel scrolls back over the earlier sessions
        _soundFrame = new SoundFrame(_sound, voice, session, () => new PanelState(_inventory.IsOpen, _crafting.IsOpen, _book.IsOpen, (int)_book.Page, _dialogue.IsOpen));
        var microphone = options.UsesMicrophone ? MicrophoneCapture.TryOpen() : null;
        _listen = new ListenSession(new PushToTalkSpeechCapture(microphone) { Sounds = _sound.Mixer });
        _microphoneFound = microphone is not null;
        _pump = new TurnPump(session, _dialogue, CursorCell);
        _actions = new SpeechActionRunner(session, _dialogue, voice, CursorCell);
        _support = new SupportFrontend(session, _dialogue, _actions, Console.WriteLine);
        _events = new EventPrinter(session.Events, _support.LinesFor, Console.WriteLine);
        _beacon = new BeaconDirector(session, Console.WriteLine, Console.Error.WriteLine);
        _lesson = new LessonFrontend(session, _dialogue, Console.WriteLine) { OnNote = _toasts.Show };
        // ON02: no separate warm-up offer at Luna; deliberate practice happens in the journal and natural reuse happens in conversation.
        session.Deck.Enabled = false;
        _ending.MarkSeen(session); // a game loaded after its ending does not play it again
        _speechModels = speechDownloads is null ? null : new SpeechModelsPanel(speechDownloads, session.Locale);
        _micCheck = options.ShowsMicCheck ? new MicCheckModel(session.LogMicCheck, session.Locale, session.Data.Words.Greeting) : null;
        _playtest = options.Playtest;
        _debug.Visible = options.Dev; // U01: clean by default; --dev (or F3, not in a playtest) shows the overlay and the developer note
        _look.Set(scene.Spawn.Yaw, scene.Spawn.Pitch);
        _camera = new PlayerCamera(_sim, _look, _viewMode, _isSolid);
        var gear = new PlayerGear(_sim.Equipment); // one appearance for the avatar and the arm (I09)
        _figures = new FigureDirector(scene, _sim, _look, _dialogue, session.Data.Npcs, gear, session.Journey);
        _arm = new ArmPresenter(_sim, _isSolid, gear);
        _drawer = new SceneDrawer(options, session, _toasts, _figures.Figures, Console.WriteLine) { BlurLevel = () => UnderwaterBlurSettings.Effective(_settings.Blur, _needsHud.EffectsOn) }; // the accessibility switch forces the blur off (H11)
        _drawer.ApplyQuality(_settings.Quality, _settings.ViewDistance); // the preset the renderer starts with; the menu changes it during the run
        ApplyFarSettings(); // B07d: the far view's detail settings, before the renderer is made
        _drawer.ApplyWorkers(_settings.Workers); // B07d: the worker threads the pool starts with
        _drawer.ApplyGrass(_settings.Get(SettingId.Grass)); // the decorative grass's density (B18)
        _drawer.ApplyShaders(_settings.Shaders); // the game's own GLSL shaders for the chunks (B17b)
        if (options.Quality is not null)
        {
            ApplyPresetEffects(options); // a level on the command line sets the effects it turns on, as choosing it in the menu does, except what the command line itself fixed (B17c)
        }

        _drawer.ApplyEffects(GraphicsEffects.Of(_settings)); // the graphics effects of the Graphics group (B17c)
        _reportScreen = new ReportScreen(
            _report,
            session,
            options.ReportKind,
            options.ReportDir,
            () => _sessionDirectory,
            open => ReportStateBuilder.Build(session, (_look.YawSteps, _look.PitchSteps), open, _drawer.Preset.Name, _drawer.Colours?.Enabled ?? options.Greyscale, options.NoSpeech, _microphoneFound, options.UsesMicrophone),
            () => GraphicsDevice,
            _canvas,
            () => _drawer.View.Fonts.Get(FontProvider.NativeSize),
            _toasts,
            _sound,
            _textEdits,
            Console.WriteLine,
            Console.Error.WriteLine);
        _dialogueScreen = new DialogueScreen(
            _dialogue,
            session,
            voice,
            _actions,
            _lesson,
            _listen,
            _swallow,
            _textEdits,
            _sound,
            (x, y) => DialoguePanel.LayoutFor(_dialogue, _canvas.Width, _canvas.Height, _drawer.View.Fonts.Get(FontProvider.NativeSize), session, _drawer.View.LessonStep, _drawer.View.LessonOffer).LessonActionAt(x, y),
            (x, y) => DialoguePanel.LayoutFor(_dialogue, _canvas.Width, _canvas.Height, _drawer.View.Fonts.Get(FontProvider.NativeSize), session, _drawer.View.LessonStep, _drawer.View.LessonOffer).ActionAt(x, y),
            () => _aimed?.Name,
            options.IsScreenshotRun,
            Console.WriteLine)
        {
            SuggestionActionAt = (x, y) => DialoguePanel.LayoutFor(_dialogue, _canvas.Width, _canvas.Height, _drawer.View.Fonts.Get(FontProvider.NativeSize), session, _drawer.View.LessonStep, _drawer.View.LessonOffer).SuggestionActionAt(x, y),
        };
        var diarySpeaker = new BookSpeaker(voice, _sound.Mixer);
        _diaryScreen = new DiaryScreen(_diary, _focus, () => _dialogue.IsOpen || session.Lessons.Engaged, session: session, listen: _listen, speakLine: (lineId, slow) => _ = diarySpeaker.PlayLine(lineId, slow), swallow: _swallow, console: Console.WriteLine); // DY01, DY03: Diary tab hosted inside the journal
        _bookScreen = new BookScreen(
            _book,
            _bookControls,
            _focus,
            session,
            options.BookStart,
            options.BookVerb,
            options.BookDetailLines,
            scripted: options.IsScreenshotRun && options.Script.Count > 0,
            _toasts,
            _sound,
            () => new BookGeometry(_canvas.Width, _canvas.Height),
            () =>
            {
                if (_dialogue.IsOpen)
                {
                    _dialogueScreen.Close();
                }
            },
            Console.WriteLine,
            _diaryScreen);
        _dialogueScreen.OnPractisePhrase = phraseId =>
        {
            _dialogueScreen.Close();
            _bookScreen.Open();
            _book.Show(BookPage.Phrases, animate: false);
            _ = _bookScreen.StartPractice(phraseId);
        };
        // ON02: keep lesson recaps short and inside the conversation instead of closing chat to jump to the journal.
        _lesson.OnRecapDone = null;
        _controlLines = new ControlsPageCache(session.Locale, () => _drawer.View.Fonts.Get(FontProvider.NativeSize));
        var menuTabs = MenuRows.Tabs(_settings, _playtest ? null : TestingHooksNow(), _speechModels);
        _menu = new MenuScreen(
            menuTabs,
            new MenuMetrics(() => (_canvas.Width, _canvas.Height), () => _menu!.Rows, layout => _controlLines.For(layout), () => MenuTabBar.Widths(_drawer.View.Fonts.Get(FontProvider.NativeSize), session.Locale, menuTabs)),
            SaveAndExit,
            SaveAndMainMenu,
            tabMemory);
        if (options.SettingsTab is { } settingsTab)
        {
            _menu.SelectTab(settingsTab); // --settings-tab: the tab the page opens on (Q06)
        }

        _settings.Changed += ApplySetting;
        if (settingsPath is not null)
        {
            _settingsFile = new SettingsPersistence(settingsPath, _settings, static () => (long)MonotonicClock.Milliseconds(), Console.WriteLine); // Q01: a change in the menu is kept in the one settings file
        }
        _inventoryPanel = new InventoryPanel(_inventory, _focus, session, () => _book.IsOpen || _diary.IsOpen, (x, y) => new InventoryLayout(_canvas.Width, _canvas.Height, session.Simulation.Inventory.SlotCount, _needsHud is { Visible: true } hud ? hud.ListRows().Count : 0, session.Simulation.Equipment.Data.Shape).Hit(x, y, session.Simulation.Inventory.SlotCount)); // I02: clicks move items by hand; I04: the doll's cells too
        _craftingPanel = new CraftingPanel(
            _crafting,
            session,
            _sound,
            (x, y) => CraftingLayoutNow(session).RowAt(x, y),
            () => _book.IsOpen || _diary.IsOpen || _inventory.IsOpen || _dialogue.IsOpen,
            () =>
            {
                var layout = CraftingLayoutNow(session);
                return (layout.MaxScroll, layout.VisibleRows);
            });
        _creative = new CreativeScreen(new CreativeCatalogue(session.Data.Items, session.Nouns, session.Locale.NounSupport));
        _creativePanel = new CreativePanel(
            _creative,
            _sound,
            () => _sim.CraftAnything,
            OtherScreenOpenForCreative,
            item => _sim.Inventory.CanAdd(item, 1),
            (x, y) => CreativeLayoutNow().CellAt(x, y),
            () =>
            {
                var layout = CreativeLayoutNow();
                return (layout.MaxScroll, layout.VisibleRows);
            },
            _swallow);
        _stationPanel = new StationPanel(
            _station,
            session,
            new NpcInstructionAudio(voice, new BookSpeaker(voice, _sound.Mixer), _recordings),
            StationHitAt,
            () => _book.IsOpen || _diary.IsOpen || _inventory.IsOpen || _crafting.IsOpen || _dialogue.IsOpen);
        _stationPanel.Talk = new TeacherTalk(session, _listen, CursorCell); // W08: V, Space and W at the station talk to the teacher at her teaching prompt
        _pump.Talk = _stationPanel.Talk; // her turns are the station's, not the dialogue panel's
        _pump.Diary = _diaryScreen; // DY03: diary answers go to the diary screen, not the dialogue panel
        session.StationRequested += OpenStationFromOffer;
        session.DiaryPlanKept += toast => _toasts.Show(toast); // DY04: "¡Lo hiciste! Plantaste." toast when a diary plan is kept
        if (options.IsScreenshotRun)
        {
            _clock = new FixedFrameClock(VoxelSimulation.TicksPerSecond);
            if (options.Script.Count > 0)
            {
                var hooks = new ScenarioHooks(
                    npc => _dialogueScreen.Open(npc, null),
                    _dialogueScreen.Close,
                    _shots.Request,
                    () => _shots.Pending,
                    _dialogueScreen.RunLessonStep,
                    (text, keep) => _reportScreen.RequestScripted(text, keep, OpenScreenName()),
                    () => _report.Paused,
                    _bookScreen.PlayTarget,
                    _bookScreen.PractiseFromScript,
                    () =>
                    {
                        ClosePanels();
                        SleepNow("--sleep");
                    },
                    item =>
                    {
                        if (session.Simulation.Inventory.Count(item) < 1)
                        {
                            session.Simulation.GrantItems(item, 1); // a test aid: --eat gives the food the bag lacks
                        }

                        var result = session.EatItem(item);
                        var healed = session.Data.Needs.FoodOf(session.Data.Items.Get(item).Name) is { Healing: > 0 } ? $", health {session.Needs.Value(NeedMeter.Health):0.#}" : string.Empty; // a food that heals shows the health too (N07)
                        Console.WriteLine($"eat: {result} ({item}), hunger {session.Needs.Value(NeedMeter.Hunger):0.#}, thirst {session.Needs.Value(NeedMeter.Thirst):0.#}{healed}");
                    },
                    () => Console.WriteLine($"drink: {session.DrinkByHand()}, thirst {session.Needs.Value(NeedMeter.Thirst):0.#}"),
                    () => Console.WriteLine($"take-belongings: {session.TakeBelongings()}, chest {(session.Chest is { } chest ? $"{chest.Total} items at {chest.Cell.X},{chest.Cell.Y},{chest.Cell.Z}" : "gone")}"),
                    text =>
                    {
                        var parts = text.Split(' ');
                        session.SetNeed(Enum.Parse<NeedMeter>(parts[0], ignoreCase: true), double.Parse(parts[1], System.Globalization.CultureInfo.InvariantCulture));
                        Console.WriteLine($"need: {text}");
                    },
                    item =>
                    {
                        var notGiven = session.Simulation.GrantItems(item, 1); // a test aid (N07): --give puts one in the bag
                        Console.WriteLine(GiveLine.Text(session.Data.Items.Get(item).Name, notGiven, session.Simulation.Inventory.Count(item)));
                    },
                    ground =>
                    {
                        var result = session.PlantOn(ground); // a test aid (N08): --plant x,y,z is a right click on that ground block with the berry held
                        Console.WriteLine($"plant: {result} at {ground.X},{ground.Y},{ground.Z}, berries {session.Simulation.Inventory.Count(ItemId.Berry)}, planted {session.PlantedAlive}");
                    },
                    OpenStationFromScript,
                    ActAtStationFromScript,
                    () =>
                    {
                        _stationPanel.Help(); // --proc-help: H at the station
                        Console.WriteLine(StationLine("proc-help"));
                    },
                    StationSayFromScript,
                    (x, z, facing) =>
                    {
                        // A test aid (Y12): --place-camp x,z,facing is the camp kit's use on the ground of that column, the camp facing the side given
                        var ground = new BlockPos(x, Vocaterra.Game.Core.Land.CampPlan.GroundOf(session.Scene.Grid, x, z), z);
                        var hintsBefore = session.PeekHints().Count;
                        var result = session.UseCampKit(ground, facing);
                        var hints = string.Join(" | ", session.PeekHints().Skip(hintsBefore));
                        Console.WriteLine($"camp: {result} at {x},{z} facing {facing}{(session.Camp is { } camp ? $", fire {camp.Fire.X},{camp.Fire.Y},{camp.Fire.Z}, bed {camp.Bed.X},{camp.Bed.Y},{camp.Bed.Z}, wake {camp.Wake.X},{camp.Wake.Y},{camp.Wake.Z}" : string.Empty)}{(hints.Length > 0 ? $" ({hints})" : string.Empty)}");
                    },
                    item =>
                    {
                        // A test aid (I03a): --equip gives the item if the bag has none and wears it in the first slot that takes it; a refusal leaves it in the bag (I10b)
                        var equipment = session.Simulation.Equipment;
                        var result = session.Simulation.WearFromStart(item, out var slot);
                        var name = session.Data.Items.Get(item).Name;
                        Console.WriteLine(result == Vocaterra.Game.Core.Items.Gear.EquipResult.Done && slot is { } worn
                            ? $"equip: {name} worn in {equipment.Data.Groups[worn.Group].Id} {equipment.Data.Spec(worn).Name}"
                            : $"equip: {name} refused ({result})");
                    },
                    BodyWorldReady,
                    MainMenu: SaveAndMainMenu,
                    Wear: (item, amount) =>
                    {
                        // A test aid (I07): --wear item=n sets the item's wear (given first if none is carried or worn), clamped to its durability
                        var set = session.Simulation.SetWear(item, amount);
                        Console.WriteLine(set < 0 ? $"wear: {session.Data.Items.Get(item).Name} cannot wear out or has no room" : $"wear: {session.Data.Items.Get(item).Name} at {set}");
                    },
                    DiaryAnswer: line =>
                    {
                        if (!_book.IsOpen || _book.Page != BookPage.Diary)
                        {
                            _ = _bookScreen.OpenDiary(force: true);
                        }

                        return _diaryScreen.SubmitTyped(line);
                    });
                _scenario = new ScenarioScript(session, _look, _dialogue, options.Script, name => ScriptItemNames.Resolve(session.Nouns, session.Data.Items, name), hooks, Console.WriteLine, holdsCheckAnswers: options.Playtest);
            }
        }
        else
        {
            _clock = new RealFrameClock();
        }

        _stepper = new WorldStepper(
            session,
            _look,
            _scenario,
            _live,
            () => _micCheck is { IsActive: true },
            () => _dialogue.IsOpen,
            _craftingPanel,
            options.DebugCrashAfter,
            [
                _arm, // a placement swings the arm once (S15)
                new SoundTickObserver(_sound, session),
                _figures,
                _camera,
                new ObjectiveAnnouncer(session, _toasts, Console.WriteLine),
                new DelegateTickObserver(_ => voice.Update()),
                new WordCardPresenter(session, _cards, _sound, voice),
                new DelegateTickObserver(_ =>
                {
                    foreach (var hint in session.TakeHints())
                    {
                        _toasts.Show(hint);
                    }
                }),
            ],
            _inventoryPanel,
            _creativePanel);
        _turns = new TurnPresenter(_pump, _sound, voice, _dialogue, _micCheck, Console.WriteLine);

        _host.Window.Title = _playtest ? $"Vocaterra playtest (seed {options.Seed})" : $"Vocaterra 3D (seed {options.Seed})";
        Window.TextInput += OnTextInput;
        _saves = new SaveService(session, Console.WriteLine, _dialogue); // the menu's settings are the settings file's since Q01, not the save's
        _checks = new CheckBattery(
            session,
            () => _log,
            MonotonicClock.Milliseconds,
            _sound,
            voice,
            _listen,
            _swallow,
            options.Script,
            options.IsScreenshotRun,
            options.Playtest,
            new CheckBatteryHooks(_shots.Request, () => _shots.Pending, () => _micCheck is { IsActive: true }, index => _scenario?.SkipTo(index), Exit, EndPlaytest),
            Console.WriteLine);
        _micScreen = new MicCheckScreen(_micCheck, session, _listen, _sound, (check, x, y) => MicCheckLayer.LayoutFor(check, _canvas.Width, _canvas.Height, _drawer.View.Fonts.Get(FontProvider.NativeSize), session.Locale).ButtonAt(x, y), options.IsScreenshotRun, () => _scenario is { IsDone: false } || _checks.Screen is { IsDone: false }, Console.WriteLine, _speechModels);
        _playtestFlow = new PlaytestFlow(
            options.Playtest,
            options.IsPlaytestRecall,
            options.IsScreenshotRun,
            options.Script.Count,
            session,
            _checks,
            _saves,
            new PlaytestHooks(() => _scenario?.Index ?? 0, index => _scenario?.SkipTo(index), ClosePanels, DrainForSave),
            Console.WriteLine);
        _runEnd = new ScriptedRunEnd(options, session, _checks, _scenario, _dialogue, _micCheck, _shots, (_bookScreen.Open, _inventoryPanel.Open, _craftingPanel.Open), Exit, Console.WriteLine, (tick, message) => _log?.RunTruncated(tick, message), OpenMenuFromScript, OpenCreativeFromScript, () => _ = _bookScreen.OpenDiary(options.ShowDiaryEntries ? DiaryTab.Entries : DiaryTab.Today, force: true));
        _screens = new ScreenStack(
            [_menu, _micScreen, _checks, _bedtimeOffer, _dialogueScreen, _bookScreen, _inventoryPanel, _craftingPanel, _creativePanel, _stationPanel],
            [_menu, _checks, _micScreen, _bedtimeOffer, _dialogueScreen, _bookScreen, _inventoryPanel, _craftingPanel, _creativePanel, _stationPanel]);
        var openBook = new DelegateCommand(_bookScreen.Open); // J
        _worldInput = new WorldInput(_sim, _look, _live, new DelegateCommand(() => _session.EatSelected()), session.Data.Needs, cell => _session.PlantOn(cell), cell => _session.UseStake(cell), cell => _session.UseCampKit(cell));
        var commands = new GameCommands(
            ToggleView: new DelegateCommand(ToggleView),
            Save: new DelegateCommand(SaveNow),
            CycleTextSize: new DelegateCommand(CycleTextSize),
            ToggleFullScreen: new DelegateCommand(ToggleFullScreen),
            ToggleViewEffects: new DelegateCommand(ToggleViewEffects),
            EndPlaytest: new DelegateCommand(() => _playtestFlow.EndKey(WorldRunning)),
            ToggleDebug: new DelegateCommand(() => _dialogue.ShowVerdictNotes = _debug.Visible = !_debug.Visible),
            Listen: new DelegateCommand(() =>
            {
                _dialogueScreen.Open(_aimed!.Name, null);
                _dialogueScreen.BeginListening(GameKey.V);
            }),
            TypeTo: new DelegateCommand(() => _dialogueScreen.Open(_aimed!.Name, 't')),
            TalkTo: new DelegateCommand(() => _dialogueScreen.Open(_aimed!.Name, 'e')),
            NextTip: new DelegateCommand(() => _session.Tips.Dismiss()),
            OpenBook: openBook,
            OpenCrafting: new DelegateCommand(_craftingPanel.Open),
            OpenCraftAnything: new DelegateCommand(() => _creativePanel.Open()),
            OpenStation: new DelegateCommand(OpenStationAimed),
            OpenInventory: new DelegateCommand(_inventoryPanel.Open),
            OpenMenu: new DelegateCommand(() =>
            {
                if (_ending.Visible(_sim.Tick))
                {
                    _ending.Dismiss(); // Esc takes the closing card down first (S17); the next Esc opens the menu
                }
                else
                {
                    _menu.Open();
                }
            }),
            Sleep: new DelegateCommand(() => SleepNow("the player")),
            DrinkByHand: new DelegateCommand(() => _session.DrinkByHand()),
            TakeBelongings: new DelegateCommand(() => _session.TakeBelongings()));
        _globalKeys = KeyBindings.Global(commands, options.Playtest);
        _worldKeys = KeyBindings.World(commands, () => _aimed is not null, () => _session.Tips.Current is not null, () => CardOffersSleep, () => FireOffersSleep || FireNotTired, () => _session.AimedAtWater, () => _session.AimedAtChest, AimedAtStation, () => _sim.CraftAnything);
        // The session log (S11) is opened first, so the battery's start is in it; the battery's plan is the bundle's items in the seeded order of its kind.
        (_sessionDirectory, _log, _autosave) = SessionStart.Open(options, session, _micCheck is not null, _toasts, _playtestFlow, _saves, OnAppliedTurn, Console.WriteLine);
        if (options.Check is { } battery)
        {
            _checks.Begin(battery, options.IsScreenshotRun, 0);
        }

        _endingFlow = new SessionEndingFlow(_ending, session, voice, _log, Console.WriteLine);
        _greeting = new GuideGreeting(session, npc => _dialogueScreen.Open(npc, null), Console.WriteLine);

        CrashSource = new CrashSource(_sessionDirectory, options.ReportDir, session, _dialogue, _report, _autosave, _saves);
        _session.StartWorker(options.TurnClock, options.NeedsSpeech, UserFolders.Models);
    }


    /// <summary>The crash handler's view of the game: its state and the last-chance save (X05).</summary>
    public ICrashSource CrashSource { get; }

    /// <summary>The process exit code: 0 unless the screenshot could not be saved.</summary>
    public int ExitCode => _runEnd.ExitCode;

    /// <summary>Whether the world is over (the player chose Exit or Main menu, the run's script ended, or the playtest ended): the host calls <see cref="Unload"/> and goes on.</summary>
    public bool IsFinished { get; private set; }

    /// <summary>Whether the player chose Main menu (Q01): the world was saved and closed, and the program goes back to the title screen instead of ending.</summary>
    public bool ReturnToTitle { get; private set; }

    /// <summary>Loads what the drawing needs from the graphics device (the window is open): call it once, when the world starts.</summary>
    public void Load()
    {
        _devices.Start();
        if (_options.ThirdPerson)
        {
            _viewMode.Set(CameraMode.ThirdPerson);
        }

        _drawer.Load(GraphicsDevice, MakeView, LayerStack.Build(_debug, _lesson, _playtest));
        Console.WriteLine($"scene: {_scene.Name}, seed {_scene.Seed}, {_scene.TreeCount} trees, spawn {_scene.Spawn.Feet.X},{_scene.Spawn.Feet.Y},{_scene.Spawn.Feet.Z}, digest {WorldStateDigest.ComputeHex(_scene.Grid, _session.Simulation.StateHeader)[..16]}");
        _beacon.PlaceAtStart(_scene, _options.Beacon, loaded: _options.LoadPath is not null || _options.SkipToSession is not null); // a skipped game starts where a load would (V12c)
    }

    // The frame's view: what the layers draw from, the parts that stay for the run (the parts of each frame are set in Draw).
    private FrameView MakeView(Texture2D pixel, BlockAtlas atlas) => new()
    {
        Session = _session,
        Dialogue = _dialogue,
        Fonts = FontProvider.ForGame(_settings.Font),
        Pixel = pixel,
        Seed = _options.Seed,
        ControlLines = _controlLines,
        Book = _book,
        Diary = _diary,
        Recordings = _recordings,
        Toasts = _toasts,
        Inventory = _inventory,
        Crafting = _crafting,
        Creative = _creative,
        Station = _stationPanel,
        Voxel = _sim,
        Camera3D = _camera.Camera,
        Beacon = _beacon.Beacon,
        Figures = _figures.Figures,
        VoxelIcons = atlas,
        Objective = _session.Objective,
        Cards = _cards,
        MicCheck = _micCheck,
        Playtest = _playtest,
        Ending = _ending,
    };


    /// <summary>Ends the world: the end-of-run save, the session log, the sound and the streaming and every other thing it holds, so another world can start in the same process (Q01).</summary>
    public void Unload()
    {
        Window.TextInput -= OnTextInput;
        foreach (var line in _support.Summary())
        {
            Console.WriteLine(line);
        }

        foreach (var line in LearnerSummary.Lines(_session.Learner, _session.Lessons.Record, _session.Day, _session.StoredTime.UnixSeconds))
        {
            Console.WriteLine(line); // the learner's book at exit (S19): the nouns and verbs used, the lessons and their states
        }

        if (_options.SavePath is { } savePath)
        {
            DrainForSave();
            _ = _saves.Write(savePath, "at the end of the run");
        }

        _playtestFlow.SaveAtQuit();
        _settingsFile?.Close();

        if (_log is { } log)
        {
            log.End(_session, _sim.Tick); // the session's last line: the objective, the phrases and the time (S11)
            log.Dispose();
        }

        _session.StopWorker(); // the worker disposes the recognizer on its own thread
        _sound.Mixer.WriteSummary();
        _soundLog?.Dispose();
        _soundOutput.Dispose();
        _drawer.Dispose();
    }


    /// <summary>Closes the NPCs' voices (after <see cref="Unload"/>).</summary>
    public void Dispose() => _voice.Dispose();

}
