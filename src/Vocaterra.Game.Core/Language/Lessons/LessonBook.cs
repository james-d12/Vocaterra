using System.Globalization;
using System.Text.Json;
using Vocaterra.Game.Core.Content;
using Vocaterra.Game.Core.Event;
using Vocaterra.Game.Core.Language.Phrases;
using Vocaterra.Game.Core.Language.Speech;
using Vocaterra.Game.Core.Language.Words;
using Vocaterra.Game.Core.Npc;
using Vocaterra.Nlp.Content;
using Vocaterra.Nlp.Core.Prompts;

namespace Vocaterra.Game.Core.Language.Lessons;

/// <summary>The kinds of lesson step (S16, <c>docs/game/scenario-plan.md</c> section 8).</summary>
public enum LessonStepType
{
    /// <summary><c>explain</c>: English text only; the learner reads it and continues.</summary>
    Explain,

    /// <summary><c>model</c>: the NPC says a Spanish line (its pre-rendered WAV plays) with its meaning under it; the learner continues.</summary>
    Model,

    /// <summary><c>listen</c>: the NPC says a line and the learner picks what it means among a few English options.</summary>
    Listen,

    /// <summary><c>repeat</c>: the learner says a phrase with its card and audio up: a supported use.</summary>
    Repeat,

    /// <summary><c>answer</c>: the NPC says a line and the learner answers it with a phrase, with no card: a real turn through the core at a bundle prompt.</summary>
    Answer,

    /// <summary><c>do</c>: the learner does something in the world (picks something up); the step waits on the world event the game raises for it.</summary>
    Do,

    /// <summary><c>recap</c>: English text and the phrases practised so far; the learner continues.</summary>
    Recap,

    /// <summary>
    /// <c>review</c> (X06, R07): an earlier lesson's phrase comes back. The step lists candidates (a phrase and the NPC's line that asks it); at run time the runner asks
    /// the most overdue of those that are due (<see cref="PhraseProgress.DuePhrases"/>) as an answer step, with the help of the phrase's own rung, and skips the step
    /// when none is due. It is never judged for a person or a tense.
    /// </summary>
    Review,
}

/// <summary>
/// One phrase a <c>review</c> step may ask (X06, R07): the phrase of an earlier lesson, the line its NPC says to ask it (an existing speech line of the step's NPC), what the
/// line means (the line's own text in the locale, <c>line.&lt;id&gt;</c>) and the prompt the answer is evaluated at. No new Spanish: the line and the phrase are ones the game already has.
/// </summary>
/// <param name="Phrase">The phrase sheet's id of the phrase the learner says.</param>
/// <param name="Prompt">The bundle prompt the turn is evaluated at.</param>
/// <param name="Line">The pre-rendered line the NPC says.</param>
/// <param name="Translation">What the line means, in English.</param>
public sealed record ReviewCandidate(string Phrase, string Prompt, SpeechLine Line, string Translation);

/// <summary>The wire names of the lesson step types, as <c>game/lessons.json</c> and the session log spell them.</summary>
public static class LessonStepTypes
{
    /// <summary>The wire name of a step type: <c>explain</c>, <c>model</c>, <c>listen</c>, <c>repeat</c>, <c>answer</c>, <c>do</c>, <c>recap</c> or <c>review</c>.</summary>
    /// <param name="type">The type.</param>
    public static string Of(LessonStepType type) => type switch
    {
        LessonStepType.Explain => "explain",
        LessonStepType.Model => "model",
        LessonStepType.Listen => "listen",
        LessonStepType.Repeat => "repeat",
        LessonStepType.Answer => "answer",
        LessonStepType.Do => "do",
        LessonStepType.Recap => "recap",
        LessonStepType.Review => "review",
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Unknown lesson step type."),
    };

    /// <summary>The step type a wire name stands for, or <see langword="null"/>.</summary>
    /// <param name="name">The wire name.</param>
    public static LessonStepType? Parse(string name) => name switch
    {
        "explain" => LessonStepType.Explain,
        "model" => LessonStepType.Model,
        "listen" => LessonStepType.Listen,
        "repeat" => LessonStepType.Repeat,
        "answer" => LessonStepType.Answer,
        "do" => LessonStepType.Do,
        "recap" => LessonStepType.Recap,
        "review" => LessonStepType.Review,
        _ => null,
    };
}

/// <summary>
/// The levels a lesson declares (village-plan 3.9, V08, D-game-22 (b)): the bundle's ceiling is A2, and each lesson promises its own level, <c>a1</c> or <c>a2</c>.
/// The game's validator (<see cref="Content.GameDataValidator"/>) holds a lesson's Spanish to the bundle's CEFR lists up to its level and its tenses to
/// <see cref="TensesAt"/>, because the lists hold lemmas and a form's tense is invisible to them.
/// </summary>
public static class LessonLevels
{
    /// <summary>A lesson of the first level: its Spanish is in the A1 list (<c>cefr/a1.txt</c>).</summary>
    public const string A1 = "a1";

    /// <summary>A lesson of the second level: its Spanish is in the A1 or the A2 list (<c>cefr/a1.txt</c>, <c>cefr/a2.txt</c>; the lists are cumulative).</summary>
    public const string A2 = "a2";

    private static readonly string[] A1Tenses = ["pres", "pret", TaughtVerbForm.NearFuture];
    private static readonly string[] A2Tenses = ["pres", "pret", TaughtVerbForm.NearFuture, TaughtVerbForm.SimpleFuture, TaughtVerbForm.Obligation];

    /// <summary>
    /// The bundle's ceiling (D-game-22 (b)): no Spanish of the bundle is above it (the gate's lint, <c>--level a2 --fail-on-level</c>), and a phrase's variants, which
    /// the learner may say but no lesson teaches, are held to it whatever the lesson's level.
    /// </summary>
    public const string Ceiling = A2;

    /// <summary>The levels, lowest first, as the lesson files and the bundle's lists spell them.</summary>
    public static IReadOnlyList<string> All { get; } = [A1, A2];

    /// <summary>
    /// The tenses a lesson of the level may teach, in its <c>verbs</c> and at its steps: the present, the preterite and the near future (<c>pres</c>, <c>pret</c>,
    /// <c>ir-a</c>) at A1, and the simple future (<c>fut</c>, village-plan V16) and the obligation (<c>tener-que</c>, V21b, for the book's column) as well at A2.
    /// </summary>
    /// <param name="level">The lesson's level (<see cref="All"/>).</param>
    /// <exception cref="ArgumentException">The level is not one of <see cref="All"/>.</exception>
    public static IReadOnlyList<string> TensesAt(string level) => level switch
    {
        A1 => A1Tenses,
        A2 => A2Tenses,
        _ => throw new ArgumentException($"'{level}' is not a lesson level ({string.Join(", ", All)}).", nameof(level)),
    };
}

