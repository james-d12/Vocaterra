using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Vocaterra.Nlp.Content;

/// <summary>
/// A bundle laid out in layers (CL10, M123, ADR 0013): a <see cref="LayoutFile"/> maps the virtual paths the core sees to physical files below a content
/// root, so a file can move without its bytes, its virtual path or the bundle hash changing.
/// </summary>
/// <remarks>
/// The layout is resolved when the source is opened, and refused as a whole, with every problem listed, when: two physical files claim one virtual path; one
/// physical file is mapped to two virtual paths; a mapping matches nothing and is not optional; a physical file lies outside the content root (a
/// <c>..</c> segment, an absolute path, or a link that leads out); a path is malformed; a mapping would make the manifest or the layout file a bundle file.
/// Each problem names the layout file and the physical file. The source reads bytes, never content: the formats stay the loader's.
/// </remarks>
public sealed class LayoutSource : IBundleSource
{
    private readonly string _root;
    private readonly string _manifestRelative;
    private readonly Dictionary<string, string> _physical;
    private readonly List<string> _paths;

    private LayoutSource(string location, string root, string manifestRelative, Dictionary<string, string> physical)
    {
        Location = location;
        _root = root;
        _manifestRelative = manifestRelative;
        _physical = physical;
        _paths = [.. physical.Keys];
        _paths.Sort(StringComparer.Ordinal);
        ManifestFile = Path.Combine(root, manifestRelative.Replace('/', Path.DirectorySeparatorChar));
    }

    /// <inheritdoc />
    public string Location { get; }

    /// <inheritdoc />
    public IReadOnlyList<string> Paths => _paths;

    /// <inheritdoc />
    public string ManifestFile { get; }

    /// <summary>The content root: the folder the physical paths are relative to.</summary>
    public string Root => _root;

    /// <summary>Opens the layout file and resolves it against the content root.</summary>
    /// <param name="layoutFile">The layout file (<c>layout.json</c>).</param>
    /// <param name="contentRoot">The content root; null means the folder that holds the layout file.</param>
    /// <exception cref="ContentValidationException">The layout is unreadable or refused; the problems name the files.</exception>
    public static LayoutSource Open(string layoutFile, string? contentRoot = null)
    {
        ArgumentException.ThrowIfNullOrEmpty(layoutFile);
        if (!File.Exists(layoutFile))
        {
            throw new ContentValidationException([$"{layoutFile}: layout file is missing."]);
        }

        LayoutFile layout;
        try
        {
            var bytes = File.ReadAllBytes(layoutFile);
            layout = LayoutFile.FromJson(ContentFiles.DecodeText(bytes) ?? throw new JsonException("The file is not valid UTF-8 text."));
        }
        catch (Exception ex) when (ContentLoader.IsContentError(ex))
        {
            throw new ContentValidationException([$"{layoutFile}: {ContentLoader.FirstLine(ex.Message)}"]);
        }

        var root = Path.GetFullPath(contentRoot ?? Path.GetDirectoryName(Path.GetFullPath(layoutFile))!);
        if (!Directory.Exists(root))
        {
            throw new ContentValidationException([$"{layoutFile}: content root '{root}' does not exist."]);
        }

        return Open(layout, layoutFile, root);
    }

    /// <summary>Resolves an in-memory layout against the content root; <paramref name="name"/> stands for the layout file in problem texts.</summary>
    /// <exception cref="ContentValidationException">The layout is refused; the problems name the physical files.</exception>
    public static LayoutSource Open(LayoutFile layout, string name, string contentRoot)
    {
        ArgumentNullException.ThrowIfNull(layout);
        ArgumentException.ThrowIfNullOrEmpty(name);
        ArgumentException.ThrowIfNullOrEmpty(contentRoot);
        var resolver = new Resolver(Path.GetFullPath(contentRoot), name);
        var physical = resolver.Resolve(layout);
        if (resolver.Problems.Count > 0)
        {
            throw new ContentValidationException(resolver.Problems);
        }

        return new LayoutSource(name, resolver.Root, layout.Manifest, physical);
    }

    /// <inheritdoc />
    public byte[] ReadBytes(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        if (!_physical.TryGetValue(path, out var physical))
        {
            throw new FileNotFoundException($"'{path}' is not a file of the bundle.", path);
        }

        return File.ReadAllBytes(Resolver.FullPath(_root, physical));
    }

