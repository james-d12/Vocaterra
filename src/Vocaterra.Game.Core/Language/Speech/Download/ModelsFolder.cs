using Vocaterra.Nlp.Asr.Models;

namespace Vocaterra.Game.Core.Language.Speech.Download;

/// <summary>Where the speech models are looked for in a run, and whether the player named the folder.</summary>
/// <param name="Root">The models folder.</param>
/// <param name="FromVariable">Whether <c>VOCATERRA_MODELS_DIR</c> (or the legacy <c>SLG_MODELS_DIR</c>) named it; otherwise it is the game's own folder.</param>
public readonly record struct ModelsFolderChoice(string Root, bool FromVariable);

/// <summary>
/// The speech models folder of the game (G03): the folder named by <c>VOCATERRA_MODELS_DIR</c> (the legacy <c>SLG_MODELS_DIR</c> after it) when it is set and not blank,
/// else the <c>models</c> folder of the game's per-user data folder, beside the saves. A pure function of what it is given: the variable reader and the folders come
/// from the caller, so a test never reads the real environment or the real home folder.
/// </summary>
public static class ModelsFolder
{
    /// <summary>The name of the models folder inside the game's data folder.</summary>
    public const string FolderName = "models";

    /// <summary>The game's own models folder inside its data folder.</summary>
    /// <param name="dataRoot">The game's per-user data folder (the one the saves folder is in).</param>
    public static string Default(string dataRoot)
    {
        ArgumentException.ThrowIfNullOrEmpty(dataRoot);
        return Path.Combine(dataRoot, FolderName);
    }

    /// <summary>The folder to look in: the variable's when it names one, else <paramref name="defaultFolder"/>, else <see langword="null"/>.</summary>
    /// <param name="getVariable">The environment's variable reader.</param>
    /// <param name="defaultFolder">The game's own models folder (<see cref="Default"/>), or <see langword="null"/> to look nowhere but at the variable (a test, a tool).</param>
    public static ModelsFolderChoice? Resolve(Func<string, string?> getVariable, string? defaultFolder)
    {
        ArgumentNullException.ThrowIfNull(getVariable);
        if (ModelStore.RootFromEnvironment(getVariable) is { } named)
        {
            return new ModelsFolderChoice(named, FromVariable: true);
        }

        return string.IsNullOrWhiteSpace(defaultFolder) ? null : new ModelsFolderChoice(defaultFolder, FromVariable: false);
    }
}
