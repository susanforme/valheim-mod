using System;
using System.Collections.Generic;
using UnityEngine;

namespace HypnoCode.Crafting;

internal sealed class StationDef
{
	internal string Name;

	internal Func<Sprite> Icon;

	internal float UseDistance = 3f;

	internal float DiscoverRange = 6f;

	internal int Level = 1;

	internal Func<CraftingStation, int> LevelOf;

	internal Func<CraftingStation, Player, string> Refusal;

	internal Func<CraftingStation, string> HoverNote;

	internal Page[] Pages = new Page[0];

	internal int DefaultPage;

	internal Func<string> ExtraTab;

	internal Action<bool> ExtraWindow;

	internal int ExtraTabPage = -1;

	internal string RecipePrefix = "HC_";

	internal Func<ObjectDB, IEnumerable<RecipeDef>> Recipes;
}
