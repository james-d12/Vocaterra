using Vocaterra.Game.Core.Event;
using Vocaterra.Game.Core.Items;
using Vocaterra.Game.Core.Language.Words;
using Vocaterra.Game.Core.Npc;
using Vocaterra.Game.Core.Session;
using Vocaterra.Game.Core.Tests.TestSupport;
using Vocaterra.Game.Core.Voxel;

namespace Vocaterra.Game.Core.Tests.Session;

/// <summary>
/// The opening's supply objective played headless from the spawn on the bundle's route (ON06, <c>game/objectives/help-luna.json</c>; once the guide's camp, the ring and the workbench there): the walk down the
/// trail to the forest clearing, five wood cut from the trunks and three wild fruit picked from the bushes round it, all before Luna is met. The checklist reads
/// <c>madera 5/5 · frutas 3/3 · Luna 0/1</c>; the handover step waits for Luna to take the supplies, which takes meeting her first.
/// </summary>
public sealed class CampObjectiveTests
{
    private const string TwoOfThree = "Ayuda: madera 5/5 · frutas 3/3 · Luna 0/1";

    /// <summary>
    /// Plays the opening's gathering once and returns the session and what it did (the name is the old camp run's, which other test classes use as "a game that has been played a while").
    /// Luna is not met and holds nothing yet: the wood and the fruit are in the bag, counted early.
    /// </summary>
    internal static (VoxelSession Session, List<WordCard> Cards, string Digest) PlayCamp(ulong seed = TestGame.Seed)
    {
        var scene = TestGame.Route(seed);
        var session = new VoxelSession(TestGame.Data, seed, GuideSession.DefaultStartedAt, scene, CreditRules.FullTyped);
        var cards = new List<WordCard>();
        var grid = scene.Grid;

        // The player wakes on the ledge: the walk begins with the trail down to Luna's forest clearing.
        var clearing = scene.Point(LunaJourney.ClearingPoint);
        Assert.True(VoxelWalker.WalkTo(session, cell => Distance(cell, new BlockPos(clearing.X, clearing.Y + 1, clearing.Z)) <= 3.0), "no way down to the forest clearing");

        // Five trunks: each gathered block is one wood, the trunk's own cell turns to air. Walk next to the nearest ones, one tree at a time. Luna asks for five wood in the bag (#32).
        var gathered = 0;
        while (gathered < 5)
        {
            var trunk = FindTrunk(grid, session.Simulation.Player.FeetBlock, out var stand);
            Assert.True(trunk is not null && stand is not null, "a tree is near the clearing");
            var standing = stand!.Value;
            Assert.True(VoxelWalker.WalkTo(session, cell => cell == standing));
            Assert.True(VoxelWalker.Gather(session, trunk!.Value));
            gathered++;
            cards.AddRange(session.TakeWordCards());
        }

        // Three wild berry bushes: each one gives a berry and becomes a plain bush.
        var berries = 0;
        while (berries < 3)
        {
            var bush = FindBerryBush(grid, session.Simulation.Player.FeetBlock, out var stand);
            Assert.True(bush is not null, "a berry bush is left");
            Assert.True(VoxelWalker.WalkTo(session, cell => cell == stand!.Value));
            Assert.True(VoxelWalker.Gather(session, bush!.Value));
            berries++;
            cards.AddRange(session.TakeWordCards());
        }

        return (session, cards, session.Simulation.ComputeStateDigest());
    }

    [Fact]
    public void NoTorchIsEverRaisedAtALunaRingBecauseTheShippedWorldHasNone()
    {
        // ON06 removed her ring: the opening raises no torch_at_ring (a player's own camp does, with its own name, CampLifeTests).
        var (session, _, _) = PlayCamp();

        Assert.DoesNotContain(session.Events.OfType<WorldEvent>(), static e => e.Name == WorldEvents.TorchAtRing);
        Assert.False(session.Scene.Points.ContainsKey("firering"));
        var clearing = session.Scene.Point(LunaJourney.ClearingPoint);
        Assert.DoesNotContain(session.Scene.Grid.BlocksOfKind(BlockId.FireRing), ring => Math.Abs(ring.X - clearing.X) <= 20 && Math.Abs(ring.Z - clearing.Z) <= 20); // her ring was here
    }

