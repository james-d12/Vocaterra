using System.Diagnostics.CodeAnalysis;

namespace Vocaterra.Game.Core.Menu;

/// <summary>The names of the settings tabs: the id a scripted run gives (<c>--settings-tab</c>) and the locale key of the label.</summary>
public static class SettingsTabs
{
    /// <summary>Every tab's id, in tab order.</summary>
    public static IReadOnlyList<string> Ids { get; } = [.. Enum.GetValues<SettingsTab>().Select(Id)];

    /// <summary>The id of a tab (lower case).</summary>
    /// <param name="tab">The tab.</param>
    public static string Id(SettingsTab tab) => tab switch
    {
        SettingsTab.Sound => "sound",
        SettingsTab.Graphics => "graphics",
        SettingsTab.Distance => "distance",
        SettingsTab.Interface => "interface",
        SettingsTab.Language => "language",
        SettingsTab.Gameplay => "gameplay",
        SettingsTab.Speech => "speech",
        _ => "testing",
    };

    /// <summary>The locale key (<c>ui.&lt;key&gt;</c>) of a tab's label.</summary>
    /// <param name="tab">The tab.</param>
    public static string LabelKey(SettingsTab tab) => "tab" + tab;

    /// <summary>Reads a tab's id.</summary>
    /// <param name="id">The id.</param>
    /// <param name="tab">The tab.</param>
    public static bool TryParse(string? id, [NotNullWhen(true)] out SettingsTab? tab)
    {
        foreach (var candidate in Enum.GetValues<SettingsTab>())
        {
            if (string.Equals(Id(candidate), id, StringComparison.Ordinal))
            {
                tab = candidate;
                return true;
            }
        }

        tab = null;
        return false;
    }
}
