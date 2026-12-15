using Vocaterra.Nlp.Core.Determinism;
using Vocaterra.Nlp.Core.Prompts;
using Vocaterra.Nlp.Core.Stages;
using Vocaterra.Nlp.Core.Verdicts;
using Vocaterra.Nlp.Decision.ConversationAgents;
using Vocaterra.Nlp.Decision.Feedback;
using Vocaterra.Nlp.Decision.Scheduling;
using Vocaterra.Nlp.Language.Intent;
using Vocaterra.Nlp.Language.Matching;
using Vocaterra.Nlp.Language.Packs;
using Vocaterra.Nlp.Response.Templates;
using MatchType = Vocaterra.Nlp.Core.Stages.MatchType;

namespace Vocaterra.Nlp.Pipeline;

public sealed partial class UtterancePipeline
{
    private const string SilentIntent = "__silent__";
    private const string SilentLineId = "__silent__.1";
    private const string PronunciationTagPrefix = "pron.";

    /// <summary>Dialogue pool voiced when a prompt without an agent is answered acceptably (an answer-only prompt such as a quiz).</summary>
    public const string AnswerAcceptedPool = ReservedPools.AnswerAccepted;

    // Decision layer: agent step, learner update, FSRS rating and feedback plan. Pure; the only randomness is the seeded agent stream.
    private DecisionOutcome Decide(Verdict verdict, PromptSpec prompt, ConversationContext context, IReadOnlyDictionary<string, int> counts, SeededRng rng)
    {
        var content = _services.Content;
        AgentStepResult? step = null;
        if (content.Agents.TryGetValue(context.AgentId, out var machine))
        {
            step = machine.Step(context.AgentState, verdict, rng);
        }

        // One Update call: the pipeline's own intent skill and the host-named skills are merged there (distinct, ordinal), so each error family
        // and each skill is stepped once.
        var skills = new List<string>();
        if (!verdict.Intent.IsUnknown)
        {
            skills.Add($"intent.{verdict.Intent.Value}");
        }

        skills.AddRange(context.ExtraSkills ?? []);
        var learner = context.Learner.Update(verdict, skills);
        var rating = RatingMapper.FromVerdict(verdict, _options.RatingThresholds);
        var feedback = content.FeedbackPolicy.Plan(verdict, counts, prompt.Difficulty);
        return new DecisionOutcome(step, learner, rating, feedback);
    }

    // Response realization: the reply comes from the agent's actions (honouring their variant draws); the first feedback item is voiced as well.
    // Without an agent step (a prompt that is not a conversation, such as casting a spell) nobody replies, so only feedback is voiced.
    // The exception is an acceptable answer to a prompt that has no agent (a quiz): it is acknowledged from the answer_accepted pool when the bundle has one.
    private ResponsePlan Respond(
        Verdict verdict,
        PromptSpec prompt,
        DecisionOutcome decision,
        NormalizedText normalized,
        AnalysisResult analysis,
        MatchResult match,
        AnswerSet answerSet,
        IReadOnlyList<AccentNote>? notes,
        ConversationContext context,
        SeededRng rng)
    {
        var content = _services.Content;
        var analysisForRecast = notes is { Count: > 0 } && notes.Count != (analysis.Notes?.Count ?? 0)
            ? analysis with { Notes = notes }
            : analysis;
        var (request, recast) = BuildFeedback(decision.Feedback, verdict, normalized, analysisForRecast, match, answerSet, content.Lexicon, content.Language);
        if (prompt.AgentId is null && IsAcceptedAnswer(verdict) && content.Dialogue.TryGetPool(AnswerAcceptedPool, out _))
        {
            return PlanWithFallback(verdict, request, recast, AnswerAcceptedPool, content.Dialogue, context, rng);
        }

        if (decision.Agent is null)
        {
            var feedbackOnly = PlanWithFallback(verdict, request, recast, SilentIntent, _catalogWithSilence, context, rng);
            return new ResponsePlan(feedbackOnly.Lines.Where(static line => !string.Equals(line.LineId, SilentLineId, StringComparison.Ordinal)).ToArray());
        }

        var actions = decision.Agent.Actions;
        var dialogueIntent = actions.Count > 0 ? actions[0].DialogueIntent : null;
        var plan = PlanWithFallback(verdict, request, recast, dialogueIntent, content.Dialogue, context, rng);
        return actions.Count == 0 ? plan : ApplyActions(plan, actions, verdict, context, rng);
    }

