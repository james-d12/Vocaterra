using Vocaterra.Nlp.Content;

namespace Vocaterra.Game.Core.Content;

/// <summary>
/// Where the game's content lives: the bundle folder (<c>content/game-v1</c>), the content root that holds it (<c>content</c>), and the paths
/// beside the bundle that the game, the host and the tools read (the locale bundle, the grammar strings, the speech index, the phrase sheet and
/// the JSON Schemas). This is the one place that spells the layout (CL01, docs/game/content-layers-plan.md): a move of the layout (CL12) changes
/// this file and the tests' shared locator, not every call site. The environment variable <see cref="DirectoryVariable"/> names the content root, or
/// (its older meaning, which still works) a bundle folder.
/// </summary>
/// <remarks>
/// CL11: the game reads its content through an <see cref="IBundleSource"/>, which <see cref="Open"/> builds in this one place: a <see cref="LayoutSource"/>
/// when the content root holds <see cref="LayoutFileName"/>, otherwise a <see cref="DirectorySource"/> on the bundle folder. Nothing else checks for the
/// layout file. The locale bundle (outside the game bundle and its hash) is a source of its own, found through the same root (<see cref="GameContentRoot.OpenLocale"/>).
/// </remarks>
public static class GameContentPaths
{
    /// <summary>
    /// The environment variable that overrides the search. It names the content root (a folder with <see cref="LayoutFileName"/>, or one that holds
    /// <c>game-v1</c>) or, as since before CL01, a bundle folder (a folder with a manifest and no layout file).
    /// </summary>
    public const string DirectoryVariable = "VOCATERRA_CONTENT_DIR";

    /// <summary>The bundle folder relative to the repository root.</summary>
    public const string RelativeBundleDirectory = "content/game-v1";

    /// <summary>The content root relative to the repository root.</summary>
    public const string RelativeContentRoot = "content";

    /// <summary>The layout file at the content root: its presence makes the root a layered one (<see cref="LayoutSource"/>); CL12 writes it.</summary>
    public const string LayoutFileName = "layout.json";

    /// <summary>
    /// The locale bundle's own layout file at the content root, when its files are laid out in layers too (a second <see cref="LayoutSource"/>: the locale
    /// is a bundle with its own manifest and hash, so it cannot share the game's layout). Without it the locale is the folder <see cref="LocaleFolderName"/>.
    /// </summary>
    public const string LocaleLayoutFileName = "locale-layout.json";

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
    /// The path the game's content search finds: the one in <see cref="DirectoryVariable"/> if it is set (and exists), otherwise the content root (when
    /// it holds <see cref="LayoutFileName"/>) or the bundle folder with a manifest found by walking up from the executable's folder and then from the
    /// current directory. Returns <see langword="null"/> when there is none. <see cref="Open"/> turns the path into a source.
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

    /// <summary>
    /// The first content found by walking up from <paramref name="start"/>: a <c>content</c> folder with <see cref="LayoutFileName"/> (the root is returned)
    /// or one with a bundle folder that has a manifest (the bundle folder is returned); <see langword="null"/> when there is none.
    /// </summary>
    /// <remarks>The walk ignores <see cref="DirectoryVariable"/>; <see cref="LocateBundle"/> is the search the game uses.</remarks>
    public static string? FindBundle(string start)
    {
        ArgumentNullException.ThrowIfNull(start);
        var directory = new DirectoryInfo(start);
        while (directory is not null)
        {
            var root = Path.Combine(directory.FullName, RelativeContentRoot);
            if (File.Exists(Path.Combine(root, LayoutFileName)))
            {
                return root;
            }

            var candidate = Path.Combine(directory.FullName, "content", "game-v1");
            if (File.Exists(Path.Combine(candidate, ManifestFileName)))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        return null;
    }

    /// <summary>
    /// Opens the content that <paramref name="path"/> names, or the one <see cref="LocateBundle"/> finds when it is <see langword="null"/>. A folder with
    /// <see cref="LayoutFileName"/> is a content root read through its layout; a folder with a manifest is a bundle folder (the root is its parent);
    /// a folder that holds a <c>game-v1</c> bundle is a root without a layout; any other folder is taken as a bundle folder, and the load reports what is wrong with it.
    /// </summary>
    /// <exception cref="DirectoryNotFoundException">No folder was named and none was found, or the bundle folder does not exist.</exception>
    /// <exception cref="ContentValidationException">The layout file is refused (the problems name the files).</exception>
    public static GameContentRoot Open(string? path = null)
    {
        var chosen = path ?? LocateBundle();
        if (chosen is null)
        {
            throw new DirectoryNotFoundException($"The content was not found. Run from inside the repository or set {DirectoryVariable} (a content root or a bundle folder).");
        }

        var full = Path.GetFullPath(chosen);
        var layout = Path.Combine(full, LayoutFileName);
        if (File.Exists(layout))
        {
            return new GameContentRoot(full, LayoutSource.Open(layout, full), layered: true);
        }

        var inside = Path.Combine(full, "game-v1");
        if (!File.Exists(Path.Combine(full, ManifestFileName)) && File.Exists(Path.Combine(inside, ManifestFileName)))
        {
            return new GameContentRoot(full, new DirectorySource(inside), layered: false);
        }

        return new GameContentRoot(ContentRoot(full), new DirectorySource(full), layered: false);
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
