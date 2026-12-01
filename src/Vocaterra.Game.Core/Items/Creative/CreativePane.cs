namespace Vocaterra.Game.Core.Items.Creative;

/// <summary>One ingredient of a recipe in the hover pane.</summary>
/// <param name="Item">The ingredient.</param>
/// <param name="Label">Its Spanish label.</param>
/// <param name="Count">How many one craft uses.</param>
public sealed record CreativeIngredient(ItemId Item, string Label, int Count);

/// <summary>One recipe in the hover pane (JEI's recipe view): what a craft makes, what it uses and where.</summary>
/// <param name="Repairs">Whether the row repairs the item instead of making it (I07).</param>
/// <param name="OutputCount">How many one craft gives.</param>
/// <param name="Ingredients">What one craft uses up.</param>
/// <param name="Station">The Spanish noun of the station, or <see langword="null"/> when the hands do.</param>
/// <param name="StationEnglish">The station's English word, or <see langword="null"/>.</param>
public sealed record CreativeRecipe(bool Repairs, int OutputCount, IReadOnlyList<CreativeIngredient> Ingredients, string? Station, string? StationEnglish);

/// <summary>What the craft-anything screen says about the hovered item: its labels, its stack limit and its recipes (none when it is gathered, bought or given).</summary>
/// <param name="Item">The item with its Spanish label and English word.</param>
/// <param name="StackLimit">How many one slot holds.</param>
/// <param name="Recipes">Every recipe whose output is the item.</param>
public sealed record CreativePane(CreativeItem Item, int StackLimit, IReadOnlyList<CreativeRecipe> Recipes);