    // Communicated and free of grammar or vocabulary errors; pronunciation errors do not count against the answer itself.
    private static bool IsAcceptedAnswer(Verdict verdict)
    {
        return verdict.Communicated
            && verdict.Errors.All(static error => error.Tag.StartsWith(PronunciationTagPrefix, StringComparison.Ordinal));
    }

    // The planner always renders a reply, so a placeholder pool stands in for it when nobody replies and its line is dropped afterwards.
    private static DialogueCatalog WithSilentPool(DialogueCatalog catalog)
    {
        var silent = new VariantPool(SilentIntent, [new DialogueTemplate(SilentLineId, "-")]);
        return new DialogueCatalog(catalog.Pools.Append(new KeyValuePair<string, VariantPool>(SilentIntent, silent)));
    }

    // A feedback template may need a slot the verdict does not have (a recast that conjugates {verb}). Try the specific pool first, then the
    // generic pool of the same kind, then no feedback at all, so a content gap never takes the agent's reply away.
    private ResponsePlan PlanWithFallback(
        Verdict verdict,
        FeedbackRequest? request,
        string? recast,
        string? dialogueIntent,
        DialogueCatalog dialogue,
        ConversationContext context,
        SeededRng rng)
    {
        try
        {
            return _planner.Plan(verdict, request, dialogue, rng, dialogueIntent, recast, context.HostSlots);
        }
        catch (TemplateException) when (request is not null)
        {
            try
            {
                return _planner.Plan(verdict, request with { Tag = string.Empty }, dialogue, rng, dialogueIntent, recast, context.HostSlots);
            }
            catch (TemplateException)
            {
                return _planner.Plan(verdict, null, dialogue, rng, dialogueIntent, null, context.HostSlots);
            }
        }
    }

    // Replaces the planner's own variant draw with the agent's draw (AgentAction.VariantIndex) and voices any further actions after the reply.
    private ResponsePlan ApplyActions(ResponsePlan plan, IReadOnlyList<AgentAction> actions, Verdict verdict, ConversationContext context, SeededRng rng)
    {
        var lines = new List<ResponseLine>(plan.Lines);
        var replyIndex = lines.Count > 1 && lines[0].IsRecast ? 1 : 0;
        var insertAt = replyIndex + 1;
        var dialogue = _services.Content.Dialogue;
        var engine = _services.Content.TemplateEngine;
        for (var i = 0; i < actions.Count; i++)
        {
            var action = actions[i];
            if (!dialogue.TryGetPool(action.DialogueIntent, out var pool))
            {
                continue;
            }

            if (i == 0 && action.VariantIndex is null)
            {
                continue;
            }

            var template = action.VariantIndex is { } index
                ? pool.Variants[index % pool.Variants.Count]
                : DialogueSelector.Select(pool, rng);
            var slots = context.HostSlots is null ? verdict.Slots : verdict.Slots.WithFallback(context.HostSlots);
            var line = new ResponseLine(template.LineId, engine.Render(template, slots), false);
            if (i == 0)
            {
                lines[replyIndex] = line;
            }
            else
            {
                lines.Insert(insertAt, line);
                insertAt++;
            }
        }

        return new ResponsePlan(lines);
    }

