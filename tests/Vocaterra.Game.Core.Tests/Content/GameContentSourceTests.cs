using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using Vocaterra.Game.Core.Content;
using Vocaterra.Game.Core.Session;
using Vocaterra.Game.Core.Tests.TestSupport;
using Vocaterra.Nlp.Content;
using Vocaterra.Nlp.Core.Determinism;

namespace Vocaterra.Game.Core.Tests.Content;

/// <summary>
/// CL11 (docs/game/content-layers-plan.md, 4.2): the game reads its content through a bundle source, found through the content root. The proof is read-only
/// over the real bundle and then over light temporary copies (the speech is left out, as the core's <c>TempBundle</c> does): the
/// game's data and the core's bundle loaded through <see cref="GameContentPaths.Open"/> equal the ones loaded from the folder as before, with an identity
/// layout file the game loads the same, and with a layered copy (the host files and some of the core's files moved, a layout mapping them) it loads the same
/// <see cref="GameData"/> and the same hash.
/// </summary>
public sealed class GameContentSourceTests
{
    [Fact]
    public void TheContentOpenedThroughThePathsLoadsTheSameAsTheFolderAlways()
    {
        var content = GameContentPaths.Open();
        Assert.Equal(content.IsLayered, content.Bundle is LayoutSource); // the repository has no layout file until CL12 writes one: a folder
        Assert.Equal(!content.IsLayered, content.Bundle is DirectorySource);

        var before = GameLanguages.Load(Repo.BundleDirectory);
        var after = GameLanguages.Load(content.Bundle);
        Assert.Equal(before.ContentHash, after.ContentHash);
        Assert.Equal(Digest(before), Digest(after));

        var localeBefore = LocaleBundle.Load(LocaleBundle.DirectoryBeside(Repo.BundleDirectory));
        var localeAfter = LocaleBundle.Load(content.OpenLocale());
        Assert.Equal(localeBefore.BundleHash, localeAfter.BundleHash);
        Assert.Equal(DataDigest(before, localeBefore), DataDigest(after, localeAfter));
    }

    [Fact]
    public void TheEnvironmentVariableNamesTheRootOrTheBundleFolderAndBothOpenTheSameBundle()
    {
        var byBundle = GameContentPaths.Open(Repo.BundleDirectory);
        var byRoot = GameContentPaths.Open(GameContentPaths.ContentRoot(Repo.BundleDirectory));
        Assert.Equal(byBundle.Root, byRoot.Root);
        Assert.Equal(Path.GetFullPath(byBundle.Bundle.Location), Path.GetFullPath(byRoot.Bundle.Location));
        Assert.Equal(byBundle.SpeechIndexPath, byRoot.SpeechIndexPath);
        Assert.Equal(GameContentPaths.PhrasesPath(Repo.BundleDirectory), byRoot.PhrasesPath);
    }

    [Fact]
    public void AnIdentityLayoutFileInACopyOfTheRootLoadsTheSame()
    {
        using var folder = LightRoot.Folder();
        using var identity = LightRoot.Identity();

        var plain = GameContentPaths.Open(folder.Root);
        var layered = GameContentPaths.Open(identity.Root);
        Assert.False(plain.IsLayered);
        Assert.True(layered.IsLayered);
        Assert.IsType<LayoutSource>(layered.Bundle);

        AssertSameGame(plain, layered);
    }

    [Fact]
    public void ALayeredCopyWithHostFilesAndCoreFilesMovedLoadsTheSameGameData()
    {
        using var folder = LightRoot.Folder();
        using var layers = LightRoot.Layers();

        var plain = GameContentPaths.Open(folder.Root);
        var layered = GameContentPaths.Open(layers.Root);
        Assert.True(layered.IsLayered);

        // The files really moved: the host files are in a layer folder, not at game/.
        Assert.False(File.Exists(Path.Combine(layers.Root, "game", "items.json")));
        Assert.True(File.Exists(Path.Combine(layers.Root, "layers", "game", "items.json")));
        Assert.Equal(Path.Combine("layers", "game", "items.json"), layered.Bundle.PhysicalName(GameFiles.Items).Replace('/', Path.DirectorySeparatorChar));
        Assert.Equal(Path.GetFullPath(Path.Combine(layers.Root, "layers", "game", "items.json")), layered.Physical(GameFiles.Items));

        AssertSameGame(plain, layered);
    }

    [Fact]
    public void AMovedHostFileIsFoundByItsVirtualPathLikeTheCoresFiles()
    {
        using var layers = LightRoot.Layers();
        var layered = GameContentPaths.Open(layers.Root);
        var bundle = GameLanguages.Load(layered.Bundle);

        foreach (var path in GameFiles.All.Where(static p => !p.EndsWith('/')))
        {
            Assert.True(bundle.TryReadHostFile(path, out var bytes), path);
            Assert.True(bytes.Length > 0, path);
        }

        Assert.Equal(File.ReadAllText(Path.Combine(layers.Root, "layers", "game", "scene.json")), GameData.HostText(bundle, GameFiles.Scene));
    }

