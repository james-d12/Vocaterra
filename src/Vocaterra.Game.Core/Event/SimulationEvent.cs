namespace Vocaterra.Game.Core.Event;

/// <summary>What happened during a tick.</summary>
public enum SimulationEventKind
{
    /// <summary>The player left the ground with a jump.</summary>
    PlayerJumped = 0,

    /// <summary>The player touched the ground after being in the air.</summary>
    PlayerLanded = 1,

    /// <summary>A tile was mined and its drop (if any) went to the inventory.</summary>
    TileMined = 2,

    /// <summary>A block was placed from the selected hotbar slot.</summary>
    TilePlaced = 3,

    /// <summary>A recipe was crafted: the ingredients left the inventory and the output went in.</summary>
    ItemCrafted = 4,

    /// <summary>
    /// (3D, S1) A gather tick on a block: <see cref="SimulationEvent.X"/>, <see cref="SimulationEvent.Y"/> and <see cref="SimulationEvent.Z"/> are
    /// the block, <see cref="SimulationEvent.Detail"/> the ticks spent so far and <see cref="SimulationEvent.Amount"/> the ticks it needs.
    /// </summary>
    GatherProgress = 5,

    /// <summary>
    /// (3D, S1) A block was gathered: the position is in X, Y, Z and <see cref="SimulationEvent.Detail"/> is the old block id (a cast
    /// <c>BlockId</c>). The cell now holds the block's replacement (air, or a plain bush for a berry bush).
    /// </summary>
    BlockRemoved = 6,

    /// <summary>(3D, S1) An item went into the inventory: <see cref="SimulationEvent.Detail"/> is the item id and <see cref="SimulationEvent.Amount"/> how many.</summary>
    ItemPickedUp = 7,

    /// <summary>(3D, S1) A block was placed: the position is in X, Y, Z, <see cref="SimulationEvent.Detail"/> the new block id and <see cref="SimulationEvent.Amount"/> the item id used.</summary>
    BlockPlaced = 8,

    /// <summary>(3D, S6) An empty bottle was filled at the water: the position is the water block in X, Y, Z and <see cref="SimulationEvent.Detail"/> is the new item id.</summary>
    BottleFilled = 9,

    /// <summary>(3D, S6) The player worked on water with no bottle: the position is the water block. Raised once per hold; the front-end shows a short hint (nothing is blocked).</summary>
    WaterWithoutBottle = 10,

    /// <summary>(Water, H03) The player's air is at zero under water: raised the tick it ran out and every second while it stays out. <see cref="SimulationEvent.Detail"/> is 0.</summary>
    OutOfAir = 11,

    /// <summary>(Water, H03) The air became full again after the player came up.</summary>
    BreathRestored = 12,

    /// <summary>(Atmosphere, E01) The day clock crossed into another phase: <see cref="SimulationEvent.Detail"/> is the new phase (a cast <c>DayPhase</c>). Raised once at each boundary of the running clock, not for a jump (a sleep, a held hour, a load).</summary>
    DayPhaseChanged = 13,

    /// <summary>(Atmosphere, E04) The weather changed kind (a spell's end, a morning roll, a forced kind): <see cref="SimulationEvent.Detail"/> is the new kind's index in the weather data. Raised once per change, not for a load.</summary>
    WeatherChanged = 14,

    /// <summary>(Land, Y09) A block that would have been placed was refused because its column is protected: the cell is in X, Y, Z and <see cref="SimulationEvent.Detail"/> is the protection (a cast <c>Land.Protection</c>: village, camp or road). The item stays in the bag.</summary>
    PlaceRefused = 15,

    /// <summary>(Land, Y09) The player worked on a plank block outside their own land, where planks cannot be taken back: the position is the block. Raised once per hold, like <see cref="WaterWithoutBottle"/>.</summary>
    TakeBackRefused = 16,

    /// <summary>(Land, Y12) The player held the gather button on a block of their camp for the whole time it takes to pack it: the position is the block. The session packs the camp up.</summary>
    CampPackRequested = 17,

    /// <summary>(Equipment, I03a) An item was put on: <see cref="SimulationEvent.Detail"/> is the item id, <see cref="SimulationEvent.Amount"/> the flat index of the slot (<c>EquipmentData.FlatIndex</c>).</summary>
    ItemEquipped = 18,

