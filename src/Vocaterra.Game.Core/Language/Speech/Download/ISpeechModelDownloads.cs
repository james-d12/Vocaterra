namespace Vocaterra.Game.Core.Language.Speech.Download;

/// <summary>
/// The speech models' downloads as the screens see them (G03): what is on offer, what is going on, and the two things a player can do. The game's
/// implementation (<c>SpeechModelDownloader</c> in <c>Vocaterra.Game</c>) works on a background task; every member here is safe to call from the game thread
/// and never blocks.
/// </summary>
public interface ISpeechModelDownloads
{
    /// <summary>The models on offer, smallest first. Empty when no models manifest was found (nothing can be downloaded).</summary>
    IReadOnlyList<SpeechModelEntry> Models { get; }

    /// <summary>The state of each model of <see cref="Models"/>, in the same order, as of now.</summary>
    IReadOnlyList<ModelDownloadProgress> Progress { get; }

    /// <summary>Starts downloading every model that is not installed, smallest first. Does nothing while a download runs.</summary>
    void Start();

    /// <summary>Stops the download that is running. The partial file stays, so a later <see cref="Start"/> resumes it.</summary>
    void Cancel();
}
