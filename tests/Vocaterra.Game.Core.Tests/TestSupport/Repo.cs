using Vocaterra.Game.Core.Content;
using Vocaterra.Game.Core.Session;

namespace Vocaterra.Game.Core.Tests.TestSupport;

/// <summary>
/// Finds files in the checkout and in the game's content bundle from the test's output folder. The bundle is the game's own locator's
/// (<see cref="GameBundle.ResolveDirectory"/>: <c>VOCATERRA_CONTENT_DIR</c> first, then the walk up); the layout's names come from
/// <see cref="GameContentPaths"/> and the host files from <see cref="GameFiles"/>, so the tests spell neither. The tests read the committed font and
/// the project's sources through <see cref="Path"/>, from the repository root.
/// </summary>
internal static class Repo
{
    /// <summary>The repository root: the folder above the content root of the bundle found from the test output.</summary>
    public static string Root { get; } = FindRoot();

    /// <summary>The game's bundle folder, the one the tests read (<see cref="GameBundle.ResolveDirectory"/>).</summary>
    public static string BundleDirectory { get; } = GameBundle.ResolveDirectory();

    /// <summary>A path under the repository root.</summary>
    public static string Path(params string[] parts) => System.IO.Path.Combine([Root, .. parts]);

    /// <summary>A path under the game's bundle folder; the parts are bundle-relative (<see cref="GameFiles"/>).</summary>
    public static string Bundle(params string[] parts) => System.IO.Path.Combine([BundleDirectory, .. parts]);

    /// <summary>A path under the bundle's JSON Schemas folder (<see cref="GameContentPaths.SchemaDirectory"/>).</summary>
    public static string Schema(params string[] parts) => System.IO.Path.Combine([GameContentPaths.SchemaDirectory(BundleDirectory), .. parts]);

    /// <summary>A path under the bundle's locale folder (<see cref="GameContentPaths.LocaleDirectory"/>).</summary>
    public static string Locale(params string[] parts) => System.IO.Path.Combine([GameContentPaths.LocaleDirectory(BundleDirectory), .. parts]);

    private static string FindRoot()
    {
        var bundle = GameContentPaths.FindBundle(AppContext.BaseDirectory)
            ?? throw new DirectoryNotFoundException("The content bundle was not found above the test output folder.");
        return System.IO.Path.GetDirectoryName(GameContentPaths.ContentRoot(bundle))
            ?? throw new DirectoryNotFoundException("The content root of the bundle has no parent folder.");
    }
}
