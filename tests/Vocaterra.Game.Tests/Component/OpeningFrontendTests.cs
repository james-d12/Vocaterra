using Vocaterra.Game.Core.Dialogue;
using Vocaterra.Game.Core.Event;
using Vocaterra.Game.Core.Input;
using Vocaterra.Game.Core.Items;
using Vocaterra.Game.Core.Language.Lessons;
using Vocaterra.Game.Core.Language.Words;
using Vocaterra.Game.Core.Npc;
using Vocaterra.Game.Core.Scripted;
using Vocaterra.Game.Core.Session;
using Vocaterra.Game.Core.Tests.TestSupport;
using Vocaterra.Game.Core.Voxel;
using Vocaterra.Game.Startup;
using Vocaterra.Game.UI.Dialogue;

namespace Vocaterra.Game.Tests.Component;

/// <summary>
/// The front-end side of S17 (D-game-15): the guide who greets the player who walks up to her, the closing moment of the session, the English on the speech buttons
/// and on the hold-to-talk hint (rule 8: the buttons work the same with or without it), the launch flag of the lesson run, and the panel that shows nothing of the
/// guide's ordinary reply for a turn the lesson took. No window is opened.
/// </summary>
public sealed class OpeningFrontendTests
{
    private static VoxelSession Session() => RouteScene.NewSessionWithShippedLessons(TestGame.Bundle, TestGame.Nouns, CreditRules.FullTyped);

    private static float Measure(string text) => text.Length * 8f;

    private static void TeleportToNpc(VoxelSession session, string npc) =>
        session.Simulation.TeleportTo(NpcStandOff.Choose(session.Scene.Grid, session.Scene.Npc(npc).Feet, session.Simulation.Player.FeetBlock)!.Value);

    // A cell on the flat ground this many blocks east of the guide.
    private static void TeleportNear(VoxelSession session, int blocks)
    {
        var feet = session.Scene.Npc("guide").Feet;
        session.Simulation.TeleportTo(new BlockPos(feet.X + blocks, feet.Y, feet.Z));
    }

    // Luna's checklist (ON06, help-luna): five wood and three fruit in the bag, and the one handover to her.
    private static void CompleteTheChecklist(VoxelSession session)
    {
        TeleportToNpc(session, "guide");
        _ = session.OpenTalk("guide"); // the player meets Luna first (guide_met)
        session.EndTalk();
        _ = session.Simulation.GrantItems(ItemId.Wood, 5); // the checklist counts the wood and the fruit in the bag (#32)
        _ = session.Simulation.GrantItems(ItemId.Berry, 3);
        for (var i = 0; i < 5; i++)
        {
            _ = session.HostEvent(WorldEvents.ItemPickedUp, "madera");
        }

        for (var i = 0; i < 3; i++)
        {
            _ = session.HostEvent(WorldEvents.ItemPickedUp, "fruta");
        }

        Assert.True(session.Journey.TryCompleteHandover(session));
        Assert.True(session.Objective.Complete);
    }

    // The walk with Luna to her cottage is over (walk-with-luna): she is settled there, as a player who followed her the whole way leaves her.
    private static void FinishTheWalk(VoxelSession session)
    {
        session.Journey.SettleImmediately(session);
        session.EmitJourneyEvent(WorldEvents.LunaSettled, NpcService.GuideAgent, null);
    }

    // The player takes the room at the inn (Y07): at Rosa's counter, the talk opened and «sí» said; the talk is left open.
    private static void TakeTheRoom(VoxelSession session)
    {
        session.Simulation.TeleportTo(NpcStandOff.Choose(session.Scene.Grid, session.Scene.Npc("innkeeper").Feet, session.Simulation.Player.FeetBlock)!.Value);
        _ = session.OpenTalk("innkeeper");
        _ = session.Say("me llamo Sam"); // Z06c: Rosa asks the name first
        _ = session.Say("sí");
    }

    // ---- The guide greets the player who walks up to her.

