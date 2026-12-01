using Vocaterra.Game.Core.Input;
using Vocaterra.Game.Core.Screens;
using Vocaterra.Game.Core.Simulation;
using Vocaterra.Game.Core.Sound;

namespace Vocaterra.Game.Core.Items.Creative;

/// <summary>
/// The craft-anything screen's behaviour (J01): G opens it while the cheat is on and no other panel is open; typing fills the search box (no letter reaches another binding);
/// Esc closes it, and G closes it while the box is empty (Shift+G types a g instead, so an item that begins with g can still be searched). The wheel and Page Up and Page Down
/// scroll the grid. A click on a cell asks for one of the item, Shift and a click for a full stack, in the next tick (<see cref="TakeGives"/>), free; a click that nothing
/// would fit sounds the soft refusal.
/// </summary>
public sealed class CreativePanel : IScreen
{
    private readonly CreativeScreen _screen;
    private readonly SoundFrontend _sound;
    private readonly Func<bool> _enabled;
    private readonly Func<bool> _otherScreenOpen;
    private readonly Func<ItemId, bool> _canTake;
    private readonly Func<int, int, int?> _cellAt;
    private readonly Func<(int Max, int Page)> _scrollRange;
    private readonly OpenKeySwallow _swallow;
    private readonly TextEditKeys _edits = new();
    private readonly Queue<char> _typed = new();
    private readonly Queue<(ItemId Item, int Count)> _pending = new();

    /// <summary>Creates the screen's behaviour.</summary>
    /// <param name="screen">The screen's state.</param>
    /// <param name="sound">Plays the refusal.</param>
    /// <param name="enabled">Whether the craft-anything cheat is on.</param>
    /// <param name="otherScreenOpen">Whether another panel, the dialogue or the menu is open (the screen does not open over them).</param>
    /// <param name="canTake">Whether the bag has room for at least one of an item.</param>
    /// <param name="cellAt">The match under a point of the canvas (an index into <see cref="CreativeScreen.Matches"/>), or <see langword="null"/> (the layout's, from the game).</param>
    /// <param name="scrollRange">The grid's largest scroll and its page, in rows, for the canvas as it is now; <see langword="null"/> when the grid never scrolls.</param>
    /// <param name="swallow">The key that opened the screen is typed by the platform too, once: the text event must not take it.</param>
    public CreativePanel(CreativeScreen screen, SoundFrontend sound, Func<bool> enabled, Func<bool> otherScreenOpen, Func<ItemId, bool> canTake, Func<int, int, int?> cellAt, Func<(int Max, int Page)>? scrollRange, OpenKeySwallow swallow)
    {
        _screen = screen;
        _sound = sound;
        _enabled = enabled;
        _otherScreenOpen = otherScreenOpen;
        _canTake = canTake;
        _cellAt = cellAt;
        _scrollRange = scrollRange ?? (static () => (0, 1));
        _swallow = swallow;
    }

    /// <inheritdoc />
    public string Name => "creative";

    /// <inheritdoc />
    public bool IsOpen => _screen.IsOpen;

    /// <inheritdoc />
    public bool FreesMouse => true;

    /// <summary>The screen's state.</summary>
    public CreativeScreen Screen => _screen;

    /// <summary>Opens the screen, unless the cheat is off or another panel is open. Returns whether it is open.</summary>
    /// <param name="query">What the box starts with (a scripted run's), or <see langword="null"/>.</param>
    public bool Open(string? query = null)
    {
        if (!_enabled() || _otherScreenOpen())
        {
            return false;
        }

        _typed.Clear();
        _screen.Open(query);
        _swallow.Arm(char.ToLowerInvariant(InputKeys.Of("craftAnything").ToString()[0])); // the G that opened it is typed once as well
        return true;
    }

    /// <summary>Opens the screen from the key: the same as <see cref="Open"/>.</summary>
    public void OpenFromKey() => Open();

    /// <summary>Closes the screen.</summary>
    public void Close() => _screen.Close();

    /// <summary>The window's text event: a character typed while the screen is open waits for the frame's keys (G with an empty box closes before it is typed).</summary>
    /// <param name="typed">The character.</param>
    public void Type(char typed)
    {
        if (!_screen.IsOpen || _swallow.Take(typed))
        {
            return;
        }

        _typed.Enqueue(typed);
    }

    /// <summary>The screen's keys while it is open: Esc closes it; G closes it while the box is empty and Shift is not held; the characters typed this frame go into the box; Backspace and Delete edit it; the wheel, Up, Down, Page Up and Page Down scroll the grid.</summary>
    public void HandleInput(IInputFrame input)
    {
        ArgumentNullException.ThrowIfNull(input);
        if (input.Pressed(GameKey.Escape) || (input.Pressed(InputKeys.Of("craftAnything")) && !input.Shift && _screen.Query.Text.Length == 0))
        {
            _typed.Clear(); // the g typed with the key that closes the screen
            Close();
            return;
        }

        var entry = _screen.Query;
        while (_typed.Count > 0)
        {
            _ = entry.Insert(_typed.Dequeue());
        }

        var edits = _edits.Step(input);
        _ = edits.Backspace && entry.Backspace();
        _ = edits.Delete && entry.Delete();
        if (edits.Left)
        {
            entry.MoveLeft();
        }

        if (edits.Right)
        {
            entry.MoveRight();
        }

        _screen.Refresh();
        var (max, page) = _scrollRange();
        var rows = 0;
        if (input.Wheel != 0)
        {
            rows -= (input.Wheel > 0 ? 1 : -1) * Math.Max(1, (int)Math.Round(Math.Abs(input.Wheel) / 120.0)) * 2; // a notch up goes up two rows
        }

        rows += input.Pressed(GameKey.Down) ? 1 : 0;
        rows -= input.Pressed(GameKey.Up) ? 1 : 0;
        rows += input.Pressed(GameKey.PageDown) ? Math.Max(page, 1) : 0;
        rows -= input.Pressed(GameKey.PageUp) ? Math.Max(page, 1) : 0;
        if (rows != 0)
        {
            _screen.ScrollBy(rows, max);
        }
    }

    /// <summary>A click on a cell asks for one of its item in the next tick, or a full stack (its stack limit) with Shift held.</summary>
    public void Click(IInputFrame input)
    {
        ArgumentNullException.ThrowIfNull(input);
        if (!_enabled() || _cellAt(input.PointerX, input.PointerY) is not { } index || (uint)index >= (uint)_screen.Matches.Count)
        {
            return;
        }

        var definition = _screen.Matches[index].Definition;
        if (!_canTake(definition.Id))
        {
            _sound.Queue(SoundCue.CraftRefused); // soft: nothing fits
        }

        _pending.Enqueue((definition.Id, input.Shift ? definition.MaxStack : 1));
    }

    /// <summary>The gives asked for since the last tick, as the tick's commands (with the crafts: after the gathering, in the simulation's order).</summary>
    /// <param name="commands">The tick's commands.</param>
    public void TakeGives(List<VoxelCommand> commands)
    {
        ArgumentNullException.ThrowIfNull(commands);
        while (_pending.Count > 0)
        {
            var (item, count) = _pending.Dequeue();
            commands.Add(VoxelCommand.Give(item, count));
        }
    }
}
