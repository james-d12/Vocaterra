namespace Vocaterra.Game.Core.Language.Speech;

/// <summary>The buttons of the mic-check screen.</summary>
public enum MicCheckButton
{
    /// <summary><c>Seguir</c>: leave the screen after a pass.</summary>
    Continue,

    /// <summary><c>Otra vez</c>: try again.</summary>
    Retry,

    /// <summary><c>Saltar</c>: skip the check.</summary>
    Skip,

    /// <summary>Download the speech models (G03), offered when the voice is not installed.</summary>
    Download,

    /// <summary>Stop the download that is running.</summary>
    CancelDownload,

    /// <summary>Try the download again after it failed.</summary>
    RetryDownload,
}
