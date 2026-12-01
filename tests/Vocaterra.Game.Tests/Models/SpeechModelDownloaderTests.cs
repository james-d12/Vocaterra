using System.Formats.Tar;
using Vocaterra.Game.Core.Language.Speech.Download;
using Vocaterra.Game.Core.Tests.TestSupport;
using Vocaterra.Game.Models;
using Vocaterra.Nlp.Asr.Models;

namespace Vocaterra.Game.Tests.Models;

/// <summary>
/// G03: the in-game download of a speech model, against a fake server (no socket, no real model). A tiny archive is generated for each test with its real SHA-256 in a
/// test manifest, and every folder is a fresh temporary one: nothing here touches the real models folder or the real home folder.
/// </summary>
public sealed class SpeechModelDownloaderTests : IDisposable
{
    private static readonly byte[] Readme = System.Text.Encoding.UTF8.GetBytes("a model");
    private static readonly byte[] Weights = ModelFixtures.Noise(300_000);
    private readonly string _root = Path.Combine(Path.GetTempPath(), "vocaterra-g03-" + Guid.NewGuid().ToString("N"), "models");
    private readonly List<string> _log = [];

    public SpeechModelDownloaderTests() => _ = Directory.CreateDirectory(Path.GetDirectoryName(_root)!);

    public void Dispose()
    {
        var parent = Path.GetDirectoryName(_root)!;
        if (Directory.Exists(parent))
        {
            Directory.Delete(parent, recursive: true);
        }
    }

    [Theory]
    [InlineData("zip")]
    [InlineData("tar.bz2")]
    public async Task GivenAFullDownload_WhenItVerifies_ThenTheModelIsInstalledAndTheStagingFolderIsGone(string format)
    {
        var (entry, archive) = Model(format);
        using var downloader = Downloader(entry, new FakeServer(archive), out _);

        downloader.Start();
        await downloader.Completion;

        var progress = Assert.Single(downloader.Progress);
        Assert.Equal(ModelDownloadStatus.Installed, progress.Status);
        Assert.Equal(1.0, progress.Fraction);
        Assert.Equal(Weights, await File.ReadAllBytesAsync(Path.Combine(_root, ModelFixtures.Id, "am", "weights.bin")));
        Assert.Equal(Readme, await File.ReadAllBytesAsync(Path.Combine(_root, ModelFixtures.Id, "README")));
        Assert.False(Directory.Exists(Path.Combine(_root, ModelInstaller.StagingFolder, ModelFixtures.Id)));
        Assert.Contains(_log, static line => line.Contains("installed in", StringComparison.Ordinal));
        Assert.Contains(_log, static line => line.Contains("matches the manifest", StringComparison.Ordinal));
    }

    [Fact]
    public async Task GivenADownload_WhenRequesting_ThenOnlyTheManifestAddressIsAskedWithNoHeaderThatIdentifiesThePlayer()
    {
        var (entry, archive) = Model("zip");
        var server = new FakeServer(archive);
        using var downloader = Downloader(entry, server, out _);

        downloader.Start();
        await downloader.Completion;

        var sent = Assert.Single(server.Requests);
        Assert.Equal(new Uri(entry.Source), sent.Uri);
        Assert.False(sent.HasUserAgent);
        Assert.False(sent.HasAuthorization);
        Assert.False(sent.HasCookie);
        Assert.Equal(0, sent.HeaderCount); // not even a Range, on a first try
    }

    [Fact]
    public async Task GivenTheArchiveIsNotWhatTheManifestPins_WhenItIsVerified_ThenNothingIsInstalledAndTheBadFileIsDeleted()
    {
        var (entry, archive) = Model("zip");
        var tampered = (byte[])archive.Clone();
        tampered[tampered.Length / 2] ^= 0xFF; // the same size, a different archive
        using var downloader = Downloader(entry, new FakeServer(tampered), out _);

        downloader.Start();
        await downloader.Completion;

        var progress = Assert.Single(downloader.Progress);
        Assert.Equal(ModelDownloadStatus.Failed, progress.Status);
        Assert.Equal(ModelDownloadError.Checksum, progress.Error);
        Assert.False(Directory.Exists(Path.Combine(_root, ModelFixtures.Id)));
        Assert.False(File.Exists(ModelInstaller.PartialPath(_root, entry)));
    }

