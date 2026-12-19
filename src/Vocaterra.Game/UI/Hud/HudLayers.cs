using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Vocaterra.Game.Core.Content;
using Vocaterra.Game.Core.Session;
using Vocaterra.Game.Core.Tip;
using Vocaterra.Game.Graphics;
using Vocaterra.Game.UI.Common;
using Vocaterra.Game.UI.Dialogue;

namespace Vocaterra.Game.UI.Hud;

/// <summary>
/// The camp checklist, top right: <c>Campamento (camp): madera (wood) 0/5 · frutas (fruit) 0/3 · antorcha (torch) 0/1 · agua (water) 0/1</c> (S16, D-game-13).
/// A done step is drawn in green, an open one in white, the title in gold and the English in its own colour; the English of a step goes once its noun is known
/// (D-game-6) and the title's once every step's has. The text comes from <see cref="Core.Content.LocaleText.ObjectivePieces"/>, so the line is the one the content gives; a line
/// wider than the window's share wraps to a second row, the title first.
/// </summary>
public sealed class ObjectiveLayer : IFrameLayer
{
    /// <summary>The distance from the top and the right edge, in pixels.</summary>
    public const int Margin = 12;

    /// <summary>The share of the window's width the checklist may take before it wraps.</summary>
    public const double WidthShare = 0.62;

    private static readonly Color Gold = new(255, 214, 64);
    private static readonly Color Open = new(245, 245, 245);
    private static readonly Color Done = new(120, 220, 130);
    private static readonly Color DoneEnglish = UiPalette.DoneEnglish.ToColor();
    private static readonly Color Back = new(10, 10, 20, 190);

    // The tracker's rows and box for a frame, or null when there is no tracker (U01).
    internal static (List<List<ObjectivePiece>> Rows, PixelBox Box)? PlanFor(FrameView view, FontStashSharp.SpriteFontBase font)
    {
        if (view.Objective is not { } objective || view.Dialogue.IsOpen)
        {
            return null;
        }

        var session = view.Session;
        var tracker = session is VoxelSession voxel
            ? voxel.ObjectiveTracker()
            : new TrackerView([new TrackerLine(session.Locale.ObjectivePieces(objective, lemma => session.Words.RecordOf(lemma).Known), [])], 0);
        var maxWidth = view.ViewportWidth - (2 * Margin) - 16;
        var rows = HudLayout.TrackerRows(tracker, p => DrawHelpers.Width(font, p.Text), (float)(view.ViewportWidth * WidthShare), maxWidth);
        if (rows.Count == 0)
        {
            return null; // the one line there was is in the lesson strip
        }

        var width = rows.Max(row => row.Sum(p => (int)DrawHelpers.Width(font, p.Text)));
        var placed = HudLayout.ObjectiveBox(view.ViewportWidth, width, rows.Count, TipLayer.BlockOf(view));
        return (rows, placed);
    }

    /// <summary>The bottom of the checklist this frame, or 0 when it is not drawn: the workbench panel stands under it.</summary>
    /// <param name="view">The frame's view.</param>
    internal static int BottomOf(FrameView view)
    {
        ArgumentNullException.ThrowIfNull(view);
        if (PlanFor(view, view.Fonts.Get(FontProvider.NativeSize)) is not { } plan)
        {
            return 0;
        }

        return plan.Box.Bottom;
    }

    /// <inheritdoc />
    public void Draw(SpriteBatch spriteBatch, FrameView view)
    {
        var font = view.Fonts.Get(FontProvider.NativeSize);
        if (PlanFor(view, font) is not { } plan)
        {
            return;
        }

        var (rows, layoutBox) = plan;
        var box = new Rectangle(layoutBox.X, layoutBox.Y, layoutBox.Width, layoutBox.Height);
        spriteBatch.Draw(view.Pixel, box, Back);
        DrawHelpers.Border(spriteBatch, view.Pixel, box, 1, Gold);
        var y = box.Top + 6;
        foreach (var row in rows)
        {
            var x = box.Left + 8;
            foreach (var piece in row)
            {
                DrawHelpers.Text(spriteBatch, font, piece.Text, new Vector2(x, y), ColourOf(piece));
                x += (int)DrawHelpers.Width(font, piece.Text);
            }

            y += 20;
        }
    }

    private static Color ColourOf(ObjectivePiece piece) => piece.Kind switch
    {
        ObjectivePieceKind.Title => Gold,
        ObjectivePieceKind.Support => piece.Done ? DoneEnglish : DialoguePanel.EnglishColor,
        ObjectivePieceKind.Word or ObjectivePieceKind.Count => piece.Done ? Done : Open,
        _ => Open,
    };
}

/// <summary>
/// The playtest's end key label (S12): <c>F10: end the run (facilitator)</c>, bottom left, on the world's frames only. It is for the facilitator
/// and says what the key does; the run ends with the post-check, the save and the thank-you screen.
/// </summary>
public sealed class PlaytestHintLayer : IFrameLayer
{
    /// <summary>The label the layer draws (<c>ui.playtestEndHint</c>, C04).</summary>
    /// <param name="ui">The support language.</param>
    public static string Text(LocaleText ui) => (ui ?? throw new ArgumentNullException(nameof(ui))).Ui("playtestEndHint");

    private static readonly Color Dim = new(200, 200, 215);

    /// <inheritdoc />
    public void Draw(SpriteBatch spriteBatch, FrameView view)
    {
        if (view.Check is not null)
        {
            return;
        }

        var font = view.Fonts.Get(FontProvider.NativeSize);
        // The place the conversation layout reserves (S22): top left, clear of the dialogue footer, the cards and the bubble.
        var text = Text(view.Session.Locale);
        var label = ConversationLayout.FacilitatorLabel((int)DrawHelpers.Width(font, text));
        var box = new Rectangle(label.X, label.Y, label.Width, label.Height);
        spriteBatch.Draw(view.Pixel, box, new Color(10, 10, 20, 170));
        DrawHelpers.Text(spriteBatch, font, text, new Vector2(box.Left + 8, box.Top + 4), Dim);
    }
}
