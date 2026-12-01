using Vocaterra.Game.Core.Language.Speech;
using Vocaterra.Game.Core.Language.Speech.Download;
using Vocaterra.Game.Core.Menu;
using Vocaterra.Game.Core.Tests.TestSupport;
using Vocaterra.Nlp.Asr.Models;

namespace Vocaterra.Game.Core.Tests.Language.Speech.Download;

/// <summary>G03: the speech models' states as the mic check and the Speech tab show them: missing, downloading, installed, and a failure that can be tried again.</summary>
public sealed class SpeechModelsPanelTests
{
    private static readonly SpeechModelEntry Voice = new("vosk-test", ModelRoles.AsrConstrained, "Vosk test", 39_817_833);

    [Fact]
    public void GivenTheVoiceIsMissing_WhenStartingAndFinishing_ThenTheStatesRunMissingDownloadingInstalled()
    {
        var downloads = new FakeDownloads(Voice);
        var panel = new SpeechModelsPanel(downloads, TestGame.Locale);
        Assert.Equal(SpeechModelsState.Offer, panel.State);
        Assert.Equal("Not installed (40 MB)", panel.StatusText(0));
        Assert.Equal("Download (40 MB)", panel.ActionLabel);
        Assert.False(panel.VoiceInstalled);

        panel.Act();
        Assert.Equal(1, downloads.Starts);
        downloads.Set(new ModelDownloadProgress(Voice.Id, ModelDownloadStatus.Downloading, 13_000_000, Voice.Bytes));

        Assert.Equal(SpeechModelsState.Busy, panel.State);
        Assert.Equal("Downloading 32%", panel.StatusText(0));
        Assert.Equal("Downloading 32% (13 MB of 40 MB)", panel.ProgressText);
        Assert.Equal("Cancel download", panel.ActionLabel);

        downloads.Set(new ModelDownloadProgress(Voice.Id, ModelDownloadStatus.Installed, Voice.Bytes, Voice.Bytes));

        Assert.Equal(SpeechModelsState.Installed, panel.State);
        Assert.True(panel.VoiceInstalled);
        Assert.Equal("Installed", panel.StatusText(0));
        Assert.Equal("All installed", panel.ActionLabel);
        Assert.Equal(string.Empty, panel.ProgressText);
    }

    [Fact]
    public void GivenADownloadIsRunning_WhenTheButtonIsPressed_ThenItIsCancelledAndTheOfferComesBack()
    {
        var downloads = new FakeDownloads(Voice);
        var panel = new SpeechModelsPanel(downloads, TestGame.Locale);
        downloads.Set(new ModelDownloadProgress(Voice.Id, ModelDownloadStatus.Downloading, 1_000_000, Voice.Bytes));

        panel.Act();
        Assert.Equal(1, downloads.Cancels);
        downloads.Set(new ModelDownloadProgress(Voice.Id, ModelDownloadStatus.Missing, 0, Voice.Bytes));

        Assert.Equal(SpeechModelsState.Offer, panel.State);
        Assert.Equal(0, downloads.Starts);
    }

    [Theory]
    [InlineData(ModelDownloadError.Network, "The download stopped. Try again to continue.")]
    [InlineData(ModelDownloadError.Checksum, "The download was damaged and deleted. Try again.")]
    [InlineData(ModelDownloadError.Archive, "The downloaded files were not valid. Try again.")]
    [InlineData(ModelDownloadError.Disk, "The files could not be saved. Check the disk space.")]
    public void GivenTheDownloadFailed_WhenTheButtonIsPressed_ThenItTriesAgainAndTheReasonIsInPlainWords(ModelDownloadError error, string words)
    {
        var downloads = new FakeDownloads(Voice);
        var panel = new SpeechModelsPanel(downloads, TestGame.Locale);
        downloads.Set(new ModelDownloadProgress(Voice.Id, ModelDownloadStatus.Failed, 0, Voice.Bytes, error, "detail for the console"));

        Assert.Equal(SpeechModelsState.Failed, panel.State);
        Assert.Equal("Download failed", panel.StatusText(0));
        Assert.Equal(words, panel.ProgressText);
        Assert.Equal("Try again", panel.ActionLabel);

        panel.Act();
        Assert.Equal(1, downloads.Starts);
        downloads.Set(new ModelDownloadProgress(Voice.Id, ModelDownloadStatus.Queued, 0, Voice.Bytes));
        Assert.Equal(SpeechModelsState.Busy, panel.State);
    }

