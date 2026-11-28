namespace Vocaterra.Game.Core.Input;

/// <summary>
/// A frame of input with the mouse taken away (Q04): the keys are the frame's, but the pointer stands far outside the canvas, no button is down and the wheel does not turn. A scripted run reads the title through it, so where the
/// real pointer happens to stand on the machine never chooses a row: the same command gives the same picture.
/// </summary>
/// <param name="inner">The frame whose keys are used.</param>
public sealed class NoPointerInput(IInputFrame inner) : IInputFrame
{
    /// <summary>Where the pointer stands: outside every canvas.</summary>
    public const int Away = -10_000;

    /// <inheritdoc />
    public bool Shift => inner.Shift;

    /// <inheritdoc />
    public bool Ctrl => inner.Ctrl;

    /// <inheritdoc />
    public bool LeftDown => false;

    /// <inheritdoc />
    public bool RightDown => false;

    /// <inheritdoc />
    public bool LeftClicked => false;

    /// <inheritdoc />
    public bool RightClicked => false;

    /// <inheritdoc />
    public int Wheel => 0;

    /// <inheritdoc />
    public int PointerX => Away;

    /// <inheritdoc />
    public int PointerY => Away;

    /// <inheritdoc />
    public bool Down(GameKey key) => inner.Down(key);

    /// <inheritdoc />
    public bool Pressed(GameKey key) => inner.Pressed(key);
}
