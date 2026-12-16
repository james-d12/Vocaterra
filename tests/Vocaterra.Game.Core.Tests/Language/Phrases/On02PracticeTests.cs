using Vocaterra.Game.Core.Input;
using Vocaterra.Game.Core.Items;
using Vocaterra.Game.Core.Language.Book;
using Vocaterra.Game.Core.Language.Learner;
using Vocaterra.Game.Core.Language.Speech;
using Vocaterra.Game.Core.Language.Words;
using Vocaterra.Game.Core.Mathematics;
using Vocaterra.Game.Core.Npc;
using Vocaterra.Game.Core.Save;
using Vocaterra.Game.Core.Session;
using Vocaterra.Game.Core.Sound;
using Vocaterra.Game.Core.Tests.TestSupport;
using Vocaterra.Game.Core.Tip;

namespace Vocaterra.Game.Core.Tests.Language.Phrases;

/// <summary>
/// ON02 acceptance checks: decoupled direct journal practice, one learning history without duplicate credit,
/// zero world/coin/item/quest side effects when practising an order, no speaking credit from replay or favourites,
/// distinct assisted vs independent tracking, returning to the same journal entry, and removal of Luna warm-up / Review now trip.
/// </summary>
public sealed class On02PracticeTests
{
    [Fact]
    public void ConversationPracticeReturnsToTheSameOpenTurnAndRecordsAnAssistedAttempt()
    {
        var session = TestGame.NewSession();
        var book = new BookModel();
        var focus = new InputFocus();
        var sound = new SoundFrontend(new SoundMixer(new NullSoundOutput(), new SoundVolumes(), new PresentationRng(1)), new SoundEventMapper());
        var speaker = new BookSpeaker(new NpcVoice(Path.Combine(GameBundle.ResolveDirectory(), "speech"), new SpeechIndex([]), new FakeOutput(), true, static _ => { }), sound.Mixer);
        var controls = new BookSpeechControls(book, speaker, session, BookRecordings.None);
        var screen = new BookScreen(book, controls, focus, session, null, null, 0, false, new ToastQueue(), sound, static () => new BookGeometry(1280, 720), static () => { }, static _ => { });

        Stage.TeleportToNpc(session, NpcService.ShopkeeperAgent);
        _ = session.OpenTalk(NpcService.ShopkeeperAgent);
        var prompt = session.Support.Prompt;
        var history = session.Conversation.Records.Count;
        Assert.True(screen.StartConversationPractice("pedir-agua"));
        Assert.True(book.Practice.IsActive);
        Assert.True(session.TalkOpen);
        foreach (var ch in "Quiero agua, por favor.")
        {
            screen.Type(ch, alt: false);
        }

        Assert.True(screen.SubmitPracticeAttempt() is { Understood: true, Assisted: true });
        screen.ClosePractice();
        Assert.False(book.IsOpen);
        Assert.True(focus.TextEntryActive);
        Assert.True(session.TalkOpen);
        Assert.Equal(NpcService.ShopkeeperAgent, session.CurrentNpc);
        Assert.Equal(prompt, session.Support.Prompt);
        Assert.Equal(history, session.Conversation.Records.Count);
    }

