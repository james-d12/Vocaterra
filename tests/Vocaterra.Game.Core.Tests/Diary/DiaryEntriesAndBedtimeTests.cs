using Vocaterra.Game.Core.Diary;
using Vocaterra.Game.Core.Input;
using Vocaterra.Game.Core.Menu;
using Vocaterra.Game.Core.Tests.TestSupport;

namespace Vocaterra.Game.Core.Tests.Diary;

/// <summary>The diary's Entries tab, speaker buttons, entry cap, bedtime offer, and bedtime setting (DY05).</summary>
public sealed class DiaryEntriesAndBedtimeTests
{
    [Fact]
    public void GivenMoreThanMaxEntries_When_AddedToJournal_Then_OldestAreDroppedAndNewestDaysLead()
    {
        var journal = new DiaryJournal();
        for (var i = 1; i <= DiaryJournal.MaxEntries + 5; i++)
        {
            journal.Add(new DiaryPageEntry(i, "diary.how", "¿Cómo estás hoy?", $"Bien {i}", null, "Vale.", "prompt.diary.how", "diary.reply.ok.1"));
        }

        Assert.Equal(DiaryJournal.MaxEntries, journal.All.Count);
        Assert.Equal(6, journal.All[0].Day);
        Assert.Equal(DiaryJournal.MaxEntries + 5, journal.All[^1].Day);
        Assert.Equal(DiaryJournal.MaxEntries + 5, journal.Days[0]); // newest first
        Assert.Equal(6, journal.Days[^1]);

        var restored = new DiaryJournal();
        restored.Restore(journal.Capture());
        Assert.Equal(journal.All, restored.All);
    }

    [Fact]
    public void GivenMultipleDaysOfEntries_When_SwitchingToEntriesTab_Then_NavigationAndSpeakerButtonsWork()
    {
        var session = TestGame.NewSession();
        session.DiaryJournal.Add(new DiaryPageEntry(1, "diary.how", "¿Cómo estás hoy?", "Estoy bien.", null, "Vale.", "prompt.diary.how", "diary.reply.ok.1"));
        session.DiaryJournal.Add(new DiaryPageEntry(2, "diary.ate_today", "¿Qué comiste hoy?", "Comí pan.", null, "¡Qué rico!", "prompt.diary.ate_today", "diary.reply.true.meal_eaten.1"));

        var model = new DiaryModel();
        var spoken = new List<(string Id, bool Slow)>();
        var screen = new DiaryScreen(model, new InputFocus(), static () => false, session: session, speakLine: (id, slow) => spoken.Add((id, slow)));

        Assert.True(screen.Open());
        Assert.Equal(DiaryTab.Today, model.Tab);

        // Right switches to Entries tab; newest day (2) is selected first.
        screen.HandleInput(TestInputFrame.Pressing(GameKey.Right));
        Assert.Equal(DiaryTab.Entries, model.Tab);
        Assert.Equal(0, model.SelectedDayIndex);

        // R plays first recording of selected day (day 2), S plays slow.
        screen.HandleInput(TestInputFrame.Pressing(GameKey.R));
        screen.HandleInput(TestInputFrame.Pressing(GameKey.S));
        Assert.Equal([("prompt.diary.ate_today", false), ("prompt.diary.ate_today", true)], spoken);

        // Down selects day 1; clicking a speaker hit plays that line.
        screen.HandleInput(TestInputFrame.Pressing(GameKey.Down));
        Assert.Equal(1, model.SelectedDayIndex);

        model.SpeakerHits.Add(new DiarySpeakerHit(new DiaryBox(100, 100, 18, 18), "diary.reply.ok.1"));
        screen.Click(105, 105, slow: true);
        Assert.Equal(("diary.reply.ok.1", true), spoken[^1]);

        // Left switches back to Today tab.
        screen.HandleInput(TestInputFrame.Pressing(GameKey.Left));
        Assert.Equal(DiaryTab.Today, model.Tab);
    }

    [Fact]
    public void GivenBedtimeOfferRules_When_Evaluated_Then_RespectsSettingAndExistingEntries()
    {
        var session = TestGame.NewSession();

        Assert.True(BedtimeOffer.ShouldOffer(settingOn: true, session, alreadyOfferedToday: false));
        Assert.False(BedtimeOffer.ShouldOffer(settingOn: false, session, alreadyOfferedToday: false));
        Assert.False(BedtimeOffer.ShouldOffer(settingOn: true, session, alreadyOfferedToday: true));

        session.DiaryJournal.Add(new DiaryPageEntry(session.Day, "diary.how", "¿Cómo estás hoy?", "Estoy bien.", null, "Vale."));
        Assert.False(BedtimeOffer.ShouldOffer(settingOn: true, session, alreadyOfferedToday: false));
    }

    [Fact]
    public void GivenAnOpenBedtimeOffer_When_EnterOrEscIsPressed_Then_WriteOrSleepRuns()
    {
        var offer = new BedtimeOfferScreen();
        var wrote = 0;
        var slept = 0;

        offer.Offer(() => wrote++, () => slept++);
        Assert.True(offer.IsOpen);
        offer.HandleInput(TestInputFrame.Pressing(GameKey.Enter));
        Assert.False(offer.IsOpen);
        Assert.Equal(1, wrote);
        Assert.Equal(0, slept);

        offer.Offer(() => wrote++, () => slept++);
        offer.HandleInput(TestInputFrame.Pressing(GameKey.Escape));
        Assert.False(offer.IsOpen);
        Assert.Equal(1, wrote);
        Assert.Equal(1, slept);
    }

    [Fact]
    public void GivenPlayerSettings_When_DiaryAtBedtimeToggles_Then_DefaultIsOnAndSaveRoundTrips()
    {
        var settings = new PlayerSettings();
        Assert.True(settings.DiaryAtBedtime);
        Assert.False(settings.ToSave().DiaryAtBedtimeOff);

        settings.Set(SettingId.DiaryAtBedtime, 0);
        Assert.False(settings.DiaryAtBedtime);
        var saved = settings.ToSave();
        Assert.True(saved.DiaryAtBedtimeOff);

        var restored = PlayerSettings.Resolve(saved);
        Assert.False(restored.DiaryAtBedtime);
    }
}
