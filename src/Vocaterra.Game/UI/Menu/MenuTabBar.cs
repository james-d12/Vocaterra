using FontStashSharp;
using Vocaterra.Game.Core.Content;
using Vocaterra.Game.Core.Menu;
using Vocaterra.Game.Graphics;

namespace Vocaterra.Game.UI.Menu;

/// <summary>The measure of the settings page's tab labels, one function for the painter and the pointer's metrics so a click lands on the tab that is drawn.</summary>
public static class MenuTabBar
{
    /// <summary>The width of each tab's label in the font, in order.</summary>
    /// <param name="font">The font the page is drawn in, at its native size.</param>
    /// <param name="ui">The locale whose words the labels use.</param>
    /// <param name="tabs">The tabs.</param>
    public static IReadOnlyList<int> Widths(SpriteFontBase font, LocaleText ui, IReadOnlyList<SettingsTabPage> tabs) => [.. tabs.Select(tab => (int)Math.Ceiling(DrawHelpers.Width(font, ui.Ui(tab.LabelKey))))];
}
