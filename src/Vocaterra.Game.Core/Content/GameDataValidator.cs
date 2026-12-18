using System.Globalization;
using Vocaterra.Game.Core.Activities;
using Vocaterra.Game.Core.Atmosphere;
using Vocaterra.Game.Core.Damage;
using Vocaterra.Game.Core.Diary;
using Vocaterra.Game.Core.Event;
using Vocaterra.Game.Core.Input;
using Vocaterra.Game.Core.Items;
using Vocaterra.Game.Core.Items.Gear;
using Vocaterra.Game.Core.Land;
using Vocaterra.Game.Core.Language.Checks;
using Vocaterra.Game.Core.Language.Lessons;
using Vocaterra.Game.Core.Language.Phrases;
using Vocaterra.Game.Core.Language.Speech;
using Vocaterra.Game.Core.Language.Words;
using Vocaterra.Game.Core.Needs;
using Vocaterra.Game.Core.Npc;
using Vocaterra.Game.Core.Session;
using Vocaterra.Game.Core.Temperature;
using Vocaterra.Game.Core.Tip;
using Vocaterra.Game.Core.Voxel;
using Vocaterra.Game.Core.World;
using Vocaterra.Game.Core.World.Biomes;
using Vocaterra.Game.Core.World.Underground;
using Vocaterra.Nlp.Content;
using Vocaterra.Nlp.Core.Prompts;
using Vocaterra.Nlp.Decision.ConversationAgents;
using Vocaterra.Nlp.Language.Lexicon;
using Vocaterra.Nlp.Response.Templates;

namespace Vocaterra.Game.Core.Content;

/// <summary>
/// The checks between the game's content files (content-plan 3.7, C02): what no single loader can see, because it needs another file. Every problem is
/// reported, not only the first, each naming the file and the id at fault, so one run of the host's <c>--validate-content</c> lists all there is to fix.
/// </summary>
/// <remarks>
/// <para>What is checked:</para>
/// <list type="bullet">
/// <item>the support language (the locale, C03): every string the content or the code asks for is there (the interface words, the outcomes, the NPCs'
/// roles, the objective's nouns, each phrase's explanation, each NPC line's gloss), and every string it holds is asked for (no orphans);</item>
/// <item>the phrase sheet: every prompt a row names is a bundle prompt, and every recording a row names is a line of the bundle's dialogue;</item>
/// <item>the check battery: every item's phrase is a row of the sheet, a comprehension item plays a speakable line, and a production item is graded at a
/// bundle prompt on a phrase the learner says;</item>
/// <item>the target-language words (C05): the river is a catalogue noun, the near future's verb is in the lexicon, and the greeting is a phrase of the
/// sheet;</item>
/// <item>the NPCs (C08, schema 2 since village-plan V01): each is an agent of the bundle; its focus, its prompts by state and its review prompt are prompts of
/// that agent, the states it names are the agent's, and its initial state has a prompt; its opening event is one a state of the agent takes; it has a voice
/// with a name; its key words are catalogue nouns; no two share a pool prefix;</item>
/// <item>the scene: every NPC it places is an agent the game drives, and every agent is placed once; every NPC a lesson is said or waits at is placed;</item>
/// <item>the host actions (village-plan V02, V03): every place a host event (<c>point_at_place</c>) or a lesson's <c>do</c> step (<c>pointPlace</c>) sends the beacon
/// to is a point of the scene; an NPC whose directions name the place of the learner's line (<c>point_at_slot</c>) has an agent that can say it does not know one
/// (<c>&lt;npc&gt;.unknown_place</c>), an NPC that sells has one that can say the coins are too few (<c>&lt;npc&gt;.cant_pay</c>) and one that can say it sells another item (V15,
/// <c>&lt;npc&gt;.wont_sell</c>), and an NPC that buys (V15) one that can
/// say the learner has none to sell (<c>&lt;npc&gt;.cant_sell</c>) and one that can say it buys another item (<c>&lt;npc&gt;.wont_buy</c>); and (V19) an NPC that sells or
/// buys one that can say the bag is full (<c>&lt;npc&gt;.no_room</c>), and one that can answer a request for none (<c>&lt;npc&gt;.none_asked</c>) or an offer of none
/// (<c>&lt;npc&gt;.none_offered</c>);</item>
/// <item>the orders (V03): the NPC an order is brought to is one of the NPCs, and every state of its agent takes its thanks (<c>&lt;npc&gt;.delivered</c>), so the
/// goods are never brought in vain; the lesson an order names as the one that tells it (V13) is a lesson with a <c>do</c> step that waits for that delivery; an order
/// handed over in Spanish (issue #42, <c>handOver</c>) names catalogue nouns, its NPC's agent asks for it from every state but the teaching one (<c>&lt;npc&gt;.order_ready</c>
/// into <c>receiving</c>) and its file maps <c>receiving</c> to a prompt that takes <c>hand_over</c> and practises a learner phrase of that intent;</item>
/// <item>the lessons' levels (village-plan 3.9, V08, D-game-22 (b)): the Spanish a lesson teaches and says (its phrases, the lines its steps name, the text of
/// the prompts its turns are evaluated at) has no lemma above its level, <c>a1</c> or <c>a2</c>, in the bundle's cumulative CEFR lists (<c>cefr/a1.txt</c>,
/// <c>cefr/a2.txt</c>), and its phrases' variants none above the bundle's ceiling (<see cref="LessonLevels.Ceiling"/>), lemmatized by the core's
/// <see cref="CefrChecker"/> as the content lint does; and the tenses its verbs and steps name are its level's (<see cref="LessonLevels.TensesAt"/>: no
/// <c>fut</c> in an <c>a1</c> lesson).</item>
/// <item>the procedures (W05, design 10.7): each procedure's station is a station, its teacher an NPC, its makes, uses and leaves items; each station's prop is a
/// prop of the scene, its NPC an NPC and its fixtures catalogue nouns; each action's verb is a lexicon lemma with a tú imperative; each step's noun is a catalogue
/// noun, its <c>where</c>, <c>from</c> and <c>with</c> are fixtures of the station, and its verb is listed in the action table for its pair; each step's, chunk's
/// and goal's row is a does row whose audio lines are recorded; the chunks name the procedure's steps, contiguous and in no two chunks; and the procedure's
/// Spanish keeps to its level.</item>
/// </list>
/// <para>Plain values, ordinal comparisons; the order of the problems is the order of the files above.</para>
/// </remarks>
public static class GameDataValidator
{
    /// <summary>Every problem between the files, in a fixed order; empty when the content holds together.</summary>
    /// <param name="data">The content, read without the checks (<see cref="GameData.Read"/>) or loaded.</param>
    /// <param name="iconKeys">The icon keys the front-end has art for, or <see langword="null"/> when the caller has no front-end (the host's check): used to check item and journal icon keys.</param>
    public static IReadOnlyList<string> Validate(GameData data, IReadOnlySet<string>? iconKeys = null)
    {
        ArgumentNullException.ThrowIfNull(data);
        var problems = new List<string>();
        CheckItems(data, iconKeys, problems);
        CheckLocale(data, problems);
        CheckPhrases(data, problems);
        CheckChecks(data, problems);
        CheckScene(data, problems);
        CheckWords(data, problems);
        CheckNpcs(data, problems);
        CheckPoolOwners(data, problems);
        CheckHostActions(data, problems);
        CheckObjectives(data, problems);
        problems.AddRange(NeedsValidator.Validate(data.Needs, data.Items)); // N01: every food an item, every rate positive, the stages in order
        CheckSleepPlaces(data, problems);
        problems.AddRange(DayValidator.Validate(data.Day)); // E01: the cycle's length, the hours in order
        CheckDiary(data, problems); // DY04: plan verb kinds and follow-up prompt
        problems.AddRange(WeatherValidator.Validate(data.Weather)); // E04: the kinds' channels, spells and links
        problems.AddRange(TemperatureValidator.Validate(data.Temperature, data.Biomes.Rows.Select(static r => r.Id))); // I06: the terms' numbers, the bands in order, their walk factors
        problems.AddRange(EquipmentValidator.Validate(data.Equipment, data.Items)); // I03a: the slot groups, and every worn item has a slot and a group that accepts it
        problems.AddRange(Items.Wearing.WearValidator.Validate(data.Items, data.Recipes, Items.Wearing.WearSources.Standard())); // I07: every durability names a wear source, every repair row repairs a durable item
        problems.AddRange(DamageValidator.Validate(data.Damage, DamageModifiers.Standard())); // I05a: the causes the code raises have rows, every modifier id is registered
        problems.AddRange(data.Light.Problems()); // I05b: the player light's reach, strength, colour and daylight thresholds
        problems.AddRange(LandValidator.Validate(data.Land, data.Scene)); // Y09: the sites the land rules name, the margins, the plot's size and price
        problems.AddRange(WorldGenValidator.Validate(data.WorldGen)); // B01: the vertical range, the climate noise, the height splines, the thresholds
        problems.AddRange(BiomeValidator.Validate(data.Biomes, data.WorldGen)); // B01: the biome rows, their blocks and tree species, the catch-all
        if (data.Underground is { } underground)
        {
            problems.AddRange(UndergroundValidator.Validate(underground, data.WorldGen, data.Scene)); // B11: the rock layers, ores, caves, entrances and lava
        }

        problems.AddRange(Vocaterra.Game.Core.World.Options.TerrainOptionValidator.Validate(data.TerrainOptions, data.WorldGen, data.Biomes)); // Q02: the terrain options' grids, targets and the worlds every value gives
        problems.AddRange(Vocaterra.Game.Core.World.Pass.PassValidator.Validate(data)); // B08b: the required lessons exist, the rockfall prop and the edge site are the scene's
        CheckRenewal(data, problems);
        CheckPlanting(data, problems);
        CheckLessonLevels(data, problems);
        CheckExpectedValues(data, problems);
        CheckActivities(data, problems);
        return problems;
    }

