using System.Globalization;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Vocaterra.Game.Core.Input;
using Vocaterra.Game.Core.Language.Lessons;
using Vocaterra.Game.Core.Session;
using Vocaterra.Game.Diagnostics;
using Vocaterra.Game.Graphics;
using Vocaterra.Game.Startup;
using Vocaterra.Game.UI.Common;
using Vocaterra.Game.UI.Menu;

namespace Vocaterra.Game.Flow;

/// <summary>The standalone lesson picker. Rebuild the session on every start so purchases, jobs and learner history never leak between runs.</summary>
internal sealed class LessonQa(GameSetup setup)
{
    private const int Top = 82;
    private const int Row = 26;
    private int _lesson;
    private int _step;
    private string? _error;

    private IReadOnlyList<LessonDefinition> Book => setup.Data.Lessons.Lessons;
    private LessonDefinition Lesson => Book[_lesson];

    public string Selection => $"{Lesson.Id} / {Lesson.Steps[_step].Id}";

    private static int Capacity(int height) => Math.Max(1, (height - Top - 82) / Row);
    private int First(int count) => Math.Clamp(_lesson - (count / 2), 0, Math.Max(0, Book.Count - count));
    private static Rectangle StartButton(int width, int height) => new(width - 165, height - 65, 141, 38);

    public bool Choose(IInputFrame input, int width, int height)
    {
        var previous = _lesson;
        var count = Capacity(height);
        var row = (input.PointerY - Top) / Row;
        if (input.LeftClicked && input.PointerY >= Top && row < count && row + First(count) < Book.Count
            && input.PointerX >= 24 && input.PointerX < width - 24)
        {
            _lesson = First(count) + row;
        }
        else
        {
            var move = input.Pressed(GameKey.Up) ? -1 : input.Pressed(GameKey.Down) ? 1 : -Math.Sign(input.Wheel);
            _lesson = Math.Clamp(_lesson + move, 0, Book.Count - 1);
        }

        if (_lesson != previous)
        {
            _step = 0;
            _error = null;
        }

        var delta = input.Pressed(GameKey.Left) ? -1 : input.Pressed(GameKey.Right) ? 1 : 0;
        _step = input.Pressed(GameKey.End) ? Lesson.Steps.Count - 1 : input.Pressed(GameKey.Home) ? 0
            : Math.Clamp(_step + delta, 0, Lesson.Steps.Count - 1);
        return input.Pressed(GameKey.Enter) || (input.LeftClicked && StartButton(width, height).Contains(input.PointerX, input.PointerY));
    }

    public StartedWorld? Build(LaunchOptions options)
    {
        var directory = Directory.CreateTempSubdirectory("vocaterra-lesson-qa-").FullName;
        var launch = options with
        {
            SessionDir = directory,
            SavePath = Path.Combine(directory, "qa.save.json"),
            NoAutosave = true,
            MicCheck = MicCheckMode.Skip,
            World = options.WorldGiven ? options.World : WorldChoice.Valley,
        };
        _error = null;
        Console.WriteLine($"Lesson QA · {Selection} · {directory}");
        var world = WorldStart.Build(launch, setup, null, MonotonicClock.Milliseconds(), out _);
        if (world is null)
        {
            _error = setup.Data.Locale.Ui("qaError");
            return null;
        }

        SessionSkip.ToLesson(world.Session, Lesson.Id, _step);
        return world;
    }

    public void Draw(SpriteBatch batch, Texture2D pixel, FontProvider fonts, int width, int height)
    {
        var ui = setup.Data.Locale;
        var font = fonts.Get(FontProvider.NativeSize);
        var gold = MenuPainter.Gold;
        var muted = new Color(168, 190, 205);
        void Label(string text, int x, int y, int space, Color colour) =>
            DrawHelpers.Text(batch, font, DrawHelpers.Fit(font, text, space), new Vector2(x, y), colour);

        DrawHelpers.Fill(batch, pixel, new Rectangle(0, 0, width, height), new Color(14, 23, 37));
        DrawHelpers.Text(batch, fonts.Get(28), ui.Ui("qaTitle"), new Vector2(28, 12), gold);
        Label(ui.Ui("qaKeys"), 182, 22, width - 204, muted);
        Label(ui.Ui("qaChoose"), 30, 55, width - 60, muted);
        var count = Capacity(height);
        var first = First(count);
        var teacher = width * 55 / 100;
        for (var i = first; i < Book.Count && i < first + count; i++)
        {
            var y = Top + ((i - first) * Row);
            if (i == _lesson)
            {
                DrawHelpers.RoundedFill(batch, pixel, new Rectangle(24, y, width - 48, Row), 5, new Color(44, 73, 88));
            }

            var lesson = Book[i];
            var colour = i == _lesson ? gold : Color.White;
            Label($"{i + 1:00}    {lesson.ShortTitle}", 32, y + 3, teacher - 40, colour);
            Label(setup.Data.Npcs.CalledOf(lesson.Npc), teacher, y + 3, width - teacher - 143, colour);
            Label(ui.Ui("qaCount", ("n", lesson.Steps.Count.ToString(CultureInfo.InvariantCulture))), width - 119, y + 3, 94, muted);
        }

        var start = StartButton(width, height);
        DrawHelpers.RoundedFill(batch, pixel, start, 5, gold);
        Label(ui.Ui("qaStart"), start.X + 16, start.Y + 9, start.Width - 20, new Color(16, 25, 32));
        Label(_error ?? ui.Ui("qaStep", ("n", (_step + 1).ToString(CultureInfo.InvariantCulture)), ("total", Lesson.Steps.Count.ToString(CultureInfo.InvariantCulture)), ("selection", Selection)), 30, start.Y - 4, start.X - 40, gold);
        Label(ui.Ui("qaStepKeys"), 30, start.Y + 20, start.X - 40, muted);
    }
}
