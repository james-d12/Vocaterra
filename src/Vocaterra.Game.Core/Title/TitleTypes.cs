using Vocaterra.Game.Core.Worlds;

namespace Vocaterra.Game.Core.Title;

/// <summary>The pages of the title screen (Q01).</summary>
public enum TitlePage
{
    /// <summary>The game's name and New game, Load game, Settings and Quit.</summary>
    Main,

    /// <summary>The new world's name, seed and type, with Create.</summary>
    New,

    /// <summary>The worlds on disk, with Load and Delete.</summary>
    Load,

    /// <summary>The settings page (the Esc menu's, without its testing section).</summary>
    Settings,

    /// <summary>The question before a world is deleted.</summary>
    ConfirmDelete,
}

/// <summary>A button of the title screen a scripted run presses (<see cref="TitleScreen.Press"/>, <c>--title-do</c>, Q04).</summary>
public enum TitleAction
{
    /// <summary>The main page's New game.</summary>
    NewGame,

    /// <summary>The main page's Load game.</summary>
    LoadGame,

    /// <summary>The New page's Create.</summary>
    Create,

    /// <summary>The New page's Defaults.</summary>
    Defaults,

    /// <summary>The New page's world type row (it steps Streamed, Valley, Streamed).</summary>
    WorldType,

    /// <summary>The Load page's Load (the world chosen, <see cref="TitleScreen.SelectWorld"/>).</summary>
    Load,

    /// <summary>The Load page's Delete (it asks first).</summary>
    Delete,

    /// <summary>The confirmation's Delete.</summary>
    Confirm,

    /// <summary>The confirmation's Keep.</summary>
    Keep,

    /// <summary>The Back button of the New, Load and confirmation pages.</summary>
    Back,
}

/// <summary>The names of the title's buttons a scripted run presses (<c>--title-do</c>, Q04).</summary>
public static class TitleActions
{
    /// <summary>The names, as <c>--title-do</c> writes them.</summary>
    public static string Names => string.Join(", ", Words[..^1]) + " or " + Words[^1];

    private static readonly string[] Words = ["new", "load-game", "create", "type", "defaults", "load", "delete", "confirm", "keep", "back"];

    /// <summary>The prefix of a <see cref="Scripted.ScriptStepKind.Title"/> step's value that chooses a world of the Load list (<c>select:2</c>).</summary>
    public const string SelectPrefix = "select:";

    /// <summary>Reads a button's name.</summary>
    /// <param name="name">The name.</param>
    /// <param name="action">The button, when it is read.</param>
    public static bool TryParse(string name, out TitleAction action)
    {
        var found = (name ?? string.Empty).Trim().ToLowerInvariant() switch
        {
            "new" => TitleAction.NewGame,
            "load-game" => TitleAction.LoadGame,
            "create" => TitleAction.Create,
            "type" => TitleAction.WorldType,
            "defaults" => TitleAction.Defaults,
            "load" => TitleAction.Load,
            "delete" => TitleAction.Delete,
            "confirm" => TitleAction.Confirm,
            "keep" => TitleAction.Keep,
            "back" => TitleAction.Back,
            _ => (TitleAction?)null,
        };
        action = found.GetValueOrDefault();
        return found is not null;
    }

    /// <summary>Whether pressing the button makes the title choose a world (the world starts when it is pressed on the page that has one).</summary>
    /// <param name="action">The button.</param>
    public static bool StartsWorld(TitleAction action) => action is TitleAction.Create or TitleAction.Load;
}

/// <summary>
/// What a point of the title screen's pages is, in numbers the page and its layout agree on. Slots are per page; the negative ones are the same on every page that has them. The New page's slots
/// are in the order the keyboard walks them (<see cref="TitleScreen.NewOrder"/>): the terrain options' sliders (Q03, <see cref="Terrain"/>) come between <see cref="WorldType"/> and the Defaults, Create and Back buttons.
/// </summary>
public static class TitleSlot
{
    /// <summary>The Back button (any page that has one).</summary>
    public const int Back = -1;

    /// <summary>The Load page's Load button.</summary>
    public const int LoadAction = -2;

    /// <summary>The Load page's Delete button.</summary>
    public const int DeleteAction = -3;

    /// <summary>The main page's New game.</summary>
    public const int NewGame = 0;

    /// <summary>The main page's Load game.</summary>
    public const int LoadGame = 1;

    /// <summary>The main page's Settings.</summary>
    public const int Settings = 2;

    /// <summary>The main page's Quit.</summary>
    public const int Quit = 3;

    /// <summary>How many buttons the main page has.</summary>
    public const int MainCount = 4;

    /// <summary>The New page's world name field.</summary>
    public const int NameField = 0;

    /// <summary>The New page's seed field.</summary>
    public const int SeedField = 1;

    /// <summary>The New page's Random button (beside the seed).</summary>
    public const int RandomSeed = 2;

    /// <summary>The New page's world type.</summary>
    public const int WorldType = 3;

    /// <summary>The New page's Create button.</summary>
    public const int Create = 4;

    /// <summary>The New page's Back button as the keyboard reaches it.</summary>
    public const int NewBack = 5;

    /// <summary>The New page's Defaults button (Q03: it puts every terrain slider back to its default).</summary>
    public const int Defaults = 6;

    /// <summary>The New page's Your name field (Z02), the player's name: the first row the keyboard walks.</summary>
    public const int PlayerField = 7;

    /// <summary>The slot of the first terrain slider (Q03); the slider of row N is <c>TerrainFirst + N</c>.</summary>
    public const int TerrainFirst = 100;

    /// <summary>The slot of the terrain slider of a row of <c>game/world-options.json</c> (Q03).</summary>
    /// <param name="row">The row's place from 0.</param>
    public static int Terrain(int row) => TerrainFirst + row;

