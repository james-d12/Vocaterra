using Vocaterra.Nlp.Content;

namespace Vocaterra.Nlp.Testing;

/// <summary>
/// Finds the game's one content bundle, <c>content/game-v1</c>, and loads it once per test process. The search is the game's own rule
/// (<c>Vocaterra.Game.Core</c>'s <c>GameContentPaths.LocateBundle</c>, which the core's tests cannot reference): the folder named by
/// <c>VOCATERRA_CONTENT_DIR</c> when it is set, otherwise the first <c>content/game-v1</c> with a manifest found by walking up from the test
/// assembly's folder. The bundle is 38 MB, mostly <c>speech/*.wav</c>, so no test project copies it to its output folder, and a load reads, hashes
/// and parses all of it. One source file, linked into every core test project that reads the bundle
/// (docs/nlp/adr/0009-core-and-game-boundary.md, R02; the locator of CL01 in docs/game/content-layers-plan.md).
/// </summary>
internal static class GameBundleLocator
{
    /// <summary>The environment variable that names a bundle folder and overrides the search (the game's, unchanged).</summary>
    public const string DirectoryVariable = "VOCATERRA_CONTENT_DIR";

    /// <summary>The bundle folder the tests read.</summary>
    public static string Directory { get; } = Find();

    /// <summary>The content root that holds the bundle folder (the bundle's parent folder, <c>content</c>).</summary>
    public static string ContentRoot { get; } = Path.GetDirectoryName(Directory) ?? throw new DirectoryNotFoundException(Directory + " has no parent folder.");

    // Declared after Directory, so that the nullable analysis of the initializers sees it set.
    private static readonly Lazy<ContentBundle> Loaded = new(() => SpanishContent.Load(Directory));

    /// <summary>
    /// The bundle, loaded on first use with every hash verified (the loader's default) and the Spanish pack registered, and shared by every test of the
    /// process. A test that needs other load options, or a damaged copy, loads its own (<c>TempBundle</c>).
    /// </summary>
    public static ContentBundle Bundle => Loaded.Value;

    private static string Find()
    {
        var fromEnvironment = Environment.GetEnvironmentVariable(DirectoryVariable);
        if (!string.IsNullOrWhiteSpace(fromEnvironment))
        {
            return System.IO.Directory.Exists(fromEnvironment)
                ? Path.GetFullPath(fromEnvironment)
                : throw new DirectoryNotFoundException(DirectoryVariable + " names " + fromEnvironment + ", which is not a folder.");
        }

        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidate = Path.Combine(directory.FullName, "content", "game-v1");
            if (File.Exists(Path.Combine(candidate, "manifest.json")))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException("content/game-v1/manifest.json was not found above " + AppContext.BaseDirectory + ".");
    }
}
