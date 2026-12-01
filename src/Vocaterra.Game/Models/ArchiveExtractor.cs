using System.Formats.Tar;
using System.IO.Compression;
using ICSharpCode.SharpZipLib.BZip2;

namespace Vocaterra.Game.Models;

/// <summary>
/// Unpacks a model archive into a folder (G03): <c>zip</c> through <c>System.IO.Compression</c>, <c>tar.bz2</c> through SharpZipLib's bzip2 decoder (MIT) and
/// <c>System.Formats.Tar</c>. An archive is data from the network, so every entry is checked before a byte of it is written: a name that is rooted, has a
/// <c>..</c> segment, a backslash or a drive colon, a link of any kind (a symbolic or hard link could point outside the folder), and anything but a plain file or
/// folder are refused with an <see cref="InvalidDataException"/>, and the unpacked bytes are capped, so a small archive cannot fill the disk.
/// </summary>
public static class ArchiveExtractor
{
    private const int BufferSize = 81920;

    /// <summary>Unpacks <paramref name="archivePath"/> into <paramref name="destination"/>.</summary>
    /// <param name="archivePath">The archive file.</param>
    /// <param name="format">The manifest's archive format: <c>zip</c> or <c>tar.bz2</c>.</param>
    /// <param name="destination">The folder to unpack into (made when it does not exist; nothing is written outside it).</param>
    /// <param name="maxBytes">The most bytes the archive may unpack to; more is refused.</param>
    /// <param name="cancellation">Stops the unpacking (between two files and while one is copied).</param>
    /// <exception cref="InvalidDataException">The archive is not valid, holds an unsafe entry, has an unknown format or unpacks to more than <paramref name="maxBytes"/>.</exception>
    public static void Extract(string archivePath, string format, string destination, long maxBytes, CancellationToken cancellation = default)
    {
        ArgumentException.ThrowIfNullOrEmpty(archivePath);
        ArgumentException.ThrowIfNullOrEmpty(destination);
        var root = Path.GetFullPath(destination);
        _ = Directory.CreateDirectory(root);
        var total = 0L;
        switch (format)
        {
            case "zip":
                ExtractZip(archivePath, root, maxBytes, ref total, cancellation);
                break;
            case "tar.bz2":
                ExtractTarBz2(archivePath, root, maxBytes, ref total, cancellation);
                break;
            default:
                throw new InvalidDataException($"Unsupported archive format '{format}'.");
        }
    }

    /// <summary>
    /// The full path an archive entry unpacks to, or an <see cref="InvalidDataException"/> when the name would leave <paramref name="root"/> or is not a plain relative
    /// path. A leading <c>./</c> is allowed (tar writes it); an empty name after it is the folder itself (<see langword="null"/>).
    /// </summary>
    /// <param name="root">The full path of the unpack folder.</param>
    /// <param name="name">The entry's name as the archive spells it.</param>
    public static string? SafePath(string root, string name)
    {
        ArgumentException.ThrowIfNullOrEmpty(root);
        ArgumentNullException.ThrowIfNull(name);
        if (name.Contains('\0', StringComparison.Ordinal) || name.Contains('\\', StringComparison.Ordinal) || name.Contains(':', StringComparison.Ordinal) || name.StartsWith('/'))
        {
            throw new InvalidDataException($"The archive has an entry with an unsafe name: '{name}'.");
        }

        var segments = new List<string>();
        foreach (var segment in name.Split('/'))
        {
            if (segment.Length == 0 || segment == ".")
            {
                continue;
            }

            if (segment == "..")
            {
                throw new InvalidDataException($"The archive has an entry that leaves its folder: '{name}'.");
            }

            segments.Add(segment);
        }

        if (segments.Count == 0)
        {
            return null;
        }

        var full = Path.GetFullPath(Path.Combine([root, .. segments]));
        var prefix = root.EndsWith(Path.DirectorySeparatorChar) ? root : root + Path.DirectorySeparatorChar;
        if (!full.StartsWith(prefix, StringComparison.Ordinal))
        {
            throw new InvalidDataException($"The archive has an entry that leaves its folder: '{name}'.");
        }

        return full;
    }

