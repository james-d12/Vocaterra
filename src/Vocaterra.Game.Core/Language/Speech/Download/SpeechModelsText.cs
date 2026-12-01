namespace Vocaterra.Game.Core.Language.Speech.Download;

/// <summary>The interface words the speech models' download asks the locale for (<c>ui.&lt;key&gt;</c>), in one list so that the locale check (<c>LocaleText.UiKeys</c>) holds a locale to every one.</summary>
public static class SpeechModelsText
{
    /// <summary>Every <c>ui.</c> key of the Speech tab and of the mic check's download offer.</summary>
    public static IReadOnlyList<string> UiKeys { get; } =
    [
        "subSpeech", "speechNote", "speechNoManifest", "speechRoleVoice", "speechProgressLabel", "speechActionLabel",
        "speechStatusInstalled", "speechStatusMissing", "speechStatusQueued", "speechStatusDownloading", "speechStatusVerifying", "speechStatusInstalling", "speechStatusFailed",
        "speechActionDownload", "speechActionCancel", "speechActionRetry", "speechActionDone", "speechActionNone", "speechProgress",
        "speechErrorNetwork", "speechErrorChecksum", "speechErrorArchive", "speechErrorDisk",
        "micOffer", "micDownload",
    ];
}
