// Adapted from Azumatt AAA_Crafting 2.1.12. See Modules.md for provenance.
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace AzuAntiArthriticCrafting.Patches.ControllerGridNav
{
	[HarmonyPatch(typeof(InventoryGui), "UpdateRecipeGamepadInput")]
	internal static class UpdateRecipeGamepadInput_GridAware
	{
		private enum Direction
		{
			Up,
			Down,
			Left,
			Right
		}

		private static bool Prefix(InventoryGui __instance)
		{
			List<InventoryGui.RecipeDataPair> availableRecipes = __instance.m_availableRecipes;
			if (availableRecipes == null || availableRecipes.Count == 0)
			{
				return false;
			}
			int num = SafeGetSelectedIndex(__instance);
			int num2 = DetectColumns(__instance);
			if (num2 <= 0)
			{
				num2 = 1;
			}
			bool flag = false;
			if (ZInput.GetButtonDown("JoyLStickDown") || ZInput.GetButtonDown("JoyDPadDown"))
			{
				flag = TryMove(__instance, num + num2, Direction.Down, num2);
			}
			else if (ZInput.GetButtonDown("JoyLStickUp") || ZInput.GetButtonDown("JoyDPadUp"))
			{
				flag = TryMove(__instance, num - num2, Direction.Up, num2);
			}
			else if (ZInput.GetButtonDown("JoyLStickRight") || ZInput.GetButtonDown("JoyDPadRight"))
			{
				flag = TryMove(__instance, num + 1, Direction.Right, num2);
			}
			else if (ZInput.GetButtonDown("JoyLStickLeft") || ZInput.GetButtonDown("JoyDPadLeft"))
			{
				flag = TryMove(__instance, num - 1, Direction.Left, num2);
			}
			return !flag;
		}

		private static int SafeGetSelectedIndex(InventoryGui gui)
		{
			for (int i = 0; i < gui.m_availableRecipes.Count; i++)
			{
				InventoryGui.RecipeDataPair recipeDataPair = gui.m_availableRecipes[i];
				if (recipeDataPair.Recipe == gui.m_selectedRecipe.Recipe && recipeDataPair.ItemData == gui.m_selectedRecipe.ItemData)
				{
					return i;
				}
			}
			for (int j = 0; j < gui.m_availableRecipes.Count; j++)
			{
				Transform transform = gui.m_availableRecipes[j].InterfaceElement.transform.Find("selected");
				if ((bool)transform && transform.gameObject.activeSelf)
				{
					return j;
				}
			}
			return 0;
		}

		private static int DetectColumns(InventoryGui gui)
		{
			RectTransform recipeListRoot = gui.m_recipeListRoot;
			if (!recipeListRoot)
			{
				return 1;
			}
			GridLayoutGroup component = recipeListRoot.GetComponent<GridLayoutGroup>();
			if (!component)
			{
				return 1;
			}
			if (component.constraint == GridLayoutGroup.Constraint.FixedColumnCount && component.constraintCount > 0)
			{
				return component.constraintCount;
			}
			RectTransform rectTransform = recipeListRoot.parent as RectTransform;
			if (!rectTransform)
			{
				return 1;
			}
			float num = component.cellSize.x + component.spacing.x;
			if (num <= 1f)
			{
				return 1;
			}
			return Mathf.Max(1, Mathf.FloorToInt((rectTransform.rect.width + component.spacing.x * 0.5f) / num));
		}

		private static bool TryMove(InventoryGui gui, int targetIdx, Direction dir, int columns)
		{
			int count = gui.m_availableRecipes.Count;
			int index = Mathf.Clamp(targetIdx, 0, count - 1);
			if (targetIdx >= 0 && targetIdx < count)
			{
				gui.SetRecipe(index, true);
				return true;
			}
			if (PaginatorPatches.CraftingWindowPaginator != null)
			{
				string text = dir switch
				{
					Direction.Down => "Pagination/PageNext",
					Direction.Right => "Pagination/PageNext",
					Direction.Up => "Pagination/PagePrevious",
					Direction.Left => "Pagination/PagePrevious",
					_ => null,
				};
				if (!string.IsNullOrEmpty(text))
				{
					Transform transform = PaginatorPatches.CraftingWindowPaginator.transform.Find(text);
					Button button = (transform ? transform.GetComponent<Button>() : null);
					if ((bool)button && button.isActiveAndEnabled && button.interactable)
					{
						button.onClick.Invoke();
						int count2 = gui.m_availableRecipes.Count;
						if (count2 == 0)
						{
							return true;
						}
						int num = SafeMod(SafeGetSelectedIndex(gui), columns);
						switch (dir)
						{
						case Direction.Down:
						{
							int index3 = Mathf.Min(num, count2 - 1);
							gui.SetRecipe(index3, true);
							break;
						}
						case Direction.Up:
						{
							int index2 = Mathf.Min((count2 - 1) / columns * columns + num, count2 - 1);
							gui.SetRecipe(index2, true);
							break;
						}
						case Direction.Right:
							gui.SetRecipe(0, true);
							break;
						case Direction.Left:
							gui.SetRecipe(count2 - 1, true);
							break;
						}
						return true;
					}
				}
			}
			gui.SetRecipe(index, true);
			return true;
		}

		private static int SafeMod(int a, int m)
		{
			if (m <= 0)
			{
				return 0;
			}
			int num = a % m;
			if (num >= 0)
			{
				return num;
			}
			return num + m;
		}
	}
}