    [Fact]
    public async Task GivenTheConnectionBreaksHalfWay_WhenTheDownloadIsStartedAgain_ThenItResumesFromThePartialFileWithARangeRequest()
    {
        var (entry, archive) = Model("zip");
        var server = new FakeServer(archive) { CutAfter = 100_000 };
        using var downloader = Downloader(entry, server, out _);

        downloader.Start();
        await downloader.Completion;

        var failed = Assert.Single(downloader.Progress);
        Assert.Equal(ModelDownloadStatus.Failed, failed.Status);
        Assert.Equal(ModelDownloadError.Network, failed.Error);
        Assert.False(Directory.Exists(Path.Combine(_root, ModelFixtures.Id))); // a half-finished model never looks installed
        var partial = ModelInstaller.PartialPath(_root, entry);
        Assert.Equal(100_000, new FileInfo(partial).Length); // what arrived is kept

        downloader.Start();
        await downloader.Completion;

        Assert.Equal(ModelDownloadStatus.Installed, Assert.Single(downloader.Progress).Status);
        Assert.Equal(2, server.Requests.Count);
        Assert.Null(server.Requests[0].RangeFrom);
        Assert.Equal(100_000, server.Requests[1].RangeFrom);
        Assert.True(Directory.Exists(Path.Combine(_root, ModelFixtures.Id)));
    }

    [Fact]
    public async Task GivenTheServerIgnoresRange_WhenResuming_ThenTheArchiveIsDownloadedAgainFromTheStart()
    {
        var (entry, archive) = Model("zip");
        var server = new FakeServer(archive) { CutAfter = 50_000, SupportsRange = false };
        using var downloader = Downloader(entry, server, out _);
        downloader.Start();
        await downloader.Completion;

        downloader.Start();
        await downloader.Completion;

        Assert.Equal(ModelDownloadStatus.Installed, Assert.Single(downloader.Progress).Status);
        Assert.Equal(50_000, server.Requests[1].RangeFrom); // it asked
        Assert.Contains(_log, static line => line.Contains("does not resume", StringComparison.Ordinal));
    }

    [Fact]
    public async Task GivenAPartialFileLongerThanTheArchive_WhenStarting_ThenItIsDiscardedAndTheArchiveIsDownloadedWhole()
    {
        var (entry, archive) = Model("zip");
        var partial = ModelInstaller.PartialPath(_root, entry);
        _ = Directory.CreateDirectory(Path.GetDirectoryName(partial)!);
        await File.WriteAllBytesAsync(partial, ModelFixtures.Noise(archive.Length + 10, seed: 9));
        var server = new FakeServer(archive);
        using var downloader = Downloader(entry, server, out _);

        downloader.Start();
        await downloader.Completion;

        Assert.Equal(ModelDownloadStatus.Installed, Assert.Single(downloader.Progress).Status);
        Assert.Null(Assert.Single(server.Requests).RangeFrom);
    }

    [Fact]
    public async Task GivenTheServerRefusesTheRange_WhenResuming_ThenThePartialFileIsDroppedAndTheDownloadStartsAgain()
    {
        var (entry, archive) = Model("zip");
        var partial = ModelInstaller.PartialPath(_root, entry);
        _ = Directory.CreateDirectory(Path.GetDirectoryName(partial)!);
        await File.WriteAllBytesAsync(partial, archive[..1000]); // a prefix the server will answer 416 to
        var server = new FakeServer(archive.Take(10).ToArray()); // a server whose body is shorter than the partial: every Range is out of range
        using var downloader = Downloader(entry, server, out _);

        downloader.Start();
        await downloader.Completion;

        Assert.Equal(2, server.Requests.Count);
        Assert.Equal(1000, server.Requests[0].RangeFrom);
        Assert.Null(server.Requests[1].RangeFrom);
        Assert.False(File.Exists(Path.Combine(_root, ModelFixtures.Id, "README")));
    }

