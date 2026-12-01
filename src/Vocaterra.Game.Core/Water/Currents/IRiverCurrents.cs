namespace Vocaterra.Game.Core.Water.Currents;

/// <summary>
/// The current of the rivers the voxels alone do not show (water-plan 4.6): source water has no level gradient, so a river's still-looking water would not move; a field of currents gives each column of a river the downstream direction of its stretch. The valley's river has one
/// built from its layout (<see cref="RiverCurrents"/>); the procedural world's rivers have one read from the drainage network (G04). Lakes, the sea and pools have none.
/// </summary>
public interface IRiverCurrents
{
    /// <summary>The downstream direction of the river's water in the column (a horizontal unit vector in <see cref="FlowVector.One"/>, or zero away from a river).</summary>
    /// <param name="x">The column.</param>
    /// <param name="z">The row.</param>
    FlowVector At(int x, int z);
}
