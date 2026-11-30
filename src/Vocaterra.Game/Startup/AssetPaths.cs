namespace Vocaterra.Game.Startup;

/// <summary>Where the run-time assets are: next to the executable, copied from the repository's <c>assets/</c> folder by the project file.</summary>
public static class AssetPaths
{
    /// <summary>The default typeface's file relative to the executable (Lexend; see <c>assets/ATTRIBUTION.md</c> for each font's licence).</summary>
    public const string FontRelative = "assets/fonts/Lexend-Regular.ttf";

    /// <summary>The typefaces' files relative to the executable, by the <c>SettingId.Font</c> index: Lexend, Atkinson Hyperlegible, Pixel Operator.</summary>
    public static IReadOnlyList<string> FontsRelative { get; } = [FontRelative, "assets/fonts/AtkinsonHyperlegible-Regular.ttf", "assets/fonts/PixelOperator.ttf"];

    /// <summary>The index of the pixel font (Pixel Operator) in <see cref="FontsRelative"/>: a 16 px bitmap-style face, drawn without the finer raster the smooth faces get.</summary>
    public const int PixelFontIndex = 2;

    /// <summary>The full path of the default typeface's file.</summary>
    public static string Font => Path.Combine(AppContext.BaseDirectory, FontRelative);

    /// <summary>The full paths of the typefaces' files, by the <c>SettingId.Font</c> index.</summary>
    public static IReadOnlyList<string> Fonts => [.. FontsRelative.Select(static relative => Path.Combine(AppContext.BaseDirectory, relative))];

    /// <summary>The folder of the sound files relative to the executable (see <c>assets/audio/SOURCES.md</c> for each file's source and licence, S24).</summary>
    public const string AudioRelative = "assets/audio";

    /// <summary>The full path of the sound files' folder.</summary>
    public static string Audio => Path.Combine(AppContext.BaseDirectory, AudioRelative);
}
