using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using Vocaterra.Game.Core.Language.Speech.Download;
using Vocaterra.Nlp.Asr.Models;

namespace Vocaterra.Game.Models;

/// <summary>
/// Installs one speech model from its manifest entry (G03), the way <c>scripts/fetch-models.sh</c> does, but resumable and atomic: the archive is downloaded into
/// <c>&lt;models&gt;/.staging/&lt;id&gt;/</c> (a partial file there is resumed with an HTTP Range request when the server supports it), its SHA-256 is checked against the
/// manifest, it is unpacked next to it, every listed file's SHA-256 is checked, and only then is the model's folder renamed into place, so a half-finished model never
/// looks installed. A file the manifest does not pin (a null SHA-256) is accepted and counted as unpinned. Requests go to the manifest's <c>source</c> only (and the
/// redirects it answers with), with no header of the player's: the client sends no user agent, no cookies and no credentials.
/// </summary>
public static class ModelInstaller
{
    /// <summary>The staging folder inside the models folder; a leading dot keeps it out of the way of the model folders.</summary>
    public const string StagingFolder = ".staging";

    private const int BufferSize = 81920;
    private const long ReportEveryBytes = 256 * 1024;
    private static readonly TimeSpan IdleTimeout = TimeSpan.FromSeconds(60);

    /// <summary>The file a model's archive is downloaded into (the partial file of a download that was cut off).</summary>
    /// <param name="modelsRoot">The models folder.</param>
    /// <param name="entry">The model.</param>
    public static string PartialPath(string modelsRoot, ModelEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        var tag = entry.Archive?.Sha256 is { } sha ? sha[..16] : "unpinned";
        return Path.Combine(modelsRoot, StagingFolder, entry.Id, $"archive-{tag}.part");
    }

    /// <summary>Downloads, verifies and installs a model. Returns when <c>&lt;models&gt;/&lt;id&gt;</c> is in place.</summary>
    /// <param name="entry">The model, with its archive.</param>
    /// <param name="modelsRoot">The models folder.</param>
    /// <param name="http">The client to download with.</param>
    /// <param name="report">Told of each change of state (the archive's bytes so far, then checking, then installing).</param>
    /// <param name="log">The console's line for each step.</param>
    /// <param name="cancellation">Stops the install; a partial download stays for the next try, a half-unpacked folder is deleted.</param>
    /// <exception cref="ModelInstallException">The install failed; <see cref="ModelInstallException.Kind"/> says how.</exception>
    /// <exception cref="OperationCanceledException">The player cancelled.</exception>
    public static async Task InstallAsync(ModelEntry entry, string modelsRoot, HttpClient http, Action<ModelDownloadProgress> report, Action<string> log, CancellationToken cancellation)
    {
        ArgumentNullException.ThrowIfNull(entry);
        ArgumentException.ThrowIfNullOrEmpty(modelsRoot);
        ArgumentNullException.ThrowIfNull(http);
        ArgumentNullException.ThrowIfNull(report);
        ArgumentNullException.ThrowIfNull(log);
        var archive = entry.Archive ?? throw new ModelInstallException(ModelDownloadError.Archive, $"{entry.Id} has no downloadable archive in the manifest.");
        var total = archive.Bytes ?? 0;
        var work = Path.Combine(modelsRoot, StagingFolder, entry.Id);
        var part = PartialPath(modelsRoot, entry);
        try
        {
            _ = Directory.CreateDirectory(work);
            foreach (var stale in Directory.EnumerateFiles(work, "*.part").Where(f => !string.Equals(f, part, StringComparison.Ordinal)))
            {
                File.Delete(stale); // the manifest moved on: a partial of another archive is of no use
            }

            await DownloadAsync(entry, archive, http, part, total, report, log, cancellation).ConfigureAwait(false);
            report(new ModelDownloadProgress(entry.Id, ModelDownloadStatus.Verifying, total, total));
            Verify(entry, archive, part, log, cancellation);
            report(new ModelDownloadProgress(entry.Id, ModelDownloadStatus.Installing, total, total));
            var unpacked = Unpack(entry, archive, part, work, cancellation);
            VerifyFiles(entry, unpacked, log, cancellation);
            Place(entry, modelsRoot, unpacked, work);
            log($"speech model {entry.Id}: installed in {Path.Combine(modelsRoot, entry.Id)}");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new ModelInstallException(ModelDownloadError.Disk, ex.Message, ex);
        }

        // The staging folder of a finished install holds nothing that is needed: the model is in place and the archive was checked.
        TryDelete(work);
    }

