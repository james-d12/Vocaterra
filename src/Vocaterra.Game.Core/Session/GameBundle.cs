using Vocaterra.Game.Core.Content;
using Vocaterra.Nlp.Content;

namespace Vocaterra.Game.Core.Session;

/// <summary>Finds and loads the game's content bundle, <c>content/game-v1</c> or the layers of a content root (the paths are in <see cref="GameContentPaths"/>).</summary>
public static class GameBundle
{
    /// <summary>The bundle folder relative to the repository root.</summary>
    public const string RelativeDirectory = GameContentPaths.RelativeBundleDirectory;

    /// <summary>The environment variable that names the content root (or a bundle folder) and overrides the search.</summary>
    public const string DirectoryVariable = GameContentPaths.DirectoryVariable;

    /// <summary>
    /// The path of the content: the one in <see cref="DirectoryVariable"/> if it is set, otherwise the first content root with a layout file or <c>content/game-v1</c>
    /// with a manifest found by walking up from the executable's folder and then from the current directory. Returns <see langword="null"/> when there is none.
    /// </summary>
    public static string? Locate() => GameContentPaths.LocateBundle();

    /// <summary>The content path that <paramref name="directory"/> names (a content root or a bundle folder), or the one <see cref="Locate"/> finds when it is <see langword="null"/>.</summary>
    /// <exception cref="DirectoryNotFoundException">No bundle folder was found.</exception>
    public static string ResolveDirectory(string? directory = null) => directory ?? Locate()
        ?? throw new DirectoryNotFoundException(
            $"The content bundle {RelativeDirectory} was not found. Run from inside the repository or set {DirectoryVariable}.");

    /// <summary>Opens the content that <paramref name="directory"/> names, or the one <see cref="Locate"/> finds (<see cref="GameContentPaths.Open"/>).</summary>
    /// <exception cref="DirectoryNotFoundException">No content was found.</exception>
    public static GameContentRoot Open(string? directory = null) => GameContentPaths.Open(ResolveDirectory(directory));

    /// <summary>Loads the bundle from <paramref name="directory"/>, or from <see cref="Locate"/> when it is <see langword="null"/>, through the source <see cref="Open"/> builds.</summary>
    /// <exception cref="DirectoryNotFoundException">No bundle folder was found.</exception>
    /// <exception cref="ContentValidationException">The bundle fails the core's validation.</exception>
    public static ContentBundle Load(string? directory = null) => GameLanguages.Load(Open(directory).Bundle);
}
