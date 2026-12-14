// Adapted from shudnal My Little UI 1.2.35. See Modules.md.
using System.Collections.Generic;
using HarmonyLib;
using TMPro;
using UnityEngine;

namespace AllInOne.Display.Crafting;

public static class CraftNew
{
	[HarmonyPatch(typeof(InventoryGui), "UpdateRecipeList")]
	public static class InventoryGui_UpdateRecipeList_CraftNewRecipeMark
	{
		[HarmonyPriority(0)]
		public static void Postfix()
		{
			UpdateCraftNewMark();
		}
	}

	[HarmonyPatch(typeof(Player), "Load")]
	public static class Player_Load_FillRequiredItems
	{
		[HarmonyPriority(0)]
		public static void Postfix()
		{
			FillRequiredItems();
		}
	}

	public static readonly HashSet<string> requiredItems = new HashSet<string>();

	public static bool IsEnabled => DisplayModule.Enabled && DisplayModule.craftingNewMarkEnabled.Value;

	public static bool IsItemToShow(ItemDrop.ItemData item)
	{
		return (bool)Player.m_localPlayer && !Player.m_localPlayer.IsKnownMaterial(item.m_shared.m_name) && (!DisplayModule.craftingNewMarkShowOnlyWithUnlocks.Value || requiredItems.Contains(item.m_shared.m_name));
	}

	public static void UpdateCraftNewMark()
	{
		if (!IsEnabled)
		{
			return;
		}
		InventoryGui instance = InventoryGui.instance;
		if ((object)instance == null || !instance.InCraftTab() || InventoryGui.instance.m_availableRecipes.Count == 0 || requiredItems.Count == 0)
		{
			return;
		}
		foreach (InventoryGui.RecipeDataPair availableRecipe in InventoryGui.instance.m_availableRecipes)
		{
			if (availableRecipe.ItemData == null && availableRecipe.InterfaceElement != null && availableRecipe.Recipe != null && IsItemToShow(availableRecipe.Recipe.m_item.m_itemData))
			{
				TMP_Text tMP_Text = availableRecipe.InterfaceElement.transform.Find("QualityLevel")?.GetComponent<TMP_Text>();
				if (!tMP_Text.gameObject.activeSelf)
				{
					tMP_Text.SetText(DisplayModule.craftingNewMarkText.Value);
					tMP_Text.fontStyle = DisplayModule.craftingNewMarkFontStyle.Value;
					tMP_Text.fontSize = DisplayModule.craftingNewMarkFontSize.Value;
					tMP_Text.color = DisplayModule.craftingNewMarkColor.Value;
					tMP_Text.gameObject.SetActive(value: true);
				}
			}
		}
	}

	public static void FillRequiredItems()
	{
		requiredItems.Clear();
		if (!ObjectDB.instance)
		{
			return;
		}
		foreach (GameObject item in ObjectDB.instance.m_items)
		{
			if (!(item != null))
			{
				continue;
			}
			ItemDrop component = item.GetComponent<ItemDrop>();
			if ((object)component == null)
			{
				continue;
			}
			ItemDrop.ItemData itemData = component.m_itemData;
			if (itemData == null)
			{
				continue;
			}
			ItemDrop.ItemData.SharedData shared = itemData.m_shared;
			if (shared == null)
			{
				continue;
			}
			PieceTable buildPieces = shared.m_buildPieces;
			if ((object)buildPieces == null)
			{
				continue;
			}
			foreach (GameObject piece in buildPieces.m_pieces)
			{
				if (!(piece != null))
				{
					continue;
				}
				Piece component2 = piece.GetComponent<Piece>();
				if ((object)component2 == null || component2.m_resources == null)
				{
					continue;
				}
				Piece.Requirement[] resources = component2.m_resources;
				foreach (Piece.Requirement requirement in resources)
				{
					if (!(requirement.m_resItem != null))
					{
						continue;
					}
					ItemDrop.ItemData itemData2 = requirement.m_resItem.m_itemData;
					if (itemData2 != null)
					{
						ItemDrop.ItemData.SharedData shared2 = itemData2.m_shared;
						if (shared2 != null)
						{
							requiredItems.Add(shared2.m_name);
						}
					}
				}
			}
		}
		foreach (Recipe recipe in ObjectDB.instance.m_recipes)
		{
			if (recipe.m_resources == null)
			{
				continue;
			}
			Piece.Requirement[] resources2 = recipe.m_resources;
			foreach (Piece.Requirement requirement2 in resources2)
			{
				if (!(requirement2.m_resItem != null))
				{
					continue;
				}
				ItemDrop.ItemData itemData3 = requirement2.m_resItem.m_itemData;
				if (itemData3 != null)
				{
					ItemDrop.ItemData.SharedData shared3 = itemData3.m_shared;
					if (shared3 != null)
					{
						requiredItems.Add(shared3.m_name);
					}
				}
			}
		}
	}
}
