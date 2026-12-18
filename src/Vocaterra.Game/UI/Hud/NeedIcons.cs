using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Vocaterra.Game.UI.Hud;

/// <summary>Survival sprites on a ten-pixel grid. Each design shares the same outline, light and shade palette.</summary>
internal static class NeedIcons
{
    internal const int Size = 20;
    private const int Scale = 2;

    internal static readonly string[] Heart =
    [
        "..........", ".###..###.", "#+++#++++#", "#+**+++++#", "#+*oooooo#",
        "#oooooood#", ".#oooood#.", "..#oood#..", "...#od#...", "....##....",
    ];

    internal static readonly string[] Armour =
    [
        ".###..###.", "#+oo##oo+#", "#*+oooo++#", "#++oooooo#", "#dooooooo#",
        "##+ooood##", "..#oood#..", "..#oood#..", "..#dddd#..", "..######..",
    ];

    internal static readonly string[] Food =
    [
        "..####....", ".#++oo#...", "#+**ooo#..", "#+*oooo#..", "#oooood#..",
        ".#ooodd#..", "..###dd##.", ".....##**#", "......#*+#", ".......##.",
    ];

    internal static readonly string[] Water =
    [
        "....##....", "....#+#...", "...#+o#...", "...#+oo#..", "..#+ooo#..",
        ".#+*oooo#.", ".#**oood#.", ".#+ooodd#.", "..#oddd#..", "...####...",
    ];

    internal static readonly string[] Moon =
    [
        "...####...", "..#++#..*.", ".#+*#..***", "#+*o#...*.", "#+oo#.....",
        "#+ooo#..##", "#ooooo##+#", ".#ooooood#", "..#odddd#.", "...#####..",
    ];

    internal static readonly string[] Thermometer =
    [
        "...####...", "...#**#...", "...#*d#...", "...#*o#...", "...#*o#...",
        "..#*oo*#..", ".#*+ooo*#.", ".#*oood*#.", "..#*dd*#..", "...####...",
    ];

    internal static readonly string[] Bolt =
    [
        "....#####.", "...#+++d#.", "...#+od#..", "..#+oo###.", "..#ooooo#.",
        ".###ood#..", "...#od#...", "..#od#....", "..#d#.....", "..##......",
    ];

    internal static void Draw(SpriteBatch batch, Texture2D pixel, string[] sprite, int x, int y, Color colour, int halves = 2)
    {
        var light = Color.Lerp(colour, Color.White, 0.35f);
        var shade = Color.Lerp(colour, Color.Black, 0.38f);
        for (var row = 0; row < sprite.Length; row++)
        {
            var line = sprite[row];
            for (var i = 0; i < line.Length;)
            {
                var start = i;
                var symbol = line[i++];
                var filled = start * Scale < halves * (Size / 2);
                while (i < line.Length && line[i] == symbol && (halves != 1 || i != line.Length / 2))
                {
                    i++;
                }

                if (symbol == '.')
                {
                    continue;
                }

                var ink = symbol switch
                {
                    '#' => new Color(21, 16, 26),
                    _ when !filled => symbol == '+' ? new Color(85, 79, 89) : new Color(51, 46, 57),
                    '*' => Color.White,
                    '+' => light,
                    'd' => shade,
                    _ => colour,
                };
                batch.Draw(pixel, new Rectangle(x + (start * Scale), y + (row * Scale), (i - start) * Scale, Scale), ink);
            }
        }
    }
}
