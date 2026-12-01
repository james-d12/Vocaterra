using Vocaterra.Game.Core.Tests.TestSupport;
using Vocaterra.Game.Core.Water.Currents;
using Vocaterra.Game.Core.World;
using Vocaterra.Game.Core.World.Generation.Procedural;
using Vocaterra.Game.Core.World.Regions;
using Xunit.Abstractions;

namespace Vocaterra.Game.Core.Tests.World.Generation.Procedural;

/// <summary>G04: the procedural world's rivers flow, as the valley's river does (<see cref="RiverCurrents"/>): the water of a column of a river runs downstream along the reach of the drainage network it is nearest; lakes and the sea stand still.</summary>
[Trait(TestSpeed.Trait, TestSpeed.Slow)]
public sealed class ProceduralCurrentsTests(ITestOutputHelper output)
{
    private const int Half = 2048;

    public static TheoryData<ulong> Seeds => new() { 42UL, 7UL, 2026UL, 23141209312903129UL };

    [Theory]
    [MemberData(nameof(Seeds))]
    public void Given_TheWetColumnsOfAProceduralRiver_When_TheirCurrentIsRead_Then_ItRunsDownstreamAndLakesAndTheSeaStandStill(ulong seed)
    {
        var composition = WorldFactory.Compose(TestGame.Data, seed, RegionCatalog.Empty);
        var world = composition.Procedural.World;
        var currents = new ProceduralCurrents(world);
        var reaches = world.Ground.Reaches(-Half - 200, -Half - 200, Half + 200, Half + 200).ToList();
        var sea = world.SeaLevel;
        long river = 0, flowing = 0, downstream = 0, still = 0, stillMoving = 0;
        for (var z = -Half; z < Half; z += 2)
        {
            for (var x = -Half; x < Half; x += 2)
            {
                var shape = world.Height.Shape(x, z, world.Climate.At(x, z));
                if (!shape.Water)
                {
                    continue;
                }

                var flow = currents.At(x, z);
                if (shape.RiverWeight == 0 || shape.RiverWeight < shape.LakeWeight || shape.Surface <= sea)
                {
                    still++; // a lake's water, the sea's, and a river's that has met the sea
                    stillMoving += flow.IsZero ? 0 : 1;
                    continue;
                }

                if (world.Ground.RiverOf(x, z, world.Climate.At(x, z)) is not { Bed16: > 0 })
                {
                    continue; // water that is a river's only by the carve's fringe (a fringe of a lake it runs into): not in a channel
                }

                river++;
                if (flow.IsZero)
                {
                    continue;
                }

                flowing++;
                var reach = reaches.MinBy(r => DistanceSquared(x, z, r));
                var (dx, dz) = (reach.ToX - reach.FromX, reach.ToZ - reach.FromZ);
                downstream += ((long)flow.X * dx) + ((long)flow.Z * dz) > 0 ? 1 : 0;
            }
        }

        output.WriteLine($"seed {seed}: {river} wet columns in river channels, {flowing} with a current, {downstream} of them run downstream ({100.0 * downstream / Math.Max(1, river):0.0}% of the channel); {still} lake and sea columns, {stillMoving} with a current");
        Assert.True(river > 2000, $"{river} wet river columns");
        Assert.True(downstream * 100 >= river * 95, $"{downstream} of {river} river columns run downstream");
        Assert.True(still > 1000, $"{still} lake and sea columns");
        Assert.Equal(0, stillMoving);
    }

    [Fact]
    public void Given_AColumnOfALandmassNoOneHasRead_When_ItsCurrentIsAsked_Then_ItIsNoneAndNothingIsRead()
    {
        var world = WorldFactory.Compose(TestGame.Data, 42, RegionCatalog.Empty).Procedural.World;
        var currents = new ProceduralCurrents(world);
        Assert.False(world.Ground.IsWarm(2000, 2000));

        var flow = currents.At(2000, 2000); // the game loop asks for the push of the water under the player: it must never wait up to a second for a landmass

        Assert.Equal(FlowVector.Zero, flow);
        Assert.False(world.Ground.IsWarm(2000, 2000), "the answer read nothing");
    }

    private static long DistanceSquared(int x, int z, RiverReach r)
    {
        double ax = r.FromX, az = r.FromZ, bx = r.ToX, bz = r.ToZ;
        var (vx, vz) = (bx - ax, bz - az);
        var len2 = (vx * vx) + (vz * vz);
        var t = len2 == 0 ? 0 : Math.Clamp((((x - ax) * vx) + ((z - az) * vz)) / len2, 0, 1);
        var (qx, qz) = (ax + (t * vx) - x, az + (t * vz) - z);
        return (long)((qx * qx) + (qz * qz));
    }
}