    // The archive into the partial file: from its end when it exists and the server agrees, else from the start.
    private static async Task DownloadAsync(ModelEntry entry, ModelArchive archive, HttpClient http, string part, long total, Action<ModelDownloadProgress> report, Action<string> log, CancellationToken cancellation)
    {
        if (!Uri.TryCreate(entry.Source, UriKind.Absolute, out var source) || source.Scheme != Uri.UriSchemeHttps)
        {
            throw new ModelInstallException(ModelDownloadError.Network, $"{entry.Id}: the manifest's source is not an https address.");
        }

        var have = File.Exists(part) ? new FileInfo(part).Length : 0;
        if (total > 0 && have > total)
        {
            File.Delete(part);
            have = 0;
        }

        if (total > 0 && have == total)
        {
            log($"speech model {entry.Id}: the archive is already here ({have} bytes)");
            return;
        }

        for (var attempt = 0; attempt < 2; attempt++)
        {
            report(new ModelDownloadProgress(entry.Id, ModelDownloadStatus.Downloading, have, total));
            using var request = new HttpRequestMessage(HttpMethod.Get, source);
            if (have > 0)
            {
                request.Headers.Range = new RangeHeaderValue(have, null);
            }

            log(have > 0 ? $"speech model {entry.Id}: resuming {source.Host} at byte {have}" : $"speech model {entry.Id}: downloading from {source.Host}");
            using var idle = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
            HttpResponseMessage response;
            try
            {
                idle.CancelAfter(IdleTimeout);
                response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, idle.Token).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is HttpRequestException or IOException || (ex is OperationCanceledException && !cancellation.IsCancellationRequested))
            {
                throw new ModelInstallException(ModelDownloadError.Network, $"{entry.Id}: {ex.Message}", ex);
            }

            using (response)
            {
                if (response.StatusCode == HttpStatusCode.RequestedRangeNotSatisfiable && have > 0)
                {
                    File.Delete(part); // the partial is not a prefix of what the server has: start again from the start
                    have = 0;
                    continue;
                }

                if (!response.IsSuccessStatusCode)
                {
                    throw new ModelInstallException(ModelDownloadError.Network, $"{entry.Id}: the server answered {(int)response.StatusCode}.");
                }

                var resumed = response.StatusCode == HttpStatusCode.PartialContent;
                if (resumed && response.Content.Headers.ContentRange?.From != have)
                {
                    File.Delete(part);
                    have = 0;
                    continue;
                }

                if (!resumed && have > 0)
                {
                    log($"speech model {entry.Id}: the server does not resume; starting again");
                    have = 0;
                }

                await CopyAsync(entry, response, part, resumed, have, total, report, idle, cancellation).ConfigureAwait(false);
                return;
            }
        }

