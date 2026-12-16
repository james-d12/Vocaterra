using System.Numerics;
using Vocaterra.Game.Core.Event;
using Vocaterra.Game.Core.Items;
using Vocaterra.Game.Core.Mathematics;
using Vocaterra.Game.Core.Navigation;
using Vocaterra.Game.Core.Npc;
using Vocaterra.Game.Core.Save;
using Vocaterra.Game.Core.Voxel;
using Vocaterra.Game.Core.World;

namespace Vocaterra.Game.Core.Session;

/// <summary>The stages of the mandatory opening journey with Luna (ON06).</summary>
public enum LunaJourneyStage
{
    /// <summary>Luna waits visibly in the forest clearing for the player to descend and greet her.</summary>
    NotMet = 0,

    /// <summary>The player has met Luna and is gathering 5 wood and 3 fruit to hand over.</summary>
    GatheringSupplies = 1,

    /// <summary>Luna has received the supplies and is physically walking the authored route to her cottage.</summary>
    WalkingToVillage = 2,

    /// <summary>Luna has reached her cottage on the village edge and stays findable there for later talks.</summary>
    SettledAtCottage = 3,
}

/// <summary>
/// Deterministic state machine for ON06: Meet Luna in the forest clearing, gather 5 wood and 3 fruit
/// (counting early inventory and reflecting eaten/spent items live), complete a single non-duplicating
/// handover, walk together along the authored route past Mar at the bridge to Luna's cottage, and settle
/// Luna at her cottage before directing the player to Rosa at the inn.
/// </summary>
public sealed class LunaJourney
{
    /// <summary>Required wood count for Luna's opening handover.</summary>
    public const int RequiredWood = 5;

    /// <summary>Required fruit (berry) count for Luna's opening handover.</summary>
    public const int RequiredFruit = 3;

    /// <summary>The scene point where Luna stands at her cottage once settled.</summary>
    public const string CottagePoint = "cottage.luna";

    /// <summary>The scene point where Luna meets the player in the forest clearing.</summary>
    public const string ClearingPoint = "forest.clearing";

    private const float WalkSpeedBlocksPerTick = 0.068f;
    private const int RejoinDistance = 7;
    private const int RetryTicks = 45;
    private const int SearchBudget = 1200;
    private const string MarPoint = "luna.bank";

    private readonly IReadOnlyList<(string Name, BlockPos Feet)> _waypoints;
    private IReadOnlyList<BlockPos>? _path;
    private int _pathIndex;
    private long _retryAt;
    private long _lastBeaconRefreshTick = -1000;

    /// <summary>Creates the journey tracker for a scene.</summary>
    public LunaJourney(Scene scene)
    {
        ArgumentNullException.ThrowIfNull(scene);
        _waypoints = BuildWaypoints(scene);
        if (scene.Npcs.FirstOrDefault(static n => string.Equals(n.Name, NpcService.GuideAgent, StringComparison.Ordinal)) is { } guide)
        {
            SmoothX = guide.Feet.X + 0.5f;
            SmoothY = guide.Feet.Y;
            SmoothZ = guide.Feet.Z + 0.5f;
            FacingYaw = guide.Yaw;
        }
    }

    /// <summary>Current journey stage.</summary>
    public LunaJourneyStage Stage { get; private set; } = LunaJourneyStage.NotMet;

    /// <summary>Whether the scene supports the full forest-to-cottage walk (has <c>cottage.luna</c>).</summary>
    public bool HasRoute => _waypoints.Count > 0;

    /// <summary>Current authored waypoint index while walking.</summary>
    public int WaypointIndex { get; private set; }

    /// <summary>Sub-block world X of Luna's feet centre.</summary>
    public float SmoothX { get; private set; }

    /// <summary>Sub-block world Y of Luna's feet.</summary>
    public float SmoothY { get; private set; }

    /// <summary>Sub-block world Z of Luna's feet centre.</summary>
    public float SmoothZ { get; private set; }

    /// <summary>Luna's current facing yaw in <see cref="Angles"/> steps.</summary>
    public int FacingYaw { get; private set; }

