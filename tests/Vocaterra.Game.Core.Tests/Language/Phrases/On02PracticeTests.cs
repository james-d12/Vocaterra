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

/// <summary>Journal controls, compatibility with stored practice history and the shared learning record.</summary>
public sealed class On02PracticeTests
{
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

    [Theory]
    [InlineData(BookPage.Phrases)]
    [InlineData(BookPage.Said)]
    public void OldPracticeEntriesRemainReadableAndNoPhraseKeyOpensAnAnswerBox(BookPage page)
    {
        var session = TestGame.NewSession();
        _ = session.PractisePhrase("pedir-agua", "Quiero agua, por favor.", assisted: true);
        var loaded = SaveGame.Load(SaveGame.Save(session), TestGame.Data, TestGame.Route, credit: CreditRules.FullTyped, bumpSession: false);
        var (book, screen) = OpenBook(loaded);
        book.Show(page, animate: false);
        var lines = BookPages.ListFor(loaded, page, BookRecordings.None);
        if (page == BookPage.Said)
        {
            Assert.Contains(lines, line => line.Kind == BookLineKind.Section && line.Text.Contains(loaded.Locale.Ui("bookSaidPractice"), StringComparison.Ordinal));
        }
        var entries = lines.Where(static l => l.Kind == BookLineKind.Entry).ToList();
        var index = entries.FindIndex(static l => l.PhraseId == "pedir-agua");
        Assert.True(index >= 0);
        Assert.Contains("Quiero agua", entries[index].Text, StringComparison.Ordinal);
        book.SelectRow(index);

        screen.HandleInput(TestInputFrame.Pressing(GameKey.P));
        screen.HandleInput(TestInputFrame.Pressing(GameKey.F4));
        Assert.False(screen.TakesText);
        Assert.Equal(page, book.Page);
        screen.HandleInput(TestInputFrame.Pressing(GameKey.F));
        Assert.True(loaded.IsFavouritePhrase("pedir-agua"));
        Assert.Equal(InputPlace.Practice, Assert.Single(loaded.Learner.History).Place);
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
