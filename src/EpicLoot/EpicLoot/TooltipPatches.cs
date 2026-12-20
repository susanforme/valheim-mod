using System;
using HarmonyLib;
using JetBrains.Annotations;
using UnityEngine;

namespace EpicLoot;

public static class TooltipPatches
{
	[HarmonyPatch(typeof(InventoryGrid), "CreateItemTooltip", new Type[]
	{
		typeof(ItemDrop.ItemData),
		typeof(UITooltip)
	})]
	public static class InventoryGrid_CreateItemTooltip_Patch
	{
		[UsedImplicitly]
		[HarmonyAfter(new string[] { "kg.ValheimEnchantmentSystem" })]
		public static bool Prefix(ItemDrop.ItemData item, UITooltip tooltip, out bool __state)
		{
			__state = ItemTooltip.IsOverridden;
			if (__state)
			{
				TooltipBoxPatches.ClearComparison();
				ItemTooltip.EnterWithoutEpicLoot();
				return true;
			}
			if (item.IsEquipable() && !item.m_equipped && Player.m_localPlayer != null && ZInput.GetKey(KeyCode.LeftControl) && Player.m_localPlayer.HasEquipmentOfType(item.m_shared.m_itemType))
			{
				ItemDrop.ItemData equipmentOfType = Player.m_localPlayer.GetEquipmentOfType(item.m_shared.m_itemType);
				TooltipBoxPatches.SetComparison("<color=#AAA><i>$mod_epicloot_currentlyequipped:</i></color>" + equipmentOfType.GetDecoratedName(), equipmentOfType.GetTooltip());
			}
			else
			{
				TooltipBoxPatches.ClearComparison();
			}
			string inventoryText = ItemTooltip.GetInventoryText(item, out var title);
			tooltip.Set(title, inventoryText);
			return false;
		}

		[UsedImplicitly]
		public static void Finalizer(bool __state)
		{
			if (__state)
			{
				ItemTooltip.ExitWithoutEpicLoot();
			}
		}
	}

	[HarmonyPatch(typeof(ItemDrop.ItemData), "GetTooltip", new Type[]
	{
		typeof(ItemDrop.ItemData),
		typeof(int),
		typeof(bool),
		typeof(float),
		typeof(int),
		typeof(bool)
	})]
	public static class ItemData_GetTooltip_Patch
	{
		[UsedImplicitly]
		private static bool Prefix(ref string __result, ItemDrop.ItemData item, int qualityLevel, bool crafting, out ItemTooltipData __state)
		{
			__state = null;
			if (!ItemTooltip.DrawsText || item == null)
			{
				return true;
			}
			__state = ItemTooltip.GetData(item, qualityLevel, MagicItem.ShowEffectDetails);
			if ((ItemTooltip.Disabled | crafting) || __state == null || !__state.IsMagic)
			{
				return true;
			}
			try
			{
				__result = TooltipRenderer.RenderMagicItem(item, __state);
				return false;
			}
			catch (Exception e)
			{
				ItemTooltip.LogFailure(item, e);
				__state = null;
				return true;
			}
		}

		[UsedImplicitly]
		[HarmonyPriority(0)]
		private static void Postfix(ref string __result, ItemDrop.ItemData item, ItemTooltipData __state)
		{
			if (!ItemTooltip.DrawsText || item == null || __result == null)
			{
				return;
			}
			try
			{
				__result = TooltipRenderer.Finish(item, __result, __state);
			}
			catch (Exception e)
			{
				ItemTooltip.LogFailure(item, e);
			}
		}
	}
}
