using System.Text.Json;
using Vocaterra.Game.Core.Content;
using Vocaterra.Game.Core.Session;
using Vocaterra.Game.Core.World.Layout;
using Vocaterra.Nlp.Content;

namespace Vocaterra.Authoring;

/// <summary>
/// The game's content opened for authoring: the bundle (through the core's load, hashes verified), the support-language locale beside it and the game's data, with every
/// problem the core's load and the game's validator find listed at once. A workspace is built even when the content is damaged: <see cref="Problems"/> says what is wrong and
/// <see cref="Data"/> is <see langword="null"/> when the files could not be read at all. Everything it returns is plain data; it reads and never writes.
/// </summary>
public sealed class Workspace
{
    private Workspace(string bundleDirectory, string localeDirectory, ContentBundle? bundle, GameData? data, IReadOnlyList<Problem> problems)
    {
        BundleDirectory = bundleDirectory;
        LocaleDirectory = localeDirectory;
        Bundle = bundle;
        Data = data;
        Problems = problems;
    }

    /// <summary>The bundle's folder.</summary>
    public string BundleDirectory { get; }

    /// <summary>The locale bundle's folder (beside the game's by default).</summary>
    public string LocaleDirectory { get; }

    /// <summary>The loaded bundle, or <see langword="null"/> when the core's load refused it.</summary>
    public ContentBundle? Bundle { get; }

    /// <summary>The game's data, or <see langword="null"/> when a file could not be read.</summary>
    public GameData? Data { get; }

    /// <summary>Every problem, in the order the core and the validator found them; empty when the content holds together.</summary>
    public IReadOnlyList<Problem> Problems { get; }

    /// <summary>Whether the content loaded and the validator found nothing.</summary>
    public bool IsClean => Data is not null && Problems.Count == 0;

    /// <summary>
    /// The one-line summary of a loaded workspace: the bundle's id and the locale's code (no hash, so an output that quotes it does not change with every edit).
    /// </summary>
    public string Summary =>
        Bundle is null ? "no bundle loaded" : $"bundle {Bundle.Manifest.BundleId}, locale {Data?.Locale.Code ?? "?"}";

    /// <summary>Opens the content: the core's load, then the game's files, then the validator.</summary>
    /// <param name="bundleDirectory">The bundle's folder, or <see langword="null"/> for the game's own search (<see cref="GameContentPaths.LocateBundle"/>).</param>
    /// <param name="localeDirectory">The locale bundle's folder, or <see langword="null"/> for the one beside the bundle.</param>
    /// <exception cref="DirectoryNotFoundException">No bundle folder was given and none was found.</exception>
    public static Workspace Open(string? bundleDirectory = null, string? localeDirectory = null)
    {
        var bundlePath = bundleDirectory ?? GameContentPaths.LocateBundle()
            ?? throw new DirectoryNotFoundException($"No content bundle was found: run from the repository, or name the bundle's folder or set {GameContentPaths.DirectoryVariable}.");
        bundlePath = Path.GetFullPath(bundlePath);
        var localePath = Path.GetFullPath(localeDirectory ?? LocaleBundle.DirectoryBeside(bundlePath));
        var problems = new List<Problem>();

        ContentBundle bundle;
        try
        {
            bundle = GameLanguages.Load(bundlePath);
        }
        catch (ContentValidationException ex)
        {
            problems.AddRange(ex.Problems.Select(Problem.Parse));
            return new Workspace(bundlePath, localePath, null, null, problems);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or InvalidDataException)
        {
            problems.Add(Problem.Parse(ex.Message));
            return new Workspace(bundlePath, localePath, null, null, problems);
        }

        LocaleBundle locales;
        try
        {
            locales = LocaleBundle.Load(localePath);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or InvalidDataException)
        {
            problems.Add(Problem.Parse(ex.Message));
            return new Workspace(bundlePath, localePath, bundle, null, problems);
        }

        GameData? data = null;
        var defaultCode = LocaleBundle.ChooseCode(null, bundle);
        foreach (var code in locales.Locales.Select(static l => l.Code).OrderBy(c => string.Equals(c, defaultCode, StringComparison.Ordinal) ? 0 : 1).ThenBy(static c => c, StringComparer.Ordinal))
        {
            try
            {
                var read = GameData.Read(bundle, locales.Text(code));
                data ??= read;
                foreach (var problem in GameDataValidator.Validate(read))
                {
                    var parsed = Problem.Parse(problem);
                    if (!problems.Contains(parsed))
                    {
                        problems.Add(parsed);
                    }
                }
            }
            catch (Exception ex) when (ex is InvalidDataException or SceneLayoutException or JsonException or DirectoryNotFoundException or ArgumentException)
            {
                problems.Add(Problem.Parse(ex.Message));
            }
        }

        return new Workspace(bundlePath, localePath, bundle, data, problems);
    }
}
