using Vocaterra.Game.Core.Diary;
using Vocaterra.Game.Core.Event;
using Vocaterra.Game.Core.Language.Words;
using Vocaterra.Game.Core.Save;
using Vocaterra.Game.Core.Session;
using Vocaterra.Game.Core.Tests.TestSupport;

namespace Vocaterra.Game.Core.Tests.Diary;

/// <summary>The diary's day log (DY01): what is kept per day, the roll-over at a sleep, today and yesterday in full and nothing older, and the save.</summary>
public sealed class DayLogTests
{
    private static void Do(VoxelSession session, string name, string? npc, string? detail) => session.LogEvent(new WorldEvent(session.CurrentTick, session.StoredTime.UnixSeconds, name, npc, detail));

    private static void Sleep(VoxelSession session) => SaveGame.Sleep(session, SaveGame.Capture(session));

    private static VoxelSession Reload(VoxelSession session) =>
        SaveGame.Load(SaveGame.Serialize(SaveGame.Capture(session)), TestGame.Data, TestGame.Route, credit: CreditRules.FullTyped, bumpSession: false);

    private static IEnumerable<(int Day, DiaryEntry Entry)> Flat(DayLog log) => log.Capture().SelectMany(static day => day.Entries.Select(entry => (day.Day, entry)));

    [Fact]
    public void GivenTheEventsTheDiaryAsksAbout_When_TheyAreLogged_Then_TodayHoldsEachWithItsNounAndCount()
    {
        var session = TestGame.NewSession();
        Do(session, WorldEvents.MealEaten, null, "pan");
        Do(session, WorldEvents.MealEaten, null, "pan");
        Do(session, WorldEvents.MealEaten, null, "fruta");
        Do(session, WorldEvents.ItemCrafted, null, "antorcha");
        Do(session, WorldEvents.BushPlanted, null, "fruta");
        Do(session, WorldEvents.ProcedureDone, "baker", "bake-bread");
        Do(session, WorldEvents.OrderAccepted, "mayor", "wood-order, offer");
        Do(session, WorldEvents.OrderDelivered, "mayor", "wood-order");
        Do(session, WorldEvents.TalkOpened, "guide", null);
        Do(session, WorldEvents.TalkOpened, "guide", "key_words"); // not a second conversation
        Do(session, WorldEvents.TalkOpened, "guide", "host_turn");
        session.LogEvent(new LessonEvent(session.CurrentTick, session.StoredTime.UnixSeconds, LessonEventKind.LessonCompleted, "first-words", 0, string.Empty, string.Empty));
        Do(session, WorldEvents.TipShown, null, "look"); // not tracked

        var today = session.Diary.Today;

        Assert.Contains(new DiaryEntry(WorldEvents.MealEaten, "pan", 2), today);
        Assert.Contains(new DiaryEntry(WorldEvents.MealEaten, "fruta", 1), today);
        Assert.Contains(new DiaryEntry(WorldEvents.ItemCrafted, "antorcha", 1), today);
        Assert.Contains(new DiaryEntry(WorldEvents.BushPlanted, "fruta", 1), today);
        Assert.Contains(new DiaryEntry(WorldEvents.ProcedureDone, "bake-bread", 1), today);
        Assert.Contains(new DiaryEntry(WorldEvents.OrderAccepted, "wood-order", 1), today);
        Assert.Contains(new DiaryEntry(WorldEvents.OrderDelivered, "wood-order", 1), today);
        Assert.Contains(new DiaryEntry(DiaryKinds.Talked, "guide", 2), today);
        Assert.Contains(new DiaryEntry(DiaryKinds.LessonDone, "first-words", 1), today);
        Assert.DoesNotContain(today, static entry => entry.Kind == WorldEvents.TipShown);
        Assert.Empty(session.Diary.Yesterday);
        Assert.Equal(2, session.Diary.CountOf(0, WorldEvents.MealEaten, "pan"));
        Assert.Equal(2, session.Diary.Of(0, WorldEvents.MealEaten).Count);
    }

    [Fact]
    public void GivenADayOfEvents_When_ThePlayerSleeps_Then_TodayIsEmptyAndYesterdayHasThem()
    {
        var session = TestGame.NewSession();
        Do(session, WorldEvents.MealEaten, null, "pan");
        Do(session, WorldEvents.ItemCrafted, null, "antorcha");

        Sleep(session);
        Do(session, WorldEvents.MealEaten, null, "fruta");

        Assert.Equal([new DiaryEntry(WorldEvents.MealEaten, "fruta", 1)], session.Diary.Today);
        Assert.Equal([new DiaryEntry(WorldEvents.MealEaten, "pan", 1), new DiaryEntry(WorldEvents.ItemCrafted, "antorcha", 1)], session.Diary.Yesterday);
        Assert.Equal(1, session.Diary.CountOf(1, WorldEvents.MealEaten, "pan"));
        Assert.Equal(0, session.Diary.CountOf(0, WorldEvents.MealEaten, "pan"));
    }

