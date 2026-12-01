using Vocaterra.Nlp.Asr.Models;

namespace Vocaterra.Game.Core.Language.Speech.Download;

/// <summary>
/// The models the game offers to download (G03), chosen from the models manifest. A model is offered when it has a downloadable archive and its role is one the
/// player's game reads: <see cref="PlayerRoles"/>. Today that is the Vosk model alone (the player's voice, which is what the mic check and the speech buttons need).
/// The open recognizer (Parakeet) is read by the command-line tools only, and Kokoro's voices are pre-rendered into the bundle's speech folder, so the game
/// loads Kokoro only for the scripted <c>--speak</c> lines; both stay with <c>scripts/fetch-models.sh</c>. Adding a role to the list offers every manifest model of
/// that role (and needs a label key for it in <see cref="RoleKey"/> and the locale).
/// </summary>
public static class SpeechModelCatalogue
{
    /// <summary>The manifest roles the game offers to download.</summary>
    public static IReadOnlyList<string> PlayerRoles { get; } = [ModelRoles.AsrConstrained];

    /// <summary>The offered models of a manifest, smallest archive first (ties by id).</summary>
    /// <param name="manifest">The models manifest.</param>
    public static IReadOnlyList<SpeechModelEntry> For(ModelManifest manifest)
    {
        ArgumentNullException.ThrowIfNull(manifest);
        return
        [
            .. manifest.Models
                .Where(static m => m.Archive is not null && PlayerRoles.Contains(m.Role, StringComparer.Ordinal))
                .Select(static m => new SpeechModelEntry(m.Id, m.Role, m.Name, m.Archive!.Bytes ?? 0))
                .OrderBy(static e => e.Bytes)
                .ThenBy(static e => e.Id, StringComparer.Ordinal),
        ];
    }

    /// <summary>The locale key (<c>ui.&lt;key&gt;</c>) of what a model gives the player, by its role.</summary>
    /// <param name="role">The manifest role, one of <see cref="PlayerRoles"/>.</param>
    public static string RoleKey(string role) => role switch
    {
        ModelRoles.AsrConstrained => "speechRoleVoice",
        _ => throw new ArgumentOutOfRangeException(nameof(role), role, "The game offers no model of this role."),
    };
}
