using Vocaterra.Game.Core.Content;
using Vocaterra.Game.Core.Tests.TestSupport;

namespace Vocaterra.Game.Core.Tests.Content;

/// <summary>
/// The host-file table (<see cref="GameFiles"/>) and the layout's paths (<see cref="GameContentPaths"/>), checked against the shipped bundle (CL01):
/// every entry exists, no entry is listed twice, every JSON file of the bundle's <c>game/</c> folder is covered by an entry, and the paths beside the
/// bundle exist where the layout says they do.
/// </summary>
public sealed class GameFilesTests
{
    [Fact]
    public void EveryEntryOfTheTableExistsInTheBundle()
    {
        Assert.NotEmpty(GameFiles.All);
        foreach (var entry in GameFiles.All)
        {
            var path = Repo.Bundle(entry.Split('/', StringSplitOptions.RemoveEmptyEntries));
            if (entry.EndsWith('/'))
            {
                Assert.True(Directory.Exists(path) && Directory.EnumerateFiles(path, "*.json").Any(), $"{entry} is not a folder of JSON files in the bundle");
            }
            else
            {
                Assert.True(File.Exists(path), $"{entry} is not a file of the bundle");
            }
        }
    }

    [Fact]
    public void NoEntryIsListedTwice()
    {
        Assert.Equal(GameFiles.All.Count, GameFiles.All.Distinct(StringComparer.Ordinal).Count());
    }

    [Fact]
    public void EveryJsonFileOfTheHostFolderIsCoveredByTheTable()
    {
        var host = Repo.Bundle(GameFiles.HostFolder);
        var files = Directory.EnumerateFiles(host, "*.json", SearchOption.AllDirectories)
            .Select(file => Path.GetRelativePath(Repo.BundleDirectory, file).Replace('\\', '/'))
            .ToList();
        Assert.NotEmpty(files);
        var uncovered = files
            .Where(relative => !GameFiles.All.Any(entry => entry.EndsWith('/') ? relative.StartsWith(entry, StringComparison.Ordinal) : relative == entry))
            .ToList();
        Assert.Empty(uncovered);
    }

    [Fact]
    public void TheLayoutsPathsBesideTheBundleExist()
    {
        var bundle = Repo.BundleDirectory;
        Assert.True(Directory.Exists(GameContentPaths.LocaleDirectory(bundle)), "the locale folder");
        Assert.True(Directory.Exists(GameContentPaths.GrammarDirectory(bundle)), "the grammar folder");
        Assert.True(Directory.Exists(GameContentPaths.SchemaDirectory(bundle)), "the schema folder");
        Assert.True(File.Exists(GameContentPaths.PhrasesPath(bundle)), "the phrase sheet");
        Assert.True(File.Exists(GameContentPaths.SpeechIndexPath(bundle)), "the speech index");
    }
}
