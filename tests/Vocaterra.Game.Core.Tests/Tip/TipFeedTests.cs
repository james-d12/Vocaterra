using Vocaterra.Game.Core.Event;
using Vocaterra.Game.Core.Language.Lessons;
using Vocaterra.Game.Core.Language.Words;
using Vocaterra.Game.Core.Save;
using Vocaterra.Game.Core.Session;
using Vocaterra.Game.Core.Tests.TestSupport;
using Vocaterra.Game.Core.Tip;

namespace Vocaterra.Game.Core.Tests.Tip;

/// <summary>
/// The first-time tips of S16 (D-game-13): English text from the game's content, shown once each, one at a time for seven seconds of game time, when the start,
/// the first pickup, the first aim at an NPC or the first talk comes; saved with the game, and the same on every run (they count the game's ticks).
/// </summary>
public sealed class TipFeedTests
{
    private static void Run(VoxelSession session, long ticks)
    {
        for (long i = 0; i < ticks; i++)
        {
            session.Step([]);
        }
    }

    private static List<string> Shown(VoxelSession session) =>
        session.Events.OfType<WorldEvent>().Where(static e => e.Name == WorldEvents.TipShown).Select(static e => e.Detail!).ToList();

    // The opening tips (S17) end with "gather" at 50 s of game time (3,000 ticks), which is up for seven seconds.
    private const long OpeningTicks = (50 * 60) + TipFeed.ShowTicks + 2;

    [Fact]
    public void AutomaticFirstTimeTipsDoNotTriggerDuringPlay()
    {
        // ON01: automatic first-time tips are removed; TipFeed stays inert unless explicitly offered.
        var session = TestGame.NewSession();
        Run(session, OpeningTicks + 600);
        Assert.Null(session.Tips.Current);
        Assert.Empty(session.Tips.Shown);

        session.LogEvent(new WorldEvent(session.CurrentTick, session.StoredTime.UnixSeconds, WorldEvents.ItemPickedUp, null, "madera"));
        Stage.TeleportToNpc(session, "guide");
        _ = session.OpenTalk("guide");
        Run(session, 10);
        Assert.Null(session.Tips.Current);
        Assert.Empty(session.Tips.Shown);
    }

    [Fact]
    public void TheOpeningTipsTeachLookingWalkingJumpingTheNoteAndGatheringOneAtATimeWithGapsBetween()
    {
        var session = TestGame.NewSession();
        session.Tips.SetEnabled(true);
        Assert.Null(session.Tips.Current);

        session.Step([]);
        Assert.Equal("look", session.Tips.Current!.Id);
        Assert.Equal("Move the mouse to look around. The valley below is where you are headed.", session.Tips.Current.Text);
        Run(session, TipFeed.ShowTicks - 1);
        Assert.Equal("look", session.Tips.Current!.Id); // still up
        Run(session, 1);
        Assert.Null(session.Tips.Current); // down, and the next tip waits for its delay: they do not stack up
        Run(session, (9 * 60) - TipFeed.ShowTicks - 2);
        Assert.Null(session.Tips.Current);
        Run(session, 2);
        Assert.Equal("walk", session.Tips.Current!.Id);

        // The whole opening, tick by tick: each tip at its delay, seven seconds up, a gap of at least a second between two.
        var fresh = TestGame.NewSession();
        fresh.Tips.SetEnabled(true);
        var cameUp = new List<(string Id, long Tick)>();
        string? previous = null;
        for (long tick = 1; tick <= OpeningTicks + 600; tick++)
        {
            fresh.Step([]);
            if (fresh.Tips.Current is { } tip && !string.Equals(tip.Id, previous, StringComparison.Ordinal))
            {
                cameUp.Add((tip.Id, tick));
            }

            previous = fresh.Tips.Current?.Id;
        }

        Assert.Equal(["look", "walk", "jump", "note", "gather"], cameUp.Select(static c => c.Id));
        Assert.Equal([1L, 9 * 60, 18 * 60, 28 * 60, 50 * 60], cameUp.Select(static c => c.Tick)); // the file's delays: 0, 9, 18, 28 and 50 seconds
        for (var i = 1; i < cameUp.Count; i++)
        {
            Assert.True(cameUp[i].Tick - cameUp[i - 1].Tick >= TipFeed.ShowTicks + 60, $"{cameUp[i].Id} came up too soon after {cameUp[i - 1].Id}");
        }

        Assert.Null(fresh.Tips.Current); // the opening is over
        Assert.Equal(["look", "walk", "jump", "note", "gather"], Shown(fresh));
        Run(fresh, TipFeed.ShowTicks * 3);
        Assert.Equal(["look", "walk", "jump", "note", "gather"], Shown(fresh)); // and never again
        Assert.Equal(["gather", "jump", "look", "note", "walk"], fresh.Tips.Shown);
    }

    [Fact]
    public void TheOptionalNotePointsDownTheTrailInEnglishWithOneSpanishWord()
    {
        var note = Assert.Single(TestGame.Data.Tips, static t => t.Id == "note");

        Assert.Contains("down the trail", note.Text, StringComparison.Ordinal);
        Assert.Contains("camino", note.Text, StringComparison.Ordinal); // the one Spanish word, glossed in brackets
        Assert.Contains("(the trail)", note.Text, StringComparison.Ordinal);
        Assert.Equal("start", note.When);
    }

