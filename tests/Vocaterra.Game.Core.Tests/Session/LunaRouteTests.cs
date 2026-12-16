using Vocaterra.Game.Core.Items;
using Vocaterra.Game.Core.Navigation;
using Vocaterra.Game.Core.Npc;
using Vocaterra.Game.Core.Save;
using Vocaterra.Game.Core.Session;
using Vocaterra.Game.Core.Tests.TestSupport;
using Vocaterra.Game.Core.Voxel;

namespace Vocaterra.Game.Core.Tests.Session;

public sealed class LunaRouteTests
{
    [Fact]
    public void LunaWaitsAtTheBendAndRejoinsAPlayerWhoTookAShortcutPastTheBridge()
    {
        var session = StartWalk();
        var exit = FeetAt(session, "luna.exit");
        var bend = FeetAt(session, "luna.bend");
        session.Simulation.TeleportTo(exit);
        for (var i = 0; i < 1000 && !session.Journey.WaitingForPlayer; i++)
        {
            session.Step([]);
        }

        Assert.True(session.Journey.WaitingForPlayer);
        Assert.Equal(bend, session.Journey.CurrentFeetBlock);
        session = SaveGame.Load(SaveGame.Save(session), TestGame.Data, TestGame.Route, bumpSession: false);
        for (var i = 0; i < 60; i++)
        {
            session.Step([]);
        }

        Assert.True(session.Journey.WaitingForPlayer);
        Assert.Equal(bend, session.Journey.CurrentFeetBlock);
        session.Simulation.TeleportTo(FeetAt(session, "luna.bank"));
        for (var i = 0; i < 1000 && !session.Journey.BridgeGreeted; i++)
        {
            session.Step([]);
        }

        Assert.True(session.Journey.BridgeGreeted);
        Assert.Equal(FeetAt(session, "luna.bank"), session.Journey.CurrentFeetBlock);
    }

    [Theory]
    [InlineData(42UL)]
    [InlineData(7UL)]
    public void LunaReroutesAroundANewWallAndABlockedLandmarkWithoutJumpingOrSkippingTheBridge(ulong seed)
    {
        var session = StartWalk(seed);
        session.Simulation.TeleportTo(FeetAt(session, "village"));
        var grid = session.Scene.Grid;
        var journey = session.Journey;
        var exit = FeetAt(session, "luna.exit");
        var firstLeg = WalkPlanner.Plan(grid, journey.CurrentFeetBlock, exit.X, exit.Z);
        Assert.NotNull(firstLeg);
        session.Step([]); // cache the route before the player alters it
        var start = journey.CurrentFeetBlock;
        var wall = new BlockPos(start.X + Math.Sign(firstLeg[0].X - start.X), start.Y, start.Z + Math.Sign(firstLeg[0].Z - start.Z));
        foreach (var cell in new[] { wall, exit })
        {
            for (var y = cell.Y; y < cell.Y + 3; y++)
            {
                grid.SetBlock(cell.X, y, cell.Z, BlockId.Stone);
            }
        }

        for (var i = 0; i < 3500 && journey.Stage == LunaJourneyStage.WalkingToVillage; i++)
        {
            var (x, z) = (journey.SmoothX, journey.SmoothZ);
            session.Step([]);
            var feet = journey.CurrentFeetBlock;
            Assert.True(Math.Abs(journey.SmoothX - x) <= 0.07 && Math.Abs(journey.SmoothZ - z) <= 0.07);
            Assert.NotEqual((wall.X, wall.Z), (feet.X, feet.Z));
            Assert.NotEqual((exit.X, exit.Z), (feet.X, feet.Z));
        }

        Assert.True(journey.BridgeGreeted);
        Assert.Equal(LunaJourneyStage.SettledAtCottage, journey.Stage);
        Assert.Equal(FeetAt(session, "cottage.luna"), journey.CurrentFeetBlock);
    }

    private static BlockPos FeetAt(VoxelSession session, string name)
    {
        var point = session.Scene.Point(name);
        return point with { Y = point.Y + 1 };
    }

    private static VoxelSession StartWalk(ulong seed = TestGame.Seed)
    {
        var session = TestGame.NewSession(seed);
        session.NeedsEnabled = false;
        Stage.TeleportToNpc(session, NpcService.GuideAgent);
        _ = session.OpenTalk(NpcService.GuideAgent);
        session.EndTalk();
        session.Simulation.GrantItems(ItemId.Wood, LunaJourney.RequiredWood);
        session.Simulation.GrantItems(ItemId.Berry, LunaJourney.RequiredFruit);
        Assert.True(session.HandOverToLuna());
        return session;
    }
}