    /// <inheritdoc />
    public byte[]? ReadManifest()
    {
        return File.Exists(ManifestFile) ? File.ReadAllBytes(ManifestFile) : null;
    }

    /// <inheritdoc />
    public string PhysicalName(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        if (string.Equals(path, ContentPaths.Manifest, StringComparison.Ordinal))
        {
            return _manifestRelative;
        }

        return _physical.TryGetValue(path, out var physical) ? physical : path;
    }

    private sealed class Resolver
    {
        private static readonly Regex Placeholder = new(@"\{([^{}/]*)\}", RegexOptions.CultureInvariant);
        private static readonly Regex PlaceholderName = new("^[A-Za-z][A-Za-z0-9]*$", RegexOptions.CultureInvariant);

        private readonly string _layoutName;
        private readonly string _rootLink;
        private readonly string _layoutFull;
        private string _manifestFull = string.Empty;

        public Resolver(string root, string layoutName)
        {
            Root = root;
            _layoutName = layoutName;
            _layoutFull = Path.GetFullPath(layoutName);
            _rootLink = new DirectoryInfo(root).ResolveLinkTarget(true)?.FullName ?? root;
        }

        public string Root { get; }

        public List<string> Problems { get; } = [];

        public static string FullPath(string root, string relative)
        {
            return Path.Combine(root, relative.Replace('/', Path.DirectorySeparatorChar));
        }

        public Dictionary<string, string> Resolve(LayoutFile layout)
        {
            var claims = new Dictionary<string, (string Physical, int Mapping)>(StringComparer.Ordinal);
            var owners = new Dictionary<string, (string Virtual, int Mapping)>(StringComparer.Ordinal);
            if (CheckPhysical(layout.Manifest, "the manifest") is not null)
            {
                _manifestFull = FullPath(Root, layout.Manifest);
            }

            for (var i = 0; i < layout.Mappings.Count; i++)
            {
                var mapping = layout.Mappings[i];
                var number = i + 1;
                var label = $"{_layoutName}: mapping {number} ('{mapping.Virtual}' -> '{mapping.Physical}')";
                var before = Problems.Count;
                var matches = Match(mapping, label);
                if (matches is null)
                {
                    continue;
                }

                // A mapping that already has a problem (a link that leads out) does not also "match nothing".
                if (matches.Count == 0 && !mapping.Optional && Problems.Count == before)
                {
                    Problems.Add($"{label} matches no file (physical '{mapping.Physical}'); mark it \"optional\": true if that is allowed.");
                    continue;
                }

                foreach (var (virtualPath, physical) in matches)
                {
                    if (string.Equals(virtualPath, ContentPaths.Manifest, StringComparison.Ordinal))
                    {
                        Problems.Add($"{label}: '{physical}' would be the virtual file '{ContentPaths.Manifest}', but the manifest is not a bundle file.");
                    }
                    else if (claims.TryGetValue(virtualPath, out var claim))
                    {
                        Problems.Add($"{label}: virtual path '{virtualPath}' is already claimed by '{claim.Physical}' (mapping {claim.Mapping}); '{physical}' cannot take it too.");
                    }
                    else if (owners.TryGetValue(physical, out var owner))
                    {
                        Problems.Add($"{label}: physical file '{physical}' is already mapped as '{owner.Virtual}' (mapping {owner.Mapping}); it cannot also be '{virtualPath}'.");
                    }
                    else
                    {
                        claims.Add(virtualPath, (physical, number));
                        owners.Add(physical, (virtualPath, number));
                    }
                }
            }

            return claims.ToDictionary(static pair => pair.Key, static pair => pair.Value.Physical, StringComparer.Ordinal);
        }

