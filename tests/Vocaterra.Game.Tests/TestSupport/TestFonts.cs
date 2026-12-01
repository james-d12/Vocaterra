using FontStashSharp;
using Vocaterra.Game.Core.Tests.TestSupport;
using Vocaterra.Game.Graphics;
using Vocaterra.Game.UI.Common;

namespace Vocaterra.Game.Tests.TestSupport;

/// <summary>
/// The committed typefaces as the layout tests measure them: the Font setting lets the player draw the interface in any of the three, so a layout that must fit its
/// text is checked against the widest of them (Lexend is wider than Pixel Operator), not only against the default.
/// </summary>
internal static class TestFonts
{
    /// <summary>The committed font files, by the Font setting's index (Lexend, Atkinson Hyperlegible, Pixel Operator).</summary>
    public static IReadOnlyList<string> Files { get; } =
    [
        Repo.Path("assets", "fonts", "lexend", "Lexend-Regular.ttf"),
        Repo.Path("assets", "fonts", "atkinson-hyperlegible", "AtkinsonHyperlegible-Regular.ttf"),
        Repo.Path("assets", "fonts", "pixel-operator", "PixelOperator.ttf"),
    ];

    // One set of providers per thread: a provider and its fonts fill their caches as they measure and are not safe to share, and the layout tests run in parallel (a shared
    // set once failed with "a concurrent update was performed on this collection"). A test measures on the thread it runs on.
    private static readonly ThreadLocal<IReadOnlyList<FontProvider>> Providers = new(static () => [.. Files.Select(static file => new FontProvider([new FontFace(file, IsPixel: false)], static () => 1f))]);

    /// <summary>Each typeface at a size.</summary>
    /// <param name="size">The size in canvas pixels.</param>
    public static IReadOnlyList<SpriteFontBase> At(int size) => [.. Providers.Value!.Select(provider => provider.Get(size))];

    /// <summary>The width of a text in the widest of the typefaces at a size.</summary>
    /// <param name="size">The size in canvas pixels.</param>
    /// <param name="text">The text.</param>
    public static float Widest(int size, string text) => At(size).Max(font => DrawHelpers.Width(font, text));
}
