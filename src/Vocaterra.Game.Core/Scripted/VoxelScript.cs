using System.Globalization;
using Vocaterra.Game.Core.Event;
using Vocaterra.Game.Core.Items;
using Vocaterra.Game.Core.Items.Containers;
using Vocaterra.Game.Core.Items.Crafting;
using Vocaterra.Game.Core.Land;
using Vocaterra.Game.Core.Navigation;
using Vocaterra.Game.Core.Physics;
using Vocaterra.Game.Core.Simulation;
using Vocaterra.Game.Core.Voxel;

namespace Vocaterra.Game.Core.Scripted;

/// <summary>
/// The scripted 3D run: the steps of <c>--look</c>, <c>--walk-to</c>, <c>--interact</c>, <c>--place</c> and <c>--select</c> in the order given, one
/// at a time, producing the simulation's commands each tick and reporting each outcome as a line. It walks with <c>Move</c> (world axes),
/// gathers by holding <c>Interact</c> until the block changes, and gives up on a step after a tick limit, so a blocked walk can never hang the
/// run. Nothing here reads a clock or draws a random number: it only looks at the simulation.
/// </summary>
public sealed class VoxelScript
{
    /// <summary>The distance in blocks at which a walk counts as arrived.</summary>
    public const double ArrivedDistance = 0.5;

    /// <summary>
    /// How near a turning point of a planned route the body must come before it turns for the next one: closer than <see cref="ArrivedDistance"/>, so a
    /// hop between two trunks starts from the middle of its corridor and not half a block to one side.
    /// </summary>
    public const double TurnTolerance = 0.2;

    /// <summary>The most ticks a walk may take (four minutes: the trail from the player's camp to the village is about a minute and a half).</summary>
    public const int WalkTickLimit = 14400;

    /// <summary>The most ticks an interact may hold (10 seconds).</summary>
    public const int InteractTickLimit = 600;

    private const int StuckWindow = 20;
    private const double StuckDistance = 0.02;

    private readonly VoxelSimulation _sim;
    private readonly LookControl _look;
    private readonly IReadOnlyList<VoxelStep> _steps;
    private readonly Func<string, ItemId?> _resolveItem;
    private readonly Action<string> _log;
    private readonly Func<bool>? _worldReady;
    private int _index;
    private bool _started;
    private int _stepTicks;
    private (double X, double Z) _windowStart;
    private int _windowTicks;
    private int _unstickTicks;
    private int _unstickCount;
    private BlockId _interactBlock;
    private int _interactDrops;
    private int _craftBefore;
    private IReadOnlyList<(int X, int Z)> _route = [];
    private int _routeIndex;

    /// <summary>Creates the script over a simulation and the look the game sends.</summary>
    /// <param name="sim">The simulation to read (the script never steps it).</param>
    /// <param name="look">The look control the <c>Look</c> steps set and the interact and place steps aim.</param>
    /// <param name="steps">The steps in order.</param>
    /// <param name="resolveItem">Maps the item as typed to an item (a noun or an item key), or <see langword="null"/>.</param>
    /// <param name="log">Where the outcome lines go.</param>
    /// <param name="worldReady">Whether the world round the body is made (a streamed world after a jump); the step after a teleport waits for it. Null: always ready.</param>
    public VoxelScript(VoxelSimulation sim, LookControl look, IReadOnlyList<VoxelStep> steps, Func<string, ItemId?> resolveItem, Action<string> log, Func<bool>? worldReady = null)
    {
        ArgumentNullException.ThrowIfNull(sim);
        ArgumentNullException.ThrowIfNull(look);
        ArgumentNullException.ThrowIfNull(steps);
        ArgumentNullException.ThrowIfNull(resolveItem);
        ArgumentNullException.ThrowIfNull(log);
        _sim = sim;
        _look = look;
        _steps = steps;
        _resolveItem = resolveItem;
        _log = log;
        _worldReady = worldReady;
    }

    /// <summary>Whether the last <see cref="Fill"/> stopped after a teleport because the world round the new place was not made yet (B07b): the steps after it come on a later tick.</summary>
    public bool EndedForWorld { get; private set; }

    /// <summary>Whether every step has finished.</summary>
    public bool IsDone => _index >= _steps.Count;

