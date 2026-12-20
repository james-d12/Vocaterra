using System.Globalization;
using Vocaterra.Game.Core.Language.Book;
using Vocaterra.Game.Core.Language.Checks;
using Vocaterra.Game.Core.Language.Words;
using Vocaterra.Game.Core.Menu;
using Vocaterra.Game.Core.Needs;
using Vocaterra.Game.Core.Reporting;
using Vocaterra.Game.Core.Save;
using Vocaterra.Game.Core.Scripted;
using Vocaterra.Game.Core.Simulation;
using Vocaterra.Game.Core.Temperature;
using Vocaterra.Game.Core.Title;
using Vocaterra.Game.Core.Water;
using Vocaterra.Game.Graphics;
using Vocaterra.Game.Graphics.Far;

namespace Vocaterra.Game.Startup;

public sealed partial record LaunchOptions
{
    /// <summary>Parses the arguments. On failure <paramref name="error"/> says why (or is empty for <c>--help</c>) and the options are defaults.</summary>
    public static bool TryParse(IReadOnlyList<string> args, out LaunchOptions options, out string error)
    {
        ArgumentNullException.ThrowIfNull(args);
        var result = new LaunchOptions();
        options = result;
        string? screenshot = null;
        var framesGiven = false;
        var says = new List<string>();
        var steps = new List<VoxelStep>();
        var script = new List<ScriptStep>();
        string? beacon = null;
        CheckKind? check = null;
        var journal = false;
        var journalPhrases = false;
        BookPage? bookPage = null;
        string? bookVerb = null;
        var bookDetailLines = 0;
        int? windowWidth = null;
        int? windowHeight = null;
        int? textScale = null;
        var inventory = false;
        var diary = false;
        var diaryEntries = false;
        var crafting = false;
        var greyscale = false;
        var micCheck = MicCheckMode.Auto;
        var playtest = false;
        var dev = false;
        var streamStats = false;
        var noSettle = false;
        var lodging = false;
        var strictSave = false;
        for (var i = 0; i < args.Count; i++)
        {
            var arg = args[i];
            if (arg is "--help" or "-h")
            {
                error = string.Empty;
                return false;
            }

            if (arg is "--craft-anything-open")
            {
                var query = i + 1 < args.Count && !args[i + 1].StartsWith("--", StringComparison.Ordinal) ? args[++i] : null; // the query is optional
                result = result with { ShowCraftAnything = true, CraftAnythingQuery = query };
                continue;
            }

            if (arg is "--journal" or "--journal-phrases" or "--book" or "--diary" or "--diary-entries" or "--inventory" or "--crafting" or "--settings" or "--menu" or "--controls" or "--no-speech" or "--mute" or "--no-sounds" or "--voxel" or "--greyscale" or "--strict-save" or "--leave" or "--expand" or "--mic-check" or "--no-mic-check"
                    or "--playtest" or "--dev" or "--no-autosave" or "--tips" or "--third-person" or "--dusk" or "--lesson-next" or "--lesson-skip" or "--lesson-help" or "--sleep" or "--drink" or "--take-belongings" or "--relaxed-needs" or "--proc-help" or "--lodging" or "--stream-stats" or "--no-settle" or "--gl-shaders" or "--sun-follows-hour" or "--climate-colours" or "--water-shader" or "--height-fog" or "--far-light" or "--title" or "--lesson-qa" or "--no-title" or "--main-menu")
            {
                switch (arg)
                {
                    case "--main-menu":
                        script.Add(new ScriptStep(ScriptStepKind.MainMenu)); // Q04: the Esc menu's Main menu row
                        break;
                    case "--title":
                        result = result with { Title = true };
                        break;
                    case "--lesson-qa":
                        result = result with { LessonQa = true };
                        break;
                    case "--no-title":
                        result = result with { NoTitle = true };
                        break;
                    case "--leave":
                        script.Add(new ScriptStep(ScriptStepKind.Leave));
                        break;
                    case "--expand":
                        script.Add(new ScriptStep(ScriptStepKind.Expand)); // U02: the older lines show (the expand key)
                        break;
                    case "--sleep":
                        script.Add(new ScriptStep(ScriptStepKind.Sleep));
                        break;
                    case "--proc-help":
                        script.Add(new ScriptStep(ScriptStepKind.ProcHelp)); // W07: H at the open station
                        break;
                    case "--drink":
                        script.Add(new ScriptStep(ScriptStepKind.Drink));
                        break;
                    case "--take-belongings":
                        script.Add(new ScriptStep(ScriptStepKind.TakeBelongings));
                        break;
                    case "--settings":
                        result = result with { ShowMenu = MenuPage.Settings };
                        break;
                    case "--menu":
                        result = result with { ShowMenu = MenuPage.Main };
                        break;
                    case "--controls":
                        result = result with { ShowMenu = MenuPage.Controls };
                        break;
                    case "--relaxed-needs":
                        result = result with { RelaxedNeeds = true };
                        break;
                    case "--tips":
                        result = result with { Tips = true };
                        break;
                    case "--third-person":
                        result = result with { ThirdPerson = true };
                        break;
                    case "--dusk":
                        result = result with { Dusk = true };
                        break;
                    case "--lesson-next":
                        script.Add(new ScriptStep(ScriptStepKind.LessonContinue));
                        break;
                    case "--lesson-skip":
                        script.Add(new ScriptStep(ScriptStepKind.LessonSkip));
                        break;
                    case "--lesson-help":
                        script.Add(new ScriptStep(ScriptStepKind.LessonHelp));
                        break;
                    case "--mute":
                        result = result with { Muted = true };
                        break;
                    case "--no-sounds":
                        result = result with { NoSounds = true };
                        break;
                    case "--mic-check":
                        micCheck = MicCheckMode.Force;
                        break;
                    case "--no-mic-check":
                        micCheck = MicCheckMode.Skip;
                        break;
                    case "--journal":
                    case "--book":
                        journal = true;
                        break;
                    case "--journal-phrases":
                        journal = true;
                        journalPhrases = true;
                        break;
                    case "--diary":
                        diary = true; // DY01: the diary opens once the steps are done, for a screenshot
                        break;
                    case "--diary-entries":
                        diary = true;
                        diaryEntries = true; // DY05: the diary opens on the Entries tab
                        break;
                    case "--inventory":
                        inventory = true;
                        break;
                    case "--crafting":
                        crafting = true;
                        break;
                    case "--no-speech":
                        result = result with { NoSpeech = true };
                        break;
                    case "--greyscale":
                        greyscale = true;
                        break;
                    case "--lodging":
                        lodging = true;
                        break;
                    case "--dev":
                        dev = true;
                        break;
                    case "--stream-stats":
                        streamStats = true;
                        break;
                    case "--no-settle":
                        noSettle = true;
                        break;
                    case "--gl-shaders":
                        // Older launch scripts can still explicitly request the current renderer.
                        if (i + 1 < args.Count && args[i + 1] == "off")
                        {
                            error = "--gl-shaders off is no longer supported. Terrain requires OpenGL 3.3.";
                            return false;
                        }

                        if (i + 1 < args.Count && args[i + 1] == "on")
                        {
                            i++;
                        }

                        break;
                    case "--sun-follows-hour" or "--climate-colours" or "--water-shader" or "--height-fog" or "--far-light":
                        {
                            var on = true;
                            if (i + 1 < args.Count && args[i + 1] is "on" or "off")
                            {
                                on = args[++i] == "on"; // the value is optional: a bare flag is on
                            }

                            result = arg switch
                            {
                                "--sun-follows-hour" => result with { SunFollowsHour = on },
                                "--climate-colours" => result with { ClimateColours = on },
                                "--water-shader" => result with { WaterShader = on },
                                "--height-fog" => result with { HeightFog = on },
                                _ => result with { FarLight = on },
                            };
                            break;
                        }

                    case "--playtest":
                        playtest = true;
                        break;
                    case "--strict-save":
                        strictSave = true;
                        break;
                    case "--no-autosave":
                        result = result with { NoAutosave = true };
                        break;
                    default:
                        break; // --voxel: accepted for old scripts, the 3D world is the only one
                }

                continue;
            }

            if (arg == "--need")
            {
                // A script step (N04, a test aid): sets a need where the script stands, so one run can pass a drive's stages (--set-need is a launch value).
                if (i + 2 >= args.Count || !Enum.TryParse<NeedMeter>(args[i + 1], ignoreCase: true, out _) || char.IsDigit(args[i + 1][0])
                    || !double.TryParse(args[i + 2], NumberStyles.Float, CultureInfo.InvariantCulture, out var stepValue) || !double.IsFinite(stepValue) || stepValue < 0 || stepValue > 100)
                {
                    error = "--need needs a need (hunger, thirst, sleep, health or stamina) and a value from 0 to 100.";
                    return false;
                }

                script.Add(new ScriptStep(ScriptStepKind.SetNeed, Value: $"{args[i + 1]} {args[i + 2]}"));
                i += 2;
                continue;
            }

            if (arg == "--set-need")
            {
                if (i + 2 >= args.Count)
                {
                    error = "--set-need needs a need (hunger, thirst, sleep, health or stamina) and a value.";
                    return false;
                }

                var needName = args[++i];
                var needText = args[++i];
                if (!Enum.TryParse<NeedMeter>(needName, ignoreCase: true, out var meter) || !Enum.IsDefined(meter) || char.IsDigit(needName[0]))
                {
                    error = $"--set-need needs hunger, thirst, sleep, health or stamina, got '{needName}'.";
                    return false;
                }

                if (!double.TryParse(needText, NumberStyles.Float, CultureInfo.InvariantCulture, out var needValue) || !double.IsFinite(needValue) || needValue < 0 || needValue > 100)
                {
                    error = $"--set-need {needName} needs a value from 0 to 100, got '{needText}'.";
                    return false;
                }

                result = result with { SetNeeds = [.. result.SetNeeds, (meter, needValue)] };
                continue;
            }

            if (arg is not ("--seed" or "--terrain" or "--save" or "--load" or "--screenshot" or "--frames" or "--say" or "--content" or "--locale" or "--scene" or "--look" or "--walk-to" or "--interact"
                or "--toggle" or "--place" or "--pour" or "--set-time" or "--set-weather" or "--select" or "--craft" or "--move" or "--eat" or "--give" or "--equip" or "--wear" or "--repair" or "--plant" or "--place-camp" or "--beacon" or "--typed-credit" or "--assume-known" or "--talk" or "--shot" or "--speak" or "--wav" or "--wait" or "--skip" or "--scroll"
                or "--check" or "--pick" or "--time" or "--showcase" or "--weather" or "--temperature" or "--session-dir" or "--session" or "--skip-to-session" or "--book-practise" or "--lesson" or "--lesson-run" or "--lesson-pick" or "--quality" or "--underwater-blur" or "--view-distance" or "--msaa" or "--font" or "--teleport" or "--teleport-to" or "--own-plot" or "--mark-plot" or "--book-page" or "--book-verb" or "--book-detail" or "--size" or "--text-scale" or "--menu-scroll" or "--settings-tab"
                or "--report" or "--report-open" or "--report-kind" or "--report-dir" or "--sfx-volume" or "--ambient-volume" or "--voice-volume" or "--ui-volume" or "--weather-volume" or "--sound-log" or "--fov" or "--grass" or "--mouse-sensitivity" or "--invert-y"
                or "--book-play" or "--book-play-slow" or "--debug-crash-after" or "--needs" or "--view-effects" or "--pass" or "--world" or "--prefetch" or "--workers" or "--far-distance" or "--far-detail" or "--far-trees" or "--far-textures" or "--far-exact" or "--pregen" or "--pregen-at" or "--far-view" or "--needs-rate" or "--station" or "--station-say" or "--diary-answer" or "--act" or "--title-page" or "--title-do" or "--title-select" or "--title-name" or "--title-seed" or "--title-player" or "--name" or "--title-terrain" or "--saves-dir" or "--settings-file" or "--craft-anything-hover"))
            {
                error = $"Unknown argument '{arg}'.";
                return false;
            }

            if (i + 1 >= args.Count)
            {
                error = $"{arg} needs a value.";
                return false;
            }

            var value = args[++i];
            switch (arg)
            {
                case "--seed":
                    if (!ulong.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var seed))
                    {
                        error = $"--seed needs an unsigned integer, got '{value}'.";
                        return false;
                    }

                    result = result with { Seed = seed, SeedGiven = true };
                    break;
                case "--terrain":
                    if (TerrainChoices.SyntaxProblem(value) is { } terrainProblem)
                    {
                        error = $"--terrain needs <id>=<value>,<id>=<value> with whole-number values (the ids are the bundle's game/world-options.json): {terrainProblem}";
                        return false;
                    }

                    result = result with { Terrain = value };
                    break;
                case "--time":
                    if (!double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var hour) || !double.IsFinite(hour) || hour < 0 || hour > 24)
                    {
                        error = $"--time needs an hour from 0 to 24 (fractions allowed, 7.5 is half past seven), got '{value}'.";
                        return false;
                    }

                    result = result with { TimeHour = hour };
                    break;
                case "--temperature":
                    if (!double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var degrees) || !double.IsFinite(degrees) || degrees is < -100 or > 100)
                    {
                        error = $"--temperature needs degrees Celsius from -100 to 100 (negative and one decimal allowed, -5 or 12.5), got '{value}'.";
                        return false;
                    }

