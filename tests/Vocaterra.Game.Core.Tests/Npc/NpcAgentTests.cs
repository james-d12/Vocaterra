using Vocaterra.Game.Core.Language.Speech;
using Vocaterra.Game.Core.Session;
using Vocaterra.Game.Core.Tests.TestSupport;
using Vocaterra.Nlp.Asr;
using Vocaterra.Nlp.Core.Determinism;
using Vocaterra.Nlp.Core.Prompts;
using Vocaterra.Nlp.Core.Stages;
using Vocaterra.Nlp.Decision.ConversationAgents;
using Vocaterra.Nlp.Decision.Feedback;
using Vocaterra.Nlp.Decision.Learning;
using Vocaterra.Nlp.Language.Embeddings;
using Vocaterra.Nlp.Pipeline;
using Vocaterra.Nlp.Response.Speech;

namespace Vocaterra.Game.Core.Tests.Npc;

/// <summary>
/// The prototype's NPCs in <c>content/game-v1</c> (S5): the shopkeeper at the stall, the mayor, the guide's transfer offer, and their
/// prompts. Each exchange runs through the core, with a host turn (<c>Advance</c>) where the agent opens the conversation.
/// </summary>
public sealed class NpcAgentTests
{
    private static readonly StoredTimestamp Start = new(GuideSession.DefaultStartedAt);

    [Fact]
    public void TheBundleHoldsTheAgentsOfTheVillageAndTheirPrompts()
    {
        // village-plan V10 added the fisher, his prompt (fisher.open) and El pueblo's (fisher.lesson_far to fisher.lesson_went_there, and the mayor's mayor.lesson_sign); V11 the baker, her
        // prompt (baker.open) and Números y pan's (numeros-y-pan.wood_plan, numeros-y-pan.coins, baker.lesson_bought); V12 the smith and the farmer, their prompts (smith.open, farmer.open)
        // and Gente del pueblo's (the mayor's gente-del-pueblo.who, mayor.lesson_will_make, mayor.lesson_works and mayor.lesson_made, and the smith's smith.lesson_lives); V13 ¿Cómo es?'s (the farmer's
        // como-es.apple, farmer.lesson_like_bread, farmer.lesson_like_apples, como-es.water_plan, farmer.lesson_water_went and farmer.lesson_liked, and the shopkeeper's shopkeeper.lesson_big); V17 Mañana en el
        // pueblo's (the baker's manana-en-el-pueblo.will_buy, the smith's manana-en-el-pueblo.will_fetch and manana-en-el-pueblo.will_go, the fisher's manana-en-el-pueblo.luz_will and, since Z13, manana-en-el-pueblo.will_bake); V15 El mercado's (the baker's el-mercado.loaves and el-mercado.sell, the farmer's el-mercado.dear, el-mercado.cheaper and
        // el-mercado.will_sell, the shopkeeper's el-mercado.market); Y06 the innkeeper (innkeeper.offer, innkeeper.given; Z06c innkeeper.meet); Y11 the mayor's two (mayor.stake, mayor.sell); issue #54 the four order offers (baker.order_offer, farmer.order_offer, fisher.order_offer, smith.order_offer).
        Assert.Equal(["baker", "farmer", "fisher", "guide", "innkeeper", "mayor", "shopkeeper", "smith"], TestGame.Bundle.Agents.Keys.Order(StringComparer.Ordinal));
        Assert.Equal(
            ["ayer-en-el-pueblo.domingo_bought", "ayer-en-el-pueblo.luz_bought", "ayer-en-el-pueblo.luz_made", "ayer-en-el-pueblo.mar_fished", "ayer-en-el-pueblo.mar_went", "ayer-en-el-pueblo.must_go", "ayer-en-el-pueblo.they_ate", "ayer-en-el-pueblo.we_went", "ayer.ayer_ate", "ayer.ayer_bought", "ayer.ayer_day", "ayer.ayer_more", "ayer.ayer_went", "ayer.ayer_why", "baker.lesson_bought", "baker.offer", "baker.open", "baker.order_offer", "baker.proc", "baker.receive", "como-es.apple", "como-es.apple_want", "como-es.like", "como-es.like_much", "como-es.water_plan", "diary.ate_today", "diary.ate_yesterday", "diary.drank_today", "diary.drank_yesterday", "diary.how", "diary.made_today", "diary.made_yesterday", "diary.plan", "diary.planted_today", "diary.planted_yesterday", "diary.talked_today", "diary.talked_yesterday", "diary.weather", "el-mercado.dear", "el-mercado.loaves", "el-mercado.sell", "el-pueblo.going", "el-pueblo.place", "el-pueblo.plan_there", "en-la-panaderia.bake_plan", "en-la-panaderia.made_bread", "en-la-tienda.price", "en-la-tienda.usted", "farmer.lesson_like_apples", "farmer.lesson_like_bread", "farmer.lesson_liked", "farmer.lesson_water_went", "farmer.open", "farmer.order_offer", "farmer.receive", "first-class.name_it", "first-class.offer", "first-class.want", "first-class.what", "first-class.yesno", "first-words.bye", "first-words.hello", "first-words.my_name", "first-words.unstuck", "first-words.wellbeing", "fisher.lesson_far", "fisher.lesson_hay", "fisher.lesson_went_there", "fisher.open", "fisher.order_offer", "fisher.receive", "gente-del-pueblo.she", "gente-del-pueblo.who", "guide.lesson_name", "guide.lesson_task", "guide.offer", "guide.open", "guide.review", "innkeeper.given", "innkeeper.meet", "innkeeper.offer", "manana-en-el-pueblo.luz_will", "manana-en-el-pueblo.will_bake", "manana-en-el-pueblo.will_buy", "manana-en-el-pueblo.will_fetch", "manana-en-el-pueblo.will_go", "mayor.lesson_made", "mayor.lesson_sign", "mayor.lesson_we", "mayor.lesson_will_make", "mayor.lesson_works", "mayor.open", "mayor.sell", "mayor.stake", "numeros-y-pan.coins", "numeros-y-pan.wood_plan", "personas.hay_pan", "personas.must_buy", "personas.we_have", "shopkeeper.lesson_big", "shopkeeper.lesson_bottle", "shopkeeper.lesson_ustedes", "shopkeeper.need", "shopkeeper.offer", "smith.lesson_lives", "smith.open", "smith.order_offer", "smith.receive", "tengo-y-necesito.have", "tengo-y-necesito.need", "tengo-y-necesito.thanks"],
            TestGame.Bundle.Prompts.Keys.Order(StringComparer.Ordinal));
    }