    [Fact]
    public void ATipWaitsForItsTriggerAndIsShownOnceHoweverOftenTheTriggerRepeats()
    {
        var session = TestGame.NewSession();

        session.Tips.SetEnabled(true);
        Run(session, OpeningTicks);
        Assert.False(session.Tips.WasShown("pickup"));
        var pickup = new WorldEvent(session.CurrentTick, session.StoredTime.UnixSeconds, WorldEvents.ItemPickedUp, null, "madera");
        session.Tips.Offer(pickup);
        session.Tips.Offer(pickup);
        session.Step([]);

        Assert.Equal("pickup", session.Tips.Current!.Id);
        Run(session, TipFeed.ShowTicks + 1);
        Assert.Null(session.Tips.Current); // the second pickup queued nothing
        session.Tips.Offer(new WorldEvent(session.CurrentTick, session.StoredTime.UnixSeconds, WorldEvents.ItemPickedUp, null, "fruta"));
        Run(session, 5);
        Assert.Null(session.Tips.Current);
        Assert.Equal(1, Shown(session).Count(static id => id == "pickup"));
    }

    [Fact]
    public void TheTalkTipComesWhenOfferedAndTheAimedTipWhenOffered()
    {
        var session = TestGame.NewSession();
        session.Tips.SetEnabled(true);
        Run(session, OpeningTicks);
        session.Tips.Offer("aimed_npc");
        session.Step([]);
        Assert.Equal("npc", session.Tips.Current!.Id);
        Run(session, TipFeed.ShowTicks);

        session.Tips.Offer(new WorldEvent(session.CurrentTick, session.StoredTime.UnixSeconds, WorldEvents.TalkOpened, "guide", null));
        session.Step([]);

        Assert.Equal("speak", session.Tips.Current!.Id);
        Assert.Contains("Press H for help any time", session.Tips.Current.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void DismissTakesTheTipDownAndTheNextOneComesUp()
    {
        var session = TestGame.NewSession();
        session.Tips.SetEnabled(true);
        session.Step([]);
        Assert.Equal("look", session.Tips.Current!.Id);

        session.Tips.Dismiss();
        Assert.Null(session.Tips.Current);
        session.Step([]);

        Assert.Null(session.Tips.Current); // the next tip waits for its delay (nine seconds from the start)
        Run(session, (9 * 60) - 2);
        Assert.Equal("walk", session.Tips.Current!.Id);
    }

    [Fact]
    public void TheTipsShownAndWaitingAndTheOneOnScreenAreSavedAndALoadedGameContinuesAsTheOriginalWould()
    {
        var session = TestGame.NewSessionWithShippedLessons(); // (a load builds its session with the bundle's lessons)
        session.Tips.SetEnabled(true);
        Run(session, (9 * 60) + 30); // "walk" is up; "jump", "note" and "gather" wait for their delays
        session.Tips.Offer("aimed_npc");
        var saved = SaveGame.Save(session);

        var loaded = SaveGame.Load(saved, TestGame.Data, TestGame.Route, credit: CreditRules.FullTyped, bumpSession: false);

        Assert.Null(loaded.Tips.Current);
        Assert.Equal(saved, SaveGame.Save(loaded));
        loaded.Tips.SetEnabled(true);
        Assert.Equal(["look", "walk"], loaded.Tips.Shown.Where(static id => id is "look" or "walk"));
        Assert.Equal("walk", loaded.Tips.Current!.Id);
        Run(session, TipFeed.ShowTicks * 3);
        Run(loaded, TipFeed.ShowTicks * 3);
        Assert.Equal(session.Tips.Shown, loaded.Tips.Shown);
        Assert.Equal(session.Tips.Current?.Id, loaded.Tips.Current?.Id);
        Assert.Equal(SaveGame.Save(session), SaveGame.Save(loaded));
    }

    [Fact]
    public void ASaveWithATipTheGameDoesNotHaveIsRefused()
    {
        var session = TestGame.NewSession();
        var doc = SaveGame.Parse(SaveGame.Save(session));
        var bad = doc with { Tips = new TipsSave(["no-such-tip"], [], null, 0) };

        Assert.Throws<SaveException>(() => SaveGame.Restore(bad, TestGame.Data, TestGame.Route()));
    }

    [Fact]
    public void ASaveFromBeforeTheTipsAndLessonsExistedStillLoads()
    {
        var session = TestGame.NewSession();
        var doc = SaveGame.Parse(SaveGame.Save(session)) with { Lessons = null, Tips = null };

        var loaded = SaveGame.Restore(doc, TestGame.Data, TestGame.Route(), CreditRules.FullTyped, bumpSession: false);

        Assert.Equal(LessonStatus.NotStarted, loaded.Lessons.StatusOf("sample"));
        Assert.Empty(loaded.Tips.Shown);
    }

    [Fact]
    public void TheSameTicksGiveTheSameTips()
    {
        static IReadOnlyList<string> Go()
        {
            var session = TestGame.NewSession();
            Run(session, TipFeed.ShowTicks * 4);
            return session.Events.Select(static e => $"{e.Tick}:{e.Text}").ToList();
        }

        Assert.Equal(Go(), Go());
    }
}
