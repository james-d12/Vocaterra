using System.Collections.Concurrent;
using Vocaterra.Game.Core.Tests.TestSupport;
using Vocaterra.Game.Core.World;
using Vocaterra.Game.Core.World.Climate;
using Vocaterra.Game.Core.World.Generation.Procedural;
using Xunit.Abstractions;

namespace Vocaterra.Game.Core.Tests.World.Generation.Procedural;

/// <summary>
/// Shared base for G04 river-channel tests, split into two seed pairs so xUnit runs them concurrently while keeping live memory within the 3 GB heap cap.
/// </summary>
public abstract class RiverChannelTestsBase(ITestOutputHelper output)
{
    private const int Half = 2560;
    private const int Step = 2;
    private const int Four = 4096;

    private static readonly ConcurrentDictionary<ulong, Lazy<Scan>> Scans = new();

    private static WorldGenData World => TestGame.Data.WorldGen;

    protected void AssertChannelColumnsAreWater(ulong seed)
    {
        var scan = Scans.GetOrAdd(seed, static s => new Lazy<Scan>(() => Scan.Of(s))).Value;

        output.WriteLine($"seed {seed}: {scan.Lowered} channel columns lowered by more than 2 blocks, {scan.LoweredWet} of them water ({100.0 * scan.LoweredWet / Math.Max(1, scan.Lowered):0.0}%); {scan.Channel} channel columns, {scan.ChannelWet} water; {scan.Banks} dry columns with a bank over them");

        Assert.True(scan.Lowered > 300, $"{scan.Lowered} columns lowered by more than 2 blocks inside a channel");
        Assert.True(scan.LoweredWet * 100 >= scan.Lowered * 98, $"{scan.LoweredWet} of {scan.Lowered} are water");
        Assert.True(scan.ChannelWet * 100 >= scan.Channel * 98, $"{scan.ChannelWet} of {scan.Channel} channel columns are water");
    }

    protected void AssertBanksHaveNoPoolsOrPits(ulong seed)
    {
        var scan = Scans.GetOrAdd(seed, static s => new Lazy<Scan>(() => Scan.Of(s))).Value;

        output.WriteLine($"seed {seed}: {scan.Banks} bank columns, {scan.Pools} wet columns outside a channel, {scan.Pits} dry columns under the river's level");

        Assert.True(scan.Banks > 1000, $"{scan.Banks} bank columns");
        Assert.Equal(0, scan.Pools); // water is exactly the channel: a river's water outside it would be a puddle in a bank
        Assert.Equal(0, scan.Pits); // a dry column under the water's level beside a river would be a hole in the bank
    }

    protected void AssertSourcesAreShallowStreams(ulong seed)
    {
        var model = new HeightModel(World, seed);
        var climate = new ClimateSampler(World, seed);
        var reaches = model.Reaches(-4096, -4096, 4096, 4096);
        var hasUpstream = new HashSet<(int, int)>(reaches.Select(static r => (r.ToX, r.ToZ)));
        var sources = reaches.Where(r => !hasUpstream.Contains((r.FromX, r.FromZ)) && Math.Abs(r.FromX) < 3800 && Math.Abs(r.FromZ) < 3800).ToList(); // not the rivers that run in over the edge of the area read
        var (measured, wide, deep, dry, under) = (0, 0, 0, 0, new List<int>());
        foreach (var source in sources.Where(static s => s.Area < World.Height.DrainageData!.SourceArea)) // a stream that begins with more ground draining into it than the source area is a lake's outflow, or the thin start of a small basin's river
        {
            var near = Enumerable.Range(0, 25 * 25).Select(i => (X: source.FromX - 12 + (i % 25), Z: source.FromZ - 12 + (i / 25))).Select(p => (p.X, p.Z, Shape: model.Shape(p.X, p.Z, climate.At(p.X, p.Z)))).ToList();
            if (near.Any(static p => p.Shape.LakeWeight > 0 || (p.Shape.Water && p.Shape.RiverWeight == 0)))
            {
                continue; // a stream that runs out of a lake has no spring, and the sea's water is not the stream's
            }

            measured++;
            Assert.True(model.RiverOf(source.FromX, source.FromZ, climate.At(source.FromX, source.FromZ)) is { Half16: <= 2 * 16, Bed16: <= 2 * 16 }, $"the stream at the source ({source.FromX}, {source.FromZ}) is wider than 4 blocks or deeper than 2");
            var wet = near.Where(static p => p.Shape.Water).ToList();
            if (wet.Count == 0)
            {
                dry++;
                continue;
            }

            // The widest run of water along each axis; a stream across an axis is as wide as its run, one aslant is up to a half again as wide, and the narrower of the two runs is the stream's width to within that.
            var (runX, runZ) = (0, 0);
            foreach (var row in wet.GroupBy(static p => p.Z))
            {
                runX = Math.Max(runX, Longest(row.Select(static p => p.X)));
            }

            foreach (var column in wet.GroupBy(static p => p.X))
            {
                runZ = Math.Max(runZ, Longest(column.Select(static p => p.Z)));
            }

            wide += Math.Min(runX, runZ) > 5 ? 1 : 0; // 4 blocks of water measure 5 across an axis when the stream runs aslant (the square root of two)
            deep += wet.Any(static p => p.Shape.WaterLevel - p.Shape.Height > 2) ? 1 : 0;
            under.AddRange(wet.Select(static p => p.Shape.NaturalHeight - p.Shape.WaterLevel));
        }

        under.Sort();
        var median = under.Count == 0 ? 0 : under[under.Count / 2];
        output.WriteLine($"seed {seed}: {sources.Count} sources, {measured} with no lake near; {dry} dry, {wide} wider than 4 blocks, {deep} deeper than 2; the water's surface is {median} under the natural ground at the median");

        Assert.True(measured >= 12, $"{measured} sources measured");
        Assert.True(dry * 100 <= measured * 5, $"{dry} of {measured} springs have no water");
        Assert.True(wide * 100 <= measured * 5, $"{wide} of {measured} sources are wider than 4 blocks");
        Assert.True(deep * 100 <= measured * 10, $"{deep} of {measured} springs have water deeper than 2 blocks"); // (a column the water is raised in, beside a step, stands a block deeper)
        Assert.InRange(median, 0, 3); // the surface of a spring's stream stands at (just under) the ground, not in a ravine
    }

