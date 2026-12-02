using Vocaterra.Game.Core.Items;
using Vocaterra.Game.Core.Language.Lessons;
using Vocaterra.Game.Core.Language.Speech;
using Vocaterra.Game.Core.Session;
using Vocaterra.Game.Core.Tests.TestSupport;
using Vocaterra.Nlp.Core.Determinism;
using Vocaterra.Nlp.Decision.ConversationAgents;
using Vocaterra.Nlp.Decision.Learning;
using Vocaterra.Nlp.Pipeline;

namespace Vocaterra.Game.Core.Tests.Npc;

/// <summary>
/// Z07b (the owner, 2026-12-02): no NPC acts on a negated line as on a plain one. «No quiero pan», «no quiero comprar pan» and «no necesito pan» read
/// <c>request_item</c> (or <c>state_want</c>, <c>state_action</c>) with <c>negated</c> true (core M106); every state of every agent that answers one of those
/// intents answers the negated reading first, with the NPC's own refusal pool, and raises no host event (nothing is given, sold, bought or ordered).
/// </summary>
public sealed class NegatedReplyTests
{
    private static readonly string[] Intents = ["request_item", "state_want", "state_action", "state_have"];

    public static TheoryData<string> NegatedLines => ["no quiero pan", "no quiero comprar pan", "no necesito pan"];

    public static TheoryData<string> PlainLines => ["quiero pan, por favor", "necesito pan"];

    private static IEnumerable<(string Npc, string State, Vocaterra.Nlp.Core.Prompts.PromptSpec Prompt)> Points()
    {
        var bundle = TestGame.Bundle;
        foreach (var npc in TestGame.Data.Npcs.All)
        {
            var machine = bundle.Agents[npc.Id];
            var initial = machine.Definition.InitialState;
            foreach (var state in machine.Definition.States)
            {
                yield return (npc.Id, state.Id, bundle.Prompts[npc.PromptIn(state.Id, initial)!]);
            }
        }
    }

    private static (Vocaterra.Nlp.Core.Verdicts.Verdict Verdict, IReadOnlyList<AgentAction> Actions) Ask(string line, string npc, string state, Vocaterra.Nlp.Core.Prompts.PromptSpec prompt)
    {
        var context = ConversationContext.Create(TestGame.Seed, npc, new AgentState(npc, state, 0), new StoredTimestamp(GuideSession.DefaultStartedAt), LearnerModel.New());
        var result = new TypedUtteranceEvaluator(TestGame.Bundle).Evaluate(line, prompt, context);
        return (result.Verdict, result.Decision.Agent?.Actions ?? []);
    }

    [Fact]
    public void EveryAgentStateThatAnswersAWantAPlanOrAHaveHasANegatedTwinListedBeforeIt()
    {
        foreach (var npc in TestGame.Data.Npcs.Ids)
        {
            foreach (var state in TestGame.Bundle.Agents[npc].Definition.States)
            {
                foreach (var intent in Intents)
                {
                    var plain = state.Transitions.ToList().FindIndex(t => t.OnHostEvent is null && t.On.Intent == intent && t.On.Negated is null);
                    if (plain < 0)
                    {
                        continue;
                    }

                    var twin = state.Transitions.ToList().FindIndex(t => t.OnHostEvent is null && t.On.Intent == intent && t.On.Negated == true);
                    var reply = state.Transitions[plain].Actions[0].DialogueIntent;
                    var chat = reply.EndsWith("_offer", StringComparison.Ordinal) || reply.EndsWith("_deny", StringComparison.Ordinal);
                    Assert.True(chat || (twin >= 0 && twin < plain), $"The {npc}'s state '{state.Id}' answers '{intent}' ({reply}) with no negated twin before it.");
                }
            }
        }
    }