    [Fact]
    public void AFolderIsFoundThroughTheLayoutForAToolThatWrites()
    {
        using var folder = LightRoot.Folder();
        using var layers = LightRoot.Layers();

        // The folder behind a virtual folder is found from a file the source lists below it; a folder with no file is taken below the bundle's folder.
        Assert.Equal(Path.Combine(layers.Root, "layers", "game"), GameContentPaths.Open(layers.Root).PhysicalFolder("game/"));
        Assert.Equal(Path.Combine(folder.Root, "game-v1", "game"), GameContentPaths.Open(folder.Root).PhysicalFolder("game/"));
        Assert.Equal(Path.Combine(layers.Root, "speech"), GameContentPaths.Open(layers.Root).PhysicalFolder("speech/"));
        Assert.Equal(Path.Combine(layers.Root, "layers", "provenance.json"), GameContentPaths.Open(layers.Root).Physical("provenance.json"));
        Assert.Equal(Path.Combine(folder.Root, "game-v1", "speech"), GameContentPaths.Open(folder.Root).PhysicalFolder("speech/"));
    }

    [Fact]
    public void TheLocaleIsFoundThroughTheRootBesideTheBundleOrThroughItsOwnLayout()
    {
        using var folder = LightRoot.Folder();
        using var layers = LightRoot.Layers();

        var plain = LocaleBundle.Load(GameContentPaths.Open(folder.Root).OpenLocale());
        var moved = GameContentPaths.Open(layers.Root).OpenLocale();
        Assert.IsType<LayoutSource>(moved);
        Assert.Equal(plain.BundleHash, LocaleBundle.Load(moved).BundleHash);
        Assert.Equal(plain.Text("en").Ids.Count, LocaleBundle.Load(moved).Text("en").Ids.Count);
    }

    [Fact]
    public void ARootWithoutALocaleSaysSo()
    {
        using var folder = LightRoot.Folder();
        Directory.Delete(Path.Combine(folder.Root, "locale"), recursive: true);
        Assert.Throws<DirectoryNotFoundException>(() => GameContentPaths.Open(folder.Root).OpenLocale());
    }

    [Fact]
    public void ALayoutFileWinsOverAManifestAtTheRootAndTheOldMeaningStillWorks()
    {
        using var identity = LightRoot.Identity();
        // The root has both layout.json and (the layout's default) manifest.json: it is a layered root, not a bundle folder.
        Assert.True(File.Exists(Path.Combine(identity.Root, "manifest.json")));
        Assert.True(GameContentPaths.Open(identity.Root).IsLayered);

        using var folder = LightRoot.Folder();
        Assert.False(GameContentPaths.Open(Path.Combine(folder.Root, "game-v1")).IsLayered);
        Assert.False(GameContentPaths.Open(folder.Root).IsLayered);
    }

    private static void AssertSameGame(GameContentRoot expected, GameContentRoot actual)
    {
        var expectedBundle = GameLanguages.Load(expected.Bundle);
        var actualBundle = GameLanguages.Load(actual.Bundle);
        Assert.Equal(expectedBundle.ContentHash, actualBundle.ContentHash);
        Assert.Equal(Digest(expectedBundle), Digest(actualBundle));

        var expectedLocale = LocaleBundle.Load(expected.OpenLocale());
        var actualLocale = LocaleBundle.Load(actual.OpenLocale());
        Assert.Equal(expectedLocale.BundleHash, actualLocale.BundleHash);
        Assert.Equal(DataDigest(expectedBundle, expectedLocale), DataDigest(actualBundle, actualLocale));
    }

    private static readonly System.Text.Json.JsonSerializerOptions JsonOptions = LenientOptions();

