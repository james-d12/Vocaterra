using Microsoft.Xna.Framework.Input;
using Vocaterra.Game.Flow;
using Vocaterra.Game.Input;
using Vocaterra.Game.Startup;

namespace Vocaterra.Game.Tests.Startup;

public sealed class LessonQaOptionsTests
{
    [Fact]
    public void QaOpensThePickerAndCannotLoadOrReplaceAPlayersWorld()
    {
        Assert.True(LaunchOptions.TryParse(["--lesson-qa"], out var options, out var error), error);
        Assert.True(options.LessonQa);
        Assert.True(options.ShowsTitle);
        Assert.False(LaunchOptions.TryParse(["--lesson-qa", "--load", "world.json"], out _, out _));
        Assert.False(LaunchOptions.TryParse(["--lesson-qa", "--save", "world.json"], out _, out _));
        Assert.False(LaunchOptions.TryParse(["--lesson-qa", "--playtest"], out _, out _));
        Assert.False(LaunchOptions.TryParse(["--lesson-qa", "--skip-to-session", "2"], out _, out _));
    }

    [Fact]
    public void RestartFromThePickerReopensTheSelectedQuestionInANewWorld()
    {
        Assert.True(LaunchOptions.TryParse(["--lesson-qa", "--seed", "42", "--mute", "--no-speech"], out var options, out var error), error);
        var setup = GameSetup.Load(options, out error);
        Assert.NotNull(setup);
        var picker = new LessonQa(setup);
        bool Press(Keys key) => picker.Choose(new InputSnapshot(new KeyboardState(key), default, default, false, false, 0), 1200, 720);
        Assert.False(Press(Keys.Down));
        Assert.False(Press(Keys.End));
        Assert.Equal("first-class / q7-recap", picker.Selection);
        Assert.True(Press(Keys.Enter));

        string? previous = null;
        for (var attempt = 0; attempt < 2; attempt++)
        {
            var world = picker.Build(options);
            Assert.NotNull(world);
            using var voice = world.Voice;
            using var session = world.Session;
            Assert.True(world.Options.NoAutosave);
            Assert.NotNull(world.Options.SessionDir);
            Assert.NotEqual(previous, world.Options.SessionDir);
            previous = world.Options.SessionDir;
            Assert.Equal(previous, Path.GetDirectoryName(world.Options.SavePath));
            Directory.Delete(previous);
            _ = session.OpenTalk(session.Lessons.CurrentNpc!, teachKeyWords: true);
            Assert.Equal(1, session.Lessons.View?.CheckNumber);
            Assert.True(session.Lessons.Pick(session.Lessons.CurrentCheck!.Correct));
            Assert.True(session.Lessons.Continue());
            Assert.Equal(2, session.Lessons.View?.CheckNumber);
        }

        Assert.False(Press(Keys.Home));
        Assert.False(Press(Keys.Right));
        Assert.Equal($"first-class / {setup.Data.Lessons.Lessons[1].Steps[1].Id}", picker.Selection);
    }
}