    [Theory]
    [MemberData(nameof(NegatedLines))]
    public void ANegatedLineRaisesNoHostEventAndGetsTheRefusalPoolAtEveryPointThatReadsItAsAWantAPlanOrAHave(string line)
    {
        var checkedPoints = 0;
        foreach (var (npc, state, prompt) in Points())
        {
            var (verdict, actions) = Ask(line, npc, state, prompt);
            var where = $"'{line}' to the {npc} in '{state}' at '{prompt.PromptId}'";
            var machineState = TestGame.Bundle.Agents[npc].Definition.States.Single(s => s.Id == state);
            if (verdict.Negated && Intents.Contains(verdict.Intent.Value, StringComparer.Ordinal)
                && machineState.Transitions.Any(t => t.OnHostEvent is null && t.On.Intent == verdict.Intent.Value && t.On.Negated == true))
            {
                checkedPoints++;
                Assert.DoesNotContain(actions, static a => a.HostEvent is not null);
                Assert.Equal((npc == "shopkeeper" ? "shop" : npc) + "_refuse", Assert.Single(actions).DialogueIntent);
                Assert.True(verdict.Communicated, where);
            }
        }

        Assert.True(checkedPoints >= 10, $"{line}: only {checkedPoints} points read it as a negated want, plan or have.");
    }

    [Theory]
    [MemberData(nameof(PlainLines))]
    public void APlainLineStillGetsItsPlainReplyAtEveryPointThatReadsItAsAWantAPlanOrAHave(string line)
    {
        var checkedPoints = 0;
        foreach (var (npc, state, prompt) in Points())
        {
            var (verdict, actions) = Ask(line, npc, state, prompt);
            if (verdict.Negated || !Intents.Contains(verdict.Intent.Value, StringComparer.Ordinal) || actions.Count == 0)
            {
                continue;
            }

            checkedPoints++;
            Assert.DoesNotContain(actions, static a => a.DialogueIntent.EndsWith("_refuse", StringComparison.Ordinal));
        }

        Assert.True(checkedPoints >= 10, $"{line}: only {checkedPoints} points read it as a plain want, plan or have.");
    }

    [Fact]
    public void TheBakerSellsBreadForQuieroPanAndHandsOverNoneForNoQuieroPan()
    {
        var plain = At("baker");
        _ = plain.Say("quiero pan");
        Assert.Equal(1, plain.Simulation.Inventory.Count(TestItems.Bread));

        foreach (var line in new[] { "no quiero pan", "no quiero comprar pan", "no necesito pan" })
        {
            var session = At("baker");

            var turn = session.Say(line);

            Assert.True(turn.Communicated, line);
            Assert.Empty(turn.HostEvents);
            Assert.Equal(0, session.Simulation.Inventory.Count(TestItems.Bread));
            Assert.Equal(20, session.Simulation.Inventory.Count(ItemId.Coin));
            Assert.Contains(turn.Replies[0], new[] { "Vale. Si quieres pan, aquí estoy.", "Bueno. ¿Qué necesitas?" });
        }
    }

    [Fact]
    public void TheStallAnswersNoGraciasAndNoWithADeclineAndNoQuieroPanWithTheRefusal()
    {
        foreach (var line in new[] { "no", "no, gracias" })
        {
            var session = At("shopkeeper");

            var turn = session.Say(line);

            Assert.Equal("deny", turn.Intent);
            Assert.Empty(turn.HostEvents);
            Assert.Contains(turn.Replies[0], new[] { "Está bien.", "Bueno." });
        }

        var refused = At("shopkeeper").Say("no quiero comprar pan");
        Assert.Equal(("request_item", true), (refused.Intent, refused.Negated));
        Assert.Empty(refused.HostEvents);
        Assert.Contains(refused.Replies[0], new[] { "Vale. Si quieres algo, aquí estoy.", "Bueno. ¿Qué necesitas?" });
    }

    private static VoxelSession At(string npc)
    {
        var data = TestGame.Data;
        var noLessons = LessonBook.Parse("{ \"schemaVersion\": 1, \"lessons\": [] }", data.Phrases, data.Speech, data.Bundle.Prompts, data.Locale, data.Npcs.Ids);
        var session = new VoxelSession(data, TestGame.Seed, GuideSession.DefaultStartedAt, TestGame.Route(), lessons: noLessons) { Day = 10 };
        _ = session.TakeOrders();
        Assert.Equal(0, session.Simulation.GrantItems(ItemId.Coin, 20));
        Stage.TeleportToNpc(session, npc);
        _ = session.OpenTalkForClass(npc);
        return session;
    }
}