    // I01: game/items.json holds together (every name and id once; the ids of the code's ItemId members are the loader's), every item another file names is a row of it, and (when the
    // caller has the front-end's art) every icon key has a picture. The loaders resolve names to ids as they read, so what they kept is checked here against the catalogue itself.
    private static void CheckItems(GameData data, IReadOnlySet<string>? iconKeys, List<string> problems)
    {
        const string File = GameFiles.Items;
        var items = data.Items;
        var names = new HashSet<string>(StringComparer.Ordinal);
        var ids = new HashSet<ItemId>();
        foreach (var item in items.All)
        {
            if (!names.Add(item.Name))
            {
                problems.Add($"{File}: the item name '{item.Name}' is used twice.");
            }

            if (!ids.Add(item.Id))
            {
                problems.Add($"{File}: the id {(ushort)item.Id} of '{item.Name}' is used twice.");
            }

            if (iconKeys is not null && !iconKeys.Contains(item.Icon))
            {
                problems.Add($"{File}: the icon '{item.Icon}' of '{item.Name}' has no art in the atlas (it would draw the fallback tile).");
            }
        }

        if (iconKeys is not null)
        {
            foreach (var (lemma, icon) in data.Nouns.JournalIcons)
            {
                if (!iconKeys.Contains(icon))
                {
                    problems.Add($"{GameFiles.Nouns}: the journal icon '{icon}' of '{lemma}' has no art in the atlas.");
                }
            }
        }

        void Named(string where, ItemId item)
        {
            if (items.Find(item) is null)
            {
                problems.Add($"{where} names the item {(ushort)item}, which is not in {File}.");
            }
        }

        foreach (var noun in data.Nouns.Nouns)
        {
            foreach (var item in noun.Items)
            {
                Named($"{GameFiles.Nouns}: the noun '{noun.Lemma}'", item);
            }
        }

        foreach (var recipe in data.Recipes.Entries)
        {
            Named($"{GameFiles.Recipes}: the recipe for '{recipe.Output.Lemma}' makes it and", recipe.Rule.Output);
            foreach (var ingredient in recipe.Ingredients)
            {
                Named($"{GameFiles.Recipes}: the recipe for '{recipe.Output.Lemma}' uses '{ingredient.Noun.Lemma}', which", ingredient.Item);
            }
        }

        foreach (var (npc, hostEvent) in data.HostEvents.Mapped())
        {
            var effect = data.HostEvents.Of(npc, hostEvent);
            if (effect.Kind is NpcEffectKind.GiveItem or NpcEffectKind.TakeItem or NpcEffectKind.SellPlot or NpcEffectKind.Sell or NpcEffectKind.Buy && effect.Prices is null)
            {
                Named($"{GameFiles.HostEvents}: {npc}'s '{hostEvent}'", effect.Item);
            }
        }

        foreach (var item in data.Objectives.Grants)
        {
            Named($"{ObjectiveBook.SessionPath}: a starting item", item);
        }

        foreach (var item in data.Objectives.Wears)
        {
            Named($"{ObjectiveBook.SessionPath}: a starting worn item", item);
            if (data.Items.Get(item).Wear is null)
            {
                problems.Add($"{ObjectiveBook.SessionPath}: the starting worn item '{data.Items.Get(item).Name}' has no wear slot.");
            }
        }

        foreach (var order in data.Objectives.Objectives)
        {
            foreach (var goods in order.Goods)
            {
                Named($"{ObjectiveBook.Folder}{order.Id}.json: the order's goods", goods.Item);
            }
        }
    }

    private static void CheckLocale(GameData data, List<string> problems)
    {
        var locale = data.Locale;
        var file = $"locale {locale.Code}";
        var required = new List<string>();
        required.AddRange(LocaleText.UiKeys.Distinct().Select(static key => "ui." + key));
        required.AddRange(LocaleText.OutcomeKeys.Select(static key => "feedback.outcome." + key));
        required.Add("feedback.unknownError");
        required.AddRange(data.Objectives.Objectives.Select(static o => "objective." + o.Id + (o.IsChecklist ? ".title" : ".hud")));
        required.AddRange(data.Objectives.Objectives.Where(static o => o.Destination is not null).Select(static o => "objective." + o.Id + ".destination"));
        required.AddRange(data.Objectives.Objectives.SelectMany(static o => o.Steps).Where(static s => s.ActionKey is not null).Select(static s => "ui." + s.ActionKey));
        required.AddRange(data.Npcs.Ids.Select(static npc => "npc." + npc + ".role"));
        required.AddRange(data.Objectives.Objectives.Where(static o => o.IsChecklist).SelectMany(static o => o.Steps).Select(static step => "noun." + step.Noun));
        required.AddRange(data.Phrases.Rows.Select(static row => PhraseSheet.LocaleId(row.Id, "explain")));
        required.AddRange(data.Speech.Where(static line => line.Kind is SpeechKind.Dialogue or SpeechKind.Prompt).Select(static line => "line." + line.LineId));
        required.AddRange(InputKeys.Defaults.Values.Concat(ControlTable.All.SelectMany(static entry => entry.Keys)).Distinct().Select(static key => "key." + key.ToString())); // C04: {key:…} spells a command's key with these
        required.AddRange(HudLineKeys(data)); // N05: each HUD line the target language has an English beneath, under the same id
        foreach (var id in required.Where(id => !locale.Has(id)))
        {
            problems.Add($"{file}: the string '{id}' is missing.");
        }

        // An orphan is a string the locale holds that no content or code asks for: a renamed id leaves one behind.
        var allowed = new HashSet<string>(required, StringComparer.Ordinal);
        allowed.UnionWith(data.Bundle.Language.ErrorTags.All.Select(static tag => "feedback.error." + tag));
        allowed.UnionWith(data.Nouns.Nouns.Select(static noun => "noun." + noun.Lemma));
        allowed.UnionWith(data.Phrases.Rows.SelectMany(static row => new[] { PhraseSheet.LocaleId(row.Id, "meaning"), PhraseSheet.LocaleId(row.Id, "card") }));
        allowed.UnionWith(data.Tips.Select(static tip => "tip." + tip.Id));
        allowed.UnionWith(data.Controls.SelectMany(static control => new[] { "control." + control.Id + ".keys", "control." + control.Id + ".text" }));
        foreach (var lesson in data.Lessons.Lessons)
        {
            allowed.UnionWith(new[] { "title", "text", "summary", "objective" }.Select(field => LessonBook.LessonId(lesson.Id, field)));
            foreach (var step in lesson.Steps)
            {
                allowed.UnionWith(new[] { "text", "translation", "help", "retry", "personRetry", "tenseRetry", "lemmaRetry", "negationRetry", "valueRetry", "presentNote", "futureNote", "hud", "pause" }.Select(field => LessonBook.StepId(lesson.Id, step.Id, field)));
                for (var i = 0; i < step.Checks.Count; i++)
                {
                    var key = LessonBook.CheckId(step.Id, i + 1);
                    allowed.Add(LessonBook.StepId(lesson.Id, key, "text"));
                    allowed.Add(LessonBook.StepId(lesson.Id, key, "help"));
                    allowed.UnionWith(Enumerable.Range(1, step.Checks[i].Options.Count).Select(n => LessonBook.StepId(lesson.Id, key, "option." + n.ToString(CultureInfo.InvariantCulture))));
                }

                allowed.UnionWith(Enumerable.Range(1, LessonBook.MaxOptions).Select(n => LessonBook.StepId(lesson.Id, step.Id, "option." + n.ToString(CultureInfo.InvariantCulture))));
            }
        }

        foreach (var item in data.Checks)
        {
            allowed.UnionWith(new[] { "question", "situation", "option.1", "option.2", "option.3" }.Select(field => CheckBank.LocaleId(item.Id, field)));
        }

        foreach (var id in locale.Ids.Where(id => !allowed.Contains(id) && !id.StartsWith("verb.", StringComparison.Ordinal)))
        {
            problems.Add($"{file}: the string '{id}' is asked for by no content or code (an orphan).");
        }

        // C04: a {npc:…} names an NPC of game/npcs.json and a {key:…} a command of InputKeys, or the text would show the placeholder itself.
        foreach (var id in locale.Ids.Where(static id => !id.StartsWith("verb.", StringComparison.Ordinal)))
        {
            foreach (var (kind, name) in LocaleText.NamePlaceholders(locale.Raw(id) ?? string.Empty))
            {
                if (kind == "player")
                {
                    continue; // Z02: {player} is the player's name, known to every string
                }

                if (kind == "npc" ? data.Npcs.Find(name) is null : !InputKeys.Defaults.ContainsKey(name))
                {
                    problems.Add($"{file}: the string '{id}' names {{{kind}:{name}}}, which is not {(kind == "npc" ? "one of the NPCs" : "a command with a key")}.");
                }
            }
        }
    }

    private static void CheckPhrases(GameData data, List<string> problems)
    {
        const string File = GameFiles.Phrases;
        var dialogueLines = data.Bundle.Dialogue.Pools.Values.SelectMany(static pool => pool.Variants).Select(static v => v.LineId).ToHashSet(StringComparer.Ordinal);
        foreach (var row in data.Phrases.Rows)
        {
            if (row.Prompt is { } prompt && !data.Bundle.Prompts.ContainsKey(prompt))
            {
                problems.Add($"{File}: the phrase '{row.Id}' belongs to the prompt '{prompt}', which the bundle does not have.");
            }

            foreach (var line in row.AudioLineIds.Where(line => !dialogueLines.Contains(line)))
            {
                problems.Add($"{File}: the phrase '{row.Id}' is spoken by the line '{line}', which is not a line of the bundle's dialogue.");
            }
        }
    }

    private static void CheckChecks(GameData data, List<string> problems)
    {
        const string File = GameFiles.Checks;
        var speech = data.Speech.Select(static line => line.LineId).ToHashSet(StringComparer.Ordinal);
        foreach (var item in data.Checks)
        {
            var row = data.Phrases.Find(item.Phrase);
            if (row is null)
            {
                problems.Add($"{File}: item '{item.Id}' names the phrase '{item.Phrase}', which is not in the phrase sheet.");
            }

            if (item.Lesson is { } lesson && data.Lessons.Find(lesson) is null)
            {
                problems.Add($"{File}: item '{item.Id}' belongs to the lesson '{lesson}', which is not a lesson ({string.Join(", ", data.Lessons.Lessons.Select(static l => l.Id))}).");
            }

            switch (item.Kind)
            {
                case CheckItemKind.Comprehension when !speech.Contains(item.Line):
                    problems.Add($"{File}: comprehension item '{item.Id}' plays the line '{item.Line}', which has no pre-rendered speech line in the bundle.");
                    break;
                case CheckItemKind.Production:
                    if (!data.Bundle.Prompts.ContainsKey(item.Prompt))
                    {
                        problems.Add($"{File}: production item '{item.Id}' is graded at the prompt '{item.Prompt}', which the bundle does not have.");
                    }

                    if (row is { IsLearnerPhrase: false })
                    {
                        problems.Add($"{File}: production item '{item.Id}' names '{item.Phrase}', a phrase the learner does not say.");
                    }

                    break;
                default:
                    break;
            }
        }
    }

    /// <summary>The keys of the HUD lines (N05): every stage line game/needs.json names, the lines game/temperature.json's bands name, then the death screen, the chest's label and the needs list's words.</summary>
    /// <param name="data">The content.</param>
    public static IReadOnlyList<string> HudLineKeys(GameData data)
    {
        ArgumentNullException.ThrowIfNull(data);
        var keys = new List<string>();
        foreach (var drive in new[] { Drive.Hunger, Drive.Thirst, Drive.Sleep })
        {
            keys.AddRange(data.Needs.Of(drive).Stages.Select(static stage => stage.Line));
        }

        keys.AddRange(data.Needs.Health.Warnings.Select(static stage => stage.Line));
        keys.AddRange(data.Temperature.LineKeys); // I06: the line of a cold band
        keys.AddRange(GameWords.FixedHudKeys);
        keys.AddRange(Items.Containers.MoveRefusalText.AllKeys); // I04b: the inventory panel's refusal lines
        keys.AddRange(Items.Wearing.WearText.AllKeys); // I07: the line of a tool that wore out
        return keys;
    }

