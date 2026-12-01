using System.Globalization;
using Vocaterra.Game.Core.Content;
using Vocaterra.Nlp.Asr.Models;

namespace Vocaterra.Game.Core.Language.Speech.Download;

/// <summary>Where the speech models' download is, as a whole (G03).</summary>
public enum SpeechModelsState
{
    /// <summary>There is nothing to download: no models manifest was found, or it lists no model the game offers.</summary>
    Unavailable,

    /// <summary>Every offered model is installed.</summary>
    Installed,

    /// <summary>Something is missing and nothing is going on: the player can start the download.</summary>
    Offer,

    /// <summary>A download is running (a model is queued, downloading, being checked or being installed).</summary>
    Busy,

    /// <summary>The last try failed: the player can try again.</summary>
    Failed,
}

/// <summary>
/// The speech models' download as a player sees it (G03): one state machine and its words, shared by the mic check (which offers the download when the voice is
/// missing) and the settings' Speech tab (a status row per model and one button). It reads <see cref="ISpeechModelDownloads"/> and holds no thread: the screens call
/// it from the game thread. The states run <see cref="SpeechModelsState.Offer"/> to <see cref="SpeechModelsState.Busy"/> to <see cref="SpeechModelsState.Installed"/>,
/// or to <see cref="SpeechModelsState.Failed"/> and, on a retry, back to <see cref="SpeechModelsState.Busy"/>; a cancel goes back to <see cref="SpeechModelsState.Offer"/>.
/// </summary>
public sealed class SpeechModelsPanel
{
    private readonly ISpeechModelDownloads _downloads;
    private readonly LocaleText _ui;
    private bool _reloadAsked;

    /// <summary>Creates the panel over the downloads and the support language.</summary>
    /// <param name="downloads">The downloads (the game's, or a fake in a test).</param>
    /// <param name="ui">The support language (<c>ui.speech*</c>, <c>ui.mic*</c>).</param>
    public SpeechModelsPanel(ISpeechModelDownloads downloads, LocaleText ui)
    {
        _downloads = downloads ?? throw new ArgumentNullException(nameof(downloads));
        _ui = ui ?? throw new ArgumentNullException(nameof(ui));
    }

    /// <summary>The models on offer, smallest first.</summary>
    public IReadOnlyList<SpeechModelEntry> Models => _downloads.Models;

    /// <summary>Where the download is, as a whole.</summary>
    public SpeechModelsState State
    {
        get
        {
            var progress = _downloads.Progress;
            if (progress.Count == 0)
            {
                return SpeechModelsState.Unavailable;
            }

            if (progress.Any(static p => p.IsBusy))
            {
                return SpeechModelsState.Busy;
            }

            if (progress.Any(static p => p.Status == ModelDownloadStatus.Failed))
            {
                return SpeechModelsState.Failed;
            }

            return progress.All(static p => p.Status == ModelDownloadStatus.Installed) ? SpeechModelsState.Installed : SpeechModelsState.Offer;
        }
    }

    /// <summary>Whether the voice model (the one the mic check and the speech buttons need) is installed.</summary>
    public bool VoiceInstalled
    {
        get
        {
            var models = _downloads.Models;
            var progress = _downloads.Progress;
            for (var i = 0; i < models.Count && i < progress.Count; i++)
            {
                if (models[i].Role == ModelRoles.AsrConstrained && progress[i].Status == ModelDownloadStatus.Installed)
                {
                    return true;
                }
            }

            return false;
        }
    }

    /// <summary>The bytes still to download for the models that are not installed.</summary>
    public long MissingBytes
    {
        get
        {
            long total = 0;
            var models = _downloads.Models;
            var progress = _downloads.Progress;
            for (var i = 0; i < models.Count && i < progress.Count; i++)
            {
                if (progress[i].Status != ModelDownloadStatus.Installed)
                {
                    total += models[i].Bytes;
                }
            }

            return total;
        }
    }

    /// <summary>How much of all the offered models' archives is on disk, 0 to 1 (an installed model counts whole).</summary>
    public double Fraction
    {
        get
        {
            double done = 0;
            double total = 0;
            foreach (var p in _downloads.Progress)
            {
                var size = Math.Max(p.BytesTotal, 1);
                total += size;
                done += p.Status == ModelDownloadStatus.Installed ? size : Math.Min(p.BytesDone, size);
            }

            return total <= 0 ? 0 : Math.Clamp(done / total, 0, 1);
        }
    }

    /// <summary>The words for a size in bytes: <c>40 MB</c> (decimal megabytes: a total is rounded up to a whole one, an amount done down).</summary>
    /// <param name="bytes">The size.</param>
    /// <param name="roundUp">Whether to round up (a total, so the player is never told less than it is) or down (what is done so far).</param>
    public static string SizeText(long bytes, bool roundUp = true) =>
        (roundUp ? Math.Max(1, (long)Math.Ceiling(bytes / 1_000_000d)) : bytes / 1_000_000).ToString(CultureInfo.InvariantCulture) + " MB";

    /// <summary>The first model that fails, if the state is <see cref="SpeechModelsState.Failed"/>, else <see langword="null"/>.</summary>
    private ModelDownloadProgress? FirstFailure => _downloads.Progress.FirstOrDefault(static p => p.Status == ModelDownloadStatus.Failed);

    // ---- The settings' Speech tab.

    /// <summary>What a model gives the player (<c>Voice recognition</c>).</summary>
    /// <param name="index">The model's index in <see cref="Models"/>.</param>
    public string RoleText(int index) => _ui.Ui(SpeechModelCatalogue.RoleKey(_downloads.Models[index].Role));