/// <summary>
/// One step of a lesson, as <c>game/lessons.json</c> gives it. Which fields a step uses depends on its type (<see cref="LessonBook"/> lists them); the others
/// are empty. Practice steps can be skipped. <see cref="Help"/> is its English hint (a default is used when there is none).
/// </summary>
/// <param name="Id">The step's id, unique in its lesson.</param>
/// <param name="Type">What the step asks.</param>
/// <param name="English">The English text shown for the step: the explanation, the instruction or the situation.</param>
/// <param name="Help">The English hint shown by the help path, or <see langword="null"/> for the default.</param>
/// <param name="Retry">The English line shown after an attempt that did not work, or <see langword="null"/> for the default.</param>
/// <param name="Line">For <c>model</c>, <c>listen</c> and <c>answer</c>: the pre-rendered line the NPC says (its speech id, speaker and Spanish text).</param>
/// <param name="Translation">For a step with a <see cref="Line"/>: what the line means, in English.</param>
/// <param name="Phrase">For <c>repeat</c> and <c>answer</c>: the phrase sheet's id of the phrase the learner says.</param>
/// <param name="Prompt">For <c>repeat</c> and <c>answer</c>: the bundle prompt the turn is evaluated at.</param>
/// <param name="Options">For <c>listen</c>: the English options, in the order shown.</param>
/// <param name="Correct">For <c>listen</c>: the index of the right option.</param>
/// <param name="Trigger">For <c>do</c> (C06): the world event the step waits for (<see cref="WorldEvents"/>), with the NPC and the exact detail it must have when it names them.</param>
/// <param name="Phrases">For <c>recap</c>: the phrases it lists; empty means every phrase the lesson's <c>repeat</c> and <c>answer</c> steps teach.</param>
/// <param name="Attempts">For <c>listen</c>, <c>repeat</c> and <c>answer</c>: how many tries the step allows before it moves on (fail-forward, D-game-9).</param>
/// <param name="Point">For <c>do</c> (S17): a catalogue noun the beacon is pointed at when the step begins (the nearest block of it), or <see langword="null"/> for none.</param>
/// <param name="Hud">For <c>do</c> (S17): the short English line the objective area shows while the step waits and the panel is closed, or <see langword="null"/> for none.</param>
/// <param name="Npc">The NPC the step is said at (S26: a lesson may move from one NPC to another), or <see langword="null"/> for the lesson's own NPC.</param>
/// <param name="Person">For <c>repeat</c> and <c>answer</c> (S26): the person and number of the finite verb the answer must have (<c>1sg</c>, <c>2sg</c>, <c>3sg</c>, <c>1pl</c>, <c>2pl</c> or <c>3pl</c>), or <see langword="null"/> to judge nothing of it.</param>
/// <param name="PersonRetry">The English line shown when the answer's verb has another person than <see cref="Person"/> (it names the ending), or <see langword="null"/> for the step's retry line.</param>
/// <param name="Tense">For <c>repeat</c> and <c>answer</c> (S27): the tense the answer's verb must have (<c>pres</c>, <c>pret</c>, <c>ir-a</c>, the near future: a form of <c>ir</c>, <c>a</c> and an infinitive, or <c>fut</c>, the simple future, V16), or <see langword="null"/> to judge nothing of it.</param>
/// <param name="TenseRetry">The English line shown when the answer's verb has another tense than <see cref="Tense"/> (it names the form), or <see langword="null"/> for the step's retry line.</param>
/// <param name="PresentNote">For an <c>ir-a</c> step (S27): the English note shown after a plan said in the present (<c>mañana voy al río</c>) or in the simple future (<c>compraré pan</c>, V16), which is right Spanish and is credited; it names the form the lesson practises. <see langword="null"/> for the step with no note.</param>
/// <param name="Candidates">For <c>review</c> (X06, R07): the phrases the step may ask; <see cref="Line"/>, <see cref="Translation"/>, <see cref="Phrase"/> and <see cref="Prompt"/> are those of the first. At run time the runner asks the most overdue of those that are due.</param>
/// <param name="PointWhile">For a step with a <c>pointPlace</c> (Z06d): the objective step (<c>camp.water</c>, objective id and step id) that must still be open for the beacon to be pointed, or <see langword="null"/> to point always: the arrow to the water goes only while the water is wanted.</param>
/// <param name="PointPlace">For <c>do</c>, <c>model</c> and <c>explain</c> (village-plan V02, Z06d): a named place of the scene (<c>stall</c>) the beacon is pointed at when the step begins, or <see langword="null"/> for none; a step that waits for <c>beacon_reached</c> with that detail is done on arrival.</param>
/// <param name="Build">For <c>repeat</c> and <c>answer</c> (Z02, the build step): while the step waits the strip shows its English and none of the phrase's Spanish; the help key, or a turn that did not work, shows it. Nothing else changes: grading, retries, fail-forward and the review spacing are as for any step.</param>
/// <param name="NegationRetry">For <c>repeat</c> and <c>answer</c> (Z02c): the English line shown when the answer has the other negation than the phrase (the core reads <c>no</c> before the verb), or <see langword="null"/> for the step's retry line.</param>
/// <param name="HoldEnglish">For <c>listen</c> (Z04b): the English under the step's line is withheld on the panel, wherever the lesson plays that line (an earlier model step's, the learner's «otra vez»), until the step is answered, so the quiz is not given away by the gloss.</param>
/// <param name="HoldShop">For <c>answer</c> (Z10): the step's line is its answer and not a purchase: the NPC makes no sale and no purchase from it (its Sell and Buy host events are dropped, whatever the bag holds: Z10b), and says none of its shop answers (<c>cant_pay</c>, <c>wont_sell</c>). Lesson 6 asks «¿Cuántos panes quieres?» before it asks about the coins.</param>
/// <param name="Meeting">For <c>answer</c> (Z11): <c>first</c> or <c>again</c>. The step is asked only in the player's first talk with its NPC (<c>first</c>: «¿Cómo te llamas?») or only in a later one (<c>again</c>: «¿Qué tal?»), and skipped in the other, when the class starts or the step before it ends. A class that opens on a name or on a greeting reads which it is from this, not from whether the NPC is met (a class opens on having met the NPC, so it always is).</param>
/// <param name="Lemma">For <c>repeat</c>, <c>answer</c> and <c>review</c> (Z06b, G3): the lemma of the spine verb the answer's finite verb must have (<c>poder</c>), so «voy a buscar madera» is no credit at a <c>poder</c> step; or <see langword="null"/> to judge nothing of it.</param>
/// <param name="LemmaRetry">The English line shown when the answer's finite verb has another lemma than <see cref="Lemma"/>, or <see langword="null"/> for the step's retry line.</param>
/// <param name="AlsoOn">For <c>do</c> (Z06b): further triggers that also complete the step (a way forward when <see cref="Trigger"/> cannot happen, such as a gift that is used up); empty for none.</param>
/// <param name="FutureNote">For a <c>fut</c> step (V16): the English note shown after a plan said with <c>ir a</c> (<c>voy a comprar pan</c>) or in the present with a future-time word (<c>mañana compro pan</c>), which is right Spanish and is credited; it names the form the lesson practises. <see langword="null"/> for the step with no note.</param>
/// <param name="Slot">A slot value required in an answer, such as <c>qty=15</c>. A purchase can use <c>qty</c> to require the quantity rehearsed in class.</param>
/// <param name="Word">For <c>repeat</c> and <c>answer</c> (Z16): a lemma one word of the answer must have beyond its intent (<c>barato</c>), where the reading has no slot for it; or <see langword="null"/> to judge none. The step's own phrase must have it.</param>
/// <param name="ValueRetry">The English line shown when the answer has the right intent and not the <see cref="Slot"/> value or the <see cref="Word"/> (it names the value), or <see langword="null"/> for the step's retry line.</param>
public sealed record LessonStep(
    string Id,
    LessonStepType Type,
    string English,
    string? Help,
    string? Retry,
    SpeechLine? Line,
    string? Translation,
    string? Phrase,
    string? Prompt,
    IReadOnlyList<string> Options,
    int Correct,
    Trigger? Trigger,
    IReadOnlyList<string> Phrases,
    int Attempts,
    string? Point = null,
    string? Hud = null,
    string? Npc = null,
    string? Person = null,
    string? PersonRetry = null,
    string? Tense = null,
    string? TenseRetry = null,
    string? PresentNote = null,
    IReadOnlyList<ReviewCandidate>? Candidates = null,
    string? PointPlace = null,
    string? FutureNote = null,
    bool Build = false,
    string? NegationRetry = null,
    bool HoldEnglish = false,
    string? Lemma = null,
    string? LemmaRetry = null,
    IReadOnlyList<Trigger>? AlsoOn = null,
    string? PointWhile = null,
    bool HoldShop = false,
    string? Meeting = null,
    string? Slot = null,
    string? Word = null,
    string? ValueRetry = null)
{
    /// <summary>The questions to answer before this recap can finish.</summary>
    public IReadOnlyList<LessonCheck> Checks { get; init; } = [];

    /// <summary>The attempts a step allows when the file says nothing: one try and one retry, then the lesson moves on.</summary>
    public const int DefaultAttempts = 2;

    /// <summary>Whether the step waits for the learner to say something (a real turn through the core).</summary>
    public bool WaitsOnTurn => Type is LessonStepType.Repeat or LessonStepType.Answer or LessonStepType.Review;

    /// <summary>For <c>do</c>: the world event's name the step waits for (<see cref="Trigger"/>).</summary>
    public string? Event => Trigger?.Event;

    /// <summary>For <c>do</c>: the detail the event must have, exactly, or <see langword="null"/> for any.</summary>
    public string? Detail => Trigger?.Detail;

    /// <summary>For <c>do</c> with an NPC in its trigger (S26): the NPC the learner is to walk up to; the step ends when the event happens at that NPC.</summary>
    public string? At => Trigger?.Npc;

    // A counted purchase waits for this many items in one transaction.
    internal int? PurchaseCount { get; init; }
}