                    result = result with { TemperatureTenths = TemperatureUnits.FromCelsius(degrees) };
                    break;
                case "--showcase":
                    {
                        var showAt = value.IndexOf('@', StringComparison.Ordinal);
                        var showName = (showAt < 0 ? value : value[..showAt]).Trim();
                        (int X, int Z)? showColumn = null;
                        if (showName != BuildingShowcase.Name)
                        {
                            error = $"--showcase needs a showcase name ({BuildingShowcase.Name}), like building or building@230,222; got '{value}'.";
                            return false;
                        }

                        if (showAt >= 0)
                        {
                            if (!VoxelStep.TryParseSignedColumn(value[(showAt + 1)..], out var showX, out var showZ))
                            {
                                error = $"--showcase building@ needs a block column like 230,222 (a minus sign is allowed); got '{value}'.";
                                return false;
                            }

                            showColumn = (showX, showZ);
                        }

                        result = result with { Showcase = showName, ShowcaseAt = showColumn };
                        break;
                    }

                case "--weather":
                    if (string.IsNullOrWhiteSpace(value))
                    {
                        error = "--weather needs the id of a weather kind (the ids are the bundle's game/weather.json).";
                        return false;
                    }

                    result = result with { WeatherId = value };
                    break;
                case "--session":
                    if (!int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var playSession) || playSession is < 1 or > 99)
                    {
                        error = $"--session needs a play session from 1 to 99, got '{value}'.";
                        return false;
                    }

                    result = result with { Session = playSession };
                    break;
                case "--skip-to-session":
                    if (!int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var skipTo) || skipTo is < 2 or > 99)
                    {
                        error = $"--skip-to-session needs a play session from 2 (up to the last session that has a lesson), got '{value}'.";
                        return false;
                    }

                    result = result with { SkipToSession = skipTo };
                    break;
                case "--own-plot":
                    if (!VoxelStep.TryParseColumn(value, out var plotX, out var plotZ))
                    {
                        error = $"--own-plot needs the west-north block column of the plot, like 261,160; got '{value}'.";
                        return false;
                    }

                    result = result with { OwnPlot = (plotX, plotZ) };
                    break;
                case "--mark-plot":
                    if (!VoxelStep.TryParseColumn(value, out var markX, out var markZ))
                    {
                        error = $"--mark-plot needs the block column the stake is used on, like 261,160; got '{value}'.";
                        return false;
                    }

                    result = result with { MarkPlot = (markX, markZ) };
                    break;
                case "--book-practise":
                    if (string.IsNullOrWhiteSpace(value))
                    {
                        error = "--book-practise needs the id of a completed lesson (the guide's is 'first-words').";
                        return false;
                    }

                    script.Add(new ScriptStep(ScriptStepKind.BookPractise, Value: value.Trim()));
                    break;
                case "--save":
                    if (value.Length == 0)
                    {
                        error = "--save needs a file path.";
                        return false;
                    }

                    result = result with { SavePath = value };
                    break;
                case "--check":
                    check = CheckKinds.Parse(value);
                    if (check is null)
                    {
                        error = $"--check needs pre, post or recall, got '{value}'.";
                        return false;
                    }

                    break;
                case "--report":
                    if (value.Length == 0)
                    {
                        error = "--report needs the text of the report.";
                        return false;
                    }

                    script.Add(new ScriptStep(ScriptStepKind.Report, Value: value));
                    break;
                case "--report-open":
                    script.Add(new ScriptStep(ScriptStepKind.ReportOpen, Value: value));
                    break;
                case "--report-kind":
                    if (!ReportKinds.TryParse(value, out var reportKind))
                    {
                        error = $"--report-kind needs bug or feature, got '{value}'.";
                        return false;
                    }

                    result = result with { ReportKind = reportKind };
                    break;
                case "--sfx-volume":
                case "--ambient-volume":
                case "--voice-volume":
                case "--ui-volume":
                case "--weather-volume":
                    if (!double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var volume) || double.IsNaN(volume) || volume < 0 || volume > 1)
                    {
                        error = $"{arg} needs a number from 0 to 1, got '{value}'.";
                        return false;
                    }

                    result = arg switch
                    {
                        "--sfx-volume" => result with { SfxVolume = volume },
                        "--ambient-volume" => result with { AmbientVolume = volume },
                        "--voice-volume" => result with { VoiceVolume = volume },
                        "--weather-volume" => result with { WeatherVolume = volume },
                        _ => result with { UiVolume = volume },
                    };
                    break;
                case "--fov":
                case "--mouse-sensitivity":
                    var (settingId, unit) = arg == "--fov" ? (SettingId.FieldOfView, "degrees") : (SettingId.MouseSensitivity, "percent");
                    var spec = PlayerSettings.Spec(settingId);
                    if (!int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var number) || number < spec.Min || number > spec.Max || spec.Snap(number) != number)
                    {
                        error = $"{arg} needs a whole number of {unit} from {spec.Min} to {spec.Max} in steps of {spec.Step}, got '{value}'.";
                        return false;
                    }

                    result = arg == "--fov" ? result with { FieldOfView = number } : result with { MouseSensitivity = number };
                    break;
                case "--grass":
                    var grassSpec = PlayerSettings.Spec(SettingId.Grass);
                    if (!int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var grass) || grass > grassSpec.Max || grassSpec.Snap(grass) != grass)
                    {
                        error = $"--grass needs a whole number of percent from {grassSpec.Min} to {grassSpec.Max} in steps of {grassSpec.Step}, got '{value}'.";
                        return false;
                    }

                    result = result with { Grass = grass };
                    break;
                case "--invert-y":
                    if (value is not ("on" or "off"))
                    {
                        error = $"--invert-y needs on or off, got '{value}'.";
                        return false;
                    }

                    result = result with { InvertY = value == "on" };
                    break;
                case "--sound-log":
                    if (value.Length == 0)
                    {
                        error = "--sound-log needs a file path.";
                        return false;
                    }

                    result = result with { SoundLogPath = value };
                    break;
                case "--report-dir":
                    if (value.Length == 0)
                    {
                        error = "--report-dir needs a folder.";
                        return false;
                    }

                    result = result with { ReportDir = value };
                    break;
                case "--needs-rate":
                    if (!double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var needsRate) || !double.IsFinite(needsRate)
                        || needsRate < SaveSettings.MinNeedsRate || needsRate > SaveSettings.MaxNeedsRate || SaveSettings.SnapNeedsRate(needsRate) != needsRate)
                    {
                        error = $"--needs-rate needs a number from 0.5 to 4 in steps of 0.25, got '{value}'.";
                        return false;
                    }

                    result = result with { NeedsRate = needsRate };
                    break;
                case "--world":
                    if (WorldChoices.Parse(value) is not { } world)
                    {
                        error = $"--world needs {WorldChoices.Names}, got '{value}'.";
                        return false;
                    }

                    result = result with { World = world, WorldGiven = true };
                    break;
                case "--title-page":
                    TitlePage? titlePage = value switch
                    {
                        "main" => Core.Title.TitlePage.Main,
                        "new" => Core.Title.TitlePage.New,
                        "load" => Core.Title.TitlePage.Load,
                        "settings" => Core.Title.TitlePage.Settings,
                        "delete" => Core.Title.TitlePage.ConfirmDelete,
                        _ => null,
                    };
                    if (titlePage is null)
                    {
                        error = $"--title-page needs main, new, load, settings or delete, got '{value}'.";
                        return false;
                    }

                    result = result with { Title = true, TitlePage = titlePage };
                    break;
                case "--title-do":
                    if (!TitleActions.TryParse(value, out _))
                    {
                        error = $"--title-do needs {TitleActions.Names}, got '{value}'.";
                        return false;
                    }

                    script.Add(new ScriptStep(ScriptStepKind.Title, Value: value.Trim().ToLowerInvariant()));
                    break;
                case "--title-select":
                    if (!int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var titleWorld) || titleWorld > 9999)
                    {
                        error = $"--title-select needs the place of a world in the Load list, or of a terrain slider, from 0 (0 is the newest played world), got '{value}'.";
                        return false;
                    }

                    script.Add(new ScriptStep(ScriptStepKind.Title, Value: TitleActions.SelectPrefix + titleWorld.ToString(CultureInfo.InvariantCulture)));
                    break;
                case "--title-name":
                    result = result with { Title = true, TitleName = value };
                    break;
                case "--title-player":
                    result = result with { Title = true, TitlePlayer = value };
                    break;
                case "--name":
                    if (Core.Worlds.PlayerNames.Check(value) is var nameProblem && nameProblem != Core.Worlds.PlayerNameProblem.None)
                    {
                        error = $"--name needs the player's name: 1 to {Core.Worlds.PlayerNames.MaxLength} letters, spaces, apostrophes and hyphens ({NameProblemWords(nameProblem)}), got '{value}'.";
                        return false;
                    }

                    result = result with { PlayerName = Core.Worlds.PlayerNames.Clean(value) };
                    break;
                case "--title-seed":
                    result = result with { Title = true, TitleSeed = value };
                    break;
                case "--title-terrain":
                    if (TerrainChoices.SyntaxProblem(value) is { } titleTerrainProblem)
                    {
                        error = $"--title-terrain needs <id>=<value>,<id>=<value> with whole-number values (the ids are the bundle's game/world-options.json): {titleTerrainProblem}";
                        return false;
                    }

                    result = result with { Title = true, TitleTerrain = value };
                    break;
                case "--saves-dir":
                    if (value.Length == 0)
                    {
                        error = "--saves-dir needs a folder.";
                        return false;
                    }

                    result = result with { SavesDir = value };
                    break;
                case "--settings-file":
                    if (value.Length == 0)
                    {
                        error = "--settings-file needs a file path.";
                        return false;
                    }

                    result = result with { SettingsFile = value };
                    break;
                case "--prefetch":
                    if (!int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var prefetch) || prefetch > 2)
                    {
                        error = $"--prefetch needs 0, 1 or 2, got '{value}'.";
                        return false;
                    }

                    result = result with { Prefetch = prefetch };
                    break;
                case "--workers":
                    if (value == "auto")
                    {
                        result = result with { Workers = 0 };
                    }
                    else if (int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var workers) && workers is >= 1 and <= 8)
                    {
                        result = result with { Workers = workers };
                    }
                    else
                    {
                        error = $"--workers needs auto or a number from 1 to 8, got '{value}'.";
                        return false;
                    }

                    break;
                case "--far-distance":
                    var distanceSpec = PlayerSettings.Spec(SettingId.FarDistance);
                    if (value == "auto")
                    {
                        result = result with { FarDistance = 0 };
                    }
                    else if (int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var kilometres) && kilometres >= 1 && kilometres <= distanceSpec.Max)
                    {
                        result = result with { FarDistance = kilometres };
                    }
                    else
                    {
                        error = $"--far-distance needs auto or a distance in km from 1 to {distanceSpec.Max}, got '{value}'.";
                        return false;
                    }

                    break;
                case "--far-detail":
                    var detailSpec = PlayerSettings.Spec(SettingId.FarDetail);
                    if (!int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var detail) || detail < detailSpec.Min || detail > detailSpec.Max || detailSpec.Snap(detail) != detail)
                    {
                        error = $"--far-detail needs a percent from {detailSpec.Min} to {detailSpec.Max} in steps of {detailSpec.Step}, got '{value}'.";
                        return false;
                    }

                    result = result with { FarDetail = detail };
                    break;
                case "--far-trees":
                    if (FarChoices.TreesOf(value) is not { } trees)
                    {
                        error = $"--far-trees needs auto, off, 256, 512, 1024, 2048 or 4096, got '{value}'.";
                        return false;
                    }

                    result = result with { FarTrees = trees };
                    break;
                case "--far-textures":
                    if (!int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var textured) || textured > PlayerSettings.Spec(SettingId.FarTextures).Max)
                    {
                        error = $"--far-textures needs 0, 1, 2 or 3, got '{value}'.";
                        return false;
                    }

                    result = result with { FarTextures = textured };
                    break;
                case "--far-exact":
                    if (FarChoices.ExactOf(value) is not { } exact)
                    {
                        error = $"--far-exact needs auto, off, 500, 1000, 1500 or 2000, got '{value}'.";
                        return false;
                    }

                    result = result with { FarExact = exact };
                    break;
                case "--pregen":
                    if (!int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var pregen) || pregen < 64 || pregen > 32768)
                    {
                        error = $"--pregen needs a radius in blocks from 64 to 32768, got '{value}'.";
                        return false;
                    }

                    result = result with { Pregen = pregen };
                    break;
                case "--pregen-at":
                    if (!VoxelStep.TryParseSignedColumn(value, out var pregenX, out var pregenZ))
                    {
                        error = $"--pregen-at needs a block column and row, like 230,222 (a minus sign is allowed); got '{value}'.";
                        return false;
                    }

                    result = result with { PregenAt = (pregenX, pregenZ) };
                    break;
                case "--far-view":
                    if (value == "off")
                    {
                        result = result with { FarViewRange = 0 };
                    }
                    else if (int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var farRange) && farRange is >= 256 and <= 65536)
                    {
                        result = result with { FarViewRange = farRange };
                    }
                    else
                    {
                        error = $"--far-view needs off or a range from 256 to 65536 blocks, got '{value}'.";
                        return false;
                    }

                    break;
                case "--pass":
                    if (value != "open")
                    {
                        error = $"--pass needs open, got '{value}'.";
                        return false;
                    }

                    result = result with { PassOpen = true };
                    break;
                case "--view-effects":
                    if (value is not ("on" or "off"))
                    {
                        error = $"--view-effects needs on or off, got '{value}'.";
                        return false;
                    }

                    result = result with { ViewEffects = value == "on" };
                    break;
                case "--needs":
                    if (value is not ("on" or "off"))
                    {
                        error = $"--needs needs on or off, got '{value}'.";
                        return false;
                    }

                    result = result with { NeedsOff = value == "off" };
                    break;
                case "--debug-crash-after":
                    // A test hook (X05, not in the usage): the game throws on the game loop once the simulation reaches this tick, so the crash handler runs.
                    if (!long.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var crashTick) || crashTick < 0)
                    {
                        error = $"--debug-crash-after needs a tick (0 or more), got '{value}'.";
                        return false;
                    }

                    result = result with { DebugCrashAfter = crashTick };
                    break;
                case "--session-dir":
                    if (value.Length == 0)
                    {
                        error = "--session-dir needs a folder.";
                        return false;
                    }

                    result = result with { SessionDir = value };
                    break;
                case "--pick":
                    if (!int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var pick) || pick < 1 || pick > 3)
                    {
                        error = $"--pick needs an option from 1 to 3, got '{value}'.";
                        return false;
                    }

                    script.Add(new ScriptStep(ScriptStepKind.Pick, Value: pick.ToString(CultureInfo.InvariantCulture)));
                    break;
                case "--load":
                    if (value.Length == 0)
                    {
                        error = "--load needs a file path.";
                        return false;
                    }

                    result = result with { LoadPath = value };
                    break;
                case "--screenshot":
                    if (value.Length == 0)
                    {
                        error = "--screenshot needs a file path.";
                        return false;
                    }

                    screenshot = value;
                    break;
                case "--frames":
                    if (!int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var frames) || frames < 1)
                    {
                        error = $"--frames needs a positive integer, got '{value}'.";
                        return false;
                    }

                    framesGiven = true;
                    result = result with { Frames = frames };
                    break;
                case "--say":
                    if (value.Trim().Length == 0)
                    {
                        error = "--say needs a line to say.";
                        return false;
                    }

                    says.Add(value);
                    script.Add(new ScriptStep(ScriptStepKind.Say, Value: value));
                    break;
                case "--speak":
                    if (value.Trim().Length == 0)
                    {
                        error = "--speak needs a line to speak.";
                        return false;
                    }

                    script.Add(new ScriptStep(ScriptStepKind.Speak, Value: value));
                    break;
                case "--wav":
                    if (value.Length == 0)
                    {
                        error = "--wav needs a WAV file.";
                        return false;
                    }

                    script.Add(new ScriptStep(ScriptStepKind.Wav, Value: value));
                    break;
                case "--book-play":
                case "--book-play-slow":
                    if (value.Trim().Length == 0)
                    {
                        error = $"{arg} needs a noun (like madera) or a phrase (like phrase:pedir-agua), got '{value}'.";
                        return false;
                    }

                    script.Add(new ScriptStep(arg == "--book-play" ? ScriptStepKind.BookPlay : ScriptStepKind.BookPlaySlow, Value: value.Trim()));
                    break;
                case "--talk":
                    // Which NPCs there are is the bundle's (game/npcs.json): CheckTalkTargets refuses an unknown one once the roster has loaded (village-plan V01).
                    if (value.Trim().Length == 0)
                    {
                        error = $"--talk needs an NPC, got '{value}'.";
                        return false;
                    }

                    script.Add(new ScriptStep(ScriptStepKind.Talk, Value: value.Trim()));
                    break;
                case "--wait":
                case "--skip":
                    if (!int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var amount) || amount < 1 || amount > 86_400)
                    {
                        error = $"{arg} needs a whole number of seconds from 1 to 86400, got '{value}'.";
                        return false;
                    }

                    script.Add(new ScriptStep(arg == "--wait" ? ScriptStepKind.Wait : ScriptStepKind.Skip, Value: amount.ToString(CultureInfo.InvariantCulture)));
                    break;
                case "--scroll":
                    if (!int.TryParse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var blocks) || blocks == 0 || Math.Abs(blocks) > 1000)
                    {
                        error = $"--scroll needs a whole number of blocks from -1000 to 1000 (not 0; a positive one scrolls the open panel back to older lines), got '{value}'.";
                        return false;
                    }

                    script.Add(new ScriptStep(ScriptStepKind.Scroll, Value: blocks.ToString(CultureInfo.InvariantCulture)));
                    break;
                case "--lesson":
                    if (string.IsNullOrWhiteSpace(value))
                    {
                        error = "--lesson needs the id of a lesson (the guide's is 'first-words').";
                        return false;
                    }

                    script.Add(new ScriptStep(ScriptStepKind.LessonStart, Value: value.Trim()));
                    break;
                case "--lesson-run":
                    if (string.IsNullOrWhiteSpace(value))
                    {
                        error = "--lesson-run needs the id of a lesson (the guide's is 'first-words').";
                        return false;
                    }

                    script.Add(new ScriptStep(ScriptStepKind.LessonRun, Value: value.Trim()));
                    break;
                case "--lesson-pick":
                    if (!int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var option) || option is < 1 or > 4)
                    {
                        error = $"--lesson-pick needs an option from 1 to 4, got '{value}'.";
                        return false;
                    }

                    script.Add(new ScriptStep(ScriptStepKind.LessonPick, Value: option.ToString(CultureInfo.InvariantCulture)));
                    break;
                case "--shot":
                    if (value.Length == 0)
                    {
                        error = "--shot needs a file path.";
                        return false;
                    }

                    script.Add(new ScriptStep(ScriptStepKind.Shot, Value: value));
                    break;
                case "--content":
                    if (value.Length == 0)
                    {
                        error = "--content needs a folder.";
                        return false;
                    }

                    result = result with { ContentDirectory = value };
                    break;
                case "--locale":
                    if (value.Length == 0)
                    {
                        error = "--locale needs a locale code (en).";
                        return false;
                    }

                    result = result with { Locale = value };
                    break;
                case "--scene":
                    if (value.Length == 0)
                    {
                        error = "--scene needs a layout file.";
                        return false;
                    }

                    result = result with { SceneFile = value };
                    break;
                case "--quality":
                    if (QualityPreset.Parse(value) is not { } quality)
                    {
                        error = $"--quality needs low, medium or high, got '{value}'.";
                        return false;
                    }

                    result = result with { Quality = quality };
                    break;
                case "--underwater-blur":
                    if (UnderwaterBlurSettings.Parse(value) is not { } underwaterBlur)
                    {
                        error = $"--underwater-blur needs off, low, medium or high, got '{value}'.";
                        return false;
                    }

                    result = result with { UnderwaterBlur = underwaterBlur };
                    break;
                case "--view-distance":
                    if (!int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var viewDistance) || viewDistance < QualityPreset.MinimumViewDistance)
                    {
                        error = $"--view-distance needs a number of blocks, at least {QualityPreset.MinimumViewDistance}; got '{value}'.";
                        return false;
                    }

                    result = result with { ViewDistance = viewDistance };
                    break;
                case "--msaa":
                    if (!int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var msaa) || msaa is not (0 or 2 or 4 or 8))
                    {
                        error = $"--msaa needs 0, 2, 4 or 8 samples; got '{value}'.";
                        return false;
                    }

                    result = result with { Msaa = msaa };
                    break;
                case "--craft-anything-hover":
                    result = result with { CraftAnythingHover = value };
                    break;
                case "--font":
                    var font = PlayerSettings.FontIds.ToList().IndexOf(value);
                    if (font < 0)
                    {
                        error = $"--font needs {string.Join(", ", PlayerSettings.FontIds)}; got '{value}'.";
                        return false;
                    }

                    result = result with { Font = font };
                    break;
                case "--teleport":
                    if (!VoxelStep.TryParseSignedColumn(value, out var teleportX, out var teleportZ))
                    {
                        error = $"--teleport needs a block column and row, like 230,222 (a minus sign is allowed); got '{value}'.";
                        return false;
                    }

                    steps.Add(VoxelStep.Teleport(teleportX, teleportZ));

                    script.Add(new ScriptStep(ScriptStepKind.Move, steps[^1]));
                    break;
                case "--teleport-to":
                    if (!VoxelStep.TryParseSignedBlock(value, out var toX, out var toY, out var toZ))
                    {
                        error = $"--teleport-to needs a block like 230,-40,222 (x,y,z; a minus sign is allowed); got '{value}'.";
                        return false;
                    }

                    steps.Add(VoxelStep.TeleportTo(toX, toY, toZ));

                    script.Add(new ScriptStep(ScriptStepKind.Move, steps[^1]));
                    break;
                case "--size":
                    var sizeParts = value.Trim().ToLowerInvariant().Split('x');
                    if (sizeParts.Length != 2 || !int.TryParse(sizeParts[0], System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var sizeW)
                        || !int.TryParse(sizeParts[1], System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var sizeH) || sizeW < 640 || sizeH < 480 || sizeW > 3840 || sizeH > 2160)
                    {
                        error = $"--size needs <width>x<height> from 640x480 to 3840x2160, got '{value}'.";
                        return false;
                    }

                    windowWidth = sizeW;
                    windowHeight = sizeH;
                    break;
                case "--text-scale":
                    if (!int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var scalePercent) || !SaveSettings.TextScaleLevels.Contains(scalePercent))
                    {
                        error = $"--text-scale needs one of {string.Join(", ", SaveSettings.TextScaleLevels)} (percent), got '{value}'.";
                        return false;
                    }

                    textScale = scalePercent;
                    break;
                case "--settings-tab":
                    if (!Core.Menu.SettingsTabs.TryParse(value, out var settingsTab))
                    {
                        error = $"--settings-tab needs one of {string.Join(", ", Core.Menu.SettingsTabs.Ids)}, got '{value}'.";
                        return false;
                    }

                    result = result with { SettingsTab = settingsTab };
                    break;
                case "--menu-scroll":
                    if (!int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var menuScroll))
                    {
                        error = $"--menu-scroll needs a number of rows, got '{value}'.";
                        return false;
                    }

                    result = result with { MenuScroll = menuScroll };
                    break;
                case "--book-detail":
                    if (!int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var detailLines) || detailLines < 1)
                    {
                        error = $"--book-detail needs a positive number of lines, got '{value}'.";
                        return false;
                    }

                    bookDetailLines = detailLines;
                    break;
                case "--book-verb":
                    bookVerb = value.Trim().ToLowerInvariant();
                    bookPage = BookPage.Verbs;
                    journal = true;
                    break;
                case "--book-page":
                    bookPage = value.Trim().ToLowerInvariant() switch
                    {
                        "nouns" => BookPage.Nouns,
                        "verbs" => BookPage.Verbs,
                        "phrases" => BookPage.Phrases,
                        "lessons" => BookPage.Lessons,
                        "said" => BookPage.Said,
                        "diary" => BookPage.Diary,
                        "objectives" => BookPage.Objectives,
                        _ => null,
                    };
                    if (bookPage is null)
                    {
                        error = $"--book-page needs nouns, verbs, phrases, lessons, said, diary or objectives, got '{value}'.";
                        return false;
                    }

                    journal = true;
                    break;
                case "--beacon":
                    if (value.Trim().Length == 0)
                    {
                        error = "--beacon needs the name of a point of the scene, like river.";
                        return false;
                    }

                    beacon = value.Trim();
                    break;
                case "--typed-credit":
                    if (value is not ("full" or "half"))
                    {
                        error = $"--typed-credit needs full or half, got '{value}'.";
                        return false;
                    }

                    result = result with { Credit = value == "full" ? CreditRules.FullTyped : CreditRules.Default };
                    break;
                case "--assume-known":
                    var lemmas = value.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
                    if (lemmas.Length == 0)
                    {
                        error = "--assume-known needs one or more nouns, comma separated, like madera,agua.";
                        return false;
                    }

                    result = result with { AssumeKnown = lemmas };
                    break;
                case "--look":
                    if (!LookControl.TryParseDegrees(value, out var lookYaw, out var lookPitch))
                    {
                        error = $"--look needs a yaw and a pitch in degrees, like 120,-5 (the pitch within 89); got '{value}'.";
                        return false;
                    }

                    steps.Add(VoxelStep.Look(lookYaw, lookPitch));

                    script.Add(new ScriptStep(ScriptStepKind.Move, steps[^1]));
                    break;
                case "--walk-to":
                    if (!VoxelStep.TryParseSignedColumn(value, out var walkX, out var walkZ))
                    {
                        error = $"--walk-to needs a block column and row, like 60,52; got '{value}'.";
                        return false;
                    }

                    steps.Add(VoxelStep.WalkTo(walkX, walkZ));

                    script.Add(new ScriptStep(ScriptStepKind.Move, steps[^1]));
                    break;
                case "--interact":
                    if (!VoxelStep.TryParseSignedBlock(value, out var interactX, out var interactY, out var interactZ))
                    {
                        error = $"--interact needs a block, like 9,11,17; got '{value}'.";
                        return false;
                    }

                    steps.Add(VoxelStep.Interact(interactX, interactY, interactZ));

                    script.Add(new ScriptStep(ScriptStepKind.Move, steps[^1]));
                    break;
                case "--toggle":
                    if (!VoxelStep.TryParseSignedBlock(value, out var toggleX, out var toggleY, out var toggleZ))
                    {
                        error = $"--toggle needs a block, like 266,37,165; got '{value}'.";
                        return false;
                    }

                    steps.Add(VoxelStep.Toggle(toggleX, toggleY, toggleZ));

                    script.Add(new ScriptStep(ScriptStepKind.Move, steps[^1]));
                    break;
                case "--place":
                    var at = value.IndexOf('@', StringComparison.Ordinal);
                    if (at <= 0 || !VoxelStep.TryParseSignedBlock(value[(at + 1)..], out var placeX, out var placeY, out var placeZ))
                    {
                        error = $"--place needs an item and a block, like antorcha@22,12,21; got '{value}'.";
                        return false;
                    }

                    steps.Add(VoxelStep.Place(value[..at].Trim(), placeX, placeY, placeZ));

                    script.Add(new ScriptStep(ScriptStepKind.Move, steps[^1]));
                    break;
                case "--pour":
                    if (!VoxelStep.TryParseSignedBlock(value, out var pourX, out var pourY, out var pourZ))
                    {
                        error = $"--pour needs a block, like 9,11,17; got '{value}'.";
                        return false;
                    }

                    steps.Add(VoxelStep.Pour(pourX, pourY, pourZ));

                    script.Add(new ScriptStep(ScriptStepKind.Move, steps[^1]));
                    break;
                case "--set-time":
                    if (value.Trim() == "run")
                    {
                        steps.Add(VoxelStep.RunTime());
                    }
                    else if (double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var setHour) && double.IsFinite(setHour) && setHour is >= 0 and <= 24)
                    {
                        steps.Add(VoxelStep.SetTime(setHour));
                    }
                    else
                    {
                        error = $"--set-time needs an hour from 0 to 24 (fractions allowed) or 'run', got '{value}'.";
                        return false;
                    }

                    script.Add(new ScriptStep(ScriptStepKind.Move, steps[^1]));
                    break;
                case "--set-weather":
                    // Which kinds there are is the bundle's (game/weather.json): CheckWeather refuses an unknown one once the data has loaded.
                    if (value.Trim().Length == 0)
                    {
                        error = $"--set-weather needs a weather kind's id or 'run', got '{value}'.";
                        return false;
                    }

                    steps.Add(value.Trim() == "run" ? VoxelStep.RunWeather() : VoxelStep.SetWeather(value.Trim()));

                    script.Add(new ScriptStep(ScriptStepKind.Move, steps[^1]));
                    break;
                case "--select":
                    if (!int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var slot) || slot < 1 || slot > 10)
                    {
                        error = $"--select needs a hotbar slot from 1 to 10 (the number keys), got '{value}'.";
                        return false;
                    }

                    steps.Add(VoxelStep.Select(slot));

                    script.Add(new ScriptStep(ScriptStepKind.Move, steps[^1]));
                    break;
                case "--eat":
                    if (value.Trim().Length == 0)
                    {
                        error = "--eat needs an item, like pan or fruta.";
                        return false;
                    }

                    script.Add(new ScriptStep(ScriptStepKind.Eat, Value: value.Trim()));
                    break;
                case "--plant":
                    if (!ScenarioScript.TryParseCell(value.Trim(), out _))
                    {
                        error = "--plant needs the ground cell as x,y,z, like 10,4,12.";
                        return false;
                    }

                    script.Add(new ScriptStep(ScriptStepKind.Plant, Value: value.Trim()));
                    break;
                case "--place-camp":
                    if (!ScenarioScript.TryParseCamp(value.Trim(), out _, out _, out _))
                    {
                        error = "--place-camp needs the ground column of the fire ring and the side the camp faces, like 262,166,north.";
                        return false;
                    }

                    script.Add(new ScriptStep(ScriptStepKind.PlaceCamp, Value: value.Trim()));
                    break;
                case "--equip":
                    if (value.Trim().Length == 0)
                    {
                        error = "--equip needs an item, like camisa.";
                        return false;
                    }

                    script.Add(new ScriptStep(ScriptStepKind.Equip, Value: value.Trim()));
                    break;
                case "--wear":
                    if (!value.Contains('=', StringComparison.Ordinal) || value.IndexOf('=', StringComparison.Ordinal) == 0 || !int.TryParse(value.AsSpan(value.IndexOf('=', StringComparison.Ordinal) + 1), System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out _))
                    {
                        error = "--wear needs an item and a wear, like hacha=400.";
                        return false;
                    }

                    script.Add(new ScriptStep(ScriptStepKind.Wear, Value: value.Trim()));
                    break;
                case "--give":
                    if (value.Trim().Length == 0)
                    {
                        error = "--give needs an item, like manzana.";
                        return false;
                    }

                    script.Add(new ScriptStep(ScriptStepKind.Give, Value: value.Trim()));
                    break;
                case "--station":
                    if (value.Trim().Length == 0)
                    {
                        error = "--station needs a station id, like horno.";
                        return false;
                    }

                    script.Add(new ScriptStep(ScriptStepKind.Station, Value: value.Trim()));
                    break;
                case "--station-say":
                    if (value.Trim().Length == 0)
                    {
                        error = "--station-say needs a line, like \"Otra vez, por favor.\".";
                        return false;
                    }

                    script.Add(new ScriptStep(ScriptStepKind.StationSay, Value: value.Trim())); // W08: a typed line to the teacher at the station
                    break;
                case "--diary-answer":
                    if (value.Trim().Length == 0)
                    {
                        error = "--diary-answer needs a line.";
                        return false;
                    }

                    script.Add(new ScriptStep(ScriptStepKind.DiaryAnswer, Value: value.Trim())); // DY05: answers the current diary question
                    break;
                case "--act":
                    if (value.Split(',', StringSplitOptions.TrimEntries) is not { Length: 2 or 3 } actParts || actParts.Any(static p => p.Length == 0))
                    {
                        error = "--act needs the noun held, the target and, for a pair of several verbs, the verb: harina,bol or mano,horno,sacar.";
                        return false;
                    }

                    script.Add(new ScriptStep(ScriptStepKind.Act, Value: string.Join(',', actParts)));
                    break;
                case "--move":
                    if (!VoxelStep.TryParseMove(value, out var moveStep))
                    {
                        error = "--move needs an action and a place, like left,bag,12 or shift,bag,3, or sort, or return (left, right and shift take bag, equip or trash and a slot from 0).";
                        return false;
                    }

                    steps.Add(moveStep); // I02: the same command a click on the inventory screen sends
                    script.Add(new ScriptStep(ScriptStepKind.Move, steps[^1]));
                    break;
                case "--craft":
                    if (value.Trim().Length == 0)
                    {
                        error = "--craft needs an item, like antorcha.";
                        return false;
                    }

                    steps.Add(VoxelStep.Craft(value.Trim()));

                    script.Add(new ScriptStep(ScriptStepKind.Move, steps[^1]));
                    break;
                case "--repair":
                    if (value.Trim().Length == 0)
                    {
                        error = "--repair needs an item, like hacha.";
                        return false;
                    }

                    steps.Add(VoxelStep.Repair(value.Trim()));

                    script.Add(new ScriptStep(ScriptStepKind.Move, steps[^1]));
                    break;
                default:
                    break;
            }
        }

        if (screenshot is null && (framesGiven || script.Count > 0 || beacon is not null || journal || inventory || crafting || result.ShowCraftAnything))
        {
            error = "--frames, --look, --walk-to, --teleport, --teleport-to, --interact, --place, --place-camp, --pour, --set-time, --set-weather, --select, --craft, --move, --station, --station-say, --act, --proc-help, --eat, --equip, --wear, --repair, --drink, --take-belongings, --need, --talk, --say, --speak, --wav, --leave, --lesson, --lesson-run, --book-practise, --lesson-next, --lesson-skip, --lesson-help, --lesson-pick, --shot, --title-do, --title-select, --main-menu, --sleep, --report, --report-open, --journal, --inventory, --crafting, --craft-anything-open and --beacon steps need --screenshot (the script).";
            return false;
        }

        if (result.OwnPlot is not null && !dev)
        {
            error = "--own-plot is a dev aid and needs --dev (it gives the player a plot of land at the start).";
            return false;
        }

        if (result.MarkPlot is not null && !dev)
        {
            error = "--mark-plot is a dev aid and needs --dev (it uses the stake at the start).";
            return false;
        }

        if (lodging && !dev)
        {
            error = "--lodging is a dev aid and needs --dev (it gives the player lodging at the inn from the start).";
            return false;
        }

        if (result.LessonQa && (result.LoadPath is not null || result.SavePath is not null || result.Session is not null
            || result.SkipToSession is not null || result.Pregen is not null || playtest || check is not null || result.Title || script.Count > 0))
        {
            error = "--lesson-qa uses fresh worlds. Start it without a save, session, title, playtest, check, pregen or scripted steps.";
            return false;
        }

        if (result.SkipToSession is not null && (result.LoadPath is not null || result.Session is not null || playtest))
        {
            // The skip builds a new game's earlier sessions (V12c): a save has its own, --session only renames the session, and a playtest is one real session.
            error = "--skip-to-session starts a new game as a later play session: it cannot be combined with --load (a save has its own sessions), --session (choose one of the two) or --playtest (a playtest is a learner's own session).";
            return false;
        }

        if (result.PlayerName is not null && result.LoadPath is not null)
        {
            error = "--name cannot be combined with --load: the save holds the player's name (Z02). Load the save as it is, or start a new game with --name.";
            return false;
        }

        var checkGiven = check is not null;
        if (playtest)
        {
            // The playtest profile (S12): the mic check is on unless --no-mic-check; a fresh start has its pre-check, a load its recall check
            // (an explicit --check still wins).
            micCheck = micCheck == MicCheckMode.Auto ? MicCheckMode.Force : micCheck;
            check ??= result.LoadPath is null ? CheckKind.Pre : CheckKind.Recall;
        }

        // A --report-open leaves the panel open, and a paused world takes no further steps: it must be the last step of the script (S21).
        var openAt = script.FindIndex(static step => step.Kind == ScriptStepKind.ReportOpen);
        if (openAt >= 0 && openAt != script.Count - 1)
        {
            error = "--report-open leaves the report panel open, so it must be the last step of the script (use --report to save a report in the middle).";
            return false;
        }

        if (script.FirstOrDefault(static step => step.Kind != ScriptStepKind.Shot)?.Kind == ScriptStepKind.Title)
        {
            result = result with { Title = true }; // a script that begins with the title's own steps opens on the title; one that begins with a world's steps opens in its world, and the title comes after its --main-menu
        }

        if (TitleScriptProblem(script, result.Title) is { } titleProblem)
        {
            error = titleProblem;
            return false;
        }

        if (script.Any(static step => step.Kind == ScriptStepKind.Pick) && check is null)
        {
            error = "--pick answers a check item: it needs --check.";
            return false;
        }

        options = result with
        {
            Playtest = playtest,
            Dev = dev,
            StreamStats = streamStats,
            NoSettle = noSettle,
            Lodging = lodging,
            StrictSave = strictSave || playtest,
            ScreenshotPath = screenshot,
            Says = says,
            VoxelSteps = steps,
            Script = script,
            Beacon = beacon,
            Journal = journal,
            JournalPhrases = journalPhrases,
            BookStart = bookPage ?? (journalPhrases ? BookPage.Phrases : null),
            BookVerb = bookVerb,
            BookDetailLines = bookDetailLines,
            WindowWidth = windowWidth,
            WindowHeight = windowHeight,
            TextScale = textScale,
            ShowInventory = inventory,
            ShowDiary = diary,
            ShowDiaryEntries = diaryEntries,
            ShowCrafting = crafting,
            Greyscale = greyscale,
            MicCheck = micCheck,
            Check = check,
            CheckGiven = checkGiven,
        };
        error = string.Empty;
        return true;
    }

    private static string NameProblemWords(Core.Worlds.PlayerNameProblem problem) => problem switch
    {
        Core.Worlds.PlayerNameProblem.Empty => "it is empty",
        Core.Worlds.PlayerNameProblem.TooLong => "it is too long",
        _ => "it has a character that is not a letter, a space, an apostrophe or a hyphen",
    };

    /// <summary>
    /// Checks a script that has the title's steps (Q04: <c>--title-do</c>, <c>--title-select</c>, <c>--main-menu</c>) against where each step runs: the title's steps and the world's alternate, a world starting at the title's
    /// <c>create</c> or <c>load</c> and ending at <c>--main-menu</c>, so a world's step needs a world and a title step needs the title. A script with none of them is as it was.
    /// </summary>
    /// <param name="script">The steps in the order given.</param>
    /// <param name="opensOnTitle">Whether the run opens on the title.</param>
    /// <returns>What is wrong with the order, or <see langword="null"/>.</returns>
    public static string? TitleScriptProblem(IReadOnlyList<ScriptStep> script, bool opensOnTitle)
    {
        ArgumentNullException.ThrowIfNull(script);
        if (!script.Any(static step => step.Kind is ScriptStepKind.Title or ScriptStepKind.MainMenu))
        {
            return null;
        }

        var onTitle = opensOnTitle;
        foreach (var step in script)
        {
            switch (step.Kind)
            {
                case ScriptStepKind.Title:
                    if (!onTitle)
                    {
                        return "--title-do and --title-select act on the title: they come before the first world's steps or after a --main-menu.";
                    }

                    if (TitleActions.TryParse(step.Value, out var action) && TitleActions.StartsWorld(action))
                    {
                        onTitle = false; // the world the button starts takes the steps that follow
                    }

                    break;
                case ScriptStepKind.MainMenu:
                    if (onTitle)
                    {
                        return "--main-menu is the Esc menu's Main menu row: it needs a world, so --title-do create or load comes first.";
                    }

                    onTitle = true;
                    break;
                case ScriptStepKind.Shot:
                    break;
                default:
                    if (onTitle)
                    {
                        return "A world's step (--look, --wait, --interact and the rest) needs a world: put --title-do create or --title-do load before it.";
                    }

                    break;
            }
        }

        return null;
    }
}
