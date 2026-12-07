using System.Security.Cryptography;

namespace Vocaterra.Nlp.Content.Tests;

/// <summary>
/// M112: a host-owned binary file (the pre-rendered speech) is hashed as a stream and not held by the load, so a load costs the text of the bundle and not
/// the size of its audio; every check the load made on the bytes stays.
/// </summary>
public class StreamedHostFileTests
{
    private const string ClipPath = "speech/test-clip.wav";

    // A bundle with one binary host file of the given size (listed in provenance as model output, like the speech clips) and the manifest rehashed.
    private static TempBundle BundleWithClip(int size)
    {
        var bundle = new TempBundle();
        Directory.CreateDirectory(Path.GetDirectoryName(bundle.PathOf(ClipPath))!);
        File.WriteAllBytes(bundle.PathOf(ClipPath), Clip(size));
        bundle.Edit(
            "provenance.json",
            "{ \"path\": \"lexicon/game.json\", ",
            "{ \"path\": \"" + ClipPath + "\", \"generatedBy\": \"model-output\", \"model\": \"test\", \"approvedBy\": null, \"approvedOn\": null },\n    { \"path\": \"lexicon/game.json\", ");
        bundle.Rehash();
        return bundle;
    }

    // Not valid UTF-8 and not text by extension: deterministic bytes.
    private static byte[] Clip(int size)
    {
        var data = new byte[size];
        for (var i = 0; i < size; i++)
        {
            data[i] = (byte)(0x80 | ((i * 31) & 0x7F));
        }

        return data;
    }

    [Fact]
    public void TheManifestEntryOfABinaryFileIsTheSha256OfItsBytes()
    {
        using var bundle = BundleWithClip(300_000);

        var entry = bundle.Load(verifyHashes: true).Manifest.Files.Single(file => file.Path == ClipPath);

        Assert.Equal(Convert.ToHexStringLower(SHA256.HashData(Clip(300_000))), entry.Sha256);
        Assert.Equal(300_000, entry.Bytes);
    }

    [Fact]
    public void ABinaryHostFileIsListedAndReadBackFromTheVerifiedFile()
    {
        using var bundle = BundleWithClip(10_000);
        var loaded = bundle.Load(verifyHashes: true);

        Assert.Contains(ClipPath, loaded.HostFilePaths);
        Assert.True(loaded.TryReadHostFile(ClipPath, out var bytes));
        Assert.Equal(Clip(10_000), bytes.ToArray());
    }

    [Fact]
    public void ABinaryHostFileThatChangedAfterTheLoadIsNotReturned()
    {
        using var bundle = BundleWithClip(10_000);
        var loaded = bundle.Load(verifyHashes: true);
        var changed = Clip(10_000);
        changed[5] ^= 1;
        File.WriteAllBytes(bundle.PathOf(ClipPath), changed);

        Assert.False(loaded.TryReadHostFile(ClipPath, out var bytes));
        Assert.True(bytes.IsEmpty);

        File.Delete(bundle.PathOf(ClipPath));
        Assert.False(loaded.TryReadHostFile(ClipPath, out _));
    }

    [Fact]
    public void ATamperedBinaryFileIsRefusedAtLoadNamingTheFile()
    {
        using var bundle = BundleWithClip(10_000);
        var tampered = Clip(10_000);
        tampered[9_999] ^= 0x10;
        File.WriteAllBytes(bundle.PathOf(ClipPath), tampered);

        var ex = Assert.Throws<ContentValidationException>(() => bundle.Load(verifyHashes: true));

        Assert.Contains(ex.Problems, problem => problem.StartsWith(ClipPath + ": hash mismatch", StringComparison.Ordinal));
    }

    [Fact]
    public void AFileOfAnotherLengthIsRefusedAtLoad()
    {
        using var bundle = BundleWithClip(10_000);
        File.AppendAllText(bundle.PathOf(ClipPath), "x");

        var ex = Assert.Throws<ContentValidationException>(() => bundle.Load(verifyHashes: true));

        Assert.Contains(ex.Problems, problem => problem.StartsWith(ClipPath + ":", StringComparison.Ordinal));
    }

    [Fact]
    public void ALoadDoesNotAllocateTheSizeOfABinaryFile()
    {
        const int size = 48 * 1024 * 1024;
        using var bundle = BundleWithClip(size);
        _ = bundle.Load(verifyHashes: true); // warm up: the language pack, its tables and the JIT.

        var before = GC.GetAllocatedBytesForCurrentThread();
        var loaded = bundle.Load(verifyHashes: true);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        // The text of a light bundle and a block buffer; a whole-file read would add the 48 MB.
        Assert.True(allocated < size / 2, $"One load allocated {allocated / (1024 * 1024)} MB for a bundle with a {size / (1024 * 1024)} MB clip.");
        GC.KeepAlive(loaded);
    }
}