    /// <summary>
    /// Fills <paramref name="commands"/> (cleared first) with the commands of the tick that is about to run, from the simulation as it stands
    /// before the tick. Steps that take no time (look, select) finish within the call, so several can happen in one tick.
    /// </summary>
    public void Fill(List<VoxelCommand> commands)
    {
        ArgumentNullException.ThrowIfNull(commands);
        commands.Clear();
        EndedForWorld = false;
        while (!IsDone)
        {
            var step = _steps[_index];
            if (!_started)
            {
                _started = true;
                _stepTicks = 0;
                Begin(step);
            }

            var finished = Advance(step, commands);
            _stepTicks++;
            if (!finished)
            {
                return;
            }

            _index++;
            _started = false;
            if (commands.Count > 0)
            {
                return; // a step that sent a command takes its tick
            }

            if (step.Kind is VoxelStepKind.Teleport or VoxelStepKind.TeleportTo && _worldReady is not null && !_worldReady())
            {
                EndedForWorld = true; // B07b: the world round the new place is still being made: the next step waits for the tick the game holds until it is, so a shot is not taken of the old view
                return;
            }
        }
    }

    private static (double X, double Z) FeetOf(PlayerBody body) =>
        (body.CenterX / (double)VoxelPhysics.UnitsPerBlock, body.CenterZ / (double)VoxelPhysics.UnitsPerBlock);

    private void Begin(VoxelStep step)
    {
        switch (step.Kind)
        {
            case VoxelStepKind.WalkTo:
                _windowStart = FeetOf(_sim.Player);
                _windowTicks = 0;
                _unstickTicks = 0;
                _unstickCount = 0;
                _route = WalkPlanner.Plan(_sim.Grid, _sim.Player.FeetBlock, step.X, step.Z) ?? [(step.X, step.Z)];
                _routeIndex = 0;
                if (_route.Count > 1)
                {
                    _log($"walk-to {step.X},{step.Z}: a route of {_route.Count} turns");
                }

                break;
            case VoxelStepKind.Interact:
                _interactBlock = _sim.Grid.GetBlock(step.X, step.Y, step.Z);
                _interactDrops = _interactBlock == BlockId.Water ? _sim.Inventory.Count(ItemId.WaterBottle) : DropCount(_interactBlock);
                AimAt(step.X, step.Y, step.Z);
                break;
            default:
                break;
        }
    }

    private bool Advance(VoxelStep step, List<VoxelCommand> commands)
    {
        switch (step.Kind)
        {
            case VoxelStepKind.Look:
                _look.SetDegrees(step.Yaw, step.Pitch);
                _log(string.Create(CultureInfo.InvariantCulture, $"look: yaw {step.Yaw:0.#}, pitch {step.Pitch:0.#}"));
                return true;
            case VoxelStepKind.Select:
                commands.Add(VoxelCommand.SelectSlot(step.Slot - 1));
                _log($"select: slot {step.Slot}");
                return true;
            case VoxelStepKind.WalkTo:
                return WalkTick(step, commands);
            case VoxelStepKind.Teleport:
                return TeleportNow(step);
            case VoxelStepKind.TeleportTo:
                return TeleportToNow(step);
            case VoxelStepKind.Interact:
                return InteractTick(step, commands);
            case VoxelStepKind.Toggle:
                return ToggleTick(step, commands);
            case VoxelStepKind.Craft:
                return CraftTick(step, commands, repair: false);
            case VoxelStepKind.Repair:
                return CraftTick(step, commands, repair: true);
            case VoxelStepKind.SlotMove:
                commands.Add(VoxelCommand.SlotMove((MoveAction)step.Slot, step.X, step.Y));
                _log($"move: {(MoveAction)step.Slot} at container {step.X} slot {step.Y}");
                return true;
            case VoxelStepKind.Pour:
                return PourNow(step);
            case VoxelStepKind.SetTime:
                _sim.FreezeClock(step.Hour);
                _log(string.Create(CultureInfo.InvariantCulture, $"set-time: held at {step.Hour:0.##}"));
                return true;
            case VoxelStepKind.RunTime:
                _sim.UnfreezeClock();
                _log("set-time: running");
                return true;
            case VoxelStepKind.SetWeather:
                return SetWeatherNow(step);
            case VoxelStepKind.RunWeather:
                _sim.ReleaseWeather();
                _log("set-weather: running");
                return true;
            default:
                return PlaceTick(step, commands);
        }
    }

