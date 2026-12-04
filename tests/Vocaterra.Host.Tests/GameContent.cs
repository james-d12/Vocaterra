using Vocaterra.Game.Core.Content;
using Vocaterra.Game.Core.Session;
using Vocaterra.Nlp.Content;
using Vocaterra.Nlp.Es;

namespace Vocaterra.Host.Tests;

/// <summary>The game's content bundle in this repository, loaded once for the whole test run.</summary>
internal static class GameContent
{
    private static readonly Lazy<ContentBundle> LoadedBundle = new(() => SpanishContent.Load(BundleDirectory()));
    private static readonly Lazy<GameData> LoadedData =
        new(() => GameData.Load(Bundle, LocaleBundle.Load(LocaleBundle.DirectoryBeside(BundleDirectory())).Text(LocaleBundle.DefaultCode)));

    /// <summary>The bundle, loaded and validated by the core's loader.</summary>
    public static ContentBundle Bundle => LoadedBundle.Value;

    /// <summary>The game's content of the bundle (every game file, loaded and checked once).</summary>
    public static GameData Data => LoadedData.Value;

    /// <summary>The folder of the game's bundle, found by the game's own locator (<see cref="GameBundle.ResolveDirectory"/>).</summary>
    public static string BundleDirectory() => GameBundle.ResolveDirectory();
}
