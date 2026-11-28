using Vocaterra.Game.Core.Tests.TestSupport;
using Vocaterra.Game.Core.World.Far;
using Vocaterra.Game.Core.World.Regions;
using Xunit.Abstractions;

namespace Vocaterra.Game.Core.Tests.World.Far;

/// <summary>
/// What one far call's scope allocates (B53, review finding 12): the scope's tables are sized from the columns the call samples, so a fine grid's scope is not a few megabytes of unused corner slots. The test prints the bytes a scope of each
/// kind of call allocates, and bounds them; the far digests (<see cref="FarSectionDigestTests"/>) pin that the answers do not change with the sizes.
/// </summary>
public sealed class FarScopeAllocationTests(ITestOutputHelper output)
{
    // The samples a grid of 16 x 16 cells asks for, as the model counts them: four finer columns a merged cell (levels 1 to 7), one a cell of level 0 or above the merges.
    public static TheoryData<int, bool, int> Kinds => new()
    {
        { 0, false, 16 * 16 },   // level 0: one column a cell
        { 2, false, 16 * 16 * 4 }, // level 2: a merge, the children's corners shared
        { 3, false, 16 * 16 * 4 }, // level 3: the same, eight blocks a cell
        { 4, true, 16 * 16 * 4 },  // level 4: a coarse merge, one nearest corner a column
        { 7, true, 16 * 16 },      // level 7: one column a cell, coarse
    };

    [Theory]
    [MemberData(nameof(Kinds))]
    public void Given_AGridOfACallsKind_When_ItsScopeIsMade_Then_ItAllocatesItsOwnNeedAndNoMore(int level, bool coarse, int samples)
    {
        var sampler = new FarTerrainSampler(ProceduralTestWorld.Source(42).World, RegionCatalog.Empty);
        var before = GC.GetAllocatedBytesForCurrentThread();
        var scope = sampler.NewScope(samples, coarse);
        var bytes = GC.GetAllocatedBytesForCurrentThread() - before;
        GC.KeepAlive(scope);
        output.WriteLine($"level {level} coarse {coarse} samples {samples}: {bytes} bytes");
        Assert.True(bytes <= 600_000, $"level {level}: {bytes} bytes (the corner table is sized on its need; the column tables take about 540 KB of a 1,024-sample scope)");
    }
}