    // A craft (or a repair, I07: the same command with the item's repair row) is one command in its first tick; the next tick reports what it did. A recipe the simulation refuses is reported at once.
    private bool CraftTick(VoxelStep step, List<VoxelCommand> commands, bool repair)
    {
        var verb = repair ? "repair" : "craft";
        if (_resolveItem(step.Item) is not { } item)
        {
            _log($"{verb}: no item called '{step.Item}'");
            return true;
        }

        var index = -1;
        for (var i = 0; i < _sim.Recipes.Count; i++)
        {
            if (_sim.Recipes[i].Output == item && _sim.Recipes[i].Repairs == repair)
            {
                index = i;
                break;
            }
        }

        if (index < 0)
        {
            _log(repair ? $"repair: no recipe repairs {step.Item}" : $"craft: no recipe makes {step.Item}");
            return true;
        }

        if (_stepTicks == 0)
        {
            _craftBefore = _sim.Inventory.Count(item);
            var result = _sim.CanCraft(index);
            if (result != CraftResult.Done)
            {
                _log($"{verb}: {step.Item} refused ({result})");
                return true;
            }

            commands.Add(VoxelCommand.Craft(index));
            return false;
        }

        _log(repair ? $"repair: {step.Item} repaired, still worn: {_sim.Wear.NeedsRepair(item)}" : $"craft: {step.Item} made ({step.Item} {_craftBefore} -> {_sim.Inventory.Count(item)})");
        return true;
    }

    // A water source appears in the cell and flows from there (a host action of the simulation, like the teleport).
    private bool PourNow(VoxelStep step)
    {
        var before = BlockDefinition.Get(_sim.Grid.GetBlock(step.X, step.Y, step.Z)).Name;
        _log(_sim.PourWater(new BlockPos(step.X, step.Y, step.Z))
            ? $"pour {step.X},{step.Y},{step.Z}: a water source where there was {before}"
            : $"pour {step.X},{step.Y},{step.Z}: refused ({before} is there, the cell is outside the world, or the land rules protect the column)");
        return true;
    }

    // A weather kind held by its id; an id the data does not have is reported with the ids it does have, and nothing changes.
    private bool SetWeatherNow(VoxelStep step)
    {
        var kinds = _sim.Weather.Data.Kinds;
        if (!kinds.Any(kind => string.Equals(kind.Id, step.Item, StringComparison.Ordinal)))
        {
            _log($"set-weather {step.Item}: no weather kind called '{step.Item}' (the kinds are {string.Join(", ", kinds.Select(static kind => kind.Id))})");
            return true;
        }

        _sim.ForceWeather(step.Item);
        _log($"set-weather: held at {step.Item}");
        return true;
    }

    // The player's feet go to the ground of a column (GroundFinder, also the menu's teleport).
    private bool TeleportNow(VoxelStep step)
    {
        if (!_sim.Grid.InBounds(step.X, _sim.Grid.Limits.MinY, step.Z))
        {
            _log($"teleport {step.X},{step.Z}: outside the world");
            return true;
        }

        if (GroundFinder.StandingAt(_sim.Grid, step.X, step.Z) is not { } feet)
        {
            _log($"teleport {step.X},{step.Z}: no ground to stand on there");
            return true;
        }

        _sim.TeleportTo(feet);
        _log($"teleport {step.X},{step.Z}: standing at {feet.X},{feet.Y},{feet.Z}");
        return true;
    }

    // Puts the player on the highest ground at or below a height, which is how a script reaches a cave under the ground (B12): the first column read from that height down.
    private bool TeleportToNow(VoxelStep step)
    {
        var label = $"teleport-to {step.X},{step.Y},{step.Z}";
        if (!_sim.Grid.InBounds(step.X, _sim.Grid.Limits.MinY, step.Z))
        {
            _log($"{label}: outside the world");
            return true;
        }

        if (GroundFinder.StandingAt(_sim.Grid, step.X, step.Z, step.Y) is not { } feet)
        {
            _log($"{label}: no ground to stand on there");
            return true;
        }

        _sim.TeleportTo(feet);
        _log($"{label}: standing at {feet.X},{feet.Y},{feet.Z}");
        return true;
    }

