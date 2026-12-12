using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Vocaterra.Game.Core.Language.Book;
using Vocaterra.Game.Graphics;

namespace Vocaterra.Game.UI.Book;

/// <summary>
/// The open spread the book is drawn on (S28): the leather cover with its brass corners and the two pages of paper with their page edges, binding and shading toward the
/// spine, from a <see cref="BookGeometry"/>. The book (<see cref="BookLayer"/>) and the diary (DY01, <c>DiaryLayer</c>) share it, so the diary looks like the book's sibling.
/// Everything is drawn from rectangles in code (D-game-5).
/// </summary>
internal static class BookSpread
{
    public static readonly Color CoverDark = new(70, 38, 28);
    public static readonly Color Cover = new(104, 58, 40);
    public static readonly Color CoverLight = new(132, 80, 54);
    public static readonly Color Brass = new(206, 164, 72);
    public static readonly Color Paper = new(238, 227, 200);
    public static readonly Color PaperShade = new(214, 200, 168);
    public static readonly Color PageEdge = new(247, 240, 222);
    public static readonly Color PageEdgeLine = new(196, 182, 150);

    // The cover: leather with a lighter rim, brass corners and the binding bands across the spine (top and bottom of the cover).
    public static void DrawCover(SpriteBatch spriteBatch, Texture2D pixel, BookGeometry geometry, Color? dark = null, Color? mid = null, Color? light = null)
    {
        var panel = ToRectangle(geometry.Panel);
        var coverDark = dark ?? CoverDark;
        DrawHelpers.RoundedFill(spriteBatch, pixel, panel, 6, coverDark);
        DrawHelpers.RoundedFill(spriteBatch, pixel, new Rectangle(panel.X + 2, panel.Y + 2, panel.Width - 4, panel.Height - 4), 5, mid ?? Cover);
        DrawHelpers.Border(spriteBatch, pixel, new Rectangle(panel.X + 4, panel.Y + 4, panel.Width - 8, panel.Height - 8), 1, light ?? CoverLight);
        var spine = ToRectangle(geometry.Spine);
        foreach (var (cx, cy) in new[] { (panel.X + 8, panel.Y + 8), (panel.Right - 16, panel.Y + 8), (panel.X + 8, panel.Bottom - 16), (panel.Right - 16, panel.Bottom - 16) })
        {
            spriteBatch.Draw(pixel, new Rectangle(cx, cy, 8, 8), Brass);
            spriteBatch.Draw(pixel, new Rectangle(cx + 2, cy + 2, 4, 4), coverDark);
        }
    }

    // The paper: the stack of page edges under each page (stripes at the outer side and the bottom), the two pages, the shading toward the spine and the spine itself.
    public static void DrawPaper(SpriteBatch spriteBatch, Texture2D pixel, BookGeometry geometry)
    {
        var paper = ToRectangle(geometry.Paper);
        for (var i = 3; i >= 1; i--)
        {
            var rim = new Rectangle(paper.X - i, paper.Y + i, paper.Width + (2 * i), paper.Height + i);
            spriteBatch.Draw(pixel, rim, i % 2 == 0 ? PageEdgeLine : PageEdge);
        }

        var leftPage = ToRectangle(geometry.LeftPage);
        var rightPage = ToRectangle(geometry.RightPage);
        spriteBatch.Draw(pixel, leftPage, Paper);
        spriteBatch.Draw(pixel, rightPage, Paper);
        var spine = ToRectangle(geometry.Spine);
        spriteBatch.Draw(pixel, spine, PaperShade);
        spriteBatch.Draw(pixel, new Rectangle(spine.X + (spine.Width / 2) - 1, spine.Y, 2, spine.Height), PageEdgeLine);

        // The binding: the thread through the fold, stitch after stitch down the spine.
        for (var y = spine.Y + 14; y < spine.Bottom - 14; y += 34)
        {
            spriteBatch.Draw(pixel, new Rectangle(spine.X + 3, y, spine.Width - 6, 2), CoverDark);
        }

        // The pages curve into the spine: columns of paper getting darker toward it.
        for (var i = 0; i < 14; i++)
        {
            var shade = PaperShade * (float)(0.6 * Math.Pow((14 - i) / 14.0, 2)); // premultiplied: a colour times its alpha
            spriteBatch.Draw(pixel, new Rectangle(leftPage.Right - 1 - i, leftPage.Y, 1, leftPage.Height), shade);
            spriteBatch.Draw(pixel, new Rectangle(rightPage.X + i, rightPage.Y, 1, rightPage.Height), shade);
        }
    }

    private static Rectangle ToRectangle(BookRect rect) => new(rect.X, rect.Y, rect.Width, rect.Height);
}
