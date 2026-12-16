using Vocaterra.Game.Core.Language.Phrases;
using Vocaterra.Game.Core.Language.Words;
using Vocaterra.Game.Core.Session;
using Vocaterra.Game.Core.Tests.TestSupport;

namespace Vocaterra.Game.Core.Tests.Language.Phrases;

/// <summary>
/// Review scheduling (X06 / ON02): <see cref="ReviewDeck.Select"/> orders due phrases by overdue time, "no sé" count and sheet order,
/// while ON02 removes the separate warm-up offer at Luna and the trip triggered by "Review now" in favour of direct journal practice.
/// </summary>
public sealed class ReviewDeckTests
{
    private static VoxelSession DueInSessionTwo()
    {
        var session = TestGame.NewSession();
        session.Deck.Enabled = true;
        Stage.TeleportToNpc(session, "shopkeeper");
        _ = session.OpenTalk("shopkeeper");
        _ = session.Say("quiero agua, por favor");
        session.EndTalk();
        Stage.TeleportToNpc(session, "mayor");
        _ = session.OpenTalk("mayor");
        _ = session.Say("¿dónde está el río?");
        session.EndTalk();
        session.Day = 2;
        session.Sitting = 2;
        Stage.TeleportToNpc(session, "guide");
        return session;
    }

    [Fact]
    public void TheMostOverdueComesFirstThenTheMostNoSeThenTheSheetsOrderAndAtMostFour()
    {
        var progress = new PhraseProgress(TestGame.Data.Phrases, 2, TestGame.Data.Npcs.ScaffoldPhrases);
        PhraseRecord Credited(string id, long at, int dontKnow = 0) =>
            new(id, SupportLevel.CardAndAudio, Supported: 6, DontKnow: dontKnow, CreditedUses: 1, LastCreditedAt: at, LastCreditedSession: 1);
        progress.Restore(
        [
            Credited("pedir-agua", 1000),
            Credited("si-por-favor", 1000, dontKnow: 2),
            Credited("no-gracias", 500),
            Credited("donde-esta-el-rio", 1000),
        ]);

        var items = ReviewDeck.Select(progress, 5000, CreditRules.Default, static _ => true);

        Assert.Equal(["no-gracias", "si-por-favor", "pedir-agua", "donde-esta-el-rio"], items);
        Assert.Equal(["pedir-agua", "no-gracias"], ReviewDeck.Select(progress, 5000, CreditRules.Default, static _ => true, max: 2, first: "pedir-agua"));
        Assert.DoesNotContain("si-por-favor", ReviewDeck.Select(progress, 5000, CreditRules.Default, static id => id != "si-por-favor"));
    }

    [Fact]
    public void NothingNotYetCreditedIsEverAsked()
    {
        var session = TestGame.NewSession();

        Assert.Equal(0, session.Deck.Ready);
        Assert.False(session.Deck.Request());
        Assert.Equal(DeckStatus.Idle, session.Deck.Status);
    }

    [Fact]
    public void SeparateWarmupAtLunaAndReviewNowTripAreRemovedInOn02()
    {
        var session = DueInSessionTwo();

        Assert.True(session.Deck.Ready >= 2);
        Assert.False(session.Deck.Request("pedir-agua"));
        Assert.Null(session.Deck.PendingHud);

        _ = session.OpenTalk("guide");

        Assert.Equal(DeckStatus.Idle, session.Deck.Status);
        Assert.Null(session.Deck.OfferFor("guide"));
        Assert.Null(session.Deck.ViewFor("guide"));
    }
}
