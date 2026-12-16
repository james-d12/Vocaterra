using Vocaterra.Game.UI.Common;

namespace Vocaterra.Game.UI.Overlays;

/// <summary>The inn's farewell card. Reserve the directions and keys first, then fit the optional phrase.</summary>
public readonly record struct EndingLayout
{
    /// <summary>Horizontal space beside the text.</summary>
    public const int Side = 20;

    /// <summary>Keep the card narrow even on a large window.</summary>
    public static int WidthFor(int viewportWidth) => Math.Min(440, viewportWidth - 32);

    /// <summary>Place each section after the previous one, keeping the crosshair clear on tall canvases.</summary>
    public EndingLayout(int viewportWidth, int viewportHeight, int spanishRows, int englishRows, int phraseRows, int meaningRows, int directionRows)
    {
        var width = WidthFor(viewportWidth);
        var x = (viewportWidth - width) / 2;
        var dialogue = 40 + (spanishRows * 25) + (englishRows * 18);
        var next = 24 + (directionRows * 18);
        var fixedHeight = 60 + dialogue + next + 44;
        var phrase = phraseRows == 0 ? 0 : 38 + (phraseRows * 23);
        ShowMeaning = phrase > 0 && fixedHeight + phrase + (meaningRows * 18) <= viewportHeight - 24;
        if (ShowMeaning)
        {
            phrase += meaningRows * 18;
        }

        var height = fixedHeight + phrase;
        var y = Math.Max(8, Math.Min(viewportHeight / 12, viewportHeight - height - 84));
        Box = new PixelBox(x, y, width, height);
        Header = new PixelBox(x, y, width, 60);
        Dialogue = new PixelBox(x, Header.Bottom, width, dialogue);
        Phrase = new PixelBox(x, Dialogue.Bottom, width, phrase);
        Direction = new PixelBox(x, Phrase.Bottom, width, next);
        Keys = new PixelBox(x, Direction.Bottom, width, 44);
    }

    /// <summary>The whole card.</summary>
    public PixelBox Box { get; }

    /// <summary>The title and night illustration.</summary>
    public PixelBox Header { get; }

    /// <summary>The innkeeper's line in both languages.</summary>
    public PixelBox Dialogue { get; }

    /// <summary>A phrase the player used successfully, if any.</summary>
    public PixelBox Phrase { get; }

    /// <summary>Whether the phrase's gloss fits below it.</summary>
    public bool ShowMeaning { get; }

    /// <summary>How to get to sleep.</summary>
    public PixelBox Direction { get; }

    /// <summary>Available actions.</summary>
    public PixelBox Keys { get; }
}
