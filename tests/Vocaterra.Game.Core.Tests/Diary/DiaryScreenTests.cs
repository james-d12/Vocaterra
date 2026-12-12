using Vocaterra.Game.Core.Diary;
using Vocaterra.Game.Core.Event;
using Vocaterra.Game.Core.Input;
using Vocaterra.Game.Core.Items;
using Vocaterra.Game.Core.Tests.TestSupport;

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
    public void GivenANewGame_When_TheBagIsRead_Then_TheDiaryIsThereBesideTheBook()
    {
        var session = TestGame.NewSession();

        Assert.Equal(1, session.Simulation.Inventory.Count(ItemId.Book));
        Assert.Equal(1, session.Simulation.Inventory.Count(ItemId.Diary));
        Assert.Equal("diary", session.Data.Items.Get(ItemId.Diary).Name);
        Assert.Equal("diario", session.Nouns.ForItem(ItemId.Diary)?.Lemma);
    }

    [Fact]
    public void GivenTheDiaryItemSelected_When_TheRightButtonIsClicked_Then_ItIsUsedOnlyWithTheMouseCaptured()
    {
        var diary = new ItemStack(ItemId.Diary, 1);
        var click = new TestInputFrame { RightDown = true };

        Assert.True(DiaryItemUse.Applies(click, captured: true, diaryOpen: false, diary));
        Assert.False(DiaryItemUse.Applies(click, captured: false, diaryOpen: false, diary));
        Assert.False(DiaryItemUse.Applies(click, captured: true, diaryOpen: true, diary));
        Assert.False(DiaryItemUse.Applies(click, captured: true, diaryOpen: false, new ItemStack(ItemId.Book, 1)));
        Assert.False(DiaryItemUse.Applies(new TestInputFrame { RightDown = true, PreviousRightDown = true }, captured: true, diaryOpen: false, diary)); // a held button is no click
    }

    [Fact]
    public void GivenTheDiaryKey_When_ItIsPressedInTheWorld_Then_TheOpenDiaryCommandRuns()
    {
        var ran = new List<string>();
        IGameCommand Named(string name) => new DelegateCommand(() => ran.Add(name));
        var commands = new GameCommands(Named("ToggleView"), Named("Save"), Named("CycleTextSize"), Named("EndPlaytest"), Named("ToggleDebug"), Named("Listen"), Named("TypeTo"), Named("TalkTo"),
            Named("NextTip"), Named("OpenBook"), Named("OpenCrafting"), Named("OpenInventory"), Named("OpenMenu"), OpenDiary: Named("OpenDiary"));

        Assert.True(KeyBindings.World(commands, static () => false, static () => false).RunFirst(TestInputFrame.Pressing(InputKeys.Of("diary"))));

        Assert.Equal(["OpenDiary"], ran);
        Assert.Equal(GameKey.U, InputKeys.Of("diary"));
        Assert.Single(ControlTable.All, static entry => entry.Keys.Contains(GameKey.U) && entry.Group != ControlGroup.Station); // no other control takes the key
    }

    [Fact]
    public void GivenTheDiary_When_ItIsOpened_Then_ItTakesTheKeyboardUntilEscOrItsKeyCloses()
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
        screen.HandleInput(TestInputFrame.Pressing(InputKeys.Of("diary")));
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
}