    [Fact]
    public void TheGuideGreetsThePlayerWhoWalksUpToHerOnceAndGreetsAgainAfterTheyHaveGoneAway()
    {
        var session = Session();
        var armed = true;
        Assert.False(GuideApproach.ShouldGreet(session, ref armed, free: true)); // the player spawns far from her clearing
        Assert.True(armed);

        TeleportNear(session, GuideApproach.Blocks - 1);
        Assert.True(GuideApproach.Reached(session));
        Assert.False(GuideApproach.ShouldGreet(session, ref armed, free: false)); // something else has the player's attention: she waits
        Assert.True(armed);
        Assert.True(GuideApproach.ShouldGreet(session, ref armed, free: true));
        Assert.False(armed);
        Assert.False(GuideApproach.ShouldGreet(session, ref armed, free: true)); // once per approach

        session.Simulation.TeleportTo(session.Scene.Spawn.Feet); // far away: armed again
        Assert.False(GuideApproach.ShouldGreet(session, ref armed, free: true));
        Assert.True(armed);
        TeleportNear(session, 2);
        Assert.True(GuideApproach.ShouldGreet(session, ref armed, free: true));
    }

    [Fact]
    public void TheGuideDoesNotGreetWhenHerLessonIsDoneAndHerChecklistIsNotYetComplete()
    {
        var session = Session();
        TeleportToNpc(session, "guide");
        _ = session.OpenTalk("guide");
        FinishIntroduction(session);

        session.EndTalk();
        var armed = true;

        Assert.False(GuideApproach.LessonWaiting(session));
        Assert.False(GuideApproach.TransferWaiting(session));
        Assert.False(GuideApproach.ShouldGreet(session, ref armed, free: true));
    }

    [Fact]
    public void TheGuideGreetsWithHerTransferOfferOnceHerChecklistIsDoneAndOnlyUntilItHasBeenMade()
    {
        var session = Session();
        TeleportToNpc(session, "guide");
        _ = session.OpenTalk("guide");
        FinishIntroduction(session);

        session.EndTalk();
        CompleteTheChecklist(session);
        var armed = true;

        Assert.True(GuideApproach.TransferWaiting(session));
        Assert.True(GuideApproach.ShouldGreet(session, ref armed, free: true));

        _ = session.OpenTalk("guide");
        Assert.True(PlaytestEnd.TransferOffered(session.Events));
        Assert.False(GuideApproach.TransferWaiting(session));
    }

    // ---- The closing moment.

    [Fact]
    public void RosaSaysGoodnightOnceAndTheSummaryGoesToTheLog()
    {
        var session = Session();
        var ending = new SessionEnding();
        Assert.False(ending.Update(session));

        CompleteTheChecklist(session);
        FinishTheWalk(session);
        Assert.False(ending.Update(session)); // the journey is done but the room is not taken

        TakeTheRoom(session);
        Assert.True(session.SessionComplete);
        Assert.False(ending.Update(session)); // her talk is still open

        session.EndTalk();
        Assert.True(ending.Update(session));
        Assert.False(ending.Update(session)); // once
        Assert.Equal("innkeeper", ending.Speaker);
        Assert.Equal("Buenas noches. Tu cama está allí.", ending.Spanish);
        Assert.Equal("Good night. Your bed is over there.", ending.English);
        Assert.NotEmpty(ending.Summary);
    }

    [Fact]
    public void AGameLoadedAfterItsEndingDoesNotPlayTheEndingAgain()
    {
        var session = Session();
        CompleteTheChecklist(session);
        FinishTheWalk(session);
        TakeTheRoom(session);
        session.EndTalk();
        Assert.True(session.SessionComplete);

        var seen = new SessionEnding();
        seen.MarkSeen(session);

        Assert.True(seen.Begun);
        Assert.False(seen.Update(session));
    }

    // ---- The English on the speech buttons.

    [Fact]
    public void TheSpeechButtonsAndTheHoldHintShowTheirEnglishWhileTheLearnerIsEarly()
    {
        var session = Session();

        Assert.Equal(
            ["[R] Repetir (repeat)", "[S] Más despacio (slower)", "[H] Ayuda (help)", "[N] No sé (I don't know)", "[W] Escribir (type)"],
            SpeechButtons.For(RouteScene.Shipped.Words.Buttons).Select(button => SpeechButtons.TextFor(button, session)));
        Assert.Equal(["[R] Repetir", "[S] Más despacio", "[H] Ayuda", "[N] No sé", "[W] Escribir"], SpeechButtons.For(RouteScene.Shipped.Words.Buttons).Select(button => SpeechButtons.TextFor(button, null))); // no game: Spanish alone
    }

