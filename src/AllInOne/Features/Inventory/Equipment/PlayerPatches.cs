using AllInOne.InventoryFeatures.Interface;
using AllInOne.InventoryFeatures.Recipes;
using Bags = global::AdventureBackpacks.AdventureBackpacks;
using System;
using System.Collections.Generic;
using System.Linq;
using AdventureBackpacks.Assets.Effects;
using AdventureBackpacks.Assets.Factories;
using AdventureBackpacks.Extensions;
using HarmonyLib;

namespace AllInOne.InventoryFeatures.Equipment;

public class PlayerPatches
{
	[HarmonyPatch(typeof(Player), "HaveRequirements", new Type[]
	{
		typeof(Piece),
		typeof(Player.RequirementMode)
	})]
	private static class PlayerHaveRequirementsPatch
	{
		[HarmonyPrepare]
		private static bool Prepare()
		{
			return !PlayerExtensions.IsDedicatedOrHeadless();
		}

		[HarmonyPrefix]
		[HarmonyPriority(900)]
		private static void Prefix(Player __instance)
		{
			if (__instance != null && __instance == Player.m_localPlayer)
			{
				CraftingContext.Enter();
			}
		}

		[HarmonyFinalizer]
		[HarmonyPriority(100)]
		private static void Finalizer(Player __instance)
		{
			if (__instance != null && __instance == Player.m_localPlayer)
			{
				CraftingContext.Exit();
			}
		}
	}

	[HarmonyPatch(typeof(Player), "HaveRequirements", new Type[]
	{
		typeof(Recipe),
		typeof(bool),
		typeof(int),
		typeof(int)
	})]
	private static class PlayerHaveRequirementsRecipePatch
	{
		[HarmonyPrepare]
		private static bool Prepare()
		{
			return !PlayerExtensions.IsDedicatedOrHeadless();
		}

		[HarmonyPrefix]
		[HarmonyPriority(900)]
		private static void Prefix(Player __instance)
		{
			if (__instance != null && __instance == Player.m_localPlayer)
			{
				CraftingContext.Enter();
			}
		}

		[HarmonyFinalizer]
		[HarmonyPriority(100)]
		private static void Finalizer(Player __instance)
		{
			if (__instance != null && __instance == Player.m_localPlayer)
			{
				CraftingContext.Exit();
			}
		}
	}

	[HarmonyPatch(typeof(Player), "HaveRequirementItems", new Type[]
	{
		typeof(Recipe),
		typeof(bool),
		typeof(int),
		typeof(int)
	})]
	private static class PlayerHaveRequirementItemsPatch
	{
		[HarmonyPrepare]
		private static bool Prepare()
		{
			return !PlayerExtensions.IsDedicatedOrHeadless();
		}

		[HarmonyPrefix]
		[HarmonyPriority(900)]
		private static void Prefix(Player __instance)
		{
			if (__instance != null && __instance == Player.m_localPlayer)
			{
				CraftingContext.Enter();
			}
		}

		[HarmonyFinalizer]
		[HarmonyPriority(100)]
		private static void Finalizer(Player __instance)
		{
			if (__instance != null && __instance == Player.m_localPlayer)
			{
				CraftingContext.Exit();
			}
		}
	}

	[HarmonyPatch(typeof(Player), "UpdatePlacement")]
	private static class PlayerUpdatePlacementPatch
	{
		[HarmonyPrepare]
		private static bool Prepare()
		{
			return !PlayerExtensions.IsDedicatedOrHeadless();
		}

		[HarmonyPrefix]
		[HarmonyPriority(900)]
		private static void Prefix(Player __instance)
		{
			if (__instance != null && __instance == Player.m_localPlayer)
			{
				CraftingContext.Enter();
			}
		}

		[HarmonyFinalizer]
		[HarmonyPriority(100)]
		private static void Finalizer(Player __instance)
		{
			if (__instance != null && __instance == Player.m_localPlayer)
			{
				CraftingContext.Exit();
			}
		}
	}

	[HarmonyPatch(typeof(Player), "GetFirstRequiredItem")]
	private static class PlayerGetFirstRequiredItemPatch
	{
		[HarmonyPrepare]
		private static bool Prepare()
		{
			return !PlayerExtensions.IsDedicatedOrHeadless();
		}