/// <summary>
/// One verb form a lesson teaches (S26): the lemma, the grammatical person (<c>1</c>, <c>2</c> or <c>3</c>), the number (<c>sg</c> or <c>pl</c>) and the tense, spelled as the
/// core's lexicon features spell them. <c>usted</c> shares the third person singular and <c>ustedes</c> the third person plural; the book's tables place them.
/// </summary>
/// <param name="Lemma">The verb's infinitive.</param>
/// <param name="Person">The person: <c>1</c>, <c>2</c> or <c>3</c>.</param>
/// <param name="Number">The number: <c>sg</c> or <c>pl</c>.</param>
/// <param name="Tense">The tense: <c>pres</c> (present), <c>pret</c> (preterite, S27), <c>ir-a</c> (the near future, S27) or <c>fut</c> (the simple future, A2, V16).</param>
public sealed record TaughtVerbForm(string Lemma, string Person, string Number, string Tense)
{
    /// <summary>The tense of the near future, <c>ir a</c> + infinitive (S27).</summary>
    public const string NearFuture = "ir-a";

    /// <summary>
    /// The tense of the simple future (<c>compraré</c>, <c>iré</c>, <c>hará</c>; V16), as the core's lexicon features spell it and its readings give it. Its forms come from the
    /// lexicon (the Wiktionary import); the core's regular paradigm builds none, so a verb the import lacks has no form in it.
    /// </summary>
    public const string SimpleFuture = "fut";

    /// <summary>The tense of the obligation, <c>tener que</c> + infinitive (V21b): a periphrasis like <see cref="NearFuture"/>, <c>tengo que ir</c>; the book's column «must».</summary>
    public const string Obligation = "tener-que";

    /// <summary>
    /// The form as the learner meets it. For the tenses the core's morphology generates (<c>pres</c>, <c>pret</c>, <c>fut</c>) it is the conjugated word (<c>comí</c>). The near future is a
    /// <i>periphrastic</i> form (S27, for the book's conjugation tables, S28): it has no word of its own, so the form is <c>ir</c> in the present for that person and number, then
    /// <c>a</c>, then the lemma as the infinitive: <c>comer</c> 1 sg <c>ir-a</c> is <c>voy a comer</c>. The lemma of an <c>ir-a</c> form is the verb that follows the <c>a</c>, so a table
    /// of <c>comer</c> has a column "future (ir a)" whose cells are built from <c>ir</c>'s present column and the infinitive, never typed by hand.
    /// </summary>
    /// <param name="morphology">The bundle's morphology.</param>
    /// <param name="nearFuture">The near future's verb and joiner (<c>ir</c>, <c>a</c>; <c>game/words.json</c>, C05).</param>
    /// <returns>The form's text, or <see langword="null"/> when the core cannot generate it.</returns>
    /// <param name="obligation">The obligation's verb and joiner (<c>tener</c>, <c>que</c>), for a <see cref="Obligation"/> form; <see langword="null"/> for any other tense.</param>
    public string? Text(Vocaterra.Nlp.Language.Morphology.IMorphology morphology, NearFutureWords nearFuture, ObligationWords? obligation = null)
    {
        ArgumentNullException.ThrowIfNull(morphology);
        ArgumentNullException.ThrowIfNull(nearFuture);
        if (string.Equals(Tense, Obligation, StringComparison.Ordinal))
        {
            return obligation is not null && morphology.Conjugate(obligation.Verb, Person, Number, "pres") is { } tener ? $"{tener} {obligation.Joiner} {Lemma}" : null;
        }

        if (!string.Equals(Tense, NearFuture, StringComparison.Ordinal))
        {
            return morphology.Conjugate(Lemma, Person, Number, Tense);
        }

        return morphology.Conjugate(nearFuture.Verb, Person, Number, "pres") is { } ir ? $"{ir} {nearFuture.Joiner} {Lemma}" : null;
    }
}

/// <summary>One lesson: a short sequence of steps attached to an NPC.</summary>
/// <param name="Id">The lesson's id.</param>
/// <param name="Npc">The NPC it is attached to (an agent id); it is offered when the player talks to that NPC.</param>
/// <param name="Title">The lesson's English title.</param>
/// <param name="English">One line of English about what the lesson is.</param>
/// <param name="AutoStart">Whether the lesson starts by itself the first time the player talks to its NPC (otherwise the player can accept or decline).</param>
/// <param name="After">The id of a lesson that must be completed first, or <see langword="null"/>.</param>
/// <param name="Steps">The steps, in order.</param>
/// <param name="Summary">What the learner can say once the lesson is done, in English (the book's line for a completed lesson, S20), or <see langword="null"/>.</param>
/// <param name="Session">The play session the lesson unlocks in (S26): 1 is open from the first session, 2 from the second, and so on.</param>
/// <param name="Objective">For a lesson of a later session: the English line the objective area shows once the lesson is unlocked and not begun (it names the lesson), or <see langword="null"/>.</param>
/// <param name="Verbs">The verb forms the lesson teaches (S26; the book's conjugation tables, S28, show what has been taught).</param>
/// <param name="Level">The level the lesson keeps to (village-plan V08): <see cref="LessonLevels.A1"/> or <see cref="LessonLevels.A2"/>; the file declares it.</param>
public sealed record LessonDefinition(
    string Id,
    string Npc,
    string Title,
    string English,
    bool AutoStart,
    string? After,
    IReadOnlyList<LessonStep> Steps,
    string? Summary = null,
    int Session = 1,
    string? Objective = null,
    IReadOnlyList<TaughtVerbForm>? Verbs = null,
    string Level = LessonLevels.A1)
{
    /// <summary>The verb forms the lesson teaches, as the file declares them (empty when it declares none).</summary>
    public IReadOnlyList<TaughtVerbForm> TaughtVerbs => Verbs ?? [];

    /// <summary>The lesson's title as the objective lines name it (<c>Personas</c>, V12c): see <see cref="ShortOf"/>.</summary>
    public string ShortTitle => ShortOf(Title);

    /// <summary>
    /// A lesson's title as the objective lines name it (<c>Ayer y mañana</c> for <c>Ayer y mañana: yesterday and tomorrow</c>, V12c): the part before the first colon, or the whole
    /// title when it has none. The lessons page and the objective line name another lesson so, which keeps the line short on a narrow page.
    /// </summary>
    /// <param name="title">A lesson's title.</param>
    public static string ShortOf(string title)
    {
        ArgumentNullException.ThrowIfNull(title);
        var colon = title.IndexOf(':', StringComparison.Ordinal);
        return colon > 0 ? title[..colon] : title;
    }

    /// <summary>The NPC a step is said at: its own, or the lesson's.</summary>
    /// <param name="step">The step.</param>
    public string NpcOf(LessonStep step)
    {
        ArgumentNullException.ThrowIfNull(step);
        return step.Npc ?? Npc;
    }

    /// <summary>The phrases the lesson teaches: those of its <c>repeat</c> and <c>answer</c> steps, in order, each once (a <c>review</c> step teaches nothing: it asks what an earlier lesson taught).</summary>
    public IReadOnlyList<string> TaughtPhrases =>
        Steps.Where(static s => s.Type is LessonStepType.Repeat or LessonStepType.Answer).Select(static s => s.Phrase!).Distinct(StringComparer.Ordinal).ToList();
}

