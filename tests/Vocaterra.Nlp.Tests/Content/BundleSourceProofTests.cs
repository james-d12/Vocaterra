using System.IO.Compression;
using System.Text;
using System.Text.Json.Nodes;
using Vocaterra.Nlp.ContentBuilder;
using Vocaterra.Nlp.Core.Determinism;
using Xunit.Abstractions;

namespace Vocaterra.Nlp.Content.Tests;

/// <summary>
/// CL10's proof (M123, ADR 0013). Over the real bundle <c>content/game-v1</c>, read-only: a directory source and an identity layout (every file mapped to itself,
/// and again as one folder mapping per folder) give the same file list, the same bytes, the same content hash and the same loaded catalogs. Over a temporary
/// copy that moves the files into a layered tree (agents to <c>game/npcs/&lt;id&gt;/behaviour.json</c>, the rest under <c>languages/es</c>, dialogue split by NPC
/// into <c>languages/es/npcs/&lt;id&gt;/lines.json</c>): the same hash where the bytes are unchanged, the same catalogs, and every problem names the physical file.
/// </summary>
public sealed class BundleSourceProofTests(ITestOutputHelper output) : IDisposable
{
    private readonly List<string> _temporary = [];

    public void Dispose()
    {
        foreach (var folder in _temporary)
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    /// <summary>The catalogs, the policies and the lexicon's size as text, so that two loads can be compared whole.</summary>
    internal static string FullSnapshot(ContentBundle bundle)
    {
        return string.Join(
            "\n",
            CatalogLoaderTests.Snapshot(bundle),
            CanonicalJson.Serialize(bundle.FeedbackPolicy),
            CanonicalJson.Serialize(bundle.EvaluationConfig),
            CanonicalJson.Serialize(bundle.Effects),
            string.Join(",", bundle.Cefr.Select(static pair => pair.Key + "=" + string.Join(" ", pair.Value))),
            bundle.Lexicon.Entries.Count + "/" + bundle.Lexicon.Lemmas.Count,
            string.Join(",", bundle.LexiconSources.Keys),
            string.Join(",", bundle.HostFilePaths),
            bundle.ContentHash);
    }

    private static LayoutMapping Map(string from, string to)
    {
        return new LayoutMapping(from, to);
    }

    private string Scratch()
    {
        var folder = Path.Combine(Path.GetTempPath(), "vocaterra-source-proof-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        _temporary.Add(folder);
        return folder;
    }

    private static void AssertSameBytes(IBundleSource expected, IBundleSource actual)
    {
        Assert.Equal(expected.Paths, actual.Paths);
        foreach (var path in expected.Paths)
        {
            Assert.True(expected.ReadBytes(path).AsSpan().SequenceEqual(actual.ReadBytes(path)), $"{path} differs");
        }
    }

    // ---- over the real bundle, read-only

    [Fact]
    public void AnIdentityLayoutGivesTheDirectorysFilesBytesHashAndCatalogs_OverTheRealBundle()
    {
        var directory = new DirectorySource(TestSupport.BundleDir);
        var layout = LayoutFile.Identity(directory.Paths);
        var layoutFile = Path.Combine(Scratch(), "layout.json");
        File.WriteAllText(layoutFile, layout.ToJson(), new UTF8Encoding(false));

        // The layout file is not beside the bundle: the content root is named.
        var identity = LayoutSource.Open(layoutFile, TestSupport.BundleDir);

        AssertSameBytes(directory, identity);
        Assert.Equal(TestSupport.Bundle.Manifest, ContentManifest.Compute(identity));
        Assert.Equal(TestSupport.Bundle.ContentHash, ContentManifest.Compute(identity).BundleHash);
        var loaded = SpanishContent.Load(identity);
        Assert.Equal(FullSnapshot(TestSupport.Bundle), FullSnapshot(loaded));
        Assert.Equal(TestSupport.Bundle.Manifest, loaded.Manifest);
        output.WriteLine($"identity layout over the real bundle: {identity.Paths.Count} files, hash {loaded.ContentHash}");
    }

    [Fact]
    public void AnIdentityLayoutOfFolderMappingsGivesTheSameFilesBytesAndHash_OverTheRealBundle()
    {
        var directory = new DirectorySource(TestSupport.BundleDir);
        var mappings = new List<LayoutMapping>();
        foreach (var folder in Directory.GetDirectories(TestSupport.BundleDir).Select(static path => Path.GetFileName(path)).Order(StringComparer.Ordinal))
        {
            mappings.Add(Map(folder + "/", folder + "/"));
        }

        foreach (var file in Directory.GetFiles(TestSupport.BundleDir).Select(static path => Path.GetFileName(path)).Where(static name => name != ContentPaths.Manifest).Order(StringComparer.Ordinal))
        {
            mappings.Add(Map(file, file));
        }

        var folders = LayoutSource.Open(new LayoutFile(mappings), "layout.json", TestSupport.BundleDir);

        AssertSameBytes(directory, folders);
        Assert.Equal(TestSupport.Bundle.ContentHash, ContentManifest.Compute(folders).BundleHash);
    }

    [Fact]
    public void LoadingADirectoryByItsPathAndThroughADirectorySourceIsTheSame()
    {
        using var copy = new TempBundle();

        var byPath = copy.Load(verifyHashes: true);
        var bySource = SpanishContent.Load(new DirectorySource(copy.Directory));

        Assert.Equal(FullSnapshot(byPath), FullSnapshot(bySource));
        Assert.Equal(byPath.Manifest, bySource.Manifest);
    }

    // ---- over a temporary copy moved into layers

    // Moves the copy's files into a layered tree under layers/ and writes layout.json at the copy's root (the manifest stays where it is). Returns the layout.
    internal static LayoutFile Layer(TempBundle copy, bool splitDialogueByNpc = false)
    {
        var root = copy.Directory;
        var folders = Directory.GetDirectories(root).Select(static path => Path.GetFileName(path)).Where(static name => name != "layers").Order(StringComparer.Ordinal).ToList();
        var files = Directory.GetFiles(root).Select(static path => Path.GetFileName(path)).Where(static name => name is not (ContentPaths.Manifest or LayoutFile.FileName)).Order(StringComparer.Ordinal).ToList();
        var mappings = new List<LayoutMapping>();

        static void MoveFile(string root, string from, string to)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(root, to))!);
            File.Move(Path.Combine(root, from), Path.Combine(root, to));
        }

