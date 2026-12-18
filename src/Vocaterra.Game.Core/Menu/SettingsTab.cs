namespace Vocaterra.Game.Core.Menu;

/// <summary>The tabs of the settings page (Q06), in the order the tab bar shows them.</summary>
public enum SettingsTab
{
    /// <summary>The five volumes.</summary>
    Sound,

    /// <summary>Quality, field of view, blur, view effects, the shaders and effects, and the notes on what needs a restart.</summary>
    Graphics,

    /// <summary>The view distance, the far view and the worker threads.</summary>
    Distance,

    /// <summary>The text size and the mouse.</summary>
    Interface,

    /// <summary>Language support in conversations.</summary>
    Language,

    /// <summary>The needs and the cheats.</summary>
    Gameplay,

    /// <summary>The speech models: what is installed and the download (G03; absent in a run with no downloads, a scripted run).</summary>
    Speech,

    /// <summary>The testing section (left out of a playtest and of the title).</summary>
    Testing,
}
