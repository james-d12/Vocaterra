using Vocaterra.Game.Core.Input;
using Vocaterra.Game.Core.Items.Creative;
using Vocaterra.Game.Core.Language.Words;
using Vocaterra.Game.Core.Mathematics;
using Vocaterra.Game.Core.Save;
using Vocaterra.Game.Core.Simulation;
using Vocaterra.Game.Core.Sound;
using Vocaterra.Game.Core.Tests.TestSupport;

namespace Vocaterra.Game.Core.Tests.Items.Creative;

/// <summary>J01: the craft-anything screen: it opens only with the cheat on and no other panel open, typing goes into the search box (G included), Esc and an empty-box G close it, it teaches nothing, and a click queues a give.</summary>
public sealed class CreativePanelTests
{
    private sealed class Rig
    {
        public bool Cheat { get; set; } = true;

        public bool OtherOpen { get; set; }

        public bool Room { get; set; } = true;

        public int? Cell { get; set; }

        public CreativeScreen Screen { get; } = new(new CreativeCatalogue(TestGame.Nouns.Items, TestGame.Nouns, TestGame.Locale.NounSupport));

        public CreativePanel Panel { get; }

        public OpenKeySwallow Swallow { get; } = new();

        public Rig()
        {
            var sound = new SoundFrontend(new SoundMixer(new NullSoundOutput(), new SoundVolumes(), new PresentationRng(1)), new SoundEventMapper());
            Panel = new CreativePanel(Screen, sound, () => Cheat, () => OtherOpen, _ => Room, (_, _) => Cell, static () => (10, 4), Swallow);
        }

        // Opens the screen and lets the two frames pass in which the platform may still type the key that opened it.
        public void OpenAndSettle()
        {
            Assert.True(Panel.Open());
            Swallow.Tick();
            Swallow.Tick();
        }

        public void TypeAndStep(string text, params GameKey[] pressed)
        {
            foreach (var c in text)
            {
                Panel.Type(c);
            }

            Panel.HandleInput(TestInputFrame.Pressing(pressed));
        }
    }

    [Fact]
    public void Given_TheCheatOff_When_ItIsOpened_Then_ItStaysClosed()
    {
        var rig = new Rig { Cheat = false };

        Assert.False(rig.Panel.Open());
        Assert.False(rig.Panel.IsOpen);
    }

    [Fact]
    public void Given_AnotherPanelOpen_When_ItIsOpened_Then_ItStaysClosed()
    {
        var rig = new Rig { OtherOpen = true };

        Assert.False(rig.Panel.Open());
        Assert.False(rig.Panel.IsOpen);
    }

    [Fact]
    public void Given_TheCheatOn_When_ItIsOpened_Then_ItFreesTheMouseAndTheBoxIsEmptyEachTime()
    {
        var rig = new Rig();
        Assert.True(rig.Panel.Open());
        Assert.True(rig.Panel.FreesMouse);
        rig.TypeAndStep("pan");
        Assert.Equal("pan", rig.Screen.Query.Text);

        rig.Panel.Close();
        rig.OpenAndSettle();

        Assert.Equal(string.Empty, rig.Screen.Query.Text);
        Assert.Equal(rig.Screen.Catalogue.All.Count, rig.Screen.Matches.Count);
    }

    [Fact]
    public void Given_TheScreenOpen_When_GIsTypedIntoABoxWithText_Then_ItIsAGAndTheScreenStaysOpen()
    {
        var rig = new Rig();
        rig.OpenAndSettle();
        rig.TypeAndStep("p");

        rig.TypeAndStep("g", GameKey.G);

        Assert.Equal("pg", rig.Screen.Query.Text);
        Assert.True(rig.Panel.IsOpen);
    }

    [Fact]
    public void Given_AnyLetter_When_TypedWhileOpen_Then_ItGoesIntoTheBoxAndNoBindingSeesIt()
    {
        var rig = new Rig();
        rig.OpenAndSettle();

        rig.TypeAndStep("wasd", GameKey.W, GameKey.A, GameKey.S, GameKey.D);

        Assert.Equal("wasd", rig.Screen.Query.Text);
        Assert.True(rig.Panel.IsOpen);
    }

    [Fact]
    public void Given_AnEmptyBox_When_GIsPressed_Then_TheScreenCloses()
    {
        var rig = new Rig();
        rig.OpenAndSettle();

        rig.TypeAndStep("g", GameKey.G); // the platform types the g of the key too

        Assert.False(rig.Panel.IsOpen);
    }

