namespace Vocaterra.Game.Core.Language.Speech.Download;

/// <summary>Where one speech model is: not there, on its way, or installed (G03).</summary>
public enum ModelDownloadStatus
{
    /// <summary>The model is not installed and nothing is being done about it.</summary>
    Missing,

    /// <summary>The model waits for the ones before it to finish.</summary>
    Queued,

    /// <summary>The archive is being downloaded.</summary>
    Downloading,

    /// <summary>The archive is being checked against its pinned SHA-256.</summary>
    Verifying,

    /// <summary>The archive is being unpacked and its files checked.</summary>
    Installing,

    /// <summary>The model is in the models folder, complete and verified.</summary>
    Installed,

    /// <summary>The last try failed (<see cref="ModelDownloadProgress.Error"/> says why); a new try resumes where it can.</summary>
    Failed,
}
