namespace Vocaterra.Game.Core.Water.Currents;

/// <summary>Two fields of currents read one after the other: the first's where it has a current, else the second's (G04: the valley's river first, the procedural rivers' beyond it).</summary>
/// <param name="First">The field read first.</param>
/// <param name="Second">The field read where the first has none.</param>
public sealed class CompositeCurrents(IRiverCurrents First, IRiverCurrents Second) : IRiverCurrents
{
    /// <inheritdoc />
    public FlowVector At(int x, int z)
    {
        var flow = First.At(x, z);
        return flow.IsZero ? Second.At(x, z) : flow;
    }
}
