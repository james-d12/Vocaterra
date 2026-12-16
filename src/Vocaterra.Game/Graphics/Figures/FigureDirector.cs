using Microsoft.Xna.Framework;
using Vocaterra.Game.Core.Dialogue;
using Vocaterra.Game.Core.Mathematics;
using Vocaterra.Game.Core.Npc;
using Vocaterra.Game.Core.Physics;
using Vocaterra.Game.Core.Session;
using Vocaterra.Game.Core.Simulation;
using Vocaterra.Game.Core.Voxel;
using Vocaterra.Game.Core.World;
using Vocaterra.Game.Graphics.World;

namespace Vocaterra.Game.Graphics.Figures;

/// <summary>
/// The figures in the scene (S15): the NPCs, who face the player and gesture while they talk with them, the one under the crosshair, and the
/// player's own figure for the view over the shoulder, whose stride follows the distance walked.
/// </summary>
public sealed class FigureDirector : ITickObserver
{
    private readonly VoxelSimulation _sim;
    private readonly LookControl _look;
    private readonly DialogueModel _dialogue;
    private readonly PlayerGear _gear;
    private readonly LunaJourney? _journey;
    private double _walkDistance;
    private (double X, double Z)? _lastWalkPoint;

    /// <summary>Creates the figures of a scene's NPCs.</summary>
    /// <param name="scene">The scene whose NPCs stand in the world.</param>
    /// <param name="sim">The simulation whose body is the player.</param>
    /// <param name="look">The player's look.</param>
    /// <param name="dialogue">The panel: the NPC it is open on is the one talking.</param>
    /// <param name="npcs">The NPCs' data (their labels and looks).</param>
    /// <param name="gear">What the worn gear looks like, or <see langword="null"/> to watch the simulation's own equipment.</param>
    /// <param name="journey">Optional live Luna journey tracker for dynamic movement and walk animation (ON06).</param>
    public FigureDirector(Scene scene, VoxelSimulation sim, LookControl look, DialogueModel dialogue, NpcRoster npcs, PlayerGear? gear = null, LunaJourney? journey = null)
    {
        _gear = gear ?? new PlayerGear(sim.Equipment);
        _journey = journey;
        Figures = NpcFigures.FromScene(scene, npcs);
        _sim = sim;
        _look = look;
        _dialogue = dialogue;
    }

    /// <summary>The NPCs' figures, in the scene's order.</summary>
    public IReadOnlyList<NpcFigure> Figures { get; }

    /// <summary>
    /// Once a tick: the figures in a conversation face the player and gesture, the others stand as the scene put them, and the distance the
    /// player has walked grows.
    /// </summary>
    public void AfterTick()
    {
        var px = _sim.Player.CenterX / (double)VoxelPhysics.UnitsPerBlock;
        var pz = _sim.Player.CenterZ / (double)VoxelPhysics.UnitsPerBlock;
        foreach (var figure in Figures)
        {
            if (_journey is not null && string.Equals(figure.Name, NpcService.GuideAgent, StringComparison.Ordinal))
            {
                figure.LiveFeet = (_journey.SmoothX, _journey.SmoothY, _journey.SmoothZ);
                figure.Walking = _journey.IsWalking;
                figure.WalkPhase = _journey.WalkPhase;
                if (_journey.IsWalking)
                {
                    figure.FacingSteps = _journey.FacingYaw;
                }
            }

            figure.Talking = _dialogue.IsOpen && string.Equals(_dialogue.Npc, figure.Name, StringComparison.Ordinal);
            if (!figure.Walking)
            {
                FigureFacing.Update(figure, px, pz);
            }
        }

        if (_lastWalkPoint is { } last)
        {
            _walkDistance += Math.Sqrt(((px - last.X) * (px - last.X)) + ((pz - last.Z) * (pz - last.Z)));
        }

        _lastWalkPoint = (px, pz);
    }

    /// <inheritdoc />
    void ITickObserver.AfterTick(IReadOnlyList<VoxelCommand> commands) => AfterTick();

    /// <summary>The NPC figure under the crosshair from <paramref name="eye"/>, within reach with no block in the way: the one E talks to.</summary>
    public NpcFigure? Aimed(Vector3 eye)
    {
        if (_dialogue.IsOpen)
        {
            return null;
        }

        var from = (x: (double)eye.X, y: (double)eye.Y, z: (double)eye.Z);
        foreach (var figure in Figures)
        {
            var point = NpcAim.BodyOf(figure.CurrentFeet);
            if (NpcAim.Hits(from, _look.Yaw, _look.Pitch, point)
                && !LineOfSight.Blocked(_sim.Grid, (eye.X, eye.Y, eye.Z), ((float)point.X, (float)point.Y, (float)point.Z), NpcAim.Distance(from, point)))
            {
                return figure;
            }
        }

        return null;
    }

    /// <summary>The player's own figure for the view over the shoulder: at the feet of the body, facing the look.</summary>
    public PlayerAvatar Avatar()
    {
        var body = _sim.Player;
        var moving = body.VelocityX != 0 || body.VelocityZ != 0;
        _gear.Refresh();
        return new PlayerAvatar(
            (float)(body.CenterX / (double)VoxelPhysics.UnitsPerBlock),
            (float)(body.FeetY / (double)VoxelPhysics.UnitsPerBlock),
            (float)(body.CenterZ / (double)VoxelPhysics.UnitsPerBlock),
            (float)(_look.YawSteps * Math.Tau / Angles.StepsPerTurn),
            (float)(_look.PitchSteps * Math.Tau / Angles.StepsPerTurn),
            (float)(_walkDistance * 2.6),
            moving,
            _gear.Appearance.IsNone ? null : _gear);
    }
}
