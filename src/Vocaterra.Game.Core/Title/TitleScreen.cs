using System.Globalization;
using Vocaterra.Game.Core.Input;
using Vocaterra.Game.Core.Menu;
using Vocaterra.Game.Core.World.Options;
using Vocaterra.Game.Core.Worlds;

namespace Vocaterra.Game.Core.Title;

/// <summary>
/// The title screen's state machine (Q01), shown before any world is built: the main page (New game, Load game, Settings, Quit), the New game page (the world's name, seed and type, Create), the Load
/// page (the worlds, newest played first, with Load and Delete), the confirmation before a delete, and the settings page, which is the Esc menu's own (<see cref="MenuScreen"/>, opened directly) so a
/// change there is made and kept the same way. The pages are chosen by keys and by the mouse; the front-end draws them (<see cref="ITitleMetrics"/> tells where things are) and reads
/// <see cref="Choice"/> to know that the player quit or chose a world. A world is made on disk when Create is chosen (<see cref="WorldStore.Create"/>) and deleted when the confirmation is.
/// The random seed is the front-end's: it gives the function. The New page also has one slider per terrain option (Q03, the rows of <c>game/world-options.json</c>) under the world type, and a Defaults button that
/// puts them back; Create makes the world with them (<see cref="TerrainOptions"/>) and writes them to its <c>world.json</c>.
/// </summary>
public sealed class TitleScreen
{
    private readonly WorldStore _store;
    private readonly ITitleMetrics _metrics;
    private readonly MenuScreen _settings;
    private readonly Func<ulong> _randomSeed;
    private readonly Func<int, string> _defaultName;
    private readonly TerrainOptionData _terrain;
    private readonly int[] _terrainValues;
    private int? _dragging;
    private readonly TextEditKeys _edits = new();
    private IReadOnlyList<WorldEntry> _worlds = [];
    private IReadOnlyList<string> _names = [];
    private (int X, int Y)? _lastPointer;
    private bool _pointerMoved;
    private readonly HashSet<string> _reported = [];
    private bool _freshName;
    private (string? Seed, WorldKind? World, WorldOptions? Terrain)? _newDefaults;
    private WorldEntry? _pendingDelete;

