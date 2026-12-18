using Vocaterra.Game.UI.Common;

namespace Vocaterra.Game.UI.Dialogue;

/// <summary>Shared bounds for the speech bubble and playtest overlay.</summary>
public static class ConversationLayout
{
    /// <summary>Clearance around the bubble.</summary>
    public const int Gap = 8;

    /// <summary>Top of the available area in playtest mode.</summary>
    public static int BubbleTop => FacilitatorLabel(0).Bottom + Gap;

    /// <summary>Bounds of the playtest label.</summary>
    public static PixelBox FacilitatorLabel(int textWidth) => new(12, 12, textWidth + 16, 24);

    /// <summary>Whether two rectangles share any pixels.</summary>
    public static bool Overlaps(PixelBox a, PixelBox b) => a.X < b.Right && b.X < a.Right && a.Y < b.Bottom && b.Y < a.Bottom;
}