    /// <summary>The canonical options, but an enum value with no name (a flag set) is written as its number instead of failing.</summary>
    private static System.Text.Json.JsonSerializerOptions LenientOptions()
    {
        var options = CanonicalJson.CreateOptions();
        foreach (var converter in options.Converters.OfType<System.Text.Json.Serialization.JsonStringEnumConverter>().ToList())
        {
            options.Converters.Remove(converter);
        }

        options.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter(namingPolicy: null, allowIntegerValues: true));
        options.IncludeFields = true;
        return options;
    }

    private static string Json<T>(T value) => System.Text.Json.JsonSerializer.Serialize(value, JsonOptions);

    /// <summary>The core's bundle as canonical JSON (its catalogs) and every host file's bytes, as a digest.</summary>
    private static string Digest(ContentBundle bundle)
    {
        var text = new StringBuilder();
        text.Append(bundle.Manifest.ToJson()).Append('\n');
        text.Append(Json(bundle.Prompts)).Append('\n');
        text.Append(Json(bundle.AnswerSets)).Append('\n');
        text.Append(Json(bundle.Intents.Intents)).Append('\n');
        text.Append(Json(bundle.Dialogue.Pools.OrderBy(static pair => pair.Key, StringComparer.Ordinal))).Append('\n');
        text.Append(Json(bundle.Agents.Keys.Order(StringComparer.Ordinal))).Append('\n');
        text.Append(Json(bundle.Provenance)).Append('\n');
        foreach (var path in bundle.HostFilePaths)
        {
            Assert.True(bundle.TryReadHostFile(path, out var bytes), path);
            text.Append(path).Append(' ').Append(Convert.ToHexString(SHA256.HashData(bytes.Span))).Append('\n');
        }

        return text.ToString();
    }

    /// <summary>The game's data read from a bundle and a locale, as canonical JSON of its catalogs.</summary>
    private static string DataDigest(ContentBundle bundle, LocaleBundle locales)
    {
        var data = GameData.Load(bundle, locales.Text(LocaleBundle.ChooseCode(null, bundle)));
        var text = new StringBuilder();
        text.Append(Json(data.Nouns.Nouns)).Append('\n');
        text.Append(Json(data.Phrases.Rows)).Append('\n');
        text.Append(Json(data.Lessons.Lessons)).Append('\n');
        text.Append(Json(data.Tips)).Append('\n');
        text.Append(Json(data.Controls)).Append('\n');
        text.Append(Json(data.Speech)).Append('\n');
        text.Append(Json(data.Locale.Ids.Order(StringComparer.Ordinal))).Append('\n');
        text.Append(Json(data.Npcs.Ids)).Append('\n');
        text.Append(Json(data.Scene)).Append('\n');
        text.Append(Json(data.Needs)).Append('\n');
        text.Append(Json(data.Day)).Append('\n');
        text.Append(Json(data.Weather)).Append('\n');
        text.Append(Json(data.Land)).Append('\n');
        text.Append(Json(data.Biomes)).Append('\n');
        text.Append(Json(data.WorldGen)).Append('\n');
        text.Append(Json(data.Equipment)).Append('\n');
        text.Append(Json(data.Damage)).Append('\n');
        text.Append(Json(data.Temperature)).Append('\n');
        text.Append(Json(data.Procedures)).Append('\n');
        text.Append(Json(data.Stations)).Append('\n');
        text.Append(Json(data.Actions)).Append('\n');
        text.Append(Json(data.Recipes)).Append('\n');
        return text.ToString();
    }

    /// <summary>
    /// A temporary content root made from the real bundle without its speech (its provenance items too, and the manifest rewritten),
    /// in one of three shapes: <see cref="Folder"/> (<c>game-v1/</c> and <c>locale/</c>, no layout file), <see cref="Identity"/> (the bundle's own layout at the root,
    /// <c>layout.json</c> mapping every file to itself) and <see cref="Layers"/> (the host files, the dialogue and the agents moved, the locale in its own layout).
    /// </summary>
    private sealed class LightRoot : IDisposable
    {
        private LightRoot(string root) => Root = root;

        public string Root { get; }

        public static LightRoot Folder()
        {
            var light = Make();
            var bundleDirectory = Path.Combine(light.Root, "game-v1");
            foreach (var (path, bytes) in Files())
            {
                Put(bundleDirectory, path, bytes);
            }

            WriteManifest(new DirectorySource(bundleDirectory), Path.Combine(bundleDirectory, ContentPaths.Manifest));
            CopyLocale(light.Root, string.Empty);
            return light;
        }

        public static LightRoot Identity()
        {
            var light = Make();
            var files = Files();
            foreach (var (path, bytes) in files)
            {
                Put(light.Root, path, bytes);
            }

            var layout = LayoutFile.Identity(files.Select(static f => f.Path));
            File.WriteAllText(Path.Combine(light.Root, GameContentPaths.LayoutFileName), layout.ToJson(), new UTF8Encoding(false));
            WriteManifest(LayoutSource.Open(Path.Combine(light.Root, GameContentPaths.LayoutFileName)), Path.Combine(light.Root, ContentPaths.Manifest));
            CopyLocale(light.Root, string.Empty);
            return light;
        }

        public static LightRoot Layers()
        {
            var light = Make();
            var files = Files();
            var mappings = new List<LayoutMapping>();
            var moved = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["game/"] = "layers/game/",
                ["dialogue/"] = "layers/es/dialogue/",
                ["agents/"] = "layers/agents/",
                ["provenance.json"] = "layers/provenance.json",
            };
            var folders = new HashSet<string>(StringComparer.Ordinal);
            foreach (var (path, bytes) in files)
            {
                var slash = path.IndexOf('/', StringComparison.Ordinal);
                var top = slash < 0 ? path : path[..(slash + 1)];
                var physical = moved.TryGetValue(top, out var layer) ? layer + path[top.Length..] : path;
                Put(light.Root, physical, bytes);
                if (folders.Add(top))
                {
                    mappings.Add(new LayoutMapping(top, moved.TryGetValue(top, out var target) ? target : top));
                }
            }

            File.WriteAllText(Path.Combine(light.Root, GameContentPaths.LayoutFileName), new LayoutFile(mappings, "layers/manifest.json").ToJson(), new UTF8Encoding(false));
            WriteManifest(LayoutSource.Open(Path.Combine(light.Root, GameContentPaths.LayoutFileName)), Path.Combine(light.Root, "layers", "manifest.json"));
            CopyLocale(light.Root, "locales/");
            return light;
        }

        public void Dispose()
        {
            try
            {
                Directory.Delete(Root, recursive: true);
            }
            catch (IOException)
            {
                // A leftover temporary folder must not fail a test.
            }
        }

        private static LightRoot Make()
        {
            var root = Path.Combine(Path.GetTempPath(), "vocaterra-content-source-tests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            return new LightRoot(root);
        }

        /// <summary>The bundle's virtual files without the speech, the provenance cut to match, in ordinal order.</summary>
        private static List<(string Path, byte[] Bytes)> Files()
        {
            var real = GameContentPaths.Open().Bundle;
            var files = new List<(string, byte[])>();
            foreach (var path in real.Paths)
            {
                if (path.StartsWith("speech/", StringComparison.Ordinal))
                {
                    continue;
                }

                files.Add((path, path == ContentPaths.Provenance ? CutProvenance(real.ReadBytes(path)) : real.ReadBytes(path)));
            }

            return files;
        }

        private static byte[] CutProvenance(byte[] bytes)
        {
            var node = JsonNode.Parse(bytes)!;
            var items = node["items"]!.AsArray();
            foreach (var item in items.Where(item => item!["path"]!.GetValue<string>().StartsWith("speech/", StringComparison.Ordinal)).ToList())
            {
                items.Remove(item);
            }

            return Encoding.UTF8.GetBytes(node.ToJsonString(new System.Text.Json.JsonSerializerOptions { WriteIndented = true }) + "\n");
        }

        private static void Put(string root, string relative, byte[] bytes)
        {
            var path = Path.Combine(root, relative.Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllBytes(path, bytes);
        }

        /// <summary>Writes the manifest the real one would be after the same files, keeping its id, version and language (the existing manifest is the base).</summary>
        private static void WriteManifest(IBundleSource source, string manifestPath)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(manifestPath)!);
            File.WriteAllBytes(manifestPath, GameContentPaths.Open().Bundle.ReadManifest()!);
            var manifest = ContentManifest.Compute(source);
            File.WriteAllText(manifestPath, manifest.ToJson(), new UTF8Encoding(false));
        }

        /// <summary>
        /// The locale bundle: beside the bundle (<c>locale/</c>) with an empty prefix, or in its own layout under the prefix (<c>locales/en/</c> for the
        /// strings, <c>locale-layout.json</c>, its manifest moved with them).
        /// </summary>
        private static void CopyLocale(string root, string layer)
        {
            var real = GameContentPaths.Open().OpenLocale();
            if (layer.Length == 0)
            {
                foreach (var path in real.Paths)
                {
                    Put(Path.Combine(root, GameContentPaths.LocaleFolderName), path, real.ReadBytes(path));
                }

                File.WriteAllBytes(Path.Combine(root, GameContentPaths.LocaleFolderName, ContentPaths.Manifest), real.ReadManifest()!);
                return;
            }

            var mappings = new List<LayoutMapping>();
            var folders = new HashSet<string>(StringComparer.Ordinal);
            foreach (var path in real.Paths)
            {
                var slash = path.IndexOf('/', StringComparison.Ordinal);
                var top = slash < 0 ? path : path[..(slash + 1)];
                Put(root, layer + "all/" + path, real.ReadBytes(path));
                if (folders.Add(top))
                {
                    mappings.Add(new LayoutMapping(top, layer + "all/" + top));
                }
            }

            Put(root, layer + "all/manifest.json", real.ReadManifest()!);
            File.WriteAllText(Path.Combine(root, GameContentPaths.LocaleLayoutFileName), new LayoutFile(mappings, layer + "all/manifest.json").ToJson(), new UTF8Encoding(false));
        }
    }
}