    [Fact]
    public void ThePromptsHaveTheModesIntentsAndLinesOfThePhraseSheet()
    {
        var prompts = TestGame.Bundle.Prompts;

        AssertPrompt(prompts["shopkeeper.need"], RecognitionMode.Constrained, "shopkeeper", "¿Qué necesitas?", "request_item");
        AssertPrompt(prompts["shopkeeper.offer"], RecognitionMode.Constrained, "shopkeeper", "¿Quieres pan?", "confirm", "deny");
        AssertPrompt(prompts["mayor.open"], RecognitionMode.Open, "mayor", "Hola.", "ask_directions", "request_item", "greet", "thank", "farewell");
        AssertPrompt(prompts["guide.offer"], RecognitionMode.Constrained, "guide", "¿Quieres agua?", "confirm", "deny");
    }

    [Fact]
    public void HelpAndIDontKnowAreAllowedOnEveryPrompt()
    {
        foreach (var prompt in TestGame.Bundle.Prompts.Values)
        {
            Assert.Contains("ask_help", prompt.AllowedIntentIds);
            Assert.Contains("dont_know", prompt.AllowedIntentIds);
        }
    }

    [Fact]
    public void TheShopkeeperOpensWithAHostTurnThenGivesWaterOffersBreadAndGivesBread()
    {
        var pipeline = Pipeline();
        var context = Context("shopkeeper", "idle");

        var opening = pipeline.Advance("shopkeeper.ask", context);
        Assert.NotNull(opening);
        Assert.Equal(["¿Qué necesitas?"], opening.Response.Lines.Select(static l => l.Text));
        Assert.Equal("asking", opening.Agent.Next.StateId);
        context = context.Next(opening, Start);

        var asked = Say("quiero agua, por favor", "shopkeeper.need", ref context);
        Assert.Equal("request_item", asked.Verdict.Intent.Value);
        Assert.Equal("offering", context.AgentState.StateId);
        Assert.Equal(["stall.give_water"], HostEvents(asked));
        Assert.Equal("¿Quieres pan?", asked.Response.Lines[^1].Text);

        var accepted = Say("sí, por favor", "shopkeeper.offer", ref context);
        Assert.Equal("confirm", accepted.Verdict.Intent.Value);
        Assert.Equal("done", context.AgentState.StateId);
        Assert.Equal(["stall.give_bread"], HostEvents(accepted));
    }