    /// <summary>Whether Luna is actively walking this tick.</summary>
    public bool IsWalking { get; private set; }

    /// <summary>Walking stride phase for leg/arm animation.</summary>
    public float WalkPhase { get; private set; }

    /// <summary>Whether Luna is currently paused at a landmark waiting for the player to rejoin.</summary>
    public bool WaitingForPlayer { get; private set; }

    /// <summary>Whether Mar has already greeted Luna at the bridge.</summary>
    public bool BridgeGreeted { get; private set; }

    /// <summary>Whether the single supply handover has already completed (never duplicated).</summary>
    public bool HandoverDone { get; private set; }

    /// <summary>Luna's current integer feet block cell.</summary>
    public BlockPos CurrentFeetBlock => new((int)MathF.Floor(SmoothX), (int)MathF.Round(SmoothY), (int)MathF.Floor(SmoothZ));

    /// <summary>Whether the player currently holds enough wood and fruit for the single handover.</summary>
    public bool CanHandOver(Inventory inventory)
    {
        ArgumentNullException.ThrowIfNull(inventory);
        return Stage == LunaJourneyStage.GatheringSupplies
            && !HandoverDone
            && inventory.Count(ItemId.Wood) >= RequiredWood
            && inventory.Count(ItemId.Berry) >= RequiredFruit;
    }

    /// <summary>Returns how much wood and fruit the player still needs to hold for the handover.</summary>
    public (int MissingWood, int MissingFruit) MissingSupplies(Inventory inventory)
    {
        ArgumentNullException.ThrowIfNull(inventory);
        if (HandoverDone || Stage >= LunaJourneyStage.WalkingToVillage)
        {
            return (0, 0);
        }

        return (
            Math.Max(0, RequiredWood - inventory.Count(ItemId.Wood)),
            Math.Max(0, RequiredFruit - inventory.Count(ItemId.Berry)));
    }

    /// <summary>Called when the player meets Luna for the first time.</summary>
    internal void NoteGuideMet(VoxelSession session)
    {
        if (Stage == LunaJourneyStage.NotMet)
        {
            Stage = LunaJourneyStage.GatheringSupplies;
            SyncSupplyCounts(session);
        }
    }

    /// <summary>
    /// Attempts the single supply handover: requires having met Luna and holding 5 wood + 3 fruit.
    /// Never duplicates the handover or removes items twice.
    /// </summary>
    internal bool TryCompleteHandover(VoxelSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        if (Stage == LunaJourneyStage.NotMet)
        {
            return false; // must meet Luna first
        }

        if (!CanHandOver(session.Simulation.Inventory))
        {
            return false;
        }

        // Let the handover event finish the checklist while the supplies are still counted.
        // Setting the last step directly would bypass its completion hooks and the journal unpin.
        HandoverDone = true;
        session.EmitJourneyEvent(WorldEvents.LunaHandover, NpcService.GuideAgent, null);
        session.Simulation.TakeItems(ItemId.Wood, RequiredWood);
        session.Simulation.TakeItems(ItemId.Berry, RequiredFruit);
        SyncSupplyCounts(session);

        if (_waypoints.Count == 0)
        {
            Stage = LunaJourneyStage.SettledAtCottage;
            IsWalking = false;
            WaitingForPlayer = false;
            session.EmitJourneyEvent(WorldEvents.LunaSettled, NpcService.GuideAgent, null);
            return true;
        }

        Stage = LunaJourneyStage.WalkingToVillage;
        WaypointIndex = 0;
        _path = null;
        _pathIndex = 0;
        _retryAt = 0;
        WaitingForPlayer = false;
        session.PointAtLunaCurrentPosition();
        return true;
    }