    /// <summary>(Equipment, I03a) An item was taken off: <see cref="SimulationEvent.Detail"/> is the item id, <see cref="SimulationEvent.Amount"/> the flat index of the slot it left.</summary>
    ItemUnequipped = 19,

    /// <summary>(Equipment, I03a) An equip or unequip was refused and changed nothing: <see cref="SimulationEvent.Detail"/> is the reason (a cast <c>EquipResult</c>), <see cref="SimulationEvent.Amount"/> the flat index of the slot, or -1 when the slot does not exist.</summary>
    EquipRefused = 20,

    /// <summary>(Interaction, I02) A slot move by hand was refused and changed nothing: <see cref="SimulationEvent.Detail"/> is the reason (a cast <c>MoveReason</c>), <see cref="SimulationEvent.Amount"/> the equipment's reason when a worn slot refused (a cast <c>EquipResult</c>, 0 otherwise), X the container's id, Y the slot and Z the action (a cast <c>MoveAction</c>).</summary>
    MoveRefused = 21,

    /// <summary>(Durability, I07) A tool reached its durability and is worn out: <see cref="SimulationEvent.Detail"/> is the item id. Raised once, the tick it wears out; it still works at bare hands' speed and is never lost.</summary>
    ToolWorn = 22,

    /// <summary>(Durability, I07) A piece of gear (anything that is not a tool) reached its durability: <see cref="SimulationEvent.Detail"/> is the item id. Raised once; it gives no stats until it is repaired.</summary>
    GearWornOut = 23,

    /// <summary>(Durability, I07) An item was repaired at the workbench and has no wear again: <see cref="SimulationEvent.Detail"/> is the item id.</summary>
    ItemRepaired = 24,

    /// <summary>(Craft anything, J01) The cheat gave an item free: <see cref="SimulationEvent.Detail"/> is the item id and <see cref="SimulationEvent.Amount"/> how many went in. It is a pickup for the bag, the log, the sound and the objectives, but it teaches nothing: the session's learning (word cards, heard and read) ignores it (D-game-40 item 4).</summary>
    ItemGiven = 25,

    /// <summary>(Building, K07) An oak door, fence gate or trapdoor was opened or closed: the cell clicked is in X, Y, Z, <see cref="SimulationEvent.Detail"/> is the block id and <see cref="SimulationEvent.Amount"/> is 1 when it opened, 0 when it closed.</summary>
    PieceToggled = 26,

    /// <summary>(Building, K07) A toggle was refused and changed nothing: the cell is in X, Y, Z, <see cref="SimulationEvent.Detail"/> is the block id and <see cref="SimulationEvent.Amount"/> the reason (a cast <c>ToggleRefusal</c>).</summary>
    ToggleRefused = 27,

    /// <summary>(Building, K08) A placement was refused and changed nothing: the cell is in X, Y, Z, <see cref="SimulationEvent.Detail"/> is the item id and <see cref="SimulationEvent.Amount"/> the reason (a cast <c>PlaceRefusal</c>). A land refusal is <see cref="PlaceRefused"/>, not this.</summary>
    BuildRefused = 28,

    /// <summary>(Gathering, G02) The decorative tuft on the top of a grass block was cleared by hand: the grass block's cell is in X, Y, Z. The block stays (it gets the cut mark, <c>BlockState.Grass</c>) and nothing is dropped.</summary>
    TuftCleared = 29,
}

/// <summary>An event a tick produced, for sounds, particles and the guide. </summary>
/// <param name="Kind">What happened.</param>
/// <param name="Tick">The tick in which it happened (the simulation's tick after that step).</param>
/// <param name="X">The block or tile column of a 3D event, otherwise 0.</param>
/// <param name="Y">The block layer of a 3D event, otherwise 0.</param>
/// <param name="Z">The block row of a 3D event, otherwise 0.</param>
/// <param name="Detail">A kind-specific number (see the kind), otherwise 0.</param>
/// <param name="Amount">A second kind-specific number (see the kind), otherwise 0.</param>
public readonly record struct SimulationEvent(SimulationEventKind Kind, long Tick, int X = 0, int Y = 0, int Z = 0, int Detail = 0, int Amount = 0);
