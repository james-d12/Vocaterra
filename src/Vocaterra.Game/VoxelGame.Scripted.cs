using Vocaterra.Game.Core.Items;
using Vocaterra.Game.Core.Items.Crafting;
using Vocaterra.Game.Core.Language.Words;
using Vocaterra.Game.Core.Menu;
using Vocaterra.Game.Core.Navigation;
using Vocaterra.Game.Core.Needs;
using Vocaterra.Game.Core.Session;
using Vocaterra.Game.Core.World;
using Vocaterra.Game.Graphics.Camera;
using Vocaterra.Game.Graphics.Sky;
using Vocaterra.Game.Startup;
using Vocaterra.Game.UI.Crafting;
using Vocaterra.Game.UI.Creative;

namespace Vocaterra.Game;

public sealed partial class VoxelGame
{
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

        if (_diary.IsOpen)
        {
            _diaryScreen.Close();
        }

        if (_bedtimeOffer.IsOpen)
        {
            _bedtimeOffer.Cancel();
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
        pauses |= _diaryScreen.IsOpen ? PlayPause.Diary : PlayPause.None;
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
        TipsShown = () => _session.Tips.Enabled,
        SetTipsShown = on =>
        {
            _session.Tips.SetEnabled(on); // --tips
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

}