        // The (virtual, physical) pairs of a mapping, or null when the mapping is malformed (a problem is recorded).
        private List<(string Virtual, string Physical)>? Match(LayoutMapping mapping, string label)
        {
            var from = mapping.Virtual;
            var to = mapping.Physical;
            var folder = from.EndsWith('/') || to.EndsWith('/');
            var names = Placeholder.Matches(from).Select(static m => m.Groups[1].Value).ToList();
            var physicalNames = Placeholder.Matches(to).Select(static m => m.Groups[1].Value).ToList();
            var ok = CheckVirtual(from, label, folder) & CheckPhysicalForm(to, label, folder);
            if (folder && (from.EndsWith('/') != to.EndsWith('/')))
            {
                Problems.Add($"{label}: a folder mapping needs a '/' at the end of both sides.");
                ok = false;
            }

            if (folder && (names.Count > 0 || physicalNames.Count > 0))
            {
                Problems.Add($"{label}: a folder mapping takes no {{placeholder}}; write a pattern for files instead.");
                ok = false;
            }

            if (!folder)
            {
                foreach (var name in names.Concat(physicalNames))
                {
                    if (!PlaceholderName.IsMatch(name))
                    {
                        Problems.Add($"{label}: placeholder '{{{name}}}' must be a name of letters and digits.");
                        ok = false;
                    }
                }

                if (names.Count != names.Distinct(StringComparer.Ordinal).Count() || physicalNames.Count != physicalNames.Distinct(StringComparer.Ordinal).Count()
                    || !names.OrderBy(static n => n, StringComparer.Ordinal).SequenceEqual(physicalNames.OrderBy(static n => n, StringComparer.Ordinal), StringComparer.Ordinal))
                {
                    Problems.Add($"{label}: both sides must use the same placeholders, each once.");
                    ok = false;
                }

                if (names.Count == 0 && (from.Contains('{') || to.Contains('{') || from.Contains('}') || to.Contains('}')))
                {
                    Problems.Add($"{label}: a '{{' or '}}' that is not a placeholder.");
                    ok = false;
                }
            }

            if (!ok)
            {
                return null;
            }

            if (folder)
            {
                return MatchFolder(from, to);
            }

            return names.Count == 0 ? MatchFile(from, to, label) : MatchPattern(from, to, names);
        }

        private List<(string Virtual, string Physical)> MatchFile(string from, string to, string label)
        {
            var result = new List<(string, string)>();
            var full = FullPath(Root, to);
            if (!File.Exists(full))
            {
                return result;
            }

            if (LeavesRoot(to, isFile: true))
            {
                Problems.Add($"{label}: physical file '{to}' is a link that leads outside the content root.");
                return result;
            }

            if (IsReserved(full))
            {
                Problems.Add($"{label}: physical file '{to}' is the {(string.Equals(full, _manifestFull, StringComparison.Ordinal) ? "manifest" : "layout file")} and cannot be a bundle file.");
                return result;
            }

            result.Add((from, to));
            return result;
        }

        private List<(string Virtual, string Physical)> MatchFolder(string from, string to)
        {
            var result = new List<(string, string)>();
            var folder = to.TrimEnd('/');
            foreach (var relative in Walk(folder))
            {
                result.Add((from + relative[(to.Length)..], relative));
            }

            return result;
        }

        private List<(string Virtual, string Physical)> MatchPattern(string from, string to, List<string> names)
        {
            var segments = to.Split('/');
            var fixedCount = segments.TakeWhile(static s => !s.Contains('{')).Count();
            var prefix = string.Join('/', segments.Take(fixedCount));
            var expression = new StringBuilder("^");
            var last = 0;
            foreach (Match match in Placeholder.Matches(to))
            {
                expression.Append(Regex.Escape(to[last..match.Index])).Append("(?<").Append(match.Groups[1].Value).Append(">[^/]+)");
                last = match.Index + match.Length;
            }

            expression.Append(Regex.Escape(to[last..])).Append('$');
            var regex = new Regex(expression.ToString(), RegexOptions.CultureInvariant);
            var result = new List<(string, string)>();
            foreach (var relative in Walk(prefix))
            {
                if (regex.Match(relative) is not { Success: true } match)
                {
                    continue;
                }

                var virtualPath = Placeholder.Replace(from, m => match.Groups[m.Groups[1].Value].Value);
                if (!IsCleanVirtual(virtualPath))
                {
                    Problems.Add($"{_layoutName}: '{relative}' would be the virtual path '{virtualPath}', which is not a well-formed bundle path (no dot-segment, no empty segment).");
                    continue;
                }

                result.Add((virtualPath, relative));
            }

            return result;
        }

        // The files below the physical folder ('' for the root) in ordinal order, as root-relative paths; dot-names, the manifest and the layout file are left out, as
        // a directory bundle leaves its dot-files and its manifest out. A link that leads outside the root is a problem, not a file.
        private List<string> Walk(string folder)
        {
            var result = new List<string>();
            var start = folder.Length == 0 ? Root : FullPath(Root, folder);
            if (folder.Length > 0 && (LeavesRoot(folder, isFile: false) || !Directory.Exists(start)))
            {
                if (Directory.Exists(start))
                {
                    Problems.Add($"{_layoutName}: physical folder '{folder}' is a link that leads outside the content root.");
                }

                return result;
            }

            WalkInto(start, folder, result);
            result.Sort(StringComparer.Ordinal);
            return result;
        }

