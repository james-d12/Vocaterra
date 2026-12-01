using System.Globalization;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Vocaterra.Game.Core.Activities;
using Vocaterra.Game.Core.Dialogue;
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
using Vocaterra.Game.Core.Npc;
using Vocaterra.Game.Core.Physics;
using Vocaterra.Game.Core.Reporting;
using Vocaterra.Game.Core.Save;
using Vocaterra.Game.Core.Screens;
using Vocaterra.Game.Core.Scripted;
using Vocaterra.Game.Core.Session;
using Vocaterra.Game.Core.Simulation;
using Vocaterra.Game.Core.Sound;
using Vocaterra.Game.Core.Stats;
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
using Vocaterra.Game.Graphics.Sky;
using Vocaterra.Game.Graphics.World;
using Vocaterra.Game.Input;
using Vocaterra.Game.Scripted;
using Vocaterra.Game.Sound;
using Vocaterra.Game.Startup;
using Vocaterra.Game.UI.Checks;
using Vocaterra.Game.UI.Common;
using Vocaterra.Game.UI.Crafting;
using Vocaterra.Game.UI.Creative;
using Vocaterra.Game.UI.Dialogue;
using Vocaterra.Game.UI.Hud;
using Vocaterra.Game.UI.Inventory;
using Vocaterra.Game.UI.Lesson;
using Vocaterra.Game.UI.Menu;
using Vocaterra.Game.UI.Overlays;
using Vocaterra.Game.UI.Report;
using Vocaterra.Game.UI.Station;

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
/// and its edge arrow, and the NPCs: aim the crosshair at the guide, the shopkeeper, the villager or one of the village's four and press E (or T to type, V to talk) to open
/// the panel, which shows the NPC's name. The guide's answers point the beacon at the named noun's nearest block; "¿qué es esto?" names the block
/// under the crosshair; the shopkeeper hands over a bottle that the left button fills at the river; the villager points the beacon at the river.
/// The panel takes the keyboard and frees the mouse while it is open. The sign reads <c>Tienda / Río</c>.
/// </para>
/// <para>
/// <b>Script steps.</b> <c>--look</c>, <c>--walk-to</c>, <c>--interact</c>, <c>--place</c>, <c>--select</c>, <c>--craft</c>, <c>--talk</c> (walk to an NPC and
/// open the panel), <c>--say</c> (type and send a line; the scripted run waits for each reply), <c>--leave</c>, <c>--shot</c>, then <c>--beacon</c>,
/// <c>--journal</c>, <c>--inventory</c> and <c>--crafting</c> at the end (<see cref="ScenarioScript"/>).
/// </para>
/// </remarks>
public sealed class VoxelGame : IDisposable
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
    private bool _aimedTipOffered;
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
        session.Deck.Enabled = !options.IsScreenshotRun && options.Script.Count == 0; // the guide offers the warm-up in play and the playtest; the scripted runs stay as recorded (X06)
        _ending.MarkSeen(session); // a game loaded after its ending does not play it again
        _speechModels = speechDownloads is null ? null : new SpeechModelsPanel(speechDownloads, session.Locale);
        _micCheck = options.ShowsMicCheck ? new MicCheckModel(session.LogMicCheck, session.Locale, session.Data.Words.Greeting) : null;
        _playtest = options.Playtest;
        _debug.Visible = options.Dev; // U01: clean by default; --dev (or F3, not in a playtest) shows the overlay and the developer note
        _look.Set(scene.Spawn.Yaw, scene.Spawn.Pitch);
        _camera = new PlayerCamera(_sim, _look, _viewMode, _isSolid);
        var gear = new PlayerGear(_sim.Equipment); // one appearance for the avatar and the arm (I09)
        _figures = new FigureDirector(scene, _sim, _look, _dialogue, session.Data.Npcs, gear);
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
            (x, y) => LessonLayer.LayoutFor(_drawer.View, _lesson)?.ActionAt(x, y),
            (x, y) => DialoguePanel.LayoutFor(_dialogue, _canvas.Width, _canvas.Height, _drawer.View.Fonts.Get(FontProvider.NativeSize), session).ActionAt(x, y),
            () => _aimed?.Name,
            options.IsScreenshotRun,
            Console.WriteLine);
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
            Console.WriteLine);
        _lesson.OnRecapDone = _bookScreen.ShowPhrases; // the lesson's recap ends on the journal's phrases page (S17)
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
        _inventoryPanel = new InventoryPanel(_inventory, _focus, session, () => _book.IsOpen, (x, y) => new InventoryLayout(_canvas.Width, _canvas.Height, session.Simulation.Inventory.SlotCount, _needsHud is { Visible: true } hud ? hud.ListRows().Count : 0, session.Simulation.Equipment.Data.Shape).Hit(x, y, session.Simulation.Inventory.SlotCount)); // I02: clicks move items by hand; I04: the doll's cells too
        _craftingPanel = new CraftingPanel(
            _crafting,
            session,
            _sound,
            (x, y) => CraftingLayoutNow(session).RowAt(x, y),
            () => _book.IsOpen || _inventory.IsOpen || _dialogue.IsOpen,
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
            () => _book.IsOpen || _inventory.IsOpen || _crafting.IsOpen || _dialogue.IsOpen);
        _stationPanel.Talk = new TeacherTalk(session, _listen, CursorCell); // W08: V, Space and W at the station talk to the teacher at her teaching prompt
        _pump.Talk = _stationPanel.Talk; // her turns are the station's, not the dialogue panel's
        session.StationRequested += OpenStationFromOffer;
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
        _runEnd = new ScriptedRunEnd(options, session, _checks, _scenario, _dialogue, _micCheck, _shots, (_bookScreen.Open, _inventoryPanel.Open, _craftingPanel.Open), Exit, Console.WriteLine, (tick, message) => _log?.RunTruncated(tick, message), OpenMenuFromScript, OpenCreativeFromScript);
        _screens = new ScreenStack(
            [_menu, _micScreen, _checks, _dialogueScreen, _bookScreen, _inventoryPanel, _craftingPanel, _creativePanel, _stationPanel],
            [_menu, _checks, _micScreen, _dialogueScreen, _bookScreen, _inventoryPanel, _craftingPanel, _creativePanel, _stationPanel]);
        var openBook = new DelegateCommand(_bookScreen.Open); // J and the book item (S20)
        _worldInput = new WorldInput(_sim, _look, _live, openBook, new DelegateCommand(() => _session.EatSelected()), session.Data.Needs, cell => _session.PlantOn(cell), cell => _session.UseStake(cell), cell => _session.UseCampKit(cell));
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
        _worldKeys = KeyBindings.World(commands, () => _aimed is not null, () => _session.Tips.Current is not null, AimedAtWorkbench, () => CardOffersSleep, () => FireOffersSleep || FireNotTired, () => _session.AimedAtWater, () => _session.AimedAtChest, AimedAtStation, () => _sim.CraftAnything);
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

    // Closes the dialogue, the book, the inventory and the crafting panel, whichever is open (the playtest's post-check takes the screen, S12).
    // The developer's showcase (K04, --showcase building): the oak pieces written through the grid before the first frame, from the given column or a few blocks east of the spawn.
    private void PlaceShowcase(LaunchOptions options, Scene scene)
    {
        if (options.Showcase != BuildingShowcase.Name)
        {
            return;
        }

        var (x, z) = options.ShowcaseAt ?? (scene.Spawn.Feet.X + 6, scene.Spawn.Feet.Z - 12);
        var floor = BuildingShowcase.Place(_sim.Grid, _sim.Grid.HighestBlock, x, z);
        Console.WriteLine($"showcase: {BuildingShowcase.Name}, the row starts at {x},{floor + 1},{z} and runs {BuildingShowcase.Width} blocks east");
    }

    // The held clock of the launch options (E02): --time holds the day clock at an hour, and --dusk, with no --time, at the dusk hour, so a screenshot run shows the hour it names. The clock's
    // held hour is part of the simulation's state (E01): a save written during such a run keeps it.
    private void HoldTheClock(LaunchOptions options)
    {
        if (options.WeatherId is { } weather)
        {
            _sim.ForceWeather(weather); // --weather holds the kind (E05); the program has checked the id against the bundle
        }

        if (options.TemperatureTenths is { } tenths)
        {
            _session.Temperature.HeldTenths = tenths; // --temperature holds the place's temperature (I06); derived each tick, never saved
        }

        if (options.TimeHour is { } hour)
        {
            _sim.FreezeClock(hour);
        }
        else if (options.Dusk)
        {
            _sim.FreezeClock(SkyLook.DuskHour);
        }
    }

    // The crafting panel's layout for the canvas and the rows as they are now, at the panel's scroll (the click and the keys use it, the layer draws the same).
    private CraftingLayout CraftingLayoutNow(VoxelSession session) =>
        new(_canvas.Width, _canvas.Height, CraftingScreen.Rows(session.Simulation, session.Recipes).Count, _crafting.Scroll);

    // The craft-anything screen's layout for the canvas and the matches as they are now, at the screen's scroll (the click and the keys use it, the layer draws the same).
    private CreativeLayout CreativeLayoutNow() => new(_canvas.Width, _canvas.Height, _creative.Matches.Count, _creative.Scroll);

    // The craft-anything screen does not open over the book, the inventory, the crafting or station panel, the dialogue, the menu, a check or the report (J01).
    private bool OtherScreenOpenForCreative() => (_screens.Top is { } top && !ReferenceEquals(top, _creativePanel)) || _dialogue.IsOpen || _report.IsOpen;

    // --craft-anything-open [query] (J01): opens the screen for a picture, or says why it did not.
    private void OpenCreativeFromScript()
    {
        if (!_sim.CraftAnything)
        {
            Console.WriteLine("craft-anything-open: the Craft anything cheat is off. Turn it on in the Gameplay tab, or set craftAnythingCheat to true in the settings file (--settings-file), and run again.");
            return;
        }

        if (!_creativePanel.Open(_options.CraftAnythingQuery))
        {
            Console.WriteLine("craft-anything-open: another panel is open, so the screen did not open.");
            return;
        }

        if (_options.CraftAnythingHover is { } hover)
        {
            _creative.Pinned = ScriptItemNames.Resolve(_session.Nouns, _session.Data.Items, hover);
        }

        Console.WriteLine($"craft-anything: open, query '{_creative.Query.Text}', {_creative.Matches.Count} of {_creative.Catalogue.All.Count} items");
    }

    private void ClosePanels()
    {
        if (_dialogue.IsOpen)
        {
            _dialogueScreen.Close();
        }

        if (_book.IsOpen)
        {
            _bookScreen.Close();
        }

        if (_inventory.IsOpen)
        {
            _inventoryPanel.Close();
        }

        if (_crafting.IsOpen)
        {
            _craftingPanel.Close();
        }

        if (_creative.IsOpen)
        {
            _creativePanel.Close();
        }

        if (_station.IsOpen)
        {
            _stationPanel.Close();
        }
    }

    // The world is on screen: no check battery and no mic check (the playtest's triggers and its end key need that).
    private bool WorldRunning => _checks.Screen is null && _micCheck is not { IsActive: true };

    // Why play is not active this frame (N01, design 9.2): the panels, the report, the check battery, the voice. The world's ticks go on under most of them, so the session is told.
    private PlayPause PlayPausesNow()
    {
        var pauses = PlayPause.None;
        if (_dialogue.IsOpen)
        {
            pauses |= PlayPause.Conversation;
            if (_session.Lessons.Active is not null)
            {
                pauses |= PlayPause.Lesson;
            }
        }

        pauses |= _bookScreen.IsOpen ? PlayPause.Book : PlayPause.None;
        pauses |= _inventoryPanel.IsOpen ? PlayPause.Inventory : PlayPause.None;
        pauses |= _craftingPanel.IsOpen ? PlayPause.Crafting : PlayPause.None;
        pauses |= _creative.IsOpen ? PlayPause.CraftAnything : PlayPause.None;
        pauses |= _stationPanel.IsOpen ? PlayPause.Station : PlayPause.None;
        pauses |= _report.Paused ? PlayPause.Report : PlayPause.None;
        pauses |= _menu.IsOpen || _micScreen.IsOpen ? PlayPause.Menu : PlayPause.None;
        pauses |= _checks.Screen is not null ? PlayPause.CheckBattery : PlayPause.None;
        pauses |= _listen.Listening ? PlayPause.SpeechRecording : PlayPause.None;
        pauses |= _session.PendingTurns > 0 ? PlayPause.SpeechProcessing : PlayPause.None;
        return pauses;
    }

    // The player is free for the sleep's offer (V12c): the world on screen, no screen, panel or report up, no voice recorded.
    private bool SleepFree => WorldRunning && _screens.Top is null && !_dialogue.IsOpen && !_listen.Listening && !_report.Paused;

    // A usable sleep place (today the player's own lit fire) offers the sleep: E sleeps there, after an NPC under the crosshair and the workbench (V12c).
    private bool FireOffersSleep => SleepOffer.AtFire(_session, SleepFree && _aimed is null && !AimedAtWorkbench());

    // Y05: at a bed that is not the player's yet, the prompt says a room must be asked for; E does nothing (SleepNow refuses, nothing is usable).
    private bool BedLocked => SleepOffer.AtLockedBed(_session, SleepFree && _aimed is null && !AimedAtWorkbench());

    // L01: at a sleep place and not tired, E says the player's line «No tengo sueño.» (text only) and sleeps nothing.
    private bool FireNotTired => SleepOffer.AtFireNotTired(_session, SleepFree && _aimed is null && !AimedAtWorkbench());

    // The session's closing card offers the sleep: Enter sleeps while it is up (V12c).
    private bool CardOffersSleep => SleepOffer.OnCard(_session, _ending.Visible(_sim.Tick), SleepFree);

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

    /// <summary>One frame of the world: the input, the ticks, the turns and the sound. Call it once a frame while <see cref="IsFinished"/> is false.</summary>
    /// <param name="gameTime">The frame's time.</param>
    public void Update(GameTime gameTime)
    {
        // MonoGame calls Update once before the first Draw, outside the frame loop; skip it so that a frame is one Update plus one Draw.
        if (!_firstUpdateSeen)
        {
            _firstUpdateSeen = true;
            _ = _clock.NextFrameSeconds();
            return;
        }

        var seconds = _clock.NextFrameSeconds();
        _stats.Record(seconds);
        if (_options.IsScreenshotRun)
        {
            _book.FinishTurn(); // a scripted screenshot waits for no leaf
        }
        else
        {
            _book.Advance(seconds); // the page turn runs on the frame clock (S28)
        }

        if (!_options.IsScreenshotRun)
        {
            ReadInput();
        }

        // The report panel pauses the world (S21): no turn is applied and no tick passes while it is open; the turns wait on the worker.
        if (!_report.Paused)
        {
            _turns.Apply();
            _stationPanel.PumpCue(); // the instruction the teacher was asked to play again comes after her own line (W08)
        }

        _log?.Pump(_session); // the replay records and the events of this frame (S11)
        _ = _support.Pump(SayAfterKeyWords); // the shopkeeper's question follows the key words he says (#36)
        _lesson.Pump(); // a lesson step's line goes on the panel (S16)
        _endingFlow.Update(); // the session's ending (S17): the guide's closing line, the card and the summary

        if (!_report.Paused)
        {
            _dialogueScreen.RunWatchdog(seconds); // a paused world does not time a turn out (S21)
        }

        ReloadSpeechIfInstalled();
        _micScreen.DriveScripted();
        _reportScreen.DriveScripted(); // a scripted report is typed and saved here, while its panel is up (S21)
        _playtestFlow.StartIfDue(atStepBoundary: _scenario is null || _scenario.AtStepBoundary, WorldRunning, _dialogue.IsOpen);
        _playtestFlow.SaveIfDue();

        AutosaveDue(); // the autosave at its safe points (X05)
        _settingsFile?.Pump(); // a settings change that has rested is written to the settings file (Q01)

        _checks.Drive();
        _session.PlayPauses = PlayPausesNow(); // the needs move only in active play (N01)
        _session.SprintHeld = _worldInput.SprintHeld; // sprint, if the needs allow it (N02)
        var steps = _accumulator.Advance(seconds);
        if (_checks.Screen is not null)
        {
            steps = 0; // the world does not run while the check battery is on (its time is not the game's)
        }

        if (_drawer.Streaming is { } streaming && !streaming.IsReadyAround(_camera.CurrentEye.X, _camera.CurrentEye.Y, _camera.CurrentEye.Z))
        {
            steps = 0; // a start or a jump: the world round the player is still being made, so the body waits for it (the frames go on and draw it filling in; B07)
        }

        steps = _report.Gate(steps); // no tick passes while the report panel is open (S21)
        for (var i = 0; i < steps && !_report.Paused; i++)
        {
            _stepper.Step(); // a script step may open the report panel: the rest of the ticks wait for it
        }

        PumpTalk(seconds);
        if (!_report.Paused)
        {
            if (_dialogue.PendingSpeech is not null)
            {
                _sound.Scripted.Begin(); // a scripted spoken line stands for a push-to-talk: the start beep, a silent window, the stop beep (S24)
            }

            _pump.Submit();
        }

        DriveCollapse(seconds); // the collapse of an exhausted player (N03)
        DriveNeedsHud(); // the stage lines and their sound (N05)
        _beacon.Sync();
        _greeting.Update(free: _scenario is null && WorldRunning && !_screens.FreesMouse && _session.PendingTurns == 0); // the guide greets the player who comes up to her (S17)

        _aimed = _figures.Aimed(_camera.CurrentEye);
        if (_aimed is not null && !_aimedTipOffered)
        {
            _aimedTipOffered = true;
            _session.Tips.Offer("aimed_npc"); // the first time the crosshair is on someone (S16)
        }

        _events.Print();

        _runEnd.AfterUpdate(); // a scripted run counts its settled frames and opens the panels asked for at its end

        _sound.Mixer.SetUnderwater(_drawer.UnderwaterAmount); // the beds go quieter and duller under water (H10)
        _soundFrame.Update(seconds);

        _beacon.ClearIfReached(_sim);
        if (_options.IsScreenshotRun && _session.Worker is { } scriptedWorker)
        {
            // A scripted run takes each turn on the frame after it is submitted (T9): the worker is waited for here, so whether it finished before the
            // next frame's collect (a matter of milliseconds against a frame of about 30) cannot move the tick the script goes on at.
            _ = scriptedWorker.WaitForOutcomes(ScriptedTurnWaitMilliseconds);
        }

    }

    // A scripted run waits this long for the worker at the end of a frame at most (a stuck worker must not hang a run); a turn never takes this long.
    private const int ScriptedTurnWaitMilliseconds = 60_000;

    /// <summary>Draws the world and its layers into the window.</summary>
    /// <param name="gameTime">The frame's time.</param>
    public void Draw(GameTime gameTime)
    {
        var view = _drawer.View;
        var viewport = GraphicsDevice.PresentationParameters;
        var width = viewport.BackBufferWidth;
        var height = viewport.BackBufferHeight;
        var (canvasWidth, canvasHeight) = _canvas.For(width, height); // the 2D layers are laid out on this canvas and magnified to the window (X08)
        view.ViewportWidth = canvasWidth;
        view.ViewportHeight = canvasHeight;
        var drawStart = MonotonicClock.Milliseconds();

        var alpha = (float)_accumulator.Alpha;
        var farPlane = _scene.Grid.IsStreamed ? VoxelRenderer.FarPlaneFor(_drawer.Preset.ViewDistance, _scene.Grid.Limits.SizeY) : VoxelRenderer.FarPlaneFor(_drawer.Preset.ViewDistance); // a tall streamed world's peaks stand a view distance across and the world's height up (B07)
        var eye = _camera.Place(alpha, width, height, farPlane, canvasWidth, canvasHeight);
        var shoulder = _camera.Shoulder;

        view.Eye = eye;
        view.Look = (_look.YawSteps, _look.PitchSteps);
        view.Fps = _stats.Fps;
        view.Aimed = _aimed;
        view.Check = _checks.Screen;
        view.ShowTips = _showTips;
        view.Greyscale = _drawer.Colours is { } colours ? colours.Enabled && !colours.AssumeAllKnown : _options.Greyscale; // the book's icons follow the world's colours
        view.Menu = _menu.IsOpen ? _menu : null;
        _camera.Camera.FieldOfView = (float)_settings.FieldOfView; // the menu's field of view
        view.Report = _report;
        view.Loading = _session.Worker!.IsReady ? null : LoadingLayer.Text(_session.Locale);
        _dialogue.SpeechUnavailable = _session.Worker.IsReady && !_session.Worker.CanHear;
        view.LoadingFrame = _loadingFrames++;
        var mouse = Mouse.GetState();
        view.Mouse = !_options.IsScreenshotRun && GraphicsDevice.Viewport.Bounds.Contains(mouse.Position) ? _canvas.ToCanvas(mouse.Position) : null;

        view.DebugOverlayBottom = _debug.PanelFor(view)?.Bottom ?? 0;
        view.LessonStripBox = LessonLayer.LayoutFor(view, _lesson) is { } lessonStrip ? lessonStrip.Box : null; // the cards keep clear of it (S22)
        var (headingStep, headingOffer) = _lesson.State();
        view.LessonHeading = headingStep is not null ? LessonStripLayout.HeadingParts(view.Session.Locale, headingStep) : headingOffer is not null ? LessonStripLayout.HeadingParts(view.Session.Locale, headingOffer) : null; // the panel's header (U02)
        view.SleepPrompt = FireOffersSleep && !_ending.Visible(_sim.Tick) ? SleepOffer.PromptText(_session) : null; // the fire's prompt; the card says it while it is up (V12c)
        view.PlotLine = _session.PlotHudLine(); // Y10: the plot's size and price, or "Your land", near it or with the stake in hand
        view.SleepPrompt ??= BedLocked && !_ending.Visible(_sim.Tick) ? SleepOffer.LockedBedText(_session) : null; // Y05: at the inn's bed before lodging, the bed says it is the inn's
        view.EndingSleep = CardOffersSleep ? SleepOffer.CardText(_session) : null;
        view.FadeAlpha = (float)_collapseFade;
        view.Needs = _needsHud;
        view.DeathScreen = _deathHold > 0 ? new DeathScreenView(_session.Data.Words.HudLine("hud.camp") ?? string.Empty, _session.Locale.Text("hud.camp"), _session.DeathLine ?? string.Empty) : null;
        view.SleepPrompt = DeathScreenLayer.HintWhileUp(view.DeathScreen, view.SleepPrompt); // Y14: the bed's prompt and the plot's line stood over the wake card's lines
        view.PlotLine = DeathScreenLayer.HintWhileUp(view.DeathScreen, view.PlotLine);
        view.Breath = BreathReading.Of(_sim); // the bubble meter (H04)

        var look = SkyLook.At(SkyLookInput.At(_sim.Atmosphere, _sim.Weather.Data.CloudAltitude)); // the day clock's hour, daylight and phase and the weather's channels for this frame (E02, E05)
        _drawer.Renderer.SetPlayerLight(_session.Data.Light, StatRules.Read(_sim.Stats, StatKeys.Light), eye); // I05b: the worn items' light, drawn at the player's eye at night and underground
        _drawer.DrawWorld(GraphicsDevice, _camera.Camera, _sim.Target?.Block, _beacon.Beacon.Target, _sim.Tick, shoulder ? _figures.Avatar() : null, shoulder ? null : _arm.Frame(eye, _drawer.Renderer.Lights, look), look, _camera.CurrentEye);
        _drawer.DrawLayers(width, height, canvasWidth, canvasHeight);
        _reportScreen.TakePictureIfRequested(); // F8's frame: the picture as the player saw it, before the report panel is drawn (the panel opens after this frame)

        var drawEnd = MonotonicClock.Milliseconds();
        _timings.Record(drawStart, drawEnd, _sim.Tick);
        _runEnd.AfterDraw(
            GraphicsDevice,
            width,
            height,
            new WindowSizes(_host.Graphics.PreferredBackBufferWidth, _host.Graphics.PreferredBackBufferHeight, Window.ClientBounds.Width, Window.ClientBounds.Height),
            _timings,
            _drawer.Renderer,
            _drawer.Preset,
            _drawer.Streaming,
            _drawer.PhaseTimes,
            _drawer.PhaseAllocations);
    }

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

    // The crosshair is on a crafting station: the workbench (the mesa), or a lit fire (N07: a stone of a burning ring, or the ground inside it). E opens the crafting panel there, as C does
    // anywhere, and comes before the sleep at the same fire (an unlit ring does nothing, as before).
    private bool AimedAtWorkbench() =>
        _sim.Target is { } hit && (hit.Id == BlockId.Table
            || (hit.Id == BlockId.FireRing && _session.Fires.StoneBurns(hit.Block))
            || (_session.Fires.Middles.Contains(hit.Adjacent) && _session.Fires.IsLit(hit.Adjacent)));

    // The crosshair is on a cell of a station's prop within reach (the oven), and the station has a procedure to do: E opens the station, after an NPC and before the workbench (W07, design 10.8).
    private bool AimedAtStation() => _sim.Target is { } hit && StationProps.At(_session.Scene, _session.Data.Stations, hit.Block) is { } station && _session.Data.Procedures.AtStation(station.Id).Count > 0;

    private void OpenStationAimed()
    {
        if (_sim.Target is { } hit && StationProps.At(_session.Scene, _session.Data.Stations, hit.Block) is { } station)
        {
            _ = _stationPanel.Open(station.Id, teacherPresent: true); // the teacher listens from the station (design 10.8, W08)
        }
    }

    // The accepted offer to bake (W08, start_procedure): the dialogue closes (the teacher's line is spoken after this, by the turn's presenter) and the station opens, with the teacher.
    private void OpenStationFromOffer(string stationId, string procedureId)
    {
        if (_dialogue.IsOpen)
        {
            _dialogueScreen.Close();
        }

        Console.WriteLine(_stationPanel.Open(stationId, teacherPresent: true) ? StationLine($"offer accepted, station {stationId} ({procedureId})") : $"offer accepted: station {stationId} did not open");
    }

    // --station-say <line>: a typed line to the teacher from the open station (W08).
    private bool StationSayFromScript(string line)
    {
        var sent = _station.IsOpen && _stationPanel.Talk is { } talk && talk.Say(line);
        Console.WriteLine($"station-say \"{line}\": {(sent ? "sent to the teacher" : "not sent")}");
        return sent;
    }

    // What the canvas's point is on the station overlay; the layout is the one the layer draws.
    private StationHit? StationHitAt(int x, int y)
    {
        var view = _stationPanel.View();
        return new StationLayout(_canvas.Width, _canvas.Height, view.Fixtures.Count, view.Targets.Count, view.Strip.Dots.Count, view.Verbs?.Verbs.Count ?? 0).HitAt(x, y, view.Held.Count, view.PageCount);
    }

    // --station <id>: opens the station and starts its first procedure, as E at the oven does (the teacher listens, W08).
    private bool OpenStationFromScript(string id)
    {
        var opened = _stationPanel.Open(id, teacherPresent: true);
        Console.WriteLine(opened ? StationLine("station " + id) : $"station {id}: not opened");
        return opened;
    }

    // --act use,on[,verb]: an act at the open station.
    private void ActAtStationFromScript(string value)
    {
        var parts = value.Split(',', StringSplitOptions.TrimEntries);
        if (!_station.IsOpen || parts.Length < 2)
        {
            Console.WriteLine($"act {value}: no station is open, or the act is not use,on[,verb]");
            return;
        }

        _stationPanel.Act(parts[0], parts[1], parts.Length > 2 ? parts[2] : string.Empty);
        Console.WriteLine(StationLine("act " + value));
    }

    // One line for the run's output: what the station shows after a scripted step.
    private string StationLine(string what)
    {
        var view = _stationPanel.View();
        return $"{what}: {view.State}, notice {view.Notice}, step {view.Strip.Dots.Count(static d => d.State == StripDotState.Done)}/{view.Strip.Dots.Count}, rung {view.Strip.Rung}, row {view.Strip.Row ?? "-"}, text {(view.Strip.ShowsText ? "shown" : "hidden")}, english {(view.Strip.ShowsEnglish ? "shown" : "hidden")}, highlight {string.Join('+', view.Held.Concat(view.Targets).Append(view.Hand).Where(static c => c.Highlight).Select(static c => c.Noun)) switch { "" => "none", var h => h }}";
    }

    // Keys and mouse, once per frame, for the interactive run. The device state becomes this frame's commands (LiveVoxelInput) and the look.
    private void ReadInput()
    {
        _swallow.Tick();
        var input = _devices.Read(); // the pointer is on the canvas the layers are laid out on (X08)
        var mouse = input.MouseState;

        // The report panel (S21) takes every key and click while it is open; nothing else in the game reads the input then. F8 opens it from anywhere.
        if (_report.IsOpen)
        {
            if (IsActive)
            {
                _reportScreen.HandleInput(input);
            }

            EndInput(input);
            return;
        }

        if (IsActive && input.Pressed(Keys.F8))
        {
            RequestReport();
            EndInput(input);
            return;
        }

        if (IsActive)
        {
            if (_playtestFlow.ShowsThankYou && input.Pressed(Keys.Escape))
            {
                Exit(); // the playtest's thank-you screen: Esc closes the game (Esc always works)
                _devices.CommitKeys(input);
                return;
            }

            _globalKeys.RunEvery(input); // F10, F5, F6, F9 and F3, wherever the player is
            var menuWasOpen = _menu.IsOpen;
            if (!_screens.HandleInput(input))
            {
                _ = _worldKeys.RunFirst(input); // no screen is open: the keys are the world's
            }

            if (menuWasOpen && !_menu.IsOpen && input.LeftDown)
            {
                _worldInput.HoldClickUntilRelease(); // the click on Resume does not gather
            }
        }

        var uiOpen = _screens.FreesMouse;
        if (IsActive && _book.IsOpen)
        {
            _bookScreen.HandleMouse(input); // the wheel scrolls the book, a click turns to a tab or presses a row's button (S20)
        }

        if (IsActive && _crafting.IsOpen && input.LeftClicked)
        {
            _craftingPanel.Click(input); // a row asks for one craft in the next tick
        }

        if (IsActive && _creative.IsOpen && input.LeftClicked)
        {
            _creativePanel.Click(input); // a cell gives one of its item (Shift: a full stack) in the next tick (J01)
        }

        if (IsActive && _inventory.IsOpen && (input.LeftClicked || input.RightClicked))
        {
            _inventoryPanel.Click(input); // a bag cell, the sort button or the trash cell: left, right or shift-click (I02)
        }

        if (IsActive && _station.IsOpen && input.LeftClicked)
        {
            _stationPanel.Click(input); // a cell, a target, a button or a verb of the station
        }

        if (IsActive && input.LeftClicked)
        {
            ClickOnScreens(mouse.X, mouse.Y);
        }

        _worldInput.MouseSensitivity = _settings.MouseSensitivity; // the menu's mouse settings
        _worldInput.InvertY = _settings.InvertY;
        IsMouseVisible = !_worldInput.Read(input, IsActive, uiOpen, _book.IsOpen, Window); // the pointer is hidden while the mouse is captured
        _devices.Commit(input);
    }

    // The effects a quality level turns on, written to the settings for each one the command line did not fix itself (B17c: the same as choosing the level in the menu).
    private void ApplyPresetEffects(LaunchOptions options)
    {
        var preset = GraphicsEffects.Of(_drawer.Preset);
        if (options.SunFollowsHour is null)
        {
            _settings.Set(SettingId.SunFollowsHour, preset.SunFollowsHour ? 1 : 0);
        }

        if (options.ClimateColours is null)
        {
            _settings.Set(SettingId.ClimateColours, preset.ClimateColours ? 1 : 0);
        }

        if (options.WaterShader is null)
        {
            _settings.Set(SettingId.WaterShader, preset.WaterShader ? 1 : 0);
        }

        if (options.HeightFog is null)
        {
            _settings.Set(SettingId.HeightFog, preset.HeightFog ? 1 : 0);
        }

        if (options.FarLight is null)
        {
            _settings.Set(SettingId.FarLight, preset.FarLight ? 1 : 0);
        }
    }

    // F5: the behind-the-shoulder view and back (S15).
    private void ToggleView()
    {
        var mode = _viewMode.Toggle();
        Console.WriteLine($"view: {(mode == CameraMode.ThirdPerson ? "behind the shoulder" : "first person")}");
    }

    // F11: borderless full screen at the display's size (how an interactive run starts) and a window (the --size one, else 1280x720), and back.
    private void ToggleFullScreen()
    {
        var full = !_host.Graphics.IsFullScreen;
        var (width, height) = full ? DisplaySize() : (_options.WindowWidth ?? StartWidth, _options.WindowHeight ?? StartHeight);
        _host.Graphics.PreferredBackBufferWidth = width;
        _host.Graphics.PreferredBackBufferHeight = height;
        _host.Graphics.IsFullScreen = full;
        _host.Graphics.ApplyChanges();
        Console.WriteLine($"display: {(full ? "full screen" : "window")} {width}x{height}");
    }

    // The size of the display the game starts on, for borderless full screen.
    private static (int Width, int Height) DisplaySize()
    {
        var mode = GraphicsAdapter.DefaultAdapter.CurrentDisplayMode;
        return (mode.Width, mode.Height);
    }

    // F9: the interface text size, 100, 125 and 150 percent (X08), the same setting as the menu's Font size; no other F9 binding, and a text box never reads it.
    private void CycleTextSize()
    {
        var spec = PlayerSettings.Spec(SettingId.TextSize);
        _settings.Set(SettingId.TextSize, _settings.Get(SettingId.TextSize) >= spec.Max ? spec.Min : _settings.Get(SettingId.TextSize) + 1);
    }

    // The far view's settings (B07d) from the player's settings, over the quality's preset.
    private void ApplyFarSettings() => _drawer.ApplyFar(_settings.Get(SettingId.FarDistance), _settings.Get(SettingId.FarDetail), _settings.Get(SettingId.FarTrees), _settings.Get(SettingId.FarTextures), _settings.Get(SettingId.FarExact));

    // What a changed setting does to the running game (the menu issue): each is applied at once, and the next save keeps it. The simulation hears only the needs' two.
    private void ApplySetting(SettingId id)
    {
        switch (id)
        {
            case SettingId.AmbientVolume or SettingId.WeatherVolume or SettingId.VoiceVolume or SettingId.SfxVolume or SettingId.UiVolume:
                _sound.Mixer.SetVolumes(_settings.Volumes);
                Console.WriteLine($"volume {id}: {_settings.Get(id)} percent");
                break;
            case SettingId.Quality or SettingId.ViewDistance:
                _drawer.ApplyQuality(_settings.Quality, _settings.ViewDistance);
                Console.WriteLine($"graphics quality: {_drawer.Preset.Name}, view distance {_drawer.Preset.ViewDistance} blocks");
                if (id == SettingId.Quality)
                {
                    _settings.Set(SettingId.Shaders, _drawer.Preset.Shaders ? 1 : 0); // a quality level sets the graphics toggles (D-game-34 item 43); each can be changed on its own after it
                    GraphicsEffects.Of(_drawer.Preset).WriteTo(_settings);
                }

                break;
            case SettingId.SunFollowsHour or SettingId.ClimateColours or SettingId.WaterShader or SettingId.HeightFog or SettingId.FarLight:
                _drawer.ApplyEffects(GraphicsEffects.Of(_settings));
                Console.WriteLine($"graphics effect {id}: {(_settings.Get(id) == 1 ? "on" : "off")}");
                break;
            case SettingId.Msaa:
                Console.WriteLine($"antialiasing: {_settings.Msaa} samples a pixel (read when the window opens: it takes effect at the next start)");
                break;
            case SettingId.Shaders:
                _drawer.ApplyShaders(_settings.Shaders);
                Console.WriteLine($"shaders: {(_settings.Shaders ? "on" : "off")}; the chunks are drawn {(_drawer.ShadersInUse ? "through the game's own GLSL program" : "with the effects")}");
                break;
            case SettingId.FarDistance or SettingId.FarDetail or SettingId.FarTrees or SettingId.FarTextures or SettingId.FarExact:
                ApplyFarSettings();
                Console.WriteLine($"far view: {(_drawer.Preset.FarRange > 0 ? $"to {_drawer.Preset.FarRange} blocks" : "off")}, detail {_settings.Get(SettingId.FarDetail)} percent, trees to level {_drawer.Preset.FarTreeLevels}, textured levels {_drawer.Preset.FarTexturedLevels}, real chunks to {_drawer.Preset.FarRealRadius} blocks");
                break;
            case SettingId.Workers:
                _drawer.ApplyWorkers(_settings.Workers);
                Console.WriteLine($"worker threads: {(_settings.Workers == 0 ? "auto" : _settings.Workers.ToString(System.Globalization.CultureInfo.InvariantCulture))}{(_drawer.Streaming is { } streaming ? $", {streaming.Pool.Workers} running" : string.Empty)}");
                break;
            case SettingId.Grass:
                _drawer.ApplyGrass(_settings.Get(SettingId.Grass));
                Console.WriteLine($"grass: {_settings.Get(SettingId.Grass)} percent");
                break;
            case SettingId.Font:
                _drawer.View.Fonts.Face = _settings.Font;
                Console.WriteLine($"font: {PlayerSettings.FontIds[_settings.Font]}");
                break;
            case SettingId.TextSize:
                _canvas.Set(_settings.TextPercent);
                Console.WriteLine($"text scale: {_canvas.TextPercent} percent (canvas {_canvas.Width} x {_canvas.Height})");
                break;
            case SettingId.Blur:
                Console.WriteLine($"underwater blur: {_settings.Blur.ToString().ToLowerInvariant()}");
                break;
            case SettingId.ViewEffects:
                _needsHud.EffectsOn = _settings.ViewEffects;
                Console.WriteLine($"view effects: {(_needsHud.EffectsOn ? "on" : "off")}");
                break;
            case SettingId.NeedsRate:
                _session.NeedsRate = _settings.NeedsRate;
                Console.WriteLine($"needs rate: {PlayerSettings.RateText(_session.NeedsRate)}");
                break;
            case SettingId.RelaxedNeeds:
                _session.RelaxedNeeds = _settings.RelaxedNeeds;
                Console.WriteLine($"relaxed needs: {(_session.RelaxedNeeds ? "on" : "off")}");
                break;
            case SettingId.PassCheat:
                _session.PassCheat = _settings.PassCheat;
                Console.WriteLine($"pass cheat: {(_settings.PassCheat ? "on" : "off")}; pass {(_session.Pass.IsOpen ? "open" : "closed")}");
                break;
            case SettingId.Fly:
            case SettingId.FlySpeed:
                ApplyFly();
                Console.WriteLine($"fly: {(_settings.Fly ? "on" : "off")} at {_settings.FlySpeed} blocks/s");
                break;
            case SettingId.BreakAll:
                _sim.BreakAll = _settings.BreakAll;
                Console.WriteLine($"break all: {(_settings.BreakAll ? "on" : "off")}");
                break;
            case SettingId.CraftAnything:
                _sim.CraftAnything = _settings.CraftAnything;
                if (!_settings.CraftAnything && _creative.IsOpen)
                {
                    _creativePanel.Close();
                }

                Console.WriteLine($"craft anything: {(_settings.CraftAnything ? "on" : "off")}");
                break;
            default:
                Console.WriteLine($"setting {id}: {_settings.Get(id)}"); // the mouse and the field of view are read each frame
                break;
        }
    }

    // The fly cheat: the simulation flies (no gravity; jump rises, the descend key sinks) at the slider's speed.
    // The speech models' download (G03): when the voice model arrives while the game runs and the recognizer was not loaded, the worker loads it now (no restart).
    private void ReloadSpeechIfInstalled()
    {
        if (_speechModels is { } models && _session.Worker is { } worker && models.TakeReloadRequest(worker.IsReady, worker.CanHear))
        {
            Console.WriteLine("speech models: the voice model is installed; loading the recogniser");
            worker.ReloadSpeech();
        }
    }

    private void ApplyFly()
    {
        _sim.Flying = _settings.Fly;
        _sim.FlySpeed = VoxelPhysics.FlySpeedOf(_settings.FlySpeed);
    }

    // The testing section of the settings page (never in a playtest): each row is a thin wrapper over something the game already had as a flag or a key, and none is saved.
    private TestingHooks TestingHooksNow() => new()
    {
        DebugOverlay = () => _debug.Visible,
        SetDebugOverlay = on =>
        {
            _dialogue.ShowVerdictNotes = _debug.Visible = on; // F3, --dev
            Console.WriteLine($"debug overlay: {(on ? "on" : "off")}");
        },
        NeedsRunning = () => _session.NeedsEnabled,
        SetNeedsRunning = on =>
        {
            _session.NeedsEnabled = on; // --needs on|off
            Console.WriteLine($"needs running: {(on ? "on" : "off")}");
        },
        NeedValue = meter => (int)Math.Round(_session.Needs.Value(meter)),
        SetNeed = (meter, value) =>
        {
            _session.SetNeed(meter, value); // --set-need
            Console.WriteLine($"need {meter.ToString().ToLowerInvariant()}: set to {value}");
        },
        RefillNeeds = () =>
        {
            foreach (var meter in Enum.GetValues<NeedMeter>())
            {
                _session.SetNeed(meter, PlayerNeeds.Full); // --set-need <meter>=100 for each; stamina stops at its maximum
            }

            Console.WriteLine("needs refilled");
        },
        SoundsOff = () => _sound.Mixer.SoundsOff,
        SetSoundsOff = on =>
        {
            _sound.Mixer.SoundsOff = on; // --no-sounds (the voices stay)
            Console.WriteLine($"sounds off: {(on ? "yes" : "no")}");
        },
        VoicesMuted = () => _voice.Muted,
        SetVoicesMuted = on =>
        {
            _voice.Muted = on; // --mute
            Console.WriteLine($"voices muted: {(on ? "yes" : "no")}");
        },
        ShoulderView = () => _viewMode.Mode == CameraMode.ThirdPerson,
        SetShoulderView = on => _viewMode.Set(on ? CameraMode.ThirdPerson : CameraMode.FirstPerson), // F5, --third-person
        TimeHeld = () => _sim.Clock.State.FrozenHour, // the held hour (--time, --dusk, the Time of day row or a scripted step); null while the clock runs
        SetTimeHeld = hour =>
        {
            if (hour is { } held)
            {
                _sim.FreezeClock(held); // the sky, the fog, the light, the arm and the sound follow the clock
            }
            else
            {
                _sim.UnfreezeClock(); // the clock runs on from its held hour
            }

            Console.WriteLine(hour is { } shown ? $"time of day: held at {shown:0.##}" : "time of day: running");
        },
        WeatherIds = [.. _sim.Weather.Data.Kinds.Select(static kind => kind.Id)],
        WeatherHeld = () => _sim.Weather.IsHeld ? _sim.Weather.Current.Id : null,
        SetWeatherHeld = id =>
        {
            if (id is { } kind)
            {
                _sim.ForceWeather(kind); // held: no transition, until Running
            }
            else
            {
                _sim.ReleaseWeather();
            }

            Console.WriteLine(id is { } shownKind ? $"weather: held at {shownKind}" : "weather: running");
        },
        Greyscale = () => _drawer.Colours?.Enabled ?? _options.Greyscale,
        SetGreyscale = on =>
        {
            if (_drawer.Colours is { } colours)
            {
                colours.Enabled = on; // --greyscale
            }

            Console.WriteLine($"greyscale: {(on ? "on" : "off")}");
        },
        AssumeAllKnown = () => _drawer.Colours?.AssumeAllKnown ?? false,
        SetAssumeAllKnown = on =>
        {
            if (_drawer.Colours is { } colours)
            {
                colours.AssumeAllKnown = on; // the view only: the learner's words stay as they are
            }

            Console.WriteLine($"every noun counts as known (view only): {(on ? "on" : "off")}");
        },
        TipsShown = () => _showTips,
        SetTipsShown = on =>
        {
            _showTips = on; // --tips
            Console.WriteLine($"first-time tips: {(on ? "shown" : "hidden")}");
        },
        Places = _scene.Points.Keys.Order(StringComparer.Ordinal).ToList(),
        BeaconPlace = () => _beacon.Beacon.Name,
        SetBeacon = place =>
        {
            if (place is null)
            {
                _beacon.Beacon.Clear(); // --beacon none
                Console.WriteLine("beacon: off");
            }
            else if (_beacon.Beacon.SetPoint(_scene, place, _scene.LabelOf(place)))
            {
                var at = _beacon.Beacon.Target!.Value;
                Console.WriteLine($"beacon: {place} at {at.X},{at.Y},{at.Z}"); // --beacon
            }
        },
        TeleportTo = place => TeleportToPoint(place),
        FullTypedCredit = () => _session.Credit.TypedUnits >= WordProgress.UnitsPerUse,
        SetFullTypedCredit = on =>
        {
            _session.SetCredit(_session.Credit with { TypedUnits = on ? WordProgress.UnitsPerUse : CreditRules.Default.TypedUnits }); // --typed-credit full|half
            Console.WriteLine($"typed credit: {(on ? "full" : "half")}");
        },
        AutosaveOn = () => _autosave is { Enabled: true },
        SetAutosaveOn = on =>
        {
            _autosave?.SetEnabled(on, _sim.Tick, _session.Events.Count); // --no-autosave
            Console.WriteLine($"autosave: {(on ? "on" : "off")}");
        },
        SaveNow = SaveNow,
    };

    // Whether the world round the body's eye is made (B07b): the streamed world's near zone after a start or a jump; a bounded world is always ready. The scripted steps after a teleport wait for it.
    private bool BodyWorldReady()
    {
        const double U = Vocaterra.Game.Core.Physics.VoxelPhysics.UnitsPerBlock;
        var body = _sim.Player;
        return _drawer.Streaming is not { } streaming || streaming.IsReadyAround((float)(body.EyeX / U), (float)(body.EyeY / U), (float)(body.EyeZ / U));
    }

    // The teleport of the menu: the player's feet go to the ground of a named point's column, as --teleport puts them.
    private void TeleportToPoint(string place)
    {
        var point = _scene.Point(place);
        if (GroundFinder.StandingAt(_sim.Grid, point.X, point.Z) is { } feet)
        {
            _sim.TeleportTo(feet);
            Console.WriteLine($"teleport {place}: standing at {feet.X},{feet.Y},{feet.Z}");
        }
        else
        {
            Console.WriteLine($"teleport {place}: no ground to stand on at {point.X},{point.Z}");
        }
    }

    // The menu's Exit: the game is saved as F6 saves it, then the window closes.
    private void SaveAndExit()
    {
        DrainForSave();
        var path = PlaytestEnd.ManualSavePath(_options.SavePath, _playtestFlow.ManualSaveFile, DefaultSavePath);
        _ = _saves.Write(path, "on Exit from the menu");
        Console.WriteLine($"menu: Exit: saved to {path}");
        Exit();
    }

    // The menu's Main menu (Q01): the game is saved as Exit saves it, then the window closes and the program goes back to the title screen, from which another world can start.
    private void SaveAndMainMenu()
    {
        DrainForSave();
        var path = PlaytestEnd.ManualSavePath(_options.SavePath, _playtestFlow.ManualSaveFile, DefaultSavePath);
        _ = _saves.Write(path, "on Main menu from the menu");
        Console.WriteLine($"menu: Main menu: saved to {path}");
        ReturnToTitle = true;
        Exit();
    }

    // --menu, --settings and --controls open the menu on that page once the script is done, scrolled down by --menu-scroll rows.
    private void OpenMenuFromScript(MenuPage page, int scroll)
    {
        switch (page)
        {
            case MenuPage.Settings:
                _menu.OpenSettings();
                break;
            case MenuPage.Controls:
                _menu.OpenControls();
                break;
            default:
                _menu.Open();
                break;
        }

        _menu.ScrollTo(scroll);
    }

    // ---- The bug and feature report (S21, D-game-17): local files only, nothing is sent. ----

    // F8: the game pauses. A recording in progress is dropped (the microphone is off), and the next frame is kept as the picture the player saw.
    private void RequestReport()
    {
        _dialogueScreen.CancelListening();
        if (_checks.Screen is { Listening: true })
        {
            _checks.CancelListening();
        }

        _micScreen.InterruptForReport(); // the same as a clip too short to hear: the check asks for another try, and nothing is sent

        _reportScreen.Request(OpenScreenName());
    }

    // What is open now, in the words the report's table uses.
    private string OpenScreenName() => _screens.OpenScreenName();

    // The input of a frame the panel or F8 took: the mouse is free, and the states are kept for the next frame's presses and clicks.
    private void EndInput(InputSnapshot input)
    {
        _worldInput.FreeMouse(Window);
        IsMouseVisible = true;
        _devices.Commit(input);
    }

    // The mouse went down at a point: a button of the mic check, or a button or choice of the panel.
    private void ClickOnScreens(int x, int y)
    {
        if (_micScreen.Active)
        {
            _micScreen.Click(x, y);
        }
        else if (_dialogue.IsOpen)
        {
            _dialogueScreen.Click(x, y);
        }
    }

    // The window's text event: the letters of the panel's text box. The key that opened the panel (T or E) is typed by the platform too, once.
    private void OnTextInput(object? sender, TextInputEventArgs args)
    {
        if (_report.IsOpen)
        {
            _reportScreen.Type(args.Character, InputDevices.AltHeld()); // the report's text box (S21): the control characters (Enter, Tab, Ctrl+Enter) are keys
            return;
        }

        if (_checks.TakesText)
        {
            _checks.Type(args.Character, InputDevices.AltHeld()); // the check's text box (S11)
            return;
        }

        if (_station.IsOpen && _stationPanel.Talk is { IsTyping: true } talk)
        {
            talk.Type(args.Character, InputDevices.AltHeld()); // the station's text box (W08)
            return;
        }

        if (_creative.IsOpen)
        {
            _creativePanel.Type(args.Character); // the craft-anything screen's search box (J01)
            return;
        }

        _dialogueScreen.Type(args.Character, InputDevices.AltHeld());
    }

    /// <summary>Closes the NPCs' voices (after <see cref="Unload"/>).</summary>
    public void Dispose() => _voice.Dispose();

    // The tile for "¿qué es esto?": the block under the crosshair (the scripted run has the same crosshair).
    private GuideCell? CursorCell() => _session.AimedCell;

    // The opening that waited for the key-word cards (the shopkeeper's «¿Qué necesitas?»): queued after the words he is saying, never over them (#36).
    private void SayAfterKeyWords(NpcOpening opening)
    {
        foreach (var line in opening.Lines)
        {
            _voice.Append(opening.Npc, line, slow: false);
        }
    }

    // Once per frame: the recording collects its samples and ends at its length cap (ListenSession); the mic check's meter falls back while
    // nothing is recorded.
    private void PumpTalk(double seconds)
    {
        if (_checks.Screen is not { Listening: true })
        {
            _micScreen.FeedWhileIdle(seconds);
        }

        _listen.Pump(seconds);
    }

    // A finished turn of the session: a check answer grades the battery's item (CheckBattery); any other turn goes to the session log.
    private void OnAppliedTurn(AppliedTurn applied)
    {
        if (!_checks.Graded(applied))
        {
            _log?.Turn(applied, _session);
        }
    }

    // The battery's hook for the playtest's end (S12): the playtest is made after the battery, so the hook reaches it through this method.
    private void EndPlaytest(CheckScreen check) => _playtestFlow.Ended(check);

    // The save file of F6 (S10): the --save file, in a playtest the session folder's playtest.save (S18), or vocaterra.save.json in the working folder.
    // A turn still thinking means "not now".
    private void SaveNow()
    {
        var path = PlaytestEnd.ManualSavePath(_options.SavePath, _playtestFlow.ManualSaveFile, DefaultSavePath);
        if (_saves.Write(path, "on F6"))
        {
            _toasts.Show(_session.Locale.Ui("gameSaved", ("session", _session.Day.ToString(CultureInfo.InvariantCulture))));
        }
        else
        {
            _toasts.Show(_session.Locale.Ui("saveLater"));
        }
    }

    // The autosave (X05) at its safe points: only at rest, with no dialogue open, no voice being recorded, no check battery, mic check or report panel.
    private void AutosaveDue() =>
        _autosave?.Run(_sim.Tick, _session.Events, atRest: _session.CanSave && !_dialogue.IsOpen && !_listen.Listening && WorldRunning && !_report.Paused);

    // The sleep at a bed or a lit fire (V12c), from E there, Enter on the closing card or the script's --sleep: the session's own save is restored into it as the next
    // play session (SaveGame.Sleep: the state a load of that save gives), so the session log ends the old session and starts the next as a quit and a load into the same
    // folder write them, the autosave writes the ending session (a load of it starts the session the sleep starts) and starts again as a load starts it, and the
    // front-end's own state goes back to a new run's: the closing card, the word cards not yet shown, the toasts waiting, the beacon of the start.
    private void SleepNow(string how)
    {
        if (!_session.CanSleep || _dialogue.IsOpen || _session.AtLockedBed) // Y05: a bed that is not the player's yet refuses the scripts' aid too, which sleeps from anywhere while a fire is lit
        {
            Console.WriteLine($"sleep: not now ({how}): {SleepRefusal()}");
            return;
        }

        // L01: the player sleeps when the sleep drive is below 75 (day 1: at its ending); the scripts' aids (--sleep, the scripted sleep step) sleep regardless of the drive.
        if (!_session.SleepWanted && how == "the player")
        {
            var line = SleepOffer.NotSleepyText(_session);
            _toasts.Show(line);
            Console.WriteLine($"sleep: not tired: {line}");
            return;
        }

        PassNight(how, collapse: false);
    }

    // The collapse (N03, design 9.5): 60 s of active play at the sleep drive's last stage, and the screen fades out (CollapseFadeSeconds), the player sleeps where they stand
    // (the night of SaveGame.Sleep, with the collapse's values) and the screen fades back in on the morning.
    private const double CollapseFadeSeconds = 1.5;
    private double _collapseFade; // 0 clear, 1 black
    private bool _collapsing;

    private int _deathsSeen;

    // The death screen (N05, design 9.7): the black holds for this long with «Estás en tu campamento.», its English and the cause line, then the world fades back in.
    private const double DeathHoldSeconds = 4;
    private double _deathHold;
    private readonly NeedsHud _needsHud;

    // The stage lines of the needs (N05): a worse stage shows its line above the hotbar once and plays its soft sound once.
    private void DriveNeedsHud()
    {
        _needsHud.Update(_sim.Tick);
        for (var sounds = _needsHud.TakeSounds(); sounds > 0; sounds--)
        {
            _ = _sound.Mixer.Play(SoundCue.NeedStage);
        }
    }

    // F7 (N05): the needs' effects on the view on or off; the icons and the lines stay. Kept in the save's settings.
    private void ToggleViewEffects()
    {
        _needsHud.EffectsOn = !_needsHud.EffectsOn;
        _toasts.Show(_session.Locale.Ui(_needsHud.EffectsOn ? "effectsOn" : "effectsOff"));
        Console.WriteLine($"view effects: {(_needsHud.EffectsOn ? "on" : "off")}");
    }

    private void DriveCollapse(double seconds)
    {
        if (_session.DeathCount != _deathsSeen)
        {
            _deathsSeen = _session.DeathCount;
            _collapseFade = 1; // a death (N04): the screen is black where the player fell and fades in at their fire
            _deathHold = DeathHoldSeconds; // N05: the black holds the short screen «Estás en tu campamento.» for a few seconds before the fade-in
            var feet = _sim.Player.FeetBlock;
            Console.WriteLine($"death: {_deathsSeen}, woke at {feet.X},{feet.Y},{feet.Z} (health {_session.Needs.Value(NeedMeter.Health):0.#}, hunger {_session.Needs.Value(NeedMeter.Hunger):0.#}, thirst {_session.Needs.Value(NeedMeter.Thirst):0.#}, sleep {_session.Needs.Value(NeedMeter.Sleep):0.#}, stamina {_session.Needs.Value(NeedMeter.Stamina):0.#}), chest {(_session.Chest is { } chest ? $"{chest.Total} items at {chest.Cell.X},{chest.Cell.Y},{chest.Cell.Z}" : "none")}");
        }

        if (_collapsing)
        {
            _collapseFade = Math.Min(1, _collapseFade + (seconds / CollapseFadeSeconds));
            if (_collapseFade >= 1 && _session.CanSave && !_dialogue.IsOpen)
            {
                _collapsing = false;
                PassNight("collapse", collapse: true);
            }

            return;
        }

        if (_deathHold > 0)
        {
            _deathHold = Math.Max(0, _deathHold - seconds); // the screen stays black while the death screen is up
        }
        else if (_collapseFade > 0)
        {
            _collapseFade = Math.Max(0, _collapseFade - (seconds / (CollapseFadeSeconds * 2)));
        }

        if (_session.SleepOffered && _session.CollapseDue && SleepFree)
        {
            _collapsing = true;
        }
    }

    private void PassNight(string how, bool collapse)
    {
        var before = _session.Day;
        var ended = SleepOffer.EndedWhere(_session, _session.CurrentSleepPlace, collapse); // the place the night ends at (Y08), read before the save is restored
        _autosave?.WriteNow(_sim.Tick, _session.Events.Count, "sleep");
        var document = _saves.Capture();
        _log.End(_session, _sim.Tick); // the session that ends
        SaveGame.Sleep(_session, document, collapse);
        SessionStart.Begin(_log, _options, _session, micCheck: false, check: false); // the session that begins
        _autosave?.Restart(_sim.Tick, _session.Events.Count);
        _ending.Dismiss();
        _cards.Clear();
        _beacon.Restart();
        _toasts.Clear(); // the old session's toasts are not the new one's: it opens with the morning
        _toasts.Show(SleepOffer.MorningText(_session));
        Console.WriteLine($"sleep: {how}: session {before} ends {ended}, session {_session.Day} begins (tick {_sim.Tick}, stored time {_session.StoredTime.UnixSeconds}, world digest {document.StateDigest[..16]})");
    }

    // Why the player may not sleep now, for the console.
    private string SleepRefusal() =>
        !_session.SleepOffered ? "a playtest plays one session per run"
        : _session.AtLockedBed ? "the bed is the inn's: lodging is not given yet"
        : !_session.SleepPlaces.AnyUsable ? "no fire is lit"
        : _dialogue.IsOpen ? "a dialogue is open"
        : "the game is not at rest";

    // At the quit, the turns still on the worker are applied first (up to five seconds), so that the save holds what the player said.
    private void DrainForSave()
    {
        var until = MonotonicClock.Milliseconds() + 5000;
        while (_session.PendingTurns > 0 && MonotonicClock.Milliseconds() < until)
        {
            _turns.Apply();
            System.Threading.Thread.Sleep(10);
        }

        _turns.Apply();
        if (_session.KeyWordsPending)
        {
            _session.FinishKeyWords();
        }

        _ = _session.TakeOpening(); // an opening that waits is only what the panel says: the save holds the NPCs' states, not the lines
    }

}
