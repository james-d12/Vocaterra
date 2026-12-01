using Vocaterra.Game.Core.Mathematics;
using Vocaterra.Game.Core.Voxel;
using Vocaterra.Game.Core.Water.Flow;

namespace Vocaterra.Game.Core.Simulation;

/// <summary>
/// Leaves fall when their tree is gone. A leaf is held up while a piece of wood (a trunk of any species, or a log) lies within <see cref="Reach"/> steps of it through
/// face-touching leaves; the generated crowns all lie within 5. When wood or leaves leave a cell, the leaves round it are checked, and each one that is no longer held up
/// is queued to fall: it turns to air after a delay of its own, between <see cref="MinDelay"/> and <see cref="MinDelay"/> + <see cref="Spread"/> ticks, so a felled
/// tree's crown thins out over a second or two rather than vanishing at once or hanging in the air. Like <see cref="FlowSimulation"/> it is a
/// <see cref="IBlockChangeListener"/> of the grid, steps on a fixed interval, reads no clock and draws no random numbers: the delay is a hash of the cell.
/// </summary>
/// <remarks>
/// Its own removals wake nothing: a leaf that is not held up never lies on another leaf's path to wood (that path would hold it up too), so taking it away leaves every other
/// leaf as it was. A queued leaf is checked again when it falls due, so wood put back in time saves it.
/// </remarks>
public sealed class LeafDecay : IBlockChangeListener
{
    /// <summary>The most steps through leaves from a leaf to the wood that holds it up.</summary>
    public const int Reach = 6;

    /// <summary>The ticks between two decay steps (60 ticks a second): the falling leaves are drawn in batches, twenty a second.</summary>
    public const int StepInterval = 3;

    /// <summary>The shortest wait, in ticks, from the cut to a leaf's fall.</summary>
    public const int MinDelay = 12;

    /// <summary>How many ticks the leaves' falls are spread over after <see cref="MinDelay"/>.</summary>
    public const int Spread = 120;

    /// <summary>The most queued leaves one step looks at; the rest wait for the next step.</summary>
    public const int Budget = 512;

    private static readonly (int X, int Y, int Z)[] Sides = [(1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, -1, 0), (0, 0, 1), (0, 0, -1)];

    private readonly VoxelGrid _grid;
    private readonly Func<long> _now;
    private readonly HashSet<BlockPos> _seen = [];
    private readonly Queue<(BlockPos Cell, int Depth)> _frontier = new();
    private readonly List<BlockPos> _near = [];
    private bool _stepping;

    /// <summary>Creates the decay over a grid. The caller registers it with the grid's listeners.</summary>
    /// <param name="grid">The world.</param>
    /// <param name="now">The simulation's current tick; a leaf's delay is counted from it.</param>
    public LeafDecay(VoxelGrid grid, Func<long> now)
    {
        ArgumentNullException.ThrowIfNull(grid);
        ArgumentNullException.ThrowIfNull(now);
        _grid = grid;
        _now = now;
    }

    /// <summary>The leaves waiting to fall, and the tick each falls due.</summary>
    public FlowQueue Queue { get; } = new();

    /// <summary>Whether the block holds leaves up: a trunk of any species or a log.</summary>
    public static bool IsWood(BlockId block) => BlockDefinition.IsTrunk(block) || block == BlockId.OakLog;

    /// <summary>The tick a leaf found loose at <paramref name="tick"/> falls due: a delay of its own (a hash of the cell), rounded up to a decay step.</summary>
    public static long DueFor(BlockPos cell, long tick)
    {
        var hash = WorldRng.Mix(((ulong)(uint)cell.X << 40) ^ ((ulong)(uint)cell.Z << 16) ^ (uint)cell.Y);
        var due = tick + MinDelay + (long)(hash % Spread);
        return (due + StepInterval - 1) / StepInterval * StepInterval;
    }

    /// <summary>Whether the leaf at <paramref name="cell"/> is held up: wood lies within <see cref="Reach"/> steps of it through leaves. A cell without leaves is not.</summary>
    public bool IsHeld(BlockPos cell)
    {
        if (!BlockDefinition.IsLeaves(_grid.GetBlock(cell.X, cell.Y, cell.Z)))
        {
            return false;
        }

        _seen.Clear();
        _frontier.Clear();
        _seen.Add(cell);
        _frontier.Enqueue((cell, 1));
        while (_frontier.TryDequeue(out var entry))
        {
            foreach (var (dx, dy, dz) in Sides)
            {
                var next = new BlockPos(entry.Cell.X + dx, entry.Cell.Y + dy, entry.Cell.Z + dz);
                var block = _grid.GetBlock(next.X, next.Y, next.Z);
                if (IsWood(block))
                {
                    return true;
                }

                if (entry.Depth < Reach && BlockDefinition.IsLeaves(block) && _seen.Add(next))
                {
                    _frontier.Enqueue((next, entry.Depth + 1));
                }
            }
        }

        return false;
    }

    /// <summary>
    /// Runs the decay step of a tick: nothing unless <paramref name="tick"/> is a multiple of <see cref="StepInterval"/>. Each leaf due by then that is still loose turns
    /// to air. Returns how many fell.
    /// </summary>
    public int Step(long tick)
    {
        if (tick % StepInterval != 0 || Queue.Count == 0)
        {
            return 0;
        }

        var fallen = 0;
        var looked = 0;
        _stepping = true;
        try
        {
            while (looked < Budget && Queue.TryDequeue(tick, out var entry))
            {
                looked++;
                var p = entry.Position;
                if (BlockDefinition.IsLeaves(_grid.GetBlock(p.X, p.Y, p.Z)) && !IsHeld(p) && _grid.SetBlock(p.X, p.Y, p.Z, BlockId.Air))
                {
                    fallen++;
                }
            }
        }
        finally
        {
            _stepping = false;
        }

        return fallen;
    }

    /// <inheritdoc />
    public void OnBlockChanged(BlockChange change)
    {
        if (_stepping || !Loosens(change))
        {
            return; // the step's own removals loosen nothing (see the remarks); other changes do not take away what holds a leaf up
        }

        // The leaves whose path to wood could have run through the cell: those within Reach steps of it through leaves.
        _near.Clear();
        _seen.Clear();
        _frontier.Clear();
        _seen.Add(change.Position);
        _frontier.Enqueue((change.Position, 0));
        while (_frontier.TryDequeue(out var entry))
        {
            foreach (var (dx, dy, dz) in Sides)
            {
                var next = new BlockPos(entry.Cell.X + dx, entry.Cell.Y + dy, entry.Cell.Z + dz);
                if (entry.Depth < Reach && _seen.Add(next) && BlockDefinition.IsLeaves(_grid.GetBlock(next.X, next.Y, next.Z)))
                {
                    _near.Add(next);
                    _frontier.Enqueue((next, entry.Depth + 1));
                }
            }
        }

        var now = _now();
        foreach (var leaf in _near)
        {
            if (!Queue.Contains(leaf) && !IsHeld(leaf))
            {
                _ = Queue.Schedule(leaf, DueFor(leaf, now));
            }
        }
    }

    // Wood or leaves gone from the cell: the only changes that can leave a leaf without its hold.
    private static bool Loosens(BlockChange change) =>
        (IsWood(change.OldBlock) && !IsWood(change.NewBlock)) || (BlockDefinition.IsLeaves(change.OldBlock) && !BlockDefinition.IsLeaves(change.NewBlock));
}