        static void MoveFolder(string root, string from, string to)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(root, to))!);
            Directory.Move(Path.Combine(root, from), Path.Combine(root, to));
        }

        foreach (var folder in folders)
        {
            switch (folder)
            {
                case "agents":
                    foreach (var file in Directory.GetFiles(Path.Combine(root, folder)).Select(static path => Path.GetFileNameWithoutExtension(path)).ToList())
                    {
                        MoveFile(root, $"agents/{file}.json", $"layers/game/npcs/{file}/behaviour.json");
                    }

                    Directory.Delete(Path.Combine(root, folder));
                    mappings.Add(Map("agents/{id}.json", "layers/game/npcs/{id}/behaviour.json"));
                    break;
                case "dialogue" when splitDialogueByNpc:
                    foreach (var file in Directory.GetFiles(Path.Combine(root, folder)).Select(static path => Path.GetFileNameWithoutExtension(path)).ToList())
                    {
                        MoveFile(root, $"dialogue/{file}.json", $"layers/languages/es/npcs/{file}/lines.json");
                    }

                    Directory.Delete(Path.Combine(root, folder));
                    mappings.Add(Map("dialogue/{id}.json", "layers/languages/es/npcs/{id}/lines.json"));
                    break;
                case "game":
                case "effects":
                    MoveFolder(root, folder, $"layers/game/{(folder == "game" ? "host" : folder)}");
                    mappings.Add(Map(folder + "/", $"layers/game/{(folder == "game" ? "host" : folder)}/"));
                    break;
                default:
                    MoveFolder(root, folder, $"layers/languages/es/{folder}");
                    mappings.Add(Map(folder + "/", $"layers/languages/es/{folder}/"));
                    break;
            }
        }

        foreach (var file in files)
        {
            MoveFile(root, file, "layers/" + file);
            mappings.Add(Map(file, "layers/" + file));
        }

        var layout = new LayoutFile(mappings);
        File.WriteAllText(Path.Combine(root, LayoutFile.FileName), layout.ToJson(), new UTF8Encoding(false));
        return layout;
    }

    private static ContentLoadOptions Verified { get; } = new() { VerifyHashes = true };

    [Fact]
    public void MovingTheFilesIntoLayers_WithTheBytesUnchanged_LeavesTheHashTheManifestAndTheCatalogsAlone()
    {
        using var copy = new TempBundle();
        var before = copy.Load(verifyHashes: true);
        var manifestText = File.ReadAllText(copy.PathOf(ContentPaths.Manifest));
        Layer(copy);
        Assert.False(File.Exists(copy.PathOf("agents/baker.json")));
        Assert.True(File.Exists(copy.PathOf("layers/game/npcs/baker/behaviour.json")));

        var source = LayoutSource.Open(copy.PathOf(LayoutFile.FileName));
        var after = SpanishContent.Load(source, Verified);

        Assert.Equal(before.ContentHash, after.ContentHash);
        Assert.Equal(before.Manifest, after.Manifest);
        Assert.Equal(FullSnapshot(before), FullSnapshot(after));
        Assert.Equal(before.Manifest, ContentManifest.Compute(source));
        Assert.Contains("agents/baker.json", source.Paths);
        Assert.Equal("layers/game/npcs/baker/behaviour.json", source.PhysicalName("agents/baker.json"));
        Assert.Equal(manifestText, File.ReadAllText(copy.PathOf(ContentPaths.Manifest)));
        output.WriteLine($"layered copy: {source.Paths.Count} files, hash {after.ContentHash} (unchanged)");
    }

    [Fact]
    public void TheDialogueSplitByNpcIntoLayers_LoadsToTheSameCatalogs_AndTheHashOfTheSameFilesInOneFolder()
    {
        using var copy = new TempBundle();
        var original = copy.Load(verifyHashes: true);

        // The flat copy: one dialogue file per NPC (the first word of a pool's key), the original removed.
        var pools = JsonNode.Parse(copy.Read("dialogue/dialogue.json"))!["pools"]!.AsObject();
        var groups = new SortedDictionary<string, JsonObject>(StringComparer.Ordinal);
        foreach (var key in pools.Select(static pair => pair.Key).ToList())
        {
            var owner = key.Split('.', '_')[0];
            var node = pools[key];
            pools.Remove(key);
            (groups.TryGetValue(owner, out var group) ? group : groups[owner] = new JsonObject())[key] = node;
        }

        copy.Delete("dialogue/dialogue.json");
        copy.EditJson("provenance.json", root => root["items"]!.AsArray().Remove(root["items"]!.AsArray().First(item => item!["path"]!.GetValue<string>() == "dialogue/dialogue.json")));
        foreach (var (owner, group) in groups)
        {
            CatalogLoaderTests.AddFile(copy, $"dialogue/{owner}.json", new JsonObject { ["pools"] = group }.ToJsonString());
        }

        var flat = copy.Rehash();
        Assert.NotEqual(original.ContentHash, flat.BundleHash);
        Assert.Equal(CatalogLoaderTests.Snapshot(original), CatalogLoaderTests.Snapshot(copy.Load(verifyHashes: true)));

        Layer(copy, splitDialogueByNpc: true);
        var source = LayoutSource.Open(copy.PathOf(LayoutFile.FileName));
        var layered = SpanishContent.Load(source, Verified);

        Assert.Equal(flat.BundleHash, layered.ContentHash);
        Assert.Equal(CatalogLoaderTests.Snapshot(original), CatalogLoaderTests.Snapshot(layered));
        Assert.Contains("dialogue/baker.json", source.Paths);
        Assert.Equal("layers/languages/es/npcs/baker/lines.json", source.PhysicalName("dialogue/baker.json"));
        output.WriteLine($"dialogue split into {groups.Count} NPC files under layers/languages/es/npcs: hash {layered.ContentHash} (the flat split's)");
    }

    [Fact]
    public void AProblemWithALayeredFileNamesThePhysicalFile()
    {
        using var copy = new TempBundle();
        Layer(copy);
        File.AppendAllText(copy.PathOf("layers/game/npcs/baker/behaviour.json"), "\n");
        File.AppendAllText(copy.PathOf("layers/game/host/items.json"), "\n");

        var problems = Assert.Throws<ContentValidationException>(() => SpanishContent.Load(LayoutSource.Open(copy.PathOf(LayoutFile.FileName)), Verified)).Problems;

        Assert.Contains(problems, static problem => problem.StartsWith("layers/game/npcs/baker/behaviour.json (as agents/baker.json): hash mismatch", StringComparison.Ordinal));
        Assert.Contains(problems, static problem => problem.StartsWith("layers/game/host/items.json (as game/items.json): hash mismatch", StringComparison.Ordinal));
        Assert.DoesNotContain(problems, static problem => problem.Contains("layers/layers", StringComparison.Ordinal));
    }

    [Fact]
    public void AnUnverifiedLoadOfADamagedLayeredAgentNamesThePhysicalFile()
    {
        using var copy = new TempBundle();
        Layer(copy);
        File.WriteAllText(copy.PathOf("layers/game/npcs/baker/behaviour.json"), "{ not json");

        var problems = Assert.Throws<ContentValidationException>(() => SpanishContent.Load(LayoutSource.Open(copy.PathOf(LayoutFile.FileName)), new ContentLoadOptions { VerifyHashes = false })).Problems;

        Assert.Contains(problems, static problem => problem.StartsWith("layers/game/npcs/baker/behaviour.json (as agents/baker.json): ", StringComparison.Ordinal));
    }

    [Fact]
    public void ADirectorySourcesProblemsReadAsTheyAlwaysDid()
    {
        using var copy = new TempBundle();
        copy.Touch("prompts/prompts.json");

        var problems = Assert.Throws<ContentValidationException>(() => SpanishContent.Load(new DirectorySource(copy.Directory), Verified)).Problems;

        Assert.Contains(problems, static problem => problem.StartsWith("prompts/prompts.json: hash mismatch", StringComparison.Ordinal));
        Assert.DoesNotContain(problems, static problem => problem.Contains(" (as ", StringComparison.Ordinal));
    }

    [Fact]
    public void AFileOfTheLayoutThatIsNotBytesTheManifestKnows_IsAHashMismatch_AndAMissingMappedFileCannotLoad()
    {
        using var copy = new TempBundle();
        Layer(copy);
        File.AppendAllText(copy.PathOf("layers/provenance.json"), "\n");

        var problems = Assert.Throws<ContentValidationException>(() => SpanishContent.Load(LayoutSource.Open(copy.PathOf(LayoutFile.FileName)), Verified)).Problems;

        Assert.Contains(problems, static problem => problem.StartsWith("layers/provenance.json (as provenance.json): hash mismatch", StringComparison.Ordinal));
    }

    // ---- the content tool takes the layout

    private static (int Code, string Output, string Error) Run(params string[] args)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        var code = Program.Run(args, output, error);
        return (code, output.ToString().Replace("\r\n", "\n", StringComparison.Ordinal), error.ToString().Replace("\r\n", "\n", StringComparison.Ordinal));
    }

    [Fact]
    public void GateCheckTakesTheLayout_AndGivesTheVerdictOfTheFolder()
    {
        // M124 (CL21) put --layout on the tool's commands; main's gate-check (PR #94) reads the bundle the same way (CLm3).
        using var copy = new TempBundle();
        string[] options = ["--level", "a2", "--strict", "--cefr-report-level", "a1"];
        var folder = Run(["gate-check", copy.Directory, .. options]);
        Layer(copy);
        var layered = Run(["gate-check", copy.Directory, "--layout", copy.PathOf(LayoutFile.FileName), .. options]);

        Assert.Equal(folder.Code, layered.Code);
        Assert.Equal(folder.Error, layered.Error);
        var okLine = static (string text) => text.Split('\n').First(static line => line.StartsWith("OK:", StringComparison.Ordinal));
        Assert.Equal(okLine(folder.Output), okLine(layered.Output));
        Assert.Contains("== cefr-check a1 (report)", layered.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void HashValidateAndPackTakeTheLayout_AndWriteTheManifestWithVirtualPaths()
    {
        using var copy = new TempBundle();
        var manifestText = File.ReadAllText(copy.PathOf(ContentPaths.Manifest));
        var hash = copy.Load(verifyHashes: true).ContentHash;
        Layer(copy);
        var layout = copy.PathOf(LayoutFile.FileName);

        File.WriteAllText(copy.PathOf(ContentPaths.Manifest), manifestText.Replace(hash, new string('0', hash.Length), StringComparison.Ordinal));
        var (hashCode, hashOutput, hashError) = Run("hash", copy.Directory, "--layout", layout);
        Assert.Equal(Program.ExitOk, hashCode);
        Assert.Equal(string.Empty, hashError);
        Assert.Contains($"hash {hash}", hashOutput, StringComparison.Ordinal);
        Assert.Equal(manifestText, File.ReadAllText(copy.PathOf(ContentPaths.Manifest)));

        var (validateCode, validateOutput, validateError) = Run("validate", copy.Directory, "--layout", layout);
        Assert.Equal(Program.ExitOk, validateCode);
        Assert.Equal(string.Empty, validateError);
        Assert.Contains($"hash {hash}", validateOutput, StringComparison.Ordinal);

        var archive = Path.Combine(Scratch(), "bundle.zip");
        var (packCode, packOutput, packError) = Run("pack", copy.Directory, archive, "--layout", layout);
        Assert.Equal(Program.ExitOk, packCode);
        Assert.Equal(string.Empty, packError);
        Assert.Contains($"bundle hash {hash}", packOutput, StringComparison.Ordinal);
        using (var zip = ZipFile.OpenRead(archive))
        {
            var names = zip.Entries.Select(static entry => entry.FullName).ToList();
            Assert.Contains("agents/baker.json", names);
            Assert.Contains("manifest.json", names);
            Assert.DoesNotContain(names, static name => name.StartsWith("layers/", StringComparison.Ordinal) || name == LayoutFile.FileName);
        }

        var (verifyCode, verifyOutput, _) = Run("verify-pack", archive);
        Assert.Equal(Program.ExitOk, verifyCode);
        Assert.Contains($"bundle hash {hash}", verifyOutput, StringComparison.Ordinal);
    }

    [Fact]
    public void ALayoutCommandReportsAProblemNamingThePhysicalFile_AndARefusedLayoutExitsWithOne()
    {
        using var copy = new TempBundle();
        Layer(copy);
        var layout = copy.PathOf(LayoutFile.FileName);
        File.AppendAllText(copy.PathOf("layers/game/npcs/smith/behaviour.json"), "\n");

        var (code, _, error) = Run("validate", copy.Directory, "--layout", layout);
        Assert.Equal(Program.ExitInvalid, code);
        Assert.Contains("layers/game/npcs/smith/behaviour.json (as agents/smith.json): hash mismatch", error, StringComparison.Ordinal);

        File.WriteAllText(layout, new LayoutFile([Map("agents/{id}.json", "nowhere/{id}.json")]).ToJson());
        foreach (var command in new[] { "validate", "hash", "lint", "cefr-check" })
        {
            var args = command == "cefr-check" ? new[] { command, copy.Directory, "--layout", layout, "--level", "a1" } : new[] { command, copy.Directory, "--layout", layout };
            var (refusedCode, _, refused) = Run(args);
            Assert.Equal(Program.ExitInvalid, refusedCode);
            Assert.Contains("matches no file", refused, StringComparison.Ordinal);
        }

        var (packCode, _, packError) = Run("pack", copy.Directory, Path.Combine(Scratch(), "x.zip"), "--layout", layout);
        Assert.Equal(Program.ExitInvalid, packCode);
        Assert.Contains("matches no file", packError, StringComparison.Ordinal);
    }

    [Fact]
    public void LintAndCefrCheckTakeTheLayoutToo_AndReportTheSameAsOnTheFlatFolder()
    {
        using var copy = new TempBundle();
        var (flatLintCode, flatLint, _) = Run("lint", copy.Directory);
        var (flatCefrCode, flatCefr, _) = Run("cefr-check", copy.Directory, "--level", "a2");
        Layer(copy);
        var layout = copy.PathOf(LayoutFile.FileName);

        var (lintCode, lint, lintError) = Run("lint", copy.Directory, "--layout", layout);
        var (cefrCode, cefr, cefrError) = Run("cefr-check", copy.Directory, "--layout", layout, "--level", "a2");

        Assert.Equal(string.Empty, lintError + cefrError);
        Assert.Equal((flatLintCode, flatLint), (lintCode, lint));
        Assert.Equal((flatCefrCode, flatCefr), (cefrCode, cefr));
    }

    [Fact]
    public void TheUsageNamesTheLayoutOption_AndAMissingValueIsAUsageError()
    {
        var (_, usage, _) = Run("help");
        var (code, _, error) = Run("validate", "somewhere", "--layout");

        Assert.Contains("--layout <file>", usage, StringComparison.Ordinal);
        Assert.Equal(Program.ExitUsage, code);
        Assert.Contains("Option '--layout' needs a value", error, StringComparison.Ordinal);
    }
}
