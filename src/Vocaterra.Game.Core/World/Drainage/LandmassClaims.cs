namespace Vocaterra.Game.Core.World.Drainage;

/// <summary>
/// One read of a landmass, as the claim table sees it (B50): where it started, the nodes it holds, and how its look for the landmass's nodes ended.
/// </summary>
internal sealed class LandmassReader(long start)
{
    /// <summary>The key of the node the read started from.</summary>
    public long Start { get; } = start;

    /// <summary>The nodes this reader holds in the table.</summary>
    public List<long> Claims { get; } = [];

    /// <summary>Set when the read has ended (finished, or given up) and its claims are released.</summary>
    public ManualResetEventSlim Done { get; } = new();

    /// <summary>null while the reader looks for the landmass's nodes; itself once it has committed to flood; another reader that took the landmass over from it. Read and written under the table's lock.</summary>
    public LandmassReader? Winner { get; set; }
}

/// <summary>What <see cref="LandmassClaims.Claim"/> decided for one node.</summary>
internal enum ClaimResult
{
    /// <summary>The reader holds the node now (it found it free, or took it from a holder that has been taken over, which stops at its next look).</summary>
    Held = 0,

    /// <summary>The node is this reader's own claim already: go on.</summary>
    Proceed = 1,

    /// <summary>Stop: the node is held by a reader that goes on (it has committed, or is still looking and has the smaller key or the same one); wait for its end and look again.</summary>
    Yield = 2,
}

/// <summary>
/// The table that lets a landmass be read by one thread at a time (B50, the LOD review's finding 6). A reader claims each land node it finds. On meeting a node another reader holds: a holder that has committed, or one still looking with a smaller (or the same)
/// start key, makes this reader yield; a holder still looking with a greater key is taken over (its Winner is set to this reader), and so is a holder already taken over by anyone: this reader takes the claim from it, since it will stop at its next look and never
/// floods. Two earlier rules hung the gate's test host for 16 hours or livelocked in simulation: giving up for a holder this reader had taken over itself (both then gave up for each other), and giving up for a holder taken over by another reader
/// (the reader that took it over gave up for this one in turn). Progress: a reader waits only after its read has ended and its claims are released, so no wait is circular; a reader yields only to one that has committed (it floods and ends) or that is
/// looking with a smaller key, so the discovering reader with the smallest key never yields to a discovering reader: it commits and finishes, and the ones that waited for it find the landmass built.
/// </summary>
internal sealed class LandmassClaims
{
    private readonly object _gate = new(); // one lock for the table and every reader's Winner: each call is a few dictionary operations
    private readonly Dictionary<long, LandmassReader> _held = [];

    /// <summary>How many nodes are held by reads that have not ended.</summary>
    public int Count
    {
        get
        {
            lock (_gate)
            {
                return _held.Count;
            }
        }
    }

    /// <summary>A reader meets a land node.</summary>
    /// <param name="me">The reader.</param>
    /// <param name="key">The node's key.</param>
    /// <param name="holder">With <see cref="ClaimResult.Yield"/>, the reader to wait for.</param>
    /// <returns>What the reader does.</returns>
    public ClaimResult Claim(LandmassReader me, long key, out LandmassReader? holder)
    {
        holder = null;
        lock (_gate)
        {
            if (!_held.TryGetValue(key, out var other))
            {
                _held[key] = me;
                me.Claims.Add(key);
                return ClaimResult.Held;
            }

            if (ReferenceEquals(other, me))
            {
                return ClaimResult.Proceed;
            }

            // A holder that was taken over (by this reader or another) stops at its next look and never floods, so its claim means nothing: it is taken over by this reader. A holder still looking is taken over when this reader has the smaller key.
            // Only a holder that has committed, or that is looking with a smaller (or the same) key, is yielded to.
            if (other.Winner is null && me.Start < other.Start)
            {
                other.Winner = me;
            }

            if (other.Winner is not null && !ReferenceEquals(other.Winner, other))
            {
                _held[key] = me;
                me.Claims.Add(key);
                return ClaimResult.Held;
            }

            holder = other;
            return ClaimResult.Yield;
        }
    }

    /// <summary>Whether another reader took this one over, and which.</summary>
    /// <param name="me">The reader.</param>
    /// <returns>The reader to wait for, or <see langword="null"/>.</returns>
    public LandmassReader? TakenOverBy(LandmassReader me)
    {
        lock (_gate)
        {
            return me.Winner is { } by && !ReferenceEquals(by, me) ? by : null;
        }
    }

    /// <summary>The reader has all the landmass's nodes: from now no other reader takes it over.</summary>
    /// <param name="me">The reader.</param>
    /// <returns>The reader that took this one over first, or <see langword="null"/> when it is committed.</returns>
    public LandmassReader? Commit(LandmassReader me)
    {
        lock (_gate)
        {
            me.Winner ??= me;
            return ReferenceEquals(me.Winner, me) ? null : me.Winner;
        }
    }

    /// <summary>The reader's read has ended: its claims go, then waiters are woken.</summary>
    /// <param name="me">The reader.</param>
    public void End(LandmassReader me)
    {
        lock (_gate)
        {
            foreach (var key in me.Claims)
            {
                if (_held.TryGetValue(key, out var holder) && ReferenceEquals(holder, me))
                {
                    _ = _held.Remove(key); // only if still this reader's: a claim taken over by another reader stays with it
                }
            }
        }

        me.Done.Set();
    }
}
