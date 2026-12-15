using Vocaterra.Game.Core.Diary;
using Vocaterra.Game.Core.Event;
using Vocaterra.Game.Core.Input;
using Vocaterra.Game.Core.Language.Checks;
using Vocaterra.Game.Core.Language.Learner;
using Vocaterra.Game.Core.Language.Words;
using Vocaterra.Game.Core.Save;
using Vocaterra.Game.Core.Session;
using Vocaterra.Game.Core.Tests.TestSupport;
using Vocaterra.Nlp.Core.Determinism;

namespace Vocaterra.Game.Core.Tests.Diary;

/// <summary>The diary's guided questions, truth check, replies, learner-record counting, perfect UI string, and kept entries (DY03).</summary>
public sealed class DiaryQuestionsTests
{
    private static readonly StoredTimestamp FixedNow = new(GuideSession.DefaultStartedAt);

    private static void Do(VoxelSession session, string name, string? npc, string? detail) =>
        session.LogEvent(new WorldEvent(session.CurrentTick, session.StoredTime.UnixSeconds, name, npc, detail));

    private static void MeetNoun(VoxelSession session, string lemma) => session.Words.MarkRead(lemma);

    private static CheckGrade Grade(string promptId, string text)
    {
        var grader = new CheckGrader(TestGame.Bundle, TestGame.Seed);
        return grader.GradePromptTyped(promptId, text, InputKind.Typed, FixedNow, "h");
    }

    [Fact]
    public void GivenAFreshGame_When_QuestionsAreChosen_Then_OnlyPresentQuestionsAppear()
    {
        var session = TestGame.NewSession();
        Do(session, WorldEvents.MealEaten, null, "pan");
        MeetNoun(session, "pan");

        var questions = DiaryQuestions.Choose(session);

        Assert.Equal(["diary.how", "diary.weather"], questions.Select(static q => q.PromptId));
    }

    [Fact]
    public void GivenPreteriteAndFutureTaught_When_EventsWithMetNounsExist_Then_LogQuestionsAppearAndPlanIsLast()
    {
        var session = TestGame.NewSession();
        Do(session, WorldEvents.MealEaten, null, "pan");
        Do(session, WorldEvents.TalkOpened, "guide", null);
        Do(session, WorldEvents.ItemCrafted, null, "tabla"); // unseen noun: must be skipped
        MeetNoun(session, "pan");

        var questions = DiaryQuestions.Choose(session.Diary, session.Words, session.Data, new HashSet<string>(StringComparer.Ordinal) { "pret", "ir-a" }, session.Bundle, session.Locale);

        Assert.Equal(["diary.ate_today", "diary.talked_today", "diary.plan"], questions.Select(static q => q.PromptId));
        Assert.Equal("diary.plan", questions[^1].PromptId);
    }

    [Fact]
    public void GivenThinLogWithPreterite_When_QuestionsAreChosen_Then_PresentQuestionPadsToThree()
    {
        var session = TestGame.NewSession();
        Do(session, WorldEvents.MealEaten, null, "pan");
        MeetNoun(session, "pan");

        var questions = DiaryQuestions.Choose(session.Diary, session.Words, session.Data, new HashSet<string>(StringComparer.Ordinal) { "pret", "ir-a" }, session.Bundle, session.Locale);

        Assert.Equal(["diary.ate_today", "diary.how", "diary.plan"], questions.Select(static q => q.PromptId));
    }

    [Fact]
    public void GivenWaterDrunkFromBottle_When_AguaIsSeen_Then_DrankQuestionIsChosenAndAguaMatches()
    {
        var session = TestGame.NewSession();
        Do(session, WorldEvents.WaterDrunk, null, "botella");
        MeetNoun(session, "agua");

        var questions = DiaryQuestions.Choose(session.Diary, session.Words, session.Data, new HashSet<string>(StringComparer.Ordinal) { "pret" }, session.Bundle, session.Locale);
        var drank = Assert.Single(questions, static q => q.PromptId == "diary.drank_today");

        var reply = DiaryTruthCheck.Evaluate(drank, Grade("diary.drank_today", "Bebí agua."), session.Diary, session.Data, session.Bundle, session.Day, 0);

        Assert.Equal(DiaryReplyKind.True, reply.Kind);
        Assert.StartsWith("diary.reply.true.", reply.RecordingId, StringComparison.Ordinal);
    }

