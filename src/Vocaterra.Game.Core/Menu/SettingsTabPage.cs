namespace Vocaterra.Game.Core.Menu;

/// <summary>One tab of the settings page: its place, its label and the rows shown under it.</summary>
/// <param name="Tab">Which tab it is.</param>
/// <param name="Rows">The rows under the tab, headings and notes among them (the first is a subheading or a control, never a heading that repeats the tab's name).</param>
public sealed record SettingsTabPage(SettingsTab Tab, IReadOnlyList<MenuRow> Rows)
{
    /// <summary>The tab's id on the command line (<c>--settings-tab</c>): <c>sound</c>, <c>graphics</c>, <c>distance</c>, <c>interface</c>, <c>gameplay</c>, <c>speech</c> or <c>testing</c>.</summary>
    public string Id => SettingsTabs.Id(Tab);

    /// <summary>The locale's <c>ui.&lt;key&gt;</c> of the tab's label.</summary>
    public string LabelKey => SettingsTabs.LabelKey(Tab);
}
