using Vocaterra.Game.Core.Dialogue;
using Vocaterra.Game.Core.Event;
using Vocaterra.Game.Core.Input;
using Vocaterra.Game.Core.Items;
using Vocaterra.Game.Core.Language.Lessons;
using Vocaterra.Game.Core.Save;
using Vocaterra.Game.Core.Session;
using Vocaterra.Game.Core.Tests.Session;
using Vocaterra.Game.Core.Tests.TestSupport;

namespace Vocaterra.Game.Core.Tests.Language.Lessons;

/// <summary>Take classes from the ordinary dialogue, without a journal request or a direct call to Start.</summary>
public sealed class TeacherConversationTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AfterTheFirstNightLunaOffersBothClassesEvenWithPracticeDue(bool leftWaterOfferOpen)
    {
        var (session, _) = OpeningRun.GatherForLuna();
        Stage.TeleportToNpc(session, "guide");
        var first = Talk(session, "guide");
        Assert.Equal("first-words", first.State().View?.LessonId);
        _ = LessonDriver.CompleteAll(session);
        Assert.Null(first.State().Offer);
        session.EndTalk();
        var handover = Talk(session, "guide");
        Assert.Null(handover.State().Offer);
        Assert.True(session.Journey.HandoverDone);
        session.EndTalk();
        OpeningRig.WalkLunaHome(session);

        if (leftWaterOfferOpen)
        {
            var evening = Talk(session, "guide");
            Assert.Null(evening.State().Offer);
            Assert.Equal("guide.offer", session.Conversation.PromptOf("guide"));
            session.EndTalk();
        }

        Stage.TeleportToNpc(session, "innkeeper");
        _ = session.OpenTalk("innkeeper");
        _ = session.Say("Me llamo Sam.");
        _ = session.Say("Sí, por favor.");
        session.EndTalk();
        session.Step([]);
        session.Simulation.TeleportTo(session.SleepPlaces.Find("inn.bed")!.Cell);
        SaveGame.Sleep(session, SaveGame.Capture(session));

        Stage.TeleportToNpc(session, "guide");
        Assert.NotEmpty(session.Deck.Due());
        var lesson = Talk(session, "guide");
        Assert.Null(session.PhraseReview);
        Assert.Null(session.Review);
        Assert.Equal("first-class", session.Lessons.OfferStandingAt("guide"));
        Assert.Equal("first-class", lesson.State().Offer?.LessonId);
        Assert.True(session.Say("Sí, por favor.").LessonHandled);
        Assert.Equal(0, session.Simulation.Inventory.Count(ItemId.WaterBottle));
        Assert.Equal("first-class", lesson.State().View?.LessonId);
        _ = LessonDriver.CompleteAll(session, "first-class");

        Assert.Equal("tengo-y-necesito", lesson.State().Offer?.LessonId);
        Assert.True(lesson.PressKey(LessonKey.L));
        Assert.Equal("tengo-y-necesito", lesson.State().View?.LessonId);
        _ = LessonDriver.CompleteAll(session, "tengo-y-necesito");
        Assert.Equal("bookPractise", lesson.State().Offer?.ActionKey);
        Assert.True(lesson.PressKey(LessonKey.L));
        Assert.True(session.Lessons.PractisingAgain);
        Assert.Equal("tengo-y-necesito", lesson.State().View?.LessonId);
    }

    [Fact]
    public void ExplicitPracticeLeavesGoodsForTheNextVisit()
    {
        var session = TestGame.NewSessionWithShippedLessons();
        SessionSkip.Apply(session, 3);
        Stage.CountBookBefore(session, "un-pan");
        _ = session.TakeOrders("fruit-for-mar");
        _ = session.Simulation.GrantItems(ItemId.Berry, 3);
        Stage.TeleportToNpc(session, "fisher");
        Assert.True(session.Lessons.RequestReplay("tres-frutas"));
        var practice = Talk(session, "fisher");
        Assert.Equal("tres-frutas", practice.State().View?.LessonId);
        Assert.False(session.HandOverOpen);
        Assert.Equal(3, session.Simulation.Inventory.Count(ItemId.Berry));
        Assert.True(session.Lessons.EndPractice());
        session.EndTalk();

        var delivery = Talk(session, "fisher");
        Assert.True(session.HandOverOpen);
        Assert.Null(delivery.State().Offer);
        Assert.False(delivery.Perform(LessonAction.Start));
    }

    [Theory]
    [InlineData("No, gracias.", true)]
    [InlineData("Hola.", false)]
    public void AfterDecliningOrChattingTheStartButtonStillWorksWithoutTakingAnUnrelatedYes(string line, bool declined)
    {
        var session = TestGame.NewSessionWithShippedLessons();
        session.Lessons.CountAsCompleted("first-words", 1);
        session.SkipToEnding();
        session.Day = 2;
        Stage.TeleportToNpc(session, "guide");
        var lesson = Talk(session, "guide");
        _ = session.Say(line);
        Assert.Null(session.Lessons.OfferStandingAt("guide"));
        Assert.False(session.Say("Sí.").LessonHandled);
        Assert.Equal("first-class", lesson.State().Offer?.LessonId);
        Assert.True(lesson.Perform(LessonAction.Start));
        _ = LessonDriver.DoStep(session);
        var pausedAt = session.Lessons.Current?.Id;
        session.EndTalk();

        var onReturn = Talk(session, "guide");
        Assert.True(onReturn.State().Offer?.Resume);
        Assert.Equal(declined, onReturn.Handles(LessonKey.L));
        Assert.True(declined ? onReturn.PressKey(LessonKey.L) : session.Say("Sí.").LessonHandled);
        Assert.Equal(pausedAt, session.Lessons.Current?.Id);
    }

    [Theory]
    [InlineData("first-class")]
    [InlineData("una-botella")]
    [InlineData("el-pueblo")]
    [InlineData("un-pan")]
    [InlineData("una-antorcha")]
    [InlineData("personas")]
    [InlineData("como-es")]
    public void AskingToHearTheInvitationAgainStillAllowsAnAnswer(string lessonId)
    {
        using var session = TestGame.NewSessionWithShippedLessons();
        Stage.CountBookBefore(session, lessonId);
        session.SkipToEnding();
        session.Day = 2;
        _ = session.Simulation.GrantItems(ItemId.Stake, 1);
        var runner = session.Lessons;
        var npc = runner.Book.Find(lessonId)!.Npc;
        Stage.TeleportToNpc(session, npc);
        _ = Talk(session, npc);
        Assert.Equal(lessonId, runner.OfferStandingAt(npc));
        var invitation = session.LastLineOf(npc);
        var repeat = session.Say("Otra vez, por favor.");
        Assert.Equal(invitation, repeat.GuideLines[^1]);
        Assert.Equal(lessonId, runner.OfferStandingAt(npc));
        Assert.True(session.Say("Sí, por favor.").LessonHandled);
        Assert.Equal(lessonId, runner.Active?.Id);
        var step = runner.Current?.Id;
        session.EndTalk();
        _ = Talk(session, npc);
        Assert.Equal(lessonId, runner.OfferStandingAt(npc));
        var slower = session.Say("Más despacio, por favor.");
        Assert.True(slower.SlowFollowUp);
        Assert.Equal(invitation, slower.GuideLines[^1]);
        Assert.True(session.Say("Sí.").LessonHandled);
        Assert.True(runner.Engaged);
        Assert.Equal(step, runner.Current?.Id);
        if (step == "c1-name")
        {
            Assert.Equal(StepOutcome.Done, LessonDriver.DoStep(session).Outcome);
            Assert.Equal(("c1-how", StepOutcome.Skipped), runner.OutcomesOf(lessonId)[1]);
        }
    }

    [Theory]
    [InlineData("Ayuda.")]
    [InlineData("No sé.")]
    public void AskingForHelpWithAnInvitationStillAllowsAnAnswer(string request)
    {
        using var session = TestGame.NewSessionWithShippedLessons();
        Stage.CountBookBefore(session, "first-class");
        session.SkipToEnding();
        session.Day = 2;
        Stage.TeleportToNpc(session, "guide");
        var talk = Talk(session, "guide");
        var invitation = session.LastLineOf("guide");
        var help = session.Say(request);
        Assert.Equal("first-class", talk.State().Offer?.LessonId);
        Assert.Equal(invitation, help.GuideLines[^1]);
        Assert.True(help.SlowFollowUp);
        Assert.True(session.Say("Sí.").LessonHandled);
        Assert.Equal("first-class", session.Lessons.Active?.Id);
    }

    [Fact]
    public void AskingForARepeatAfterAMissStillPlaysLunasRequestForSupplies()
    {
        using var session = TestGame.NewSessionWithShippedLessons();
        Stage.TeleportToNpc(session, "guide");
        _ = Talk(session, "guide");
        while (session.Lessons.Current?.Id != "h11-again")
        {
            _ = LessonDriver.DoStep(session);
        }

        var listeningLine = session.LastLineOf("guide");
        _ = session.Say("blabla");
        Assert.Equal("h11-again", session.Lessons.Current?.Id);
        var repeat = session.Say("Otra vez, por favor.");
        Assert.Equal("h12-task", session.Lessons.Current?.Id);
        Assert.Equal(listeningLine, repeat.GuideLines[^1]);
        Assert.True(repeat.SlowFollowUp);
    }

    [Fact]
    public void AskingLunaToSpeakSlowlyAfterResumingRepeatsTheListeningExercise()
    {
        using var session = TestGame.NewSessionWithShippedLessons();
        Stage.CountBookBefore(session, "tengo-y-necesito");
        session.SkipToEnding();
        session.Day = 2;
        Stage.TeleportToNpc(session, "guide");
        var runner = session.Lessons;
        _ = Talk(session, "guide");
        Assert.True(session.Say("Sí.").LessonHandled);
        while (runner.Current?.Id != "t4-slower")
        {
            _ = LessonDriver.DoStep(session);
        }

        var listeningLine = session.LastLineOf("guide");
        session.EndTalk();
        _ = Talk(session, "guide");
        Assert.True(session.Say("Sí.").LessonHandled);
        Assert.Equal("t4-slower", runner.Current?.Id);
        var repeat = session.Say("Más despacio, por favor.");
        Assert.Equal("t4-where", runner.Current?.Id);
        Assert.Equal(listeningLine, repeat.GuideLines[^1]);
        Assert.True(repeat.SlowFollowUp);
    }

    private static LessonFrontend Talk(VoxelSession session, string npc)
    {
        var dialogue = new DialogueModel(new InputFocus(), session.OpeningLine, session.Data, session.Phrases, session.Locale);
        var lesson = new LessonFrontend(session, dialogue, static _ => { });
        dialogue.Open(session.OpenTalk(npc), session.Data.Npcs.TitleOf(npc), session.ReviewLine, session.RetryNote);
        lesson.Pump();
        return lesson;
    }
}