        private void WalkInto(string full, string relative, List<string> result)
        {
            var info = new DirectoryInfo(full);
            foreach (var entry in info.EnumerateFileSystemInfos().OrderBy(static e => e.Name, StringComparer.Ordinal))
            {
                if (entry.Name.StartsWith('.'))
                {
                    continue;
                }

                var child = relative.Length == 0 ? entry.Name : relative + "/" + entry.Name;
                if (entry.ResolveLinkTarget(true) is { } target && !IsUnderRoot(target.FullName))
                {
                    Problems.Add($"{_layoutName}: physical {(entry is DirectoryInfo ? "folder" : "file")} '{child}' is a link that leads outside the content root.");
                    continue;
                }

                if (entry is DirectoryInfo)
                {
                    WalkInto(entry.FullName, child, result);
                }
                else if (!IsReserved(entry.FullName))
                {
                    result.Add(child);
                }
            }
        }

        private bool IsReserved(string full)
        {
            return string.Equals(full, _manifestFull, StringComparison.Ordinal) || string.Equals(full, _layoutFull, StringComparison.Ordinal);
        }

        private bool LeavesRoot(string relative, bool isFile)
        {
            var segments = relative.Split('/', StringSplitOptions.RemoveEmptyEntries);
            var current = Root;
            for (var i = 0; i < segments.Length; i++)
            {
                current = Path.Combine(current, segments[i]);
                FileSystemInfo info = i == segments.Length - 1 && isFile ? new FileInfo(current) : new DirectoryInfo(current);
                if (!info.Exists && info.LinkTarget is null)
                {
                    return false; // Nothing is there, so nothing leads out (the mapping then matches nothing).
                }

                if (info.ResolveLinkTarget(true) is { } target && !IsUnderRoot(target.FullName))
                {
                    return true;
                }
            }

            return false;
        }

        private bool IsUnderRoot(string full)
        {
            return IsUnder(Root, full) || IsUnder(_rootLink, full);
        }

        private static bool IsUnder(string root, string full)
        {
            return string.Equals(full, root, StringComparison.Ordinal)
                || full.StartsWith(root.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar, StringComparison.Ordinal);
        }

        // A physical path the layout names: relative, inside the root, '/' separators. Returns the path, or null after recording a problem.
        private string? CheckPhysical(string path, string what)
        {
            if (PhysicalProblem(path) is { } problem)
            {
                Problems.Add($"{_layoutName}: {what} '{path}' {problem}");
                return null;
            }

            return path;
        }

        private bool CheckVirtual(string path, string label, bool folder)
        {
            if (string.IsNullOrEmpty(path) || path.Contains('\\') || path.Contains(':') || path[0] == '/' || !IsCleanVirtual(folder ? path + "x" : path))
            {
                Problems.Add($"{label}: virtual path '{path}' is not a well-formed bundle path (relative, '/' separators, no empty, '.' or '..' segment, no segment that starts with a dot).");
                return false;
            }

            return true;
        }

        private bool CheckPhysicalForm(string path, string label, bool folder)
        {
            var problem = PhysicalProblem(folder ? path.TrimEnd('/') : path);
            if (problem is null && path.Split('/').Any(static s => s.StartsWith('.') && s.Length > 0 && s != "." && s != ".."))
            {
                problem = "has a segment that starts with a dot (such files are never part of a bundle)";
            }

            if (problem is not null)
            {
                Problems.Add($"{label}: physical path '{path}' {problem}");
                return false;
            }

            return true;
        }

        private static string? PhysicalProblem(string path)
        {
            if (path.Length == 0 || path.Contains('\\') || path.Contains(':'))
            {
                return "is not a well-formed relative path ('/' separators, no drive letter).";
            }

            if (path[0] == '/' || path.Split('/').Any(static s => s == ".."))
            {
                return "is outside the content root.";
            }

            return path.Split('/').Any(static s => s.Length == 0 || s == ".") ? "is not a well-formed relative path (no empty or '.' segment)." : null;
        }

        private static bool IsCleanVirtual(string path)
        {
            return ContentPaths.IsWellFormedHostPath(path) && !path.Split('/').Any(static s => s.StartsWith('.'));
        }
    }
}
