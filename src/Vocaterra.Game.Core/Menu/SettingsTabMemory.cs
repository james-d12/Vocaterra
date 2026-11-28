namespace Vocaterra.Game.Core.Menu;

/// <summary>
/// Which settings tab was open last, kept while the game runs (not in the settings file) so that reopening Settings, from the Esc menu or from the title, returns to it. The front-end owns one and
/// gives it to each menu it builds, so a menu rebuilt for another world or for the title keeps the choice.
/// </summary>
public sealed class SettingsTabMemory
{
    /// <summary>The tab last shown, or <see langword="null"/> before any was chosen.</summary>
    public SettingsTab? Last { get; set; }
}
