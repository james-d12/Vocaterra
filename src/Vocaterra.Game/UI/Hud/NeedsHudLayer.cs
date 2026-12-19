using System.Globalization;
using FontStashSharp;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Vocaterra.Game.Core.Needs;
using Vocaterra.Game.Core.Stats;
using Vocaterra.Game.Graphics;
using Vocaterra.Game.UI.Common;
using Vocaterra.Game.UI.Dialogue;

namespace Vocaterra.Game.UI.Hud;

/// <summary>Live reserves, the temperature the player feels, and the bilingual stage announcements.</summary>
public sealed class NeedsHudLayer : IFrameLayer
{
    private const int FadeTicks = 30;

    private static readonly Color Shadow = new(21, 16, 26);
    private static readonly Color HealthFill = new(251, 49, 63);
    private static readonly Color StaminaFill = new(255, 215, 40);
    private static readonly Color SleepFill = new(190, 115, 255);
    private static readonly Color Gold = new(255, 199, 88);
    private static readonly Color Ink = new(250, 246, 232);
    private static readonly Color LineBack = new(10, 10, 20, 215);

    internal static NeedsHudBoxes PlaceFor(FrameView view, NeedsHud hud, SpriteFontBase font)
    {
        var announcement = hud.Announcement;
        var offHand = view.Voxel.Equipment.StackOfWear(Core.Items.Gear.AppearanceRoles.Default.OffHandWear);
        return NeedsHudLayout.Place(view.ViewportWidth, view.ViewportHeight, announcement?.Spanish, announcement?.English,
            text => DrawHelpers.Width(font, text), !offHand.IsEmpty);
    }

