using Vocaterra.Game.Core.Language.Lessons;
using Vocaterra.Game.Core.Language.Speech;

namespace Vocaterra.Authoring;

/// <summary>A line an NPC says in a lesson step: who, the Spanish and what it means.</summary>
/// <param name="LineId">The speech line's id.</param>
/// <param name="Speaker">The speaker (<c>guide</c>, <c>baker</c>).</param>
/// <param name="Text">The Spanish as said.</param>
/// <param name="English">What it means, in the support language, or <see langword="null"/>.</param>
public sealed record ScriptLine(string LineId, string Speaker, string Text, string? English);

/// <summary>One phrase a review step may ask.</summary>
/// <param name="Phrase">The phrase's id.</param>
/// <param name="Prompt">The prompt it is evaluated at.</param>
/// <param name="Line">The line the NPC asks it with.</param>
public sealed record ScriptCandidate(string Phrase, string Prompt, ScriptLine Line);

/// <summary>One step of a lesson as a person reads it.</summary>
/// <param name="Id">The step's id.</param>
/// <param name="Type">The step's type (<c>explain</c>, <c>answer</c>, ...).</param>
/// <param name="Npc">The NPC the step is said at.</param>
/// <param name="English">The text the learner reads.</param>
/// <param name="Spoken">The line the NPC says, or <see langword="null"/>.</param>
/// <param name="Phrase">For a step that waits on a turn, the phrase's id.</param>
/// <param name="Prompt">For such a step, the prompt it is evaluated at.</param>
/// <param name="Accepted">The Spanish the step accepts: the phrase as taught and its variants.</param>
/// <param name="Options">For a listen step, the options shown.</param>
/// <param name="Correct">For a listen step, the index of the right option.</param>
/// <param name="Wait">For a do step, what the world must do (<c>talk_opened at baker</c>), and where the beacon points.</param>
/// <param name="Help">The hint, or <see langword="null"/>.</param>
/// <param name="Retry">The line shown after a miss, or <see langword="null"/>.</param>
/// <param name="Notes">Other things the step asks of the answer: the person, the tense, the attempts.</param>
/// <param name="Candidates">For a review step, the phrases it may ask.</param>
public sealed record ScriptStep(
    string Id,
    string Type,
    string Npc,
    string English,
    ScriptLine? Spoken,
    string? Phrase,
    string? Prompt,
    IReadOnlyList<string> Accepted,
    IReadOnlyList<string> Options,
    int? Correct,
    string? Wait,
    string? Help,
    string? Retry,
    IReadOnlyList<string> Notes,
    IReadOnlyList<ScriptCandidate> Candidates);

/// <summary>A lesson as a script a person can review: its header and each step with its prompt, the accepted answers, the lines spoken and the English text.</summary>
/// <param name="Id">The lesson's id.</param>
/// <param name="Npc">The NPC who teaches it.</param>
/// <param name="Level">Its level (<c>a1</c>, <c>a2</c>).</param>
/// <param name="Title">Its title.</param>
/// <param name="English">Its introduction.</param>
/// <param name="Summary">What the learner can say once it is done, or <see langword="null"/>.</param>
/// <param name="After">The lesson that must be done first, or <see langword="null"/>.</param>
/// <param name="Session">The play session it unlocks in.</param>
/// <param name="AutoStart">Whether it starts by itself.</param>
/// <param name="Verbs">The verb forms it teaches.</param>
/// <param name="Steps">The steps in order.</param>
public sealed record LessonScript(
    string Id,
    string Npc,
    string Level,
    string Title,
    string English,
    string? Summary,
    string? After,
    int Session,
    bool AutoStart,
    IReadOnlyList<string> Verbs,
    IReadOnlyList<ScriptStep> Steps)
{
    /// <summary>The ids of the lessons, in the order of the lesson index.</summary>
    /// <param name="workspace">The workspace (its data must have loaded).</param>
    public static IReadOnlyList<string> Ids(Workspace workspace)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        return workspace.Data?.Lessons.Lessons.Select(static l => l.Id).ToList() ?? [];
    }

    /// <summary>Reads a lesson from a loaded workspace, or <see langword="null"/> when there is no such lesson.</summary>
    /// <param name="workspace">The workspace (its data must have loaded).</param>
    /// <param name="id">The lesson's id.</param>
    public static LessonScript? Of(Workspace workspace, string id)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        ArgumentNullException.ThrowIfNull(id);
        if (workspace.Data is not { } data || data.Lessons.Find(id) is not { } lesson)
        {
            return null;
        }

        ScriptLine Say(SpeechLine line) => new(line.LineId, line.Speaker, line.Text, data.Locale.Line(line.LineId));
        var steps = new List<ScriptStep>();
        foreach (var step in lesson.Steps)
        {
            var row = step.Phrase is { } phrase ? data.Phrases.Find(phrase) : null;
            var notes = new List<string>();
            if (step.Person is { } person)
            {
                notes.Add("person " + person);
            }

            if (step.Tense is { } tense)
            {
                notes.Add("tense " + tense);
            }

            if (step.PointPlace is { } place)
            {
                notes.Add("beacon at place " + place);
            }

            if (step.Point is { } point)
            {
                notes.Add("beacon at noun " + point);
            }

            if (step.Hud is { } hud)
            {
                notes.Add("hud: " + hud);
            }

            if (step.WaitsOnTurn || step.Type == LessonStepType.Listen)
            {
                notes.Add("attempts " + step.Attempts);
            }

            steps.Add(new ScriptStep(
                step.Id,
                LessonStepTypes.Of(step.Type),
                lesson.NpcOf(step),
                step.English,
                step.Line is { } spoken ? Say(spoken) : null,
                step.Phrase,
                step.Prompt,
                row is null ? [] : row.Texts.ToList(),
                step.Options,
                step.Type == LessonStepType.Listen ? step.Correct : null,
                step.Trigger is { } trigger ? trigger.Event + (trigger.Npc is { } at ? " at " + at : string.Empty) + (trigger.Detail is { } detail ? " (" + detail + ")" : string.Empty) : null,
                step.Help,
                step.Retry,
                notes,
                (step.Candidates ?? []).Select(c => new ScriptCandidate(c.Phrase, c.Prompt, Say(c.Line))).ToList()));
        }

        return new LessonScript(
            lesson.Id,
            lesson.Npc,
            lesson.Level,
            lesson.Title,
            lesson.English,
            lesson.Summary,
            lesson.After,
            lesson.Session,
            lesson.AutoStart,
            lesson.TaughtVerbs.Select(static v => $"{v.Lemma} {v.Person}{v.Number} {v.Tense}").ToList(),
            steps);
    }
}
