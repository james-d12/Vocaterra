using Vocaterra.Game.Core.Language.Book;
using Vocaterra.Game.Core.Language.Learner;
using Vocaterra.Game.Core.Language.Words;
using Vocaterra.Game.Core.Save;
using Vocaterra.Game.Core.Tests.TestSupport;

namespace Vocaterra.Game.Core.Tests.Language.Book;

/// <summary>
/// ON04 acceptance checks: Objectives tab with HUD pinning and consistent counts, shared accent-insensitive search
/// across Nouns, Verbs (including conjugated forms), Phrases and What I said retaining original spelling,
/// conversation-grouped What I said with speaker/lesson/mistakes filters and diary distinction,
/// encountered-first Phrases with favourites and speaker/familiarity filters, empty states, long histories, and save/load.
/// </summary>
public sealed class On04JournalTests
{
    [Fact]
    public void AccentInsensitiveSearchFindsPanaderiaRetainsAccentsAndMatchesVerbsByConjugatedForm()
    {
        var session = TestGame.NewSession();
        // Record a spoken/typed exchange with Mar mentioning panadería and a diary entry mentioning compré.
        Stage.TeleportToNpc(session, "fisher");
        _ = session.OpenTalk("fisher");
        _ = session.Say("¿Dónde está la panadería?");
        session.EndTalk();

        // Record a real phrase with conjugated verb "compré" ("comprar") via direct practice.
        _ = session.PractisePhrase("ayer-compre-pan", "Ayer compré pan.", assisted: false);

        // Search "panaderia" (without accent) finds "¿Dónde está la panadería?" on Phrases and keeps the accent.
        var filters = new JournalFilterState();
        filters.Search.Replace("panaderia");
        var phrases = BookPages.ListFor(session, BookPage.Phrases, BookRecordings.None, filters);
        var entries = phrases.Where(static l => l.Kind == BookLineKind.Entry).ToList();
        Assert.NotEmpty(entries);
        Assert.Contains(entries, static e => e.Text.Contains("panadería", StringComparison.Ordinal));

        // Shared search finds Mar's exchange in What I said and retains original accented spelling.
        var said = BookPages.ListFor(session, BookPage.Said, BookRecordings.None, filters);
        Assert.Contains(said, static l => l.Kind == BookLineKind.Entry && l.Text.Contains("panadería", StringComparison.Ordinal));

        // Search verbs by conjugated form without accent ("compre" -> "comprar").
        filters.Search.Replace("compre");
        var verbs = BookPages.ListFor(session, BookPage.Verbs, BookRecordings.None, filters);
        Assert.Contains(verbs, static l => l.Kind == BookLineKind.Entry && l.Verb == "comprar");
    }

