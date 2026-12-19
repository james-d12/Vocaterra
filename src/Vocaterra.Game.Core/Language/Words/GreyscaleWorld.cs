namespace Vocaterra.Game.Core.Language.Words;

/// <summary>
/// The colours of the 3D world as the learner's words change. <see cref="Refresh"/> (once a frame) recomputes the grey set and hands it to the
/// renderer when it changes, so newly known blocks regain colour.
/// </summary>
public sealed class GreyscaleWorld
{
    private readonly NounCatalog _nouns;
    private readonly WordProgress _words;
    private readonly Action<UInt128> _setGreyKinds;

    /// <summary>
    /// Starts the colours of the world. The nouns in <paramref name="assumeKnown"/> are counted as known first (see
    /// <see cref="WordColours.AssumeKnown"/>).
    /// </summary>
    /// <param name="enabled">Whether <c>--greyscale</c> is on.</param>
    /// <param name="nouns">The catalogue (the block to noun map and the nouns' words).</param>
    /// <param name="words">The learner's progress, which the game changes.</param>
    /// <param name="setGreyKinds">Receives the grey set when it changes (the renderer's <c>VoxelRenderer.SetGreyKinds</c>).</param>
    /// <param name="assumeKnown">Nouns counted as known from the start (<c>--assume-known</c>), or <see langword="null"/>.</param>
    public GreyscaleWorld(bool enabled, NounCatalog nouns, WordProgress words, Action<UInt128> setGreyKinds, IReadOnlyList<string>? assumeKnown = null)
    {
        ArgumentNullException.ThrowIfNull(nouns);
        ArgumentNullException.ThrowIfNull(words);
        ArgumentNullException.ThrowIfNull(setGreyKinds);
        Enabled = enabled;
        _nouns = nouns;
        _words = words;
        _setGreyKinds = setGreyKinds;
        if (assumeKnown is { Count: > 0 })
        {
            WordColours.AssumeKnown(words, assumeKnown);
        }
    }

    /// <summary>Whether the world uses the learner's vocabulary to determine block colours.</summary>
    public bool Enabled { get; set; }

    /// <summary>
    /// A view-only test setting (the menu): every block is drawn in colour as if all the nouns were known. The learner's progress is not read or changed by it, so nothing of it reaches a
    /// save (unlike the launch option <c>--assume-known</c>, which credits the nouns it names).
    /// </summary>
    public bool AssumeAllKnown { get; set; }

    /// <summary>The grey set last handed to the renderer (one bit per block kind); 0 while the switch is off.</summary>
    public UInt128 GreyKinds { get; private set; }

    /// <summary>
    /// Updates the renderer only when the set of grey blocks changes.
    /// </summary>
    public void Refresh()
    {
        var grey = !Enabled || AssumeAllKnown ? UInt128.Zero : WordColours.GreyKinds(_nouns, _words);
        if (grey != GreyKinds)
        {
            GreyKinds = grey;
            _setGreyKinds(grey);
        }
    }
}