    [Fact]
    public async Task GivenTheDownloadIsCancelled_WhenItStops_ThenNoModelIsInstalledAndThePartialStaysForALaterTry()
    {
        var (entry, archive) = Model("zip");
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var server = new FakeServer(archive) { Gate = gate, GateAfter = 200_000 };
        using var downloader = Downloader(entry, server, out _);
        downloader.Start();
        await WaitUntil(() => File.Exists(ModelInstaller.PartialPath(_root, entry)) && new FileInfo(ModelInstaller.PartialPath(_root, entry)).Length >= 100_000);

        downloader.Cancel();
        await downloader.Completion;

        var progress = Assert.Single(downloader.Progress);
        Assert.Equal(ModelDownloadStatus.Missing, progress.Status);
        Assert.Equal(ModelDownloadError.None, progress.Error);
        Assert.False(Directory.Exists(Path.Combine(_root, ModelFixtures.Id)));
        Assert.True(File.Exists(ModelInstaller.PartialPath(_root, entry)));
        Assert.Contains(_log, static line => line.Contains("cancelled", StringComparison.Ordinal));
    }

    [Fact]
    public async Task GivenAnEntryThatLeavesItsFolder_WhenTheArchiveIsUnpacked_ThenItIsRefusedAndNothingIsWrittenOutside()
    {
        var evil = ModelFixtures.Zip(($"{ModelFixtures.Id}/README", Readme), ("../escaped.txt", Readme));
        var entry = ModelFixtures.Entry("zip", evil, ("README", Readme, true));
        using var downloader = Downloader(entry, new FakeServer(evil), out _);

        downloader.Start();
        await downloader.Completion;

        var progress = Assert.Single(downloader.Progress);
        Assert.Equal(ModelDownloadStatus.Failed, progress.Status);
        Assert.Equal(ModelDownloadError.Archive, progress.Error);
        Assert.False(Directory.Exists(Path.Combine(_root, ModelFixtures.Id)));
        Assert.False(File.Exists(Path.Combine(Path.GetDirectoryName(_root)!, "escaped.txt")));
        Assert.False(File.Exists(Path.Combine(_root, ModelInstaller.StagingFolder, "escaped.txt")));
    }

    [Fact]
    public async Task GivenAFileTheManifestListsIsMissingFromTheArchive_WhenTheFilesAreChecked_ThenNothingIsInstalled()
    {
        var archive = ModelFixtures.Zip(($"{ModelFixtures.Id}/README", Readme));
        var entry = ModelFixtures.Entry("zip", archive, ("README", Readme, true), ("am/weights.bin", Weights, true));
        using var downloader = Downloader(entry, new FakeServer(archive), out _);

        downloader.Start();
        await downloader.Completion;

        Assert.Equal(ModelDownloadError.Archive, Assert.Single(downloader.Progress).Error);
        Assert.False(Directory.Exists(Path.Combine(_root, ModelFixtures.Id)));
    }

    [Fact]
    public async Task GivenAFileWhoseHashIsNotThePinnedOne_WhenTheFilesAreChecked_ThenNothingIsInstalled()
    {
        var archive = ModelFixtures.Zip(($"{ModelFixtures.Id}/README", Readme), ($"{ModelFixtures.Id}/am/weights.bin", Weights));
        var entry = ModelFixtures.Entry("zip", archive, ("README", Readme, true), ("am/weights.bin", ModelFixtures.Noise(Weights.Length, seed: 77), true));
        using var downloader = Downloader(entry, new FakeServer(archive), out _);

        downloader.Start();
        await downloader.Completion;

        Assert.Equal(ModelDownloadError.Archive, Assert.Single(downloader.Progress).Error);
        Assert.False(Directory.Exists(Path.Combine(_root, ModelFixtures.Id)));
    }

    [Fact]
    public async Task GivenAFileWithNoPinnedHash_WhenTheFilesAreChecked_ThenTheModelIsInstalledAndTheFileIsReportedUnpinned()
    {
        var archive = ModelFixtures.Zip(($"{ModelFixtures.Id}/README", Readme), ($"{ModelFixtures.Id}/notes.txt", Readme));
        var entry = ModelFixtures.Entry("zip", archive, ("README", Readme, true), ("notes.txt", Readme, false));
        using var downloader = Downloader(entry, new FakeServer(archive), out _);

        downloader.Start();
        await downloader.Completion;

        Assert.Equal(ModelDownloadStatus.Installed, Assert.Single(downloader.Progress).Status);
        Assert.Contains(_log, static line => line.Contains("1 unpinned", StringComparison.Ordinal));
    }

