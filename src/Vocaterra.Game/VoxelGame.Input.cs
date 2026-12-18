using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Vocaterra.Game.Core.Activities;
using Vocaterra.Game.Core.Menu;
using Vocaterra.Game.Core.Physics;
using Vocaterra.Game.Core.Voxel;
using Vocaterra.Game.Graphics;
using Vocaterra.Game.Graphics.Camera;
using Vocaterra.Game.Input;
using Vocaterra.Game.Startup;
using Vocaterra.Game.UI.Station;

namespace Vocaterra.Game;

public sealed partial class VoxelGame
{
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
        if (_options.LessonQa && IsActive && (input.Pressed(Keys.F2) || input.Pressed(Keys.F4)))
        {
            RestartLessonQa = input.Pressed(Keys.F4);
            ReturnToTitle = !RestartLessonQa;
            Exit();
            return;
        }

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
        var bookWasOpen = _book.IsOpen;
        if (IsActive && bookWasOpen)
        {
            _bookScreen.HandleMouse(input); // the wheel scrolls the book (and Diary tab), a click turns to a tab or presses a button (S20, DY05)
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

        if (IsActive && input.LeftClicked && !bookWasOpen)
        {
            ClickOnScreens(mouse.X, mouse.Y);
        }

        _worldInput.MouseSensitivity = _settings.MouseSensitivity; // the menu's mouse settings
        _worldInput.InvertY = _settings.InvertY;
        IsMouseVisible = !_worldInput.Read(input, IsActive, uiOpen, Window); // the pointer is hidden while the mouse is captured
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
            case SettingId.EnglishTranslations:
                _drawer.View.EnglishTranslations = _settings.EnglishTranslations;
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


    // ---- The bug and feature report (S21, D-game-17): local files only, nothing is sent. ----

    // F8: the game pauses. A recording in progress is dropped (the microphone is off), and the next frame is kept as the picture the player saw.
    private void RequestReport()
    {
        _dialogueScreen.CancelListening();
        _diaryScreen.CancelListening();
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

        if (_bookScreen.TakesText)
        {
            _bookScreen.Type(args.Character, InputDevices.AltHeld());
            return;
        }

        _dialogueScreen.Type(args.Character, InputDevices.AltHeld());
    }

}
