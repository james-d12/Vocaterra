using Vocaterra.Game.Core.Input;
using Vocaterra.Game.Core.Screens;
using Vocaterra.Game.Core.Session;

namespace Vocaterra.Game.Core.Diary;

/// <summary>
/// Rules for the bedtime diary offer (DY05, diary-plan 3.1): before sleeping at a fire or bed, if the setting <c>Offer the diary at bedtime</c>
/// is on and the player has not yet written in the diary today (and has not already seen the offer today), the game shows one line:
/// <c>Write in your diary? (Enter / Esc)</c>. Pressing Enter opens the diary; pressing Esc sleeps as before.
/// </summary>
public static class BedtimeOffer
{
    /// <summary>Whether the bedtime offer should be shown before sleeping.</summary>
    /// <param name="settingOn">Whether the <c>Offer the diary at bedtime</c> setting is on.</param>
    /// <param name="session">The active session.</param>
    /// <param name="alreadyOfferedToday">Whether the bedtime offer was already shown on this village day.</param>
    public static bool ShouldOffer(bool settingOn, GuideSession session, bool alreadyOfferedToday)
    {
        ArgumentNullException.ThrowIfNull(session);
        return settingOn && !alreadyOfferedToday && session.DiaryJournal.ForDay(session.Day).Count == 0;
    }
}

/// <summary>
/// One-line bedtime offer overlay (DY05, diary-plan 3.1): takes Enter (open the diary) or Esc (sleep as before). Plain model; no engine type.
/// </summary>
public sealed class BedtimeOfferScreen : IScreen
{
    private Action? _onWrite;
    private Action? _onSleep;

    /// <inheritdoc />
    public string Name => "bedtime_offer";

    /// <inheritdoc />
    public bool IsOpen { get; private set; }

    /// <inheritdoc />
    public bool FreesMouse => false;

    /// <summary>Shows the one-line bedtime offer.</summary>
    /// <param name="onWrite">Called when the player presses Enter (opens the diary).</param>
    /// <param name="onSleep">Called when the player presses Esc (sleeps immediately).</param>
    public void Offer(Action onWrite, Action onSleep)
    {
        ArgumentNullException.ThrowIfNull(onWrite);
        ArgumentNullException.ThrowIfNull(onSleep);
        _onWrite = onWrite;
        _onSleep = onSleep;
        IsOpen = true;
    }

    /// <summary>Dismisses the bedtime offer without opening the diary or sleeping.</summary>
    public void Cancel()
    {
        IsOpen = false;
        _onWrite = null;
        _onSleep = null;
    }

    /// <inheritdoc />
    public void HandleInput(IInputFrame input)
    {
        ArgumentNullException.ThrowIfNull(input);
        if (!IsOpen)
        {
            return;
        }

        if (input.Pressed(GameKey.Enter))
        {
            var write = _onWrite;
            Cancel();
            write?.Invoke();
        }
        else if (input.Pressed(GameKey.Escape))
        {
            var sleep = _onSleep;
            Cancel();
            sleep?.Invoke();
        }
    }
}