    [Fact]
    public async Task GivenAnOlderFolderOfTheSameModel_WhenTheNewOneIsInstalled_ThenItIsReplacedWhole()
    {
        var (entry, archive) = Model("zip");
        var old = Path.Combine(_root, ModelFixtures.Id);
        _ = Directory.CreateDirectory(old);
        await File.WriteAllTextAsync(Path.Combine(old, "stale.txt"), "left over from a broken install");
        using var http = new HttpClient(new FakeServer(archive));

        await ModelInstaller.InstallAsync(entry, _root, http, static _ => { }, _log.Add, CancellationToken.None);

        Assert.True(File.Exists(Path.Combine(old, "README")));
        Assert.False(File.Exists(Path.Combine(old, "stale.txt")));
        Assert.False(Directory.Exists(Path.Combine(_root, ModelInstaller.StagingFolder, ModelFixtures.Id)));
    }

    [Fact]
    public async Task GivenTheModelIsAlreadyInstalled_WhenStarting_ThenNothingIsRequested()
    {
        var (entry, archive) = Model("zip");
        _ = Directory.CreateDirectory(Path.Combine(_root, ModelFixtures.Id));
        var server = new FakeServer(archive);
        using var downloader = Downloader(entry, server, out _);

        downloader.Start();
        await downloader.Completion;

        Assert.Equal(ModelDownloadStatus.Installed, Assert.Single(downloader.Progress).Status);
        Assert.Empty(server.Requests);
    }

    [Fact]
    public async Task GivenASourceThatIsNotHttps_WhenStarting_ThenNoRequestIsMade()
    {
        var (entry, archive) = Model("zip");
        entry = entry with { Source = "http://models.example.test/" + ModelFixtures.Id + ".zip" };
        var server = new FakeServer(archive);
        using var downloader = Downloader(entry, server, out _);

        downloader.Start();
        await downloader.Completion;

        Assert.Equal(ModelDownloadError.Network, Assert.Single(downloader.Progress).Error);
        Assert.Empty(server.Requests);
    }

    [Fact]
    public void GivenNothingWasStarted_WhenTheDownloaderIsMade_ThenNothingIsDownloadedAndTheModelIsMissing()
    {
        var (entry, archive) = Model("zip");
        var server = new FakeServer(archive);
        using var downloader = Downloader(entry, server, out _);

        Assert.Equal(ModelDownloadStatus.Missing, Assert.Single(downloader.Progress).Status);
        Assert.Empty(server.Requests);
        Assert.False(Directory.Exists(_root));
    }

    [Fact]
    public void GivenATarWithALinkOrAnAbsoluteOrParentName_WhenExtracting_ThenEachIsRefused()
    {
        var folder = Path.Combine(Path.GetDirectoryName(_root)!, "extract");
        var cases = new (string Name, byte[] Archive)[]
        {
            ("parent", ModelFixtures.TarBz2((("../evil.txt"), Readme))),
            ("absolute", ModelFixtures.TarBz2((("/tmp/evil.txt"), Readme))),
            ("nested parent", ModelFixtures.TarBz2((("a/../../evil.txt"), Readme))),
            ("backslash", ModelFixtures.TarBz2((("a\\..\\evil.txt"), Readme))),
            ("symlink", ModelFixtures.TarBz2WithEntry(new PaxTarEntry(TarEntryType.SymbolicLink, "link") { LinkName = "/etc" }, ("ok.txt", Readme))),
            ("hard link", ModelFixtures.TarBz2WithEntry(new PaxTarEntry(TarEntryType.HardLink, "link") { LinkName = "ok.txt" }, ("ok.txt", Readme))),
        };

        foreach (var (name, archive) in cases)
        {
            var file = Path.Combine(Path.GetDirectoryName(_root)!, "case-" + name.Replace(' ', '-') + ".tar.bz2");
            File.WriteAllBytes(file, archive);
            _ = Assert.Throws<InvalidDataException>(() => ArchiveExtractor.Extract(file, "tar.bz2", Path.Combine(folder, name.Replace(' ', '-')), 1 << 20));
        }

        Assert.False(File.Exists(Path.Combine(folder, "evil.txt")));
        Assert.False(File.Exists(Path.Combine(Path.GetDirectoryName(folder)!, "evil.txt")));
        Assert.False(File.Exists("/tmp/evil.txt"));
    }

