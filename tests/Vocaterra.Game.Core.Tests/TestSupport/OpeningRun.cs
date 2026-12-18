using Vocaterra.Game.Core.Language.Words;
using Vocaterra.Game.Core.Npc;
using Vocaterra.Game.Core.Session;
using Vocaterra.Game.Core.Voxel;

namespace Vocaterra.Game.Core.Tests.TestSupport;

/// <summary>
/// The new opening played headless on the bundle's route (ON06): down the trail to the forest clearing, five wood and three wild fruit gathered by hand, the handover to Luna,
/// then the walk with her to her cottage. It stands in for the old camp run: the session it returns has met Luna, finished the supply checklist (help-luna) and the walk, and the
/// player stands at Luna's cottage with the beacon on the inn.
/// </summary>
internal static class OpeningRun
{
    /// <summary>What the run did: the session, the word cards the pickups showed and the state digest at the end.</summary>
    internal readonly record struct Result(VoxelSession Session, List<WordCard> Cards, string Digest);

    /// <summary>Plays the whole opening from the spawn.</summary>
    public static Result Play(ulong seed = TestGame.Seed)
    {
        var (session, cards) = GatherForLuna(seed);
        HandOverAndWalk(session);
        return new Result(session, cards, session.Simulation.ComputeStateDigest());
    }

    /// <summary>Plays the opening as far as the supplies: the player has walked to the clearing and holds five wood and three fruit, and has not yet met Luna.</summary>
    public static (VoxelSession Session, List<WordCard> Cards) GatherForLuna(ulong seed = TestGame.Seed)
    {
        var scene = TestGame.Route(seed);
        var session = new VoxelSession(TestGame.Data, seed, GuideSession.DefaultStartedAt, scene, CreditRules.FullTyped);
        var cards = new List<WordCard>();
        var grid = scene.Grid;

        var clearing = scene.Point(LunaJourney.ClearingPoint);
        Assert.True(VoxelWalker.WalkTo(session, cell => Distance(cell, new BlockPos(clearing.X, clearing.Y + 1, clearing.Z)) <= 3.0), "no way down the trail to the forest clearing");

        for (var gathered = 0; gathered < LunaJourney.RequiredWood; gathered++)
        {
            var trunk = FindNearest(grid, BlockId.Trunk, session.Simulation.Player.FeetBlock, out var stand);
            Assert.True(trunk is not null, "a tree is near the clearing");
            Assert.True(VoxelWalker.WalkTo(session, cell => cell == stand!.Value));
            Assert.True(VoxelWalker.Gather(session, trunk!.Value));
            cards.AddRange(session.TakeWordCards());
        }

        for (var berries = 0; berries < LunaJourney.RequiredFruit; berries++)
        {
            var bush = FindNearest(grid, BlockId.BerryBush, session.Simulation.Player.FeetBlock, out var stand);
            Assert.True(bush is not null, "a wild berry bush is left");
            Assert.True(VoxelWalker.WalkTo(session, cell => cell == stand!.Value));
            Assert.True(VoxelWalker.Gather(session, bush!.Value));
            cards.AddRange(session.TakeWordCards());
        }

        return (session, cards);
    }

    /// <summary>Meets Luna, hands the supplies over and walks to her cottage with her until she has settled there.</summary>
    public static void HandOverAndWalk(VoxelSession session, bool takeLesson = false)
    {
        Assert.True(Stage.WalkToNpc(session, NpcService.GuideAgent), "no path to Luna");
        _ = session.OpenTalk(NpcService.GuideAgent);
        if (takeLesson)
        {
            _ = LessonDriver.CompleteAll(session, "first-words");
        }
        else
        {
            LessonDriver.SkipPractice(session);
        }

        session.EndTalk();
        Assert.True(session.HandOverToLuna(), "the supplies are handed over");

        var cottage = session.Scene.Point(LunaJourney.CottagePoint);
        Assert.True(VoxelWalker.WalkTo(session, cell => Distance(cell, new BlockPos(cottage.X, cottage.Y + 1, cottage.Z)) <= 4.0), "no way to Luna's cottage");
        for (var tick = 0; tick < 4000 && session.Journey.Stage != LunaJourneyStage.SettledAtCottage; tick++)
        {
            session.Step([]);
        }

        Assert.Equal(LunaJourneyStage.SettledAtCottage, session.Journey.Stage);
    }

    internal static BlockPos? FindTrunk(VoxelGrid grid, BlockPos from, out BlockPos? stand) => FindNearest(grid, BlockId.Trunk, from, out stand);

    internal static BlockPos? FindBerryBush(VoxelGrid grid, BlockPos from, out BlockPos? stand) => FindNearest(grid, BlockId.BerryBush, from, out stand);

    private static BlockPos? FindNearest(VoxelGrid grid, BlockId kind, BlockPos from, out BlockPos? stand)
    {
        foreach (var cell in grid.BlocksOfKind(kind).OrderBy(c => Distance(c, from)))
        {
            if (Standing(grid, cell, out var cellStand))
            {
                stand = cellStand;
                return cell;
            }
        }

        stand = null;
        return null;
    }

    private static bool Standing(VoxelGrid grid, BlockPos target, out BlockPos? stand)
    {
        for (var dz = -2; dz <= 2; dz++)
        {
            for (var dx = -2; dx <= 2; dx++)
            {
                var feet = new BlockPos(target.X + dx, target.Y, target.Z + dz);
                if ((dx == 0 && dz == 0) || grid.IsSolid(feet.X, feet.Y, feet.Z) || grid.IsSolid(feet.X, feet.Y + 1, feet.Z) || !grid.IsSolid(feet.X, feet.Y - 1, feet.Z))
                {
                    continue;
                }

                if (Distance(feet, target) <= 2.5)
                {
                    stand = feet;
                    return true;
                }
            }
        }

        stand = null;
        return false;
    }

    private static double Distance(BlockPos a, BlockPos b)
    {
        var dx = a.X - b.X;
        var dy = a.Y - b.Y;
        var dz = a.Z - b.Z;
        return Math.Sqrt((dx * dx) + (dy * dy) + (dz * dz));
    }
}