    /// <summary>Whether a slot is a terrain slider (Q03).</summary>
    /// <param name="slot">The slot.</param>
    public static bool IsTerrain(int slot) => slot >= TerrainFirst;

    /// <summary>The confirmation's Delete button.</summary>
    public const int ConfirmDelete = 0;

    /// <summary>The confirmation's Keep button.</summary>
    public const int ConfirmKeep = 1;
}

/// <summary>What the title screen asks of how its pages are drawn: how many worlds the Load page shows, and what is under a point.</summary>
public interface ITitleMetrics
{
    /// <summary>How many worlds the Load page shows at once.</summary>
    int LoadCapacity { get; }

    /// <summary>What is under a point of the canvas on this page (a <see cref="TitleSlot"/>, or a world's index on the Load page), or <see langword="null"/>.</summary>
    /// <param name="page">The page shown.</param>
    /// <param name="loadScroll">The first world shown on the Load page.</param>
    /// <param name="worldCount">How many worlds there are.</param>
    /// <param name="x">The canvas x.</param>
    /// <param name="y">The canvas y.</param>
    int? SlotAt(TitlePage page, int loadScroll, int worldCount, int x, int y);

    /// <summary>How many terrain sliders the New page shows at once when it has <paramref name="rowCount"/> (the rest scroll, Q03).</summary>
    /// <param name="rowCount">How many terrain options there are.</param>
    int TerrainCapacity(int rowCount);

    /// <summary>Which terrain option's row is under a point of the New page, or <see langword="null"/> (Q03).</summary>
    /// <param name="rowCount">How many terrain options there are.</param>
    /// <param name="terrainScroll">The first option shown.</param>
    /// <param name="x">The canvas x.</param>
    /// <param name="y">The canvas y.</param>
    int? TerrainRowAt(int rowCount, int terrainScroll, int x, int y);

    /// <summary>Whether a point's x is on the track of a terrain option's slider (Q03).</summary>
    /// <param name="rowCount">How many terrain options there are.</param>
    /// <param name="terrainScroll">The first option shown.</param>
    /// <param name="row">The option's place from 0.</param>
    /// <param name="x">The canvas x.</param>
    bool OnTerrainTrack(int rowCount, int terrainScroll, int row, int x);

    /// <summary>How far along a terrain slider's track a point's x is, 0 to 1 (Q03).</summary>
    /// <param name="rowCount">How many terrain options there are.</param>
    /// <param name="terrainScroll">The first option shown.</param>
    /// <param name="row">The option's place from 0.</param>
    /// <param name="x">The canvas x.</param>
    double TerrainFraction(int rowCount, int terrainScroll, int row, int x);
}

/// <summary>What the player chose on the title screen.</summary>
public enum TitleChoiceKind
{
    /// <summary>Close the game.</summary>
    Quit,

    /// <summary>Start a world that has just been made.</summary>
    NewWorld,

    /// <summary>Load a world.</summary>
    LoadWorld,
}

/// <summary>The title screen's choice: Quit, or a world to start (new or loaded).</summary>
/// <param name="Kind">What was chosen.</param>
/// <param name="World">The world, for <see cref="TitleChoiceKind.NewWorld"/> and <see cref="TitleChoiceKind.LoadWorld"/>.</param>
public sealed record TitleChoice(TitleChoiceKind Kind, WorldEntry? World = null);

/// <summary>A line the title screen shows under a page: a locale key (<c>ui.&lt;key&gt;</c>) and the values its text names.</summary>
/// <param name="Key">The locale key without its <c>ui.</c>.</param>
/// <param name="Name">The world's name the text names (the <c>{name}</c> value), or empty.</param>
/// <param name="Detail">The detail the text names (the <c>{why}</c> value, an error's words), or empty.</param>
public sealed record TitleNotice(string Key, string Name = "", string Detail = "");

/// <summary>The title's text keys that name a name problem, so the page can say why a name is refused.</summary>
public static class TitleText
{
    /// <summary>The locale key (without <c>ui.</c>) that says why a name is refused.</summary>
    /// <param name="problem">The problem.</param>
    public static string KeyOf(NameProblem problem) => problem switch
    {
        NameProblem.Empty => "titleNameEmpty",
        NameProblem.TooLong => "titleNameLong",
        NameProblem.Taken => "titleNameTaken",
        _ => string.Empty,
    };

    /// <summary>Every <c>ui.</c> key of the title screen, so the locale check holds a locale to each.</summary>
    public static IReadOnlyList<string> UiKeys { get; } =
    [
        "titleName", "titleMaking", "titleDefaultName", "titleNew", "titleLoad", "titleSettings", "titleQuit", "titleHint", "titleNewHint", "titleLoadHint", "titleConfirmHint",
        "titleNewHeading", "titleLoadHeading", "titleDeleteHeading", "titleNameLabel", "titleSeedLabel", "titleSeedRandom", "titleSeedBlank", "titleTypeLabel",
        "titleTypeStreamed", "titleTypeValley", "titleTerrainHeading", "titleTerrainIntro", "titleTerrainDefaults", "titleTerrainDefaultIs", "titleTerrainDefaultTerrain", "titleTerrainValleyNote", "titleCreate", "titleLoadButton", "titleDeleteButton", "titleKeepButton", "titleConfirmDelete", "titleNoWorlds", "titleNoSave",
        "titlePlayerLabel", "titlePlayerEmpty", "titlePlayerLong", "titlePlayerInvalid", "titlePlayerHint", "titleNameEmpty", "titleNameLong", "titleNameTaken", "titleCannotLoad", "titleLoadFailed", "titleDeleted", "titleDeleteFailed", "titleCreateFailed", "titleWorldLine",
    ];
}
