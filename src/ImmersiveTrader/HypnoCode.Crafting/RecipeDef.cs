using System;
using System.Collections.Generic;

namespace HypnoCode.Crafting;

internal sealed class RecipeDef
{
	internal string Key;

	internal ItemDrop Result;

	internal ItemDrop Ingredient;

	internal int Amount = 1;

	internal ItemDrop[] Ingredients;

	internal bool OnlyOne;

	internal KeyValuePair<ItemDrop, int>[] Costs;

	internal KeyValuePair<ItemDrop, int[]>[] CostsByQuality;

	internal bool Known;

	internal bool Silent;

	internal int ResultAmount = 1;

	internal int MinLevel = 1;

	internal Func<Player, bool> Allowed;
}