    /// <summary>The status of one model for its row: <c>Installed</c>, <c>Not installed (38 MB)</c>, <c>Downloading 34%</c>, <c>Failed: ...</c>.</summary>
    /// <param name="index">The model's index in <see cref="Models"/>.</param>
    public string StatusText(int index)
    {
        var models = _downloads.Models;
        var progress = _downloads.Progress;
        if (index < 0 || index >= models.Count || index >= progress.Count)
        {
            return string.Empty;
        }

        var p = progress[index];
        return p.Status switch
        {
            ModelDownloadStatus.Installed => _ui.Ui("speechStatusInstalled"),
            ModelDownloadStatus.Queued => _ui.Ui("speechStatusQueued"),
            ModelDownloadStatus.Downloading => _ui.Ui("speechStatusDownloading", ("percent", Percent(p.Fraction))),
            ModelDownloadStatus.Verifying => _ui.Ui("speechStatusVerifying"),
            ModelDownloadStatus.Installing => _ui.Ui("speechStatusInstalling"),
            ModelDownloadStatus.Failed => _ui.Ui("speechStatusFailed"),
            _ => _ui.Ui("speechStatusMissing", ("size", SizeText(models[index].Bytes))),
        };
    }

    /// <summary>The label of the one button of the Speech tab, by the state: <c>Download (38 MB)</c>, <c>Cancel</c>, <c>Try again</c>, <c>All installed</c>.</summary>
    public string ActionLabel => State switch
    {
        SpeechModelsState.Busy => _ui.Ui("speechActionCancel"),
        SpeechModelsState.Failed => _ui.Ui("speechActionRetry"),
        SpeechModelsState.Offer => _ui.Ui("speechActionDownload", ("size", SizeText(MissingBytes))),
        SpeechModelsState.Installed => _ui.Ui("speechActionDone"),
        _ => _ui.Ui("speechActionNone"),
    };

    /// <summary>What the Speech tab's progress row says: the percent and the megabytes while it runs, the reason after a failure, nothing otherwise.</summary>
    public string ProgressText
    {
        get
        {
            switch (State)
            {
                case SpeechModelsState.Busy:
                    return ProgressLine();
                case SpeechModelsState.Failed:
                    return FailureText();
                default:
                    return string.Empty;
            }
        }
    }

    /// <summary>Does what the button says: starts the download (or retries it) when it is offered, cancels it while it runs, nothing otherwise.</summary>
    public void Act()
    {
        switch (State)
        {
            case SpeechModelsState.Offer or SpeechModelsState.Failed:
                _downloads.Start();
                break;
            case SpeechModelsState.Busy:
                _downloads.Cancel();
                break;
        }
    }

    // ---- The mic check.

    /// <summary>Whether the mic check should talk about the download: something can be downloaded and is not yet installed (offered, running or failed).</summary>
    public bool IsOffering => State is SpeechModelsState.Offer or SpeechModelsState.Busy or SpeechModelsState.Failed;

    /// <summary>The line the mic check shows while the download is offered, running or failed.</summary>
    public string MicLine => State switch
    {
        SpeechModelsState.Busy => ProgressLine(),
        SpeechModelsState.Failed => FailureText(),
        _ => _ui.Ui("micOffer", ("size", SizeText(MissingBytes))),
    };

    /// <summary>The label of the mic check's download button, by the state (<c>Download speech models</c>, <c>Cancel</c>, <c>Try again</c>).</summary>
    public string MicActionLabel => State switch
    {
        SpeechModelsState.Busy => _ui.Ui("speechActionCancel"),
        SpeechModelsState.Failed => _ui.Ui("speechActionRetry"),
        _ => _ui.Ui("micDownload"),
    };

    // ---- The speech engine.

    /// <summary>
    /// Whether the turn worker should load the speech models again now: the voice model is installed, the worker finished loading without being able to hear, and it
    /// was not asked since the model arrived. Asks at most once for each time the model arrives; the screen that polls it calls the worker's <c>ReloadSpeech</c>.
    /// </summary>
    /// <param name="workerReady">Whether the worker finished loading.</param>
    /// <param name="canHear">Whether the worker can already hear.</param>
    public bool TakeReloadRequest(bool workerReady, bool canHear)
    {
        if (!VoiceInstalled)
        {
            _reloadAsked = false;
            return false;
        }

        if (!workerReady || canHear || _reloadAsked)
        {
            return false;
        }

        _reloadAsked = true;
        return true;
    }

    private string ProgressLine()
    {
        var progress = _downloads.Progress;
        var active = progress.FirstOrDefault(static p => p.IsBusy && p.Status != ModelDownloadStatus.Queued);
        if (active is null)
        {
            return _ui.Ui("speechStatusQueued");
        }

        return active.Status switch
        {
            ModelDownloadStatus.Verifying => _ui.Ui("speechStatusVerifying"),
            ModelDownloadStatus.Installing => _ui.Ui("speechStatusInstalling"),
            _ => _ui.Ui("speechProgress", ("percent", Percent(active.Fraction)), ("done", SizeText(active.BytesDone, roundUp: false)), ("total", SizeText(active.BytesTotal))),
        };
    }

    private string FailureText() => FirstFailure?.Error switch
    {
        ModelDownloadError.Checksum => _ui.Ui("speechErrorChecksum"),
        ModelDownloadError.Archive => _ui.Ui("speechErrorArchive"),
        ModelDownloadError.Disk => _ui.Ui("speechErrorDisk"),
        _ => _ui.Ui("speechErrorNetwork"),
    };

    private static string Percent(double fraction) => ((int)Math.Floor(Math.Clamp(fraction, 0, 1) * 100)).ToString(CultureInfo.InvariantCulture);
}
