using Vocaterra.Game.Core.World.Options;

namespace Vocaterra.Game.Core.Title;

/// <summary>The short line the Load page shows for a world's terrain options (Q03): what the player moved off the defaults, in the words of <c>game/world-options.json</c>'s rows.</summary>
public static class TerrainSummary
{
    /// <summary>
    /// The options a world was made with, as a short line: each option off its default in the order of the rows, <c>Mountain height 150%</c>, or only the stop's name when the row has names (<c>Wide seas</c>),
    /// joined by commas. An id the rows lack and a value that is not on its grid or is the default are left out (a world made under other content).
    /// </summary>
    /// <param name="table">The bundle's terrain options.</param>
    /// <param name="terrain">The world's terrain values by option id (<c>world.json</c>), or <see langword="null"/> for the defaults.</param>
    /// <returns>The line, or <see langword="null"/> when no option is off its default.</returns>
    public static string? Of(TerrainOptionData table, IReadOnlyDictionary<string, int>? terrain)
    {
        ArgumentNullException.ThrowIfNull(table);
        if (terrain is not { Count: > 0 })
        {
            return null;
        }

        var parts = new List<string>();
        foreach (var row in table.Options)
        {
            if (terrain.TryGetValue(row.Id, out var value) && value != row.Default && row.OnGrid(value))
            {
                parts.Add(row.Labels.Count > 0 ? row.Show(value) : row.Label + " " + row.Show(value));
            }
        }

        return parts.Count == 0 ? null : string.Join(", ", parts);
    }
}
