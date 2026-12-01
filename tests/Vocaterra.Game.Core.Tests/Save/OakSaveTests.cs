using Vocaterra.Game.Core.Event;
using Vocaterra.Game.Core.Items;
using Vocaterra.Game.Core.Language.Words;
using Vocaterra.Game.Core.Save;
using Vocaterra.Game.Core.Session;
using Vocaterra.Game.Core.Simulation;
using Vocaterra.Game.Core.Tests.Land;
using Vocaterra.Game.Core.Tests.TestSupport;
using Vocaterra.Game.Core.Voxel;
using Vocaterra.Game.Core.World;

namespace Vocaterra.Game.Core.Tests.Save;

/// <summary>A built house of oak pieces survives a save and a load, and a save made from another bundle applies it by position with its states (K06).</summary>
public sealed class OakSaveTests
{
    private const string OtherBundle = "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef";

    private static readonly ItemId[] Items = [ItemId.Wood, (ItemId)124, (ItemId)125, (ItemId)126, (ItemId)127, (ItemId)128, (ItemId)129];

    private static Scene Pristine(ulong seed = TestGame.Seed) => TestGame.Route(seed);

    // A row of the seven pieces in the north meadow, each faced a different way, and a double slab; returns the cells and what stands in them.
    private static (VoxelSession Session, List<(BlockPos Cell, BlockId Block, byte State)> Built) BuildHouse()
    {
        var session = TestGame.NewSession(LandTestScene.Seed);
        foreach (var item in Items)
        {
            _ = session.Simulation.GrantItems(item, 4);
        }

        var (x, z) = LandTestScene.NorthPlot;
        _ = LandTestScene.StandBeside(session, x + 5, z + 5);
        var built = new List<(BlockPos, BlockId, byte)>();
        var yaws = new[] { 0, 1024, 2048, 3072, 512, 1700, 2600 };
        var cells = Enumerable.Range(0, Items.Length).Select(i => LandTestScene.AboveGround(session, x + 3 + i, z + 5)).ToArray(); // before anything stands: a placed block raises its column's ground
        for (var i = 0; i < Items.Length; i++)
        {
            var cell = cells[i];
            session.Step([VoxelCommand.Look(yaws[i], 0), VoxelCommand.Place(Items[i], cell.X, cell.Y, cell.Z)]);
        }

        var slab = cells[2];
        session.Step([VoxelCommand.Place(Items[2], slab.X, slab.Y, slab.Z)]); // a second slab into the first: a double slab
        var grid = session.Scene.Grid;
        for (var i = 0; i < Items.Length; i++)
        {
            var cell = cells[i];
            built.Add((cell, grid.GetBlock(cell.X, cell.Y, cell.Z), grid.GetState(cell.X, cell.Y, cell.Z)));
            if (grid.GetBlock(cell.X, cell.Y, cell.Z) == BlockId.OakDoor)
            {
                var up = cell with { Y = cell.Y + 1 };
                built.Add((up, grid.GetBlock(up.X, up.Y, up.Z), grid.GetState(up.X, up.Y, up.Z)));
            }
        }

        return (session, built);
    }

    [Fact]
    public void Given_ABuiltHouse_When_TheGameIsSavedAndLoaded_Then_EveryBlockAndStateIsBack()
    {
        var (session, built) = BuildHouse();
        Assert.True(built[2].Block == BlockId.OakSlab, string.Join(" ", built.Select(static b => $"{b.Cell}:{b.Block}:{b.State}")));
        Assert.Equal(BlockState.Slab.Pack(SlabKind.Double), built[2].State);
        Assert.Contains(built, static b => b.Block == BlockId.OakDoor && BlockState.Door.Upper(b.State));
        Assert.All(built, static b => Assert.True(b.Block != BlockId.Air && BlockState.IsValid(b.Block, b.State)));

        var loaded = SaveGame.Load(SaveGame.Save(session), TestGame.Data, Pristine, credit: CreditRules.FullTyped, bumpSession: false);

        foreach (var (cell, block, state) in built)
        {
            Assert.Equal((block, state), (loaded.Scene.Grid.GetBlock(cell.X, cell.Y, cell.Z), loaded.Scene.Grid.GetState(cell.X, cell.Y, cell.Z)));
        }

        Assert.Equal(session.Scene.Grid.ComputeDigestHex(), loaded.Scene.Grid.ComputeDigestHex());
    }

    [Fact]
    public void Given_AnOpenDoorGateAndTrapdoor_When_TheGameIsSavedAndLoaded_Then_TheirOpenBitsAreBack()
    {
        var (session, built) = BuildHouse();
        var openers = built.Where(static b => b.Block is BlockId.OakDoor or BlockId.OakFenceGate or BlockId.OakTrapdoor && !(b.Block == BlockId.OakDoor && BlockState.Door.Upper(b.State))).ToList();
        Assert.Equal(3, openers.Count);
        foreach (var (cell, _, _) in openers)
        {
            session.Step([VoxelCommand.Toggle(cell.X, cell.Y, cell.Z)]);
            Assert.Contains(session.Simulation.Events, static e => e.Kind == SimulationEventKind.PieceToggled);
        }

        var opened = built.Select(b => (b.Cell, session.Scene.Grid.GetBlock(b.Cell.X, b.Cell.Y, b.Cell.Z), session.Scene.Grid.GetState(b.Cell.X, b.Cell.Y, b.Cell.Z))).ToList();
        Assert.Contains(opened, static o => o.Item2 == BlockId.OakDoor && BlockState.Door.Open(o.Item3));
        Assert.Contains(opened, static o => o.Item2 == BlockId.OakFenceGate && BlockState.Gate.Open(o.Item3));
        Assert.Contains(opened, static o => o.Item2 == BlockId.OakTrapdoor && BlockState.Trapdoor.Open(o.Item3));

        var loaded = SaveGame.Load(SaveGame.Save(session), TestGame.Data, Pristine, credit: CreditRules.FullTyped, bumpSession: false);

        foreach (var (cell, block, state) in opened)
        {
            Assert.Equal((block, state), (loaded.Scene.Grid.GetBlock(cell.X, cell.Y, cell.Z), loaded.Scene.Grid.GetState(cell.X, cell.Y, cell.Z)));
        }
    }

    [Fact]
    public void Given_ABuiltHouseInASaveOfAnotherBundle_When_ItIsMigrated_Then_TheOakPiecesComeBackWithTheirStates()
    {
        var (session, built) = BuildHouse();
        var document = SaveGame.Capture(session) with { BundleHash = OtherBundle };

        var loaded = SaveGame.Load(SaveGame.Serialize(document), TestGame.Data, Pristine, credit: CreditRules.FullTyped, bumpSession: false, migrate: true);

        foreach (var (cell, block, state) in built)
        {
            Assert.Equal((block, state), (loaded.Scene.Grid.GetBlock(cell.X, cell.Y, cell.Z), loaded.Scene.Grid.GetState(cell.X, cell.Y, cell.Z)));
        }

        Assert.Empty(loaded.Migration!.Find(SaveMigration.WorldArea)!.Dropped);
    }
}
