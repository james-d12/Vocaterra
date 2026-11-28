using Vocaterra.Game.Core.Items;
using Vocaterra.Game.Core.Scripted;
using Vocaterra.Game.Core.Session;
using Vocaterra.Game.Core.Simulation;
using Vocaterra.Game.Core.Tests.Land;
using Vocaterra.Game.Core.Tests.TestSupport;
using Vocaterra.Game.Core.Voxel;

namespace Vocaterra.Game.Core.Tests.Scripted;

/// <summary>
/// The scripted <c>--place item@x,y,z</c> step with the oak pieces (K06, for the K08 scripts): the script aims at the cell, so the facing is the direction from the player to the cell, and the log line names the state.
/// </summary>
public sealed class OakPlaceStepTests
{
    private static List<string> Go(VoxelSession session, params VoxelStep[] steps)
    {
        var log = new List<string>();
        var look = new LookControl();
        var script = new VoxelScript(session.Simulation, look, steps, static name => (ItemId?)(name switch { "oak-stairs" => 124, "oak-slab" => 125, "oak-door" => 128, _ => (int?)null }), log.Add);
        var commands = new List<VoxelCommand>();
        for (var tick = 0; tick < 600 && !script.IsDone; tick++)
        {
            script.Fill(commands);
            commands.Insert(0, VoxelCommand.Look(look.Yaw, look.Pitch));
            session.Step(commands);
        }

        Assert.True(script.IsDone);
        return log;
    }

    private static (VoxelSession Session, BlockPos Cell) Meadow()
    {
        var session = TestGame.NewSession(LandTestScene.Seed);
        foreach (var item in new[] { 124, 125, 128 })
        {
            _ = session.Simulation.GrantItems((ItemId)item, 4);
        }

        var cell = LandTestScene.StandBeside(session, LandTestScene.NorthPlot.X + 5, LandTestScene.NorthPlot.Z + 5); // the player stands two blocks south of the cell
        return (session, cell);
    }

    [Fact]
    public void Given_APlaceStepForStairsFromTheSouth_When_TheScriptRuns_Then_TheyClimbNorthAndTheLogNamesTheState()
    {
        var (session, cell) = Meadow();

        var log = Go(session, VoxelStep.Place("oak-stairs", cell.X, cell.Y, cell.Z));

        Assert.Equal(BlockId.OakStairs, session.Scene.Grid.GetBlock(cell.X, cell.Y, cell.Z));
        Assert.Equal(BlockState.Stairs.Pack(Facing.North, false), session.Scene.Grid.GetState(cell.X, cell.Y, cell.Z));
        Assert.Equal($"place oak-stairs@{cell.X},{cell.Y},{cell.Z}: placed oak-stairs", Assert.Single(log)); // north is state 0: nothing to add
    }

    [Fact]
    public void Given_APlaceStepForADoorAndASlabFromTheEast_When_TheScriptRuns_Then_TheirStatesFollowTheDirectionOfTheCell()
    {
        var (session, cell) = Meadow();
        var east = new BlockPos(cell.X + 2, Vocaterra.Game.Core.Land.LandRules.GroundOf(session.Scene.Grid, cell.X + 2, cell.Z).Y + 1, cell.Z); // stand east of the cell, so the cell lies to the west
        session.Simulation.TeleportTo(east);

        var log = Go(session, VoxelStep.Place("oak-door", cell.X, cell.Y, cell.Z));

        Assert.Equal(BlockState.Door.Pack(Facing.West, false, false, false), session.Scene.Grid.GetState(cell.X, cell.Y, cell.Z));
        Assert.Equal(BlockState.Door.Pack(Facing.West, false, false, true), session.Scene.Grid.GetState(cell.X, cell.Y + 1, cell.Z));
        Assert.Contains("placed oak-door (state 3)", Assert.Single(log), StringComparison.Ordinal);
    }

    [Fact]
    public void Given_AToggleStepOnAPlacedDoor_When_TheScriptRuns_Then_TheLogSaysOpenedThenClosed()
    {
        var (session, cell) = Meadow();
        _ = Go(session, VoxelStep.Place("oak-door", cell.X, cell.Y, cell.Z));

        var log = Go(session, VoxelStep.Toggle(cell.X, cell.Y, cell.Z), VoxelStep.Toggle(cell.X, cell.Y + 1, cell.Z));

        Assert.Equal([$"toggle {cell.X},{cell.Y},{cell.Z}: opened oak-door", $"toggle {cell.X},{cell.Y + 1},{cell.Z}: closed oak-door"], log);
        Assert.False(BlockState.Door.Open(session.Scene.Grid.GetState(cell.X, cell.Y, cell.Z)));
    }

    [Fact]
    public void Given_AToggleStepOnAnotherBlockAndOnAPieceOutOfReach_When_TheScriptRuns_Then_TheLogSaysRefused()
    {
        var (session, cell) = Meadow();
        var grid = session.Scene.Grid;
        var far = new BlockPos(cell.X, cell.Y, cell.Z - 12);
        grid.SetBlock(far.X, far.Y, far.Z, BlockId.OakTrapdoor, BlockState.Trapdoor.Pack(Facing.North, false, false));

        var log = Go(session, VoxelStep.Toggle(cell.X, cell.Y - 1, cell.Z), VoxelStep.Toggle(far.X, far.Y, far.Z));

        Assert.Equal($"toggle {cell.X},{cell.Y - 1},{cell.Z}: refused: {BlockDefinition.Get(grid.GetBlock(cell.X, cell.Y - 1, cell.Z)).Name} does not open", log[0]);
        Assert.StartsWith($"toggle {far.X},{far.Y},{far.Z}: refused: out of reach", log[1], StringComparison.Ordinal);
        Assert.False(BlockState.Trapdoor.Open(grid.GetState(far.X, far.Y, far.Z)));
    }
}