    [Fact]
    public void PractisingAwayFromLunaSharesOneLearningHistoryRespectsSpacingAndLeavesNoWarmupOrObjective()
    {
        var session = TestGame.NewSession();
        // Away from Luna: do not open talk with guide.
        var coinsBefore = session.Simulation.Inventory.Count(ItemId.Coin);
        var waterBefore = session.Simulation.Inventory.Count(ItemId.Bottle);
        var objectivesBefore = session.Objectives.Select(static o => o.Progress).ToArray();

        // Practise "pedir-agua" independently in the journal.
        var outcome = session.PractisePhrase("pedir-agua", "Quiero agua, por favor.", assisted: false);
        Assert.True(outcome.Understood);
        Assert.False(outcome.Assisted);

        // Must never spend coins, transfer items, advance objectives, or open a live NPC turn.
        Assert.Equal(coinsBefore, session.Simulation.Inventory.Count(ItemId.Coin));
        Assert.Equal(waterBefore, session.Simulation.Inventory.Count(ItemId.Bottle));
        Assert.Equal(objectivesBefore, session.Objectives.Select(static o => o.Progress).ToArray());
        Assert.False(session.TalkOpen);

        // One learning history: LearnerRecord + PhraseProgress updated once.
        var entry = Assert.Single(session.Learner.History);
        Assert.Equal(InputPlace.Practice, entry.Place);
        Assert.Equal("pedir-agua", entry.Unit);
        var recordAfterPractice = session.PhraseProgress.RecordOf("pedir-agua");
        Assert.Equal(1, recordAfterPractice.CreditedUses);
        Assert.True(recordAfterPractice.Unaided > 0);
        Assert.Equal(0, recordAfterPractice.Supported);

        // Immediately use the same phrase in a real conversation at the shopkeeper (within the 10-minute spacing gap):
        // no duplicate rung credit is awarded because PhraseProgress spacing rules are respected.
        Stage.TeleportToNpc(session, NpcService.ShopkeeperAgent);
        _ = session.OpenTalk(NpcService.ShopkeeperAgent);
        _ = session.Say("Quiero agua, por favor.");
        var recordAfterTalk = session.PhraseProgress.RecordOf("pedir-agua");
        Assert.Equal(1, recordAfterTalk.CreditedUses); // spacing gap prevented duplicate credit
        Assert.Equal(2, session.Learner.History.Count); // single unified learning history
    }

    [Fact]
    public void AssistedAndIndependentAttemptsStayDistinctAndFavouritesEarnNoCredit()
    {
        var session = TestGame.NewSession();

        // Favourite toggling earns zero speaking credit and persists through save/load.
        Assert.True(session.ToggleFavouritePhrase("donde-esta-la-herreria"));
        Assert.True(session.IsFavouritePhrase("donde-esta-la-herreria"));
        var favRecord = session.PhraseProgress.RecordOf("donde-esta-la-herreria");
        Assert.Equal((0, 0, 0), (favRecord.Supported, favRecord.Unaided, favRecord.CreditedUses));
        Assert.Empty(session.Learner.History);

        var saved = SaveGame.Save(session);
        var loaded = SaveGame.Load(saved, TestGame.Data, TestGame.Route, credit: CreditRules.FullTyped, bumpSession: false);
        Assert.True(loaded.IsFavouritePhrase("donde-esta-la-herreria"));

        // Assisted attempt increments Supported, not Unaided.
        var assisted = session.PractisePhrase("donde-esta-la-herreria", "¿Dónde está la herrería?", assisted: true);
        Assert.True(assisted.Understood);
        Assert.True(assisted.Assisted);
        var rec1 = session.PhraseProgress.RecordOf("donde-esta-la-herreria");
        Assert.True(rec1.Supported > 0);
        Assert.Equal(0, rec1.Unaided);

        // After spacing gap, independent attempt increments Unaided.
        session.SkipTime(11 * 60);
        var independent = session.PractisePhrase("donde-esta-la-herreria", "¿Dónde está la herrería?", assisted: false);
        Assert.True(independent.Understood);
        Assert.False(independent.Assisted);
        var rec2 = session.PhraseProgress.RecordOf("donde-esta-la-herreria");
        Assert.True(rec2.Supported > 0);
        Assert.True(rec2.Unaided > 0);
        Assert.Equal(2, rec2.CreditedUses);
    }

    [Fact]
    public void AnotherPlaceWithTheSameIntentDoesNotEarnCreditForTheTarget()
    {
        var session = TestGame.NewSession();
        var attempt = session.PractisePhrase("donde-esta-la-herreria", "¿Dónde está la panadería?", assisted: false);

        Assert.False(attempt.Understood);
        Assert.Equal(0, session.PhraseProgress.RecordOf("donde-esta-la-herreria").CreditedUses);
    }

