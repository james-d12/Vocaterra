namespace Vocaterra.Nlp.Content;

/// <summary>
/// A bundle that is one folder on disk (the layout every bundle had before M123): the virtual paths are the file paths below the folder, except the
/// manifest and any file that has a dot-segment.
/// </summary>
public sealed class DirectorySource : IBundleSource
{
    private readonly string _root;
    private readonly List<string> _paths;

    /// <summary>Reads the file list of the folder.</summary>
    /// <param name="bundleDir">The bundle folder; it must exist.</param>
    /// <exception cref="DirectoryNotFoundException">The folder does not exist.</exception>
    public DirectorySource(string bundleDir)
    {
        ArgumentException.ThrowIfNullOrEmpty(bundleDir);
        if (!Directory.Exists(bundleDir))
        {
            throw new DirectoryNotFoundException($"Bundle directory not found: {bundleDir}");
        }

        Location = bundleDir;
        _root = Path.GetFullPath(bundleDir);
        _paths = ContentFiles.Enumerate(bundleDir);
        ManifestFile = Path.Combine(bundleDir, ContentPaths.Manifest);
    }

    /// <inheritdoc />
    public string Location { get; }

    /// <inheritdoc />
    public IReadOnlyList<string> Paths => _paths;

    /// <inheritdoc />
    public string ManifestFile { get; }

    /// <inheritdoc />
    public byte[] ReadBytes(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        if (_paths.BinarySearch(path, StringComparer.Ordinal) < 0)
        {
            throw new FileNotFoundException($"'{path}' is not a file of the bundle.", path);
        }

        return File.ReadAllBytes(Path.Combine(_root, path));
    }

    /// <inheritdoc />
    public byte[]? ReadManifest()
    {
        return File.Exists(ManifestFile) ? File.ReadAllBytes(ManifestFile) : null;
    }

    /// <inheritdoc />
    public string PhysicalName(string path)
    {
        return path;
    }
}