    [Fact]
    public void GivenNoModelIsOffered_WhenReadingTheState_ThenNothingCanBeDownloaded()
    {
        var panel = new SpeechModelsPanel(new FakeDownloads(), TestGame.Locale);

        Assert.Equal(SpeechModelsState.Unavailable, panel.State);
        Assert.False(panel.IsOffering);
        panel.Act();
    }

    [Fact]
    public void GivenTheVoiceArrivesWhileTheRecognizerIsNotLoaded_WhenAsking_ThenTheReloadIsAskedForOnceForEachArrival()
    {
        var downloads = new FakeDownloads(Voice);
        var panel = new SpeechModelsPanel(downloads, TestGame.Locale);
        Assert.False(panel.TakeReloadRequest(workerReady: true, canHear: false)); // nothing installed yet

        downloads.Set(new ModelDownloadProgress(Voice.Id, ModelDownloadStatus.Installed, Voice.Bytes, Voice.Bytes));

        Assert.False(panel.TakeReloadRequest(workerReady: false, canHear: false)); // the worker is still loading
        Assert.True(panel.TakeReloadRequest(workerReady: true, canHear: false));
        Assert.False(panel.TakeReloadRequest(workerReady: true, canHear: false)); // asked once
        Assert.False(panel.TakeReloadRequest(workerReady: true, canHear: true));
    }

    [Fact]
    public void GivenTheRecognizerAlreadyHears_WhenTheVoiceIsInstalled_ThenNoReloadIsAsked()
    {
        var downloads = new FakeDownloads(Voice);
        downloads.Set(new ModelDownloadProgress(Voice.Id, ModelDownloadStatus.Installed, Voice.Bytes, Voice.Bytes));
        var panel = new SpeechModelsPanel(downloads, TestGame.Locale);

        Assert.False(panel.TakeReloadRequest(workerReady: true, canHear: true));
    }

    [Fact]
    public void GivenTheMicCheckHasTheDownload_WhenItIsOfferedRunAndFinished_ThenTheButtonsStatusAndMeterFollowIt()
    {
        var downloads = new FakeDownloads(Voice);
        var panel = new SpeechModelsPanel(downloads, TestGame.Locale);
        var check = new MicCheckModel((_, _) => { }, TestGame.Locale, "hola") { Models = panel };

        Assert.True(check.OffersDownload);
        Assert.Equal([MicCheckButton.Download, MicCheckButton.Skip], check.Buttons);
        Assert.Equal("To talk to the game, download the speech models (40 MB). Or skip and type.", check.StatusText);
        Assert.Equal("Download speech models", check.LabelOf(MicCheckButton.Download));

        check.Press(MicCheckButton.Download);
        Assert.Equal(1, downloads.Starts);
        downloads.Set(new ModelDownloadProgress(Voice.Id, ModelDownloadStatus.Downloading, 20_000_000, Voice.Bytes));

        Assert.Equal([MicCheckButton.CancelDownload, MicCheckButton.Skip], check.Buttons);
        Assert.StartsWith("Downloading 50%", check.StatusText, StringComparison.Ordinal);
        Assert.InRange(check.MeterFill, 0.49, 0.51);

        downloads.Set(new ModelDownloadProgress(Voice.Id, ModelDownloadStatus.Failed, 0, Voice.Bytes, ModelDownloadError.Network));
        Assert.Equal([MicCheckButton.RetryDownload, MicCheckButton.Skip], check.Buttons);
        check.Press(MicCheckButton.RetryDownload);
        Assert.Equal(2, downloads.Starts);

        downloads.Set(new ModelDownloadProgress(Voice.Id, ModelDownloadStatus.Installed, Voice.Bytes, Voice.Bytes));
        Assert.False(check.OffersDownload);
        Assert.Equal([MicCheckButton.Skip], check.Buttons);
    }

    [Fact]
    public void GivenTheMicCheckHasNoDownload_WhenReadingItsButtons_ThenTheyAreAsBefore()
    {
        var check = new MicCheckModel((_, _) => { }, TestGame.Locale, "hola");

        Assert.False(check.OffersDownload);
        Assert.Equal([MicCheckButton.Skip], check.Buttons);
    }