    [Fact]
    public void ThePracticeWorkerRecordsOneIsolatedAttemptWithoutOpeningTalk()
    {
        var session = TestGame.NewSession();
        using var worker = session.StartWorker(loadSpeech: false);
        _ = session.SubmitPractice("pedir-agua", true, TurnSource.Typed, "Quiero agua, por favor.");
        var deadline = HangGuard.DeadlineAfter(10000);
        while (true)
        {
            var batch = session.Collect();
            if (batch.Count > 0)
            {
                Assert.True(Assert.Single(batch).Practice is { Understood: true, Assisted: true });
                break;
            }

            Assert.False(HangGuard.Passed(deadline), HangGuard.Hung("The worker did not finish the journal attempt", 10000));
            Thread.Sleep(5);
        }

        Assert.Equal(InputPlace.Practice, Assert.Single(session.Learner.History).Place);
        Assert.False(session.TalkOpen);
        Assert.Empty(session.Collect());
    }

    private static (BookModel, BookScreen) OpenBook(VoxelSession session)
    {
        var book = new BookModel();
        var focus = new InputFocus();
        var sound = new SoundFrontend(new SoundMixer(new NullSoundOutput(), new SoundVolumes(), new PresentationRng(1)), new SoundEventMapper());
        var speaker = new BookSpeaker(new NpcVoice(Path.Combine(GameBundle.ResolveDirectory(), "speech"), new SpeechIndex([]), new FakeOutput(), true, static _ => { }), sound.Mixer);
        var controls = new BookSpeechControls(book, speaker, session, BookRecordings.None);
        var screen = new BookScreen(book, controls, focus, session, null, null, 0, false, new ToastQueue(), sound, static () => new BookGeometry(1280, 720), static () => { }, static _ => { });

        screen.Open();
        return (book, screen);
    }

    [Fact]
    public void TheFarewellShortcutOpensTheDisplayedPhraseWithoutTypingJOrChangingHistory()
    {
        var session = OpeningRun.Play().Session;
        Stage.TeleportToNpc(session, "innkeeper");
        _ = session.OpenTalk("innkeeper");
        _ = session.Say("me llamo Sam");
        _ = session.Say("sí");
        session.EndTalk();
        var ending = new SessionEnding();
        Assert.True(ending.Update(session, 100));
        Assert.NotNull(ending.Highlight);
        var (book, screen) = OpenBook(session);
        screen.Close();
        var swallow = new OpenKeySwallow();
        var before = session.Learner.History.Count;

        screen.OpenFromWorld(ending, 101, swallow);

        Assert.False(ending.Visible(101));
        Assert.True(swallow.Take('j'));
        Assert.False(swallow.Take('j'));
        Assert.Equal(BookPage.Phrases, book.Page);
        Assert.True(book.Practice.IsActive);
        Assert.Equal(ending.Highlight.Phrase.Id, book.Practice.PhraseId);
        Assert.True(book.Practice.Assisted);
        Assert.Empty(book.Practice.Entry.Text);
        Assert.Equal(before, session.Learner.History.Count);
    }

    [Fact]
    public void TheLessonFilterCyclesThroughAllLessonsAndEachRecordedLesson()
    {
        var session = TestGame.NewSession();
        var (book, screen) = OpenBook(session);
        session.Learner.Append(new InputEntry(session.Learner.NextId, session.Day, session.StoredTime.UnixSeconds,
            InputSource.Typed, "Hola.", null, "guide", InputPlace.Lesson, "first-words/h1-hello", "greet", true, false, [], []));
        book.Show(BookPage.Said, animate: false);
        book.FilterHits = [("said-lesson", new BookRect(200, 200, 80, 30))];
        var click = new TestInputFrame { LeftDown = true, PointerX = 210, PointerY = 215 };

        screen.HandleMouse(click);
        Assert.Equal("*", book.Filters.SaidLesson);
        screen.HandleMouse(click);
        Assert.Equal("first-words", book.Filters.SaidLesson);
        screen.HandleMouse(click);
        Assert.Null(book.Filters.SaidLesson);
    }

