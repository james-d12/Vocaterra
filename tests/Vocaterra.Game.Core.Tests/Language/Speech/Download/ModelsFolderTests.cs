using Vocaterra.Game.Core.Language.Speech;
using Vocaterra.Game.Core.Language.Speech.Download;
using Vocaterra.Nlp.Asr.Models;

namespace Vocaterra.Game.Core.Tests.Language.Speech.Download;

/// <summary>
/// G03: the models folder is the variable's when it names one, else the game's own <c>models</c> folder. Every test passes its own variable reader and its own folders:
/// none reads the real environment or the real home folder, and none of them leans on the machine's models.
/// </summary>
public sealed class ModelsFolderTests : IDisposable
{
    private readonly string _data = Path.Combine(Path.GetTempPath(), "vocaterra-g03-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_data))
        {
            Directory.Delete(_data, recursive: true);
        }
    }

    [Fact]
    public void GivenTheVariableIsSet_WhenResolving_ThenItsFolderWinsOverTheGamesOwn()
    {
        var choice = ModelsFolder.Resolve(name => name == ModelStore.EnvironmentVariable ? "/somewhere/else" : null, ModelsFolder.Default(_data));

        Assert.Equal(new ModelsFolderChoice("/somewhere/else", FromVariable: true), choice);
    }

    [Fact]
    public void GivenTheVariableIsUnset_WhenResolving_ThenTheGamesOwnModelsFolderIsUsed()
    {
        var choice = ModelsFolder.Resolve(_ => null, ModelsFolder.Default(_data));

        Assert.Equal(new ModelsFolderChoice(Path.Combine(_data, "models"), FromVariable: false), choice);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void GivenTheVariableIsBlank_WhenResolving_ThenTheGamesOwnModelsFolderIsUsed(string blank)
    {
        var choice = ModelsFolder.Resolve(_ => blank, ModelsFolder.Default(_data));

        Assert.Equal(new ModelsFolderChoice(Path.Combine(_data, "models"), FromVariable: false), choice);
    }

    [Fact]
    public void GivenOnlyTheLegacyVariableIsSet_WhenResolving_ThenItIsStillRead()
    {
        var choice = ModelsFolder.Resolve(name => name == ModelStore.LegacyEnvironmentVariable ? "/legacy" : null, ModelsFolder.Default(_data));

        Assert.Equal(new ModelsFolderChoice("/legacy", FromVariable: true), choice);
    }

    [Fact]
    public void GivenNoVariableAndNoDefaultFolder_WhenResolving_ThenThereIsNoFolder()
    {
        Assert.Null(ModelsFolder.Resolve(_ => null, null));
    }

    [Fact]
    public void GivenTheDefaultFolderDoesNotExist_WhenFindingModels_ThenTheMessagePointsAtTheInGameDownload()
    {
        var store = SpeechEngine.FindModels(_ => null, ModelsFolder.Default(_data), out var problem);

        Assert.Null(store);
        Assert.Equal(SpeechEngine.NoModelsFolder, problem);
        Assert.DoesNotContain("VOCATERRA_MODELS_DIR", problem, StringComparison.Ordinal);
        Assert.DoesNotContain("fetch-models", problem, StringComparison.Ordinal);
        Assert.Contains("Speech tab", problem, StringComparison.Ordinal);
    }

    [Fact]
    public void GivenTheVoiceModelIsInTheDefaultFolder_WhenFindingModels_ThenTheStoreIsThatFolder()
    {
        var folder = ModelsFolder.Default(_data);
        _ = Directory.CreateDirectory(Path.Combine(folder, SpeechEngine.VoskModelId));
        File.WriteAllText(Path.Combine(folder, ModelStore.ManifestFileName), ManifestWithVosk());

        var store = SpeechEngine.FindModels(_ => null, folder, out var problem);

        Assert.NotNull(store);
        Assert.Null(problem);
        Assert.Equal(folder, store.RootDirectory);
    }

    [Fact]
    public void GivenTheVariableNamesAnEmptyFolder_WhenFindingModels_ThenTheDefaultFolderIsNotUsedInstead()
    {
        var folder = ModelsFolder.Default(_data);
        _ = Directory.CreateDirectory(Path.Combine(folder, SpeechEngine.VoskModelId));
        var empty = Path.Combine(_data, "named");
        _ = Directory.CreateDirectory(empty);

        var store = SpeechEngine.FindModels(name => name == ModelStore.EnvironmentVariable ? empty : null, folder, out var problem);

        Assert.Null(store);
        Assert.Contains(empty, problem, StringComparison.Ordinal);
    }

    [Fact]
    public void GivenNoDefaultFolderIsPassed_WhenFindingModelsWithoutTheVariable_ThenTheMachinesOwnFolderIsNeverRead()
    {
        // The overloads the tests use pass no default folder, so a model-gated test never depends on what the machine has installed.
        var store = SpeechEngine.FindModels(_ => null, out var problem);

        Assert.Null(store);
        Assert.Equal(SpeechEngine.NoModelsFolder, problem);
    }

    private static string ManifestWithVosk() => new ModelManifest(
        ModelManifest.CurrentSchemaVersion,
        [new ModelEntry(SpeechEngine.VoskModelId, ModelRoles.AsrConstrained, "Vosk", "0.42", "Apache-2.0", "https://example.test/vosk.zip", new ModelArchive("zip", null, null), [], null)]).ToJson();
}
