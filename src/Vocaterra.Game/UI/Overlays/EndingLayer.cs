using FontStashSharp;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Vocaterra.Game.Core.Dialogue;
using Vocaterra.Game.Core.Input;
using Vocaterra.Game.Graphics;
using Vocaterra.Game.UI.Common;

namespace Vocaterra.Game.UI.Overlays;

/// <summary>The innkeeper's farewell, one phrase to keep and the way to bed. Detailed progress stays in the log.</summary>
public sealed class EndingLayer : IFrameLayer
{
    private static readonly Color Night = new(31, 46, 68);
    private static readonly Color Paper = new(250, 240, 211);
    private static readonly Color Muted = new(92, 80, 70);
    private static readonly Color Green = new(30, 87, 79);
    private static readonly Color Light = new(255, 220, 137);

    /// <inheritdoc />
    public void Draw(SpriteBatch spriteBatch, FrameView view)
    {
        if (view.Ending is not { } ending || !ending.Visible(view.Tick) || view.Check is not null)
        {
            return;
        }

        var ui = view.Session.Locale;
        var small = view.Fonts.Get();
        var large = view.Fonts.Get(21);
        var title = view.Fonts.Get(28);
        var width = EndingLayout.WidthFor(view.ViewportWidth) - (2 * EndingLayout.Side);
        var highlight = ending.Highlight;
        IReadOnlyList<string> Wrap(string text, SpriteFontBase font, int inset = 0) =>
            TextWrap.Wrap(text, width - inset, t => DrawHelpers.Width(font, t));

        var spanish = Wrap(ending.Spanish, large);
        var english = Wrap(ending.English, small);
        var phrase = highlight is null ? [] : Wrap(highlight.Phrase.Spanish, large);
        var meaning = highlight is null ? [] : Wrap(highlight.Phrase.English, small);
        var direction = view.Playtest ? "playtestEndHint" : view.EndingSleep is null ? "endingBed" : "endingReady";
        var inset = view.Playtest ? 0 : 38;
        var next = Wrap(ui.Ui(direction), small, inset);
        var layout = new EndingLayout(view.ViewportWidth, view.ViewportHeight, spanish.Count, english.Count, phrase.Count, meaning.Count, next.Count);
        var box = layout.Box;
        var left = box.X + EndingLayout.Side;
        var pixel = view.Pixel;

        void Fill(int x, int y, int w, int h, Color color) => spriteBatch.Draw(pixel, new Rectangle(x, y, w, h), color);
        void Text(string text, int x, int y, Color color, SpriteFontBase? font = null) =>
            spriteBatch.DrawString(font ?? small, text, new Vector2(x, y), color);

        void Rows(IReadOnlyList<string> lines, int x, int y, int height, Color color, SpriteFontBase font)
        {
            for (var i = 0; i < lines.Count; i++)
            {
                Text(lines[i], x, y + (i * height), color, font);
            }
        }

        DrawHelpers.RoundedFill(spriteBatch, pixel, new Rectangle(box.X - 3, box.Y + 4, box.Width + 6, box.Height + 3), 12, Color.Black * 0.32f);
        DrawHelpers.RoundedFill(spriteBatch, pixel, new Rectangle(box.X, box.Y, box.Width, box.Height), 10, Night);
        var heading = ui.Ui("sessionCompleteTitle");
        Text(heading, left, box.Y + 15, Paper, DrawHelpers.Width(title, heading) <= width - 116 ? title : large);
        DrawNight(spriteBatch, pixel, layout.Header);

        var body = layout.Dialogue;
        Fill(box.X, body.Y, box.Width, body.Height + layout.Phrase.Height, Paper);
        Text(ui.Called(ending.Speaker), left, body.Y + 10, new Color(145, 65, 35));
        Rows(spanish, left, body.Y + 29, 25, Night, large);
        Rows(english, left, body.Y + 29 + (spanish.Count * 25), 18, Muted, small);
        if (highlight is not null)
        {
            var y = layout.Phrase.Y;
            Fill(left, y, width, 1, new Color(215, 198, 162));
            Text(ui.Ui(highlight.Independent ? "endingUnaided" : "endingSaid"), left, y + 9, Green);
            Rows(phrase, left, y + 27, 23, Night, large);
            if (layout.ShowMeaning)
            {
                Rows(meaning, left, y + 27 + (phrase.Count * 23), 18, Muted, small);
            }
        }

        var band = layout.Direction;
        Fill(box.X, band.Y, box.Width, band.Height, new Color(208, 229, 204));
        if (!view.Playtest)
        {
            var center = band.Y + (band.Height / 2);
            Fill(left, center - 8, 3, 16, Green);
            Fill(left + 3, center - 4, 7, 4, Paper);
            Fill(left + 11, center - 4, 15, 4, Green);
            Fill(left + 3, center + 1, 24, 4, Green);
            Fill(left + 24, center + 5, 3, 3, Green);
        }

        Rows(next, left + inset, band.Y + 12, 18, Green, small);

        void Shortcut(string key, string label, bool right)
        {
            var w = (int)Math.Ceiling(DrawHelpers.Width(small, key)) + 14;
            var x = right ? left + width - w - 8 - (int)Math.Ceiling(DrawHelpers.Width(small, label)) : left;
            var y = layout.Keys.Y + 10;
            DrawHelpers.RoundedFill(spriteBatch, pixel, new Rectangle(x, y, w, 24), 4, right ? Light : Paper);
            Text(key, x + 7, y + 3, Night);
            Text(label, x + w + 8, y + 3, Paper);
        }

        Shortcut(ui.KeyName(GameKey.Escape), ui.Ui("sessionCompleteKeys"), false);
        if (highlight is not null)
        {
            Shortcut(ui.Ui("endingBookKey"), ui.Ui("endingPractice"), true);
        }
    }

