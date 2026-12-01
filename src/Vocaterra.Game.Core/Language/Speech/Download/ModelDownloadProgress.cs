namespace Vocaterra.Game.Core.Language.Speech.Download;

/// <summary>Why a model's last download try failed (G03); each has its own words in the locale (<c>ui.speechError*</c>).</summary>
public enum ModelDownloadError
{
    /// <summary>No failure.</summary>
    None,

    /// <summary>The connection failed or the server refused: the partial file is kept, a new try resumes it.</summary>
    Network,

    /// <summary>The archive's SHA-256 (or size) did not match the manifest: the file was deleted.</summary>
    Checksum,

    /// <summary>The archive was not a valid archive, held an unsafe entry, or its files did not match the manifest after unpacking: nothing was installed.</summary>
    Archive,

    /// <summary>The disk refused: no space, no permission.</summary>
    Disk,
}

/// <summary>The state of one model's download at a moment (G03).</summary>
/// <param name="Id">The model's id in the manifest.</param>
/// <param name="Status">Where the model is.</param>
/// <param name="BytesDone">Bytes of the archive on disk so far (a resumed download starts from the partial file's length).</param>
/// <param name="BytesTotal">The archive's size from the manifest, in bytes (0 when the manifest does not pin it).</param>
/// <param name="Error">Why the last try failed (only for <see cref="ModelDownloadStatus.Failed"/>).</param>
/// <param name="Detail">The failure's technical detail, for the console, or <see langword="null"/>.</param>
public sealed record ModelDownloadProgress(string Id, ModelDownloadStatus Status, long BytesDone, long BytesTotal, ModelDownloadError Error = ModelDownloadError.None, string? Detail = null)
{
    /// <summary>How much of the archive is here, 0 to 1 (0 when the size is not known; 1 once installed).</summary>
    public double Fraction => Status == ModelDownloadStatus.Installed ? 1 : BytesTotal <= 0 ? 0 : Math.Clamp(BytesDone / (double)BytesTotal, 0, 1);

    /// <summary>Whether the model is on its way (queued, downloading, verifying or installing).</summary>
    public bool IsBusy => Status is ModelDownloadStatus.Queued or ModelDownloadStatus.Downloading or ModelDownloadStatus.Verifying or ModelDownloadStatus.Installing;
}