    [Fact]
    public void WhatISaidGroupsBySessionAndConversationDistinguishesDiaryAndFiltersBySpeakerAndMistakes()
    {
        var session = TestGame.NewSession();
        Stage.TeleportToNpc(session, "fisher");
        _ = session.OpenTalk("fisher");
        _ = session.Say("¿Dónde está la panadería?");
        _ = session.Say("gato azul"); // miss
        session.EndTalk();

        session.Learner.Append(new InputEntry(
            session.Learner.NextId,
            session.Day,
            session.StoredTime.UnixSeconds,
            InputSource.Typed,
            "Hoy comí fruta.",
            null,
            "diary.ate_today",
            InputPlace.Diary,
            "diary.ate_today",
            "state_action",
            true,
            false,
            [],
            []));

        var all = BookPages.ListFor(session, BookPage.Said, BookRecordings.None);
        var sections = all.Where(static l => l.Kind == BookLineKind.Section).Select(static l => l.Text).ToList();
        Assert.Contains(sections, static s => s.Contains("Diary", StringComparison.Ordinal));
        Assert.Contains(sections, static s => s.Contains("Mar", StringComparison.Ordinal));

        // Filter to Mar only.
        var filters = new JournalFilterState { SaidSpeaker = "fisher" };
        var marOnly = BookPages.ListFor(session, BookPage.Said, BookRecordings.None, filters);
        Assert.DoesNotContain(marOnly, static l => l.Text.Contains("comí fruta", StringComparison.Ordinal));
        Assert.Contains(marOnly, static l => l.Text.Contains("panadería", StringComparison.Ordinal));

        // Filter to mistakes only.
        filters.SaidSpeaker = null;
        filters.SaidMistakesOnly = true;
        var mistakes = BookPages.ListFor(session, BookPage.Said, BookRecordings.None, filters);
        Assert.Contains(mistakes, static l => l.Text.Contains("gato azul", StringComparison.Ordinal));
        Assert.DoesNotContain(mistakes, static l => l.Text.Contains("comí fruta", StringComparison.Ordinal));

        // Filter to Diary only.
        filters.SaidMistakesOnly = false;
        filters.SaidSpeaker = "diary";
        var diaryOnly = BookPages.ListFor(session, BookPage.Said, BookRecordings.None, filters);
        Assert.Contains(diaryOnly, static l => l.Text.Contains("comí fruta", StringComparison.Ordinal));
        Assert.DoesNotContain(diaryOnly, static l => l.Text.Contains("panadería", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("¿Dónde está la herrería?", "donde-esta-la-herreria")]
    [InlineData("Busco la herreria.", "donde-esta-la-herreria")]
    [InlineData("¿Dónde queda la panadería?", "donde-esta-la-panaderia")]
    [InlineData("¿Dónde está?", null)]
    public void WhatISaidDistinguishesPlacesAtTheSamePromptAndIntent(string text, string? expected)
    {
        var session = TestGame.NewSession();
        session.Learner.Append(new InputEntry(1, 1, session.StoredTime.UnixSeconds, InputSource.Typed, text, "fisher",
            "fisher.open", InputPlace.Dialogue, null, "ask_directions", true, false, [], []));

        var lines = BookPages.ListFor(session, BookPage.Said, BookRecordings.None);

        Assert.Equal(expected, Assert.Single(lines, static row => row.Kind == BookLineKind.Entry).PhraseId);
    }

    [Theory]
    [InlineData(InputPlace.Lesson, "el-pueblo/r6-where")]
    [InlineData(InputPlace.Practice, "donde-esta-la-panaderia")]
    public void CorrectionPracticeUsesTheTargetEvenWhenTheAttemptNamedAnotherPlace(InputPlace place, string unit)
    {
        var session = TestGame.NewSessionWithShippedLessons();
        session.Learner.Append(new InputEntry(1, 1, session.StoredTime.UnixSeconds, InputSource.Typed, "¿Dónde está la herrería?",
            "fisher", "el-pueblo.place", place, unit, "ask_directions", false, false, [], []));

        var lines = BookPages.ListFor(session, BookPage.Said, BookRecordings.None);

        Assert.Equal("donde-esta-la-panaderia", Assert.Single(lines, static row => row.Kind == BookLineKind.Entry).PhraseId);
    }

    [Fact]
    public void PhrasesPutEncounteredFirstAndSupportFavouritesSpeakerAndFamiliarityFilters()
    {
        var session = TestGame.NewSession();
        _ = session.PractisePhrase("donde-esta-la-herreria", "¿Dónde está la herrería?", assisted: true);
        _ = session.ToggleFavouritePhrase("donde-esta-la-herreria");

        var all = BookPages.ListFor(session, BookPage.Phrases, BookRecordings.None);
        var firstEntry = all.First(static l => l.Kind == BookLineKind.Entry);
        Assert.Equal("donde-esta-la-herreria", firstEntry.PhraseId);
        Assert.True(firstEntry.Favourite);

        var filters = new JournalFilterState { FavouritesOnly = true };
        var favs = BookPages.ListFor(session, BookPage.Phrases, BookRecordings.None, filters);
        var favEntry = Assert.Single(favs, static l => l.Kind == BookLineKind.Entry);
        Assert.Equal("donde-esta-la-herreria", favEntry.PhraseId);

        filters.FavouritesOnly = false;
        filters.PhraseSpeaker = "fisher";
        filters.Familiarity = PhraseFamiliarityFilter.Encountered;
        var marSeen = BookPages.ListFor(session, BookPage.Phrases, BookRecordings.None, filters);
        Assert.Single(marSeen, static l => l.Kind == BookLineKind.Entry && l.PhraseId == "donde-esta-la-herreria");

        // Empty state when no match.
        filters.Search.Replace("zzzznotaword");
        Assert.Empty(BookPages.ListFor(session, BookPage.Phrases, BookRecordings.None, filters));
    }

    [Fact]
    public void ObjectivesTabPinsToHudPersistsThroughSaveLoadAndClearsOnCompletion()
    {
        var session = TestGame.NewSession();
        var objectivesPage = BookPages.ListFor(session, BookPage.Objectives, BookRecordings.None);
        Assert.Contains(objectivesPage, static l => l.Kind == BookLineKind.Section && l.Text == "Active");
        Assert.Equal(["meet-guide"], objectivesPage.Where(static l => l.ObjectiveId is not null).Select(static l => l.ObjectiveId));
        Assert.Single(session.VisibleObjectives);
        Assert.False(session.PinObjective("help-luna"));
        Assert.False(session.PinObjective("walk-with-luna"));
        Assert.False(session.PinObjective("inn-room"));

        Assert.True(session.PinObjective("meet-guide"));
        Assert.Equal("meet-guide", session.PinnedObjectiveId);

        var tracker = session.ObjectiveTracker(lessonStripShown: false);
        Assert.NotEmpty(tracker.Lines);
        Assert.Equal(session.Locale.ObjectiveHudLine("meet-guide"), string.Concat(tracker.Lines[0].Pieces.Select(static p => p.Text)));

        // Current-version save/load preserves the pinned objective.
        var saved = SaveGame.Save(session);
        var loaded = SaveGame.Load(saved, TestGame.Data, TestGame.Route, credit: CreditRules.FullTyped, bumpSession: false);
        Assert.Equal("meet-guide", loaded.PinnedObjectiveId);

        // Unpinning toggles cleanly.
        Assert.False(loaded.PinObjective("meet-guide"));
        Assert.Null(loaded.PinnedObjectiveId);
        Assert.True(loaded.PinObjective("meet-guide"));
        Stage.TeleportToNpc(loaded, "guide");
        _ = loaded.OpenTalk("guide");
        Assert.Null(loaded.PinnedObjectiveId);
        var afterMeeting = BookPages.ListFor(loaded, BookPage.Objectives, BookRecordings.None);
        Assert.Equal(["help-luna", "meet-guide"], afterMeeting.Where(static l => l.ObjectiveId is not null).Select(static l => l.ObjectiveId));
        Assert.Equal(2, loaded.VisibleObjectives.Count());
        Assert.True(loaded.PinObjective("help-luna"));
    }

    [Fact]
    public void AllSevenTabsFitBoth800x600And1280x720SpreadsWithoutOverlap()
    {
        foreach (var (w, h) in new[] { (800, 600), (1280, 720) })
        {
            var g = new BookGeometry(w, h);
            var tabs = Enum.GetValues<BookPage>().Select(g.TabRect).ToList();
            Assert.Equal(7, tabs.Count);
            Assert.All(tabs, r => Assert.True(r.X >= g.Panel.X && r.Right <= g.Panel.Right && r.Width >= BookGeometry.MinTabWidth));
            for (var i = 1; i < tabs.Count; i++)
            {
                Assert.True(tabs[i].X > tabs[i - 1].Right);
            }
        }
    }
}
