namespace Vocaterra.Game.Core.Event;

/// <summary>Why a toggle of an oak door, gate or trapdoor was refused (K07), the <see cref="SimulationEvent.Amount"/> of <see cref="SimulationEventKind.ToggleRefused"/>.</summary>
public enum ToggleRefusal
{
    /// <summary>The piece is out of the player's reach.</summary>
    OutOfReach = 1,

    /// <summary>The piece's new shape would overlap the player's box: nobody is shut in.</summary>
    WouldTrapPlayer = 2,
}
