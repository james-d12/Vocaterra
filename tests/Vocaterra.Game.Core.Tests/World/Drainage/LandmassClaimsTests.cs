using Vocaterra.Game.Core.World.Drainage;

namespace Vocaterra.Game.Core.Tests.World.Drainage;

/// <summary>
/// B50: the claim table that lets a landmass be read by one thread at a time. The first version hung the gate's test host for 16 hours: a reader that had taken another over met a second node the other still held, saw "held by a reader with a winner",
/// and gave up for it, while the other gave up for it in turn; both started again and could replay the race for ever. These tests run the protocol on one thread, an interleaving at a time, so a livelock is a failed bound and not a hang.
/// </summary>
public sealed class LandmassClaimsTests
{
    [Fact]
    public void Given_AReaderThatTookAnotherOverAtOneNode_When_ItMeetsASecondNodeTheOtherHolds_Then_ItGoesOnInsteadOfWaitingForIt()
    {
        var claims = new LandmassClaims();
        var larger = new LandmassReader(20);
        var smaller = new LandmassReader(10);
        Assert.Equal(ClaimResult.Held, claims.Claim(larger, 1, out _));
        Assert.Equal(ClaimResult.Held, claims.Claim(larger, 2, out _));

        Assert.Equal(ClaimResult.Held, claims.Claim(smaller, 1, out _)); // takes the larger over, and its claim
        var second = claims.Claim(smaller, 2, out var holder);

        Assert.Equal(ClaimResult.Held, second); // the old rule said Yield to the larger one, which then yielded to this one
        Assert.Null(holder);
        Assert.Same(smaller, claims.TakenOverBy(larger));
        Assert.Same(smaller, claims.Commit(larger)); // the larger one cannot commit: it stops
        Assert.Null(claims.Commit(smaller));
        claims.End(larger); // the larger one's end leaves the smaller one's claims alone
        Assert.Equal(2, claims.Count);
        claims.End(smaller);
        Assert.Equal(0, claims.Count);
    }

    [Fact]
    public void Given_AHolderTakenOverByAnotherReader_When_ASmallerThirdReaderMeetsItsNode_Then_TheThirdTakesTheClaimInsteadOfYieldingToIt()
    {
        // The livelock the simulation found in the second version: the third reader waited for the dead holder, while the reader that took the holder over waited for the third (which had the smaller key).
        var claims = new LandmassClaims();
        var (holder, taker, third) = (new LandmassReader(30), new LandmassReader(20), new LandmassReader(10));
        _ = claims.Claim(holder, 1, out _);
        _ = claims.Claim(taker, 1, out _);

        Assert.Equal(ClaimResult.Held, claims.Claim(third, 1, out var blocker));
        Assert.Null(blocker);
        claims.End(holder);
        Assert.Equal(1, claims.Count);
    }

    [Fact]
    public void Given_AHolderThatCommittedOrHasASmallerKeyOrTheSameKey_When_AReaderMeetsItsNode_Then_TheReaderYieldsToIt()
    {
        var claims = new LandmassClaims();
        var committed = new LandmassReader(5);
        _ = claims.Claim(committed, 1, out _);
        Assert.Null(claims.Commit(committed));
        Assert.Equal(ClaimResult.Yield, claims.Claim(new LandmassReader(1), 1, out var holder)); // even with a smaller key
        Assert.Same(committed, holder);

        var smaller = new LandmassReader(3);
        _ = claims.Claim(smaller, 2, out _);
        Assert.Equal(ClaimResult.Yield, claims.Claim(new LandmassReader(9), 2, out holder));
        Assert.Same(smaller, holder);

        var same = new LandmassReader(7);
        _ = claims.Claim(same, 3, out _);
        Assert.Equal(ClaimResult.Yield, claims.Claim(new LandmassReader(7), 3, out _));
        Assert.Equal(ClaimResult.Proceed, claims.Claim(same, 3, out _)); // a reader's own claim is no conflict

        claims.End(committed);
        claims.End(smaller);
        claims.End(same);
        Assert.Equal(0, claims.Count);
    }

    // A reader's life in the simulation: it walks the landmass's nodes from its own place, claims each, commits, floods for a few steps and publishes; on a yield or a takeover it ends, waits for the reader it
    // met to end, and starts again unless the landmass is published.
    private sealed class Sim(LandmassClaims claims, long key, int nodes, int offset)
    {
        private LandmassReader _reader = new(key);
        private LandmassReader? _waitingFor;
        private int _next;
        private int _flood = -1;
        public bool Finished { get; private set; }
        public int Restarts { get; private set; }

        public bool CanRun(bool published) => !Finished && (_waitingFor is null || _waitingFor.Done.IsSet || published);

        public void Step(ref bool published)
        {
            if (_waitingFor is not null)
            {
                _waitingFor = null;
                if (published)
                {
                    Finished = true;
                    return;
                }

                _reader = new LandmassReader(key);
                _next = 0;
                Restarts++;
                return;
            }

            if (_flood >= 0)
            {
                if (++_flood >= 3)
                {
                    published = true;
                    claims.End(_reader);
                    Finished = true;
                }

                return;
            }

            if (claims.TakenOverBy(_reader) is { } over)
            {
                Yield(over);
                return;
            }

            if (_next < nodes)
            {
                var node = (_next + offset) % nodes;
                _next++;
                if (claims.Claim(_reader, node, out var holder) == ClaimResult.Yield)
                {
                    Yield(holder!);
                }

                return;
            }

            if (claims.Commit(_reader) is { } winner)
            {
                Yield(winner);
                return;
            }

            _flood = 0;
        }

        private void Yield(LandmassReader other)
        {
            claims.End(_reader);
            _waitingFor = other;
        }
    }

    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(5)]
    public void Given_ReadersOfOneLandmassStartedInEveryInterleaving_When_TheyRunStepByStep_Then_EveryOneFinishesWithinABoundAndNoClaimIsLeft(int readers)
    {
        const int Nodes = 6;
        const int StepBound = 5_000;
        for (var seed = 1; seed <= 3000; seed++)
        {
            var claims = new LandmassClaims();
            var state = (ulong)seed * 6364136223846793005UL + 1442695040888963407UL;
            int Next(int n)
            {
                state = (state * 6364136223846793005UL) + 1442695040888963407UL;
                return (int)((state >> 33) % (ulong)n);
            }

            var sims = Enumerable.Range(0, readers).Select(r => new Sim(claims, 100 + (10L * Next(4)) + r, Nodes, Next(Nodes))).ToList();
            var published = false;
            var steps = 0;
            while (sims.Any(s => !s.Finished))
            {
                var runnable = sims.Where(s => s.CanRun(published)).ToList();
                Assert.True(runnable.Count > 0, $"seed {seed}: nobody can run: a circular wait");
                runnable[seed % 2 == 0 ? Next(runnable.Count) : steps % runnable.Count].Step(ref published); // even seeds: a random interleaving; odd seeds: strict alternation, the adversarial one
                Assert.True(++steps < StepBound, $"seed {seed}, {readers} readers: not finished after {steps} steps (a livelock); restarts {string.Join(",", sims.Select(s => s.Restarts))}");
            }

            Assert.Equal(0, claims.Count);
        }
    }
}
