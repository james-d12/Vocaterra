namespace Vocaterra.Nlp.Content;

/// <summary>
/// Where a content bundle's files come from (CL10, M108, ADR 0013): the set of virtual paths the core sees and the bytes of each. The loader, the manifest
/// builder and the content tool read a bundle only through this seam, so the same bundle can lie on disk as one folder (<see cref="DirectorySource"/>) or in
/// layers that a layout file maps onto one virtual tree (<see cref="LayoutSource"/>).
/// </summary>
/// <remarks>
/// A source is a snapshot-free view: <see cref="Paths"/> is fixed when the source is created, and every method is deterministic (ordinal order, no clock, no
/// file-system order). The manifest and the hashes speak the virtual paths only; a problem about a file names the physical file (see
/// <see cref="PhysicalName"/>). The manifest itself is not a bundle file: it is never in <see cref="Paths"/>.
/// </remarks>
public interface IBundleSource
{
    /// <summary>Where the source reads from (the folder, or the layout file), for a problem about the source as a whole.</summary>
    string Location { get; }

    /// <summary>Every virtual path ('/' separators, relative, no dot-segment), in ordinal order, never the manifest.</summary>
    IReadOnlyList<string> Paths { get; }

    /// <summary>The full path of the manifest file, the one <see cref="ReadManifest"/> reads and the hash command writes.</summary>
    string ManifestFile { get; }

    /// <summary>The raw bytes of the file at the virtual path.</summary>
    /// <exception cref="FileNotFoundException">The path is not in <see cref="Paths"/>, or the physical file has gone.</exception>
    byte[] ReadBytes(string path);

    /// <summary>The manifest's bytes, or null when the file does not exist.</summary>
    byte[]? ReadManifest();

    /// <summary>
    /// The name of the physical file behind a virtual path (or the manifest, <see cref="ContentPaths.Manifest"/>), as a problem report should name it:
    /// relative to the content root. A directory source returns the virtual path itself, so its problems read as they always did.
    /// </summary>
    string PhysicalName(string path);
}