/// <summary>
/// The lessons of the game (S16), read from the bundle's host file <c>game/lessons.json</c> (hashed, listed in <c>provenance.json</c>). A lesson is data: a
/// list of steps of the eight types, so a new lesson needs no code. The file is checked at load against the phrase sheet, the bundle's prompts and
/// speech lines and the world-event names, so a bad lesson is a load error, not a surprise in a playtest.
/// </summary>
/// <remarks>
/// <para>The file is <c>{ "schemaVersion": 1, "lessons": [ { "id", "npc", "level", "autoStart"?, "after"?, "steps": [ ... ] } ] }</c>. It carries ids only: every word the
/// learner reads is the support language's, in the locale (content-plan C03): the lesson's <c>lesson.&lt;id&gt;.title</c> and <c>.text</c> (and <c>.summary</c>, <c>.objective</c>),
/// and each step's <c>lesson.&lt;id&gt;.&lt;step&gt;.text</c> (and <c>.help</c>, <c>.retry</c>, <c>.translation</c>, <c>.option.&lt;n&gt;</c>, <c>.hud</c>, <c>.personRetry</c>,
/// <c>.tenseRetry</c>, <c>.lemmaRetry</c>, <c>.negationRetry</c>, <c>.valueRetry</c>, <c>.presentNote</c>, <c>.futureNote</c>). A step has an <c>id</c> and a <c>type</c> always, and optionally <c>attempts</c> (1 to 5, default 2) and <c>npc</c> (S26: the
/// NPC the step is said at, when the lesson moves from one NPC to another), plus:</para>
/// <list type="bullet">
/// <item><c>explain</c>: nothing more.</item>
/// <item><c>model</c>: <c>line</c> (a speech id such as <c>phrase.hola</c> or <c>guide.greet.1</c>); its translation is the locale's.</item>
/// <item><c>listen</c>: <c>line</c> and <c>correct</c> (the index of the right one of the locale's two to four options).</item>
/// <item><c>repeat</c>: <c>phrase</c> (a row the learner says) and optionally <c>prompt</c> (default: the row's).</item>
/// <item><c>answer</c>: <c>phrase</c>, <c>line</c> and optionally <c>prompt</c>.</item>
/// <item><c>do</c>: <c>trigger</c> (C06: <c>{ "event", "npc"?, "detail"? }</c>, a world event with the NPC and the exact detail it must have) and optionally <c>point</c> (a noun the beacon goes to when the step begins) or <c>pointPlace</c> (a named place of the scene, village-plan V02; the validator checks it against the scene). A <c>model</c> or <c>explain</c> step may carry <c>pointPlace</c> too (Z06d), with <c>pointWhile</c>, an objective step (<c>camp.water</c>) that must be open for the arrow to be set.</item>
/// <item><c>recap</c>: optionally <c>phrases</c> (default: every phrase the lesson teaches).</item>
/// <item><c>review</c> (X06, R07): <c>candidates</c>, a non-empty list of <c>{ phrase, line, prompt? }</c> naming phrases an earlier lesson of the file teaches and the existing line of the step's NPC that asks each (its meaning is the line's, <c>line.&lt;id&gt;</c> in the locale). At run time the most overdue candidate that is due is asked as an answer step (the help of the phrase's own rung); when none is due the step is skipped.</item>
/// </list>
/// <para>Every lesson declares its <c>level</c>, <c>a1</c> or <c>a2</c> (village-plan V08, <see cref="LessonLevels"/>): the Spanish it says and asks keeps to the bundle's
/// CEFR lists up to that level, and its tenses to the level's (<see cref="Content.GameDataValidator"/> checks both).</para>
/// <para>A lesson may also carry <c>session</c> (the play session it unlocks in, default 1; above 1 the locale needs its objective line)
/// and <c>verbs</c> (the verb forms it teaches: <c>lemma</c>, <c>person</c> 1 to 3, <c>number</c> sg or pl, <c>tense</c> pres, pret, ir-a or fut; S26, S27). A repeat or answer step may declare the <c>person</c>
/// of the verb it expects (<c>1sg</c>...) and its <c>tense</c> (<c>pres</c>, <c>pret</c>, <c>ir-a</c>, <c>fut</c>), with their retry lines in the locale (S27), and the note an
/// <c>ir-a</c> step (<c>presentNote</c>) or a <c>fut</c> step (<c>futureNote</c>, V16) shows after another right way of saying the future.</para>
/// <para>The row's intent must be one the prompt allows, so the core can recognise the answer. Plain values, no clock, no random numbers.</para>
/// </remarks>
public sealed class LessonBook
{

    private readonly List<LessonDefinition> _lessons;
    private readonly Dictionary<string, IReadOnlyList<LessonDefinition>> _teachers = new(StringComparer.Ordinal);

    private LessonBook(List<LessonDefinition> lessons)
    {
        _lessons = lessons;
        foreach (var phrase in TaughtPhrases)
        {
            _teachers[phrase] = lessons.Where(l => l.TaughtPhrases.Contains(phrase, StringComparer.Ordinal)).ToList();
        }
    }

    /// <summary>The lessons, in the file's order.</summary>
    public IReadOnlyList<LessonDefinition> Lessons => _lessons;

    /// <summary>Every phrase some lesson teaches (the phrases that get a place on the support ladder besides the four of the stall and the river).</summary>
    public IReadOnlyList<string> TaughtPhrases => _lessons.SelectMany(static l => l.TaughtPhrases).Distinct(StringComparer.Ordinal).ToList();

    /// <summary>The lessons that teach a phrase (its <c>repeat</c> and <c>answer</c> steps), in the file's order; none for a phrase no lesson teaches (the stall's <c>pedir-agua</c>).</summary>
    /// <param name="phraseId">The phrase sheet's id.</param>
    public IReadOnlyList<LessonDefinition> TeachersOf(string phraseId) => _teachers.TryGetValue(phraseId, out var lessons) ? lessons : [];