    /// <inheritdoc />
    public void Draw(SpriteBatch spriteBatch, FrameView view)
    {
        if (view.Dialogue.IsOpen || view.Needs is not { Visible: true } hud || view.Check is not null || view.MicCheck is { IsActive: true })
        {
            return;
        }

        var font = view.Fonts.Get();
        var pixel = view.Pixel;
        var announcement = hud.Announcement;
        var boxes = PlaceFor(view, hud, font);
        var block = boxes.Block;
        var bottom = block.Bottom - NeedIcons.Size;
        var right = boxes.Centre.Right;
        var health = Color.Lerp(HealthFill, Color.White, (float)hud.HeartPulse(view.Tick) * 0.55f);
        // A shirt represents two armour points, including off-hand equipment.
        var armour = StatRules.Read(view.Voxel.Stats, StatKeys.Armour);
        if (armour > 0)
        {
            Bank(block.X, block.Y, NeedIcons.Armour, new Color(192, 203, 215), armour / (2 * NeedsHudLayout.Slots));
        }

        Bank(block.X, bottom, NeedIcons.Heart, health, hud.Health);
        Bank(right, block.Y, NeedIcons.Food, new Color(255, 138, 33), hud.Points(NeedMeter.Hunger) / PlayerNeeds.Full);
        Bank(right, bottom, NeedIcons.Water, new Color(44, 184, 255), hud.Points(NeedMeter.Thirst) / PlayerNeeds.Full);

        var centre = boxes.Centre;
        var left = centre.X + 6;
        var width = centre.Width - 12;
        var temperature = hud.Temperature;
        var tint = (temperature?.Band.Chill, temperature?.Band.Heat) switch
        {
            ( >= 2, _) => new Color(46, 133, 255),
            ( > 0, _) => new Color(77, 214, 255),
            (_, >= 2) => new Color(255, 66, 47),
            (_, > 0) => new Color(255, 151, 33),
            _ => new Color(180, 196, 215),
        };
        var degrees = temperature is { } reading ? (reading.FeelingTenths / 10.0).ToString("0", CultureInfo.InvariantCulture) + "°C" : "—";
        var danger = temperature is { Band.Chill: >= 2 } or { Band.Heat: >= 2 };
        var tx = left + width - (int)Math.Ceiling(DrawHelpers.Width(font, degrees));
        var sleepWidth = tx - left - 46;
        if (danger)
        {
            // Use both shape and colour so the warning stands out on snow and in shade.
            var cold = temperature is { Band.Chill: >= 2 };
            var warning = cold ? new Color(122, 225, 255) : new Color(255, 165, 106);
            var back = cold ? new Color(12, 44, 89) : new Color(99, 25, 20);
            var plate = new Rectangle(tx - 34, centre.Y - 1, left + width - tx + 37, 23);
            DrawHelpers.RoundedPanel(spriteBatch, pixel, plate, 3, back, warning, 1);
            spriteBatch.Draw(pixel, new Rectangle(plate.X + 5, plate.Y + 5, 3, 8), warning);
            spriteBatch.Draw(pixel, new Rectangle(plate.X + 5, plate.Y + 15, 3, 3), warning);
            sleepWidth = plate.X - left - 26;
        }

        NeedIcons.Draw(spriteBatch, pixel, NeedIcons.Moon, left, centre.Y, SleepFill);
        if (sleepWidth >= 12)
        {
            Gauge(left + 22, centre.Y + 6, sleepWidth, 10, SleepFill, hud.Points(NeedMeter.Sleep) / PlayerNeeds.Full, 1, 4);
        }

        NeedIcons.Draw(spriteBatch, pixel, NeedIcons.Thermometer, tx - 21, centre.Y, tint);
        DrawHelpers.Outlined(spriteBatch, font, degrees, new Vector2(tx, centre.Y + 3), Ink);
        NeedIcons.Draw(spriteBatch, pixel, NeedIcons.Bolt, left, bottom, StaminaFill);
        Gauge(left + 22, bottom + 3, width - 22, 14, StaminaFill, hud.Stamina, hud.StaminaMaximum, 6);

        if (announcement is not null && boxes.Line is { } lineBox)
        {
            var age = view.Tick - announcement.StartTick;
            var alpha = (float)Math.Clamp((NeedsHud.DisplayTicks - age) / (double)FadeTicks, 0.0, 1.0);
            var box = Rect(lineBox);
            spriteBatch.Draw(pixel, box, LineBack * alpha);
            DrawHelpers.Border(spriteBatch, pixel, box, 1, Gold * alpha);
            DrawHelpers.Text(spriteBatch, font, announcement.Spanish, new Vector2(box.X + NeedsHudLayout.LinePadding, box.Y + 6), Ink * alpha);
            DrawHelpers.Text(spriteBatch, font, announcement.English, new Vector2(box.X + NeedsHudLayout.LinePadding, box.Y + 6 + HudLayout.RowHeight), DialoguePanel.EnglishColor * alpha);
        }

        void Bank(int x, int y, string[] sprite, Color colour, double fraction)
        {
            for (var i = 0; i < NeedsHudLayout.Slots; i++)
            {
                NeedIcons.Draw(spriteBatch, pixel, sprite, x + (i * NeedsHudLayout.Pitch), y, colour, NeedsHudLayout.Halves(fraction, i));
            }
        }

        void Gauge(int x, int y, int length, int height, Color colour, double fraction, double maximum, int segments)
        {
            spriteBatch.Draw(pixel, new Rectangle(x, y, length, height), Shadow);
            var bar = new Rectangle(x + 2, y + 2, length - 4, height - 4);
            spriteBatch.Draw(pixel, bar, new Color(56, 50, 56));
            var (fill, limit) = NeedsHudLayout.GaugeWidths(bar.Width, fraction, maximum);
            if (limit < bar.Width)
            {
                spriteBatch.Draw(pixel, new Rectangle(bar.X + limit, bar.Y, bar.Width - limit, bar.Height), new Color(92, 81, 91));
            }

            if (fill > 0)
            {
                spriteBatch.Draw(pixel, new Rectangle(bar.X, bar.Y, fill, bar.Height), colour);
                spriteBatch.Draw(pixel, new Rectangle(bar.X, bar.Y, fill, 2), Color.White * 0.45f);
            }

            for (var i = 1; i < segments; i++)
            {
                spriteBatch.Draw(pixel, new Rectangle(bar.X + (i * bar.Width / segments), bar.Y, 1, bar.Height), Shadow * 0.35f);
            }

            if (limit < bar.Width)
            {
                spriteBatch.Draw(pixel, new Rectangle(bar.X + limit, bar.Y - 1, 2, bar.Height + 2), Ink);
            }
        }
    }

    private static Rectangle Rect(PixelBox box) => new(box.X, box.Y, box.Width, box.Height);
}