    [Fact]
    public void ThePlayerCanDeclineTheBreadAndNothingIsGiven()
    {
        var pipeline = Pipeline();
        var context = Context("shopkeeper", "offering");

        var declined = Say("no, gracias", "shopkeeper.offer", ref context);

        Assert.Equal("deny", declined.Verdict.Intent.Value);
        Assert.Equal("done", context.AgentState.StateId);
        Assert.Empty(HostEvents(declined));
    }

    [Theory]
    [InlineData("ayuda", "asking", "Puedes decir: «Quiero agua, por favor».")]
    [InlineData("no sé", "asking", "Puedes decir: «Quiero agua, por favor».")]
    public void HelpAtTheStallModelsTheAnswerAndKeepsTheState(string line, string state, string model)
    {
        var pipeline = Pipeline();
        var context = Context("shopkeeper", state);

        var result = Say(line, "shopkeeper.need", ref context);

        Assert.True(result.Verdict.Communicated);
        Assert.Equal(state, context.AgentState.StateId);
        Assert.Equal(model, result.Response.Lines[^1].Text);
        Assert.Empty(HostEvents(result));
    }

    [Fact]
    public void ALineTheMayorDoesNotUnderstandKeepsTheStateAndOffersHelp()
    {
        var context = Context("mayor", "idle");

        var result = Say("está el río", "mayor.open", ref context);

        Assert.False(result.Verdict.Communicated);
        Assert.Equal("idle", context.AgentState.StateId);
        // CL09: the draw is seeded by the agent's id, which the rename made "mayor" (it was "villager"), so the mayor's first draw is the pool's other variant.
        Assert.Equal("not_understood.2", result.Response.Lines[0].LineId);
        Assert.Equal("Perdón, ¿qué dices?", result.Response.Lines[0].Text);
        // The core plans the not-communicated feedback (SlowRepeat) only when the verdict has an expected form; "está el río" has none, so no
        // feedback line is said and in particular no hint.
        Assert.DoesNotContain(result.Response.Lines, static l => l.LineId.StartsWith("feedback.hint", StringComparison.Ordinal));
    }

    [Fact]
    public void TheMayorGreetsFirstPointsAtTheRiverAndGivesWhatIsAsked()
    {
        var pipeline = Pipeline();
        var context = Context("mayor", "idle");

        var hello = pipeline.Advance("mayor.greet", context);
        Assert.NotNull(hello);
        Assert.Equal(["Hola."], hello.Response.Lines.Select(static l => l.Text));
        context = context.Next(hello, Start);

        var asked = Say("¿dónde está el río?", "mayor.open", ref context);
        Assert.Equal("ask_directions", asked.Verdict.Intent.Value);
        Assert.Equal("pointing", context.AgentState.StateId);
        Assert.Equal(["mayor.point"], HostEvents(asked));
        Assert.Equal("place", Assert.Single(asked.Verdict.Slots.Keys));
        Assert.Equal("río", asked.Verdict.Slots["place"]);

        var bread = Say("quiero pan, por favor", "mayor.open", ref context);
        Assert.Equal("request_item", bread.Verdict.Intent.Value);
        Assert.Equal("pan", bread.Verdict.Slots["item"]);
        Assert.Equal(["mayor.give"], HostEvents(bread));

        var bye = Say("adiós", "mayor.open", ref context);
        Assert.Equal("idle", context.AgentState.StateId);
        Assert.Equal("farewell", bye.Verdict.Intent.Value);
    }

