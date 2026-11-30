namespace Vocaterra.Game.Core.Tests.TestSupport;

/// <summary>The allocation probe (K10) catches an allocation made on every call and forgives one made once.</summary>
public sealed class AllocationProbeTests
{
    private static object? sink;

    [Fact]
    public void Given_ARoundThatAllocatesOnEveryCall_When_Measured_Then_EveryRoundCountsAndTheSmallestIsNotZero()
    {
        var rounds = 0;

        var smallest = AllocationProbe.SmallestRound(() =>
        {
            rounds++;
            for (var i = 0; i < 100; i++)
            {
                sink = new byte[64];
            }
        });

        Assert.Equal(AllocationProbe.MaxRounds, rounds);
        Assert.True(smallest >= 100 * 64);
    }

    [Fact]
    public void Given_ARoundThatAllocatesOnlyTheFirstTime_When_Measured_Then_ALaterRoundIsZeroAndTheRunStopsThere()
    {
        var rounds = 0;

        var smallest = AllocationProbe.SmallestRound(() =>
        {
            if (rounds++ < 2)
            {
                sink = new byte[4096];
            }
        });

        Assert.Equal(0, smallest);
        Assert.Equal(3, rounds);
    }

    [Fact]
    public void Given_ARoundThatNeverAllocates_When_Measured_Then_ItRunsOnce()
    {
        var rounds = 0;

        Assert.Equal(0, AllocationProbe.SmallestRound(() => rounds++));
        Assert.Equal(1, rounds);
    }
}
