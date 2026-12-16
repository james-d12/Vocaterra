using System.Globalization;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Vocaterra.Game.Core.Diary;
using Vocaterra.Game.Core.Language.Checks;
using Vocaterra.Game.Core.Needs;
using Vocaterra.Game.Core.Npc;
using Vocaterra.Game.Core.Save;
using Vocaterra.Game.Core.Session;
using Vocaterra.Game.Core.Sound;
using Vocaterra.Game.Core.Stats;
using Vocaterra.Game.Diagnostics;
using Vocaterra.Game.Flow;
using Vocaterra.Game.Graphics.Sky;
using Vocaterra.Game.Graphics.World;
using Vocaterra.Game.Scripted;
using Vocaterra.Game.UI.Hud;
using Vocaterra.Game.UI.Lesson;
using Vocaterra.Game.UI.Overlays;

namespace Vocaterra.Game;

public sealed partial class VoxelGame
{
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
        if (_aimed is not null && _session.Tips.Enabled && !_session.Tips.WasShown("npc"))
        {
            _session.Tips.Offer("aimed_npc");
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
        view.Ending = _ending.Visible(_sim.Tick) && SleepFree ? _ending : null;
        view.Aimed = view.Ending is null ? _aimed : null;
        view.Check = _checks.Screen;
        view.ShowControlsHint = view.Ending is null && (!_options.IsScreenshotRun || _session.Tips.Enabled);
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
        var (headingStep, headingOffer) = _lesson.State();
        view.LessonStep = headingStep;
        view.LessonOffer = headingOffer;
        view.LessonStripBox = _dialogue.IsOpen ? null : (LessonLayer.LayoutFor(view, _lesson) is { } lessonStrip ? lessonStrip.Box : null); // ON03: no competing strip while talking
        view.LessonHeading = headingStep is not null ? LessonStripLayout.HeadingParts(view.Session.Locale, headingStep) : headingOffer is not null ? LessonStripLayout.HeadingParts(view.Session.Locale, headingOffer) : null; // the panel's header (U02)
        view.SleepPrompt = FireOffersSleep && !_ending.Visible(_sim.Tick) ? SleepOffer.PromptText(_session) : null; // the fire's prompt; the card says it while it is up (V12c)
        view.PlotLine = _session.PlotHudLine(); // Y10: the plot's size and price, or "Your land", near it or with the stake in hand
        view.SleepPrompt ??= BedLocked && !_ending.Visible(_sim.Tick) ? SleepOffer.LockedBedText(_session) : null; // Y05: at the inn's bed before lodging, the bed says it is the inn's
        view.EndingSleep = CardOffersSleep ? SleepOffer.CardText(_session) : null;
        view.FadeAlpha = (float)_collapseFade;
        view.Needs = _needsHud;
        view.DeathScreen = _deathHold > 0 ? new DeathScreenView(_session.Data.Words.HudLine("hud.camp") ?? string.Empty, _session.Locale.Text("hud.camp"), _session.DeathLine ?? string.Empty) : null;
        view.SleepPrompt = DeathScreenLayer.HintWhileUp(view.DeathScreen, view.SleepPrompt); // Y14: the bed's prompt and the plot's line stood over the wake card's lines
        view.BedtimeOfferOpen = _bedtimeOffer.IsOpen; // DY05: one-line bedtime diary offer before sleep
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
        if (_checks.Screen is not { Listening: true } && !_diary.Listening && !_book.Practice.Listening)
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

        // DY05: offer the diary once at bedtime before sleeping (when enabled and not yet written today); Esc sleeps as before.
        if (how == "the player" && BedtimeOffer.ShouldOffer(_settings.DiaryAtBedtime, _session, _bedtimeOfferedDay == _session.Day))
        {
            _bedtimeOfferedDay = _session.Day;
            _bedtimeOffer.Offer(
                onWrite: () => _ = _bookScreen.OpenDiary(),
                onSleep: () => PassNight(how, collapse: false));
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
