using Vocaterra.Game.Core.Input;
using Vocaterra.Game.Core.Screens;

namespace Vocaterra.Game.Core.Diary;

/// <summary>
/// The diary (DY01, diary-plan 3.1): its own key (<c>diary</c> in <see cref="ControlTable"/>) or the diary item, used with the right button, opens it; Esc or its key closes it.
/// It takes the keyboard while it is open, like the book (the player does not walk), and does not open while a lesson step or a conversation has the keyboard. The page
/// scrolls with Page Up and Page Down.
/// </summary>
public sealed class DiaryScreen : IScreen
{
    private readonly DiaryModel _diary;
    private readonly InputFocus _focus;
    private readonly Func<bool> _blocked;
    private readonly int _pageLines;

    /// <summary>Creates the diary's behaviour.</summary>
    /// <param name="diary">The diary's state.</param>
    /// <param name="focus">Where the keyboard goes (the diary takes it while open).</param>
    /// <param name="blocked">Whether a lesson step or a conversation holds the keyboard, so the diary stays shut.</param>
    /// <param name="pageLines">How many lines a Page Up or Page Down moves.</param>
    public DiaryScreen(DiaryModel diary, InputFocus focus, Func<bool> blocked, int pageLines = 8)
    {
        ArgumentNullException.ThrowIfNull(diary);
        ArgumentNullException.ThrowIfNull(focus);
        ArgumentNullException.ThrowIfNull(blocked);
        _diary = diary;
        _focus = focus;
        _blocked = blocked;
        _pageLines = pageLines;
    }

    /// <inheritdoc />
    public string Name => "diary";

    /// <inheritdoc />
    public bool IsOpen => _diary.IsOpen;

    /// <inheritdoc />
    public bool FreesMouse => true;

    /// <summary>Opens the diary unless it is open already or the keyboard is a lesson step's or a conversation's. Returns whether it is open now.</summary>
    /// <param name="force">Open it whatever holds the keyboard (a scripted run's <c>--diary</c> asks for it once its steps are done).</param>
    public bool Open(bool force = false)
    {
        if (_diary.IsOpen)
        {
            return true;
        }

        if (!force && (_focus.TextEntryActive || _blocked()))
        {
            return false;
        }

        _diary.Open();
        _focus.DiaryOpen = true;
        return true;
    }

    /// <summary>Closes the diary.</summary>
    public void Close()
    {
        _diary.Close();
        _focus.DiaryOpen = false;
    }

    /// <inheritdoc />
    public void HandleInput(IInputFrame input)
    {
        ArgumentNullException.ThrowIfNull(input);
        if (input.Pressed(GameKey.Escape) || input.Pressed(InputKeys.Of("diary")))
        {
            Close();
        }
        else if (input.Pressed(GameKey.PageDown) || input.Pressed(GameKey.Down))
        {
            _diary.Scroll(input.Pressed(GameKey.Down) ? 1 : _pageLines);
        }
        else if (input.Pressed(GameKey.PageUp) || input.Pressed(GameKey.Up))
        {
            _diary.Scroll(input.Pressed(GameKey.Up) ? -1 : -_pageLines);
        }
    }
}