    [Fact]
    public void GivenBreadEatenToday_When_AnsweredTrueOrPerfect_Then_WarmMealReplyIsGiven()
    {
        var session = TestGame.NewSession();
        Do(session, WorldEvents.MealEaten, null, "pan");
        var question = new DiaryQuestion("diary.ate_today", "¿Qué comiste hoy?", "What did you eat today?", WorldEvents.MealEaten, 0, "prompt.diary.ate_today");

        var pretReply = DiaryTruthCheck.Evaluate(question, Grade("diary.ate_today", "Hoy comí pan."), session.Diary, session.Data, session.Bundle, session.Day, 0);
        var perfReply = DiaryTruthCheck.Evaluate(question, Grade("diary.ate_today", "Hoy he comido pan."), session.Diary, session.Data, session.Bundle, session.Day, 0);

        Assert.Equal(DiaryReplyKind.True, pretReply.Kind);
        Assert.Equal(DiaryReplyKind.True, perfReply.Kind);
        Assert.StartsWith("diary.reply.true.meal_eaten.", pretReply.RecordingId, StringComparison.Ordinal);
        Assert.Null(pretReply.Correction);
        Assert.Null(perfReply.Correction);
    }

    [Fact]
    public void GivenBreadEatenToday_When_PlayerClaimsApple_Then_GentleAsideNamesWhatHappened()
    {
        var session = TestGame.NewSession();
        Do(session, WorldEvents.MealEaten, null, "pan");
        var question = new DiaryQuestion("diary.ate_today", "¿Qué comiste hoy?", "What did you eat today?", WorldEvents.MealEaten, 0, "prompt.diary.ate_today");

        var reply = DiaryTruthCheck.Evaluate(question, Grade("diary.ate_today", "Comí una manzana."), session.Diary, session.Data, session.Bundle, session.Day, 0);

        Assert.Equal(DiaryReplyKind.Aside, reply.Kind);
        Assert.Equal("¿Manzana? Comiste pan.", reply.Spanish);
        Assert.Null(reply.RecordingId);
    }

    [Fact]
    public void GivenTalkedToLunaToday_When_AnsweredTrueOrWrongNpc_Then_TruthCheckMatchesOrNudges()
    {
        var session = TestGame.NewSession();
        Do(session, WorldEvents.TalkOpened, "guide", null);
        var question = new DiaryQuestion("diary.talked_today", "¿Con quién hablaste hoy?", "Who did you talk to today?", DiaryKinds.Talked, 0, "prompt.diary.talked_today");

        var trueReply = DiaryTruthCheck.Evaluate(question, Grade("diary.talked_today", "Hablé con Luna."), session.Diary, session.Data, session.Bundle, session.Day, 0);
        var asideReply = DiaryTruthCheck.Evaluate(question, Grade("diary.talked_today", "Hablé con Luz."), session.Diary, session.Data, session.Bundle, session.Day, 0);

        Assert.Equal(DiaryReplyKind.True, trueReply.Kind);
        Assert.Equal(DiaryReplyKind.Aside, asideReply.Kind);
        Assert.Equal("¿Luz? Hablaste con Luna.", asideReply.Spanish);
    }

    [Fact]
    public void GivenYesterdayEvent_When_AnsweredWithPresentVerb_Then_TenseRecastIsKeptAlongsideTruthReply()
    {
        var session = TestGame.NewSession();
        Do(session, WorldEvents.MealEaten, null, "pan");
        SaveGame.Sleep(session, SaveGame.Capture(session));
        var question = new DiaryQuestion("diary.ate_yesterday", "¿Qué comiste ayer?", "What did you eat yesterday?", WorldEvents.MealEaten, 1, "prompt.diary.ate_yesterday");

        var grade = Grade("diary.ate_yesterday", "Ayer como pan.");
        var reply = DiaryTruthCheck.Evaluate(question, grade, session.Diary, session.Data, session.Bundle, session.Day, 0);

        Assert.Contains("conj.tense", grade.ErrorTags);
        Assert.NotNull(reply.Correction);
        Assert.Equal(DiaryReplyKind.True, reply.Kind);
    }

