using System.Buffers.Binary;
using System.Security.Cryptography;

namespace Vocaterra.Game.Core.Simulation;

public sealed partial class VoxelSimulation
{
    private LeafDecay _leafDecay = null!;

    /// <summary>The leaves waiting to fall now that their tree is gone. Read only for tests and tools; the simulation steps it.</summary>
    public LeafDecay LeafDecay => _leafDecay;

    // Makes the decay and registers it with the grid, so taking away wood or leaves checks the leaves round it.
    private void StartLeafDecay()
    {
        _leafDecay = new LeafDecay(Grid, () => Tick);
        Grid.AddListener(_leafDecay);
    }

    private void StepLeafDecay() => _ = _leafDecay.Step(Tick);

    // The leaves waiting to fall are part of the state: a tag, then due tick, x, y, z of each, in queue order. Nothing waiting adds nothing, so the digests of runs that fell no tree are as they were.
    private void AppendLeafDecayDigest(IncrementalHash hash)
    {
        var waiting = _leafDecay.Queue.Snapshot();
        if (waiting.Count == 0)
        {
            return;
        }

        var buffer = new byte[4 + (waiting.Count * 20)];
        BinaryPrimitives.WriteInt32LittleEndian(buffer, 0x4641454C); // "LEAF": keeps these apart from the flow's entries
        for (var i = 0; i < waiting.Count; i++)
        {
            var span = buffer.AsSpan(4 + (i * 20));
            BinaryPrimitives.WriteInt64LittleEndian(span, waiting[i].Due);
            BinaryPrimitives.WriteInt32LittleEndian(span[8..], waiting[i].Position.X);
            BinaryPrimitives.WriteInt32LittleEndian(span[12..], waiting[i].Position.Y);
            BinaryPrimitives.WriteInt32LittleEndian(span[16..], waiting[i].Position.Z);
        }

        hash.AppendData(buffer);
    }
}