    private static void CheckWords(GameData data, List<string> problems)
    {
        const string File = GameFiles.Words;
        foreach (var key in HudLineKeys(data).Where(key => data.Words.HudLine(key) is null))
        {
            problems.Add($"{File}: hudLines has no Spanish for '{key}' (a stage line of game/needs.json, or a line of the death screen and the needs list).");
        }

        foreach (var role in GameWords.NounRoles.Where(role => data.Nouns.ForLemma(data.Words.Noun(role)) is null))
        {
            problems.Add($"{File}: the {role} noun '{data.Words.Noun(role)}' is not a catalogue noun.");
        }

        if (!data.Bundle.Lexicon.ContainsLemma(data.Words.NearFuture.Verb))
        {
            problems.Add($"{File}: the near future's verb '{data.Words.NearFuture.Verb}' is not in the lexicon.");
        }

        if (data.Phrases.Find(data.Words.Greeting) is null)
        {
            problems.Add($"{File}: the greeting '{data.Words.Greeting}' is not a phrase of the sheet (its id is the greeting).");
        }
    }

    private static void CheckObjectives(GameData data, List<string> problems)
    {
        // C07: the hooks an objective names are the code's, the objectives it is also done by exist, its triggers' NPCs are the roster's, and the session's closing
        // pool and beacon start are the bundle's and the scene's.
        var book = data.Objectives;
        foreach (var objective in book.Objectives)
        {
            var file = ObjectiveBook.Folder + objective.Id + ".json";
            if (objective.Person is { } person && data.Npcs.Find(person) is null)
            {
                problems.Add($"{file}: unknown person '{person}'.");
            }

            if (objective.Destination is { } destination && !data.Scene.PointNames.Contains(destination, StringComparer.Ordinal))
            {
                problems.Add($"{file}: unknown destination '{destination}'.");
            }

            foreach (var hook in objective.OnComplete.Where(static hook => !ObjectiveBook.CompleteHooks.Contains(hook, StringComparer.Ordinal)))
            {
                problems.Add($"{file}: onComplete names the hook '{hook}', which the game does not have ({string.Join(", ", ObjectiveBook.CompleteHooks)}).");
            }

            foreach (var step in objective.Steps)
            {
                if (step.Restore is { } hook && !ObjectiveBook.RestoreHooks.Contains(hook, StringComparer.Ordinal))
                {
                    problems.Add($"{file}: the step '{step.Id}' names the restore hook '{hook}', which the game does not have ({string.Join(", ", ObjectiveBook.RestoreHooks)}).");
                }

                if (step.Trigger.Npc is { } npc && data.Npcs.Find(npc) is null && !string.Equals(npc, objective.DeliverTo, StringComparison.Ordinal))
                {
                    problems.Add($"{file}: the step '{step.Id}' waits at the NPC '{npc}', which is not one of the NPCs.");
                }
            }

            CheckOrder(data, objective, file, problems);

            foreach (var other in objective.AlsoDoneBy.Where(other => string.Equals(other, objective.Id, StringComparison.Ordinal) || book.Find(other) is null))
            {
                problems.Add($"{file}: alsoDoneBy names '{other}', which is not another objective of the session.");
            }
        }

        if (!data.Bundle.Dialogue.TryGetPoolById(book.ClosingPool, out var pool) || pool.Variants.Count == 0)
        {
            problems.Add($"{ObjectiveBook.SessionPath}: the closing pool '{book.ClosingPool}' is not a dialogue pool with a line.");
        }

        if (!data.Scene.Sites.Any(site => site.Name == book.BeaconStart) && !data.Scene.Points.Any(point => point.Name == book.BeaconStart))
        {
            problems.Add($"{ObjectiveBook.SessionPath}: the beacon starts on '{book.BeaconStart}', which is not a site or a point of the scene.");
        }

        var needsInn = book.Objectives.Any(static o => o.OnComplete.Contains("point-inn", StringComparer.Ordinal));
        if (needsInn && book.InnBeacon is null)
        {
            problems.Add($"{ObjectiveBook.SessionPath}: an objective names the hook 'point-inn', so the session needs an \"innBeacon\" (a place of the scene).");
        }
        else if (book.InnBeacon is { } inn && !data.Scene.PointNames.Contains(inn, StringComparer.Ordinal))
        {
            problems.Add($"{ObjectiveBook.SessionPath}: innBeacon is '{inn}', which is not a place of the scene.");
        }
    }

    // CL09: a pool is <owner>.<name>, and the owner is an NPC, a lesson or the shared small talk: the three sets are apart, so a name has one meaning, and a lesson's table
    // names only pools of its own, each in one table (or a later lesson's table would overwrite an earlier one's, and a pool would play the wrong voice).
    private static void CheckPoolOwners(GameData data, List<string> problems)
    {
        var lessonIds = data.Lessons.Lessons.Select(static l => l.Id).ToHashSet(StringComparer.Ordinal);
        foreach (var npc in data.Npcs.Ids.Where(lessonIds.Contains))
        {
            problems.Add($"{GameFiles.Npcs}: '{npc}' is the id of an NPC and of a lesson, so the owner of the pools named {npc}.* would be both.");
        }

        foreach (var owner in lessonIds.Concat(data.Npcs.Ids).Where(static id => string.Equals(id, NpcRoster.SharedPoolOwner, StringComparison.Ordinal)))
        {
            problems.Add($"{GameFiles.Npcs}: '{owner}' is the owner of the shared small-talk pools, and no NPC or lesson may have that id.");
        }

        foreach (var row in data.Npcs.LessonSpeakerEntries)
        {
            var file = $"{GameFiles.LessonsFolder}{row.Lesson}.json";
            if (!row.Pool.StartsWith(row.Lesson + ".", StringComparison.Ordinal))
            {
                problems.Add($"{file}: the speakers table has '{row.Pool}', which does not start with the lesson's id '{row.Lesson}.'.");
            }

            if (data.Npcs.Find(row.Npc) is null)
            {
                problems.Add($"{file}: the speakers table says '{row.Pool}' is said by '{row.Npc}', which is not an NPC.");
            }

            if (!data.Bundle.Dialogue.Pools.ContainsKey(row.Pool))
            {
                problems.Add($"{file}: the speakers table names '{row.Pool}', which is not a dialogue pool.");
            }
        }

        foreach (var group in data.Npcs.LessonSpeakerEntries.GroupBy(static r => r.Pool, StringComparer.Ordinal).Where(static g => g.Select(static r => r.Lesson).Distinct(StringComparer.Ordinal).Count() > 1))
        {
            problems.Add($"{GameFiles.LessonsFolder}: the pool '{group.Key}' is in the speakers table of more than one lesson ({string.Join(", ", group.Select(static r => r.Lesson).Distinct(StringComparer.Ordinal))}).");
        }
    }

    private static void CheckNpcs(GameData data, List<string> problems)
    {
        // C08: the NPCs of game/npcs.json are the core's agents, their focus is the phrases and prompts of the bundle, and every NPC a tip or a host event names
        // is one of them (the lesson loader checks the lessons' own).
        foreach (var npc in data.Npcs.All)
        {
            var file = NpcRoster.Folder + npc.Id + ".json";
            if (!data.Bundle.Agents.ContainsKey(npc.Id))
            {
                problems.Add($"{file}: the NPC has no agent (agents/{npc.Id}.json).");
            }

            foreach (var (prompt, phrases) in npc.Focus)
            {
                if (!data.Bundle.Prompts.TryGetValue(prompt, out var spec) || !string.Equals(spec.AgentId ?? NpcService.GuideAgent, npc.Id, StringComparison.Ordinal))
                {
                    problems.Add($"{file}: the focus names the prompt '{prompt}', which is not one of this NPC's prompts.");
                }

                foreach (var phrase in phrases.Where(phrase => data.Phrases.Find(phrase) is not { IsLearnerPhrase: true }))
                {
                    problems.Add($"{file}: the focus at '{prompt}' names '{phrase}', which is not a phrase the learner says.");
                }
            }

            // V12b: a prompt the NPC waits on that is the home of phrases the learner practises (their row's prompt) names one of them in the focus there, or free talk
            // there shows no card and gives none of them a scaffold (the four village NPCs shipped so, and the baker's request was credited as the stall's).
            foreach (var prompt in npc.Prompts.Values.Distinct(StringComparer.Ordinal))
            {
                var homes = data.Phrases.Rows.Where(row => string.Equals(row.Prompt, prompt, StringComparison.Ordinal) && data.Phrases.IsPractisable(row.Id)).Select(static row => row.Id).ToList();
                if (homes.Count > 0 && !(npc.Focus.TryGetValue(prompt, out var focus) && focus.Any(homes.Contains)))
                {
                    problems.Add($"{file}: the prompt '{prompt}' is the home of {string.Join(", ", homes)} ({GameFiles.Phrases}), and the focus names none of them there.");
                }
            }

            CheckNpcBehaviour(data, npc, file, problems);
        }

        foreach (var agent in data.Bundle.Agents.Keys.Where(agent => data.Npcs.Find(agent) is null).Order(StringComparer.Ordinal))
        {
            problems.Add($"{NpcRoster.IndexPath}: the agent '{agent}' has no NPC file.");
        }

        foreach (var tip in data.Tips.Where(tip => tip.Trigger.Npc is { } npc && data.Npcs.Find(npc) is null))
        {
            problems.Add($"{TipBook.TipsPath}: the tip '{tip.Id}' waits at the NPC '{tip.Trigger.Npc}', which is not one of the NPCs.");
        }

        foreach (var (npc, hostEvent) in data.HostEvents.Mapped().Where(entry => data.Npcs.Find(entry.Npc) is null))
        {
            problems.Add($"{GameFiles.HostEvents}: '{hostEvent}' is raised by '{npc}', which is not one of the NPCs.");
        }

        foreach (var (npc, hostEvent) in data.HostEvents.Mapped())
        {
            if (data.HostEvents.Of(npc, hostEvent) is { Kind: NpcEffectKind.PointAtNoun, Noun: var noun } && data.Nouns.ForLemma(noun) is null)
            {
                problems.Add($"{GameFiles.HostEvents}: {npc}'s '{hostEvent}' points at '{noun}', which is not a catalogue noun.");
            }
        }
    }