        throw new ModelInstallException(ModelDownloadError.Network, $"{entry.Id}: the server would not give the archive.");
    }

    private static async Task CopyAsync(ModelEntry entry, HttpResponseMessage response, string part, bool append, long have, long total, Action<ModelDownloadProgress> report, CancellationTokenSource idle, CancellationToken cancellation)
    {
        Stream body;
        try
        {
            body = await response.Content.ReadAsStreamAsync(cancellation).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException)
        {
            throw new ModelInstallException(ModelDownloadError.Network, $"{entry.Id}: {ex.Message}", ex);
        }

        await using (body)
        {
            await using var target = new FileStream(part, append ? FileMode.Append : FileMode.Create, FileAccess.Write, FileShare.Read, BufferSize, useAsync: true);
            var buffer = new byte[BufferSize];
            var sinceReport = 0L;
            while (true)
            {
                int read;
                try
                {
                    idle.CancelAfter(IdleTimeout);
                    read = await body.ReadAsync(buffer, idle.Token).ConfigureAwait(false);
                }
                catch (Exception ex) when (ex is HttpRequestException or IOException || (ex is OperationCanceledException && !cancellation.IsCancellationRequested))
                {
                    await target.FlushAsync(CancellationToken.None).ConfigureAwait(false); // what arrived stays for the resume
                    throw new ModelInstallException(ModelDownloadError.Network, $"{entry.Id}: the connection broke at byte {have}: {ex.Message}", ex);
                }

                if (read == 0)
                {
                    break;
                }

                await target.WriteAsync(buffer.AsMemory(0, read), cancellation).ConfigureAwait(false);
                have += read;
                sinceReport += read;
                if (sinceReport >= ReportEveryBytes)
                {
                    sinceReport = 0;
                    report(new ModelDownloadProgress(entry.Id, ModelDownloadStatus.Downloading, have, total));
                }
            }

            await target.FlushAsync(cancellation).ConfigureAwait(false);
        }

        if (total > 0 && have < total)
        {
            throw new ModelInstallException(ModelDownloadError.Network, $"{entry.Id}: the connection ended at byte {have} of {total}.");
        }

        report(new ModelDownloadProgress(entry.Id, ModelDownloadStatus.Downloading, have, total));
    }

    // The archive against the manifest: its size and its SHA-256. A bad file is deleted, so the next try downloads a new one.
    private static void Verify(ModelEntry entry, ModelArchive archive, string part, Action<string> log, CancellationToken cancellation)
    {
        var length = new FileInfo(part).Length;
        if (archive.Bytes is { } bytes && length != bytes)
        {
            File.Delete(part);
            throw new ModelInstallException(ModelDownloadError.Checksum, $"{entry.Id}: the archive is {length} bytes, the manifest says {bytes}; the download was deleted.");
        }

        if (archive.Sha256 is not { } expected)
        {
            log($"speech model {entry.Id}: warning: the archive's sha256 is not pinned in the manifest, so it was not verified");
            return;
        }

        cancellation.ThrowIfCancellationRequested();
        string actual;
        using (var stream = new FileStream(part, FileMode.Open, FileAccess.Read, FileShare.Read, BufferSize, FileOptions.SequentialScan))
        {
            actual = Convert.ToHexStringLower(SHA256.HashData(stream));
        }

        if (!string.Equals(actual, expected, StringComparison.Ordinal))
        {
            File.Delete(part);
            throw new ModelInstallException(ModelDownloadError.Checksum, $"{entry.Id}: the archive's sha256 is {actual}, the manifest says {expected}; the download was deleted.");
        }

        log($"speech model {entry.Id}: the archive's sha256 matches the manifest");
    }

    // The archive into <work>/extract; returns the model's own folder inside it.
    private static string Unpack(ModelEntry entry, ModelArchive archive, string part, string work, CancellationToken cancellation)
    {
        var extract = Path.Combine(work, "extract");
        TryDelete(extract);
        var limit = entry.Files.All(static f => f.Bytes is not null) ? entry.Files.Sum(static f => f.Bytes!.Value) + (64L << 20) : 16L << 30;
        try
        {
            ArchiveExtractor.Extract(part, archive.Format, extract, limit, cancellation);
        }
        catch (InvalidDataException ex)
        {
            TryDelete(extract);
            File.Delete(part); // an archive that is not an archive will not be one the next time
            throw new ModelInstallException(ModelDownloadError.Archive, $"{entry.Id}: {ex.Message}", ex);
        }
        catch (OperationCanceledException)
        {
            TryDelete(extract);
            throw;
        }

        var folder = Path.Combine(extract, entry.Id);
        if (!Directory.Exists(folder))
        {
            TryDelete(extract);
            throw new ModelInstallException(ModelDownloadError.Archive, $"{entry.Id}: the archive does not hold a top-level folder named {entry.Id}.");
        }

        return folder;
    }

    // Every listed file of the unpacked model against the manifest, with the core's own check (the one the engine's tests use).
    private static void VerifyFiles(ModelEntry entry, string unpackedFolder, Action<string> log, CancellationToken cancellation)
    {
        cancellation.ThrowIfCancellationRequested();
        var store = new ModelStore(Path.GetDirectoryName(unpackedFolder)!, new ModelManifest(ModelManifest.CurrentSchemaVersion, [entry]));
        var verification = store.Verify(entry.Id);
        var bad = verification.Files.FirstOrDefault(static f => f.Status is FileStatus.Missing or FileStatus.Corrupt);
        if (bad is not null)
        {
            TryDelete(Path.GetDirectoryName(unpackedFolder)!);
            throw new ModelInstallException(ModelDownloadError.Archive, $"{entry.Id}: {bad.Path} is {bad.Status.ToString().ToLowerInvariant()} after unpacking.");
        }

        var unpinned = verification.Files.Count(static f => f.Status == FileStatus.Unpinned);
        log($"speech model {entry.Id}: {verification.Files.Count - unpinned} files verified" + (unpinned > 0 ? $", {unpinned} unpinned (no sha256 in the manifest, not verified)" : string.Empty));
    }

    // The unpacked folder renamed into place (one rename on one volume, so there is no moment when the folder is half there); an older folder of the same id is set aside first
    // and put back when the rename fails.
    private static void Place(ModelEntry entry, string modelsRoot, string unpackedFolder, string work)
    {
        var target = Path.Combine(modelsRoot, entry.Id);
        var old = Path.Combine(work, "old");
        var movedOld = false;
        if (Directory.Exists(target))
        {
            TryDelete(old);
            Directory.Move(target, old);
            movedOld = true;
        }

        try
        {
            Directory.Move(unpackedFolder, target);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            if (movedOld && !Directory.Exists(target))
            {
                Directory.Move(old, target);
            }

            throw;
        }
    }

    private static void TryDelete(string folder)
    {
        try
        {
            if (Directory.Exists(folder))
            {
                Directory.Delete(folder, recursive: true);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // staging leftovers are cleaned the next time
        }
    }
}
