namespace Vocaterra.Game.Core.Menu;

/// <summary>What is under the pointer on the menu's page: a button of the main page, a row of the settings, a tab of the settings page's tab bar, or the Back button.</summary>
/// <param name="Index">The button (a <see cref="MenuItem"/>) on the main page, the row's index in the shown tab's rows, or the tab's index; -1 for the Back button.</param>
/// <param name="OnTrack">Whether the pointer is on a slider row's track, so a click sets the value there.</param>
/// <param name="IsTab">Whether <paramref name="Index"/> is a tab of the tab bar.</param>
/// <param name="OnPrevious">Whether the pointer is on a choice row's "&lt;" arrow, so a click goes to the previous value rather than the next.</param>
public readonly record struct MenuHit(int Index, bool OnTrack = false, bool IsTab = false, bool OnPrevious = false)
{
    /// <summary>The Back button.</summary>
    public static MenuHit Back { get; } = new(-1);

    /// <summary>Whether this is the Back button.</summary>
    public bool IsBack => Index < 0;

    /// <summary>The hit of a tab.</summary>
    /// <param name="index">The tab's index.</param>
    public static MenuHit Tab(int index) => new(index, false, true);
}