    [Fact]
    public void AButtonLosesItsEnglishAfterThreeUsesOfItAndTheOthersKeepTheirs()
    {
        var session = Session();
        TeleportToNpc(session, "guide");
        _ = session.OpenTalk("guide");

        session.LogVoice(VoiceEventKind.Replay);
        session.LogVoice(VoiceEventKind.Replay);
        Assert.Equal("[R] Repetir (repeat)", SpeechButtons.TextFor(SpeechButtons.For(RouteScene.Shipped.Words.Buttons)[0], session));
        session.LogVoice(VoiceEventKind.Replay);

        Assert.Equal("[R] Repetir", SpeechButtons.TextFor(SpeechButtons.For(RouteScene.Shipped.Words.Buttons)[0], session));
        Assert.Equal("[S] Más despacio (slower)", SpeechButtons.TextFor(SpeechButtons.For(RouteScene.Shipped.Words.Buttons)[1], session));
        Assert.True(session.ButtonEnglishUp(SpeechButtonKeys.Hold));
    }

    [Fact]
    public void TypedLinesCountTowardsTheTypeButtonAndNothingSpokenKeepsTheMicrophonesHintInEnglish()
    {
        var session = Session();
        TeleportToNpc(session, "guide");
        _ = session.OpenTalk("guide");
        FinishIntroduction(session);

        _ = session.Say("¿dónde está el árbol?");
        _ = session.Say("¿dónde está la piedra?");
        Assert.True(session.ButtonEnglishUp(SpeechButtonKeys.Type)); // two typed lines
        _ = session.Say("¿qué es esto?");

        Assert.False(session.ButtonEnglishUp(SpeechButtonKeys.Type));
        Assert.True(session.ButtonEnglishUp(SpeechButtonKeys.Hold)); // nothing was spoken
    }

    [Fact]
    public void TheEnglishOnTheButtonsGatesNothingEveryButtonIsInTheLayoutAndInsideThePanelWithAndWithoutIt()
    {
        var session = Session();
        foreach (var width in new[] { 1280, 800 })
        {
            var withEnglish = new DialogueLayout(width, 720, Measure, [], SpeechButtons.For(RouteScene.Shipped.Words.Buttons), typing: false, button => SpeechButtons.TextFor(button, session));
            var without = new DialogueLayout(width, 720, Measure, [], SpeechButtons.For(RouteScene.Shipped.Words.Buttons), typing: false);

            Assert.Equal(without.Buttons.Select(static b => b.Action), withEnglish.Buttons.Select(static b => b.Action)); // the same five actions
            Assert.All(withEnglish.Buttons, b =>
            {
                Assert.True(b.Box.X >= withEnglish.Panel.X && b.Box.Right <= withEnglish.Panel.Right, $"{b.Action} is off the panel at {width}");
                Assert.Equal(b.Action, withEnglish.ActionAt(b.Box.X + 1, b.Box.Y + 1)); // a click on it presses it
            });
        }
    }

    [Fact]
    public void ARowOfButtonsTooWideForThePanelWrapsToASecondRowAboveInsteadOfRunningOffIt()
    {
        var wide = new DialogueLayout(800, 720, static t => t.Length * 14f, [], SpeechButtons.For(RouteScene.Shipped.Words.Buttons), typing: false, static b => b.Text + " (a long English gloss)");

        Assert.True(wide.Buttons.Select(static b => b.Box.Y).Distinct().Count() >= 2);
        Assert.All(wide.Buttons, b => Assert.True(b.Box.Right <= wide.Panel.Right));
        Assert.True(wide.Panel.Y < wide.Buttons.Min(static b => b.Box.Y)); // the heard line and the conversation stay above the buttons
    }

    // ---- The panel shows nothing of the guide's ordinary reply for a turn the lesson took.

