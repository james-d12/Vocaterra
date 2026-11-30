using Vocaterra.Game.Graphics;
using Vocaterra.Game.Tests.TestSupport;
using Vocaterra.Game.UI.Common;
using Xunit.Abstractions;

namespace Vocaterra.Game.Tests.UI.Common;

/// <summary>
/// The text renderer's faces and rasters: the Font setting picks a face, and a smooth face is rasterised at the window's density under the interface scale
/// (so the text is sharp at 125 and 150 percent) while its sizes and measurements stay in canvas pixels.
/// </summary>
public sealed class FontProviderTests(ITestOutputHelper output)
{
    [Theory]
    [InlineData(1f, 1f)]
    [InlineData(1.25f, 1.25f)]
    [InlineData(1.5f, 1.5f)]
    [InlineData(1.2505f, 1.25f)] // a window that is not a whole multiple of the canvas
    [InlineData(1.4987f, 1.5f)]
    [InlineData(0.8f, 1f)] // never coarser than the canvas
    [InlineData(float.NaN, 1f)]
    public void Given_AnInterfaceScale_When_TheRasterIsChosen_Then_ItIsSnappedToAQuarterStepAndNeverBelowOne(float scale, float expected)
    {
        Assert.Equal(expected, FontProvider.ResolutionFor(scale));
    }

    [Fact]
    public void Given_TheFaces_When_OneIsChosen_Then_TheTextIsMeasuredInItAndAnIndexOutsideIsClamped()
    {
        var fonts = new FontProvider([.. TestFonts.Files.Select(static (path, index) => new FontFace(path, index == 2))], static () => 1f);
        const string text = "¿Quieres pan? Sí, por favor.";
        var widths = new List<float>();
        for (var face = 0; face < TestFonts.Files.Count; face++)
        {
            fonts.Face = face;
            Assert.Equal(face, fonts.Face);
            widths.Add(DrawHelpers.Width(fonts.Get(), text));
        }

        Assert.Equal(widths.Count, widths.Distinct().Count()); // three faces, three widths
        fonts.Face = 7;
        Assert.Equal(2, fonts.Face);
        fonts.Face = -1;
        Assert.Equal(0, fonts.Face);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void Given_ASmoothFace_When_MeasuredUnderAMagnifiedCanvas_Then_TheWidthStaysInCanvasPixelsAndTheRasterIsFiner(int face)
    {
        // FontResolutionFactor rasterises finer but measures at the canvas size: the layouts made at 100 percent keep their numbers at 125 and 150. The finer raster
        // rounds each advance at its own size, so a line may come out a few percent narrower or wider; the game measures and draws in the same raster each frame.
        var scale = 1f;
        var fonts = new FontProvider([new FontFace(TestFonts.Files[face], IsPixel: false)], () => scale);
        string[] texts = ["Shaders and effects", "¿Quieres pan? Sí, por favor.", "Window size, antialiasing, speech, mic: read at start-up.", "[S] Más despacio (slower)"];
        var plain = fonts.Get();
        foreach (var magnification in new[] { 1.25f, 1.5f })
        {
            scale = magnification;
            var magnified = fonts.Get();
            Assert.NotSame(plain, magnified); // its own raster for the magnification
            foreach (var text in texts)
            {
                var at100 = DrawHelpers.Width(plain, text);
                var atScale = DrawHelpers.Width(magnified, text);
                output.WriteLine($"face {face} at {magnification}: \"{text}\" {at100:0.0} px, {atScale:0.0} px");
                Assert.InRange(atScale, at100 * 0.94f, at100 * 1.06f);
            }
        }

        scale = 1.5f;
        var atOneAndAHalf = fonts.Get();
        scale = 1.5004f;
        Assert.Same(atOneAndAHalf, fonts.Get()); // a near scale snaps to the same raster: no new one each frame
    }

    [Fact]
    public void Given_ThePixelFace_When_MeasuredUnderAMagnifiedCanvas_Then_ItKeepsItsOneRaster()
    {
        var scale = 1f;
        var fonts = new FontProvider([new FontFace(TestFonts.Files[2], IsPixel: true)], () => scale);
        var plain = fonts.Get();
        scale = 1.5f;
        Assert.Same(plain, fonts.Get()); // magnified with the canvas, as before, so its pixels stay square
    }
}