    protected void AssertRiverNeverNarrowsOrRises(ulong seed)
    {
        var model = new HeightModel(World, seed);
        var climate = new ClimateSampler(World, seed);
        var reaches = model.Reaches(-4096, -4096, 4096, 4096);
        var hasUpstream = new HashSet<(int, int)>(reaches.Select(static r => (r.ToX, r.ToZ)));
        var sources = reaches.Where(r => !hasUpstream.Contains((r.FromX, r.FromZ)) && Math.Abs(r.FromX) < 3800 && Math.Abs(r.FromZ) < 3800).OrderByDescending(static r => r.Area).Take(100).ToList(); // not the rivers that run in over the edge of the area read
        var seaFade = World.Height.Rivers.SeaFadeTo * Four / 1000;
        var (rivers, widened, points) = (0, 0, 0);
        foreach (var source in sources)
        {
            var path = model.TraceRiver(source.FromX, source.FromZ, 4000);
            Assert.True(path.Count >= 2);
            Assert.All(path.Zip(path.Skip(1)), pair => Assert.True(pair.Second.Level <= pair.First.Level, $"the river from ({source.FromX}, {source.FromZ}) rises from {pair.First.Level} to {pair.Second.Level} at ({pair.Second.X}, {pair.Second.Z})"));
            var halves = new List<int>();
            var levels = new List<int>();
            foreach (var point in path.Where(static p => !p.Sea && !p.Lake))
            {
                var c = climate.At(point.X, point.Z);
                if (c.Continentalness < seaFade)
                {
                    break; // the open sea fades a river out, past its mouth
                }

                if (model.RiverOf(point.X, point.Z, c) is { } river && river.Half16 > 0)
                {
                    halves.Add(river.Half16);
                    var shape = model.Shape(point.X, point.Z, c);
                    if (shape.Water && shape.LakeWeight == 0)
                    {
                        levels.Add(shape.WaterLevel);
                    }
                }
            }

            if (halves.Count < 6)
            {
                continue;
            }

            rivers++;
            points += halves.Count;
            for (var i = 1; i < halves.Count; i++)
            {
                Assert.True(halves[i] >= halves[i - 1], $"the river from ({source.FromX}, {source.FromZ}) narrows from {halves[i - 1] / 8.0:0.0} to {halves[i] / 8.0:0.0} blocks at its node {i}");
            }

            for (var i = 1; i < levels.Count; i++)
            {
                Assert.True(levels[i] <= levels[i - 1], $"the water of the river from ({source.FromX}, {source.FromZ}) rises from {levels[i - 1]} to {levels[i]}");
            }

            widened += halves[^1] > halves[0] * 2 ? 1 : 0;
        }

        output.WriteLine($"seed {seed}: {rivers} rivers followed, {points} node widths, {widened} at least twice as wide at the end as at the spring");
        Assert.True(rivers >= 10, $"{rivers} rivers measured");
        Assert.True(widened >= rivers * 8 / 10, $"{widened} of {rivers} rivers widen to twice their width at the spring or more");
    }

    private static int Longest(IEnumerable<int> values)
    {
        var sorted = values.Order().ToList();
        int best = 0, run = 0;
        for (var i = 0; i < sorted.Count; i++)
        {
            run = i > 0 && sorted[i] == sorted[i - 1] + 1 ? run + 1 : 1;
            best = Math.Max(best, run);
        }

        return best;
    }

    /// <summary>The counts of one pass over a few kilometres of a seed's land.</summary>
    private sealed class Scan
    {
        public long Lowered { get; private set; }

        public long LoweredWet { get; private set; }

        public long Channel { get; private set; }

        public long ChannelWet { get; private set; }

        public long Banks { get; private set; }

        public long Pools { get; private set; }

        public long Pits { get; private set; }