    // N06: the regrowth and the gift rules of game/needs.json name things that exist. A regrowing block is a block the player gathers; a gift is an item an NPC of the
    // bundle gives (a host event of game/host-events.json), once, and its agent has a state that takes <npc>.gift_used to say today's is given.
    // The camp's planting (N08, optional in needs.json): the item is an item, the block a block the regrowth grows from (the grown one has a rule), the radius and the count above 0.
    private static void CheckPlanting(GameData data, List<string> problems)
    {
        const string File = GameFiles.Needs;
        if (data.Needs.Planting is not { } planting)
        {
            return;
        }

        if (data.Items.Find(planting.Item) is null)
        {
            problems.Add($"{File}: the planting names '{planting.Item}', which is not an item.");
        }

        var block = BlockDefinition.FromName(planting.Block);
        var grown = BlockDefinition.FromName(planting.GrownBlock);
        if (block is null)
        {
            problems.Add($"{File}: the planting names '{planting.Block}', which is not a block.");
        }

        if (grown is null)
        {
            problems.Add($"{File}: the planting grows into '{planting.GrownBlock}', which is not a block.");
        }
        else if (!data.Needs.Regrowth.Any(r => string.Equals(r.Block, grown.Name, StringComparison.Ordinal)))
        {
            problems.Add($"{File}: the planting grows into '{planting.GrownBlock}', which has no regrowth rule, so it would never grow.");
        }
        else if (block is not null && block.Id != grown.BecomesWhenGathered)
        {
            problems.Add($"{File}: the planting makes '{planting.Block}', but '{planting.GrownBlock}' regrows from '{BlockDefinition.Get(grown.BecomesWhenGathered).Name}'.");
        }

        if (planting.RadiusBlocks <= 0)
        {
            problems.Add($"{File}: the planting radius is {planting.RadiusBlocks}; it must be above 0.");
        }

        if (planting.MaxBushes <= 0)
        {
            problems.Add($"{File}: the planting allows {planting.MaxBushes} bushes; it must be above 0.");
        }
    }

    private static void CheckRenewal(GameData data, List<string> problems)
    {
        const string File = GameFiles.Needs;
        var seenBlocks = new HashSet<string>(StringComparer.Ordinal);
        foreach (var rule in data.Needs.Regrowth)
        {
            var block = BlockDefinition.FromName(rule.Block);
            if (block is null)
            {
                problems.Add($"{File}: the regrowth names '{rule.Block}', which is not a block.");
            }
            else if (!block.Gatherable)
            {
                problems.Add($"{File}: the regrowth names '{rule.Block}', which the player cannot gather, so it never needs to grow back.");
            }

            if (!string.Equals(rule.After, NeedsData.AfterNight, StringComparison.Ordinal))
            {
                problems.Add($"{File}: the regrowth of '{rule.Block}' is after '{rule.After}'; only '{NeedsData.AfterNight}' is known.");
            }

            if (!seenBlocks.Add(rule.Block))
            {
                problems.Add($"{File}: the regrowth of '{rule.Block}' is listed twice.");
            }
        }

        var items = data.Items.All.Select(static d => d.Name).ToHashSet(StringComparer.Ordinal);
        var seenGifts = new HashSet<string>(StringComparer.Ordinal);
        foreach (var gift in data.Needs.Gifts)
        {
            if (!items.Contains(gift.Item))
            {
                problems.Add($"{File}: the gift of '{gift.Item}' by {gift.Npc} names an item that does not exist (one of {string.Join(", ", items.Order(StringComparer.Ordinal))}).");
            }

            if (!data.Bundle.Agents.ContainsKey(gift.Npc))
            {
                problems.Add($"{File}: the gift of '{gift.Item}' is by '{gift.Npc}', which is not an NPC of the bundle (agents/).");
                continue;
            }

            if (!string.Equals(gift.Per, NeedsData.PerDay, StringComparison.Ordinal))
            {
                problems.Add($"{File}: the gift of '{gift.Item}' by {gift.Npc} is per '{gift.Per}'; only '{NeedsData.PerDay}' is known.");
            }

            if (!seenGifts.Add(gift.Key))
            {
                problems.Add($"{File}: the gift {gift.Key} is listed twice.");
            }

            var gives = data.HostEvents.Mapped().Any(m => string.Equals(m.Npc, gift.Npc, StringComparison.Ordinal)
                && data.HostEvents.Of(m.Npc, m.HostEvent) is { Kind: NpcEffectKind.GiveItem } effect && string.Equals(data.Items.Find(effect.Item)?.Name, gift.Item, StringComparison.Ordinal));
            if (!gives)
            {
                problems.Add($"{File}: {gift.Npc} gives no '{gift.Item}' in {GameFiles.HostEvents}, so there is no gift to limit.");
            }

            if (!TakenBySomeState(data, gift.Npc, NpcHostEvents.Of(gift.Npc, NpcHostEvents.GiftUsed)))
            {
                problems.Add($"{File}: the gift {gift.Key} is once a day, and no state of agents/{gift.Npc}.json takes '{NpcHostEvents.Of(gift.Npc, NpcHostEvents.GiftUsed)}' to say it is given.");
            }
        }
    }

    private static void CheckHostActions(GameData data, List<string> problems)
    {
        var places = data.Scene.PointNames.ToHashSet(StringComparer.Ordinal);
        foreach (var (npc, hostEvent) in data.HostEvents.Mapped())
        {
            var effect = data.HostEvents.Of(npc, hostEvent);
            foreach (var (noun, answer) in effect.Instead ?? new Dictionary<string, string>())
            {
                if (!TakenBySomeState(data, npc, NpcHostEvents.Of(npc, answer)))
                {
                    problems.Add($"{GameFiles.HostEvents}: {npc}'s '{hostEvent}' answers '{noun}' with '{answer}' instead, and no state of agents/{npc}.json takes '{NpcHostEvents.Of(npc, answer)}'.");
                }
            }

            foreach (var noun in (effect.Asked ?? []).Concat(effect.Instead?.Keys ?? []).Where(noun => data.Nouns.ForLemma(noun) is null))
            {
                // A room or a bed is a service, so its name need not be an inventory item or block.
                if (effect.Kind == NpcEffectKind.GrantLodging && data.Bundle.Lexicon.EntriesForLemma(noun).Any(static e => e.Pos == "noun"))
                {
                    continue;
                }

                problems.Add($"{GameFiles.HostEvents}: {npc}'s '{hostEvent}' names '{noun}', which is not a catalogue noun.");
            }

            foreach (var noun in (effect.Prices?.Keys ?? []).Order(StringComparer.Ordinal)) // W04: a price list names catalogue nouns that name an item
            {
                if (data.Nouns.ForLemma(noun) is not { } listed)
                {
                    problems.Add($"{GameFiles.HostEvents}: {npc}'s '{hostEvent}' prices '{noun}', which is not a catalogue noun.");
                }
                else if (listed.Items.Count == 0)
                {
                    problems.Add($"{GameFiles.HostEvents}: {npc}'s '{hostEvent}' prices '{noun}', which names no item.");
                }
            }

            if (effect.Kind == NpcEffectKind.PointAtPlace && !places.Contains(effect.Place))
            {
                problems.Add($"{GameFiles.HostEvents}: {npc}'s '{hostEvent}' points at the place '{effect.Place}', which is not a point of the scene.");
            }

            if (effect.Kind == NpcEffectKind.GiveMissing && data.Bundle.Agents.ContainsKey(npc))
            {
                foreach (var miss in new[] { NpcHostEvents.NothingMissing, NpcHostEvents.GiftUsed, NpcHostEvents.NoRoom }.Where(miss => !TakenBySomeState(data, npc, NpcHostEvents.Of(npc, miss))))
                {
                    problems.Add($"{GameFiles.HostEvents}: {npc}'s '{hostEvent}' gives the ingredients a run lacks, and no state of agents/{npc}.json takes '{NpcHostEvents.Of(npc, miss)}' to say why it gave none.");
                }
            }

            if (effect is { Kind: NpcEffectKind.TeachRecipe or NpcEffectKind.StartProcedure, Procedure.Length: > 0 } && data.Procedures.Find(effect.Procedure) is null)
            {
                problems.Add($"{GameFiles.HostEvents}: {npc}'s '{hostEvent}' names the procedure '{effect.Procedure}', which is not one of the procedures.");
            }

            if (effect.Kind == NpcEffectKind.PointAtSlot && data.Bundle.Agents.ContainsKey(npc) && !TakenBySomeState(data, npc, NpcHostEvents.Of(npc, NpcHostEvents.UnknownPlace)))
            {
                problems.Add($"{GameFiles.HostEvents}: {npc}'s '{hostEvent}' points at the place the learner names, and no state of agents/{npc}.json takes '{NpcHostEvents.Of(npc, NpcHostEvents.UnknownPlace)}' to say it does not know one.");
            }

            if (effect.Kind == NpcEffectKind.Sell && data.Bundle.Agents.ContainsKey(npc) && !TakenBySomeState(data, npc, NpcHostEvents.Of(npc, NpcHostEvents.CantPay)))
            {
                problems.Add($"{GameFiles.HostEvents}: {npc}'s '{hostEvent}' sells, and no state of agents/{npc}.json takes '{NpcHostEvents.Of(npc, NpcHostEvents.CantPay)}' to say the coins are too few.");
            }

            if ((effect.Kind == NpcEffectKind.Sell || effect is { Kind: NpcEffectKind.GiveItem, Asked: not null }) && data.Bundle.Agents.ContainsKey(npc) && !TakenBySomeState(data, npc, NpcHostEvents.Of(npc, NpcHostEvents.WontSell)))
            {
                problems.Add($"{GameFiles.HostEvents}: {npc}'s '{hostEvent}' sells, and no state of agents/{npc}.json takes '{NpcHostEvents.Of(npc, NpcHostEvents.WontSell)}' to say it sells another item.");
            }

            if (effect.Kind == NpcEffectKind.Sell && data.Bundle.Agents.ContainsKey(npc) && !TakenBySomeState(data, npc, NpcHostEvents.Of(npc, NpcHostEvents.NoneAsked)))
            {
                problems.Add($"{GameFiles.HostEvents}: {npc}'s '{hostEvent}' sells, and no state of agents/{npc}.json takes '{NpcHostEvents.Of(npc, NpcHostEvents.NoneAsked)}' to answer a request for none.");
            }

            if (effect.Kind is NpcEffectKind.Sell or NpcEffectKind.Buy && data.Bundle.Agents.ContainsKey(npc) && !TakenBySomeState(data, npc, NpcHostEvents.Of(npc, NpcHostEvents.NoRoom)))
            {
                problems.Add($"{GameFiles.HostEvents}: {npc}'s '{hostEvent}' {(effect.Kind == NpcEffectKind.Sell ? "sells" : "buys")}, and no state of agents/{npc}.json takes '{NpcHostEvents.Of(npc, NpcHostEvents.NoRoom)}' to say the bag is full.");
            }

            if (effect.Kind == NpcEffectKind.Buy && data.Bundle.Agents.ContainsKey(npc))
            {
                if (!TakenBySomeState(data, npc, NpcHostEvents.Of(npc, NpcHostEvents.CantSell)))
                {
                    problems.Add($"{GameFiles.HostEvents}: {npc}'s '{hostEvent}' buys, and no state of agents/{npc}.json takes '{NpcHostEvents.Of(npc, NpcHostEvents.CantSell)}' to say the learner has none to sell.");
                }

                if (!TakenBySomeState(data, npc, NpcHostEvents.Of(npc, NpcHostEvents.WontBuy)))
                {
                    problems.Add($"{GameFiles.HostEvents}: {npc}'s '{hostEvent}' buys, and no state of agents/{npc}.json takes '{NpcHostEvents.Of(npc, NpcHostEvents.WontBuy)}' to say it does not buy another item.");
                }

                if (!TakenBySomeState(data, npc, NpcHostEvents.Of(npc, NpcHostEvents.NoneOffered)))
                {
                    problems.Add($"{GameFiles.HostEvents}: {npc}'s '{hostEvent}' buys, and no state of agents/{npc}.json takes '{NpcHostEvents.Of(npc, NpcHostEvents.NoneOffered)}' to answer an offer of none.");
                }
            }

            if (effect.Kind == NpcEffectKind.SellPlot && data.Bundle.Agents.TryGetValue(npc, out var seller))
            {
                CheckSellPlot(data, npc, hostEvent, seller, problems);
            }
        }

        foreach (var lesson in data.Lessons.Lessons)
        {
            foreach (var step in lesson.Steps.Where(step => step.PointPlace is { } place && !places.Contains(place)))
            {
                problems.Add($"{LessonBook.Folder}{lesson.Id}.json: the step '{step.Id}' points at the place '{step.PointPlace}', which is not a point of the scene.");
            }

            foreach (var step in lesson.Steps.Where(static step => step.PointWhile is not null))
            {
                var parts = step.PointWhile!.Split('.');
                if (!data.Objectives.Objectives.Any(o => string.Equals(o.Id, parts[0], StringComparison.Ordinal) && o.Steps.Any(s => string.Equals(s.Id, parts[1], StringComparison.Ordinal))))
                {
                    problems.Add($"{LessonBook.Folder}{lesson.Id}.json: the step '{step.Id}' has pointWhile '{step.PointWhile}', which is not a step of an objective.");
                }
            }
        }
    }

