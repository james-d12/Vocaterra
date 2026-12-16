using Vocaterra.Game.Core.Event;
using Vocaterra.Game.Core.Items;
using Vocaterra.Game.Core.Mathematics;
using Vocaterra.Game.Core.Navigation;
using Vocaterra.Game.Core.Npc;
using Vocaterra.Game.Core.Physics;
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

    /// <summary>Mar's greeting when Luna crosses the bridge (ON06).</summary>
    public const string BridgeGreetingSpanish = "¡Hola, Luna! ¿Qué tal?";

    private const float WalkSpeedBlocksPerTick = 0.068f;
    private const double PauseDistanceBlocks = 14.0;
    private const double ResumeDistanceBlocks = 11.0;
    private const int MaxBlockedTicksBeforeAdvance = 45;
    private const int BridgeWaypointIndex = 3;

    private readonly IReadOnlyList<(int X, int Z)> _waypoints;
    private IReadOnlyList<(int X, int Z)>? _path;
    private int _pathIndex;
    private int _blockedTicks;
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

        session.Simulation.TakeItems(ItemId.Wood, RequiredWood);
        session.Simulation.TakeItems(ItemId.Berry, RequiredFruit);
        HandoverDone = true;
        SyncSupplyCounts(session);
        session.EmitJourneyEvent(WorldEvents.LunaHandover, NpcService.GuideAgent, null);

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
        _blockedTicks = 0;
        WaitingForPlayer = false;
        session.PointAtLunaCurrentPosition();
        return true;
    }

    /// <summary>Advances live supply tracking and Luna's physical walk one simulation tick.</summary>
    internal void Tick(VoxelSession session)
    {
        ArgumentNullException.ThrowIfNull(session);

        if (Stage == LunaJourneyStage.GatheringSupplies)
        {
            SyncSupplyCounts(session);
            IsWalking = false;
            WaitingForPlayer = false;
            return;
        }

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

        var playerX = session.Simulation.Player.CenterX / (double)VoxelPhysics.UnitsPerBlock;
        var playerZ = session.Simulation.Player.CenterZ / (double)VoxelPhysics.UnitsPerBlock;
        var distToPlayer = Distance2D(SmoothX, SmoothZ, playerX, playerZ);
        var (tx, tz) = _waypoints[WaypointIndex];
        var (finalX, finalZ) = _waypoints[^1];
        var playerDistToTarget = Distance2D(playerX, playerZ, tx + 0.5, tz + 0.5);
        var lunaDistToTarget = Distance2D(SmoothX, SmoothZ, tx + 0.5, tz + 0.5);
        var playerNearCottage = Distance2D(playerX, playerZ, finalX + 0.5, finalZ + 0.5) <= 16.0;
        var playerAhead = playerNearCottage || playerDistToTarget + 2.0 < lunaDistToTarget;

        // Wait at landmarks when the player wanders far behind; resume when they return or go ahead on a shortcut.
        if (!playerAhead)
        {
            if (WaitingForPlayer)
            {
                if (distToPlayer > ResumeDistanceBlocks)
                {
                    IsWalking = false;
                    RefreshBeacon(session);
                    return;
                }

                WaitingForPlayer = false;
            }
            else if (distToPlayer > PauseDistanceBlocks)
            {
                WaitingForPlayer = true;
                IsWalking = false;
                RefreshBeacon(session);
                return;
            }
        }
        else
        {
            WaitingForPlayer = false;
        }

        // Reached current waypoint?
        if (lunaDistToTarget <= 1.25)
        {
            if (WaypointIndex == BridgeWaypointIndex && !BridgeGreeted)
            {
                BridgeGreeted = true;
                session.OnMarBridgeGreeting();
            }

            WaypointIndex++;
            _path = null;
            _pathIndex = 0;
            _blockedTicks = 0;
            if (WaypointIndex >= _waypoints.Count)
            {
                FinishAtCottage(session);
                return;
            }

            (tx, tz) = _waypoints[WaypointIndex];
        }

        // Plan or follow WalkPlanner path to the current waypoint.
        var grid = session.Scene.Grid;
        if (_path is null || _pathIndex >= _path.Count || IsColumnBlocked(grid, _path[_pathIndex].X, _path[_pathIndex].Z))
        {
            _path = WalkPlanner.Plan(grid, CurrentFeetBlock, tx, tz);
            _pathIndex = _path is { Count: > 1 } ? 1 : 0;
        }

        if (_path is null || _path.Count == 0)
        {
            // Blocked path recovery: wait briefly then step cleanly onto the nearest clear ground toward the waypoint.
            _blockedTicks++;
            IsWalking = false;
            if (_blockedTicks >= MaxBlockedTicksBeforeAdvance)
            {
                var safe = FindClearStandingNear(grid, tx, tz);
                if (safe is { } dest)
                {
                    PlaceLunaAt(session.Scene, dest);
                }

                _blockedTicks = 0;
                _path = null;
                if (WaypointIndex == BridgeWaypointIndex && !BridgeGreeted)
                {
                    BridgeGreeted = true;
                    session.OnMarBridgeGreeting();
                }

                WaypointIndex++;
                if (WaypointIndex >= _waypoints.Count)
                {
                    FinishAtCottage(session);
                    return;
                }
            }

            RefreshBeacon(session);
            return;
        }

        _blockedTicks = 0;
        var stepCol = _path[_pathIndex];
        var groundY = grid.HighestBlock(stepCol.X, stepCol.Z);
        var goalX = stepCol.X + 0.5f;
        var goalY = groundY > 0 ? groundY + 1f : SmoothY;
        var goalZ = stepCol.Z + 0.5f;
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
        _blockedTicks = 0;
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

        var sx = (int)MathF.Floor(save.X);
        var sz = (int)MathF.Floor(save.Z);
        if (!IsColumnBlocked(session.Scene.Grid, sx, sz))
        {
            var groundY = session.Scene.Grid.HighestBlock(sx, sz);
            SmoothX = save.X;
            SmoothY = groundY > 0 ? groundY + 1f : save.Y;
            SmoothZ = save.Z;
            session.Scene.MoveNpc(NpcService.GuideAgent, new BlockPos(sx, (int)MathF.Round(SmoothY), sz), FacingYaw);
        }
        else if (Stage == LunaJourneyStage.SettledAtCottage && session.Scene.Points.TryGetValue(CottagePoint, out var cottage))
        {
            PlaceLunaAt(session.Scene, new BlockPos(cottage.X, cottage.Y + 1, cottage.Z), FacingYaw);
        }
        else if (WaypointIndex < _waypoints.Count && FindClearStandingNear(session.Scene.Grid, _waypoints[WaypointIndex].X, _waypoints[WaypointIndex].Z) is { } safe)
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
        if (session.Scene.Points.TryGetValue(CottagePoint, out var cottage))
        {
            PlaceLunaAt(session.Scene, new BlockPos(cottage.X, cottage.Y + 1, cottage.Z), yaw: 0);
        }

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
        if (session.Simulation.Tick - _lastBeaconRefreshTick < 15)
        {
            return;
        }

        _lastBeaconRefreshTick = session.Simulation.Tick;
        if (Stage == LunaJourneyStage.WalkingToVillage)
        {
            session.PointAtLunaCurrentPosition();
        }
    }

    private static IReadOnlyList<(int X, int Z)> BuildWaypoints(Scene scene)
    {
        if (!scene.Points.TryGetValue(CottagePoint, out var cottage))
        {
            return [];
        }

        var bridgeWest = scene.Points.TryGetValue("bridge.west", out var bw) ? (bw.X, bw.Z) : (226, 205);
        var bridgeEast = scene.Points.TryGetValue("bridge.east", out var be) ? (be.X + 1, be.Z + 1) : (239, 206);
        return
        [
            (186, 198),        // 0: clearing exit onto the forest road
            (204, 220),        // 1: forest road bend toward the river
            bridgeWest,        // 2: west bridge landing
            bridgeEast,        // 3: east bridge / Mar's bank (triggers Mar's greeting)
            (250, 208),        // 4: village lane past Mar's house
            (cottage.X, cottage.Z), // 5: Luna's cottage front garden
        ];
    }

    private static bool IsColumnBlocked(VoxelGrid grid, int x, int z)
    {
        if (!grid.InBounds(x, 1, z))
        {
            return true;
        }

        var top = grid.HighestBlock(x, z);
        return top <= 0 || top + 2 >= grid.SizeY || grid.IsSolid(x, top + 1, z) || grid.IsSolid(x, top + 2, z);
    }

    private static bool IsCellBlocked(VoxelGrid grid, BlockPos feet) =>
        !grid.InBounds(feet.X, feet.Y, feet.Z)
        || grid.IsSolid(feet.X, feet.Y, feet.Z)
        || (feet.Y + 1 < grid.SizeY && grid.IsSolid(feet.X, feet.Y + 1, feet.Z));

    private static BlockPos? FindClearStandingNear(VoxelGrid grid, int x, int z)
    {
        for (var r = 0; r <= 6; r++)
        {
            for (var dz = -r; dz <= r; dz++)
            {
                for (var dx = -r; dx <= r; dx++)
                {
                    if (Math.Max(Math.Abs(dx), Math.Abs(dz)) != r)
                    {
                        continue;
                    }

                    var cx = x + dx;
                    var cz = z + dz;
                    if (!grid.InBounds(cx, 1, cz))
                    {
                        continue;
                    }

                    var top = grid.HighestBlock(cx, cz);
                    if (top > 0 && top + 2 < grid.SizeY && grid.IsSolid(cx, top, cz) && !grid.IsSolid(cx, top + 1, cz) && !grid.IsSolid(cx, top + 2, cz))
                    {
                        return new BlockPos(cx, top + 1, cz);
                    }
                }
            }
        }

        return null;
    }

    private static double Distance2D(double ax, double az, double bx, double bz)
    {
        var dx = ax - bx;
        var dz = az - bz;
        return Math.Sqrt((dx * dx) + (dz * dz));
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