    // A pixel moon and the inn's lit windows, anchored to the header's lower right edge.
    private static void DrawNight(SpriteBatch batch, Texture2D pixel, PixelBox header)
    {
        void Block(int x, int y, int width, int height, Color color) =>
            batch.Draw(pixel, new Rectangle(header.Right - 126 + (2 * x), header.Bottom - (2 * y), width * 2, height * 2), color);

        var roof = new Color(174, 91, 65);
        var timber = new Color(74, 50, 47);
        var hill = new Color(45, 80, 89);
        Block(8, 7, 49, 7, hill);
        Block(14, 9, 11, 2, hill);
        Block(0, 4, 63, 4, hill);
        Block(4, 18, 1, 1, Paper);
        Block(21, 24, 1, 1, Light);
        Block(27, 17, 1, 3, Paper);
        Block(26, 16, 3, 1, Paper);
        Block(54, 22, 1, 1, Paper);
        Block(10, 22, 6, 10, Light);
        Block(8, 20, 10, 6, Light);
        Block(9, 21, 8, 8, Light);
        Block(14, 24, 6, 8, Night);
        Block(12, 22, 6, 5, Night);
        Block(32, 12, 18, 12, timber);
        Block(45, 21, 3, 8, timber);
        for (var i = 0; i < 6; i++)
        {
            Block(29 + (i * 2), 13 + (i * 2), 24 - (i * 4), 2, roof);
        }

        Block(40, 14, 2, 3, Light);
        Block(39, 8, 4, 8, roof);
        Block(34, 8, 3, 4, Light);
        Block(45, 8, 3, 4, Light);
        foreach (var x in new[] { 14, 21, 53 })
        {
            for (var i = 0; i < 4; i++)
            {
                Block(x + i, 5 + (i * 3), 9 - (i * 2), 4, Green);
            }
            Block(x + 4, 2, 1, 2, timber);
        }
    }
}
