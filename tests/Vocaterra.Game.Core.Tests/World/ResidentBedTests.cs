using Vocaterra.Game.Core.Tests.TestSupport;
using Vocaterra.Game.Core.Voxel;
using Vocaterra.Game.Core.World.Layout;

namespace Vocaterra.Game.Core.Tests.World;

public sealed class ResidentBedTests
{
    [Theory]
    [InlineData("house.luna", "bed.luna")]
    [InlineData("house.mar", "bed.mar")]
    [InlineData("bakery", "bed.baker")]
    [InlineData("smithy", "bed.smith")]
    [InlineData("house1", "bed.farmer")]
    [InlineData("house2", "bed.mayor")]
    [InlineData("house.shopkeeper", "bed.shopkeeper")]
    [InlineData("inn.quarters", "bed.innkeeper")]
    public void ABodyWalksThroughTheFrontDoorToTheResidentsBed(string house, string bed)
    {
        var session = TestGame.NewSession();
        var grid = session.Scene.Grid;
        var building = TestGame.Data.Scene.Props.Single(prop => prop.Name == house);
        var centre = session.Scene.Point(house);
        var (dx, dz) = building.Facing switch
        {
            Direction.North => (0, -1),
            Direction.South => (0, 1),
            Direction.West => (-1, 0),
            _ => (1, 0),
        };
        var door = new BlockPos(
            dx == 0 ? centre.X : building.X + (dx < 0 ? 0 : building.Width - 1),
            centre.Y + 1,
            dz == 0 ? centre.Z : building.Z + (dz < 0 ? 0 : building.Depth - 1));
        var outside = door with { X = door.X + dx, Z = door.Z + dz };
        Assert.Equal(BlockId.Door, grid.GetBlock(door.X, door.Y, door.Z));
        Assert.Equal(BlockId.Door, grid.GetBlock(door.X, door.Y + 1, door.Z));
        Assert.True(VoxelWalker.IsStandable(grid, outside));
        var point = session.Scene.Point(bed);
        var head = Assert.Single(grid.BlocksOfKind(BlockId.Bed), p => p.X == point.X && p.Z == point.Z);
        Assert.InRange(head.X, building.X + 1, building.X + building.Width - 2);
        Assert.InRange(head.Z, building.Z + 1, building.Z + building.Depth - 2);
        var foot = Assert.Single(grid.BlocksOfKind(BlockId.BedFoot), p => p.Y == head.Y && Math.Abs(p.X - head.X) + Math.Abs(p.Z - head.Z) == 1);
        session.Simulation.TeleportTo(outside);
        Assert.True(VoxelWalker.WalkTo(session, p => p == foot, maxTicks: 600));
        Assert.Equal(foot, session.Simulation.Player.FeetBlock);
    }
}
