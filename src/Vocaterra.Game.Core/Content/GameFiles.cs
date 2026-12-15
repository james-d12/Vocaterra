namespace Vocaterra.Game.Core.Content;

/// <summary>
/// The game's host files: every path, relative to the bundle folder, that the game's loaders read (CL01). A file is named here once; a loader, a
/// validator or a test reads the constant, and <c>GameFilesTests</c> checks that each entry exists in the bundle and that every file of the
/// bundle's <c>game/</c> folder is covered. A folder entry ends with <c>/</c> and covers the JSON files inside it.
/// </summary>
public static class GameFiles
{
    /// <summary>The folder of the host files, in the bundle.</summary>
    public const string HostFolder = "game/";

    public const string Actions = "game/actions.json";
    public const string Biomes = "game/biomes.json";
    public const string Checks = "game/checks.json";
    public const string Controls = "game/controls.json";
    public const string Damage = "game/damage.json";
    public const string Day = "game/day.json";
    public const string Diary = "game/diary.json";
    public const string Equipment = "game/equipment.json";
    public const string HostEvents = "game/host-events.json";
    public const string Items = "game/items.json";
    public const string Land = "game/land.json";
    public const string Lessons = "game/lessons.json";
    public const string LessonsFolder = "game/lessons/";
    public const string Light = "game/light.json";
    public const string Needs = "game/needs.json";
    public const string Nouns = "game/nouns.json";
    public const string Npcs = "game/npcs.json";
    public const string NpcsFolder = "game/npcs/";
    public const string ObjectivesFolder = "game/objectives/";
    public const string Phrases = "game/phrases.json";
    public const string Procedures = "game/procedures.json";
    public const string ProceduresFolder = "game/procedures/";
    public const string Recipes = "game/recipes.json";
    public const string Scene = "game/scene.json";
    public const string Session = "game/session.json";
    public const string Stations = "game/stations.json";
    public const string Temperature = "game/temperature.json";
    public const string Tips = "game/tips.json";
    public const string Underground = "game/underground.json";
    public const string Weather = "game/weather.json";
    public const string Words = "game/words.json";
    public const string World = "game/world.json";
    public const string WorldOptions = "game/world-options.json";

    /// <summary>Every entry of the table, files and folders, in the order above.</summary>
    public static IReadOnlyList<string> All { get; } =
    [
        Actions, Biomes, Checks, Controls, Damage, Day, Diary, Equipment, HostEvents, Items, Land, Lessons, LessonsFolder, Light, Needs, Nouns,
        Npcs, NpcsFolder, ObjectivesFolder, Phrases, Procedures, ProceduresFolder, Recipes, Scene, Session, Stations, Temperature, Tips,
        Underground, Weather, Words, World, WorldOptions,
    ];
}