    /// <summary>Advances Luna's physical walk one simulation tick.</summary>
    internal void Tick(VoxelSession session)
    {
        ArgumentNullException.ThrowIfNull(session);

        // The session updates held supplies after processing pickups, so it can announce newly completed steps.
        if (Stage != LunaJourneyStage.WalkingToVillage)
        {
            IsWalking = false;
            WaitingForPlayer = false;
            return;
        }

        // Pause politely while the player is talking to Luna.
        if (session.TalkOpen && string.Equals(session.CurrentNpc, NpcService.GuideAgent, StringComparison.Ordinal))
        {
            IsWalking = false;
            return;
        }

        if (WaypointIndex >= _waypoints.Count)
        {
            FinishAtCottage(session);
            return;
        }

        IsWalking = false;
        var grid = session.Scene.Grid;
        var (name, target) = _waypoints[WaypointIndex];
        var player = session.Simulation.Player.FeetBlock;

        // Once a leg starts, finish it. A player who stops to explore will find Luna at a landmark,
        // including the clearing on departure, instead of at an arbitrary spot between two bends.
        var departing = WaypointIndex == 0 && session.Scene.Points.TryGetValue(ClearingPoint, out var start)
            && CurrentFeetBlock == start with { Y = start.Y + 1 };
        var arrived = _path is not null && _pathIndex == _path.Count;
        WaitingForPlayer = (departing || arrived) && !PlayerCaughtUp(session.Scene, player, departing);
        if (WaitingForPlayer)
        {
            RefreshBeacon(session);
            return;
        }

        if (arrived)
        {
            if (name == "bridge.west")
            {
                session.IntroduceCrossing();
            }

            if (name == MarPoint && !BridgeGreeted)
            {
                BridgeGreeted = true;
                session.OnMarBridgeGreeting();
            }

            _path = null;
            if (++WaypointIndex >= _waypoints.Count)
            {
                FinishAtCottage(session);
                return;
            }

            target = _waypoints[WaypointIndex].Feet;
        }

        if (session.Simulation.Tick < _retryAt)
        {
            RefreshBeacon(session);
            return;
        }

        // Revalidate each step, including the sides of a diagonal. Edits may block a straight
        // stretch even when the next turning point remains clear.
        if (_path is null || !CanFollow(grid, _path, _pathIndex))
        {
            var from = CurrentFeetBlock;
            _path = WalkPlanner.PlanSteps(grid, from, target.X, target.Z, SearchBudget)
                ?? WalkPlanner.PlanSteps(grid, from, target.X, target.Z, SearchBudget, radius: 2);
            if (_path is null)
            {
                // No crossing at all. Stay visible on this side, then try again without skipping a landmark.
                _retryAt = session.Simulation.Tick + RetryTicks;
                RefreshBeacon(session);
                return;
            }

            // Re-centre on the current cell after a mid-step edit or save before turning.
            _pathIndex = 0;
        }

        var step = _path[_pathIndex];
        var goalX = step.X + 0.5f;
        var goalY = step.Y;
        var goalZ = step.Z + 0.5f;
        var dx = goalX - SmoothX;
        var dz = goalZ - SmoothZ;
        var dist = MathF.Sqrt((dx * dx) + (dz * dz));

        if (dist <= WalkSpeedBlocksPerTick)
        {
            SmoothX = goalX;
            SmoothY = goalY;
            SmoothZ = goalZ;
            _pathIndex++;
        }
        else
        {
            var ratio = WalkSpeedBlocksPerTick / dist;
            SmoothX += dx * ratio;
            SmoothZ += dz * ratio;
            SmoothY += (goalY - SmoothY) * Math.Min(1f, ratio * 2f);
        }

        FacingYaw = YawFromVector(dx, dz, FacingYaw);
        IsWalking = true;
        WalkPhase += WalkSpeedBlocksPerTick * 2.6f;
        session.Scene.MoveNpc(NpcService.GuideAgent, CurrentFeetBlock, FacingYaw);
        RefreshBeacon(session);
    }

    /// <summary>Places Luna directly at her cottage (used by session skips).</summary>
    internal void SettleImmediately(VoxelSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        HandoverDone = true;
        BridgeGreeted = true;
        Stage = LunaJourneyStage.SettledAtCottage;
        WaypointIndex = _waypoints.Count;
        IsWalking = false;
        WaitingForPlayer = false;
        _path = null;
        if (session.Scene.Points.TryGetValue(CottagePoint, out var cottage))
        {
            PlaceLunaAt(session.Scene, new BlockPos(cottage.X, cottage.Y + 1, cottage.Z), yaw: 0);
        }

        SyncSupplyCounts(session);
    }

