using Vocaterra.Game.Core.Diary;
using Vocaterra.Game.Core.Event;
using Vocaterra.Game.Core.Language.Checks;
using Vocaterra.Game.Core.Language.Words;
using Vocaterra.Game.Core.Needs;
using Vocaterra.Game.Core.Save;
using Vocaterra.Game.Core.Session;
using Vocaterra.Game.Core.Tests.TestSupport;
using Vocaterra.Nlp.Core.Determinism;

namespace Vocaterra.Game.Core.Tests.Diary;

/// <summary>The diary's tomorrow plans, next-day toast and stamina reward, preterite follow-up question, quiet expiry, and save (DY04).</summary>
public sealed class DiaryPlanTests
{
    private static readonly StoredTimestamp FixedNow = new(GuideSession.DefaultStartedAt);

    private static CheckGrade Grade(string promptId, string text)
    {
        var grader = new CheckGrader(TestGame.Bundle, TestGame.Seed);
        return grader.GradePromptTyped(promptId, text, InputKind.Typed, FixedNow, "h");
    }

    private static void Do(VoxelSession session, string name, string? npc, string? detail) =>
        session.LogEvent(new WorldEvent(session.CurrentTick, session.StoredTime.UnixSeconds, name, npc, detail));

    private static void Sleep(VoxelSession session) => SaveGame.Sleep(session, SaveGame.Capture(session));

    [Fact]
    public void GivenGameDiaryJson_When_Loaded_Then_ActivitiesRewardAndTemplatesArePresent()
    {
        var data = TestGame.Data.Diary;

        Assert.Equal(WorldEvents.MealEaten, data.FindVerb("comer")?.Kind);
        Assert.Equal(WorldEvents.WaterDrunk, data.FindVerb("beber")?.Kind);
        Assert.Equal(WorldEvents.BushPlanted, data.FindVerb("plantar")?.Kind);
        Assert.Equal(DiaryKinds.Talked, data.FindVerb("hablar")?.Kind);
        Assert.Equal(WorldEvents.ItemCrafted, data.FindVerb("hacer")?.Kind);
        Assert.InRange(data.RewardStamina, 1, 30);
        Assert.True(TestGame.Bundle.Prompts.ContainsKey(data.FollowUpPrompt));
    }

    [Fact]
    public void GivenAPlanAnswer_When_RecordedAndCarriedOutNextDay_Then_ToastStaminaRewardAndEventFireOnce()
    {
        var session = TestGame.NewSession();
        var toasts = new List<string>();
        session.DiaryPlanKept += toasts.Add;

        var plan = session.RecordDiaryPlan(Grade(DiaryQuestions.PlanPromptId, "Mañana voy a plantar fruta."));
        Assert.NotNull(plan);
        Assert.Equal("plantar", plan.Verb);
        Assert.Equal(WorldEvents.BushPlanted, plan.Kind);
        Assert.Equal("fruta", plan.Target);
        Assert.Equal(session.Day + 1, plan.ForDay);
        Assert.Contains(session.Events.OfType<WorldEvent>(), static e => e.Name == WorldEvents.DiaryPlanMade);

        // Doing it on the same day does not keep tomorrow's plan.
        Do(session, WorldEvents.BushPlanted, null, "fruta");
        Assert.Empty(toasts);
        Assert.False(session.DiaryPlan.Current!.Kept);

        // Sleep to the next day, drain stamina, and carry out the plan.
        Sleep(session);
        session.Needs.Set(NeedMeter.Stamina, 50);
        Do(session, WorldEvents.BushPlanted, null, "fruta");

        Assert.Equal(["¡Lo hiciste! Plantaste."], toasts);
        Assert.True(session.DiaryPlan.Current!.Kept);
        Assert.Equal(50 + session.Data.Diary.RewardStamina, session.Needs.Value(NeedMeter.Stamina), 3);
        Assert.Single(session.Events.OfType<WorldEvent>(), static e => e.Name == WorldEvents.DiaryPlanKept);

        // A second matching event on the same day does not reward again.
        session.Needs.Set(NeedMeter.Stamina, 50);
        Do(session, WorldEvents.BushPlanted, null, "fruta");
        Assert.Single(toasts);
        Assert.Equal(50, session.Needs.Value(NeedMeter.Stamina), 3);
    }

    [Fact]
    public void GivenATalkPlan_When_AnotherPlanIsMade_Then_AtMostOnePlanIsActive()
    {
        var session = TestGame.NewSession();
        var first = session.RecordDiaryPlan(Grade(DiaryQuestions.PlanPromptId, "Mañana voy a hablar con Luna."));
        Assert.Equal("guide", first?.Target);

        var second = session.RecordDiaryPlan(Grade(DiaryQuestions.PlanPromptId, "Mañana voy a comer pan."));
        Assert.Equal("comer", second?.Verb);
        Assert.Equal("pan", second?.Target);
        Assert.Equal(second, session.DiaryPlan.Current);
    }

    [Fact]
    public void GivenYesterdayPlan_When_DiaryQuestionsAreChosen_Then_PreteriteFollowUpAppearsAndGradesConfirmOrDeny()
    {
        var session = TestGame.NewSession();
        _ = session.RecordDiaryPlan(Grade(DiaryQuestions.PlanPromptId, "Mañana voy a plantar fruta."));
        Sleep(session);
        Do(session, WorldEvents.BushPlanted, null, "fruta");

        var yesterdayPlan = session.DiaryPlan.ForToday(session.Day);
        Assert.NotNull(yesterdayPlan);

        var questions = DiaryQuestions.Choose(session.Diary, session.Words, session.Data, new HashSet<string>(StringComparer.Ordinal) { "pret", "ir-a" }, session.Bundle, session.Locale, yesterdayPlan);
        var followUp = Assert.Single(questions, static q => q.PromptId == DiaryQuestions.PlanFollowUpPromptId);
        Assert.Contains("¿Plantaste?", followUp.Spanish, StringComparison.Ordinal);
        Assert.Contains("Mañana voy a plantar fruta", followUp.Spanish, StringComparison.Ordinal);

        var yesReply = DiaryTruthCheck.Evaluate(followUp, Grade(followUp.EffectiveGradePromptId, "Sí."), session.Diary, session.Data, session.Bundle, session.Day, 0, yesterdayPlan);
        Assert.Equal(DiaryReplyKind.True, yesReply.Kind);

        var noReply = DiaryTruthCheck.Evaluate(followUp, Grade(followUp.EffectiveGradePromptId, "No."), session.Diary, session.Data, session.Bundle, session.Day, 0, yesterdayPlan);
        Assert.Equal(DiaryReplyKind.Ok, noReply.Kind);
    }

    [Fact]
    public void GivenAnUnkeptPlan_When_PlayerSleepsPastItsDay_Then_ItExpiresQuietlyAndSaveRoundTripsActivePlans()
    {
        var session = TestGame.NewSession();
        _ = session.RecordDiaryPlan(Grade(DiaryQuestions.PlanPromptId, "Mañana voy a comer pan."));

        // Round-trip while active.
        var reloaded = SaveGame.Load(SaveGame.Save(session), TestGame.Data, TestGame.Route, credit: CreditRules.FullTyped, bumpSession: false);
        Assert.Equal(session.DiaryPlan.Current, reloaded.DiaryPlan.Current);

        // Sleep to ForDay (day 2): still active for today.
        Sleep(reloaded);
        Assert.NotNull(reloaded.DiaryPlan.ForToday(reloaded.Day));

        // Sleep past ForDay (day 3): expires quietly.
        Sleep(reloaded);
        Assert.Null(reloaded.DiaryPlan.Current);
    }
}
