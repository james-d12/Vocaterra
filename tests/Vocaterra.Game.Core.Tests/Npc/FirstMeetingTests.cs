using Vocaterra.Game.Core.Event;
using Vocaterra.Game.Core.Language.Words;
using Vocaterra.Game.Core.Save;
using Vocaterra.Game.Core.Session;
using Vocaterra.Game.Core.Tests.TestSupport;

namespace Vocaterra.Game.Core.Tests.Npc;

/// <summary>
/// The first-meeting event (Z06c): the first talk with an NPC the player has not met raises <c>&lt;npc&gt;.meet</c>, once an NPC and never again (the met NPCs are saved);
/// an agent with no transition on it opens as before. Rosa is the one agent that takes it: she asks the name on day 1 and goes on to her room offer.
/// </summary>
public sealed class FirstMeetingTests
{
    private const string Meet = "innkeeper.meet";
    private const string Offer = "innkeeper.offer";

    private static VoxelSession AtRosa()
    {
        var session = TestGame.NewSession();
        Stage.TeleportToNpc(session, "innkeeper");
        return session;
    }

    private static int Granted(VoxelSession session) => session.Events.OfType<WorldEvent>().Count(static e => e.Name == WorldEvents.LodgingGranted);

    [Theory]
    [InlineData("Me llamo Siobhán.")]
    [InlineData("Hola, me llamo Siobhán.")]
    [InlineData("Soy Siobhán.")]
    [InlineData("me llamo")]
    public void Given_RosaAsksTheName_When_ThePlayerGivesAnyName_Then_ShePleasedToMeetsThemAndOffersTheRoom(string line)
    {
        var session = AtRosa();
        var opening = session.OpenTalk("innkeeper");
        Assert.Equal(["¡Hola! Soy Rosa. ¿Cómo te llamas?"], opening.Lines);
        Assert.Equal(Meet, opening.Prompt);

        var turn = session.Say(line);

        Assert.True(turn.Communicated);
        Assert.Equal("idle", turn.AgentState);
        Assert.Equal(["¡Mucho gusto! ¿Quieres una habitación?"], turn.Replies);
        Assert.Equal(Offer, session.Conversation.PromptOf("innkeeper"));
        Assert.False(session.LodgingGiven);
    }

    [Theory]
    [InlineData("zzz qqq")]
    [InlineData("no sé")]
    [InlineData("azul")]
    public void Given_RosaAsksTheName_When_ThePlayerMissesOrSaysNoSe_Then_ShePassesOnToTheOfferAndNeverBlocksTheRoom(string line)
    {
        var session = AtRosa();
        _ = session.OpenTalk("innkeeper");

        var turn = session.Say(line);

        Assert.Equal("idle", turn.AgentState);
        Assert.Equal(["Bien. ¿Quieres una habitación?"], turn.Replies);
        Assert.Equal(Offer, session.Conversation.PromptOf("innkeeper"));
        Assert.False(session.LodgingGiven);

        _ = session.Say("sí, por favor");
        Assert.True(session.LodgingGiven);
        Assert.Equal(1, Granted(session));
    }

    [Fact]
    public void Given_RosaAsksTheName_When_ThePlayerAsksForTheRoomAtOnce_Then_TheRoomIsGivenWithoutTheName()
    {
        var session = AtRosa();
        _ = session.OpenTalk("innkeeper");

        var turn = session.Say("Quiero una habitación, por favor.");

        Assert.Equal("given", turn.AgentState);
        Assert.Contains("innkeeper.room", turn.HostEvents);
        Assert.True(session.LodgingGiven);
    }

    [Fact]
    public void Given_RosaAsksTheName_When_ThePlayerAsksForHelpOrGreets_Then_SheStaysOnTheQuestion()
    {
        var session = AtRosa();
        _ = session.OpenTalk("innkeeper");

        var help = session.Say("ayuda");
        var hello = session.Say("hola");

        Assert.Equal("meeting", help.AgentState);
        Assert.Equal(["Yo me llamo Rosa. ¿Y tú?"], help.Replies);
        Assert.Equal("meeting", hello.AgentState);
        Assert.Equal(Meet, session.Conversation.PromptOf("innkeeper"));
    }

    [Fact]
    public void Given_TheNameAnswered_When_ThePlayerComesBack_Then_RosaOpensOnTheOfferAsBefore()
    {
        var session = AtRosa();
        _ = session.OpenTalk("innkeeper");
        _ = session.Say("me llamo Siobhán");
        session.EndTalk();

        var again = session.OpenTalk("innkeeper");

        Assert.False(again.HostTurn);
        Assert.Equal(["¿Quieres una habitación?"], again.Lines);
        Assert.Equal(Offer, again.Prompt);
    }

    [Fact]
    public void Given_TheFirstTalkOpened_When_TheGameIsSavedAndLoaded_Then_TheNpcCountsAsMetAndMeetIsNotRaisedAgain()
    {
        var session = AtRosa();
        _ = session.OpenTalk("innkeeper");
        _ = session.Say("me llamo Siobhán");
        session.EndTalk();
        Assert.True(session.HasMet("innkeeper"));

        var loaded = SaveGame.Load(SaveGame.Save(session), TestGame.Data, TestGame.Route, credit: CreditRules.FullTyped, bumpSession: false);
        var opening = loaded.OpenTalk("innkeeper");

        Assert.Contains("innkeeper", loaded.MetNpcs);
        Assert.False(opening.HostTurn);
        Assert.Equal(["¿Quieres una habitación?"], opening.Lines);
    }

    [Theory]
    [InlineData("smith")]
    [InlineData("farmer")]
    [InlineData("mayor")]
    [InlineData("fisher")]
    public void Given_AnNpcWithNoMeetTransition_When_TheFirstTalkOpens_Then_ItOpensExactlyAsTheSecondDoes(string npc)
    {
        var session = TestGame.NewSession();
        Stage.TeleportToNpc(session, npc);
        Assert.False(session.HasMet(npc));

        var first = session.OpenTalk(npc);
        session.EndTalk();
        var second = session.OpenTalk(npc);

        Assert.True(session.HasMet(npc));
        Assert.Equal(first.Lines, second.Lines);
        Assert.Equal(first.Prompt, second.Prompt);
        Assert.Equal(first.HostTurn, second.HostTurn);
    }

    [Fact]
    public void Given_TheShippedBundle_When_ItIsRead_Then_OnlyRosasAgentTakesTheMeetEvent()
    {
        var takers = TestGame.Data.Bundle.Agents
            .Where(static pair => pair.Value.Definition.States.Any(static state => state.Transitions.Any(static t => t.OnHostEvent is { } e && e.EndsWith(".meet", StringComparison.Ordinal))))
            .Select(static pair => pair.Key)
            .ToList();

        Assert.Equal(["innkeeper"], takers);
    }
}
