using Vocaterra.Game.Core.Language.Words;
using Vocaterra.Game.Core.Save;
using Vocaterra.Game.Core.Session;
using Vocaterra.Game.Core.Tests.TestSupport;
using Vocaterra.Game.Core.World;
using Vocaterra.Game.Core.Worlds;

namespace Vocaterra.Game.Core.Tests.Save;

/// <summary>The player's name in the save (Z02, version 13): written by Capture, restored with the world so <c>{player}</c> is the same name, and a save without a valid one, or of version 12, is refused.</summary>
public sealed class PlayerNameSaveTests
{
    private static Scene Pristine(ulong seed = TestGame.Seed) => TestGame.Route(seed);

    private static VoxelSession SessionFor(string player) =>
        new(TestGame.Data.ForPlayer(player), TestGame.Seed, GuideSession.DefaultStartedAt, Pristine(), CreditRules.FullTyped, TestGame.NoLessons);

    [Fact]
    public void TheSaveVersionIsThirteenAndTheOldestReadableToo()
    {
        Assert.Equal(13, SaveGame.CurrentVersion);
        Assert.Equal(13, SaveGame.OldestReadableVersion);
    }

    [Fact]
    public void ASessionKeepsTheNameItsDataWasMadeFor()
    {
        Assert.Equal(PlayerNames.Default, TestGame.NewSession().PlayerName);
        Assert.Equal("Siobhán", SessionFor("Siobhán").PlayerName);
    }

    [Fact]
    public void TheNameRoundTripsThroughTheSaveAndTheLoadedWorldHasIt()
    {
        var text = SaveGame.Save(SessionFor("Siobhán O'Brien"));

        var document = SaveGame.Parse(text);
        var loaded = SaveGame.Load(text, TestGame.Data, Pristine, credit: CreditRules.FullTyped);

        Assert.Equal(13, document.Version);
        Assert.Equal("Siobhán O'Brien", document.PlayerName);
        Assert.Contains("\"playerName\":\"Siobhán O'Brien\"", text, StringComparison.Ordinal);
        Assert.Equal("Siobhán O'Brien", loaded.PlayerName);
        Assert.Equal("Siobhán O'Brien", loaded.Data.Locale.Player); // {player} in the loaded world's text is the saved name
    }

    [Fact]
    public void ASaveSavedAgainAfterALoadHoldsTheSameName()
    {
        var first = SaveGame.Save(SessionFor("Ana"));

        var again = SaveGame.Save(SaveGame.Load(first, TestGame.Data, Pristine, credit: CreditRules.FullTyped));

        Assert.Equal("Ana", SaveGame.Parse(again).PlayerName);
    }

    [Fact]
    public void ASaveOfVersionTwelveIsRefusedLikeAnyOlderOne()
    {
        var document = SaveGame.Parse(SaveGame.Save(SessionFor("Ana")));

        var ex = Assert.Throws<SaveException>(() => SaveGame.Parse(SaveGame.Serialize(document with { Version = 12 })));

        Assert.Contains("format version 12", ex.Message, StringComparison.Ordinal);
        Assert.Contains("the oldest this game loads is 13", ex.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("")]
    [InlineData("R2D2")]
    [InlineData("Abcdefghijklmnopqrstu")]
    public void ASaveWithoutAValidPlayerNameIsRefused(string name)
    {
        var document = SaveGame.Parse(SaveGame.Save(SessionFor("Ana")));

        var ex = Assert.Throws<SaveException>(() => SaveGame.Parse(SaveGame.Serialize(document with { PlayerName = name })));

        Assert.Contains("player name", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void TheFixtureIsAVersionThirteenSaveThatLoadsWithItsName()
    {
        var document = SaveGame.Parse(SaveFixture.Read("save-v13.json"));

        Assert.Equal(13, document.Version);
        Assert.Equal("Sam", document.PlayerName);
    }
}
