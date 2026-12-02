namespace Vocaterra.Game.Core.Content;

/// <summary>
/// Where the game's content lives: the bundle folder (<c>content/game-v1</c>), the content root that holds it (<c>content</c>), and the paths
/// beside the bundle that the game, the host and the tools read (the locale bundle, the grammar strings, the speech index, the phrase sheet and
/// the JSON Schemas). This is the one place that spells the layout (CL01, docs/game/content-layers-plan.md): a move of the layout (CL12) changes
/// this file and the tests' shared locator, not every call site. The environment variable <see cref="DirectoryVariable"/> names the bundle folder.
/// </summary>
public static class GameContentPaths
{
    /// <summary>The environment variable that names a bundle folder and overrides the search (its meaning is unchanged since before CL01).</summary>
    public const string DirectoryVariable = "VOCATERRA_CONTENT_DIR";

    /// <summary>The bundle folder relative to the repository root.</summary>
    public const string RelativeBundleDirectory = "content/game-v1";

    /// <summary>The content root relative to the repository root.</summary>
    public const string RelativeContentRoot = "content";

    /// <summary>The name of the bundle's manifest, which marks a bundle folder when the search looks for one.</summary>
    public const string ManifestFileName = "manifest.json";

    /// <summary>The folder of the support language's bundle, beside the game's bundle (<c>content/locale</c>).</summary>
    public const string LocaleFolderName = "locale";

    /// <summary>The folder of the grammar check's strings, cache and waivers, in the content root (<c>content/grammar</c>).</summary>
    public const string GrammarFolderName = "grammar";

    /// <summary>The folder of the JSON Schemas, in the content root (<c>content/schema</c>).</summary>
    public const string SchemaFolderName = "schema";

    /// <summary>The phrase sheet, in the content root (<c>content/PHRASES.md</c>).</summary>
    public const string PhrasesFileName = "PHRASES.md";

    /// <summary>The speech index, in the content root (<c>content/speech-index.json</c>).</summary>
    public const string SpeechIndexFileName = "speech-index.json";

    /// <summary>The speech index relative to the repository root (<c>content/speech-index.json</c>), for a tool's default.</summary>
    public static string RelativeSpeechIndexPath => Path.Combine(RelativeContentRoot, SpeechIndexFileName);

    /// <summary>
    /// The bundle folder: the one in <see cref="DirectoryVariable"/> if it is set (and exists), otherwise the first bundle folder with a manifest
    /// found by walking up from the executable's folder and then from the current directory. Returns <see langword="null"/> when there is none.
    /// </summary>
    public static string? LocateBundle()
    {
        var fromEnvironment = Environment.GetEnvironmentVariable(DirectoryVariable);
        if (!string.IsNullOrWhiteSpace(fromEnvironment))
        {
            return System.IO.Directory.Exists(fromEnvironment) ? Path.GetFullPath(fromEnvironment) : null;
        }

        return FindBundle(AppContext.BaseDirectory) ?? FindBundle(System.IO.Directory.GetCurrentDirectory());
    }

    /// <summary>The first bundle folder with a manifest found by walking up from <paramref name="start"/>, or <see langword="null"/>.</summary>
    /// <remarks>The walk ignores <see cref="DirectoryVariable"/>; <see cref="LocateBundle"/> is the search the game uses.</remarks>
    public static string? FindBundle(string start)
    {
        ArgumentNullException.ThrowIfNull(start);
        var directory = new DirectoryInfo(start);
        while (directory is not null)
        {
            var candidate = Path.Combine(directory.FullName, "content", "game-v1");
            if (File.Exists(Path.Combine(candidate, ManifestFileName)))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        return null;
    }

    /// <summary>The content root that holds <paramref name="bundleDirectory"/>: its parent folder (<c>content</c>).</summary>
    /// <exception cref="DirectoryNotFoundException">The bundle folder has no parent.</exception>
    public static string ContentRoot(string bundleDirectory)
    {
        ArgumentNullException.ThrowIfNull(bundleDirectory);
        return System.IO.Directory.GetParent(Path.GetFullPath(bundleDirectory))?.FullName
            ?? throw new DirectoryNotFoundException($"{bundleDirectory} has no parent folder for the content root.");
    }

    /// <summary>The locale bundle's folder beside the game bundle <paramref name="bundleDirectory"/> (<c>content/locale</c>).</summary>
    public static string LocaleDirectory(string bundleDirectory) => Path.Combine(ContentRoot(bundleDirectory), LocaleFolderName);

    /// <summary>The grammar folder beside the game bundle (<c>content/grammar</c>).</summary>
    public static string GrammarDirectory(string bundleDirectory) => Path.Combine(ContentRoot(bundleDirectory), GrammarFolderName);

    /// <summary>The JSON Schemas' folder beside the game bundle (<c>content/schema</c>).</summary>
    public static string SchemaDirectory(string bundleDirectory) => Path.Combine(ContentRoot(bundleDirectory), SchemaFolderName);

    /// <summary>The phrase sheet beside the game bundle (<c>content/PHRASES.md</c>).</summary>
    public static string PhrasesPath(string bundleDirectory) => Path.Combine(ContentRoot(bundleDirectory), PhrasesFileName);

    /// <summary>The speech index beside the game bundle (<c>content/speech-index.json</c>).</summary>
    public static string SpeechIndexPath(string bundleDirectory) => Path.Combine(ContentRoot(bundleDirectory), SpeechIndexFileName);
}
