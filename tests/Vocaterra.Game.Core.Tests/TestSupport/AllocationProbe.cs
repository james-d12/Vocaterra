namespace Vocaterra.Game.Core.Tests.TestSupport;

/// <summary>
/// Counts what the calling thread allocates while a round of work runs, for the "allocates nothing" tests (K10). A one-off cost of the runtime (tiered JIT, OSR, call counting, a lazy static)
/// can land in a counted window on a slow machine, so the round is measured up to <see cref="MaxRounds"/> times and the smallest count is the answer: such a cost happens once and does not come back,
/// while an allocation the code makes on every call is in every round. Never a byte allowance; the answer is meant to be asserted equal to 0.
/// </summary>
internal static class AllocationProbe
{
    /// <summary>The most rounds measured; the run stops at the first round that allocates nothing.</summary>
    public const int MaxRounds = 6;

    /// <summary>The smallest number of bytes any round allocated on this thread (0 as soon as one round allocates nothing).</summary>
    public static long SmallestRound(Action round, int maxRounds = MaxRounds)
    {
        var smallest = long.MaxValue;
        for (var attempt = 0; attempt < maxRounds && smallest > 0; attempt++)
        {
            var before = GC.GetAllocatedBytesForCurrentThread();
            round();
            smallest = Math.Min(smallest, GC.GetAllocatedBytesForCurrentThread() - before);
        }

        return smallest;
    }
}
