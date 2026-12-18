using Vocaterra.Game.Core.Dialogue;
using Vocaterra.Game.Core.Input;
using Vocaterra.Game.Core.Npc;
using Vocaterra.Game.Core.Tests.TestSupport;

namespace Vocaterra.Game.Core.Tests.Dialogue;

/// <summary>U06: one page of lines per NPC.</summary>
public sealed class PanelPagesTests
{
    private static NpcOpening Opening(string npc, string line, bool hostTurn = false) => new(npc, "prompt", [line], hostTurn, [], false);

    private static DialogueModel Model()
    {
        var session = RouteScene.NewSession(TestGame.Bundle, TestGame.Nouns);
        return new DialogueModel(new InputFocus(), session.OpeningLine, session.Data, session.Phrases, session.Locale);
    }

    [Fact]
    public void EachNpcKeepsItsOwnPageAcrossASwitch()
    {
        var dialogue = Model();
        dialogue.Open(Opening("shopkeeper", "¿Qué necesitas?"), "Tendero");
        dialogue.AddHint("una pista");
        dialogue.Close();
        dialogue.Open(Opening("baker", "¡Hola!"), "Panadera");
        Assert.Equal(["¡Hola!"], dialogue.Lines.Select(static l => l.Text));
        dialogue.Close();
        dialogue.Open(Opening("shopkeeper", "¿Qué necesitas?"), "Tendero");
        Assert.Equal(["¿Qué necesitas?", "una pista", "¿Qué necesitas?"], dialogue.Lines.Select(static l => l.Text));
        Assert.Equal("¿Qué necesitas?", Assert.Single(dialogue.PanelRows()).Line.Text);
        Assert.Equal(["baker", "shopkeeper"], dialogue.Pages.Keys.Order(StringComparer.Ordinal));
    }

    [Fact]
    public void WhatBelongsToTheLastExchangeStillResetsOnASwitch()
    {
        var dialogue = Model();
        dialogue.Open(Opening("shopkeeper", "¿Qué necesitas?"), "Tendero");
        dialogue.ToggleExpanded();
        dialogue.ScrollOlder();
        dialogue.Close();
        dialogue.Open(Opening("baker", "¡Hola!"), "Panadera");
        Assert.False(dialogue.Expanded);
        Assert.Equal(0, dialogue.ScrollBack);
        Assert.Null(dialogue.Heard);
        Assert.Null(dialogue.CoachingLine);
    }

    [Fact]
    public void TheCapAppliesPerPage()
    {
        Assert.Equal(200, DialogueModel.MaxLines);
        var dialogue = Model();
        dialogue.Open(Opening("baker", "¡Hola!"), "Panadera");
        for (var i = 0; i < DialogueModel.MaxLines + 5; i++)
        {
            dialogue.AddNpcLine($"línea {i}");
        }

        Assert.Equal(DialogueModel.MaxLines, dialogue.Lines.Count);
        Assert.Equal("línea 204", dialogue.Lines[^1].Text);
        dialogue.Close();
        dialogue.Open(Opening("shopkeeper", "¿Qué necesitas?"), "Tendero");
        Assert.Single(dialogue.Lines);
        dialogue.Close();
        dialogue.Open(Opening("baker", "¡Hola!"), "Panadera");
        Assert.Equal(DialogueModel.MaxLines, dialogue.Lines.Count); // the baker's page was not touched by the shopkeeper's
    }

    [Fact]
    public void ReturnVisitShowsTheSpokenOpeningOnceAndKeepsThePreviousVisitInHistory()
    {
        var dialogue = Model();
        dialogue.Open(Opening("guide", "¡Hola!", hostTurn: true), "Luna");
        dialogue.AddNpcLine("¿Quieres fruta?");
        var greeting = Opening("guide", "¡Hola! Soy la guía. ¿En qué te ayudo?");
        for (var i = 0; i < 2; i++)
        {
            dialogue.Close();
            dialogue.Open(greeting, "Luna");
            Assert.Equal(greeting.Lines, dialogue.PanelRows().Select(r => r.Line.Text));
        }

        dialogue.ToggleExpanded();
        Assert.Equal(["¡Hola!", "¿Quieres fruta?", greeting.Lines.Single()], dialogue.PanelRows().Select(r => r.Line.Text));
    }
}
