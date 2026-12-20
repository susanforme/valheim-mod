using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;

namespace AllInOne.SkillFeatures;

internal static class IngredientQuality
{
	internal enum CraftMode
	{
		None,
		Amount,
		ItemQuality
	}

	[HarmonyPatch(typeof(Player), "ConsumeResources")]
	internal static class ConsumeQualityIngredientTierPatch
	{
		private static readonly MethodInfo InventoryRemoveItemMethod = AccessTools.Method(typeof(Inventory), "RemoveItem", new Type[4]
		{
			typeof(string),
			typeof(int),
			typeof(int),
			typeof(bool)
		});

		private static readonly MethodInfo RemoveItemAtLowestTierMethod = AccessTools.Method(typeof(IngredientQuality), "RemoveItemAtLowestTier");

		[HarmonyTranspiler]
		[HarmonyPriority(0)]
		private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
		{
			List<CodeInstruction> list = new List<CodeInstruction>(instructions);
			List<CodeInstruction> list2 = list.FindAll((CodeInstruction instruction) => instruction.Calls(InventoryRemoveItemMethod));
			if (list2.Count != 1)
			{
				Logger.LogWarning($"Unable to patch ingredient quality consumption. Expected 1 call to Inventory.RemoveItem in Player.ConsumeResources, found {list2.Count}, it was likely replaced by another mod. Skipping this patch, crafts will consume ingredients of any quality tier.");
				return list;
			}
			list2[0].opcode = OpCodes.Call;
			list2[0].operand = RemoveItemAtLowestTierMethod;
			return list;
		}
	}

	private static int[] TierCounts = new int[6];

	internal static bool AnyFeatureEnabled
	{
		get
		{
			if (!PerkConfig.EnableQualityIngredientScaling.Value)
			{
				return PerkConfig.ScaleCraftedEquipmentQuality.Value;
			}
			return true;
		}
	}

	internal static bool HasQuality(Piece.Requirement requirement)
	{
		if (requirement == null || requirement.m_resItem == null)
		{
			return false;
		}
		return requirement.m_resItem.m_itemData.m_shared.m_maxQuality > 1;
	}

	internal static bool CarriesQuality(Piece.Requirement requirement)
	{
		if (!HasQuality(requirement))
		{
			return false;
		}
		ItemDrop.ItemData.SharedData shared = requirement.m_resItem.m_itemData.m_shared;
		if (PerkConfig.RestrictQualityScalingToFish.Value)
		{
			return shared.m_itemType == ItemDrop.ItemData.ItemType.Fish;
		}
		return true;
	}

	internal static bool IsSpentAt(Piece.Requirement requirement, CraftingStation station)
	{
		if (requirement == null || requirement.m_resItem == null)
		{
			return false;
		}
		if (!(station != null))
		{
			return !requirement.m_upgraderResource;
		}
		return station.m_upgrader == requirement.m_upgraderResource;
	}

	internal static CraftMode Classify(Recipe recipe, CraftingStation station, out int amountIndex)
	{
		amountIndex = -1;
		if (recipe == null || recipe.m_item == null)
		{
			return CraftMode.None;
		}
		if (recipe.m_requireOnlyOneIngredient)
		{
			return CraftMode.None;
		}
		Piece.Requirement[] resources = recipe.m_resources;
		if (resources == null)
		{
			return CraftMode.None;
		}
		int num = 0;
		int num2 = 0;
		int num3 = -1;
		for (int i = 0; i < resources.Length; i++)
		{
			if (IsSpentAt(resources[i], station) && HasQuality(resources[i]))
			{
				num++;
				if (CarriesQuality(resources[i]))
				{
					num2++;
					num3 = i;
				}
			}
		}
		if (num == 0)
		{
			return CraftMode.None;
		}
		if (recipe.m_item.m_itemData.m_shared.m_maxQuality > 1)
		{
			if (!PerkConfig.ScaleCraftedEquipmentQuality.Value)
			{
				return CraftMode.None;
			}
			return CraftMode.ItemQuality;
		}
		if (!PerkConfig.EnableQualityIngredientScaling.Value)
		{
			return CraftMode.None;
		}
		if (num > 1 || num2 != 1)
		{
			return CraftMode.None;
		}
		if (recipe.m_item.m_itemData.m_shared.m_maxStackSize <= 1 && !PerkConfig.ScaleNonStackingCraftOutputs.Value)
		{
			return CraftMode.None;
		}
		amountIndex = num3;
		return CraftMode.Amount;
	}

	internal static int PanelCraftMultiplier()
	{
		InventoryGui instance = InventoryGui.instance;
		if (instance == null || instance.m_selectedRecipe.ItemData != null)
		{
			return 1;
		}
		if (!ZInput.GetButton("AltPlace") && !ZInput.GetButton("JoyLStick"))
		{
			return 1;
		}
		return instance.m_multiCraftAmount;
	}

	internal static int SelectTier(Inventory inventory, ItemDrop.ItemData prototype, int required)
	{
		if (prototype == null)
		{
			return 0;
		}
		var player = Player.m_localPlayer;
		if (player && inventory == player.GetInventory() && required > 0 && prototype.m_shared.m_maxQuality > 1 &&
			AllInOne.CraftFromContainers.Enabled && AllInOne.CraftFromContainers.AllowByKey())
			return AllInOne.CraftFromContainers.SelectTier(player, prototype.m_shared.m_name, prototype.m_shared.m_maxQuality, required);
		return SelectTier(inventory, prototype.m_shared.m_name, prototype.m_shared.m_maxQuality, required);
	}

	internal static int SelectTier(Inventory inventory, string name, int maxQuality, int required)
	{
		if (inventory == null || name == null || required <= 0 || Storage.KeptItems.Contains(name) && Storage.KeptItems.IsBag(inventory))
		{
			return 0;
		}
		if (maxQuality <= 1)
		{
			return 0;
		}
		if (TierCounts.Length < maxQuality + 1)
		{
			TierCounts = new int[maxQuality + 1];
		}
		Array.Clear(TierCounts, 0, maxQuality + 1);
		foreach (ItemDrop.ItemData item in inventory.m_inventory)
		{
			if (item != null && !(item.m_shared.m_name != name) && item.m_worldLevel >= Game.m_worldLevel && item.m_quality >= 1 && item.m_quality <= maxQuality)
			{
				TierCounts[item.m_quality] += item.m_stack;
			}
		}
		for (int i = 1; i <= maxQuality; i++)
		{
			if (TierCounts[i] >= required)
			{
				return i;
			}
		}
		return 0;
	}

	internal static void RemoveItemAtLowestTier(Inventory inventory, string name, int amount, int itemQuality, bool worldLevelBased)
	{
		if (AnyFeatureEnabled && itemQuality < 0)
		{
			ItemDrop.ItemData item = inventory.GetItem(name);
			int num = ((item != null) ? SelectTier(inventory, name, item.m_shared.m_maxQuality, amount) : 0);
			if (num > 0)
			{
				Logger.LogDebug($"Consuming {amount} {name} from quality tier {num}.");
				itemQuality = num;
			}
		}
		inventory.RemoveItem(name, amount, itemQuality, worldLevelBased);
	}
}