    [Fact]
    public void GivenThreeDays_When_TheThirdBegins_Then_TheFirstIsDropped()
    {
        var session = TestGame.NewSession();
        Do(session, WorldEvents.MealEaten, null, "pan"); // day 1
        Sleep(session);
        Do(session, WorldEvents.MealEaten, null, "fruta"); // day 2
        Sleep(session);
        Do(session, WorldEvents.MealEaten, null, "manzana"); // day 3

        Assert.Equal(["manzana"], session.Diary.Today.Select(static entry => entry.Noun));
        Assert.Equal(["fruta"], session.Diary.Yesterday.Select(static entry => entry.Noun));
        var saved = session.Diary.Capture();
        Assert.Equal([session.Day - 1, session.Day], saved.Select(static day => day.Day)); // only today and yesterday go in the save
    }

    [Fact]
    public void GivenAnEmptyLog_When_TheGameIsSaved_Then_NoDiaryIsWritten()
    {
        var session = TestGame.NewSession();

        var text = SaveGame.Save(session);

        Assert.DoesNotContain("\"diary\":[", text, StringComparison.Ordinal);
        Assert.Null(SaveGame.Parse(text).Diary);
    }

    [Fact]
    public void GivenADayAndAYesterday_When_TheGameIsSavedAndLoaded_Then_BothComeBack()
    {
        var session = TestGame.NewSession();
        Do(session, WorldEvents.MealEaten, null, "pan");
        Do(session, WorldEvents.MealEaten, null, "pan");
        Sleep(session);
        Do(session, WorldEvents.ItemCrafted, null, "antorcha");
        Do(session, WorldEvents.TalkOpened, "guide", null);

        var text = SaveGame.Save(session);
        var loaded = Reload(session);

        Assert.Contains("\"diary\":[", text, StringComparison.Ordinal);
        Assert.Equal(session.Day, loaded.Day);
        Assert.Equal(session.Diary.Today, loaded.Diary.Today);
        Assert.Equal(session.Diary.Yesterday, loaded.Diary.Yesterday);
        Assert.Equal([new DiaryEntry(WorldEvents.MealEaten, "pan", 2)], loaded.Diary.Yesterday);
        Assert.Equal(Flat(session.Diary), Flat(loaded.Diary)); // and a save of the loaded game says the same
    }

    [Fact]
    public void GivenALoadedGame_When_ThePlayerKeepsPlaying_Then_TheCountsGoOnFromTheSave()
    {
        var session = TestGame.NewSession();
        Do(session, WorldEvents.MealEaten, null, "pan");
        var loaded = Reload(session);

        Do(loaded, WorldEvents.MealEaten, null, "pan");

        Assert.Equal(2, loaded.Diary.CountOf(0, WorldEvents.MealEaten, "pan"));
    }

    [Fact]
    public void GivenASaveOfVersionFourteen_When_ItIsParsed_Then_ItIsRefused()
    {
        var text = SaveGame.Save(TestGame.NewSession()).Replace("\"version\":16,", "\"version\":14,", StringComparison.Ordinal);

        _ = Assert.Throws<SaveException>(() => SaveGame.Parse(text));
        Assert.Equal(16, SaveGame.CurrentVersion);
    }

    [Fact]
    public void GivenMalformedSavedRows_When_TheyAreRestored_Then_TheyAreLeftOut()
    {
        var day = 5;
        var log = new DayLog(() => day);

        log.Restore([new DiaryDaySave(5, [new DiaryEntry("meal_eaten", "pan", 2), new DiaryEntry("", "pan", 1), new DiaryEntry("meal_eaten", "", 1), new DiaryEntry("meal_eaten", "sal", 0)]), new DiaryDaySave(2, [new DiaryEntry("meal_eaten", "old", 1)])]);

        Assert.Equal([new DiaryEntry("meal_eaten", "pan", 2)], log.Today);
        Assert.Empty(log.Yesterday);
        Assert.Equal([5], log.Capture().Select(static saved => saved.Day)); // the day that is older than yesterday goes at the next capture
    }

    [Fact]
    public void GivenEveryTrackedKind_When_ItsLabelIsAsked_Then_TheLocaleHasIt()
    {
        foreach (var kind in DiaryKinds.All)
        {
            Assert.NotEmpty(TestGame.Locale.Ui(kind.LabelKey));
        }
    }
}