    /// <summary>The lesson with this id, or <see langword="null"/>.</summary>
    /// <param name="id">The lesson's id.</param>
    public LessonDefinition? Find(string id) => _lessons.FirstOrDefault(l => string.Equals(l.Id, id, StringComparison.Ordinal));

    /// <summary>The folder of the lesson files inside the bundle folder: one file per lesson, <c>game/lessons/&lt;id&gt;.json</c> (C06).</summary>
    public const string Folder = GameFiles.LessonsFolder;

    /// <summary>A lesson file's schema version: 2 since village-plan V08 (the lesson's <c>level</c>).</summary>
    public const int SchemaVersion = 2;

    /// <summary>
    /// Reads the lessons from the bundle's verified host files and checks them against the bundle (C06): <c>game/lessons.json</c> lists the lessons' ids in
    /// their order (<c>{ "schemaVersion": 2, "lessons": [ "first-words", ... ] }</c>), and each lesson is its own file, <c>game/lessons/&lt;id&gt;.json</c>,
    /// of schema <see cref="SchemaVersion"/>.
    /// </summary>
    /// <param name="bundle">The bundle, loaded with hash verification.</param>
    /// <param name="sheet">The phrase sheet.</param>
    /// <param name="speech">The bundle's speakable lines (<see cref="SpeechLines.Enumerate"/>).</param>
    /// <param name="locale">The support language, which holds the lessons' text (<c>lesson.&lt;id&gt;.*</c>).</param>
    /// <param name="npcs">The NPCs' ids (<c>game/npcs.json</c>): a lesson, a step and a trigger may name only these.</param>
    /// <exception cref="InvalidDataException">The bundle has no such host file, a lesson file is missing, not listed or names another id, or a lesson is malformed or does not fit the bundle.</exception>
    public static LessonBook Load(ContentBundle bundle, PhraseSheet sheet, IReadOnlyList<SpeechLine> speech, LocaleText locale, IReadOnlyList<string> npcs)
    {
        ArgumentNullException.ThrowIfNull(bundle);
        var ids = new List<string>();
        try
        {
            using var index = JsonDocument.Parse(GameData.HostText(bundle, GameFiles.Lessons));
            if (index.RootElement.GetProperty("schemaVersion").GetInt32() != 2)
            {
                throw new InvalidDataException($"{GameFiles.Lessons} must have schemaVersion 2 (the index of the lesson files).");
            }

            ids.AddRange(index.RootElement.GetProperty("lessons").EnumerateArray().Select(static e => e.GetString() ?? string.Empty));
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException)
        {
            throw new InvalidDataException($"{GameFiles.Lessons} is malformed: {ex.Message}", ex);
        }

        var files = new List<string>();
        foreach (var id in ids)
        {
            var path = Folder + id + ".json";
            var text = GameData.HostText(bundle, path);
            using (var lesson = JsonDocument.Parse(text))
            {
                if (!lesson.RootElement.TryGetProperty("id", out var fileId) || !string.Equals(fileId.GetString(), id, StringComparison.Ordinal))
                {
                    throw new InvalidDataException($"{path}: the lesson's id must be its file's name, '{id}'.");
                }

                if (!lesson.RootElement.TryGetProperty("schemaVersion", out var version) || version.ValueKind != JsonValueKind.Number || !version.TryGetInt32(out var number) || number != SchemaVersion)
                {
                    throw new InvalidDataException(string.Create(CultureInfo.InvariantCulture, $"{path} must have schemaVersion {SchemaVersion} (the lesson's level, village-plan V08)."));
                }
            }

            files.Add(text);
        }

        var unlisted = bundle.HostFilePaths.Where(path => path.StartsWith(Folder, StringComparison.Ordinal) && !ids.Contains(path[Folder.Length..^".json".Length], StringComparer.Ordinal)).ToList();
        if (unlisted.Count > 0)
        {
            throw new InvalidDataException($"{GameFiles.Lessons} does not list the lesson file {string.Join(", ", unlisted)}.");
        }

        return Parse("{ \"schemaVersion\": 1, \"lessons\": [" + string.Join(",", files) + "] }", sheet, speech, bundle.Prompts, locale, npcs);
    }