    [Fact]
    public void GivenAZipWithASymlinkOrAParentName_WhenExtracting_ThenEachIsRefused()
    {
        var folder = Path.Combine(Path.GetDirectoryName(_root)!, "extract");
        var cases = new (string Name, byte[] Archive)[]
        {
            ("parent", ModelFixtures.Zip(("../evil.txt", Readme))),
            ("absolute", ModelFixtures.Zip(("/tmp/evil.txt", Readme))),
            ("symlink", ModelFixtures.ZipWithSymlink("link", "/etc")),
        };

        foreach (var (name, archive) in cases)
        {
            var file = Path.Combine(Path.GetDirectoryName(_root)!, "case-" + name + ".zip");
            File.WriteAllBytes(file, archive);
            _ = Assert.Throws<InvalidDataException>(() => ArchiveExtractor.Extract(file, "zip", Path.Combine(folder, name), 1 << 20));
        }

        Assert.False(File.Exists(Path.Combine(folder, "evil.txt")));
        Assert.False(File.Exists(Path.Combine(Path.GetDirectoryName(folder)!, "evil.txt")));
    }

    [Fact]
    public void GivenAnArchiveThatUnpacksToMoreThanTheLimit_WhenExtracting_ThenItIsRefused()
    {
        var file = Path.Combine(Path.GetDirectoryName(_root)!, "big.zip");
        _ = Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllBytes(file, ModelFixtures.Zip(("a/big.bin", new byte[100_000])));

        _ = Assert.Throws<InvalidDataException>(() => ArchiveExtractor.Extract(file, "zip", Path.Combine(Path.GetDirectoryName(file)!, "out"), 10_000));
    }

    [Theory]
    [InlineData("./model/file.txt", true)]
    [InlineData("model/./file.txt", true)]
    [InlineData("model/dir/", true)]
    [InlineData("../file.txt", false)]
    [InlineData("model/../../file.txt", false)]
    [InlineData("/etc/passwd", false)]
    [InlineData("C:/windows/x", false)]
    [InlineData("a\\b", false)]
    public void GivenAnEntryName_WhenCheckingItsPath_ThenOnlyAPlainRelativePathInsideTheFolderPasses(string name, bool allowed)
    {
        var root = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "vocaterra-g03-names"));

        if (allowed)
        {
            Assert.StartsWith(root, ArchiveExtractor.SafePath(root, name), StringComparison.Ordinal);
        }
        else
        {
            _ = Assert.Throws<InvalidDataException>(() => ArchiveExtractor.SafePath(root, name));
        }
    }

    private (ModelEntry Entry, byte[] Archive) Model(string format)
    {
        (string, byte[])[] files = [($"{ModelFixtures.Id}/README", Readme), ($"{ModelFixtures.Id}/am/weights.bin", Weights)];
        var archive = format == "zip" ? ModelFixtures.Zip(files) : ModelFixtures.TarBz2(files);
        return (ModelFixtures.Entry(format, archive, ("README", Readme, true), ("am/weights.bin", Weights, true)), archive);
    }

    private SpeechModelDownloader Downloader(ModelEntry entry, FakeServer server, out string root)
    {
        root = _root;
        return new SpeechModelDownloader(_root, ModelFixtures.Manifest(entry), _log.Add, server);
    }

    private static async Task WaitUntil(Func<bool> condition)
    {
        var deadline = HangGuard.DeadlineAfter(20_000); // a hang guard only: the condition is met in milliseconds
        while (!condition())
        {
            Assert.False(HangGuard.Passed(deadline), HangGuard.Hung("the download did not get as far as the test waits for", 20_000));
            await Task.Delay(10);
        }
    }
}
