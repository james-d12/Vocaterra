using Vocaterra.Game.Core.Items;

namespace Vocaterra.Game.Core.Input;

/// <summary>Using the diary item (DY01): selected and right-clicked with the mouse captured, it opens the diary as its key does. The item is not placeable, so the press places nothing.</summary>
public static class DiaryItemUse
{
    /// <summary>Whether this frame's right click uses the diary item.</summary>
    /// <param name="input">The frame's input.</param>
    /// <param name="captured">Whether the mouse is captured (the world has the input).</param>
    /// <param name="diaryOpen">Whether the diary is already open.</param>
    /// <param name="selected">The hotbar's selected stack.</param>
    public static bool Applies(IInputFrame input, bool captured, bool diaryOpen, ItemStack selected) =>
        captured && input.RightClicked && !diaryOpen && selected is { Item: ItemId.Diary, Count: > 0 };
}
