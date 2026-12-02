using Vocaterra.Game.Core.Language.Speech;
using Vocaterra.Game.Core.Language.Speech.Download;
using Vocaterra.Game.Startup;
using Vocaterra.Nlp.Asr.Models;

namespace Vocaterra.Game.Models;

/// <summary>
/// The game's speech model downloads (G03): the models <see cref="SpeechModelCatalogue"/> offers from the manifest, installed one after the other, smallest first, on a
/// background task, so a frame never waits for the network or the disk. The screens read <see cref="Progress"/> (an immutable snapshot, replaced as the task moves on)
/// and call <see cref="Start"/> and <see cref="Cancel"/>. Nothing starts until <see cref="Start"/>: the game downloads when the player asks. Each model is installed by
/// <see cref="ModelInstaller"/>; this class keeps the order, the states and the one-line-per-model log.
/// </summary>
public sealed class SpeechModelDownloader : ISpeechModelDownloads, IDisposable
{
    private readonly string _root;
    private readonly ModelManifest _manifest;
    private readonly HttpClient _http;
    private readonly Action<string> _log;
    private readonly object _gate = new();
    private readonly SpeechModelEntry[] _models;
    private ModelDownloadProgress[] _progress;
    private CancellationTokenSource? _cancel;
    private Task _running = Task.CompletedTask;

    /// <summary>Creates the downloads of a models folder over a manifest.</summary>
    /// <param name="modelsRoot">The models folder the models are installed in.</param>
    /// <param name="manifest">The models manifest (its archives' URLs, sizes and SHA-256 hashes).</param>
    /// <param name="log">The console's line for each step.</param>
    /// <param name="handler">The HTTP handler, or <see langword="null"/> for the real network (a test passes a fake one).</param>
    public SpeechModelDownloader(string modelsRoot, ModelManifest manifest, Action<string> log, HttpMessageHandler? handler = null)
    {
        ArgumentException.ThrowIfNullOrEmpty(modelsRoot);
        ArgumentNullException.ThrowIfNull(manifest);
        ArgumentNullException.ThrowIfNull(log);
        _root = modelsRoot;
        _manifest = manifest;
        _log = log;
        // No user agent, no cookies, no credentials: a request carries only the manifest's address (and the Range header of a resume). The body is large, so there is no
        // overall timeout; the installer times out a connection that goes silent.
        _http = new HttpClient(handler ?? new SocketsHttpHandler { UseCookies = false, UseProxy = true, AutomaticDecompression = System.Net.DecompressionMethods.None }, disposeHandler: true)
        {
            Timeout = Timeout.InfiniteTimeSpan,
        };
        _models = [.. SpeechModelCatalogue.For(manifest)];
        _progress = [.. _models.Select(m => Directory.Exists(Path.Combine(modelsRoot, m.Id))
            ? new ModelDownloadProgress(m.Id, ModelDownloadStatus.Installed, m.Bytes, m.Bytes)
            : new ModelDownloadProgress(m.Id, ModelDownloadStatus.Missing, 0, m.Bytes))];
    }

    /// <inheritdoc />
    public IReadOnlyList<SpeechModelEntry> Models => _models;

    /// <inheritdoc />
    public IReadOnlyList<ModelDownloadProgress> Progress => Volatile.Read(ref _progress);

    /// <summary>The task of the download that runs, or a finished one (a test awaits it; the screens never do).</summary>
    public Task Completion
    {
        get
        {
            lock (_gate)
            {
                return _running;
            }
        }
    }