    // Z16: a step (or a check item) that expects a slot value or a word beyond its intent expects what its own phrase holds: the phrase's Spanish, read at the step's prompt, has that slot
    // value (qty=15) or a word of that lemma (barato). Otherwise the step could never be answered with its own phrase.
    private static void CheckExpectedValues(GameData data, List<string> problems)
    {
        TypedUtteranceEvaluator? reader = null;
        string? Hold(string phraseId, string promptId, string? slot, string? word)
        {
            if (data.Phrases.Find(phraseId) is not { } row || !data.Bundle.Prompts.TryGetValue(promptId, out var prompt))
            {
                return null; // the missing phrase or prompt is another check's problem
            }

            reader ??= new TypedUtteranceEvaluator(data.Bundle);
            var analysis = reader.Analyze(row.Spanish, prompt);
            if (slot is not null && AnswerReadings.WrongSlot(analysis.Verdict.Slots, slot) is { } said)
            {
                return $"expects the slot value {slot}, and its phrase '{phraseId}' (“{row.Spanish}”) reads {said} there";
            }

            if (word is not null && AnswerReadings.WrongWord(analysis.Words is { } resolved ? GuideWord.From(resolved) : null, word) is not null)
            {
                return $"expects the word '{word}', and its phrase '{phraseId}' (“{row.Spanish}”) has none of that lemma";
            }

            return null;
        }

        foreach (var lesson in data.Lessons.Lessons)
        {
            foreach (var step in lesson.Steps.Where(static step => step.Phrase is not null && (step.Slot is not null || step.Word is not null)))
            {
                if (Hold(step.Phrase!, step.Prompt ?? string.Empty, step.Slot, step.Word) is { } problem)
                {
                    problems.Add($"{LessonBook.Folder}{lesson.Id}.json: the step '{step.Id}' {problem}.");
                }
            }
        }

        foreach (var item in data.Checks.Where(static item => item.Kind == CheckItemKind.Production && (item.Slot is not null || item.Word is not null)))
        {
            if (Hold(item.Phrase, item.Prompt, item.Slot, item.Word) is { } problem)
            {
                problems.Add($"{GameFiles.Checks}: the item '{item.Id}' {problem}.");
            }
        }
    }

    // village-plan 3.9, V08 (D-game-22 (b)): the bundle's ceiling is A2 (the gate's lint), and each lesson promises its own level. The lists hold lemmas, so a
    // form's tense is invisible to them: the tenses the lesson's verbs and steps name are checked against the level too.
    private static void CheckLessonLevels(GameData data, List<string> problems)
    {
        foreach (var lesson in data.Lessons.Lessons)
        {
            var file = LessonBook.Folder + lesson.Id + ".json";
            var tenses = LessonLevels.TensesAt(lesson.Level);
            var allowed = string.Join(", ", tenses);
            foreach (var form in lesson.TaughtVerbs.Where(form => !tenses.Contains(form.Tense, StringComparer.Ordinal)))
            {
                problems.Add($"{file}: the {lesson.Level} lesson declares the verb form {form.Lemma} {form.Person} {form.Number} {form.Tense}; an {lesson.Level} lesson teaches {allowed}.");
            }

            foreach (var step in lesson.Steps.Where(step => step.Tense is { } tense && !tenses.Contains(tense, StringComparer.Ordinal)))
            {
                problems.Add($"{file}: the {lesson.Level} lesson's step '{step.Id}' expects the tense {step.Tense}; an {lesson.Level} lesson teaches {allowed}.");
            }

            if (!data.Bundle.Cefr.ContainsKey(lesson.Level))
            {
                problems.Add($"{file}: the lesson is {lesson.Level}, and the bundle has no list of that level (cefr/{lesson.Level}.txt).");
                continue;
            }

            problems.AddRange(WordsAboveLevel(data, lesson, file));
        }
    }

    // The lemmas of a lesson's Spanish above the level each text is held to, one problem for each text and lemma, in the order of the steps (the prompts last).
    // The phrases, the lines and the prompts' text are what the lesson teaches and says, held to its level; a phrase's variants are what the learner may say
    // instead, which the lesson does not teach, so they are held to the bundle's ceiling, as the core's lint holds an answer set's aliases to none. The texts are
    // lemmatized by the core's CefrChecker exactly as the lint lemmatizes the dialogue and the prompts' text: the phrases, the variants and the lines as the
    // lines of a pool of plain text, the prompts as prompts.
    private static List<string> WordsAboveLevel(GameData data, LessonDefinition lesson, string file)
    {
        var bundle = data.Bundle;
        var texts = new List<(string What, string Text, string Level)>();
        var prompts = new SortedDictionary<string, PromptSpec>(StringComparer.Ordinal);
        void Add(string what, string text, string level)
        {
            var known = texts.FindIndex(known => string.Equals(known.Text, text, StringComparison.Ordinal));
            if (known < 0)
            {
                texts.Add((what, text, level));
            }
            else if (string.CompareOrdinal(level, texts[known].Level) < 0)
            {
                texts[known] = (what, text, level); // the same words said by the lesson and allowed as a variant: the stricter level
            }
        }

        foreach (var step in lesson.Steps)
        {
            var asked = step.Candidates is { } candidates
                ? candidates.Select(static c => (Phrase: (string?)c.Phrase, Line: (SpeechLine?)c.Line, Prompt: (string?)c.Prompt))
                : [(step.Phrase, step.Line, step.Prompt)];
            foreach (var (phrase, line, prompt) in asked)
            {
                if (phrase is not null && data.Phrases.Find(phrase) is { } row)
                {
                    // Z03: a phrase that carries the player's name (Z02) is held to its level without the name: a name is never graded, whatever the player chose.
                    string Held(string text) => row.NamesPlayer ? text.Replace(data.Locale.Player, string.Empty, StringComparison.Ordinal) : text;
                    Add($"the phrase '{row.Id}'", Held(row.Spanish), lesson.Level);
                    foreach (var variant in row.Variants)
                    {
                        Add($"a variant of the phrase '{row.Id}'", Held(variant), LessonLevels.Ceiling);
                    }
                }

                if (line is not null)
                {
                    Add($"the line '{line.LineId}'", line.Text, lesson.Level);
                }

                if (prompt is not null && bundle.Prompts.TryGetValue(prompt, out var spec) && !string.IsNullOrWhiteSpace(spec.Text))
                {
                    prompts.TryAdd(prompt, spec);
                }
            }
        }

        var found = new List<(int Order, string Problem)>();
        foreach (var level in texts.Select(static t => t.Level).Append(lesson.Level).Distinct(StringComparer.Ordinal).Where(bundle.Cefr.ContainsKey))
        {
            var held = texts.Select(static (text, index) => (text.Text, text.Level, Index: index)).Where(t => string.Equals(t.Level, level, StringComparison.Ordinal)).ToList();
            var catalog = held.Count == 0
                ? DialogueCatalog.Empty
                : new DialogueCatalog([new(lesson.Id, new VariantPool(lesson.Id, held.Select(static t => new DialogueTemplate(t.Index.ToString(CultureInfo.InvariantCulture), t.Text)).ToList()))]);
            var atLessonLevel = string.Equals(level, lesson.Level, StringComparison.Ordinal);
            var report = CefrChecker.Check(catalog, bundle.Lexicon, bundle.Language, CefrChecker.AllowedLemmas(bundle.Cefr, level), level, atLessonLevel ? prompts : null);
            var lists = bundle.Cefr.Keys.Where(key => string.CompareOrdinal(key, level) <= 0).Order(StringComparer.Ordinal).Select(static key => $"cefr/{key}.txt").ToList();
            var notListed = lists.Count == 1 ? $"not in {lists[0]}" : $"in none of {string.Join(", ", lists)}";
            string Says(string text, string what, CefrMissingLemma missing) =>
                $"{file}: the {lesson.Level} lesson says “{text}” ({what}), and '{missing.Lemma}'{(missing.InLexicon ? string.Empty : " (not in the lexicon)")} is above {level.ToUpperInvariant()} ({notListed}).";

            foreach (var missing in report.Missing)
            {
                foreach (var index in missing.LineIds.Select(static id => int.Parse(id, CultureInfo.InvariantCulture)))
                {
                    found.Add((index, Says(texts[index].Text, texts[index].What, missing)));
                }
            }

            var promptOrder = prompts.Keys.ToList();
            foreach (var missing in report.Prompts?.Missing ?? [])
            {
                foreach (var prompt in missing.LineIds)
                {
                    found.Add((texts.Count + promptOrder.IndexOf(prompt), Says(prompts[prompt].Text!, $"the prompt '{prompt}'", missing)));
                }
            }
        }

        return found.OrderBy(static f => f.Order).ThenBy(static f => f.Problem, StringComparer.Ordinal).Select(static f => f.Problem).ToList();
    }

