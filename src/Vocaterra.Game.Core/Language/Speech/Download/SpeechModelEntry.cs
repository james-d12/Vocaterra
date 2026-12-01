namespace Vocaterra.Game.Core.Language.Speech.Download;

/// <summary>One model the game offers to download: its manifest row, with what the player gets from it.</summary>
/// <param name="Id">The model's id in the manifest (and its folder name).</param>
/// <param name="Role">The manifest role (<c>asr-constrained</c>: the player's voice).</param>
/// <param name="Name">The model's name in the manifest.</param>
/// <param name="Bytes">The archive's size in bytes (0 when the manifest does not pin it).</param>
public sealed record SpeechModelEntry(string Id, string Role, string Name, long Bytes);