    private static (FeedbackRequest? Request, string? Recast) BuildFeedback(
        FeedbackPlan plan,
        Verdict verdict,
        NormalizedText normalized,
        AnalysisResult analysis,
        MatchResult match,
        AnswerSet answerSet,
        Vocaterra.Nlp.Language.Lexicon.Lexicon lexicon,
        ILanguagePack language)
    {
        if (plan.Items.Count == 0)
        {
            return (null, null);
        }

        var item = plan.Items[0];
        var expected = item.Expected;
        var needsExpected = item.Type is FeedbackType.ExplicitCorrection or FeedbackType.ModelPronunciation or FeedbackType.SlowRepeat;
        var answerMatched = match.AnswerId is { } && (match.Type != MatchType.Fuzzy || verdict.ResolvedBy == ResolvedBy.Fuzzy);
        if (expected.Length == 0 && needsExpected && answerMatched && match.AnswerId is { } answerId)
        {
            expected = CanonicalOf(answerSet, answerId);
        }

        if (expected.Length == 0 && needsExpected)
        {
            // Nothing to model or correct: the repair step carries the agent's reaction instead.
            return (null, null);
        }

        var recast = item.Type == FeedbackType.Recast ? RecastBuilder.Build(normalized, analysis, lexicon, language, verdict.Errors) : null;
        return (new FeedbackRequest(item.Tag, expected, item.Actual, KindOf(item.Type)), recast);
    }

    private static string CanonicalOf(AnswerSet answerSet, string answerId)
    {
        foreach (var answer in answerSet.Answers)
        {
            if (string.Equals(answer.AnswerId, answerId, StringComparison.Ordinal))
            {
                return answer.Canonical;
            }
        }

        return string.Empty;
    }

    private static string KindOf(FeedbackType type)
    {
        return type switch
        {
            FeedbackType.Recast => FeedbackKinds.Recast,
            FeedbackType.Hint => FeedbackKinds.Hint,
            FeedbackType.ExplicitCorrection => FeedbackKinds.ExplicitCorrection,
            FeedbackType.ModelPronunciation => FeedbackKinds.ModelPronunciation,
            FeedbackType.SlowRepeat => FeedbackKinds.SlowRepeat,
            _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Unknown feedback type."),
        };
    }

    // The counts are the ones after this utterance: a verdict that was not communicated always carries the not_communicated count, at 1 or more.
    // The retry grammar (attempts 1 and 2) is every phrase the set accepts; the offered choices (attempt 3) are one canonical phrase per answer, in declared order.
    private RepairStep? RepairFor(Verdict verdict, PromptSpec prompt, AnswerSet answerSet, IReadOnlyDictionary<string, int> counts, SeededRng rng)
    {
        if (verdict.Communicated)
        {
            return null;
        }

        var attempt = counts[FeedbackPolicy.NotCommunicatedTag];
        return RepairStrategy.Next(
            attempt,
            prompt,
            answerSet.GrammarPhrases(_services.Content.Language),
            answerSet.CanonicalPhrases(_services.Content.Language),
            RepairLinesFor(attempt, rng));
    }

    // The lines of the attempt: the bundle's repair pool line for this attempt when the bundle has that pool, else the pack's fallback. Only the
    // pool of this attempt is drawn from, with the turn's seeded stream, so a bundle without the pools draws nothing and keeps its lines.
    private RepairLines RepairLinesFor(int attempt, SeededRng rng)
    {
        var content = _services.Content;
        var fallback = content.Language.RepairFallback;
        var askAgain = attempt == 1 ? PoolLine(content.Dialogue, ReservedPools.RepairAskAgain, rng) : null;
        var slowRepeat = attempt == 2 ? PoolLine(content.Dialogue, ReservedPools.RepairSlowRepeat, rng) : null;
        return new RepairLines(askAgain ?? fallback.AskAgain, slowRepeat ?? fallback.SlowRepeat, fallback.GiveUp, fallback.Offer);
    }

    private static string? PoolLine(DialogueCatalog dialogue, string poolId, SeededRng rng)
    {
        return dialogue.TryGetPool(poolId, out var pool) ? DialogueSelector.Select(pool, rng).Text : null;
    }

    private static SeededRng NewRng(ConversationContext context)
    {
        return SeededRng.ForInteraction(context.WorldSeed, context.AgentId, context.AgentState.InteractionCounter);
    }
}