    private static void ExtractZip(string archivePath, string root, long maxBytes, ref long total, CancellationToken cancellation)
    {
        try
        {
            using var zip = ZipFile.OpenRead(archivePath);
            foreach (var entry in zip.Entries)
            {
                cancellation.ThrowIfCancellationRequested();
                var path = SafePath(root, entry.FullName);
                if (path is null)
                {
                    continue;
                }

                // The Unix file type sits in the top 16 bits of the external attributes: a symbolic link (0xA000) is refused whatever it points at.
                var unixType = (entry.ExternalAttributes >> 16) & 0xF000;
                if (unixType is not (0 or 0x8000 or 0x4000))
                {
                    throw new InvalidDataException($"The archive has an entry that is not a plain file or folder: '{entry.FullName}'.");
                }

                if (entry.FullName.EndsWith('/'))
                {
                    _ = Directory.CreateDirectory(path);
                    continue;
                }

                using var source = entry.Open();
                Write(source, path, maxBytes, ref total, cancellation);
            }
        }
        catch (InvalidDataException)
        {
            throw;
        }
        catch (Exception ex) when (ex is NotSupportedException or ArgumentException or EndOfStreamException)
        {
            throw new InvalidDataException("The archive is not a valid zip file: " + ex.Message, ex);
        }
    }

    private static void ExtractTarBz2(string archivePath, string root, long maxBytes, ref long total, CancellationToken cancellation)
    {
        try
        {
            using var file = new FileStream(archivePath, FileMode.Open, FileAccess.Read, FileShare.Read, BufferSize, FileOptions.SequentialScan);
            using var bzip = new BZip2InputStream(file);
            using var reader = new TarReader(bzip);
            while (reader.GetNextEntry(copyData: false) is { } entry)
            {
                cancellation.ThrowIfCancellationRequested();
                switch (entry.EntryType)
                {
                    case TarEntryType.Directory:
                        if (SafePath(root, entry.Name) is { } folder)
                        {
                            _ = Directory.CreateDirectory(folder);
                        }

                        break;
                    case TarEntryType.RegularFile or TarEntryType.V7RegularFile:
                        var path = SafePath(root, entry.Name) ?? throw new InvalidDataException("The archive has a file with no name.");
                        Write(entry.DataStream ?? Stream.Null, path, maxBytes, ref total, cancellation);
                        break;
                    case TarEntryType.GlobalExtendedAttributes or TarEntryType.ExtendedAttributes:
                        break;
                    default:
                        throw new InvalidDataException($"The archive has an entry that is not a plain file or folder: '{entry.Name}' ({entry.EntryType}).");
                }
            }
        }
        catch (Exception ex) when (ex is BZip2Exception or EndOfStreamException or FormatException or ArgumentException)
        {
            throw new InvalidDataException("The archive is not a valid tar.bz2 file: " + ex.Message, ex);
        }
    }

    // One file: made new (an archive that names a path twice or over a folder is refused by the file system), at most what is left of the byte cap.
    private static void Write(Stream source, string path, long maxBytes, ref long total, CancellationToken cancellation)
    {
        if (File.Exists(path) || Directory.Exists(path))
        {
            throw new InvalidDataException($"The archive names a path twice: '{Path.GetFileName(path)}'.");
        }

        _ = Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        using var target = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, BufferSize);
        var buffer = new byte[BufferSize];
        int read;
        while ((read = source.Read(buffer, 0, buffer.Length)) > 0)
        {
            cancellation.ThrowIfCancellationRequested();
            total += read;
            if (total > maxBytes)
            {
                throw new InvalidDataException("The archive unpacks to more than it should.");
            }

            target.Write(buffer, 0, read);
        }
    }
}