    [Fact]
    public void GivenTheSpeechTab_WhenItIsBuilt_ThenItHasOneStatusRowPerModelThenTheProgressAndTheButton()
    {
        var downloads = new FakeDownloads(Voice);
        var panel = new SpeechModelsPanel(downloads, TestGame.Locale);
        var tabs = MenuRows.Tabs(new PlayerSettings(), null, panel);
        var speech = tabs.Single(static t => t.Tab == SettingsTab.Speech);

        Assert.Equal("speech", speech.Id);
        Assert.Equal("tabSpeech", speech.LabelKey);
        Assert.Equal(
            [MenuRowKind.Subheading, MenuRowKind.Note, MenuRowKind.Status, MenuRowKind.Note, MenuRowKind.Action],
            speech.Rows.Select(static r => r.Kind));
        var status = speech.Rows.Single(static r => r.Kind == MenuRowKind.Status);
        Assert.False(status.Selectable);
        Assert.Equal("Not installed (40 MB)", status.ValueText(TestGame.Locale.Ui));
        var button = speech.Rows.Single(static r => r.Kind == MenuRowKind.Action);
        Assert.Equal("Download (40 MB)", button.ValueText(TestGame.Locale.Ui));

        button.Activate();
        Assert.Equal(1, downloads.Starts);
        downloads.Set(new ModelDownloadProgress(Voice.Id, ModelDownloadStatus.Downloading, 4_000_000, Voice.Bytes));
        Assert.Equal("Downloading 10%", status.ValueText(TestGame.Locale.Ui));
        Assert.Equal("Cancel download", button.ValueText(TestGame.Locale.Ui));
        Assert.Equal("Downloading 10% (4 MB of 40 MB)", speech.Rows.Single(static r => r.Id == "speechProgress").NoteText(TestGame.Locale.Ui));
    }

    [Fact]
    public void GivenARunThatOffersNoDownloads_WhenBuildingTheTabs_ThenThereIsNoSpeechTab()
    {
        Assert.DoesNotContain(MenuRows.Tabs(new PlayerSettings(), null), static t => t.Tab == SettingsTab.Speech);
        Assert.Equal(6, MenuRows.Tabs(new PlayerSettings(), null, new SpeechModelsPanel(new FakeDownloads(Voice), TestGame.Locale)).Count);
    }

    [Fact]
    public void GivenAManifest_WhenChoosingTheOffer_ThenOnlyTheVoiceModelIsOfferedSmallestFirst()
    {
        var voice = Entry("vosk-test", ModelRoles.AsrConstrained, 40);
        var open = Entry("parakeet-test", ModelRoles.AsrOpen, 487);
        var voices = Entry("kokoro-test", ModelRoles.Tts, 350);
        var manual = new ModelEntry("embed-test", ModelRoles.Embedding, "e", "1", "MIT", "https://example.test/e", null, [], null);
        var other = Entry("vosk-other", ModelRoles.AsrConstrained, 10);

        var offer = SpeechModelCatalogue.For(new ModelManifest(ModelManifest.CurrentSchemaVersion, [voice, open, voices, manual, other]));

        Assert.Equal(["vosk-other", "vosk-test"], offer.Select(static e => e.Id));
    }

    private static ModelEntry Entry(string id, string role, long megabytes) =>
        new(id, role, id, "1", "Apache-2.0", "https://example.test/" + id, new ModelArchive("zip", null, megabytes * 1_000_000), [], null);

    private sealed class FakeDownloads : ISpeechModelDownloads
    {
        private ModelDownloadProgress[] _progress;

        public FakeDownloads(params SpeechModelEntry[] models)
        {
            Models = models;
            _progress = [.. models.Select(static m => new ModelDownloadProgress(m.Id, ModelDownloadStatus.Missing, 0, m.Bytes))];
        }

        public int Starts { get; private set; }

        public int Cancels { get; private set; }

        public IReadOnlyList<SpeechModelEntry> Models { get; }

        public IReadOnlyList<ModelDownloadProgress> Progress => _progress;

        public void Set(ModelDownloadProgress progress) => _progress = [progress];

        public void Start() => Starts++;

        public void Cancel() => Cancels++;
    }
}