    /// <summary>Captures Luna's journey state for save v16.</summary>
    internal LunaJourneySave Capture() =>
        new((int)Stage, WaypointIndex, SmoothX, SmoothY, SmoothZ, FacingYaw, BridgeGreeted, HandoverDone);

    /// <summary>Restores Luna's journey state from a v16 save without duplicating her or the handover.</summary>
    internal void Restore(LunaJourneySave? save, VoxelSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        _path = null;
        _pathIndex = 0;
        _retryAt = 0;
        IsWalking = false;
        WaitingForPlayer = false;

        if (save is null)
        {
            Stage = LunaJourneyStage.NotMet;
            WaypointIndex = 0;
            BridgeGreeted = false;
            HandoverDone = false;
            return;
        }

        Stage = Enum.IsDefined(typeof(LunaJourneyStage), save.Stage) ? (LunaJourneyStage)save.Stage : LunaJourneyStage.NotMet;
        WaypointIndex = Math.Clamp(save.WaypointIndex, 0, _waypoints.Count);
        BridgeGreeted = save.BridgeGreeted;
        HandoverDone = save.HandoverDone;
        FacingYaw = save.Yaw;

        var savedFeet = new BlockPos((int)MathF.Floor(save.X), (int)MathF.Round(save.Y), (int)MathF.Floor(save.Z));
        if (WalkPlanner.Standable(session.Scene.Grid, savedFeet.X, savedFeet.Y, savedFeet.Z))
        {
            SmoothX = save.X;
            SmoothY = save.Y;
            SmoothZ = save.Z;
            session.Scene.MoveNpc(NpcService.GuideAgent, savedFeet, FacingYaw);
        }
        else if (FindStandingCell(session.Scene.Grid, savedFeet) is { } safe)
        {
            PlaceLunaAt(session.Scene, safe, FacingYaw);
        }

        SyncSupplyCounts(session);
    }

    internal void SyncSupplyCounts(VoxelSession session)
    {
        var help = session.Objectives.FirstOrDefault(static o => string.Equals(o.Id, "help-luna", StringComparison.Ordinal));
        if (help is null)
        {
            return;
        }

        if (HandoverDone || Stage >= LunaJourneyStage.WalkingToVillage)
        {
            help.Set("wood", RequiredWood);
            help.Set("berry", RequiredFruit);
            help.Set("handover", 1);
            return;
        }

        // Live inventory tracking: counts early-gathered items and drops immediately if eaten or spent.
        var wood = Math.Min(RequiredWood, session.Simulation.Inventory.Count(ItemId.Wood));
        var fruit = Math.Min(RequiredFruit, session.Simulation.Inventory.Count(ItemId.Berry));
        help.Set("wood", wood);
        help.Set("berry", fruit);
    }

    private void FinishAtCottage(VoxelSession session)
    {
        Stage = LunaJourneyStage.SettledAtCottage;
        WaypointIndex = _waypoints.Count;
        IsWalking = false;
        WaitingForPlayer = false;
        _path = null;
        // Keep her actual arrival cell if an edit forced the walk to end beside the cottage gate.
        FacingYaw = 0;
        session.Scene.MoveNpc(NpcService.GuideAgent, CurrentFeetBlock, FacingYaw);
        session.EmitJourneyEvent(WorldEvents.LunaSettled, NpcService.GuideAgent, null);
    }

    private void PlaceLunaAt(Scene scene, BlockPos feet, int? yaw = null)
    {
        SmoothX = feet.X + 0.5f;
        SmoothY = feet.Y;
        SmoothZ = feet.Z + 0.5f;
        if (yaw is { } facing)
        {
            FacingYaw = facing;
        }

        scene.MoveNpc(NpcService.GuideAgent, feet, FacingYaw);
    }