    private bool WalkTick(VoxelStep step, List<VoxelCommand> commands)
    {
        var (x, z) = FeetOf(_sim.Player);
        double ex = 0;
        double ez = 0;
        double distance = 0;
        while (true)
        {
            var (waypointX, waypointZ) = _route[_routeIndex];
            ex = waypointX + 0.5 - x;
            ez = waypointZ + 0.5 - z;
            distance = Math.Sqrt((ex * ex) + (ez * ez));
            if (distance > TurnTolerance || _routeIndex == _route.Count - 1)
            {
                break;
            }

            _routeIndex++; // a turning point reached: on to the next
        }

        if (distance <= ArrivedDistance && _routeIndex == _route.Count - 1)
        {
            _log(string.Create(CultureInfo.InvariantCulture, $"walk-to {step.X},{step.Z}: arrived at ({x:0.00}, {z:0.00}) after {_stepTicks} ticks"));
            return true;
        }

        if (_stepTicks >= WalkTickLimit)
        {
            _log(string.Create(CultureInfo.InvariantCulture, $"walk-to {step.X},{step.Z}: gave up at ({x:0.00}, {z:0.00}), {distance:0.0} blocks away, after {_stepTicks} ticks"));
            return true;
        }

        // Stuck: no progress over a window of ticks. Jump and sidestep for a while, to the other side each time.
        if (++_windowTicks >= StuckWindow)
        {
            var moved = Math.Sqrt(Math.Pow(x - _windowStart.X, 2) + Math.Pow(z - _windowStart.Z, 2));
            _windowStart = (x, z);
            _windowTicks = 0;
            if (moved < StuckDistance && _unstickTicks == 0)
            {
                _unstickTicks = 24 + (_unstickCount * 12);
                _unstickCount++;
            }
        }

        var dx = Math.Abs(ex) > 0.1 ? Math.Sign(ex) : 0;
        var dz = Math.Abs(ez) > 0.1 ? Math.Sign(ez) : 0;
        if (_unstickTicks > 0)
        {
            _unstickTicks--;
            var side = _unstickCount % 2 == 0 ? 1 : -1;
            if (Math.Abs(ex) >= Math.Abs(ez))
            {
                dz = side; // blocked going east or west: slide north or south
            }
            else
            {
                dx = side;
            }

            commands.Add(VoxelCommand.Jump);
        }

        commands.Add(VoxelCommand.Move(dx, dz));
        return false;
    }

    private bool InteractTick(VoxelStep step, List<VoxelCommand> commands)
    {
        var now = _sim.Grid.GetBlock(step.X, step.Y, step.Z);
        if (_interactBlock == BlockId.Air)
        {
            _log($"interact {step.X},{step.Y},{step.Z}: nothing there (air)");
            return true;
        }

        if (_interactBlock == BlockId.Water)
        {
            return FillTick(step, commands);
        }

        if (now != _interactBlock)
        {
            var gained = DropCount(_interactBlock) - _interactDrops;
            var drop = BlockDefinition.Get(_interactBlock).Drop;
            _log($"interact {step.X},{step.Y},{step.Z}: gathered {BlockDefinition.Get(_interactBlock).Name} in {_stepTicks} ticks (now {BlockDefinition.Get(now).Name}{(gained > 0 && drop is { } item ? $", +{gained} {_sim.Inventory.Items.Get(item).Name}" : string.Empty)})");
            return true;
        }

        if (_stepTicks > 0 && _sim.Events.Any(static e => e.Kind == SimulationEventKind.TakeBackRefused))
        {
            _log($"interact {step.X},{step.Y},{step.Z}: refused by the land rules (planks come back only on the player's own land)"); // Y09
            return true;
        }

        if (_stepTicks >= InteractTickLimit)
        {
            _log($"interact {step.X},{step.Y},{step.Z}: not gathered after {_stepTicks} ticks (out of reach, or not gatherable)");
            return true;
        }

        commands.Add(VoxelCommand.Interact(step.X, step.Y, step.Z));
        return false;
    }

    // Water is not gathered: with a bottle the hold fills it (the bottle of water appears), without one the simulation says so once and the step ends.
    private bool FillTick(VoxelStep step, List<VoxelCommand> commands)
    {
        var where = $"{step.X},{step.Y},{step.Z}";
        if (_sim.Inventory.Count(ItemId.WaterBottle) > _interactDrops)
        {
            _log($"interact {where}: filled the bottle in {_stepTicks} ticks (water-bottle {_interactDrops} -> {_sim.Inventory.Count(ItemId.WaterBottle)})");
            return true;
        }

        if (_stepTicks > 0 && _sim.Events.Any(static e => e.Kind == SimulationEventKind.WaterWithoutBottle))
        {
            _log($"interact {where}: water, but no bottle in the inventory (a hint, nothing is blocked)");
            return true;
        }

        if (_stepTicks >= InteractTickLimit)
        {
            _log($"interact {where}: not filled after {_stepTicks} ticks (out of reach)");
            return true;
        }

        commands.Add(VoxelCommand.Interact(step.X, step.Y, step.Z));
        return false;
    }