    [Fact]
    public void GivenPerfectLinesAtDiaryPrompts_When_Graded_Then_TheyResolveToStateActionNotAskAvailability()
    {
        foreach (var (prompt, line) in new[]
        {
            ("diary.ate_today", "Hoy he comido pan."),
            ("diary.talked_today", "He hablado con Luna."),
            ("diary.made_today", "He hecho una tabla."),
            ("diary.planted_today", "He plantado una fruta."),
            ("diary.drank_today", "He bebido agua."),
        })
        {
            var grade = Grade(prompt, line);
            Assert.True(grade.Communicated, $"{prompt}: {line}");
            Assert.Equal("state_action", grade.Intent);
        }
    }

    [Fact]
    public void GivenAPresentPerfectEntry_When_LearnerWordsFoldsAndSessionSummaryFormats_Then_VerbCountsOnceAndUsesPerfLabel()
    {
        var grade = Grade("diary.ate_today", "Hoy he comido pan.");
        var entry = new InputEntry(1, 1, FixedNow.UnixSeconds, InputSource.Typed, grade.Transcript, null, "diary.ate_today", InputPlace.Diary, "diary.ate_today", grade.Intent, grade.Communicated, false, grade.Errors ?? [], grade.Words ?? []);

        var folded = LearnerWords.Fold([entry]);
        var verb = Assert.Single(folded.Rows, static r => r.Lemma == "comer" && r.Pos == "verb");
        Assert.Equal(1, verb.Times); // counted once on "he" (perf), not twice with "comido"

        var summary = SessionSummary.Lines(new SummaryFacts(1, [entry], [], [], TestGame.Data.Phrases, []), TestGame.Data.Locale);
        var formsLine = Assert.Single(summary, static line => line.StartsWith("Verb forms used:", StringComparison.Ordinal));
        Assert.Contains("present perfect", formsLine, StringComparison.Ordinal);
        Assert.DoesNotContain("(perf", formsLine, StringComparison.Ordinal);
    }

    [Fact]
    public void GivenADiaryScreenWithWorker_When_QuestionIsAnsweredAndSaved_Then_EntryIsKeptAndRestored()
    {
        var session = TestGame.NewSession();
        using var worker = session.StartWorker(loadSpeech: false);
        var model = new DiaryModel();
        var focus = new InputFocus();
        var spoken = new List<(string Id, bool Slow)>();
        var screen = new DiaryScreen(model, focus, static () => false, session: session, speakLine: (id, slow) => spoken.Add((id, slow)));

        Assert.True(screen.Open());
        Assert.Equal("diary.how", model.CurrentQuestion?.PromptId);

        Assert.True(screen.SubmitTyped("Estoy bien."));
        Assert.True(model.Thinking);

        var applied = DrainOne(session);
        Assert.True(screen.Takes(applied));
        screen.Complete(applied);

        Assert.False(model.Thinking);
        Assert.Equal("diary.weather", model.CurrentQuestion?.PromptId);
        var savedEntry = Assert.Single(session.DiaryJournal.ForDay(session.Day));
        Assert.Equal("diary.how", savedEntry.PromptId);
        Assert.Equal("Estoy bien.", savedEntry.Answer);
        Assert.NotEmpty(savedEntry.Reply);
        Assert.Single(spoken);
        var learnerEntry = Assert.Single(session.Learner.History);
        Assert.Equal(InputPlace.Diary, learnerEntry.Place);

        // Save and reload keeps the diary journal entry and reopening skips already-answered questions.
        var json = SaveGame.Save(session);
        var reloaded = SaveGame.Load(json, TestGame.Data, TestGame.Route, credit: CreditRules.FullTyped, bumpSession: false);
        Assert.Equal([savedEntry], reloaded.DiaryJournal.ForDay(reloaded.Day));

        var reopened = new DiaryModel();
        var reopenedScreen = new DiaryScreen(reopened, new InputFocus(), static () => false, session: reloaded);
        Assert.True(reopenedScreen.Open());
        Assert.Equal("diary.weather", reopened.CurrentQuestion?.PromptId);
    }