        public static Scan Of(ulong seed)
        {
            var model = new HeightModel(World, seed);
            var climate = new ClimateSampler(World, seed);
            var sea = World.Vertical.SeaLevel;
            var n = (2 * Half) / Step;
            var scan = new Scan();
            var sync = new object();
            _ = Parallel.For(0, n, new ParallelOptions { MaxDegreeOfParallelism = 2 }, j =>
            {
                long lowered = 0, loweredWet = 0, channel = 0, channelWet = 0, banks = 0, pools = 0, pits = 0;
                for (var i = 0; i < n; i++)
                {
                    var (x, z) = (-Half + (i * Step), -Half + (j * Step));
                    var c = climate.At(x, z);
                    var shape = model.Shape(x, z, c);
                    if (shape.RiverWeight == 0 || shape.LakeWeight > 0 || shape.Surface <= sea)
                    {
                        continue; // no river, a lake's say, or the sea's level (a river's mouth is the sea's)
                    }

                    var inChannel = model.RiverOf(x, z, c) is { Bed16: > 0 };
                    if (inChannel)
                    {
                        channel++;
                        channelWet += shape.Water ? 1 : 0;
                        if (shape.NaturalHeight - shape.Height > 2)
                        {
                            lowered++;
                            loweredWet += shape.Water ? 1 : 0;
                        }
                    }
                    else
                    {
                        banks++;
                        pools += shape.Water ? 1 : 0;
                        pits += !shape.Water && shape.Height < shape.Surface ? 1 : 0;
                    }
                }

                lock (sync)
                {
                    scan.Lowered += lowered;
                    scan.LoweredWet += loweredWet;
                    scan.Channel += channel;
                    scan.ChannelWet += channelWet;
                    scan.Banks += banks;
                    scan.Pools += pools;
                    scan.Pits += pits;
                }
            });
            return scan;
        }
    }
}

/// <summary>G04 river-channel tests on seeds 42 and 7.</summary>
[Trait(TestSpeed.Trait, TestSpeed.Slow)]
public sealed class RiverChannelTests(ITestOutputHelper output) : RiverChannelTestsBase(output)
{
    public static TheoryData<ulong> Seeds => new() { 42UL, 7UL };

    [Theory]
    [MemberData(nameof(Seeds))]
    public void Given_ASeed_When_ColumnsInTheChannelOfARiverAreRead_Then_AtLeast98PercentOfTheOnesItLoweredByMoreThanTwoBlocksAreWater(ulong seed) => AssertChannelColumnsAreWater(seed);

    [Theory]
    [MemberData(nameof(Seeds))]
    public void Given_ASeed_When_TheBanksOfTheRiversAreRead_Then_NoPoolLiesInOneAndNoDryColumnLiesUnderTheRiversLevel(ulong seed) => AssertBanksHaveNoPoolsOrPits(seed);

    [Theory]
    [MemberData(nameof(Seeds))]
    public void Given_TheSourcesOfASeed_When_TheirWaterIsMeasured_Then_EachIsAShallowStreamOfAtMostFourBlocksWhichSitsJustUnderTheGround(ulong seed) => AssertSourcesAreShallowStreams(seed);

    [Theory]
    [MemberData(nameof(Seeds))]
    public void Given_ARiverFollowedFromItsSource_When_ItsWaterIsMeasuredDownstream_Then_TheChannelNeverNarrowsAndTheLevelNeverRises(ulong seed) => AssertRiverNeverNarrowsOrRises(seed);
}

/// <summary>G04 river-channel tests on seed 2026 and the owner seed (separate class for xUnit parallelism within the 3 GB heap cap).</summary>
[Trait(TestSpeed.Trait, TestSpeed.Slow)]
public sealed class RiverChannelMoreSeedsTests(ITestOutputHelper output) : RiverChannelTestsBase(output)
{
    public static TheoryData<ulong> Seeds => new() { 2026UL, 23141209312903129UL };

    [Theory]
    [MemberData(nameof(Seeds))]
    public void Given_ASeed_When_ColumnsInTheChannelOfARiverAreRead_Then_AtLeast98PercentOfTheOnesItLoweredByMoreThanTwoBlocksAreWater(ulong seed) => AssertChannelColumnsAreWater(seed);

    [Theory]
    [MemberData(nameof(Seeds))]
    public void Given_ASeed_When_TheBanksOfTheRiversAreRead_Then_NoPoolLiesInOneAndNoDryColumnLiesUnderTheRiversLevel(ulong seed) => AssertBanksHaveNoPoolsOrPits(seed);

    [Theory]
    [MemberData(nameof(Seeds))]
    public void Given_TheSourcesOfASeed_When_TheirWaterIsMeasured_Then_EachIsAShallowStreamOfAtMostFourBlocksWhichSitsJustUnderTheGround(ulong seed) => AssertSourcesAreShallowStreams(seed);

    [Theory]
    [MemberData(nameof(Seeds))]
    public void Given_ARiverFollowedFromItsSource_When_ItsWaterIsMeasuredDownstream_Then_TheChannelNeverNarrowsAndTheLevelNeverRises(ulong seed) => AssertRiverNeverNarrowsOrRises(seed);
}