    // K07: the right click on an oak piece, as one Toggle command in the first tick; the next tick names what the simulation did.
    private bool ToggleTick(VoxelStep step, List<VoxelCommand> commands)
    {
        var where = $"{step.X},{step.Y},{step.Z}";
        var block = _sim.Grid.GetBlock(step.X, step.Y, step.Z);
        if (_stepTicks == 0)
        {
            if (!VoxelSimulation.IsOpenable(block))
            {
                _log($"toggle {where}: refused: {BlockDefinition.Get(block).Name} does not open");
                return true;
            }

            AimAt(step.X, step.Y, step.Z);
            commands.Add(VoxelCommand.Toggle(step.X, step.Y, step.Z));
            return false;
        }

        var name = BlockDefinition.Get(block).Name;
        foreach (var result in _sim.Events.Where(static e => e.Kind is SimulationEventKind.PieceToggled or SimulationEventKind.ToggleRefused))
        {
            _log(result.Kind == SimulationEventKind.PieceToggled
                ? $"toggle {where}: {(result.Amount == 1 ? "opened" : "closed")} {name}"
                : $"toggle {where}: refused: {((ToggleRefusal)result.Amount == ToggleRefusal.OutOfReach ? "out of reach" : "it would shut you in")} ({name})");
        }

        return true;
    }

    private bool PlaceTick(VoxelStep step, List<VoxelCommand> commands)
    {
        if (_resolveItem(step.Item) is not { } item)
        {
            _log($"place: no item called '{step.Item}'");
            return true;
        }

        if (_stepTicks == 0)
        {
            AimAt(step.X, step.Y, step.Z);
            commands.Add(VoxelCommand.Place(item, step.X, step.Y, step.Z));
            return false;
        }

        var block = _sim.Grid.GetBlock(step.X, step.Y, step.Z);
        if (_sim.Events.Where(static e => e.Kind == SimulationEventKind.PlaceRefused).Select(static e => (int?)e.Detail).FirstOrDefault() is { } protection)
        {
            _log($"place {step.Item}@{step.X},{step.Y},{step.Z}: refused by the land rules ({ProtectionNames.Of((Protection)protection)}: no building there)"); // Y09
            return true;
        }

        if (_sim.Events.Where(static e => e.Kind == SimulationEventKind.BuildRefused).Select(static e => (PlaceRefusal?)e.Amount).FirstOrDefault() is { } reason)
        {
            _log($"place {step.Item}@{step.X},{step.Y},{step.Z}: refused: {DescribeRefusal(reason, step.Item, block)}"); // K08
            return true;
        }

        _log(block == BlockId.Air
            ? $"place {step.Item}@{step.X},{step.Y},{step.Z}: refused: nothing was placed and no reason was recorded"
            : $"place {step.Item}@{step.X},{step.Y},{step.Z}: placed {BlockDefinition.Get(block).Name}{(_sim.Grid.GetState(step.X, step.Y, step.Z) is var state and not 0 ? $" (state {state})" : string.Empty)}");
        return true;
    }

    // The words of a refused placement (K08): the reason the simulation recorded, the block in the cell for an occupied one.
    private static string DescribeRefusal(PlaceRefusal reason, string item, BlockId occupant) => reason switch
    {
        PlaceRefusal.OutOfReach => "out of reach",
        PlaceRefusal.NoItem => $"no {item} in the bag",
        PlaceRefusal.NoBlock => $"{item} makes no block",
        PlaceRefusal.Occupied => $"cell occupied by {BlockDefinition.Get(occupant).Name}",
        PlaceRefusal.NoNeighbour => "no block next to it",
        PlaceRefusal.NoRoom => BlockDefinition.FromName(item) is { Decor: true } ? "a plant needs a block below" : "a door needs air above it and a block below", // G01: the plant items are named like their blocks
        PlaceRefusal.Overlaps => "overlaps the player",
        PlaceRefusal.WrongGround => "the ground below is the wrong kind for it", // G02
        _ => reason.ToString(),
    };

    // How many of the block's drop the inventory holds now.
    private int DropCount(BlockId block) => BlockDefinition.Get(block).Drop is { } drop ? _sim.Inventory.Count(drop) : 0;

    private void AimAt(int x, int y, int z)
    {
        var body = _sim.Player;
        const double U = VoxelPhysics.UnitsPerBlock;
        _look.LookAt(body.EyeX / U, body.EyeY / U, body.EyeZ / U, x + 0.5, y + 0.5, z + 0.5);
    }
}