    /// <summary>
    /// The downloads of this run, or <see langword="null"/> when the manifest cannot be found (the Speech tab then says there is nothing to download): the models folder is
    /// <c>VOCATERRA_MODELS_DIR</c> or else the game's own, and the manifest is the one in that folder or the one next to the game.
    /// </summary>
    /// <param name="log">The console's line for each step.</param>
    public static SpeechModelDownloader? Create(Action<string> log)
    {
        ArgumentNullException.ThrowIfNull(log);
        try
        {
            if (ModelsFolder.Resolve(Environment.GetEnvironmentVariable, UserFolders.Models) is not { } folder)
            {
                return null;
            }

            var manifest = SpeechEngine.LoadManifest(folder.Root, Environment.GetEnvironmentVariable);
            if (manifest is null)
            {
                log("speech models: no models manifest found, so no download is offered");
                return null;
            }

            log($"speech models: folder {folder.Root}{(folder.FromVariable ? " (VOCATERRA_MODELS_DIR)" : string.Empty)}");
            return new SpeechModelDownloader(folder.Root, manifest, log);
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException or System.Text.Json.JsonException)
        {
            log($"speech models: the manifest could not be read ({ex.Message}), so no download is offered");
            return null;
        }
    }

    /// <inheritdoc />
    public void Start()
    {
        lock (_gate)
        {
            if (!_running.IsCompleted || _models.Length == 0)
            {
                return;
            }

            var source = new CancellationTokenSource();
            _cancel?.Dispose();
            _cancel = source;
            for (var i = 0; i < _models.Length; i++)
            {
                if (_progress[i].Status != ModelDownloadStatus.Installed)
                {
                    Set(i, new ModelDownloadProgress(_models[i].Id, ModelDownloadStatus.Queued, 0, _models[i].Bytes));
                }
            }

            var token = source.Token;
            _running = Task.Run(() => RunAsync(token), CancellationToken.None);
        }
    }

    /// <inheritdoc />
    public void Cancel()
    {
        lock (_gate)
        {
            _cancel?.Cancel();
        }
    }

    /// <summary>Stops a running download and frees the client. The partial file stays for the next run.</summary>
    public void Dispose()
    {
        Cancel();
        try
        {
            _ = _running.Wait(TimeSpan.FromSeconds(2));
        }
        catch (AggregateException)
        {
            // the task ended with a failure that its states already hold
        }

        _http.Dispose();
        _cancel?.Dispose();
    }

    private async Task RunAsync(CancellationToken cancellation)
    {
        for (var i = 0; i < _models.Length; i++)
        {
            if (_progress[i].Status == ModelDownloadStatus.Installed)
            {
                continue;
            }

            var entry = _manifest.Find(_models[i].Id)!;
            var index = i;
            try
            {
                await ModelInstaller.InstallAsync(entry, _root, _http, progress => Set(index, progress), _log, cancellation).ConfigureAwait(false);
                Set(i, new ModelDownloadProgress(entry.Id, ModelDownloadStatus.Installed, _models[i].Bytes, _models[i].Bytes));
            }
            catch (OperationCanceledException)
            {
                _log($"speech model {entry.Id}: cancelled; what was downloaded is kept for the next try");
                ResetUnfinished();
                return;
            }
            catch (ModelInstallException ex)
            {
                Fail(i, entry.Id, ex.Kind, ex.Message);
                return;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // Whatever else goes wrong on this task must not leave the screens showing a download that never ends.
                Fail(i, entry.Id, ModelDownloadError.Network, ex.ToString());
                return;
            }
        }
    }

    private void Fail(int index, string id, ModelDownloadError kind, string detail)
    {
        _log($"speech model {id}: failed ({kind}): {detail}");
        Set(index, new ModelDownloadProgress(id, ModelDownloadStatus.Failed, 0, _models[index].Bytes, kind, detail));
        ResetUnfinished(keepFailure: true);
    }

    // After a cancel or a failure the models that were queued are plain missing again; a failed one keeps its state, so the screen can offer the retry.
    private void ResetUnfinished(bool keepFailure = false)
    {
        for (var i = 0; i < _models.Length; i++)
        {
            var status = _progress[i].Status;
            if (status == ModelDownloadStatus.Installed || (keepFailure && status == ModelDownloadStatus.Failed))
            {
                continue;
            }

            Set(i, new ModelDownloadProgress(_models[i].Id, ModelDownloadStatus.Missing, 0, _models[i].Bytes));
        }
    }

    private void Set(int index, ModelDownloadProgress value)
    {
        lock (_gate)
        {
            var next = (ModelDownloadProgress[])_progress.Clone();
            next[index] = value;
            Volatile.Write(ref _progress, next);
        }
    }
}
