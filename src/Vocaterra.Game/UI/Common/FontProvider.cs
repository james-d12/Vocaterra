using FontStashSharp;
using Vocaterra.Game.Startup;

namespace Vocaterra.Game.UI.Common;

/// <summary>One typeface the interface can be drawn in: its font file, and whether it is a bitmap-style pixel font.</summary>
/// <param name="Path">The font file (TTF or OTF).</param>
/// <param name="IsPixel">Whether the face is a pixel font drawn on a 16 px grid (Pixel Operator): it is rasterised at its canvas size and magnified with the canvas, as before, so its pixels stay square.</param>
public sealed record FontFace(string Path, bool IsPixel);

/// <summary>
/// The text renderer: FontStashSharp over font files read at run time (no SpriteFont, so no character regions: any glyph a font has can be drawn, including the
/// Spanish accents). The player chooses the face on the Interface tab (<c>SettingId.Font</c>): Lexend by default, Atkinson Hyperlegible, or Pixel Operator, the
/// earlier pixel font (<c>assets/ATTRIBUTION.md</c>). A size is the height from the font's ascent to its descent in canvas pixels, so every face fills the same line box.
/// <para>
/// The 2D layers are laid out on a canvas and magnified to the window by <see cref="UiTransform"/> (X08). A smooth glyph rasterised at its canvas size and then magnified
/// by 1.25 or 1.5 under point sampling comes out soft and uneven, so a smooth face is rasterised at the window's density instead: one <see cref="FontSystem"/> per
/// magnification, its <see cref="FontSystemSettings.FontResolutionFactor"/> the magnification, so each texel of a glyph lands on one window pixel. Sizes and measurements
/// stay in canvas pixels; only the raster is finer. The pixel face keeps one raster at its canvas size, magnified with the canvas.
/// </para>
/// </summary>
public sealed class FontProvider
{
    /// <summary>The size most text is drawn at, in canvas pixels; larger text uses a multiple (Pixel Operator is sharp at 16 and its multiples).</summary>
    public const int NativeSize = 16;

    private readonly IReadOnlyList<FontFace> _faces;
    private readonly Func<float> _scale;
    private readonly Dictionary<(int Face, float Resolution), FontSystem> _systems = [];
    private readonly Dictionary<int, byte[]> _data = [];
    private int _face;

    /// <summary>Loads the faces; the first is used until <see cref="Face"/> is set.</summary>
    /// <param name="faces">The faces, by the <c>SettingId.Font</c> index.</param>
    /// <param name="scale">The window pixels per canvas pixel now (default: the frame's <see cref="UiTransform.ScaleY"/>; a test passes its own).</param>
    public FontProvider(IReadOnlyList<FontFace> faces, Func<float>? scale = null)
    {
        ArgumentNullException.ThrowIfNull(faces);
        if (faces.Count == 0)
        {
            throw new ArgumentException("At least one face is needed.", nameof(faces));
        }

        _faces = faces;
        _scale = scale ?? (static () => UiTransform.ScaleY);
    }

    /// <summary>One smooth face from the file at <paramref name="path"/> (a test's measuring font).</summary>
    /// <param name="path">The font file.</param>
    public FontProvider(string path)
        : this([new FontFace(path, IsPixel: false)])
    {
    }

    /// <summary>The game's faces from the files next to the executable (<see cref="AssetPaths.Fonts"/>), with the chosen one in use.</summary>
    /// <param name="chosen">The face, as <c>SettingId.Font</c> counts it.</param>
    public static FontProvider ForGame(int chosen) => new([.. AssetPaths.Fonts.Select(static (path, index) => new FontFace(path, index == AssetPaths.PixelFontIndex))]) { Face = chosen };

    /// <summary>The face in use, as <c>SettingId.Font</c> counts it (an index outside the faces is clamped).</summary>
    public int Face
    {
        get => _face;
        set => _face = Math.Clamp(value, 0, _faces.Count - 1);
    }

    /// <summary>The magnification a smooth face's raster is made for: the interface scale snapped to quarter steps (1, 1.25, 1.5), never below 1.</summary>
    /// <param name="scale">The window pixels per canvas pixel.</param>
    public static float ResolutionFor(float scale) => float.IsFinite(scale) ? Math.Max(1f, MathF.Round(scale * 4f) / 4f) : 1f;

    /// <summary>The face in use at a pixel size, rasterised for the frame's interface scale (<see cref="UiTransform.ScaleY"/>).</summary>
    /// <param name="size">The size in canvas pixels.</param>
    public SpriteFontBase Get(int size = NativeSize) => SystemFor(_face, _faces[_face].IsPixel ? 1f : ResolutionFor(_scale())).GetFont(size);

    private FontSystem SystemFor(int face, float resolution)
    {
        if (!_systems.TryGetValue((face, resolution), out var system))
        {
            if (!_data.TryGetValue(face, out var data))
            {
                data = File.ReadAllBytes(_faces[face].Path);
                _data[face] = data;
            }

            system = new FontSystem(new FontSystemSettings { FontResolutionFactor = resolution });
            system.AddFont(data);
            _systems[(face, resolution)] = system;
        }

        return system;
    }
}
