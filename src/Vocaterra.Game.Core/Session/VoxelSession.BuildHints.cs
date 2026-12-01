using Vocaterra.Game.Core.Event;

namespace Vocaterra.Game.Core.Session;

public sealed partial class VoxelSession
{
    /// <summary>How long the same refusal stays quiet after its hint was shown, in ticks (four seconds, a toast's length), so a held or repeated button does not queue the same line again and again (K13).</summary>
    public const int BuildHintQuietTicks = 240;

    private string? _lastBuildHint;
    private long _lastBuildHintTick;

    // The hint for a refused placement (K13), or null for a reason live play cannot reach: the place button is only sent for a placeable item the player holds (NoBlock, NoItem).
    private static string? BuildHintFor(PlaceRefusal reason) => reason switch
    {
        PlaceRefusal.OutOfReach => "buildFar",
        PlaceRefusal.Occupied => "buildOccupied",
        PlaceRefusal.NoNeighbour => "buildNoNeighbour",
        PlaceRefusal.NoRoom => "buildNoRoom",
        PlaceRefusal.Overlaps => "buildOverlaps",
        PlaceRefusal.WrongGround => "buildWrongGround",
        _ => null,
    };

    private static string? ToggleHintFor(ToggleRefusal reason) => reason switch
    {
        ToggleRefusal.OutOfReach => "toggleFar",
        ToggleRefusal.WouldTrapPlayer => "toggleTrap",
        _ => null,
    };

    // Adds the hint unless the same one was added within BuildHintQuietTicks.
    private void NoteBuildHint(string? key, long tick)
    {
        if (key is null || (key == _lastBuildHint && tick >= _lastBuildHintTick && tick - _lastBuildHintTick < BuildHintQuietTicks))
        {
            return;
        }

        _lastBuildHint = key;
        _lastBuildHintTick = tick;
        _hints.Add(Locale.Ui(key));
    }
}