    // V03: an order is brought to one of the NPCs, and every state of its agent thanks the player for it (the opening is <npc>.delivered whatever the state; a state
    // that did not take it would leave the goods with the player and the order open).
    private static void CheckOrder(GameData data, ObjectiveSpec objective, string file, List<string> problems)
    {
        if (objective.DeliverTo is not { } npc)
        {
            return;
        }

        if (data.Npcs.Find(npc) is null || !data.Bundle.Agents.TryGetValue(npc, out var machine))
        {
            problems.Add($"{file}: the order is brought to '{npc}', which is not one of the NPCs.");
            return;
        }

        var delivered = NpcHostEvents.Of(npc, NpcHostEvents.Delivered);
        foreach (var state in machine.Definition.States.Where(state => !state.Transitions.Any(t => string.Equals(t.OnHostEvent, delivered, StringComparison.Ordinal))))
        {
            problems.Add($"{file}: the order is brought to '{npc}', and the state '{state.Id}' of agents/{npc}.json does not take '{delivered}' to thank the player.");
        }

        CheckHandOver(data, objective, npc, machine, file, problems);
        CheckOrderOffer(data, npc, machine, file, problems);

        // V13: the lesson an order names as the one that tells it keeps the order back until its step that waits for the delivery, so it must have that step (Z08: unless it names a lessonStep and only gives the order).
        if (objective.Lesson is { } lesson)
        {
            var told = data.Lessons.Find(lesson);
            if (told is null)
            {
                problems.Add($"{file}: the order names the lesson '{lesson}', which is not one of the lessons.");
            }
            else if (objective.LessonStep is null && !told.Steps.Any(step => step is { Type: LessonStepType.Do, Trigger: { Event: WorldEvents.OrderDelivered } trigger }
                && string.Equals(trigger.Npc, npc, StringComparison.Ordinal) && string.Equals(trigger.Detail, objective.Id, StringComparison.Ordinal))) // Z08: a lesson that only gives the order (lessonStep) has no delivery step: the goods are far from its NPC (el-pueblo)
            {
                problems.Add($"{file}: the order names the lesson '{lesson}', which has no do step that waits for its delivery (order_delivered at '{npc}' with the detail '{objective.Id}').");
            }

            // Issue #54: the step that gives the order is a step of that lesson, before the one that waits for the delivery.
            if (told is not null && objective.LessonStep is { } stepId)
            {
                var at = told.Steps.ToList().FindIndex(step => string.Equals(step.Id, stepId, StringComparison.Ordinal));
                var waits = told.Steps.ToList().FindIndex(step => step is { Type: LessonStepType.Do, Trigger: { Event: WorldEvents.OrderDelivered } trigger } && string.Equals(trigger.Detail, objective.Id, StringComparison.Ordinal));
                if (at < 0)
                {
                    problems.Add($"{file}: lessonStep names '{stepId}', which is not a step of the lesson '{lesson}'.");
                }
                else if (waits >= 0 && at >= waits)
                {
                    problems.Add($"{file}: lessonStep '{stepId}' comes at or after the step of '{lesson}' that waits for the delivery, so the order could not be delivered before it is given.");
                }
            }
        }
    }

    // Y11: the NPC that sells the plot answers each of the sale's misses (the worker raises them before the session changes anything: a sale the world cannot make is never said done),
    // and offers the stake and the plot when the talk opens: its initial state takes <npc>.offer_stake into offering_stake and <npc>.offer_plot into offering_plot, each of which goes back
    // to the initial state on <npc>.offer_gone and waits at a prompt that takes confirm and deny.
    private static void CheckSellPlot(GameData data, string npc, string hostEvent, AgentStateMachine machine, List<string> problems)
    {
        var missing = new[] { NpcHostEvents.AlreadyOwned, NpcHostEvents.NoPlot, NpcHostEvents.NoStake, NpcHostEvents.CantPay, NpcHostEvents.NoRoom }
            .Where(miss => !TakenBySomeState(data, npc, NpcHostEvents.Of(npc, miss)));
        foreach (var miss in missing)
        {
            problems.Add($"{GameFiles.HostEvents}: {npc}'s '{hostEvent}' sells the plot, and no state of agents/{npc}.json takes '{NpcHostEvents.Of(npc, miss)}' to say why it did not.");
        }

        var definition = machine.Definition;
        var initial = definition.States.FirstOrDefault(state => string.Equals(state.Id, definition.InitialState, StringComparison.Ordinal));
        var file = $"{GameFiles.HostEvents} ({npc}'s '{hostEvent}')";
        foreach (var (offer, stateId) in new[] { (NpcHostEvents.OfferStake, NpcHostEvents.StakeOfferState), (NpcHostEvents.OfferPlot, NpcHostEvents.PlotOfferState) })
        {
            var offered = NpcHostEvents.Of(npc, offer);
            if (initial is null || !initial.Transitions.Any(t => string.Equals(t.OnHostEvent, offered, StringComparison.Ordinal) && string.Equals(t.To, stateId, StringComparison.Ordinal)))
            {
                problems.Add($"{file}: the initial state of agents/{npc}.json does not take '{offered}' into '{stateId}'.");
            }

            if (definition.States.FirstOrDefault(state => string.Equals(state.Id, stateId, StringComparison.Ordinal)) is not { } offering)
            {
                problems.Add($"{file}: agents/{npc}.json has no state '{stateId}' to wait in for the answer to its offer.");
                continue;
            }

            var gone = NpcHostEvents.Of(npc, NpcHostEvents.OfferGone);
            if (!offering.Transitions.Any(t => string.Equals(t.OnHostEvent, gone, StringComparison.Ordinal) && string.Equals(t.To, definition.InitialState, StringComparison.Ordinal)))
            {
                problems.Add($"{file}: the state '{stateId}' of agents/{npc}.json does not take '{gone}' back to '{definition.InitialState}'.");
            }

            if (data.Npcs.Find(npc) is not { } entry || !entry.Prompts.TryGetValue(stateId, out var prompt) || !data.Bundle.Prompts.TryGetValue(prompt, out var spec))
            {
                problems.Add($"{file}: game/npcs/{npc}.json maps no bundle prompt to the state '{stateId}'.");
                continue;
            }

            foreach (var intent in new[] { "confirm", "deny" }.Where(intent => !spec.AllowedIntentIds.Contains(intent, StringComparer.Ordinal)))
            {
                problems.Add($"{file}: the prompt '{prompt}' the state '{stateId}' waits at does not take the intent '{intent}'.");
            }
        }
    }

    // Issue #54: an order is offered when the talk opens and given by a «sí». The NPC's initial state takes <npc>.offer_order into its offering_order state, which raises
    // <npc>.accept_order on one answer and <npc>.decline_order on another, goes back on <npc>.offer_gone, and waits at a prompt that takes confirm and deny.
    private static void CheckOrderOffer(GameData data, string npc, AgentStateMachine machine, string file, List<string> problems)
    {
        var definition = machine.Definition;
        var offer = NpcHostEvents.Of(npc, NpcHostEvents.OfferOrder);
        var initial = definition.States.FirstOrDefault(state => string.Equals(state.Id, definition.InitialState, StringComparison.Ordinal));
        if (initial is null || !initial.Transitions.Any(t => string.Equals(t.OnHostEvent, offer, StringComparison.Ordinal) && string.Equals(t.To, NpcHostEvents.OrderOfferState, StringComparison.Ordinal)))
        {
            problems.Add($"{file}: the order is offered when the talk opens, and the initial state of agents/{npc}.json does not take '{offer}' into '{NpcHostEvents.OrderOfferState}'.");
        }

        if (definition.States.FirstOrDefault(state => string.Equals(state.Id, NpcHostEvents.OrderOfferState, StringComparison.Ordinal)) is not { } offering)
        {
            problems.Add($"{file}: agents/{npc}.json has no state '{NpcHostEvents.OrderOfferState}' to wait in for the answer to its offer.");
            return;
        }

        foreach (var what in new[] { NpcHostEvents.AcceptOrder, NpcHostEvents.DeclineOrder })
        {
            var raised = NpcHostEvents.Of(npc, what);
            if (!offering.Transitions.Any(t => t.Actions.Any(a => string.Equals(a.HostEvent, raised, StringComparison.Ordinal))))
            {
                problems.Add($"{file}: the state '{NpcHostEvents.OrderOfferState}' of agents/{npc}.json raises '{raised}' on no answer.");
            }
        }

        var gone = NpcHostEvents.Of(npc, NpcHostEvents.OfferGone);
        if (!offering.Transitions.Any(t => string.Equals(t.OnHostEvent, gone, StringComparison.Ordinal) && string.Equals(t.To, definition.InitialState, StringComparison.Ordinal)))
        {
            problems.Add($"{file}: the state '{NpcHostEvents.OrderOfferState}' of agents/{npc}.json does not take '{gone}' back to '{definition.InitialState}'.");
        }

        var entry = data.Npcs.Find(npc)!;
        if (!entry.Prompts.TryGetValue(NpcHostEvents.OrderOfferState, out var prompt) || !data.Bundle.Prompts.TryGetValue(prompt, out var spec))
        {
            problems.Add($"{file}: game/npcs/{npc}.json maps no bundle prompt to the state '{NpcHostEvents.OrderOfferState}'.");
            return;
        }

        foreach (var intent in new[] { "confirm", "deny" }.Where(intent => !spec.AllowedIntentIds.Contains(intent, StringComparer.Ordinal)))
        {
            problems.Add($"{file}: the prompt '{prompt}' the order is offered at does not take the intent '{intent}'.");
        }
    }

    // Issue #42: an order handed over in Spanish is asked for when the talk opens, answered at the NPC's receiving prompt, and modelled by the card of that prompt.
    private static void CheckHandOver(GameData data, ObjectiveSpec objective, string npc, AgentStateMachine machine, string file, List<string> problems)
    {
        if (objective.HandOverNouns is not { } nouns)
        {
            return;
        }

        foreach (var noun in nouns.Where(noun => data.Nouns.ForLemma(noun) is null))
        {
            problems.Add($"{file}: handOver names '{noun}', which is not a catalogue noun (game/nouns.json).");
        }

        var ready = NpcHostEvents.Of(npc, NpcHostEvents.OrderReady);
        foreach (var state in machine.Definition.States.Where(state => !string.Equals(state.Id, NpcHostEvents.TeachingState, StringComparison.Ordinal)
            && !state.Transitions.Any(t => string.Equals(t.OnHostEvent, ready, StringComparison.Ordinal) && string.Equals(t.To, NpcHostEvents.ReceivingState, StringComparison.Ordinal))))
        {
            problems.Add($"{file}: the order is handed over in Spanish, and the state '{state.Id}' of agents/{npc}.json does not take '{ready}' into '{NpcHostEvents.ReceivingState}'.");
        }

        var entry = data.Npcs.Find(npc)!;
        if (!entry.Prompts.TryGetValue(NpcHostEvents.ReceivingState, out var prompt) || !data.Bundle.Prompts.TryGetValue(prompt, out var spec))
        {
            problems.Add($"{file}: the order is handed over in Spanish, and game/npcs/{npc}.json maps no bundle prompt to the state '{NpcHostEvents.ReceivingState}'.");
            return;
        }

        if (!spec.AllowedIntentIds.Contains("hand_over", StringComparer.Ordinal))
        {
            problems.Add($"{file}: the prompt '{prompt}' the order is handed over at does not take the intent 'hand_over'.");
        }

        if (!data.Npcs.FocusAt(prompt).Select(data.Phrases.Find).Any(row => row is { IsLearnerPhrase: true, Intent: "hand_over" }))
        {
            problems.Add($"{file}: the prompt '{prompt}' practises no learner phrase of 'hand_over' (game/npcs/{npc}.json focus), so the hand-over has no card to model it.");
        }
    }

