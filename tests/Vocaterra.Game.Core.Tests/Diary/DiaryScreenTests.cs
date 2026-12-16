using Vocaterra.Game.Core.Diary;
using Vocaterra.Game.Core.Event;
using Vocaterra.Game.Core.Input;
using Vocaterra.Game.Core.Language.Book;
using Vocaterra.Game.Core.Language.Speech;
using Vocaterra.Game.Core.Mathematics;
using Vocaterra.Game.Core.Save;
using Vocaterra.Game.Core.Sound;
using Vocaterra.Game.Core.Tests.TestSupport;
using Vocaterra.Game.Core.Tip;
using Vocaterra.Nlp.Core.Audio;

namespace Vocaterra.Game.Core.Tests.Diary;

/// <summary>The diary item and screen (DY01): the item at a new game, its right-button use, its key, the keyboard it takes, when it stays shut, and the left page's lines.</summary>
public sealed class DiaryScreenTests
{
    private static (DiaryScreen Screen, DiaryModel Model, InputFocus Focus, bool[] Blocked) Make()
    {
        var model = new DiaryModel();
        var focus = new InputFocus();
        var blocked = new[] { false };
        return (new DiaryScreen(model, focus, () => blocked[0], pageLines: 3), model, focus, blocked);
    }

    [Fact]
    public void GivenANewGame_When_TheBagIsRead_Then_NoBookOrDiaryItemsAreInTheCatalogueOrBag()
    {
        var session = TestGame.NewSession();

        Assert.Null(session.Data.Items.Find("book"));
        Assert.Null(session.Data.Items.Find("diary"));
        Assert.All(session.Simulation.Inventory.Slots, static slot => Assert.True(slot.IsEmpty));
        Assert.Equal("libro", session.Nouns.ForLemma("libro")?.Lemma);
        Assert.Equal("diario", session.Nouns.ForLemma("diario")?.Lemma);
    }

    [Fact]
    public void GivenTheJournalKey_When_ItIsPressedInTheWorld_Then_TheOpenBookCommandRuns()
    {
        var ran = new List<string>();
        IGameCommand Named(string name) => new DelegateCommand(() => ran.Add(name));
        var commands = new GameCommands(Named("ToggleView"), Named("Save"), Named("CycleTextSize"), Named("EndPlaytest"), Named("ToggleDebug"), Named("Listen"), Named("TypeTo"), Named("TalkTo"),
            Named("NextTip"), Named("OpenBook"), Named("OpenCrafting"), Named("OpenInventory"), Named("OpenMenu"));

        Assert.True(KeyBindings.World(commands, static () => false, static () => false).RunFirst(TestInputFrame.Pressing(InputKeys.Of("book"))));

        Assert.Equal(["OpenBook"], ran);
        Assert.Equal(GameKey.J, InputKeys.Of("book"));
        Assert.DoesNotContain(ControlTable.All, static entry => entry.Id == "diary");
    }

    [Fact]
    public void GivenTheDiary_When_ItIsOpened_Then_ItTakesTheKeyboardUntilEscOrBookKeyCloses()
    {
        var (screen, model, focus, _) = Make();

        Assert.True(screen.Open());
        Assert.True(screen.IsOpen);
        Assert.True(screen.FreesMouse);
        Assert.True(focus.DiaryOpen);

        screen.HandleInput(TestInputFrame.Pressing(GameKey.Escape));
        Assert.False(model.IsOpen);
        Assert.False(focus.DiaryOpen);

        Assert.True(screen.Open());
        screen.HandleInput(TestInputFrame.Pressing(InputKeys.Of("book")));
        Assert.False(screen.IsOpen);
    }

    [Fact]
    public void GivenALessonStepOrAConversation_When_TheDiaryIsAsked_Then_ItStaysShut()
    {
        var (screen, _, focus, blocked) = Make();

        blocked[0] = true;
        Assert.False(screen.Open());
        blocked[0] = false;
        focus.TextEntryActive = true;
        Assert.False(screen.Open());
        Assert.False(screen.IsOpen);

        focus.TextEntryActive = false;
        Assert.True(screen.Open());
        blocked[0] = true;
        Assert.True(screen.Open()); // already open: nothing changes
        Assert.True(screen.Open(force: true));
    }

    [Fact]
    public void GivenAScriptedRun_When_TheDiaryIsForced_Then_ItOpensWhateverHoldsTheKeyboard()
    {
        var (screen, _, focus, blocked) = Make();
        blocked[0] = true;
        focus.TextEntryActive = true;

        Assert.True(screen.Open(force: true));
    }

