namespace Vocaterra.Game.Core.Diary;

/// <summary>
/// The diary screen's state (DY01): whether it is open and how far its left page is scrolled. It is opened by its key and by using the diary item (both call
/// <see cref="DiaryScreen.Open"/>), and takes the keyboard while it is open. Plain values; no clock.
/// </summary>
public sealed class DiaryModel
{
    /// <summary>Whether the diary is on screen.</summary>
    public bool IsOpen { get; private set; }

    /// <summary>The first line of the left page on screen (lines, not pixels).</summary>
    public int Offset { get; private set; }

    /// <summary>Opens the diary at the top of its list.</summary>
    public void Open()
    {
        IsOpen = true;
        Offset = 0;
    }

    /// <summary>Closes the diary.</summary>
    public void Close() => IsOpen = false;

    /// <summary>Scrolls the left page by lines (negative is up); <see cref="ClampTo"/> keeps it on the list.</summary>
    /// <param name="lines">How many lines.</param>
    public void Scroll(int lines) => Offset = Math.Max(0, Offset + lines);

    /// <summary>Keeps the scroll on the list: the offset never leaves the last full page.</summary>
    /// <param name="count">How many lines the page lists.</param>
    /// <param name="visible">How many fit on screen.</param>
    public void ClampTo(int count, int visible) => Offset = Math.Clamp(Offset, 0, Math.Max(0, count - Math.Max(1, visible)));
}