    // Whether a state of the NPC's agent has a transition on the host event (onHostEvent).
    private static bool TakenBySomeState(GameData data, string npc, string hostEvent) =>
        data.Bundle.Agents.TryGetValue(npc, out var machine)
        && machine.Definition.States.SelectMany(static state => state.Transitions).Any(t => string.Equals(t.OnHostEvent, hostEvent, StringComparison.Ordinal));

    // Schema 2 (village-plan V01): what the NPC file says the NPC does. Before it, an NPC the code did not know waited on the mayor's prompt and opened with his
    // greeting, with no error; now a missing or unknown prompt, an opening event no state takes and a voice with no name are problems.
    private static void CheckNpcBehaviour(GameData data, NpcEntry npc, string file, List<string> problems)
    {
        data.Bundle.Agents.TryGetValue(npc.Id, out var machine);
        var states = machine?.Definition.States.Select(static state => state.Id).ToHashSet(StringComparer.Ordinal);
        if (npc.Prompts.Count == 0)
        {
            problems.Add($"{file}: the NPC has no prompts (prompts: the prompt it waits on in each state of its agent).");
        }

        var named = npc.Prompts.Select(static pair => (State: pair.Key, Prompt: pair.Value)).ToList();
        if (npc.ReviewPrompt is { } review)
        {
            named.Add((NpcEntry.ReviewKey, review));
        }

        foreach (var (state, prompt) in named)
        {
            if (!data.Bundle.Prompts.TryGetValue(prompt, out var spec))
            {
                problems.Add($"{file}: the prompts name '{prompt}' at '{state}', which is not a prompt of the bundle.");
            }
            else if (!string.Equals(spec.AgentId ?? NpcService.GuideAgent, npc.Id, StringComparison.Ordinal))
            {
                problems.Add($"{file}: the prompts name '{prompt}' at '{state}', which is the prompt of '{spec.AgentId ?? NpcService.GuideAgent}', not of this NPC.");
            }

            if (states is not null && !string.Equals(state, NpcEntry.ReviewKey, StringComparison.Ordinal) && !states.Contains(state))
            {
                problems.Add($"{file}: the prompts name the state '{state}', which agents/{npc.Id}.json does not have.");
            }
        }

        if (machine is not null && npc.Prompts.Count > 0 && !npc.Prompts.ContainsKey(machine.Definition.InitialState))
        {
            problems.Add($"{file}: the prompts name none for the initial state '{machine.Definition.InitialState}', which a state with none of its own waits on.");
        }

        var takes = machine?.Definition.States.SelectMany(static state => state.Transitions).Select(static t => t.OnHostEvent).OfType<string>().ToHashSet(StringComparer.Ordinal);
        if (npc.Opening.Event is { } opening && takes is not null && !takes.Contains(opening))
        {
            problems.Add($"{file}: the opening event '{opening}' is taken by no state of agents/{npc.Id}.json (onHostEvent), so the talk would open with the prompt's text.");
        }

        if (npc.Patience is { } patience)
        {
            if (patience.Misses < 1 || patience.AfterHelp < 1)
            {
                problems.Add(string.Create(CultureInfo.InvariantCulture, $"{file}: the patience's misses ({patience.Misses}) and afterHelp ({patience.AfterHelp}) must both be 1 or more."));
            }
            else if (patience.AfterHelp > patience.Misses)
            {
                problems.Add(string.Create(CultureInfo.InvariantCulture, $"{file}: the patience's afterHelp ({patience.AfterHelp}) is more than its misses ({patience.Misses}); help can only shorten the wait."));
            }

            if (takes is not null && !takes.Contains(patience.Event))
            {
                problems.Add($"{file}: the patience's event '{patience.Event}' is taken by no state of agents/{npc.Id}.json (onHostEvent), so the NPC could not fail forward.");
            }

            if (!npc.Prompts.Values.Append(npc.ReviewPrompt).Contains(patience.Prompt, StringComparer.Ordinal))
            {
                problems.Add($"{file}: the patience applies at '{patience.Prompt}', which is not one of the NPC's prompts.");
            }
        }

        if (npc.Voice is not { } voice)
        {
            problems.Add($"{file}: the NPC has no voice (voice: the Kokoro speaker and name its lines are recorded with).");
        }
        else if (voice.Name.Length == 0)
        {
            problems.Add(string.Create(CultureInfo.InvariantCulture, $"{file}: the voice (speaker {voice.Speaker}) has no name."));
        }

        foreach (var lemma in npc.KeyWords.Where(lemma => data.Nouns.ForLemma(lemma) is null))
        {
            problems.Add($"{file}: the key word '{lemma}' is not a catalogue noun.");
        }

        foreach (var pool in npc.AcknowledgementPools.Where(pool => !data.Bundle.Dialogue.Pools.ContainsKey(pool)))
        {
            problems.Add($"{file}: the acknowledgement pool '{pool}' is not a dialogue pool of the bundle.");
        }

        // E07: an NPC that answers the weather has a pool for every dialogue key the weather's kinds carry, so a kind added later cannot ship without its line.
        if (npc.WeatherAnswers.Count > 0)
        {
            foreach (var kind in data.Weather.Kinds)
            {
                if (kind.Say is not { } say)
                {
                    problems.Add($"{GameFiles.Weather}: the kind '{kind.Id}' has no 'say', and {file} answers the weather ({string.Join(", ", npc.WeatherAnswers)}).");
                    continue;
                }

                foreach (var key in new[] { say.Day, say.Night }.Distinct(StringComparer.Ordinal).Where(key => NpcTurnRules.PoolSaidOn(data.Bundle, npc.Id, NpcTurnRules.WeatherEvent(npc.Id, key)) is not { } pool || !data.Bundle.Dialogue.Pools.ContainsKey(pool)))
                {
                    problems.Add($"{file}: the weather kind '{kind.Id}' says '{key}', but no transition of agents/{npc.Id}.json on the host event '{NpcTurnRules.WeatherEvent(npc.Id, key)}' names a dialogue pool for the NPC's answer.");
                }
            }
        }

        foreach (var (intent, reply) in npc.SlotReplies)
        {
            var pool = NpcTurnRules.PoolSaidOn(data.Bundle, npc.Id, reply.Event);
            if (pool is null || !data.Bundle.Dialogue.Pools.TryGetValue(pool, out var found))
            {
                problems.Add($"{file}: the slot reply for '{intent}' names the event '{reply.Event}', which no transition of agents/{npc.Id}.json takes with a dialogue pool.");
            }
            else if (found.Variants.Any(variant => TemplateEngine.ReferencedSlots(variant).Any(slot => !string.Equals(slot, reply.Slot, StringComparison.Ordinal))))
            {
                problems.Add($"{file}: the pool '{pool}' of the slot reply for '{intent}' names a slot other than '{reply.Slot}'.");
            }

            if (reply.Values.Count == 0 || reply.Values.Any(string.IsNullOrWhiteSpace) || reply.Values.Distinct(StringComparer.Ordinal).Count() != reply.Values.Count)
            {
                problems.Add($"{file}: the slot reply for '{intent}' needs a list of distinct values, none empty.");
            }
        }
    }

    private static void CheckScene(GameData data, List<string> problems)
    {
        const string File = GameFiles.Scene;
        var placed = data.Scene.Npcs.Select(static npc => npc.Name).ToList();
        foreach (var name in placed.Where(name => !data.Npcs.Ids.Contains(name, StringComparer.Ordinal)))
        {
            problems.Add($"{File}: the scene places the NPC '{name}', which is not one of the NPCs ({string.Join(", ", data.Npcs.Ids)}).");
        }

        foreach (var name in placed.GroupBy(static name => name, StringComparer.Ordinal).Where(static group => group.Count() > 1).Select(static group => group.Key))
        {
            problems.Add($"{File}: the scene places the NPC '{name}' more than once.");
        }

        foreach (var agent in data.Npcs.Ids.Where(agent => !placed.Contains(agent, StringComparer.Ordinal)))
        {
            problems.Add($"{File}: the scene does not place the NPC '{agent}'.");
        }

        foreach (var lesson in data.Lessons.Lessons)
        {
            foreach (var npc in lesson.Steps.SelectMany(static step => new[] { step.Npc, step.At }).Prepend(lesson.Npc).OfType<string>().Distinct(StringComparer.Ordinal))
            {
                if (!placed.Contains(npc, StringComparer.Ordinal))
                {
                    problems.Add(string.Create(CultureInfo.InvariantCulture, $"{GameFiles.Lessons}: the lesson '{lesson.Id}' is said at '{npc}', whom the scene does not place."));
                }
            }
        }
    }

    // Y01: where a sleep place's point is not in the scene the session leaves the place out, so the bundle must not name one.
    private static void CheckSleepPlaces(GameData data, List<string> problems)
    {
        var points = data.Scene.PointNames.ToHashSet(StringComparer.Ordinal);
        foreach (var place in data.Needs.SleepPlaces.Where(place => !points.Contains(place.Point)))
        {
            problems.Add($"{GameFiles.Needs}: the sleep place '{place.Id}' stands at '{place.Point}', which is not a point of game/scene.json.");
        }
    }

    // W05 (design 10.7, 10.16): the procedures, their stations and their actions. Each problem names the file and the field at fault.
    private const string StationsFile = GameFiles.Stations;
    private const string ActionsFile = GameFiles.Actions;

    /// <summary>The problems of the procedures, stations and actions alone (W05; the validator's tests build a procedure and read only its problems).</summary>
    /// <param name="data">The content.</param>
    internal static IReadOnlyList<string> ActivityProblems(GameData data)
    {
        var problems = new List<string>();
        CheckActivities(data, problems);
        return problems;
    }

    private static void CheckActivities(GameData data, List<string> problems)
    {
        CheckStations(data, problems);
        CheckActions(data, problems);
        foreach (var procedure in data.Procedures.Procedures)
        {
            CheckProcedure(data, procedure, problems);
        }
    }

    private static void CheckStations(GameData data, List<string> problems)
    {
        foreach (var station in data.Stations.Stations)
        {
            if (!data.Npcs.Ids.Contains(station.Npc, StringComparer.Ordinal))
            {
                problems.Add($"{StationsFile}: the station '{station.Id}' names the NPC '{station.Npc}', which is not one of the NPCs ({string.Join(", ", data.Npcs.Ids)}).");
            }

            if (!data.Scene.Props.Any(prop => string.Equals(prop.Name, station.Prop, StringComparison.Ordinal)))
            {
                problems.Add($"{StationsFile}: the station '{station.Id}' stands on the prop '{station.Prop}', and the scene (game/scene.json) has no prop of that name.");
            }

            foreach (var fixture in station.Fixtures.Where(fixture => data.Nouns.ForLemma(fixture.Noun) is null))
            {
                problems.Add($"{StationsFile}: the station '{station.Id}' has the fixture '{fixture.Noun}', which is not a catalogue noun (game/nouns.json).");
            }
        }
    }