    /// <summary>Creates the title screen.</summary>
    /// <param name="store">The worlds on disk.</param>
    /// <param name="metrics">How the pages are drawn.</param>
    /// <param name="settings">The settings page's menu (its rows over the player's settings).</param>
    /// <param name="randomSeed">Draws a random seed (the Random button, and a blank seed field).</param>
    /// <param name="defaultName">The default name of the world number N ("World N", the locale's words).</param>
    /// <param name="terrain">The bundle's terrain options (Q03: one slider each on the New page), or <see langword="null"/> for a page without any.</param>
    public TitleScreen(WorldStore store, ITitleMetrics metrics, MenuScreen settings, Func<ulong> randomSeed, Func<int, string> defaultName, TerrainOptionData? terrain = null)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(metrics);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(randomSeed);
        ArgumentNullException.ThrowIfNull(defaultName);
        _store = store;
        _metrics = metrics;
        _settings = settings;
        _randomSeed = randomSeed;
        _defaultName = defaultName;
        _terrain = terrain ?? new TerrainOptionData([]);
        _terrainValues = [.. _terrain.Options.Select(static o => o.Default)];
        Refresh();
    }

    /// <summary>Where the screen writes what is for the console and not for the page (a save's parser message), or <see langword="null"/> for nowhere.</summary>
    public Action<string>? Diagnostics { get; set; }

    /// <summary>The page shown.</summary>
    public TitlePage Page { get; private set; }

    /// <summary>The chosen thing: a <see cref="TitleSlot"/> on the main, New and confirmation pages, the chosen world's index on the Load page.</summary>
    public int Selected { get; private set; }

    /// <summary>What the pointer is on (a slot, or a world's index on the Load page), or <see langword="null"/>.</summary>
    public int? Hover { get; private set; }

    /// <summary>The first world shown on the Load page.</summary>
    public int LoadScroll { get; private set; }

    /// <summary>The worlds on disk, newest played first (read when a page that lists or names them opens).</summary>
    public IReadOnlyList<WorldEntry> Worlds => _worlds;

    /// <summary>Whether there is a world to load (Load game is greyed when there is none).</summary>
    public bool HasWorlds => _worlds.Count > 0;

    /// <summary>The New page's Your name field (Z02): the player's name, above the world's.</summary>
    public TextField Player { get; } = new(PlayerNames.MaxLength);

    /// <summary>The New page's world name field.</summary>
    public TextField Name { get; } = new(WorldNames.MaxLength);

    /// <summary>The New page's seed field.</summary>
    public TextField Seed { get; } = new(40);

    /// <summary>The New page's world type.</summary>
    public WorldKind WorldType { get; private set; }

    /// <summary>The terrain options' rows, one slider each, in the order the New page shows them (Q03).</summary>
    public IReadOnlyList<TerrainOption> TerrainRows => _terrain.Options;

    /// <summary>The first terrain slider shown (the rest scroll when the page is too short for them all).</summary>
    public int TerrainScroll { get; private set; }

    /// <summary>The value a terrain slider is at.</summary>
    /// <param name="row">The row's place from 0.</param>
    public int TerrainValue(int row) => _terrainValues[row];

    /// <summary>Whether a terrain slider is off its default (the page marks it).</summary>
    /// <param name="row">The row's place from 0.</param>
    public bool IsTerrainChanged(int row) => _terrainValues[row] != _terrain.Options[row].Default;

    /// <summary>
    /// Whether the terrain sliders do anything for the world type chosen: they shape the Streamed (tall) world only, so a Valley world greys the group, the keyboard skips it, a click on it does nothing and Create writes no terrain for it.
    /// The values the player set are kept, and come back when the type is Streamed again.
    /// </summary>
    public bool TerrainEnabled => WorldType == WorldKind.Streamed;

    /// <summary>Whether any terrain slider is off its default.</summary>
    public bool AnyTerrainChanged => Enumerable.Range(0, _terrainValues.Length).Any(IsTerrainChanged);

    /// <summary>The terrain options the sliders are at now: only the ones off their defaults, so every slider at its default is <see cref="WorldOptions.Default"/>.</summary>
    public WorldOptions TerrainOptions => _terrain.Create(_terrain.Options.Select((o, i) => new KeyValuePair<string, int>(o.Id, _terrainValues[i])));

    /// <summary>The short line of a world's terrain options for the Load page (<see cref="TerrainSummary"/>), or <see langword="null"/> for the defaults.</summary>
    /// <param name="world">The world.</param>
    public string? SummaryOf(WorldEntry world)
    {
        ArgumentNullException.ThrowIfNull(world);
        return TerrainSummary.Of(_terrain, world.Meta?.Terrain);
    }

    /// <summary>The slots the keyboard walks on the New page, in order: the fields, the world type, the terrain sliders (when there are any and the world type uses them, <see cref="TerrainEnabled"/>), then Defaults, Create and Back.</summary>
    public List<int> NewOrder
    {
        get
        {
            var order = new List<int> { TitleSlot.PlayerField, TitleSlot.NameField, TitleSlot.SeedField, TitleSlot.RandomSeed, TitleSlot.WorldType };
            if (TerrainEnabled)
            {
                order.AddRange(Enumerable.Range(0, _terrainValues.Length).Select(TitleSlot.Terrain));
                if (_terrainValues.Length > 0)
                {
                    order.Add(TitleSlot.Defaults);
                }
            }

            order.Add(TitleSlot.Create);
            order.Add(TitleSlot.NewBack);
            return order;
        }
    }

    /// <summary>Moves a terrain slider by steps of its row (negative is left) and stops at its ends.</summary>
    /// <param name="row">The row's place from 0.</param>
    /// <param name="steps">How many steps.</param>
    public void StepTerrain(int row, int steps) => SetTerrainValue(row, _terrainValues[row] + (steps * _terrain.Options[row].Step));

    /// <summary>Puts a terrain slider at a place along its track: 0 is the lowest stop, 1 the highest.</summary>
    /// <param name="row">The row's place from 0.</param>
    /// <param name="fraction">How far along the track.</param>
    public void SetTerrainFraction(int row, double fraction)
    {
        var option = _terrain.Options[row];
        var clamped = double.IsNaN(fraction) ? 0 : Math.Clamp(fraction, 0, 1);
        SetTerrainValue(row, option.Min + ((int)Math.Round(clamped * (option.Stops - 1)) * option.Step));
    }

    /// <summary>Puts every terrain slider back to its default.</summary>
    public void ResetTerrain()
    {
        for (var i = 0; i < _terrainValues.Length; i++)
        {
            _terrainValues[i] = _terrain.Options[i].Default;
        }
    }

    /// <summary>Sets the sliders to some options (a scripted run's picture): the ones the options name move, the rest go to their defaults.</summary>
    /// <param name="options">The options (made by <see cref="TerrainOptionData.Create"/>).</param>
    public void SetTerrain(WorldOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        ResetTerrain();
        for (var i = 0; i < _terrainValues.Length; i++)
        {
            if (options.Get(_terrain.Options[i].Id) is { } value)
            {
                _terrainValues[i] = value;
            }
        }
    }

    private void SetTerrainValue(int row, int value)
    {
        var option = _terrain.Options[row];
        _terrainValues[row] = Math.Clamp(value, option.Min, option.Max);
    }

    /// <summary>Why the name typed is refused, or <see cref="NameProblem.None"/>.</summary>
    public NameProblem NameIssue => WorldNames.Check(Name.Text, _names);

    /// <summary>Why the player's name typed is refused, or <see cref="PlayerNameProblem.None"/> (Z02).</summary>
    public PlayerNameProblem PlayerIssue => PlayerNames.Check(Player.Text);

    /// <summary>The line shown under the page (a refusal, a failure, a world deleted), or <see langword="null"/>.</summary>
    public TitleNotice? Notice { get; private set; }

    /// <summary>The world the confirmation page asks about, or <see langword="null"/>.</summary>
    public WorldEntry? PendingDelete => _pendingDelete;

    /// <summary>What the player chose, once they have: Quit, or a world to start. The front-end ends the title when this is set.</summary>
    public TitleChoice? Choice { get; private set; }

    /// <summary>The settings page's menu (drawn by the Esc menu's own page).</summary>
    public MenuScreen SettingsMenu => _settings;

    /// <summary>Whether the front-end should deliver typed characters (<see cref="Type"/>): a text field has the focus.</summary>
    public bool TakesText => Page == TitlePage.New && Selected is TitleSlot.PlayerField or TitleSlot.NameField or TitleSlot.SeedField;

    /// <summary>Opens the title on a page (the start of the title, and a scripted run's page).</summary>
    /// <param name="page">The page.</param>
    /// <param name="notice">A line to show on it (a world that did not load), or <see langword="null"/>.</param>
    public void Start(TitlePage page, TitleNotice? notice = null)
    {
        Refresh();
        switch (page)
        {
            case TitlePage.New:
                OpenNew();
                break;
            case TitlePage.Load when HasWorlds:
                OpenLoad();
                break;
            case TitlePage.Settings:
                OpenSettings();
                break;
            case TitlePage.ConfirmDelete when HasWorlds:
                OpenLoad();
                AskDelete();
                break;
            default:
                GoTo(TitlePage.Main, HasWorlds ? TitleSlot.LoadGame : TitleSlot.NewGame); // the first row is the same in identical runs: Load game when there are worlds to load, else New game
                break;
        }

        Notice = notice ?? Notice;
    }

    /// <summary>Fills the New page's fields (a scripted run's picture of a refusal): the world's name, the seed's text and the player's name.</summary>
    /// <param name="name">The world's name, or <see langword="null"/> to keep the default.</param>
    /// <param name="seed">The seed's text, or <see langword="null"/> to leave it blank.</param>
    /// <param name="player">The player's name (Z02), or <see langword="null"/> to leave it as it is.</param>
    public void Prefill(string? name, string? seed, string? player = null)
    {
        if (player is not null)
        {
            Player.Set(player);
        }

        if (name is not null)
        {
            Name.Set(name);
            _freshName = false;
        }

        if (seed is not null)
        {
            Seed.Set(seed);
        }
    }

    /// <summary>A character the window typed: it goes in the field that has the focus on the New page, and is ignored anywhere else.</summary>
    /// <param name="c">The character.</param>
    public void Type(char c)
    {
        if (Choice is not null || Page != TitlePage.New || char.IsControl(c))
        {
            return;
        }

        if (Selected == TitleSlot.PlayerField)
        {
            _ = Player.Insert(c);
        }
        else if (Selected == TitleSlot.NameField)
        {
            if (_freshName)
            {
                Name.Set(string.Empty); // the default name is replaced by what is typed over it
                _freshName = false;
            }

            _ = Name.Insert(c);
        }
        else if (Selected == TitleSlot.SeedField)
        {
            _ = Seed.Insert(c);
        }
    }

    /// <summary>Takes one frame of the keyboard and the mouse.</summary>
    /// <param name="input">The frame's input.</param>
    public void HandleInput(IInputFrame input)
    {
        ArgumentNullException.ThrowIfNull(input);
        if (Choice is not null)
        {
            return;
        }

        if (Page == TitlePage.Settings)
        {
            _settings.HandleInput(input);
            if (!_settings.IsOpen)
            {
                GoTo(TitlePage.Main, TitleSlot.Settings);
            }

            return;
        }

        var edits = _edits.Step(input);
        var page = Page;
        HandleMouse(input);
        if (Choice is not null || Page != page)
        {
            return; // a click chose, or changed the page: the keys of this frame belong to the page it left
        }

        if (input.Pressed(GameKey.Escape))
        {
            Back();
            return;
        }

        switch (Page)
        {
            case TitlePage.Main:
                KeysOnMain(input);
                break;
            case TitlePage.New:
                KeysOnNew(input, edits);
                break;
            case TitlePage.Load:
                KeysOnLoad(input);
                break;
            default:
                KeysOnConfirm(input);
                break;
        }
    }

    private static int Move(IInputFrame input) => (input.Pressed(GameKey.Down) ? 1 : 0) - (input.Pressed(GameKey.Up) ? 1 : 0);

    private void Refresh()
    {
        _worlds = _store.List(probeSaves: true);
        _names = [.. _worlds.Select(static w => w.Name)];
        foreach (var world in _worlds.Where(static w => w.ProblemDetail is not null))
        {
            if (_reported.Add(world.Folder + "|" + world.ProblemDetail))
            {
                Diagnostics?.Invoke($"world {world.Name} ({world.Folder}): {world.Problem} [{world.ProblemDetail}]"); // the parser's words go to the console, not to the page
            }
        }

        if (Page == TitlePage.Load)
        {
            LoadScroll = Math.Clamp(LoadScroll, 0, MaxLoadScroll()); // the metrics are asked only on the page that has a list
        }
    }

    private void GoTo(TitlePage page, int selected)
    {
        Page = page;
        Selected = selected;
        Hover = null;
        _lastPointer = null; // the pointer is not known on a page that has just opened: where it stands then is not a choice
        _pointerMoved = false;
        Notice = null;
        if (page != TitlePage.ConfirmDelete)
        {
            _pendingDelete = null;
        }
    }

    /// <summary>
    /// Sets what the next New game page opens with, in place of its blank seed, its default type and its default sliders (Q05: <c>--seed</c>, <c>--world</c> and <c>--terrain</c> of a run that opens on the title). The first New page takes them, and pressing Create then
    /// makes the world they name; later pages open as ever.
    /// </summary>
    /// <param name="seed">The seed's text, or <see langword="null"/> to leave it blank.</param>
    /// <param name="world">The world type, or <see langword="null"/> for the default.</param>
    /// <param name="terrain">The sliders, or <see langword="null"/> for their defaults.</param>
    public void SetNewGameDefaults(string? seed, WorldKind? world, WorldOptions? terrain) => _newDefaults = (seed, world, terrain);

    private void OpenNew()
    {
        Refresh();
        GoTo(TitlePage.New, TitleSlot.PlayerField);
        Player.Set(string.Empty); // the player's name is asked each time: there is no default (Z02)
        Name.Set(WorldNames.Next(_names, _defaultName));
        _freshName = true;
        Seed.Set(string.Empty);
        ResetTerrain();
        if (_newDefaults is { } given)
        {
            _newDefaults = null;
            if (given.Seed is not null)
            {
                Seed.Set(given.Seed);
            }

            if (given.World is { } kind)
            {
                WorldType = kind;
            }

            if (given.Terrain is not null)
            {
                SetTerrain(given.Terrain);
            }
        }

        TerrainScroll = 0;
        _dragging = null;
    }

    private void OpenLoad()
    {
        Refresh();
        GoTo(TitlePage.Load, 0);
        LoadScroll = 0;
    }

    private void OpenSettings()
    {
        _settings.OpenSettings();
        GoTo(TitlePage.Settings, 0);
    }

    private void Back()
    {
        switch (Page)
        {
            case TitlePage.New:
                GoTo(TitlePage.Main, TitleSlot.NewGame);
                break;
            case TitlePage.Load:
                GoTo(TitlePage.Main, TitleSlot.LoadGame);
                break;
            case TitlePage.ConfirmDelete:
                var index = _pendingDelete is { } asked ? Math.Max(0, _worlds.ToList().IndexOf(asked)) : 0;
                GoTo(TitlePage.Load, Math.Min(index, Math.Max(0, _worlds.Count - 1)));
                KeepVisible();
                break;
            default:
                break; // the main page has no page behind it: Quit is its button
        }
    }

    // ---- the mouse ----

    private void HandleMouse(IInputFrame input)
    {
        var pointer = (input.PointerX, input.PointerY);
        var moved = _lastPointer is { } before && before != pointer; // the first frame of a page only notes where the pointer is
        _lastPointer = pointer;
        _pointerMoved |= moved || input.Wheel != 0;
        if (_dragging is { } dragged)
        {
            // A terrain slider is being dragged: it follows the pointer along its track until the button comes up.
            if (input.LeftDown)
            {
                SetTerrainFraction(dragged, _metrics.TerrainFraction(_terrainValues.Length, TerrainScroll, dragged, input.PointerX));
            }
            else
            {
                _dragging = null;
            }

            return;
        }

        if (Page == TitlePage.Load && input.Wheel != 0)
        {
            LoadScroll = Math.Clamp(LoadScroll - Math.Sign(input.Wheel), 0, MaxLoadScroll());
        }
        else if (Page == TitlePage.New && input.Wheel != 0)
        {
            TerrainScroll = Math.Clamp(TerrainScroll - Math.Sign(input.Wheel), 0, MaxTerrainScroll());
        }

        var slot = _metrics.SlotAt(Page, LoadScroll, _worlds.Count, input.PointerX, input.PointerY);
        if (slot is null && Page == TitlePage.New && TerrainEnabled && _metrics.TerrainRowAt(_terrainValues.Length, TerrainScroll, input.PointerX, input.PointerY) is { } terrainRow)
        {
            slot = TitleSlot.Terrain(terrainRow);
        }

        Hover = _pointerMoved ? slot : null; // a pointer that has not moved since the page opened highlights nothing
        if (slot is { } over && moved && over >= 0 && Page is not (TitlePage.New or TitlePage.Load) && !(Page == TitlePage.Main && over == TitleSlot.LoadGame && !HasWorlds))
        {
            // Moving the pointer over a button chooses it. Not on the New page, where a field keeps the focus while the pointer wanders, and
            // not on the Load page, where a world is chosen by a click only: the pointer crosses other worlds on its way to Load or Delete.
            Choose(over);
        }

        if (!input.LeftClicked || slot is not { } clicked)
        {
            return;
        }

        if (Page == TitlePage.New && TitleSlot.IsTerrain(clicked))
        {
            if (!TerrainEnabled)
            {
                return; // a Valley world has no terrain options: the greyed sliders take no click
            }

            // A click on a terrain slider's row focuses it; on its track it also sets the value there and starts a drag.
            var row = clicked - TitleSlot.TerrainFirst;
            Focus(clicked);
            if (_metrics.OnTerrainTrack(_terrainValues.Length, TerrainScroll, row, input.PointerX))
            {
                SetTerrainFraction(row, _metrics.TerrainFraction(_terrainValues.Length, TerrainScroll, row, input.PointerX));
                _dragging = row;
            }

            return;
        }

        Activate(clicked, byKey: false);
    }

    // ---- the keys ----

    private void KeysOnMain(IInputFrame input)
    {
        var step = Move(input);
        if (step != 0)
        {
            var next = Selected;
            for (var i = 0; i < TitleSlot.MainCount; i++)
            {
                next = (next + step + TitleSlot.MainCount) % TitleSlot.MainCount;
                if (next != TitleSlot.LoadGame || HasWorlds)
                {
                    break; // Load game is greyed when there is no world to load: the cursor passes it
                }
            }

            Selected = next;
        }

        if (input.Pressed(GameKey.Enter) || input.Pressed(GameKey.Space))
        {
            Activate(Selected, byKey: true);
        }
    }

    private void KeysOnNew(IInputFrame input, TextEdits edits)
    {
        var step = Move(input);
        if (input.Pressed(GameKey.Tab))
        {
            step = input.Shift ? -1 : 1;
        }

        if (step != 0)
        {
            var order = NewOrder;
            var at = Math.Max(0, order.IndexOf(Selected));
            Focus(order[(at + step + order.Count) % order.Count]);
        }

        var change = (input.Pressed(GameKey.Right) ? 1 : 0) - (input.Pressed(GameKey.Left) ? 1 : 0);
        if (Selected is TitleSlot.PlayerField or TitleSlot.NameField or TitleSlot.SeedField)
        {
            EditField(Selected == TitleSlot.PlayerField ? Player : Selected == TitleSlot.NameField ? Name : Seed, input, edits);
        }
        else if (Selected == TitleSlot.WorldType)
        {
            if (change != 0)
            {
                CycleType();
            }
        }
        else if (TitleSlot.IsTerrain(Selected) && change != 0)
        {
            StepTerrain(Selected - TitleSlot.TerrainFirst, change);
        }

        if (input.Pressed(GameKey.Enter) || (input.Pressed(GameKey.Space) && Selected is not (TitleSlot.PlayerField or TitleSlot.NameField or TitleSlot.SeedField)))
        {
            Activate(Selected, byKey: true);
        }
    }

    private void EditField(TextField field, IInputFrame input, TextEdits edits)
    {
        if ((edits.Backspace || edits.Delete) && Selected == TitleSlot.NameField && _freshName)
        {
            Name.Set(string.Empty);
            _freshName = false;
            return;
        }

        if (edits.Backspace)
        {
            field.Backspace();
        }

        if (edits.Delete)
        {
            field.Delete();
        }

        if (edits.Left)
        {
            field.Left();
        }

        if (edits.Right)
        {
            field.Right();
        }

        if (input.Pressed(GameKey.Home))
        {
            field.Home();
        }

        if (input.Pressed(GameKey.End))
        {
            field.End();
        }
    }

    private void KeysOnLoad(IInputFrame input)
    {
        if (_worlds.Count == 0)
        {
            return;
        }

        var step = Move(input) + (input.Pressed(GameKey.PageDown) ? Math.Max(1, _metrics.LoadCapacity - 1) : 0) - (input.Pressed(GameKey.PageUp) ? Math.Max(1, _metrics.LoadCapacity - 1) : 0);
        if (input.Pressed(GameKey.Home))
        {
            step = -Selected;
        }
        else if (input.Pressed(GameKey.End))
        {
            step = _worlds.Count - 1 - Selected;
        }

        if (step != 0)
        {
            Choose(Math.Clamp(Selected + step, 0, _worlds.Count - 1));
            KeepVisible();
        }

        if (input.Pressed(GameKey.Enter) || input.Pressed(GameKey.Space))
        {
            Activate(TitleSlot.LoadAction, byKey: true);
        }
        else if (input.Pressed(GameKey.Delete))
        {
            Activate(TitleSlot.DeleteAction, byKey: true);
        }
    }

    private void KeysOnConfirm(IInputFrame input)
    {
        if (Move(input) != 0 || input.Pressed(GameKey.Left) || input.Pressed(GameKey.Right) || input.Pressed(GameKey.Tab))
        {
            Selected = Selected == TitleSlot.ConfirmDelete ? TitleSlot.ConfirmKeep : TitleSlot.ConfirmDelete;
        }

        if (input.Pressed(GameKey.Enter) || input.Pressed(GameKey.Space))
        {
            Activate(Selected, byKey: true);
        }
    }

    // ---- what a slot does ----

    private void Activate(int slot, bool byKey)
    {
        if (slot == TitleSlot.Back)
        {
            Back();
            return;
        }

        switch (Page)
        {
            case TitlePage.Main:
                ActivateMain(slot);
                break;
            case TitlePage.New:
                ActivateNew(slot, byKey);
                break;
            case TitlePage.Load:
                ActivateLoad(slot);
                break;
            default:
                ActivateConfirm(slot);
                break;
        }
    }

    private void ActivateMain(int slot)
    {
        switch (slot)
        {
            case TitleSlot.NewGame:
                OpenNew();
                break;
            case TitleSlot.LoadGame:
                if (HasWorlds)
                {
                    OpenLoad();
                }
                else
                {
                    Notice = new TitleNotice("titleNoWorlds");
                }

                break;
            case TitleSlot.Settings:
                OpenSettings();
                break;
            case TitleSlot.Quit:
                Choice = new TitleChoice(TitleChoiceKind.Quit);
                break;
            default:
                break;
        }
    }

    private void ActivateNew(int slot, bool byKey)
    {
        switch (slot)
        {
            case TitleSlot.PlayerField:
                Focus(byKey ? TitleSlot.NameField : TitleSlot.PlayerField); // Enter in the player's name goes on to the world's; a click puts the caret there
                break;
            case TitleSlot.NameField:
                Focus(byKey ? TitleSlot.SeedField : TitleSlot.NameField); // Enter in the name goes on to the seed; a click puts the caret there
                break;
            case TitleSlot.SeedField:
                if (byKey)
                {
                    Create();
                }
                else
                {
                    Focus(TitleSlot.SeedField);
                }

                break;
            case TitleSlot.RandomSeed:
                Focus(TitleSlot.RandomSeed);
                Seed.Set(_randomSeed().ToString(CultureInfo.InvariantCulture));
                break;
            case TitleSlot.WorldType:
                Focus(TitleSlot.WorldType);
                CycleType();
                break;
            case TitleSlot.Defaults:
                if (TerrainEnabled)
                {
                    Focus(TitleSlot.Defaults);
                    ResetTerrain();
                }

                break;
            case TitleSlot.Create:
                Create();
                break;
            case TitleSlot.NewBack:
                Back();
                break;
            default:
                if (TitleSlot.IsTerrain(slot) && byKey && TerrainEnabled)
                {
                    var order = NewOrder; // Enter on a slider goes on to the next control (Left and Right change it)
                    Focus(order[(Math.Max(0, order.IndexOf(slot)) + 1) % order.Count]);
                }

                break;
        }
    }

    private void ActivateLoad(int slot)
    {
        if (slot >= 0)
        {
            if (slot < _worlds.Count)
            {
                Choose(slot); // a click on a world chooses it
            }

            return;
        }

        if (_worlds.Count == 0)
        {
            return;
        }

        if (slot == TitleSlot.LoadAction)
        {
            var entry = _worlds[Selected];
            if (!entry.Loadable)
            {
                Notice = new TitleNotice("titleCannotLoad", entry.Name, entry.Problem ?? string.Empty); // a world whose save fails to load says why and is not loaded
                return;
            }

            Choice = new TitleChoice(TitleChoiceKind.LoadWorld, entry);
        }
        else if (slot == TitleSlot.DeleteAction)
        {
            AskDelete();
        }
    }

    private void ActivateConfirm(int slot)
    {
        if (slot == TitleSlot.ConfirmKeep)
        {
            Back();
            return;
        }

        if (slot != TitleSlot.ConfirmDelete || _pendingDelete is not { } entry)
        {
            return;
        }

        TitleNotice notice;
        try
        {
            _store.Delete(entry);
            notice = new TitleNotice("titleDeleted", entry.Name);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            notice = new TitleNotice("titleDeleteFailed", entry.Name, ex.Message);
        }

        var index = Math.Max(0, _worlds.ToList().IndexOf(entry));
        Refresh();
        if (_worlds.Count == 0)
        {
            GoTo(TitlePage.Main, TitleSlot.NewGame);
        }
        else
        {
            GoTo(TitlePage.Load, Math.Min(index, _worlds.Count - 1));
            KeepVisible();
        }

        Notice = notice;
    }

    private void AskDelete()
    {
        if (_worlds.Count == 0)
        {
            return;
        }

        _pendingDelete = _worlds[Math.Clamp(Selected, 0, _worlds.Count - 1)];
        var entry = _pendingDelete;
        GoTo(TitlePage.ConfirmDelete, TitleSlot.ConfirmKeep); // the safer button has the cursor
        _pendingDelete = entry;
    }

    private void Create()
    {
        var playerIssue = PlayerIssue;
        if (playerIssue != PlayerNameProblem.None)
        {
            Focus(TitleSlot.PlayerField);
            Notice = new TitleNotice(PlayerNames.KeyOf(playerIssue), PlayerNames.Clean(Player.Text));
            return;
        }

        var issue = NameIssue;
        if (issue != NameProblem.None)
        {
            Focus(TitleSlot.NameField);
            Notice = new TitleNotice(TitleText.KeyOf(issue), WorldNames.Clean(Name.Text));
            return;
        }

        var name = WorldNames.Clean(Name.Text);
        var seed = SeedText.Parse(Seed.Text, _randomSeed);
        try
        {
            var terrain = TerrainEnabled ? TerrainOptions : WorldOptions.Default; // the sliders off their defaults go to world.json (none for the defaults, so a default world's file is as it was, and none for a Valley world, which they do not shape)
            var entry = _store.Create(name, seed.Seed, WorldType, terrain.IsDefault ? null : terrain.Values, PlayerNames.Clean(Player.Text));
            Choice = new TitleChoice(TitleChoiceKind.NewWorld, entry);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Notice = new TitleNotice("titleCreateFailed", name, ex.Message);
        }
    }

    // A new choice on a page: the line under the page (a refusal, a world deleted) belonged to the last one, so it goes.
    private void Choose(int slot)
    {
        if (slot != Selected)
        {
            Notice = null;
        }

        Selected = slot;
    }

    /// <summary>
    /// Chooses by place (a scripted run's <c>--title-select</c>): on the Load page the world at that place of the list (the first is the newest played); on the New page the terrain slider of that row, which takes the focus (and shows its hint).
    /// </summary>
    /// <param name="index">The place from 0.</param>
    /// <returns>Whether the page shown has something there.</returns>
    public bool SelectWorld(int index)
    {
        if (Page == TitlePage.New && index >= 0 && index < _terrainValues.Length && TerrainEnabled)
        {
            Focus(TitleSlot.Terrain(index));
            return true;
        }

        if (Page != TitlePage.Load || index < 0 || index >= _worlds.Count)
        {
            return false;
        }

        Choose(index);
        KeepVisible();
        return true;
    }

    /// <summary>Presses a button of the page shown, as a click or the Enter key on it would (a scripted run's <c>--title-do</c>).</summary>
    /// <param name="action">The button.</param>
    /// <returns>Whether the page shown has that button (and it is not greyed); nothing happens otherwise.</returns>
    public bool Press(TitleAction action)
    {
        if (Choice is not null)
        {
            return false;
        }

        switch (action, Page)
        {
            case (TitleAction.NewGame, TitlePage.Main):
                Activate(TitleSlot.NewGame, byKey: true);
                return true;
            case (TitleAction.LoadGame, TitlePage.Main) when HasWorlds:
                Activate(TitleSlot.LoadGame, byKey: true);
                return true;
            case (TitleAction.Create, TitlePage.New):
                Activate(TitleSlot.Create, byKey: true);
                return true;
            case (TitleAction.WorldType, TitlePage.New):
                Activate(TitleSlot.WorldType, byKey: true);
                return true;
            case (TitleAction.Defaults, TitlePage.New) when TerrainEnabled && _terrainValues.Length > 0:
                Activate(TitleSlot.Defaults, byKey: true);
                return true;
            case (TitleAction.Load, TitlePage.Load) when HasWorlds:
                Activate(TitleSlot.LoadAction, byKey: true);
                return true;
            case (TitleAction.Delete, TitlePage.Load) when HasWorlds:
                Activate(TitleSlot.DeleteAction, byKey: true);
                return true;
            case (TitleAction.Confirm, TitlePage.ConfirmDelete):
                Activate(TitleSlot.ConfirmDelete, byKey: true);
                return true;
            case (TitleAction.Keep, TitlePage.ConfirmDelete):
                Activate(TitleSlot.ConfirmKeep, byKey: true);
                return true;
            case (TitleAction.Back, TitlePage.New or TitlePage.Load or TitlePage.ConfirmDelete):
                Back();
                return true;
            default:
                return false;
        }
    }

    private void CycleType() => WorldType = WorldType == WorldKind.Streamed ? WorldKind.Valley : WorldKind.Streamed;

    private void Focus(int slot)
    {
        if (Selected == TitleSlot.NameField && slot != TitleSlot.NameField)
        {
            _freshName = false; // leaving the name keeps what it says
        }

        Selected = slot;
        if (TitleSlot.IsTerrain(slot))
        {
            KeepTerrainVisible(slot - TitleSlot.TerrainFirst);
        }
    }

    private int MaxTerrainScroll() => Math.Max(0, _terrainValues.Length - Math.Max(1, _metrics.TerrainCapacity(_terrainValues.Length)));

    private void KeepTerrainVisible(int row)
    {
        var capacity = Math.Max(1, _metrics.TerrainCapacity(_terrainValues.Length));
        if (row < TerrainScroll)
        {
            TerrainScroll = row;
        }
        else if (row >= TerrainScroll + capacity)
        {
            TerrainScroll = row - capacity + 1;
        }

        TerrainScroll = Math.Clamp(TerrainScroll, 0, MaxTerrainScroll());
    }

    private int MaxLoadScroll() => Math.Max(0, _worlds.Count - Math.Max(1, _metrics.LoadCapacity));

    private void KeepVisible()
    {
        var capacity = Math.Max(1, _metrics.LoadCapacity);
        if (Selected < LoadScroll)
        {
            LoadScroll = Selected;
        }
        else if (Selected >= LoadScroll + capacity)
        {
            LoadScroll = Selected - capacity + 1;
        }

        LoadScroll = Math.Clamp(LoadScroll, 0, MaxLoadScroll());
    }
}
