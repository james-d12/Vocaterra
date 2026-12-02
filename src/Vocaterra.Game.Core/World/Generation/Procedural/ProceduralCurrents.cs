using Vocaterra.Game.Core.Water.Currents;

namespace Vocaterra.Game.Core.World.Generation.Procedural;

/// <summary>
/// The current of the procedural world's rivers (G04): in a column whose water is a river's (the column is in the channel of the river that leads there, over the sea's level, and no lake's say), the water runs downstream along the reach of the drainage network the column is
/// nearest, as the valley's river does (<see cref="RiverCurrents"/>). A lake, the sea, a bank and dry ground have none. Pure: it reads the height model, so it is the same wherever and whenever it is asked, and it never waits for a landmass (a column whose nodes are not read yet has none, and has one
/// when they are, as the water itself does).
/// </summary>
public sealed class ProceduralCurrents : IRiverCurrents
{
    private readonly GenerationWorld _world;

    internal ProceduralCurrents(GenerationWorld world) => _world = world;

    /// <inheritdoc />
    public FlowVector At(int x, int z)
    {
        var ground = _world.Ground;
        if (!ground.HasDrainage || !ground.IsWarm(x, z))
        {
            return FlowVector.Zero;
        }

        var climate = _world.Climate.At(x, z);
        var shape = _world.Height.Shape(x, z, climate);
        if (!shape.Water || shape.Surface <= _world.SeaLevel || shape.RiverWeight == 0 || shape.RiverWeight < shape.LakeWeight)
        {
            return FlowVector.Zero; // not water, the sea's (a river meets it at its level) or a lake's
        }

        return ground.RiverOf(x, z, climate) is { Bed16: > 0 } river ? new FlowVector(river.FlowX, 0, river.FlowZ) : FlowVector.Zero;
    }
}