    private void RefreshBeacon(VoxelSession session)
    {
        // On arrival snap the marker to the stopping point before the first stationary frame.
        if (session.Simulation.Tick - _lastBeaconRefreshTick < 15
            && (IsWalking || session.Pointer?.Target.ToBlock() == CurrentFeetBlock))
        {
            return;
        }

        _lastBeaconRefreshTick = session.Simulation.Tick;
        if (Stage == LunaJourneyStage.WalkingToVillage)
        {
            session.PointAtLunaCurrentPosition();
        }
    }

    private static IReadOnlyList<(string Name, BlockPos Feet)> BuildWaypoints(Scene scene)
    {
        if (!scene.Points.ContainsKey(CottagePoint))
        {
            return [];
        }

        string[] names = ["luna.exit", "luna.bend", "bridge.west", MarPoint, "luna.lane", CottagePoint];
        return names.Select(name =>
        {
            var point = scene.Point(name);
            return (name, point with { Y = point.Y + 1 });
        }).ToArray();
    }

    private bool PlayerCaughtUp(Scene scene, BlockPos player, bool departing)
    {
        static Vector2 Position(BlockPos cell) => new(cell.X, cell.Z);
        var here = Position(player);
        if (Vector2.Distance(here, Position(CurrentFeetBlock)) <= RejoinDistance
            || Vector2.Distance(here, Position(_waypoints[^1].Feet)) <= 16
            || (scene.Points.TryGetValue("village", out var town) && Vector2.Distance(here, Position(town)) <= 24))
        {
            return true;
        }

        // A shortcut can join any later leg, even when the player is far beyond the next bend.
        var start = Position(CurrentFeetBlock);
        for (var i = departing ? 0 : WaypointIndex + 1; i < _waypoints.Count; i++)
        {
            var end = Position(_waypoints[i].Feet);
            var leg = end - start;
            var fraction = Math.Clamp(Vector2.Dot(here - start, leg) / Math.Max(1, leg.LengthSquared()), 0, 1);
            if (Vector2.Distance(here, start + (leg * fraction)) <= RejoinDistance)
            {
                return true;
            }

            start = end;
        }

        return false;
    }

    private static bool CanFollow(VoxelGrid grid, IReadOnlyList<BlockPos> path, int index)
    {
        var step = path[index];
        if (index == 0)
        {
            return WalkPlanner.Standable(grid, step.X, step.Y, step.Z);
        }

        var last = path[index - 1];
        int Height(int x, int z) => WalkPlanner.StepTo(grid, last.X, last.Y, last.Z, x, z);
        return Height(step.X, step.Z) == step.Y
            && (step.X == last.X || step.Z == last.Z
                || (Height(step.X, last.Z) >= grid.Limits.MinY && Height(last.X, step.Z) >= grid.Limits.MinY));
    }

    // A save part-way up or down a step may round to a floor different from its current column.
    // Prefer that same column and height, never an overhead canopy or a later landmark.
    private static BlockPos? FindStandingCell(VoxelGrid grid, BlockPos feet)
    {
        for (var radius = 0; radius <= 3; radius++)
        {
            for (var dz = -radius; dz <= radius; dz++)
            {
                for (var dx = -radius; dx <= radius; dx++)
                {
                    var y = WalkPlanner.StepTo(grid, feet.X, feet.Y, feet.Z, feet.X + dx, feet.Z + dz);
                    if (y >= grid.Limits.MinY)
                    {
                        return new BlockPos(feet.X + dx, y, feet.Z + dz);
                    }
                }
            }
        }

        return null;
    }

    private static int YawFromVector(float dx, float dz, int fallback)
    {
        if ((dx * dx) + (dz * dz) < 1e-5f)
        {
            return fallback;
        }

        // In Vocaterra: yaw 0 = north (-Z), 1024 = east (+X), 2048 = south (+Z), 3072 = west (-X).
        var radians = MathF.Atan2(dx, -dz);
        if (radians < 0)
        {
            radians += MathF.Tau;
        }

        return (int)MathF.Round(radians * Angles.StepsPerTurn / MathF.Tau) % Angles.StepsPerTurn;
    }
}