    [Fact]
    public void Given_AnEmptyBox_When_ShiftGIsPressed_Then_ItTypesAGAndStaysOpen()
    {
        var rig = new Rig();
        rig.OpenAndSettle();
        rig.Panel.Type('G');

        rig.Panel.HandleInput(new TestInputFrame { Keys = new HashSet<GameKey> { GameKey.G, GameKey.LeftShift } });

        Assert.True(rig.Panel.IsOpen);
        Assert.Equal("G", rig.Screen.Query.Text);
    }

    [Fact]
    public void Given_TheScreenOpen_When_EscIsPressed_Then_ItClosesWhateverTheBoxHolds()
    {
        var rig = new Rig();
        rig.OpenAndSettle();
        rig.TypeAndStep("antorcha");

        rig.Panel.HandleInput(TestInputFrame.Pressing(GameKey.Escape));

        Assert.False(rig.Panel.IsOpen);
    }

    [Fact]
    public void Given_TheKeyThatOpenedIt_When_ItsLetterIsTypedAtOnce_Then_TheBoxStaysEmpty()
    {
        var rig = new Rig();
        rig.Panel.Open();

        rig.Panel.Type('g'); // the platform's text event for the G that opened the screen
        rig.Panel.HandleInput(TestInputFrame.Holding());

        Assert.Equal(string.Empty, rig.Screen.Query.Text);
    }

    [Fact]
    public void Given_Typing_When_BackspaceIsPressed_Then_TheLastLetterGoesAndTheMatchesFollow()
    {
        var rig = new Rig();
        rig.OpenAndSettle();
        rig.TypeAndStep("zzzq");
        Assert.Empty(rig.Screen.Matches);

        rig.Panel.HandleInput(TestInputFrame.Pressing(GameKey.Back));
        Assert.Equal("zzz", rig.Screen.Query.Text);
        rig.Screen.Query.Clear();
        rig.TypeAndStep("pan");
        Assert.Equal(["bread", "trousers"], rig.Screen.Matches.Select(static i => i.Definition.Name));
    }

    [Fact]
    public void Given_ARecordOfWords_When_TheScreenIsOpenedAndTyped_Then_NoWordIsMarkedRead()
    {
        var session = RouteScene.NewSession(TestGame.Bundle, TestGame.Nouns, CreditRules.FullTyped);
        var before = session.Words.RecordOf("antorcha");
        var rig = new Rig();

        rig.OpenAndSettle();
        rig.TypeAndStep("antorcha");

        var after = session.Words.RecordOf("antorcha");
        Assert.Equal(before, after); // the record of the word is the same: not heard, not read, not used
    }

    [Fact]
    public void Given_ACell_When_ItIsClicked_Then_OneIsQueuedAndWithShiftAStack()
    {
        var rig = new Rig();
        rig.OpenAndSettle();
        rig.Cell = 1; // the torch in the catalogue's second place
        var item = rig.Screen.Matches[1].Definition;
        var commands = new List<VoxelCommand>();

        rig.Panel.Click(new TestInputFrame { LeftDown = true });
        rig.Panel.Click(new TestInputFrame { LeftDown = true, Keys = new HashSet<GameKey> { GameKey.LeftShift } });
        rig.Panel.TakeGives(commands);

        Assert.Equal([VoxelCommand.Give(item.Id, 1), VoxelCommand.Give(item.Id, item.MaxStack)], commands);
        rig.Panel.TakeGives(commands);
        Assert.Equal(2, commands.Count);
    }

    [Fact]
    public void Given_NoCellOrTheCheatOff_When_Clicked_Then_NothingIsQueued()
    {
        var rig = new Rig();
        rig.OpenAndSettle();
        var commands = new List<VoxelCommand>();

        rig.Cell = null;
        rig.Panel.Click(new TestInputFrame { LeftDown = true });
        rig.Cell = 0;
        rig.Cheat = false;
        rig.Panel.Click(new TestInputFrame { LeftDown = true });
        rig.Panel.TakeGives(commands);

        Assert.Empty(commands);
    }

    [Fact]
    public void Given_ScrollKeys_When_Pressed_Then_TheGridScrollsInsideItsRange()
    {
        var rig = new Rig();
        rig.OpenAndSettle();

        rig.Panel.HandleInput(TestInputFrame.Pressing(GameKey.PageDown));
        Assert.Equal(4, rig.Screen.Scroll);
        rig.Panel.HandleInput(new TestInputFrame { Wheel = -1200 });
        Assert.Equal(10, rig.Screen.Scroll);
        rig.Panel.HandleInput(new TestInputFrame { Wheel = 2400 });
        Assert.Equal(0, rig.Screen.Scroll);
    }
}
