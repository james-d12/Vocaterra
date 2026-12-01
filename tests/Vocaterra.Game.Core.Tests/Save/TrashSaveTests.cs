using Vocaterra.Game.Core.Items;
using Vocaterra.Game.Core.Language.Words;
using Vocaterra.Game.Core.Save;
using Vocaterra.Game.Core.Tests.TestSupport;
using Vocaterra.Game.Core.World;

namespace Vocaterra.Game.Core.Tests.Save;

/// <summary>
/// A save taken with an item in the trash loads (the owner, 2026-12-01: a book left in the trash made a world refuse to load with "does not match the save's digest"). The trash is not saved (I02),
/// so the save's digest leaves it out, while the run's digest still covers it.
/// </summary>
public sealed class TrashSaveTests
{
    private static Scene Pristine(ulong seed = TestGame.Seed) => TestGame.Route(seed);

    [Fact]
    public void Given_AnItemInTheTrash_When_TheGameIsSavedAndLoaded_Then_ItLoadsWithTheTrashEmptyAndTheSameSaveDigest()
    {
        var session = TestGame.NewSession();
        var before = session.Simulation.ComputeSaveDigest();
        session.Simulation.Trash.Put(0, new ItemStack(ItemId.Wood, 1));

        Assert.NotEqual(session.Simulation.ComputeStateDigest(), before); // the run's digest covers the trash
        Assert.Equal(before, session.Simulation.ComputeSaveDigest()); // the save's does not
        var text = SaveGame.Save(session);
        var loaded = SaveGame.Load(text, TestGame.Data, Pristine, credit: CreditRules.FullTyped, bumpSession: false);

        Assert.True(loaded.Simulation.Trash.Stack.IsEmpty);
        Assert.Equal(SaveGame.Parse(text).StateDigest, loaded.Simulation.ComputeSaveDigest());
    }

    [Fact]
    public void Given_AnItemInTheTrash_When_ThePlayerSleeps_Then_TheNightsSaveIsTakenAsTheSessionsOwn()
    {
        var session = TestGame.NewSession();
        session.Simulation.Trash.Put(0, new ItemStack(ItemId.Wood, 1));

        SaveGame.Sleep(session, SaveGame.Capture(session)); // threw "not this session's own" while the save's digest covered the trash
    }
}