		[HarmonyPostfix]
		private static void AllInOne_BackpackIngredient(Player __instance, Inventory inventory, Recipe recipe, int qualityLevel, ref int amount, ref int extraAmount, int craftMultiplier, ref ItemDrop.ItemData __result)
		{
			if (__result != null || recipe == null || recipe.m_resources == null || !CraftFromBackpack.CanCraftFromBackpack(__instance, out var backpackInventory))
			{
				return;
			}
			CraftingStation currentCraftingStation = __instance.GetCurrentCraftingStation();
			Piece.Requirement[] resources = recipe.m_resources;
			foreach (Piece.Requirement requirement in resources)
			{
				if ((currentCraftingStation != null && currentCraftingStation.m_upgrader != requirement.m_upgraderResource) || (currentCraftingStation == null && requirement.m_upgraderResource) || !requirement.m_resItem || requirement.m_resItem.m_itemData == null || requirement.m_resItem.m_itemData.m_shared == null)
				{
					continue;
				}
				int neededAmount = requirement.GetAmount(qualityLevel) * craftMultiplier;
				if (neededAmount <= 0)
				{
					continue;
				}
				string reqName = requirement.m_resItem.m_itemData.m_shared.m_name;
				int q;
				for (q = 1; q <= requirement.m_resItem.m_itemData.m_shared.m_maxQuality; q++)
				{
					int num = backpackInventory.CountItems(reqName, q);
					if (CraftFromBackpack.LeaveOneItemInBackpack != null && CraftFromBackpack.LeaveOneItemInBackpack.Value && num > 0)
					{
						num = Math.Max(0, num - 1);
					}
					// In a crafting scope CountItems already includes usable backpack stock.
					if (inventory.CountItems(reqName, q) + (CraftingContext.IsActive ? 0 : num) < neededAmount)
					{
						continue;
					}
					List<ItemDrop.ItemData> allItems = backpackInventory.GetAllItems();
					ItemDrop.ItemData itemData = allItems?.FirstOrDefault((ItemDrop.ItemData x) => x != null && x.m_shared != null && string.Equals(x.m_shared.m_name, reqName) && x.m_quality == q && x.m_stack >= neededAmount);
					if (itemData == null)
					{
						itemData = allItems?.FirstOrDefault((ItemDrop.ItemData x) => x != null && x.m_shared != null && string.Equals(x.m_shared.m_name, reqName) && x.m_quality == q);
					}
					if (itemData != null)
					{
						amount = neededAmount;
						extraAmount = requirement.m_extraAmountOnlyOneIngredient;
						__result = itemData;
						return;
					}
				}
			}
		}
	}

	[HarmonyPatch(typeof(Player), "OnDestroy")]
	private static class PlayerOnDestroyPatch
	{
		[HarmonyPrepare]
		private static bool Prepare()
		{
			return !PlayerExtensions.IsDedicatedOrHeadless();
		}

		[HarmonyPostfix]
		private static void Postfix(Player __instance)
		{
			if (__instance != null && __instance == Player.m_localPlayer)
			{
				CraftingContext.Reset();
			}
		}
	}

	[HarmonyPatch(typeof(Player), "OnDeath")]
	private static class PlayerOnDeathPatch
	{
		[HarmonyPrepare]
		private static bool Prepare()
		{
			return !PlayerExtensions.IsDedicatedOrHeadless();
		}

		[HarmonyPrefix]
		private static void Prefix(Player __instance)
		{
			if (__instance != null && __instance == Player.m_localPlayer)
			{
				Bags.PushBypassMoveProtection();
			}
		}

		[HarmonyFinalizer]
		private static void Finalizer(Player __instance)
		{
			if (__instance != null && __instance == Player.m_localPlayer)
			{
				Bags.PopBypassMoveProtection();
			}
		}

		[HarmonyPostfix]
		private static void Postfix(Player __instance)
		{
			if (__instance != null && __instance == Player.m_localPlayer)
			{
				CraftingContext.Reset();
			}
		}
	}

	[HarmonyPatch(typeof(Player), "UpdateEnvStatusEffects")]
	internal static class PlayerUpdateEnvStatusEffectsPatch
	{
		public static bool IsUpdatingEnvStatusEffects { get; private set; }

		[HarmonyPrepare]
		private static bool Prepare()
		{
			return !PlayerExtensions.IsDedicatedOrHeadless();
		}

		private static void Prefix(Player __instance)
		{
			if (__instance == Player.m_localPlayer)
			{
				IsUpdatingEnvStatusEffects = true;
			}
		}

		private static void Postfix(Player __instance)
		{
			if (!(__instance == Player.m_localPlayer))
			{
				return;
			}
			IsUpdatingEnvStatusEffects = false;
			foreach (KeyValuePair<BackpackEffect, EffectsBase> effect in EffectsFactory.EffectList)
			{
				effect.Value.OnUpdateEnvStatusEffects(__instance);
			}
		}

		private static void Finalizer()
		{
			IsUpdatingEnvStatusEffects = false;
		}
	}

	[HarmonyPatch(typeof(Player), "ApplyArmorDamageMods")]
	internal static class PlayerApplyArmorDamageModsPatch
	{
		[HarmonyPrepare]
		private static bool Prepare()
		{
			return !PlayerExtensions.IsDedicatedOrHeadless();
		}

