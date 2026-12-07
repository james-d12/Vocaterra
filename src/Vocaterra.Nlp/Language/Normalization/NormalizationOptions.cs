namespace Vocaterra.Nlp.Language.Normalization;

/// <summary>Switches for a language's <see cref="Packs.ITextNormalizer"/> (the neutral <see cref="TextTokenizer"/> reads only <c>CaptureFinalMark</c>); the defaults match the plan (numbers to digits, no contraction expansion).</summary>
/// <param name="ExpandContractions">Expand <c>al</c> to <c>a el</c> and <c>del</c> to <c>de el</c>.</param>
/// <param name="NumbersToDigits">Replace the language's number words (Spanish: 0 to 999 999) with digits.</param>
/// <param name="ConvertIndefiniteArticles">
/// Also convert a standalone <c>un</c> or <c>una</c> to <c>1</c>. When false they stay articles; <c>un</c> and <c>una</c> inside
/// a longer number such as <c>treinta y un</c> are always converted, and a standalone <c>uno</c> is always converted.
/// </param>
/// <param name="CaptureFinalMark">
/// Record the final <c>?</c> or <c>!</c> of the text in <c>NormalizedText.FinalMark</c> (M34, additive). Off by default: with it off the result is exactly
/// what it was before M34.
/// </param>
/// <param name="CaptureBreaks">
/// Record in <c>NormalizedText.Breaks</c> the tokens that follow a clause mark of the source text, a comma or full stop (Z01b, additive), so that a typed
/// «No, tengo madera» can be told from the spoken <c>no tengo madera</c>. Off by default: with it off the result is exactly what it was before Z01b.
/// </param>
public sealed record NormalizationOptions(
    bool ExpandContractions = false,
    bool NumbersToDigits = true,
    bool ConvertIndefiniteArticles = true,
    bool CaptureFinalMark = false,
    bool CaptureBreaks = false)
{
    /// <summary>The default options.</summary>
    public static NormalizationOptions Default { get; } = new();

    /// <summary>The shared options used for analysis, grading and linting: keep indefinite articles and capture clause breaks.</summary>
    public static NormalizationOptions Analysis { get; } = new(ConvertIndefiniteArticles: false, CaptureBreaks: true);
}
