using Vocaterra.Nlp.Content;

namespace Vocaterra.Game.Core.Content;

/// <summary>
/// The game's content, opened (CL11): the content root, the source of the game's bundle (the core's files and the game's host files, one tree of virtual
/// paths) and the source of the locale bundle. <see cref="GameContentPaths.Open"/> makes one; it is the only place that decides between a layout and a
/// folder. The paths beside the bundle (grammar, schemas, the phrase sheet, the speech index) are in the content root, whichever way the bundle is read.
/// </summary>
public sealed class GameContentRoot
{
    internal GameContentRoot(string root, IBundleSource bundle, bool layered)
    {
        Root = root;
        Bundle = bundle;
        IsLayered = layered;
    }

    /// <summary>The content root's folder (<c>content</c>).</summary>
    public string Root { get; }

    /// <summary>The game's bundle: a <see cref="LayoutSource"/> when the root has a layout file, else a <see cref="DirectorySource"/>.</summary>
    public IBundleSource Bundle { get; }

    /// <summary>Whether the bundle is read through a layout file.</summary>
    public bool IsLayered { get; }

    /// <summary>
    /// The folder a tool that writes into the bundle (the speech renderer) treats as the bundle's folder: the bundle folder itself without a layout,
    /// otherwise the content root, where a new file's virtual path is a physical path too until its layer is named (a file that exists is written where it is: see <see cref="Physical"/>).
    /// </summary>
    public string BundleDirectory => IsLayered ? Root : Bundle.Location;

    /// <summary>The file behind a virtual path of the bundle, as a full path (a path the source does not list is taken to be below <see cref="BundleDirectory"/>).</summary>
    public string Physical(string virtualPath)
    {
        ArgumentNullException.ThrowIfNull(virtualPath);
        var name = Bundle.PhysicalName(virtualPath);
        return Path.GetFullPath(Path.Combine(BundleDirectory, name.Replace('/', Path.DirectorySeparatorChar)));
    }

    /// <summary>
    /// The folder behind a virtual folder (<c>speech/</c>), for a tool that writes into it: found from the first file the bundle holds below it (the
    /// layout maps a folder as a whole), else below <see cref="BundleDirectory"/>.
    /// </summary>
    /// <param name="virtualFolder">The virtual folder, with its trailing <c>/</c>.</param>
    public string PhysicalFolder(string virtualFolder)
    {
        ArgumentException.ThrowIfNullOrEmpty(virtualFolder);
        var first = Bundle.Paths.FirstOrDefault(path => path.StartsWith(virtualFolder, StringComparison.Ordinal));
        if (first is null)
        {
            return Path.GetFullPath(Path.Combine(BundleDirectory, virtualFolder.TrimEnd('/').Replace('/', Path.DirectorySeparatorChar)));
        }

        var file = Physical(first);
        var inside = first[virtualFolder.Length..].Replace('/', Path.DirectorySeparatorChar);
        return file.EndsWith(inside, StringComparison.Ordinal) ? file[..^(inside.Length + 1)] : Path.GetDirectoryName(file)!;
    }

    /// <summary>The folder the locale bundle has without a locale layout (<c>content/locale</c>).</summary>
    public string LocaleDirectory => Path.Combine(Root, GameContentPaths.LocaleFolderName);

    /// <summary>
    /// Opens the locale bundle's source: a <see cref="LayoutSource"/> when the root has <see cref="GameContentPaths.LocaleLayoutFileName"/>, else the
    /// <see cref="GameContentPaths.LocaleFolderName"/> folder as a <see cref="DirectorySource"/>.
    /// </summary>
    /// <exception cref="DirectoryNotFoundException">There is no locale layout and no locale folder.</exception>
    public IBundleSource OpenLocale()
    {
        var layout = Path.Combine(Root, GameContentPaths.LocaleLayoutFileName);
        if (File.Exists(layout))
        {
            return LayoutSource.Open(layout, Root);
        }

        if (!System.IO.Directory.Exists(LocaleDirectory))
        {
            throw new DirectoryNotFoundException($"The locale bundle {LocaleDirectory} was not found (it sits beside {GameContentPaths.RelativeBundleDirectory}).");
        }

        return new DirectorySource(LocaleDirectory);
    }

    /// <summary>The grammar folder in the root (<c>content/grammar</c>).</summary>
    public string GrammarDirectory => Path.Combine(Root, GameContentPaths.GrammarFolderName);

    /// <summary>The JSON Schemas' folder in the root (<c>content/schema</c>).</summary>
    public string SchemaDirectory => Path.Combine(Root, GameContentPaths.SchemaFolderName);

    /// <summary>The phrase sheet in the root (<c>content/PHRASES.md</c>).</summary>
    public string PhrasesPath => Path.Combine(Root, GameContentPaths.PhrasesFileName);

    /// <summary>The speech index in the root (<c>content/speech-index.json</c>).</summary>
    public string SpeechIndexPath => Path.Combine(Root, GameContentPaths.SpeechIndexFileName);
}
