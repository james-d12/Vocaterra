using Vocaterra.Game.Core.Event;
using Vocaterra.Game.Core.Items;
using Vocaterra.Game.Core.Land;
using Vocaterra.Game.Core.Voxel;

namespace Vocaterra.Game.Core.Simulation;

// The land rules' part (Y09): placing is refused on a protected column (a torch is always allowed) and planks come back only on owned land. The rules are the host's
// (IBuildRules, as WalkPermille is a host setting): not state, not in the digest.
public sealed partial class VoxelSimulation
{
    /// <summary>The ticks it takes to take a placed plank back by hand (half a second; the axe is quicker, as on any wood).</summary>
    public const int PlankTakeBackTicks = 30;

    /// <summary>The ticks it takes to pack the player's camp up by holding the gather button on any of its blocks (Y12; three quarters of a second).</summary>
    public const int CampPackTicks = 45;

    private BlockPos? _takeBackRefusedAt;

    /// <summary>
    /// What the owner of the land allows (Y09): the session sets it. With none, placing and gathering go as they did before the land rules (a plank is never taken back).
    /// </summary>
    public IBuildRules? BuildRules { get; set; }

    // The definition a gather works with: a plank block is gatherable only where the rules exist (the take-back), giving a plank's worth of wood.
    // An oak piece (K06) is always taken back, as its item (a double slab gives both slabs): where it may not be is the land rules' to refuse (TakeBackRefused), and a simulation with no rules is free.
    private BlockDefinition GatherDefinition(BlockId id, BlockPos? cell = null)
    {
        var definition = BlockDefinition.Get(id);
        if (id == BlockId.Table && cell is { } tableAt && IsSceneTable(tableAt))
        {
            return definition; // K09: the scene's own tables (the camp's workbench, the inn's) are never taken back
        }

        if (BlockDefinition.ItemFor(id) is { } oak)
        {
            var count = id == BlockId.OakSlab && cell is { } at && BlockState.Slab.Kind(Grid.GetState(at.X, at.Y, at.Z)) == SlabKind.Double ? 2 : 1;
            return definition with { GatherTicks = PlankTakeBackTicks, Drop = oak, DropCount = count };
        }

        return id == BlockId.Planks && BuildRules is not null
            ? definition with { GatherTicks = PlankTakeBackTicks, Drop = ItemId.Wood, DropCount = 1 }
            : definition;
    }

    private HashSet<BlockPos>? _sceneTables;

    // Whether the table at the cell is one the scene built (K09). The scene's template index lists where the builder put each rare kind (it never changes, and a block the player places is the
    // world's edit, not the template's), so a table is the scene's exactly when its cell is in that list. That is true in the valley and nowhere else, whatever the land rules or the save say about
    // the column; a scene with no template (a test's hand-made grid) has no scene tables.
    private bool IsSceneTable(BlockPos cell) => (_sceneTables ??= [.. Scene.Template?.Of(BlockId.Table) ?? []]).Contains(cell);

    // One tick of holding the gather button on a block of the player's camp (Y12): progress as a gather's, shown by the same events, and at the end the session is asked to pack the camp.
    private void StepPackCamp(BlockPos cell, BlockId id)
    {
        if (_gatherTarget != cell || _gatherBlock != id)
        {
            _gatherTarget = cell;
            _gatherBlock = id;
            _gatherProgress = 0;
        }

        if (GatherStepsNow())
        {
            _gatherProgress++;
        }

        _events.Add(new SimulationEvent(SimulationEventKind.GatherProgress, Tick, cell.X, cell.Y, cell.Z, _gatherProgress, CampPackTicks));
        if (_gatherProgress < CampPackTicks)
        {
            return;
        }

        ResetGather();
        _events.Add(new SimulationEvent(SimulationEventKind.CampPackRequested, Tick, cell.X, cell.Y, cell.Z));
    }

    // Whether the rules refuse the player this plank or oak block; says so once per hold. Planks come back on owned land only (Y09); an oak piece (K06) on owned land or on any column that is
    // not protected, so outside the valley, where there are no land rules, every piece comes back.
    private bool TakeBackRefused(BlockId id, BlockPos cell)
    {
        var oak = BlockDefinition.IsOakPiece(id) || id == BlockId.Table; // K09: a placed table comes back under the oak pieces' rule (a scene table never gathers, so never asks)
        if ((id != BlockId.Planks && !oak) || (id == BlockId.Table && IsSceneTable(cell)) || BuildRules is not { } rules || rules.MayTakeBack(cell) || (oak && rules.ProtectionAt(cell.X, cell.Z) == Protection.None))
        {
            return false;
        }

        if (_takeBackRefusedAt != cell)
        {
            _takeBackRefusedAt = cell;
            _events.Add(new SimulationEvent(SimulationEventKind.TakeBackRefused, Tick, cell.X, cell.Y, cell.Z));
        }

        return true;
    }

    // Whether the rules refuse this block on the cell's column; says why in an event. A torch is always allowed.
    private bool PlaceRefusedByLand(BlockId placed, BlockPos cell)
    {
        if (placed == BlockId.Torch || BuildRules?.ProtectionAt(cell.X, cell.Z) is not { } protection || protection == Protection.None)
        {
            return false;
        }

        _events.Add(new SimulationEvent(SimulationEventKind.PlaceRefused, Tick, cell.X, cell.Y, cell.Z, (int)protection));
        return true;
    }
}
