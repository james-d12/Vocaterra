using System.Text;
using System.Text.Json;

namespace Vocaterra.Nlp.Content.Tests;

/// <summary>The directory source and the layout source (CL10, M108, ADR 0013): what each presents, and each refusal of a layout, with the file named.</summary>
public sealed class LayoutSourceTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "vocaterra-layout-tests-" + Guid.NewGuid().ToString("N"));
    private readonly string _outside = Path.Combine(Path.GetTempPath(), "vocaterra-layout-outside-" + Guid.NewGuid().ToString("N"));

    public LayoutSourceTests()
    {
        Directory.CreateDirectory(_root);
        Directory.CreateDirectory(_outside);
    }

    public void Dispose()
    {
        Directory.Delete(_root, recursive: true);
        Directory.Delete(_outside, recursive: true);
    }

    private void Write(string relative, string text = "x")
    {
        var path = Path.Combine(_root, relative.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text, new UTF8Encoding(false));
    }

    private static LayoutMapping Map(string from, string to, bool optional = false)
    {
        return new LayoutMapping(from, to, optional);
    }

    private LayoutSource Open(params LayoutMapping[] mappings)
    {
        return LayoutSource.Open(new LayoutFile(mappings), "layout.json", _root);
    }

    private string[] Refused(params LayoutMapping[] mappings)
    {
        return Assert.Throws<ContentValidationException>(() => Open(mappings)).Problems.ToArray();
    }

    private static string Text(IBundleSource source, string path)
    {
        return Encoding.UTF8.GetString(source.ReadBytes(path));
    }

    // ---- the directory source

    [Fact]
    public void ADirectorySourceListsEveryFileInOrdinalOrder_ExceptTheManifestAndDotFiles()
    {
        Write("b/two.json");
        Write("a.json");
        Write("B/upper.json");
        Write("manifest.json");
        Write(".hidden/x.json");
        Write("b/.dot.json");

        var source = new DirectorySource(_root);

        Assert.Equal(["B/upper.json", "a.json", "b/two.json"], source.Paths);
        Assert.Equal(Path.Combine(_root, "manifest.json"), source.ManifestFile);
        Assert.Equal("b/two.json", source.PhysicalName("b/two.json"));
        Assert.NotNull(source.ReadManifest());
    }

    [Fact]
    public void ADirectorySourceRefusesToReadWhatIsNotInItsList()
    {
        Write("a.json");
        Write(".secret", "s");
        var source = new DirectorySource(_root);

        Assert.Throws<FileNotFoundException>(() => source.ReadBytes(".secret"));
        Assert.Throws<FileNotFoundException>(() => source.ReadBytes("../" + Path.GetFileName(_outside) + "/x"));
        Assert.Throws<DirectoryNotFoundException>(() => new DirectorySource(Path.Combine(_root, "missing")));
    }

    // ---- the three forms of a mapping

    [Fact]
    public void AFileMappingPresentsOnePhysicalFileUnderItsVirtualPath()
    {
        Write("game/npcs/baker/behaviour.json", "baker");

        var source = Open(Map("agents/baker.json", "game/npcs/baker/behaviour.json"));

        Assert.Equal(["agents/baker.json"], source.Paths);
        Assert.Equal("baker", Text(source, "agents/baker.json"));
        Assert.Equal("game/npcs/baker/behaviour.json", source.PhysicalName("agents/baker.json"));
    }

    [Fact]
    public void AFolderMappingPresentsEveryFileBelowAtTheSameRelativePath_LeavingDotNamesOut()
    {
        Write("layers/es/lexicon/seed.json", "seed");
        Write("layers/es/lexicon/deep/more.json", "more");
        Write("layers/es/lexicon/.cache/x.json", "hidden");
        Write("layers/es/lexicon/.dot.json", "hidden");

        var source = Open(Map("lexicon/", "layers/es/lexicon/"));

        Assert.Equal(["lexicon/deep/more.json", "lexicon/seed.json"], source.Paths);
        Assert.Equal("layers/es/lexicon/deep/more.json", source.PhysicalName("lexicon/deep/more.json"));
    }

    [Fact]
    public void APatternMappingPresentsEachMatchingFileWithTheSamePieces()
    {
        Write("game/npcs/baker/behaviour.json", "b");
        Write("game/npcs/smith/behaviour.json", "s");
        Write("game/npcs/smith/npc.json", "not matched");
        Write("game/npcs/index.json", "not matched either");
        Write("game/npcs/.draft/behaviour.json", "hidden");

        var source = Open(Map("agents/{id}.json", "game/npcs/{id}/behaviour.json"));

        Assert.Equal(["agents/baker.json", "agents/smith.json"], source.Paths);
        Assert.Equal("s", Text(source, "agents/smith.json"));
    }

    [Fact]
    public void APatternMayHaveTextAroundThePlaceholder_AndSeveralPlaceholders()
    {
        Write("lessons/greetings/prompts.json", "p");
        Write("lessons/greetings/en/notes.json", "n");

        var source = Open(
            Map("prompts/lesson-{id}.json", "lessons/{id}/prompts.json"),
            Map("notes/{lesson}-{lang}.json", "lessons/{lesson}/{lang}/notes.json"));

        Assert.Equal(["notes/greetings-en.json", "prompts/lesson-greetings.json"], source.Paths);
    }

    [Fact]
    public void SeveralPhysicalFilesAppearUnderOneVirtualFolder()
    {
        Write("game/dialogue/shared.json", "s");
        Write("languages/es/dialogue/baker.json", "b");
        Write("languages/es/dialogue/smith.json", "m");

        var source = Open(Map("dialogue/", "languages/es/dialogue/"), Map("dialogue/shared.json", "game/dialogue/shared.json"));

        Assert.Equal(["dialogue/baker.json", "dialogue/shared.json", "dialogue/smith.json"], source.Paths);
    }

    [Fact]
    public void TheListIsTheSameWhateverTheOrderOfTheMappings()
    {
        Write("a/x.json");
        Write("b/y.json");
        Write("c/z.json");
        var mappings = new[] { Map("one/", "c/"), Map("two/", "a/"), Map("three/", "b/") };

        var forward = Open(mappings);
        var backward = Open(mappings.Reverse().ToArray());

        Assert.Equal(forward.Paths, backward.Paths);
        Assert.Equal(["one/z.json", "three/y.json", "two/x.json"], forward.Paths);
    }

    [Fact]
    public void AnOptionalMappingMayMatchNothing()
    {
        Write("a/x.json");

        var source = Open(Map("a/", "a/"), Map("effects/", "nothing/", optional: true), Map("p/{id}.json", "q/{id}.json", optional: true), Map("one.json", "none.json", optional: true));

        Assert.Equal(["a/x.json"], source.Paths);
    }

    [Fact]
    public void AFolderSweepLeavesTheManifestAndTheLayoutFileOut()
    {
        Write("meta/manifest.json", "{}");
        Write("meta/data.json", "d");
        Write("meta/layout.json", "{}");
        var layout = new LayoutFile([Map("all/", "meta/")], "meta/manifest.json");

        var source = LayoutSource.Open(layout, Path.Combine(_root, "meta", "layout.json"), _root);

        Assert.Equal(["all/data.json"], source.Paths);
        Assert.Equal(Path.Combine(_root, "meta", "manifest.json"), source.ManifestFile);
        Assert.Equal("meta/manifest.json", source.PhysicalName("manifest.json"));
        Assert.NotNull(source.ReadManifest());
    }

    [Fact]
    public void TheManifestIsReadFromTheLayoutsPlace_AndAbsentWhenThereIsNone()
    {
        Write("a.json");

        Assert.Null(Open(Map("a.json", "a.json")).ReadManifest());
    }

    // ---- what a layout refuses

    [Fact]
    public void TwoPhysicalFilesClaimingOneVirtualPathAreRefused_NamingBoth()
    {
        Write("x/a.json");
        Write("y/a.json");

        var problems = Refused(Map("agents/a.json", "x/a.json"), Map("agents/{id}.json", "y/{id}.json"));

        var problem = Assert.Single(problems);
        Assert.Contains("mapping 2", problem, StringComparison.Ordinal);
        Assert.Contains("'agents/a.json' is already claimed by 'x/a.json' (mapping 1)", problem, StringComparison.Ordinal);
        Assert.Contains("'y/a.json'", problem, StringComparison.Ordinal);
    }

    [Fact]
    public void AFolderAndAFileClaimingOneVirtualPathAreRefused()
    {
        Write("x/a.json");
        Write("y/a.json");

        var problems = Refused(Map("d/", "x/"), Map("d/a.json", "y/a.json"));

        Assert.Contains(problems, static problem => problem.Contains("'d/a.json' is already claimed by 'x/a.json'", StringComparison.Ordinal));
    }

    [Fact]
    public void OnePhysicalFileMappedToTwoVirtualPathsIsRefused()
    {
        Write("x/a.json");

        var problems = Refused(Map("one.json", "x/a.json"), Map("two.json", "x/a.json"));

        var problem = Assert.Single(problems);
        Assert.Contains("physical file 'x/a.json' is already mapped as 'one.json'", problem, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("one.json", "missing.json")]
    [InlineData("d/", "missing/")]
    [InlineData("d/{id}.json", "missing/{id}.json")]
    public void AMappingThatMatchesNothingIsRefused_UnlessOptional(string from, string to)
    {
        Write("present/a.json");

        var problems = Refused(Map("ok/", "present/"), Map(from, to));

        var problem = Assert.Single(problems);
        Assert.Contains($"mapping 2 ('{from}' -> '{to}') matches no file", problem, StringComparison.Ordinal);
        Assert.Contains("optional", problem, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("../elsewhere/a.json")]
    [InlineData("a/../../elsewhere/a.json")]
    [InlineData("/etc/hostname")]
    public void APhysicalFileOutsideTheContentRootIsRefused_NamingTheFile(string physical)
    {
        var problems = Refused(Map("a.json", physical));

        var problem = Assert.Single(problems);
        Assert.Contains($"physical path '{physical}' is outside the content root", problem, StringComparison.Ordinal);
    }

    [Fact]
    public void AFolderOrPatternThatLeavesTheRootIsRefused()
    {
        Assert.Contains("is outside the content root", Assert.Single(Refused(Map("d/", "../x/"))), StringComparison.Ordinal);
        Assert.Contains("is outside the content root", Assert.Single(Refused(Map("d/{id}.json", "../x/{id}.json"))), StringComparison.Ordinal);
    }

    [Fact]
    public void ALinkedFileThatLeadsOutsideTheRootIsRefused_ButOneThatStaysInsideIsRead()
    {
        File.WriteAllText(Path.Combine(_outside, "secret.json"), "secret");
        Write("real.json", "real");
        try
        {
            File.CreateSymbolicLink(Path.Combine(_root, "escape.json"), Path.Combine(_outside, "secret.json"));
            File.CreateSymbolicLink(Path.Combine(_root, "inside.json"), Path.Combine(_root, "real.json"));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or PlatformNotSupportedException)
        {
            return; // The file system does not allow links here; the lexical refusals above still hold.
        }

        var problem = Assert.Single(Refused(Map("a.json", "escape.json")));
        Assert.Contains("physical file 'escape.json' is a link that leads outside the content root", problem, StringComparison.Ordinal);
        Assert.Equal("real", Text(Open(Map("a.json", "inside.json")), "a.json"));
    }

    [Fact]
    public void ALinkedFolderThatLeadsOutsideTheRootIsRefused_WhetherSweptOrNamed()
    {
        File.WriteAllText(Path.Combine(_outside, "secret.json"), "secret");
        Write("other/ok.json");
        try
        {
            Directory.CreateSymbolicLink(Path.Combine(_root, "linked"), _outside);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or PlatformNotSupportedException)
        {
            return;
        }

        Assert.Contains("a link that leads outside the content root", Assert.Single(Refused(Map("d/", "linked/"))), StringComparison.Ordinal);
        Assert.Contains("a link that leads outside the content root", Assert.Single(Refused(Map("a.json", "linked/secret.json"))), StringComparison.Ordinal);
        Write("sweep/inner.json");
        Directory.CreateSymbolicLink(Path.Combine(_root, "sweep", "out"), _outside);
        Assert.Contains("physical folder 'sweep/out' is a link that leads outside the content root", Assert.Single(Refused(Map("s/", "sweep/"))), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("a\\b.json", "a.json")]
    [InlineData("a.json", "a\\b.json")]
    [InlineData("../a.json", "a.json")]
    [InlineData("/a.json", "a.json")]
    [InlineData("a//b.json", "a.json")]
    [InlineData("a/./b.json", "a.json")]
    [InlineData(".hidden/a.json", "a.json")]
    [InlineData("a.json", ".hidden/a.json")]
    [InlineData("manifest.json", "a.json")]
    public void AMalformedPathIsRefused(string from, string to)
    {
        Write("a.json");
        Write(".hidden/a.json");

        Assert.NotEmpty(Refused(Map(from, to)));
    }

    [Theory]
    [InlineData("d/", "x")]
    [InlineData("d", "x/")]
    [InlineData("d/{id}/", "x/{id}/")]
    [InlineData("d/{id}.json", "x/a.json")]
    [InlineData("d/a.json", "x/{id}.json")]
    [InlineData("d/{id}.json", "x/{other}.json")]
    [InlineData("d/{id}{id}.json", "x/{id}.json")]
    [InlineData("d/{id}.json", "x/{id}/{id}.json")]
    [InlineData("d/{}.json", "x/{}.json")]
    [InlineData("d/{a b}.json", "x/{a b}.json")]
    [InlineData("d/{id.json", "x/{id.json")]
    public void AMalformedMappingFormIsRefused(string from, string to)
    {
        Write("x/a.json");

        Assert.NotEmpty(Refused(Map(from, to)));
    }

    [Fact]
    public void AMappingThatWouldMakeAVirtualFileCalledTheManifestIsRefused()
    {
        Write("data/manifest.json", "{}");

        var problem = Assert.Single(Refused(Map("{id}.json", "data/{id}.json")));

        Assert.Contains("'data/manifest.json' would be the virtual file 'manifest.json', but the manifest is not a bundle file", problem, StringComparison.Ordinal);
    }

    [Fact]
    public void ASweepOfTheRootLeavesTheManifestAndTheLayoutFileOut()
    {
        Write("a.json");
        Write("manifest.json", "{}");
        Write("layout.json", "{}");
        var layout = new LayoutFile([Map("agents/{id}.json", "{id}.json")]);

        var source = LayoutSource.Open(layout, Path.Combine(_root, "layout.json"), _root);

        Assert.Equal(["agents/a.json"], source.Paths);
    }

    [Fact]
    public void AMappingThatNamesTheManifestFileIsRefused()
    {
        Write("manifest.json", "{}");

        var problem = Assert.Single(Refused(Map("data.json", "manifest.json")));

        Assert.Contains("the manifest and cannot be a bundle file", problem, StringComparison.Ordinal);
    }

    [Fact]
    public void AManifestOutsideTheRootIsRefused()
    {
        Write("a.json");

        var problems = Assert.Throws<ContentValidationException>(() => LayoutSource.Open(new LayoutFile([Map("a.json", "a.json")], "../manifest.json"), "layout.json", _root)).Problems;

        Assert.Contains("the manifest '../manifest.json' is outside the content root", Assert.Single(problems), StringComparison.Ordinal);
    }

    [Fact]
    public void EveryProblemIsListed_NotOnlyTheFirst()
    {
        Write("x/a.json");
        Write("y/a.json");

        var problems = Refused(Map("one.json", "x/a.json"), Map("one.json", "y/a.json"), Map("two.json", "missing.json"), Map("three.json", "../out.json"));

        Assert.Equal(3, problems.Length);
    }

    // ---- the layout file

    [Fact]
    public void ALayoutFileIsReadFromItsPlace_AndTheContentRootIsItsFolderUnlessGiven()
    {
        Write("content/x/a.json", "a");
        var layoutFile = Path.Combine(_root, "content", "layout.json");
        File.WriteAllText(layoutFile, new LayoutFile([Map("v/a.json", "x/a.json")]).ToJson(), new UTF8Encoding(false));

        var beside = LayoutSource.Open(layoutFile);
        var elsewhere = LayoutSource.Open(layoutFile, Path.Combine(_root, "content"));

        Assert.Equal(["v/a.json"], beside.Paths);
        Assert.Equal(beside.Paths, elsewhere.Paths);
        Assert.Equal(layoutFile, beside.Location);
        Assert.Equal(Path.Combine(_root, "content"), beside.Root);
    }

    [Fact]
    public void ALayoutThatRoundTripsThroughItsText_ReadsBackEqual()
    {
        var layout = new LayoutFile([Map("a/", "x/"), Map("b.json", "y.json", optional: true), Map("c/{id}.json", "z/{id}/c.json")], "meta/manifest.json");

        var again = LayoutFile.FromJson(layout.ToJson());

        Assert.Equal(layout.Manifest, again.Manifest);
        Assert.Equal(layout.Mappings, again.Mappings);
        Assert.Equal("manifest.json", LayoutFile.FromJson(new LayoutFile([]).ToJson()).Manifest);
    }

    [Theory]
    [InlineData("")]
    [InlineData("[]")]
    [InlineData("{ \"mappings\": [] }")]
    [InlineData("{ \"schemaVersion\": 2, \"mappings\": [] }")]
    [InlineData("{ \"schemaVersion\": 1 }")]
    [InlineData("{ \"schemaVersion\": 1, \"mappings\": [], \"extra\": 1 }")]
    [InlineData("{ \"schemaVersion\": 1, \"mappings\": [ 3 ] }")]
    [InlineData("{ \"schemaVersion\": 1, \"mappings\": [ { \"virtual\": \"a\" } ] }")]
    [InlineData("{ \"schemaVersion\": 1, \"mappings\": [ { \"virtual\": \"a\", \"physical\": \"b\", \"optionl\": true } ] }")]
    [InlineData("{ \"schemaVersion\": 1, \"mappings\": [ { \"virtual\": \"a\", \"physical\": \"b\", \"optional\": \"yes\" } ] }")]
    [InlineData("{ \"schemaVersion\": 1, \"manifest\": \"\", \"mappings\": [] }")]
    [InlineData("{ \"schemaVersion\": 1, \"mappings\": [], \"mappings\": [] }")]
    public void AMalformedLayoutFileIsRefused_NamingTheFile(string text)
    {
        var layoutFile = Path.Combine(_root, "layout.json");
        File.WriteAllText(layoutFile, text, new UTF8Encoding(false));

        var problem = Assert.Single(Assert.Throws<ContentValidationException>(() => LayoutSource.Open(layoutFile)).Problems);

        Assert.StartsWith(layoutFile + ": ", problem, StringComparison.Ordinal);
        Assert.ThrowsAny<JsonException>(() => LayoutFile.FromJson(text));
    }

    [Fact]
    public void AMissingLayoutFileOrContentRootIsRefused()
    {
        Assert.Contains("layout file is missing", Assert.Single(Assert.Throws<ContentValidationException>(() => LayoutSource.Open(Path.Combine(_root, "none.json"))).Problems), StringComparison.Ordinal);
        File.WriteAllText(Path.Combine(_root, "layout.json"), new LayoutFile([]).ToJson());
        Assert.Contains("does not exist", Assert.Single(Assert.Throws<ContentValidationException>(() => LayoutSource.Open(Path.Combine(_root, "layout.json"), Path.Combine(_root, "no-root"))).Problems), StringComparison.Ordinal);
    }

    [Fact]
    public void TheIdentityLayoutMapsEveryPathToItself()
    {
        Write("a/x.json", "x");
        Write("b.json", "b");
        var directory = new DirectorySource(_root);

        var identity = LayoutSource.Open(LayoutFile.Identity(directory.Paths), "layout.json", _root);

        Assert.Equal(directory.Paths, identity.Paths);
        Assert.Equal("x", Text(identity, "a/x.json"));
        Assert.All(identity.Paths, path => Assert.Equal(path, identity.PhysicalName(path)));
    }

    [Fact]
    public void ReadingAnUnmappedPathThrows()
    {
        Write("a.json");
        Write("b.json");
        var source = Open(Map("a.json", "a.json"));

        Assert.Throws<FileNotFoundException>(() => source.ReadBytes("b.json"));
    }
}