    [Fact]
    public void TheGuideOffersWaterWithAHostTurnAndAnswersYesAndNo()
    {
        var pipeline = Pipeline();
        var context = Context("guide", "talking");

        var offer = pipeline.Advance("guide.offer", context);
        Assert.NotNull(offer);
        Assert.Equal(["¿Quieres agua?"], offer.Response.Lines.Select(static l => l.Text));
        Assert.Equal("offering", offer.Agent.Next.StateId);

        var yesContext = context.Next(offer, Start);
        var yes = Say("sí, por favor", "guide.offer", ref yesContext);
        Assert.Equal("confirm", yes.Verdict.Intent.Value);
        Assert.Equal("talking", yesContext.AgentState.StateId);
        Assert.Equal(["guide.give_water"], HostEvents(yes));

        var noContext = context.Next(offer, Start);
        var no = Say("no, gracias", "guide.offer", ref noContext);
        Assert.Equal("deny", no.Verdict.Intent.Value);
        Assert.Equal("talking", noContext.AgentState.StateId);
        Assert.Empty(HostEvents(no));
    }

    [Fact]
    public void TheOfferIsAvailableFromEveryStateOfTheGuide()
    {
        var pipeline = Pipeline();
        foreach (var state in new[] { "idle", "talking", "pointing" })
        {
            var turn = pipeline.Advance("guide.offer", Context("guide", state));
            Assert.NotNull(turn);
            Assert.Equal("offering", turn.Agent.Next.StateId);
        }
    }

    [Fact]
    public void EveryNpcLineOfThePrototypeIsFreeOfSlotsSoItCanBePreRendered()
    {
        var bundle = TestGame.Bundle;
        foreach (var agentId in new[] { "shopkeeper", "mayor" })
        {
            foreach (var poolId in bundle.Agents[agentId].Definition.VariantPools!.Select(static p => p.Id).Where(pool => !bundle.Agents[agentId].Definition.States.SelectMany(static s => s.Transitions).Any(t => t.OnHostEvent is { } e && e.EndsWith(".weather", StringComparison.Ordinal) && t.Actions.Any(a => a.VariantPoolId == pool)))) // V29: the slot reply's template pool is recorded once per value
            {
                Assert.True(bundle.Dialogue.TryGetPool(poolId, out var pool), $"{agentId}: no pool {poolId}.");
                foreach (var variant in pool.Variants)
                {
                    Assert.DoesNotContain('{', variant.Text);
                }
            }
        }

        foreach (var poolId in new[] { "guide.offer", "guide.offer_yes", "guide.offer_no", "guide.offer_help" })
        {
            Assert.True(bundle.Dialogue.TryGetPool(poolId, out var pool));
            Assert.All(pool.Variants, static v => Assert.DoesNotContain('{', v.Text));
        }
    }

    [Fact]
    public void TheNotUnderstoodLineAsksForAnotherTryAndTheFeedbackIsTheHelpLineNotAHint()
    {
        // D-game-9 (S9): a turn the NPC did not understand gets the help line, never a hint ("Casi. Piensa otra vez."). The core picks the pool
        // of the policy's not-communicated type by the first error's tag, falling back to the kind's generic pool, so that type is SlowRepeat (no
        // rule produces it) and its generic pool holds the help lines only.
        var bundle = TestGame.Bundle;

        Assert.Equal("No te entendí. ¿Me lo dices otra vez?", bundle.Dialogue.Pools["not_understood"].Variants[0].Text);
        Assert.DoesNotContain("feedback.hint.not_communicated", bundle.Dialogue.Pools.Keys);
        Assert.All(bundle.Dialogue.Pools["feedback.slow_repeat"].Variants, static v => Assert.Contains("ayuda", v.Text, StringComparison.Ordinal));
        Assert.Equal(["Di «ayuda» y te ayudo.", "Si necesitas ayuda, di «ayuda»."], bundle.Dialogue.Pools["feedback.slow_repeat"].Variants.Select(static v => v.Text));
        Assert.Equal(FeedbackType.SlowRepeat, bundle.FeedbackPolicy.NotCommunicatedType);
        Assert.Equal(FeedbackType.Hint, bundle.FeedbackPolicy.Rules.Single(static r => r.TagPattern == "*" && r.MinRepeat == 2).Type);
    }