    [Fact]
    public void ATurnTheLessonTookAddsNoGuideReplyToThePanelAndAnOrdinaryTurnDoes()
    {
        var session = Session();
        TeleportToNpc(session, "guide");
        var dialogue = new DialogueModel(new InputFocus(), session.OpeningLine, session.Data, session.Phrases, session.Locale);
        dialogue.Open(session.OpenTalk("guide"), "Guía");
        _ = session.Lessons.Continue();
        _ = session.Lessons.Continue();
        Assert.Equal("h3-say-hello", session.Lessons.Current!.Id);
        var before = dialogue.Lines.Count(static l => l.Speaker == DialogueSpeaker.Guide);
        _ = dialogue.Entry.Insert("hola");

        var turn = dialogue.Submit(line => session.Say(line))!;

        Assert.True(turn.LessonHandled);
        Assert.NotEmpty(turn.Replies);
        Assert.Equal(before, dialogue.Lines.Count(static l => l.Speaker == DialogueSpeaker.Guide)); // her reply is not on the panel

        var ordinary = RouteScene.NewSession(TestGame.Bundle, TestGame.Nouns, CreditRules.FullTyped); // no lesson: the same words get her reply
        TeleportToNpc(ordinary, "guide");
        var panel = new DialogueModel(new InputFocus(), ordinary.OpeningLine, ordinary.Data, ordinary.Phrases, ordinary.Locale);
        panel.Open(ordinary.OpenTalk("guide"), "Guía");
        var ordinaryBefore = panel.Lines.Count(static l => l.Speaker == DialogueSpeaker.Guide);
        _ = panel.Entry.Insert("hola");
        _ = panel.Submit(line => ordinary.Say(line));
        Assert.True(panel.Lines.Count(static l => l.Speaker == DialogueSpeaker.Guide) > ordinaryBefore);
    }

    // ---- The launch flag of the lesson run.

    [Fact]
    public void TheLessonRunFlagIsAScriptStepAndNeedsALessonId()
    {
        Assert.True(LaunchOptions.TryParse(["--seed", "42", "--lesson-run", "first-words", "--screenshot", "/tmp/x.png", "--frames", "5"], out var options, out var error), error);

        var step = Assert.Single(options.Script);
        Assert.Equal((ScriptStepKind.LessonRun, "first-words"), (step.Kind, step.Value));
        Assert.False(LaunchOptions.TryParse(["--lesson-run", "  ", "--screenshot", "/tmp/x.png"], out _, out var missing));
        Assert.Contains("--lesson-run needs the id of a lesson", missing, StringComparison.Ordinal);
        Assert.Contains("--lesson-run", LaunchOptions.Usage, StringComparison.Ordinal);
    }

    private static void FinishIntroduction(VoxelSession session)
    {
        var runner = session.Lessons;
        while (runner.Active is not null)
        {
            if (runner.CurrentCheck is { } check)
            {
                Assert.True(session.Say(check.Answers[0]).AnswerAccepted);
            }

            Assert.True(runner.Skip() || runner.Continue());
        }
    }

    // ---- The recap ends on the journal.

    [Fact]
    public void WhenTheRecapEndsTheLessonFrontendAsksTheGameToOpenTheJournalOnThePhrasesPage()
    {
        var session = Session();
        TeleportToNpc(session, "guide");
        var dialogue = new DialogueModel(new InputFocus(), session.OpeningLine, session.Data, session.Phrases, session.Locale);
        dialogue.Open(session.OpenTalk("guide"), "Guía");
        var opened = 0;
        var lesson = new LessonFrontend(session, dialogue, static _ => { }) { OnRecapDone = () => opened++ };
        while (session.Lessons.Current is { Type: not LessonStepType.Recap })
        {
            _ = session.Lessons.Skip();
        }

        while (session.Lessons.CurrentCheck is { } check)
        {
            Assert.False(lesson.Handles(LessonKey.K));
            Assert.False(lesson.Handles(LessonKey.Enter));
            Assert.False(lesson.PressKey(LessonKey.D1 + check.Correct));
            Assert.True(session.Say(check.Answers[0]).AnswerAccepted);
            Assert.True(lesson.PressKey(LessonKey.Enter));
        }

        Assert.Equal(0, opened);
        Assert.True(lesson.Perform(LessonAction.Continue));

        Assert.Equal(1, opened);
        Assert.Equal(LessonStatus.Completed, session.Lessons.StatusOf("first-words"));
    }
}