    [Fact]
    public void GivenALongPage_When_ItIsScrolled_Then_TheOffsetStaysOnTheList()
    {
        var (screen, model, _, _) = Make();
        _ = screen.Open();

        screen.HandleInput(TestInputFrame.Pressing(GameKey.PageDown));
        Assert.Equal(3, model.Offset);
        screen.HandleInput(TestInputFrame.Pressing(GameKey.Up));
        Assert.Equal(2, model.Offset);
        screen.HandleInput(TestInputFrame.Pressing(GameKey.PageUp));
        screen.HandleInput(TestInputFrame.Pressing(GameKey.PageUp));
        Assert.Equal(0, model.Offset);

        model.Scroll(50);
        model.ClampTo(count: 10, visible: 4);
        Assert.Equal(6, model.Offset);
        model.ClampTo(count: 2, visible: 4);
        Assert.Equal(0, model.Offset);
    }

    [Fact]
    public void GivenTodaysEntries_When_TheLeftPageIsBuilt_Then_ItListsOneLinePerKindInEnglishWithCounts()
    {
        var session = TestGame.NewSession();
        session.LogEvent(new WorldEvent(1, 1, WorldEvents.MealEaten, null, "pan"));
        session.LogEvent(new WorldEvent(2, 1, WorldEvents.MealEaten, null, "pan"));
        session.LogEvent(new WorldEvent(3, 1, WorldEvents.MealEaten, null, "fruta"));
        session.LogEvent(new WorldEvent(4, 1, WorldEvents.ItemCrafted, null, "antorcha"));
        session.LogEvent(new WorldEvent(5, 1, WorldEvents.TalkOpened, "guide", null));

        var lines = DiaryLines.Of(session.Diary.Today, session.Locale, npc => session.Data.Npcs.CalledOf(npc), lesson => lesson);

        Assert.Equal("Ate: pan ×2, fruta", lines[0]);
        Assert.Equal("Made: antorcha", lines[1]);
        Assert.StartsWith("Talked with: ", lines[2], StringComparison.Ordinal);
        Assert.Equal(3, lines.Count);
        Assert.Empty(DiaryLines.Of([], session.Locale, static npc => npc, static lesson => lesson));
    }

    [Fact]
    public void GivenTheUnifiedJournal_When_TurningToDiaryTab_Then_QuestionsActivateAndTypingStaysInsideTheDiary()
    {
        var session = TestGame.NewSession();
        var bookModel = new BookModel();
        var diaryModel = new DiaryModel();
        var focus = new InputFocus();
        var mixer = new SoundMixer(new NullSoundOutput(), new SoundVolumes(), new PresentationRng(1));
        var voice = new NpcVoice(Path.GetTempPath(), new SpeechIndex([]), new SilentOutput(), muted: true, static _ => { });
        var sound = new SoundFrontend(mixer, new SoundEventMapper());
        var controls = new BookSpeechControls(bookModel, new BookSpeaker(voice, mixer), session, new BookRecordings([], session.Phrases));
        var diaryScreen = new DiaryScreen(diaryModel, focus, static () => false, session: session);
        var bookScreen = new BookScreen(bookModel, controls, focus, session, null, null, 0, scripted: false, new ToastQueue(), sound, static () => new BookGeometry(1280, 720), static () => { }, static _ => { }, diaryScreen);

        bookScreen.Open();
        Assert.Equal(BookPage.Nouns, bookModel.Page);
        Assert.False(diaryModel.IsOpen);

        // Turning left wraps through Objectives before activating Diary questions.
        bookScreen.HandleInput(TestInputFrame.Pressing(GameKey.Left));
        Assert.Equal(BookPage.Objectives, bookModel.Page);
        Assert.False(diaryModel.IsOpen);
        bookScreen.HandleInput(TestInputFrame.Pressing(GameKey.Left));
        Assert.Equal(BookPage.Diary, bookModel.Page);
        Assert.True(diaryModel.IsOpen);
        Assert.NotNull(diaryModel.CurrentQuestion);

        // Press W to type: Esc stops typing without closing the journal, and typing 'j' does not close it.
        bookScreen.HandleInput(TestInputFrame.Pressing(GameKey.W));
        Assert.True(bookScreen.TakesText);
        bookScreen.Type('j', alt: false);
        Assert.Equal("j", diaryModel.Entry.Text);
        bookScreen.HandleInput(TestInputFrame.Pressing(GameKey.Escape));
        Assert.False(bookScreen.TakesText);
        Assert.True(bookScreen.IsOpen);

        // Turning away from Diary deactivates it; Esc closes the whole journal.
        bookScreen.HandleInput(TestInputFrame.Pressing(GameKey.Right));
        Assert.Equal(BookPage.Objectives, bookModel.Page);
        Assert.False(diaryModel.IsOpen);
        bookScreen.HandleInput(TestInputFrame.Pressing(GameKey.Right));
        Assert.Equal(BookPage.Nouns, bookModel.Page);
        bookScreen.HandleInput(TestInputFrame.Pressing(GameKey.Escape));
        Assert.False(bookScreen.IsOpen);
    }

    private sealed class SilentOutput : IAudioOutput
    {
        public bool Available => false;

        public bool IsPlaying => false;

        public bool Start(AudioBuffer clip) => false;

        public void Stop()
        {
        }

        public void Dispose()
        {
        }
    }
}