    [Fact]
    public void AGarbledLineTheShopkeeperDoesNotUnderstandGetsNoHintWhenItHasErrors()
    {
        // The S7 screenshot: a garbled spoken line at the stall answered "No te entendí..." and then "Casi. Piensa otra vez." Here every line that
        // is not communicated at the stall gets the not-understood line and the help line, whatever errors the analysis found in it.
        var lines = new[] { "yo quieres agua por favor", "quiero dos aguas", "agua agua agua", "el el el", "nada de nada", "xyz", "tienes pan" };
        var notCommunicated = 0;
        var withErrors = 0;
        foreach (var line in lines)
        {
            var context = Context("shopkeeper", "idle");
            var result = Say(line, "shopkeeper.need", ref context);
            if (result.Verdict.Communicated)
            {
                continue;
            }

            notCommunicated++;
            if (result.Verdict.Errors.Count > 0)
            {
                withErrors++;
            }

            var feedback = result.Response.Lines.Where(static l => l.LineId.StartsWith("feedback.", StringComparison.Ordinal)).ToList();
            Assert.All(feedback, static f => Assert.StartsWith("feedback.slow_repeat.", f.LineId, StringComparison.Ordinal));
            Assert.All(feedback, static f => Assert.Contains("ayuda", f.Text, StringComparison.Ordinal));
            Assert.DoesNotContain(result.Response.Lines, static l => l.Text.Contains("Casi", StringComparison.Ordinal) || l.Text.Contains("Piensa", StringComparison.Ordinal));
        }

        Assert.True(notCommunicated > 0, "no line was left uncommunicated");
        Assert.True(withErrors > 0, "no uncommunicated line carried an error, so the error path was not exercised");
    }

    [Fact]
    public void ARecastOfAQuestionKeepsItsWordsInQuotesAndShowsTheCorrectForm()
    {
        var context = Context("mayor", "idle");
        var gender = Say("dónde está la río", "mayor.open", ref context);
        Assert.Equal("Claro, «dónde está el río». Muy bien.", gender.Response.Lines.Single(static l => l.IsRecast).Text); // single advancing turn RNG stream draws variant 2 after Decide

        context = Context("mayor", "idle");
        var person = Say("yo quieres agua por favor", "mayor.open", ref context);
        var recast = person.Response.Lines.Single(static l => l.IsRecast).Text;
        Assert.Contains("quiero", recast, StringComparison.Ordinal);
        Assert.DoesNotContain("quieres", recast, StringComparison.Ordinal);
    }

    [Fact]
    public void TheConjugationRecastPoolShowsTheFirstPersonWhenTheVerbSlotsAreGiven()
    {
        var bundle = TestGame.Bundle;
        var slots = Vocaterra.Nlp.Core.Verdicts.SlotMap.From(new Dictionary<string, string> { ["verb"] = "querer", ["qty"] = "2", ["item"] = "agua" });
        var pool = bundle.Dialogue.Pools["feedback.recast.conj.person"];

        Assert.Equal("Sí: «Quiero dos aguas». ¡Muy bien!", bundle.TemplateEngine.Render(pool.Variants[0], slots));
        Assert.Equal("Mira, ¿quieres dos aguas? Se dice «quiero dos aguas».", bundle.TemplateEngine.Render(pool.Variants[1], slots));
    }

    private static void AssertPrompt(PromptSpec prompt, RecognitionMode mode, string agent, string text, params string[] intents)
    {
        Assert.Equal(mode, prompt.Mode);
        Assert.Equal(agent, prompt.AgentId);
        Assert.Equal(text, prompt.Text);
        foreach (var intent in intents)
        {
            Assert.Contains(intent, prompt.AllowedIntentIds);
        }
    }

    private static UtterancePipeline Pipeline()
    {
        var asr = new AsrResult("hola", [new AsrHypothesis("hola", 1.0)], [], 1.0, TypedUtteranceEvaluator.ScriptedModelHash, RecognitionMode.Open);
        return new UtterancePipeline(new PipelineServices(new ScriptedWordRecognizer(asr), null, new FakeEmbeddingModel(), new SilentSynthesizer(), TestGame.Bundle));
    }

    private static ConversationContext Context(string agentId, string state)
    {
        return ConversationContext.Create(TestGame.Seed, agentId, new AgentState(agentId, state, 0), Start, LearnerModel.New());
    }

    private static PipelineResult Say(string line, string promptId, ref ConversationContext context)
    {
        var result = new TypedUtteranceEvaluator(TestGame.Bundle).Evaluate(line, TestGame.Bundle.Prompts[promptId], context);
        context = context.Next(result, Start);
        return result;
    }

    private static string[] HostEvents(PipelineResult result)
    {
        return result.Decision.Agent!.Actions.Where(static a => a.HostEvent is not null).Select(static a => a.HostEvent!).ToArray();
    }
}
