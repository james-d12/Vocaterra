using Vocaterra.Game.UI.Common;

namespace Vocaterra.Game.UI.Hud;

/// <summary>The persistent strip of six readings and the optional bilingual announcement.</summary>
public sealed record NeedsHudBoxes(PixelBox Block, PixelBox? Line)
{
    /// <summary>Space between the two banks of sprites, used by sleep, temperature and stamina.</summary>
    public PixelBox Centre => new(Block.X + NeedsHudLayout.BankWidth, Block.Y, Block.Width - (2 * NeedsHudLayout.BankWidth), Block.Height);
}

/// <summary>The needs follow the hotbar. A raised off-hand slot shares their row.</summary>
public static class NeedsHudLayout
{
    /// <summary>Number of symbols per row on either side of the centre gauges.</summary>
    public const int Slots = 8;

    /// <summary>Fill in half-symbol steps. Only a completely empty reserve loses the final half.</summary>
    public static int Halves(double fraction, int slot) =>
        Math.Clamp((int)Math.Ceiling(Math.Clamp(fraction, 0, 1) * Slots * 2) - (slot * 2), 0, 2);

    /// <summary>The filled and usable widths share a scale, including when equipment raises the maximum.</summary>
    public static (int Fill, int Limit) GaugeWidths(int width, double fraction, double maximum)
    {
        var limit = (int)Math.Round(width * Math.Clamp(maximum, 0, 1));
        return (Math.Clamp((int)Math.Round(width * fraction), 0, limit), limit);
    }

    internal const int Pitch = NeedIcons.Size + 2;
    internal const int BankWidth = (Slots * Pitch) - 2;

    private const int Spacing = 6;
    private const int Height = 42;

    /// <summary>The padding either side of the stage line's text.</summary>
    public const int LinePadding = 10;

    private const int LineHeight = 8 + (2 * HudLayout.RowHeight);

    /// <summary>Places the strip and a stage line above it, keeping both clear of the hotbar and off-hand.</summary>
    public static NeedsHudBoxes Place(int canvasWidth, int canvasHeight, string? spanish, string? english, Func<string, float> measure, bool offHand = false)
    {
        ArgumentNullException.ThrowIfNull(measure);
        var hotbar = HotbarLayer.BoxFor(canvasWidth, canvasHeight);
        var reserve = offHand && HotbarLayer.OffHandAbove(canvasWidth, canvasHeight) ? HotbarLayer.OffHandReserve : 0;
        var block = new PixelBox(hotbar.X + reserve, hotbar.Y - Spacing - Height, hotbar.Width - reserve, Height);
        PixelBox? line = null;
        if (spanish is not null)
        {
            var widest = (int)Math.Ceiling(Math.Max(measure(spanish), measure(english ?? string.Empty)));
            var width = Math.Min(widest + (2 * LinePadding), canvasWidth - (2 * HudLayout.Margin));
            var top = reserve == 0 ? block.Y : HotbarLayer.OffHandBoxFor(canvasWidth, canvasHeight).Y;
            line = new PixelBox((canvasWidth - width) / 2, top - Spacing - LineHeight, width, LineHeight);
        }

        return new NeedsHudBoxes(block, line);
    }
}