    [Fact]
    public void FromSpawnGatheringReadsTwoOfThreeStepsBeforeLunaIsMet()
    {
        var (session, _, _) = PlayCamp();

        Assert.Equal(TwoOfThree, session.Objective.Summary);
        Assert.False(session.Objective.Complete);
        Assert.Equal(5, session.Simulation.Inventory.Count(ItemId.Wood));
        Assert.Equal(3, session.Simulation.Inventory.Count(ItemId.Berry));
        Assert.Equal(LunaJourneyStage.NotMet, session.Journey.Stage);
    }

    [Fact]
    public void TheHandoverStepCompletesOnLunaTakingTheSuppliesOnceSheIsMetAndTheChecklistIsDone()
    {
        var (session, _, _) = PlayCamp();
        Stage.TeleportToNpc(session, NpcService.GuideAgent);
        _ = session.OpenTalk(NpcService.GuideAgent);
        session.EndTalk();

        Assert.True(session.HandOverToLuna());
        session.Step([]);

        Assert.True(session.Objective.Complete);
        Assert.Equal("Ayuda: madera 5/5 · frutas 3/3 · Luna 1/1", session.Objective.Summary);
        Assert.Equal(1, session.Events.OfType<WorldEvent>().Count(static e => e.Name == WorldEvents.LunaHandover && e.Npc == NpcService.GuideAgent));
        Assert.Equal(0, session.Simulation.Inventory.Count(ItemId.Wood));
        Assert.Equal(0, session.Simulation.Inventory.Count(ItemId.Berry));
    }

    [Fact]
    public void TheFirstPickupsShowTheWordCardsOnceEach()
    {
        var (session, cards, _) = PlayCamp();

        // madera (the first trunk), fruta (the first berry); no card for the second or later pickups.
        Assert.Equal(new[] { "madera", "fruta" }, cards.Select(static c => c.Lemma).ToArray());
        Assert.Equal(new[] { "la madera", "la fruta" }, cards.Select(static c => c.Phrase).ToArray());
        Assert.Empty(session.TakeWordCards());
    }

    [Fact]
    public void ACardCountsAsHeardAndReadNeverAsAUse()
    {
        var (session, _, _) = PlayCamp();

        foreach (var lemma in new[] { "madera", "fruta" })
        {
            var record = session.Words.RecordOf(lemma);
            Assert.True(record.Heard >= 1, lemma);
            Assert.True(record.Read >= 1, lemma);
            Assert.Equal(0, record.Spoken);
            Assert.Equal(0, record.CreditUnits);
        }
    }

    [Fact]
    public void TheSameRunGivesTheSameState()
    {
        var (_, _, first) = PlayCamp();
        var (_, _, second) = PlayCamp();

        Assert.Equal(first, second);
    }

    // The nearest block of a kind (by the body's distance) that has a standing cell within reach, and that cell.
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

    internal static BlockPos? FindTrunk(VoxelGrid grid, BlockPos from, out BlockPos? stand) => FindNearest(grid, BlockId.Trunk, from, out stand);

    internal static BlockPos? FindBerryBush(VoxelGrid grid, BlockPos from, out BlockPos? stand) => FindNearest(grid, BlockId.BerryBush, from, out stand);

    // A feet cell next to the target block (on its own level or the one below), from which the block is in reach.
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

    internal static double Distance(BlockPos a, BlockPos b)
    {
        var dx = a.X - b.X;
        var dy = a.Y - b.Y;
        var dz = a.Z - b.Z;
        return Math.Sqrt((dx * dx) + (dy * dy) + (dz * dz));
    }
}