    /// <summary>Builds the lessons from a book's text, checking that each one holds together: <c>{ "schemaVersion": 1, "lessons": [ { lesson }, ... ] }</c>, the lessons in order (the shipped lessons are one file each, which <see cref="Load"/> puts together).</summary>
    /// <param name="json">The book.</param>
    /// <param name="sheet">The phrase sheet.</param>
    /// <param name="speech">The bundle's speakable lines.</param>
    /// <param name="prompts">The bundle's prompts.</param>
    /// <param name="locale">The support language, which holds the lessons' text (<c>lesson.&lt;id&gt;.*</c>).</param>
    /// <param name="npcs">The NPCs' ids (<c>game/npcs.json</c>): a lesson, a step and a trigger may name only these.</param>
    /// <exception cref="InvalidDataException">The text is malformed or a lesson does not hold together.</exception>
    public static LessonBook Parse(string json, PhraseSheet sheet, IReadOnlyList<SpeechLine> speech, IReadOnlyDictionary<string, PromptSpec> prompts, LocaleText locale, IReadOnlyList<string> npcs)
    {
        ArgumentNullException.ThrowIfNull(npcs);
        ArgumentNullException.ThrowIfNull(json);
        ArgumentNullException.ThrowIfNull(sheet);
        ArgumentNullException.ThrowIfNull(speech);
        ArgumentNullException.ThrowIfNull(prompts);
        ArgumentNullException.ThrowIfNull(locale);
        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            if (root.GetProperty("schemaVersion").GetInt32() != 1)
            {
                throw new InvalidDataException($"{GameFiles.Lessons} must have schemaVersion 1.");
            }

            var lessons = new List<LessonDefinition>();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            var taughtBefore = new HashSet<string>(StringComparer.Ordinal);
            foreach (var element in root.GetProperty("lessons").EnumerateArray())
            {
                var lesson = ParseLesson(element, sheet, speech, prompts, locale, npcs, ids, taughtBefore);
                if (!ids.Add(lesson.Id))
                {
                    throw new InvalidDataException($"{GameFiles.Lessons}: the lesson id '{lesson.Id}' is used twice.");
                }

                lessons.Add(lesson);
                taughtBefore.UnionWith(lesson.TaughtPhrases);
            }

            return new LessonBook(lessons);
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException or FormatException)
        {
            throw new InvalidDataException($"{GameFiles.Lessons} is malformed: {ex.Message}", ex);
        }
    }

    private static LessonDefinition ParseLesson(JsonElement element, PhraseSheet sheet, IReadOnlyList<SpeechLine> speech, IReadOnlyDictionary<string, PromptSpec> prompts, LocaleText locale, IReadOnlyList<string> npcs, ISet<string> earlier, ISet<string> taughtBefore)
    {
        var id = Text(element, "id");
        var npc = Text(element, "npc");
        if (!npcs.Contains(npc, StringComparer.Ordinal))
        {
            throw Bad(id, $"is attached to '{npc}', which is not one of the NPCs ({string.Join(", ", npcs)})");
        }

        var after = Optional(element, "after");
        if (after is not null && !earlier.Contains(after))
        {
            throw Bad(id, $"comes after the lesson '{after}', which is not an earlier lesson of the file");
        }

        var level = Optional(element, "level") ?? throw Bad(id, $"declares no level (\"level\": {string.Join(" or ", LessonLevels.All.Select(static l => $"\"{l}\""))}, village-plan V08)");
        if (!LessonLevels.All.Contains(level, StringComparer.Ordinal))
        {
            throw Bad(id, $"declares the level '{level}', which is not one of {string.Join(", ", LessonLevels.All)}");
        }

        var steps = new List<LessonStep>();
        var stepIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var stepElement in element.GetProperty("steps").EnumerateArray())
        {
            var step = ParseStep(id, stepElement, sheet, speech, prompts, locale, npcs);
            if (!stepIds.Add(step.Id))
            {
                throw Bad(id, $"has the step id '{step.Id}' twice");
            }

            steps.Add(step);
        }

        if (steps.Count == 0)
        {
            throw Bad(id, "has no steps");
        }

        foreach (var step in steps)
        {
            var stepNpc = step.Npc ?? npc;
            foreach (var line in step.Candidates is { } asked ? asked.Select(static c => (SpeechLine?)c.Line) : [step.Line])
            {
                if (line is { Kind: SpeechKind.Dialogue or SpeechKind.Prompt } spoken && !string.Equals(spoken.Speaker, stepNpc, StringComparison.Ordinal))
                {
                    throw Bad(id, $"step '{step.Id}' is said at {stepNpc}, but its line '{spoken.LineId}' is spoken by {spoken.Speaker}");
                }
            }

            foreach (var candidate in step.Candidates ?? [])
            {
                if (!taughtBefore.Contains(candidate.Phrase))
                {
                    throw Bad(id, $"step '{step.Id}' reviews the phrase '{candidate.Phrase}', which no earlier lesson of the file teaches");
                }
            }
        }

        var autoStart = element.TryGetProperty("autoStart", out var auto) && auto.ValueKind == JsonValueKind.True;
        var session = element.TryGetProperty("session", out var sessionElement) ? sessionElement.GetInt32() : 1;
        if (session < 1)
        {
            throw Bad(id, $"unlocks in session {session.ToString(CultureInfo.InvariantCulture)}; sessions start at 1");
        }

        var objective = locale.Find(LessonId(id, "objective"));
        if (session > 1 && objective is null)
        {
            throw Bad(id, $"unlocks in a later session and needs an objective line that names it ({LessonId(id, "objective")} in the locale)");
        }

        var lesson = new LessonDefinition(id, npc, Required(locale, id, LessonId(id, "title")), Required(locale, id, LessonId(id, "text")), autoStart, after, steps, locale.Find(LessonId(id, "summary")), session, objective, ParseVerbs(id, element), level);
        foreach (var recap in steps.Where(static s => s.Type == LessonStepType.Recap))
        {
            foreach (var phrase in recap.Phrases)
            {
                if (!lesson.TaughtPhrases.Contains(phrase, StringComparer.Ordinal))
                {
                    throw Bad(id, $"has a recap listing '{phrase}', which no repeat or answer step of the lesson teaches");
                }
            }
        }

        return lesson;
    }

    private static List<TaughtVerbForm> ParseVerbs(string lesson, JsonElement element)
    {
        var forms = new List<TaughtVerbForm>();
        if (!element.TryGetProperty("verbs", out var listed))
        {
            return forms;
        }

        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var item in listed.EnumerateArray())
        {
            var form = new TaughtVerbForm(Text(item, "lemma"), Text(item, "person"), Text(item, "number"), Text(item, "tense"));
            if (form.Person is not ("1" or "2" or "3") || form.Number is not ("sg" or "pl") || form.Tense is not ("pres" or "pret" or TaughtVerbForm.SimpleFuture or TaughtVerbForm.NearFuture or TaughtVerbForm.Obligation))
            {
                throw Bad(lesson, $"declares the verb form {form.Lemma} {form.Person} {form.Number} {form.Tense}, which is not a person 1 to 3, a number sg or pl and a tense pres, pret, fut, ir-a or tener-que");
            }

            if (!seen.Add($"{form.Lemma}/{form.Person}/{form.Number}/{form.Tense}"))
            {
                throw Bad(lesson, $"declares the verb form {form.Lemma} {form.Person} {form.Number} {form.Tense} twice");
            }

            forms.Add(form);
        }

        return forms;
    }

    private static LessonStep ParseStep(string lesson, JsonElement element, PhraseSheet sheet, IReadOnlyList<SpeechLine> speech, IReadOnlyDictionary<string, PromptSpec> prompts, LocaleText locale, IReadOnlyList<string> npcs)
    {
        var id = Text(element, "id");
        string? Say(string field) => locale.Find(StepId(lesson, id, field));
        var typeName = Text(element, "type");
        var type = LessonStepTypes.Parse(typeName) ?? throw Bad(lesson, $"step '{id}' has the type '{typeName}', which is not one of explain, model, listen, repeat, answer, do, recap, review");
        var attempts = element.TryGetProperty("attempts", out var count) ? count.GetInt32() : LessonStep.DefaultAttempts;
        if (attempts is < 1 or > 5)
        {
            throw Bad(lesson, $"step '{id}' allows {attempts.ToString(CultureInfo.InvariantCulture)} attempts; it must be 1 to 5");
        }

        SpeechLine? line = null;
        string? translation = null;
        string? phrase = null;
        string? prompt = null;
        var options = new List<string>();
        var correct = -1;
        Trigger? trigger = null;
        var phrases = new List<string>();
        IReadOnlyList<ReviewCandidate>? candidates = null;
        switch (type)
        {
            case LessonStepType.Model:
            case LessonStepType.Listen:
            case LessonStepType.Answer:
                line = LineOf(lesson, id, Text(element, "line"), speech);
                translation = Required(locale, lesson, StepId(lesson, id, "translation"));
                break;
            case LessonStepType.Explain when element.TryGetProperty("line", out _):
                // Z06d: an explain step may have its NPC say one line while the text is shown (Luna's «Hay agua en el pueblo.» in the controls step), with its English translation.
                line = LineOf(lesson, id, Text(element, "line"), speech);
                translation = Required(locale, lesson, StepId(lesson, id, "translation"));
                break;
            default:
                break;
        }

        switch (type)
        {
            case LessonStepType.Listen:
                options = Options(locale, lesson, id);
                correct = element.GetProperty("correct").GetInt32();
                if (options.Count is < 2 or > MaxOptions)
                {
                    throw Bad(lesson, $"step '{id}' needs two to four options ({StepId(lesson, id, "option.<n>")} in the locale)");
                }

                if (correct < 0 || correct >= options.Count)
                {
                    throw Bad(lesson, $"step '{id}' has its correct option at {correct.ToString(CultureInfo.InvariantCulture)}, outside the options");
                }

                break;
            case LessonStepType.Repeat:
            case LessonStepType.Answer:
                (phrase, prompt) = PhraseAndPrompt(lesson, id, element, sheet, prompts);
                break;
            case LessonStepType.Review:
                candidates = ParseCandidates(lesson, id, element, sheet, speech, prompts, locale);
                (phrase, prompt, line, translation) = (candidates[0].Phrase, candidates[0].Prompt, candidates[0].Line, candidates[0].Translation);
                break;
            case LessonStepType.Do:
                if (!element.TryGetProperty("trigger", out var triggerElement))
                {
                    throw Bad(lesson, $"step '{id}' is a do step with no trigger (the world event it waits for)");
                }

                trigger = Trigger.Parse(triggerElement, WorldEvents.All, $"{GameFiles.Lessons}: the lesson '{lesson}', step '{id}'");
                if (trigger.Npc is { } waitedAt && !npcs.Contains(waitedAt, StringComparer.Ordinal))
                {
                    throw Bad(lesson, $"step '{id}' waits at '{waitedAt}', which is not one of the NPCs ({string.Join(", ", npcs)})");
                }

                break;
            case LessonStepType.Recap:
                if (element.TryGetProperty("phrases", out var listed))
                {
                    foreach (var item in listed.EnumerateArray())
                    {
                        var listedId = item.GetString() ?? string.Empty;
                        if (sheet.Find(listedId) is null)
                        {
                            throw Bad(lesson, $"step '{id}' lists the phrase '{listedId}', which is not in the phrase sheet");
                        }

                        phrases.Add(listedId);
                    }
                }

                break;
            default:
                break;
        }

        var stepNpc = Optional(element, "npc");
        if (stepNpc is not null && !npcs.Contains(stepNpc, StringComparer.Ordinal))
        {
            throw Bad(lesson, $"step '{id}' is said at '{stepNpc}', which is not one of the NPCs ({string.Join(", ", npcs)})");
        }

        var person = Optional(element, "person");
        if (person is not null && (type is not (LessonStepType.Repeat or LessonStepType.Answer) || !System.Text.RegularExpressions.Regex.IsMatch(person, "^[123](sg|pl)$")))
        {
            throw Bad(lesson, $"step '{id}' expects the person '{person}': \"person\" is 1sg, 2sg, 3sg, 1pl, 2pl or 3pl and goes with a repeat or answer step");
        }

        var build = false;
        if (element.TryGetProperty("build", out var buildElement))
        {
            build = buildElement.ValueKind == JsonValueKind.True;
            if (buildElement.ValueKind is not (JsonValueKind.True or JsonValueKind.False) || (build && type is not (LessonStepType.Repeat or LessonStepType.Answer)))
            {
                throw Bad(lesson, $"step '{id}' has \"build\": it is true or false, and true goes with a repeat or answer step");
            }
        }

        var holdEnglish = false;
        if (element.TryGetProperty("holdEnglish", out var holdElement))
        {
            holdEnglish = holdElement.ValueKind == JsonValueKind.True;
            if (holdElement.ValueKind is not (JsonValueKind.True or JsonValueKind.False) || (holdEnglish && type != LessonStepType.Listen))
            {
                throw Bad(lesson, $"step '{id}' has \"holdEnglish\": it is true or false, and true goes with a listen step");
            }
        }

        var holdShop = false;
        if (element.TryGetProperty("holdShop", out var shopElement))
        {
            holdShop = shopElement.ValueKind == JsonValueKind.True;
            if (shopElement.ValueKind is not (JsonValueKind.True or JsonValueKind.False) || (holdShop && type != LessonStepType.Answer))
            {
                throw Bad(lesson, $"step '{id}' has \"holdShop\": it is true or false, and true goes with an answer step");
            }
        }

        var meeting = Optional(element, "meeting");
        if (meeting is not null && (type != LessonStepType.Answer || meeting is not ("first" or "again")))
        {
            throw Bad(lesson, $"step '{id}' has \"meeting\": \"{meeting}\"; it is \"first\" or \"again\", and goes with an answer step");
        }

        var lemma = Optional(element, "lemma");
        if (lemma is not null && type is not (LessonStepType.Repeat or LessonStepType.Answer or LessonStepType.Review))
        {
            throw Bad(lesson, $"step '{id}' expects the verb '{lemma}': \"lemma\" goes with a repeat, answer or review step");
        }

        var slot = Optional(element, "slot");
        var word = Optional(element, "word");
        int? purchaseCount = null;
        if (slot is not null && word is null && trigger is { Event: WorldEvents.ItemGiven, Npc: not null })
        {
            if (AnswerReadings.SplitSlot(slot) is not { Name: NpcEffect.QuantitySlot } quantity
                || !int.TryParse(quantity.Value, NumberStyles.None, CultureInfo.InvariantCulture, out var requested) || requested < 1)
            {
                throw Bad(lesson, $"step '{id}' needs a positive quantity slot for its purchase (qty=2)");
            }

            purchaseCount = requested;
        }
        else if ((slot is not null || word is not null) && type is not (LessonStepType.Repeat or LessonStepType.Answer))
        {
            throw Bad(lesson, $"step '{id}' expects a slot value or a word: \"slot\" and \"word\" go with a repeat or answer step");
        }

        if (slot is not null && AnswerReadings.SplitSlot(slot) is null)
        {
            throw Bad(lesson, $"step '{id}' has \"slot\": \"{slot}\"; it is name=value (qty=15)");
        }

        var alsoOn = new List<Trigger>();
        if (element.TryGetProperty("alsoOn", out var alsoElement))
        {
            if (type != LessonStepType.Do || alsoElement.ValueKind != JsonValueKind.Array)
            {
                throw Bad(lesson, $"step '{id}' has \"alsoOn\": it is a list of triggers and goes with a do step");
            }

            foreach (var item in alsoElement.EnumerateArray())
            {
                var also = Trigger.Parse(item, WorldEvents.All, $"{GameFiles.Lessons}: the lesson '{lesson}', step '{id}' alsoOn");
                if (also.Npc is { } alsoAt && !npcs.Contains(alsoAt, StringComparer.Ordinal))
                {
                    throw Bad(lesson, $"step '{id}' also waits at '{alsoAt}', which is not one of the NPCs ({string.Join(", ", npcs)})");
                }

                alsoOn.Add(also);
            }
        }

        var tense = Optional(element, "tense");
        if (tense is not null && (type is not (LessonStepType.Repeat or LessonStepType.Answer) || tense is not ("pres" or "pret" or TaughtVerbForm.NearFuture or TaughtVerbForm.SimpleFuture)))
        {
            throw Bad(lesson, $"step '{id}' expects the tense '{tense}': \"tense\" is pres, pret, ir-a or fut and goes with a repeat or answer step");
        }

        var point = type == LessonStepType.Do ? Optional(element, "point") : null;
        var pointPlace = type is LessonStepType.Do or LessonStepType.Model or LessonStepType.Explain ? Optional(element, "pointPlace") : null;
        var pointWhile = pointPlace is null ? null : Optional(element, "pointWhile");
        if (pointWhile is not null && pointWhile.Split('.') is not [{ Length: > 0 }, { Length: > 0 }])
        {
            throw Bad(lesson, $"step '{id}' has pointWhile '{pointWhile}': it names an objective step as <objective>.<step> (camp.water)");
        }
        if (point is not null && pointPlace is not null)
        {
            throw Bad(lesson, $"step '{id}' points the beacon at the noun '{point}' and at the place '{pointPlace}'; a do step points at one of them");
        }

        return new LessonStep(id, type, Required(locale, lesson, StepId(lesson, id, "text")), Say("help"), Say("retry"), line, translation, phrase, prompt, options, correct, trigger, phrases, attempts, point, type == LessonStepType.Do ? Say("hud") : null, stepNpc, person, person is null ? null : Say("personRetry"), tense, tense is null ? null : Say("tenseRetry"), tense == TaughtVerbForm.NearFuture ? Say("presentNote") : null, candidates, pointPlace, tense == TaughtVerbForm.SimpleFuture ? Say("futureNote") : null, build, Say("negationRetry"), holdEnglish, lemma, lemma is null ? null : Say("lemmaRetry"), alsoOn, pointWhile, holdShop, meeting, slot, word, slot is null && word is null ? null : Say("valueRetry"))
        {
            Checks = ParseChecks(lesson, id, type, element, locale),
            PurchaseCount = purchaseCount,
        };
    }

    internal static string CheckId(string step, int number) => $"{step}.check.{number.ToString(CultureInfo.InvariantCulture)}";

    private static IReadOnlyList<LessonCheck> ParseChecks(string lesson, string step, LessonStepType type, JsonElement element, LocaleText locale)
    {
        if (!element.TryGetProperty("checks", out var answers))
        {
            return [];
        }

        if (type != LessonStepType.Recap || answers.ValueKind != JsonValueKind.Array || answers.GetArrayLength() == 0)
        {
            throw Bad(lesson, $"step '{step}' needs a non-empty checks list on a recap");
        }

        var checks = new List<LessonCheck>();
        foreach (var answer in answers.EnumerateArray())
        {
            var key = CheckId(step, checks.Count + 1);
            var options = Options(locale, lesson, key);
            var spoken = answer.ValueKind == JsonValueKind.Object;
            var index = spoken && answer.TryGetProperty("say", out var say) ? say : answer;
            if (options.Count is < 2 or > MaxOptions || options.Distinct(StringComparer.OrdinalIgnoreCase).Count() != options.Count
                || index.ValueKind != JsonValueKind.Number || !index.TryGetInt32(out var correct) || correct < 0 || correct >= options.Count)
            {
                throw Bad(lesson, $"'{key}' needs two to four distinct options and a valid correct index");
            }

            var replies = new List<string>();
            if (spoken)
            {
                replies.Add(options[correct]);
                if (answer.TryGetProperty("also", out var also))
                {
                    if (also.ValueKind != JsonValueKind.Array || also.EnumerateArray().Any(static a => a.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(a.GetString())))
                    {
                        throw Bad(lesson, $"'{key}' needs a list of additional answers");
                    }

                    replies.AddRange(also.EnumerateArray().Select(static a => a.GetString()!));
                }
            }

            checks.Add(new LessonCheck(Required(locale, lesson, StepId(lesson, key, "text")), options, correct, Required(locale, lesson, StepId(lesson, key, "help")))
            {
                Answers = replies,
            });
        }

        return checks;
    }

    // The candidates of a review step (X06, R07): each names a phrase, the NPC's line that asks it (its meaning is the line's own, line.<id> in the locale) and
    // optionally the prompt (default: the row's).
    private static List<ReviewCandidate> ParseCandidates(string lesson, string step, JsonElement element, PhraseSheet sheet, IReadOnlyList<SpeechLine> speech, IReadOnlyDictionary<string, PromptSpec> prompts, LocaleText locale)
    {
        if (!element.TryGetProperty("candidates", out var listed) || listed.ValueKind != JsonValueKind.Array || listed.GetArrayLength() == 0)
        {
            throw Bad(lesson, $"step '{step}' is a review and needs a non-empty \"candidates\" list");
        }

        var candidates = new List<ReviewCandidate>();
        foreach (var item in listed.EnumerateArray())
        {
            var (phrase, prompt) = PhraseAndPrompt(lesson, step, item, sheet, prompts);
            if (candidates.Any(c => string.Equals(c.Phrase, phrase, StringComparison.Ordinal)))
            {
                throw Bad(lesson, $"step '{step}' lists the phrase '{phrase}' twice");
            }

            var line = LineOf(lesson, step, Text(item, "line"), speech);
            candidates.Add(new ReviewCandidate(phrase, prompt, line, Required(locale, lesson, "line." + line.LineId)));
        }

        return candidates;
    }

    private static (string Phrase, string Prompt) PhraseAndPrompt(string lesson, string step, JsonElement element, PhraseSheet sheet, IReadOnlyDictionary<string, PromptSpec> prompts)
    {
        var phraseId = Text(element, "phrase");
        var row = sheet.Find(phraseId) ?? throw Bad(lesson, $"step '{step}' names the phrase '{phraseId}', which is not in the phrase sheet");
        if (!row.IsLearnerPhrase || row.Intent is null)
        {
            throw Bad(lesson, $"step '{step}' names '{phraseId}', a phrase the learner does not say");
        }

        var promptId = Optional(element, "prompt") ?? row.Prompt ?? throw Bad(lesson, $"step '{step}' has no prompt and the phrase '{phraseId}' has none either");
        if (!prompts.TryGetValue(promptId, out var prompt))
        {
            throw Bad(lesson, $"step '{step}' is evaluated at the prompt '{promptId}', which the bundle does not have");
        }

        if (!prompt.AllowedIntentIds.Contains(row.Intent, StringComparer.Ordinal))
        {
            throw Bad(lesson, $"step '{step}': the prompt '{promptId}' does not allow the intent '{row.Intent}' of the phrase '{phraseId}', so the core could not recognise it");
        }

        return (phraseId, promptId);
    }

    private static SpeechLine LineOf(string lesson, string step, string lineId, IReadOnlyList<SpeechLine> speech) =>
        speech.FirstOrDefault(l => string.Equals(l.LineId, lineId, StringComparison.Ordinal))
        ?? throw Bad(lesson, $"step '{step}' plays the line '{lineId}', which has no pre-rendered speech line in the bundle");

    private static InvalidDataException Bad(string lesson, string problem) => new($"{GameFiles.Lessons}: the lesson '{lesson}' {problem}.");

    /// <summary>The locale id of a lesson's own text: <c>lesson.&lt;id&gt;.&lt;field&gt;</c> (title, text, summary, objective).</summary>
    /// <param name="lesson">The lesson's id.</param>
    /// <param name="field">The field.</param>
    public static string LessonId(string lesson, string field) => "lesson." + lesson + "." + field;

    /// <summary>The locale id of a step's text: <c>lesson.&lt;id&gt;.&lt;step&gt;.&lt;field&gt;</c> (text, translation, help, retry, personRetry, tenseRetry, lemmaRetry, negationRetry, valueRetry, presentNote, futureNote, hud, option.&lt;n&gt;).</summary>
    /// <param name="lesson">The lesson's id.</param>
    /// <param name="step">The step's id.</param>
    /// <param name="field">The field.</param>
    public static string StepId(string lesson, string step, string field) => "lesson." + lesson + "." + step + "." + field;

    /// <summary>The most options a listen step offers (<c>option.1</c> to <c>option.4</c>).</summary>
    public const int MaxOptions = 4;

    private static string Required(LocaleText locale, string lesson, string id) =>
        locale.Find(id) ?? throw Bad(lesson, $"has no text '{id}' in the locale {locale.Code}");

    // A listen step's options: option.1, option.2, ... in the locale, as many as follow one another.
    private static List<string> Options(LocaleText locale, string lesson, string step)
    {
        var options = new List<string>();
        while (options.Count < MaxOptions + 1 && locale.Find(StepId(lesson, step, "option." + (options.Count + 1).ToString(CultureInfo.InvariantCulture))) is { } option)
        {
            options.Add(option);
        }

        return options;
    }

    private static string Text(JsonElement element, string name)
    {
        if (!element.TryGetProperty(name, out var value) || value.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(value.GetString()))
        {
            throw new InvalidDataException($"{GameFiles.Lessons}: the text '{name}' is missing or empty{(element.TryGetProperty("id", out var id) && id.ValueKind == JsonValueKind.String ? $" (in '{id.GetString()}')" : string.Empty)}.");
        }

        return value.GetString()!;
    }

    private static string? Optional(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(value.GetString()) ? value.GetString() : null;
}