    private static void CheckActions(GameData data, List<string> problems)
    {
        foreach (var verb in data.Actions.Verbs)
        {
            var forms = data.Bundle.Lexicon.EntriesForLemma(verb);
            if (forms.Count == 0)
            {
                problems.Add($"{ActionsFile}: the verb '{verb}' is not in the lexicon.");
            }
            else if (!forms.Any(static form => form.Features.Mood == LexiconSchema.Imperative && form.Features.Person == "2" && form.Features.Number == "sg"))
            {
                problems.Add($"{ActionsFile}: the verb '{verb}' has no tú imperative in the lexicon (no form with mood imp, person 2, number sg).");
            }
        }
    }

    private static void CheckProcedure(GameData data, ProcedureDefinition procedure, List<string> problems)
    {
        var file = ProcedureBook.Folder + procedure.Id + ".json";
        var station = data.Stations.Find(procedure.Station);
        if (station is null)
        {
            problems.Add($"{file}: the station '{procedure.Station}' is not one of the stations ({string.Join(", ", data.Stations.Stations.Select(static s => s.Id))}).");
        }

        if (!data.Npcs.Ids.Contains(procedure.Teacher, StringComparer.Ordinal))
        {
            problems.Add($"{file}: the teacher '{procedure.Teacher}' is not one of the NPCs.");
        }
        else if (data.Bundle.Agents.ContainsKey(procedure.Teacher))
        {
            foreach (var what in new[] { NpcHostEvents.TeachStart, NpcHostEvents.TeachEnd }.Where(what => !TakenBySomeState(data, procedure.Teacher, NpcHostEvents.Of(procedure.Teacher, what))))
            {
                problems.Add($"{file}: the teacher '{procedure.Teacher}' is listening at the station, and no state of agents/{procedure.Teacher}.json takes '{NpcHostEvents.Of(procedure.Teacher, what)}' (design 10.14).");
            }
        }

        if (!data.Bundle.Cefr.ContainsKey(procedure.Level))
        {
            problems.Add($"{file}: the procedure is {procedure.Level}, and the bundle has no list of that level (cefr/{procedure.Level}.txt).");
        }

        var items = data.Items.All.Select(static d => d.Name).ToHashSet(StringComparer.Ordinal);
        if (!items.Contains(procedure.Makes.Item))
        {
            problems.Add($"{file}: makes the item '{procedure.Makes.Item}', which is not an item.");
        }

        if (procedure.Makes.Bonus is { } bonus && bonus.FirstTimeSteps > procedure.Steps.Count)
        {
            problems.Add($"{file}: makes.bonus needs {bonus.FirstTimeSteps} steps right first time, and the procedure has {procedure.Steps.Count} steps.");
        }

        foreach (var use in procedure.Uses)
        {
            if (!items.Contains(use.Item))
            {
                problems.Add($"{file}: uses the item '{use.Item}', which is not an item.");
            }

            if (use.Leaves is { } leaves && !items.Contains(leaves))
            {
                problems.Add($"{file}: uses '{use.Item}' and leaves the item '{leaves}', which is not an item.");
            }
        }

        foreach (var id in procedure.Steps.GroupBy(static s => s.Id, StringComparer.Ordinal).Where(static g => g.Count() > 1).Select(static g => g.Key))
        {
            problems.Add($"{file}: the step id '{id}' is used twice.");
        }

        foreach (var step in procedure.Steps)
        {
            CheckStep(data, procedure, station, step, file, problems);
        }

        CheckChunks(data, procedure, file, problems);
        CheckDoesRow(data, file, "goal", procedure.Goal.Row, problems);
        CheckProcedureLevel(data, procedure, file, problems);
    }

    private static void CheckStep(GameData data, ProcedureDefinition procedure, StationDefinition? station, ProcedureStep step, string file, List<string> problems)
    {
        var where = $"{file}: the step '{step.Id}'";
        CheckDoesRow(data, file, $"step '{step.Id}'", step.Row, problems);
        if (data.Nouns.ForLemma(step.What) is not { } what)
        {
            problems.Add($"{where} acts on '{step.What}' (what), which is not a catalogue noun (game/nouns.json).");
        }
        else if (what.Items.Count == 0 && !IsFixture(station, step.What) && !IsMadeThing(procedure, step))
        {
            problems.Add($"{where}: what '{step.What}' names no item, is no fixture of the station '{procedure.Station}' and is not a thing an earlier step makes.");
        }

        var targets = new (string Field, string? Noun)[] { ("where", step.Where), ("from", step.From), ("with", step.With) };
        foreach (var (field, noun) in targets)
        {
            if (noun is not null && !IsFixture(station, noun))
            {
                problems.Add($"{where}: {field} '{noun}' is not a fixture of the station '{procedure.Station}'.");
            }
        }

        if (data.Nouns.ForLemma(step.ActUse) is null)
        {
            problems.Add($"{where} acts with '{step.ActUse}', which is not a catalogue noun (game/nouns.json).");
        }

        var verbs = data.Actions.VerbsFor(step.ActUse, step.ActOn);
        if (!verbs.Contains(step.Verb, StringComparer.Ordinal))
        {
            var listed = verbs.Count == 0 ? "no verb for that pair" : "only " + string.Join(", ", verbs) + " for it";
            problems.Add($"{where} does '{step.Verb}' with '{step.ActUse}' on '{step.ActOn}', and {ActionsFile} lists {listed}.");
        }
    }

    private static void CheckChunks(GameData data, ProcedureDefinition procedure, string file, List<string> problems)
    {
        var stepIds = procedure.Steps.Select(static s => s.Id).ToList();
        var chunkIds = new HashSet<string>(StringComparer.Ordinal);
        var inChunk = new HashSet<string>(StringComparer.Ordinal);
        foreach (var chunk in procedure.Chunks)
        {
            if (!chunkIds.Add(chunk.Id))
            {
                problems.Add($"{file}: the chunk '{chunk.Id}' is used twice.");
            }

            CheckDoesRow(data, file, $"chunk '{chunk.Id}'", chunk.Row, problems);
            if (chunk.Steps.Count == 0)
            {
                problems.Add($"{file}: the chunk '{chunk.Id}' has no steps.");
                continue;
            }

            var positions = chunk.Steps.Select(id => stepIds.IndexOf(id)).ToList();
            var unknown = chunk.Steps.Where((_, i) => positions[i] < 0).ToList();
            foreach (var id in unknown)
            {
                problems.Add($"{file}: the chunk '{chunk.Id}' names the step '{id}', which the procedure does not have.");
            }

            if (unknown.Count > 0)
            {
                continue;
            }

            if (Enumerable.Range(1, positions.Count - 1).Any(i => positions[i] != positions[i - 1] + 1))
            {
                problems.Add($"{file}: the chunk '{chunk.Id}' does not hold contiguous steps (its steps are {string.Join(", ", chunk.Steps)}).");
            }

            foreach (var id in chunk.Steps.Where(id => !inChunk.Add(id)))
            {
                problems.Add($"{file}: the step '{id}' belongs to two chunks.");
            }
        }
    }

    // A does row (PHRASES.md, the kind of an instruction an NPC gives): a row of the sheet, of kind does, whose audio lines are in the speech index.
    private static void CheckDoesRow(GameData data, string file, string what, string row, List<string> problems)
    {
        var phrase = data.Phrases.Find(row);
        if (phrase is null)
        {
            problems.Add($"{file}: the {what} names the row '{row}', which is not a row of the phrase sheet (content/PHRASES.md).");
            return;
        }

        if (!string.Equals(phrase.Says, "does", StringComparison.Ordinal))
        {
            problems.Add($"{file}: the {what} names the row '{row}', which is a '{phrase.Says}' row, not a does row.");
            return;
        }

        if (phrase.AudioLineIds.Count == 0)
        {
            problems.Add($"{file}: the {what} names the does row '{row}', which names no audio line.");
        }

        foreach (var line in phrase.AudioLineIds.Where(line => !data.Speech.Any(speech => string.Equals(speech.LineId, line, StringComparison.Ordinal))))
        {
            problems.Add($"{file}: the {what} names the does row '{row}', whose audio line '{line}' is not in the speech index (not recorded in the bundle).");
        }
    }

    // The Spanish of a procedure's does rows (the steps', the chunks' and the goal's) keeps to its level, lemma by lemma, as a lesson's does (V08).
    private static void CheckProcedureLevel(GameData data, ProcedureDefinition procedure, string file, List<string> problems)
    {
        if (!data.Bundle.Cefr.ContainsKey(procedure.Level))
        {
            return;
        }

        var rows = procedure.Rows.Select(row => data.Phrases.Find(row)).OfType<PhraseRow>().Where(static row => string.Equals(row.Says, "does", StringComparison.Ordinal)).ToList();
        if (rows.Count == 0)
        {
            return;
        }

        var templates = rows.Select(static (row, index) => new DialogueTemplate(index.ToString(CultureInfo.InvariantCulture), row.Spanish)).ToList();
        var catalog = new DialogueCatalog([new(procedure.Id, new VariantPool(procedure.Id, templates))]);
        var report = CefrChecker.Check(catalog, data.Bundle.Lexicon, data.Bundle.Language, CefrChecker.AllowedLemmas(data.Bundle.Cefr, procedure.Level), procedure.Level, null);
        var lists = data.Bundle.Cefr.Keys.Where(key => string.CompareOrdinal(key, procedure.Level) <= 0).Order(StringComparer.Ordinal).Select(static key => $"cefr/{key}.txt");
        foreach (var missing in report.Missing)
        {
            foreach (var index in missing.LineIds.Select(static id => int.Parse(id, CultureInfo.InvariantCulture)))
            {
                var row = rows[index];
                problems.Add($"{file}: the {procedure.Level} procedure says “{row.Spanish}” ({row.Id}), and '{missing.Lemma}'{(missing.InLexicon ? string.Empty : " (not in the lexicon)")} is above {procedure.Level.ToUpperInvariant()} (not in {string.Join(", ", lists)}).");
            }
        }
    }

    private static bool IsFixture(StationDefinition? station, string noun) => station is not null && station.HasFixture(noun);

    // A thing the steps make (W10, the dough): a catalogue noun with no item that the step acts with itself, after an earlier step that works with a tool (the mixing makes it).
    private static bool IsMadeThing(ProcedureDefinition procedure, ProcedureStep step) =>
        string.Equals(step.ActUse, step.What, StringComparison.Ordinal) && procedure.Steps.TakeWhile(s => !string.Equals(s.Id, step.Id, StringComparison.Ordinal)).Any(static s => s.With is not null);

    private static void CheckDiary(GameData data, List<string> problems)
    {
        foreach (var rule in data.Diary.Activities)
        {
            if (DiaryKinds.Find(rule.Kind) is null)
            {
                problems.Add($"{GameFiles.Diary}: verb '{rule.Verb}' names unknown diary event kind '{rule.Kind}'.");
            }
        }

        if (!data.Bundle.Prompts.ContainsKey(data.Diary.FollowUpPrompt))
        {
            problems.Add($"{GameFiles.Diary}: followUpPrompt '{data.Diary.FollowUpPrompt}' is not a prompt of the bundle.");
        }
    }
}
