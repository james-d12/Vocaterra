using System.Formats.Tar;
using System.IO.Compression;
using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using ICSharpCode.SharpZipLib.BZip2;
using Vocaterra.Nlp.Asr.Models;

namespace Vocaterra.Game.Tests.Models;

/// <summary>Tiny generated archives and their manifest rows for the download tests (G03): real SHA-256 hashes, no real model and no network.</summary>
internal static class ModelFixtures
{
    public const string Id = "test-model-1";

    /// <summary>Bytes that do not compress, so an archive is big enough to be cut in the middle.</summary>
    public static byte[] Noise(int length, int seed = 1)
    {
        var bytes = new byte[length];
        var block = SHA256.HashData(BitConverter.GetBytes(seed));
        for (var i = 0; i < length; i += block.Length)
        {
            Array.Copy(block, 0, bytes, i, Math.Min(block.Length, length - i));
            block = SHA256.HashData(block);
        }

        return bytes;
    }

    public static string Sha(byte[] bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));

    public static byte[] Zip(params (string Path, byte[] Data)[] entries)
    {
        using var stream = new MemoryStream();
        using (var zip = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var (path, data) in entries)
            {
                using var entry = zip.CreateEntry(path).Open();
                entry.Write(data);
            }
        }

        return stream.ToArray();
    }

    public static byte[] ZipWithSymlink(string path, string target)
    {
        using var stream = new MemoryStream();
        using (var zip = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            var entry = zip.CreateEntry(path);
            entry.ExternalAttributes = (0xA000 | 0x1FF) << 16; // a Unix symbolic link
            using var writer = new StreamWriter(entry.Open());
            writer.Write(target);
        }

        return stream.ToArray();
    }

    public static byte[] TarBz2(params (string Path, byte[] Data)[] entries) => Compress(Tar(entries, extra: null));

    public static byte[] TarBz2WithEntry(TarEntry extra, params (string Path, byte[] Data)[] entries) => Compress(Tar(entries, extra));

    public static byte[] Compress(byte[] tar)
    {
        using var input = new MemoryStream(tar);
        using var output = new MemoryStream();
        BZip2.Compress(input, output, isStreamOwner: false, level: 1);
        return output.ToArray();
    }

    private static byte[] Tar(IEnumerable<(string Path, byte[] Data)> entries, TarEntry? extra)
    {
        using var stream = new MemoryStream();
        using (var writer = new TarWriter(stream, TarEntryFormat.Pax, leaveOpen: true))
        {
            foreach (var (path, data) in entries)
            {
                writer.WriteEntry(new PaxTarEntry(TarEntryType.RegularFile, path) { DataStream = new MemoryStream(data) });
            }

            if (extra is not null)
            {
                writer.WriteEntry(extra);
            }
        }

        return stream.ToArray();
    }

    /// <summary>The manifest row of a model whose archive is <paramref name="archive"/> and whose folder holds <paramref name="files"/> (a null hash is an unpinned file).</summary>
    public static ModelEntry Entry(string format, byte[] archive, params (string Path, byte[] Data, bool Pinned)[] files) =>
        new(Id, ModelRoles.AsrConstrained, "Test model", "1", "Apache-2.0", "https://models.example.test/" + Id + (format == "zip" ? ".zip" : ".tar.bz2"),
            new ModelArchive(format, Sha(archive), archive.Length),
            [.. files.Select(static f => new ModelFile(f.Path, f.Pinned ? Sha(f.Data) : null, f.Data.Length))],
            null);

    public static ModelManifest Manifest(ModelEntry entry) => new(ModelManifest.CurrentSchemaVersion, [entry]);
}

/// <summary>A server that is a function of the request, so a test controls the bytes, the Range answer and where a connection breaks. No socket is opened.</summary>
internal sealed class FakeServer(byte[] body) : HttpMessageHandler
{
    private readonly byte[] _body = body;

    public bool SupportsRange { get; set; } = true;

    /// <summary>When set, a response delivers this many bytes of its body and then the connection resets (once; the next request is served whole).</summary>
    public int? CutAfter { get; set; }

    /// <summary>When set, a response waits on this after <see cref="GateAfter"/> bytes (a cancel ends the wait).</summary>
    public TaskCompletionSource? Gate { get; set; }

    public int GateAfter { get; set; }

    public List<Sent> Requests { get; } = [];

    public sealed record Sent(Uri Uri, long? RangeFrom, bool HasUserAgent, bool HasAuthorization, bool HasCookie, int HeaderCount);

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var from = request.Headers.Range?.Ranges.FirstOrDefault()?.From;
        Requests.Add(new Sent(request.RequestUri!, from, request.Headers.UserAgent.Count > 0, request.Headers.Authorization is not null, request.Headers.Contains("Cookie"), request.Headers.Count()));
        var start = SupportsRange && from is { } f ? (int)f : 0;
        if (SupportsRange && from is { } over && over >= _body.Length)
        {
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.RequestedRangeNotSatisfiable));
        }

        var cut = CutAfter;
        CutAfter = null;
        var content = new StreamContent(new ScriptedStream(_body, start, cut, Gate, GateAfter));
        var response = new HttpResponseMessage(start > 0 ? HttpStatusCode.PartialContent : HttpStatusCode.OK) { Content = content };
        content.Headers.ContentLength = _body.Length - start;
        if (start > 0)
        {
            content.Headers.ContentRange = new ContentRangeHeaderValue(start, _body.Length - 1, _body.Length);
        }

        return Task.FromResult(response);
    }

    private sealed class ScriptedStream(byte[] body, int start, int? cutAfter, TaskCompletionSource? gate, int gateAfter) : Stream
    {
        private readonly int _start = start;
        private int _position = start;

        public override bool CanRead => true;

        public override bool CanSeek => false;

        public override bool CanWrite => false;

        public override long Length => throw new NotSupportedException();

        public override long Position
        {
            get => throw new NotSupportedException();
            set => throw new NotSupportedException();
        }

        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            var served = _position - _start;
            if (cutAfter is { } cut && served >= cut)
            {
                throw new IOException("connection reset by the test");
            }

            if (gate is not null && served >= gateAfter)
            {
                await gate.Task.WaitAsync(cancellationToken);
            }

            var limit = cutAfter is { } c ? Math.Min(body.Length, _start + c) : body.Length;
            if (gate is not null && served < gateAfter)
            {
                limit = Math.Min(limit, _start + gateAfter);
            }

            var count = Math.Min(Math.Min(buffer.Length, 16 * 1024), limit - _position);
            if (count <= 0)
            {
                return 0;
            }

            body.AsMemory(_position, count).CopyTo(buffer);
            _position += count;
            return count;
        }

        public override void Flush()
        {
        }

        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

        public override void SetLength(long value) => throw new NotSupportedException();

        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }
}