    [Fact]
    public void GivenADiaryQuestion_When_RepeatSlowerOrHelpIsSaid_Then_QuestionStaysActive()
    {
        var session = TestGame.NewSession();
        using var worker = session.StartWorker(loadSpeech: false);
        var model = new DiaryModel();
        var spoken = new List<(string Id, bool Slow)>();
        var screen = new DiaryScreen(model, new InputFocus(), static () => false, session: session, speakLine: (id, slow) => spoken.Add((id, slow)));
        Assert.True(screen.Open());

        Assert.True(screen.SubmitTyped("Más despacio, por favor."));
        screen.Complete(DrainOne(session));
        Assert.Equal("diary.how", model.CurrentQuestion?.PromptId);
        Assert.Equal([("prompt.diary.how", true)], spoken);

        Assert.True(screen.SubmitTyped("Ayuda."));
        screen.Complete(DrainOne(session));
        Assert.Equal("diary.how", model.CurrentQuestion?.PromptId);
        Assert.True(model.ShowEnglish);
    }

    [Fact]
    public void GivenTypedDiaryText_When_BackspaceIsHeldAcrossFrames_Then_ItRepeatsAndDeletesCharacters()
    {
        var session = TestGame.NewSession();
        var model = new DiaryModel();
        var screen = new DiaryScreen(model, new InputFocus(), static () => false, session: session);
        Assert.True(screen.Open());

        screen.HandleInput(TestInputFrame.Pressing(GameKey.W));
        Assert.True(model.IsTyping);
        foreach (var ch in "abcdef")
        {
            screen.Type(ch, alt: false);
        }

        Assert.Equal("abcdef", model.Entry.Text);

        // Hold Backspace: first frame deletes 'f', after DelayFrames it repeats every IntervalFrames.
        var heldFrames = KeyRepeater.DelayFrames + (2 * KeyRepeater.IntervalFrames) + 1;
        for (var i = 0; i < heldFrames; i++)
        {
            screen.HandleInput(i == 0 ? TestInputFrame.Pressing(GameKey.Back) : TestInputFrame.Holding(GameKey.Back));
        }

        Assert.Equal("ab", model.Entry.Text);
    }

    [Fact]
    public void GivenDiaryQuestions_When_ChosenAndSuggestionClicked_Then_SuggestionsMatchLogAndFillEntry()
    {
        var session = TestGame.NewSession();
        var model = new DiaryModel();
        var focus = new InputFocus();
        var screen = new DiaryScreen(model, focus, static () => false, session: session);
        Assert.True(screen.Open());

        var howSuggestions = model.CurrentQuestion?.EffectiveSuggestions;
        Assert.NotNull(howSuggestions);
        Assert.NotEmpty(howSuggestions);
        Assert.Contains("Estoy bien", howSuggestions);

        // Clicking a suggestion fills the text entry and starts typing.
        model.SuggestionHits.Add(new DiarySuggestionHit(new DiaryBox(10, 10, 120, 24), howSuggestions[0]));
        screen.Click(20, 20, slow: false);
        Assert.True(model.IsTyping);
        Assert.True(focus.TextEntryActive);
        Assert.Equal(howSuggestions[0], model.Entry.Text);

        // Log-backed preterite question puts the logged food's suggestion first.
        Do(session, WorldEvents.MealEaten, null, "fruta");
        MeetNoun(session, "fruta");
        var questions = DiaryQuestions.Choose(session.Diary, session.Words, session.Data, new HashSet<string>(StringComparer.Ordinal) { "pret" }, session.Bundle, session.Locale);
        var ate = Assert.Single(questions, static q => q.PromptId == "diary.ate_today");
        Assert.NotEmpty(ate.EffectiveSuggestions);
        Assert.Contains("fruta", ate.EffectiveSuggestions[0], StringComparison.OrdinalIgnoreCase);
    }

    private static AppliedTurn DrainOne(VoxelSession session)
    {
        var deadline = HangGuard.DeadlineAfter(10_000);
        while (true)
        {
            var batch = session.Collect();
            if (batch.Count > 0)
            {
                return batch[0];
            }

            Assert.False(HangGuard.Passed(deadline), HangGuard.Hung("The turn worker did not finish the diary answer", 10_000));
            Thread.Sleep(5);
        }
    }
}