    [Fact]
    public void DirectJournalPracticeReturnsToTheExactSameEntryAfterClosing()
    {
        var (book, screen) = OpenBook(TestGame.NewSession());
        book.Show(BookPage.Phrases, animate: false);
        book.SelectRow(3);
        book.Scroll(2);

        var expectedOffset = book.Offset;
        Assert.True(screen.StartPractice("pedir-agua"));
        Assert.True(book.Practice.IsActive);
        Assert.True(screen.TakesText);
        screen.HandleInput(TestInputFrame.Pressing(GameKey.F4));
        Assert.False(book.Practice.Listening);
        Assert.NotNull(book.Practice.Notice);

        foreach (var ch in "Quiero agua, por favor.")
        {
            screen.Type(ch, alt: false);
        }

        var outcome = screen.SubmitPracticeAttempt();
        Assert.NotNull(outcome);
        Assert.True(outcome.Understood);

        screen.ClosePractice();
        Assert.False(book.Practice.IsActive);
        Assert.True(book.IsOpen); // book stays open!
        Assert.Equal(BookPage.Phrases, book.Page);
        Assert.Equal(expectedOffset, book.Offset);
        Assert.Equal(3, book.SelectedIndex(100));
    }

    [Theory]
    [InlineData(BookPage.Phrases)]
    [InlineData(BookPage.Said)]
    public void PracticeFollowsTheOriginalEntryWhenTheListChanges(BookPage page)
    {
        var session = TestGame.NewSession();
        var (book, screen) = OpenBook(session);
        if (page == BookPage.Said)
        {
            _ = session.PractisePhrase("pedir-agua", "Quiero agua, por favor.", assisted: false);
        }
        else
        {
            book.Filters.Familiarity = PhraseFamiliarityFilter.NotMet;
        }

        book.Show(page, animate: false);
        List<BookLine> Rows() => BookPages.ListFor(session, page, BookRecordings.None, book.Filters)
            .Where(static line => line.Kind == BookLineKind.Entry).ToList();
        var original = Rows();
        var index = original.FindIndex(static line => line.PhraseId == "pedir-agua");
        Assert.True(index >= 0);
        book.SelectRow(index);
        Assert.True(screen.StartPractice("pedir-agua"));
        book.Practice.Entry.Replace("Quiero agua, por favor.");
        Assert.True(screen.SubmitPracticeAttempt()!.Understood);

        screen.ClosePractice();

        var after = Rows();
        var selected = after[book.SelectedIndex(after.Count)];
        Assert.Equal(original[index].InputId, selected.InputId);
        Assert.Equal("pedir-agua", selected.PhraseId);
    }

    [Fact]
    public void LunaNeverOffersWarmupDeckAndPhrasesPageHasNoReviewNowTripRow()
    {
        var session = TestGame.NewSession();
        _ = session.PractisePhrase("pedir-agua", "Quiero agua, por favor.", assisted: true);
        session.SkipTime(3600);

        Stage.TeleportToNpc(session, NpcService.GuideAgent);
        _ = session.OpenTalk(NpcService.GuideAgent);

        var phraseLines = BookPages.ListFor(session, BookPage.Phrases, BookRecordings.None);
        Assert.DoesNotContain(phraseLines, static l => l.Practise is not null);
    }

    private sealed class FakeOutput : IAudioOutput
    {
        public bool Available => true;
        public bool IsPlaying => false;
        public bool Start(Nlp.Core.Audio.AudioBuffer clip) => true;
        public void Stop() { }
        public void Dispose() { }
    }
}
