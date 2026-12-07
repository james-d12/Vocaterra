using System.Text.Json.Serialization;
using Vocaterra.Nlp.Core.Determinism;
using Vocaterra.Nlp.Core.Verdicts;

namespace Vocaterra.Nlp.Core.Stages;

/// <summary>One normalized token: its text, its span in the normalized string and the original surface form.</summary>
public sealed record Token(string Text, TextSpan Span, string Original);

/// <summary>Normalized text and its tokens; token spans index into <see cref="Text"/>.</summary>
public sealed record NormalizedText(string Text, IReadOnlyList<Token> Tokens)
{
    /// <summary>
    /// The final mark of the source text, <c>?</c> or <c>!</c>, or null (M34, additive). Set only when the normalizer was asked to capture it
    /// (<c>NormalizationOptions.CaptureFinalMark</c>, off by default), so Spanish text normalized with the default options is unchanged. It is not part of
    /// <see cref="Text"/> or the tokens, and omitted from JSON while null.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? FinalMark { get; init; }

    /// <summary>
    /// The indexes of the tokens that follow a clause mark of the source text (a comma, semicolon, colon, full stop, question or exclamation mark or dash between
    /// the token and the one before it), ascending; null when the source has none or the normalizer was not asked to capture them (Z01b, additive,
    /// <c>NormalizationOptions.CaptureBreaks</c>, off by default). It is not part of <see cref="Text"/> or the tokens, and omitted from JSON while null.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<int>? Breaks { get; init; }

    /// <summary>
    /// The indexes of the tokens a question mark follows (the word before a <c>?</c>: in «¿tienes agua? quiero pan» the index of <c>agua</c>), ascending; null when the
    /// source has none or the normalizer was not asked to capture them (M105, additive, <c>NormalizationOptions.CaptureBreaks</c>, off by default). It lets a language's
    /// rules tell a clause put to the listener from one the speaker states. It is not part of <see cref="Text"/> or the tokens, and omitted from JSON while null.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<int>? Questions { get; init; }

    /// <summary>
    /// The indexes of the tokens that follow a sentence-ending or opening inverted mark (<c>.</c>, <c>?</c>, <c>!</c>, <c>¿</c>, <c>¡</c>) between two words, ascending;
    /// null when the source has none or the normalizer was not asked to capture them (additive, <c>NormalizationOptions.CaptureBreaks</c>, off by default). Commas, semicolons,
    /// colons, dashes and ellipses are recorded only in <see cref="Breaks"/>. It is not part of <see cref="Text"/> or the tokens, and omitted from JSON while null.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<int>? SentenceBreaks { get; init; }

    /// <summary>Structural equality including token list contents.</summary>
    public bool Equals(NormalizedText? other)
    {
        return other is not null
            && string.Equals(Text, other.Text, StringComparison.Ordinal)
            && string.Equals(FinalMark, other.FinalMark, StringComparison.Ordinal)
            && ValueEquality.ListEquals(Breaks ?? Array.Empty<int>(), other.Breaks ?? Array.Empty<int>())
            && ValueEquality.ListEquals(Questions ?? Array.Empty<int>(), other.Questions ?? Array.Empty<int>())
            && ValueEquality.ListEquals(SentenceBreaks ?? Array.Empty<int>(), other.SentenceBreaks ?? Array.Empty<int>())
            && ValueEquality.ListEquals(Tokens, other.Tokens);
    }

    /// <summary>Hash consistent with <see cref="Equals(NormalizedText)"/>.</summary>
    public override int GetHashCode()
    {
        var hash = default(HashCode);
        hash.Add(Text);
        if (FinalMark is not null)
        {
            hash.Add(FinalMark);
        }

        ValueEquality.AddList(ref hash, Breaks ?? Array.Empty<int>());
        ValueEquality.AddList(ref hash, Questions ?? Array.Empty<int>());
        ValueEquality.AddList(ref hash, SentenceBreaks ?? Array.Empty<int>());
        ValueEquality.AddList(ref hash, Tokens);
        return hash.ToHashCode();
    }
}