		private static void Postfix(Player __instance, ref HitData.DamageModifiers mods)
		{
			if (__instance == null || Player.m_localPlayer == null || __instance != Player.m_localPlayer || (__instance.m_shoulderItem != null && !__instance.m_shoulderItem.IsBackpack()))
			{
				return;
			}
			List<ItemDrop.ItemData> list = __instance.GetInventory()?.GetEquippedItems();
			if (list == null)
			{
				return;
			}
			for (int i = 0; i < list.Count; i++)
			{
				ItemDrop.ItemData itemData = list[i];
				if (itemData != null && itemData != __instance.m_shoulderItem && itemData.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Shoulder && !itemData.IsBackpack())
				{
					mods.Apply(itemData.m_shared.m_damageModifiers);
				}
			}
		}
	}

	[HarmonyPatch(typeof(Player), "GetBodyArmor")]
	internal static class PlayerGetBodyArmorPatch
	{
		[HarmonyPrepare]
		private static bool Prepare()
		{
			return !PlayerExtensions.IsDedicatedOrHeadless();
		}

		private static void Postfix(Player __instance, ref float __result)
		{
			if (__instance == null || Player.m_localPlayer == null || __instance != Player.m_localPlayer)
			{
				return;
			}
			Inventory inventory = __instance.GetInventory();
			if (inventory == null)
			{
				return;
			}
			List<ItemDrop.ItemData> equippedItems = inventory.GetEquippedItems();
			if (equippedItems == null)
			{
				return;
			}
			for (int i = 0; i < equippedItems.Count; i++)
			{
				ItemDrop.ItemData itemData = equippedItems[i];
				if (itemData != null && itemData != __instance.m_shoulderItem && itemData.IsBackpack())
				{
					float armor = itemData.GetArmor();
					if (armor > 0f)
					{
						__result += armor;
					}
				}
			}
		}
	}

	[HarmonyPatch(typeof(Player), "Update")]
	internal static class PlayerUpdatePatch
	{
		[HarmonyPrepare]
		private static bool Prepare()
		{
			return !PlayerExtensions.IsDedicatedOrHeadless();
		}

		[HarmonyPrefix]
		[HarmonyPriority(600)]
		private static void Prefix(Player __instance)
		{
			if (!(__instance == null) && !(Player.m_localPlayer == null) && !(__instance != Player.m_localPlayer))
			{
				ContainerTabs.CheckGamepadInput(__instance);
			}
		}
	}

	[Obsolete("Legacy reflection shim maintained for backward compatibility. Use CraftingContext and CraftFromBackpack directly.")]
	public static int AdjustCountIfEquipped(int itemCount, Player player, Piece.Requirement resource, int quality = -1)
	{
		int num = itemCount;
		if (player == null || resource == null || resource.m_resItem == null || resource.m_resItem.m_itemData == null)
		{
			return num;
		}
		string itemName = resource.m_resItem.m_itemData.m_shared?.m_name;
		if (string.IsNullOrEmpty(itemName))
		{
			return num;
		}
		if (num > 0 && resource.m_resItem.m_itemData.IsEquipable())
		{
			List<ItemDrop.ItemData> list = player.GetInventory()?.GetEquippedItems();
			if (list != null && list.Any((ItemDrop.ItemData x) => x != null && x.m_shared != null && string.Equals(x.m_shared.m_name, itemName)))
			{
				num--;
			}
		}
		if (CraftFromBackpack.CanCraftFromBackpack(player, out var _))
		{
			num += CraftFromBackpack.GetBackpackItemCount(player, itemName, quality);
		}
		return num;
	}

	[Obsolete("Legacy reflection shim maintained for backward compatibility. Use CraftingContext and CraftFromBackpack directly.")]
	public static int AdjustCountIfEquipped(int itemCount, Player player, Piece.Requirement resource)
	{
		return AdjustCountIfEquipped(itemCount, player, resource, -1);
	}

	[Obsolete("Legacy reflection shim maintained for backward compatibility. Use CraftingContext and CraftFromBackpack directly.")]
	public static int AdjustCountIfEquipped(Player player, Piece.Requirement resource, int itemCount)
	{
		return AdjustCountIfEquipped(itemCount, player, resource, -1);
	}

	[Obsolete("Legacy reflection shim maintained for backward compatibility. Use CraftingContext and CraftFromBackpack directly.")]
	public static int ConsumeUnEquippedItems(int amount, Player player, Piece.Requirement resource)
	{
		if (amount < 1 || player == null || resource == null || resource.m_resItem == null || resource.m_resItem.m_itemData == null || PlayerExtensions.IsDedicatedOrHeadless())
		{
			return amount;
		}
		string text = resource.m_resItem.m_itemData.m_shared?.m_name;
		if (string.IsNullOrEmpty(text))
		{
			return amount;
		}
		if (CraftFromBackpack.CanCraftFromBackpack(player, out var _))
		{
			return CraftFromBackpack.ConsumeCraftingItem(player, text, amount);
		}
		return amount;
	}

	[Obsolete("Legacy reflection shim maintained for backward compatibility. Use CraftingContext and CraftFromBackpack directly.")]
	public static int ConsumeUnEquippedItems(Player player, Piece.Requirement resource, int amount)
	{
		return ConsumeUnEquippedItems(amount, player, resource);
	}
}
