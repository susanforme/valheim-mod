using System;
using System.Runtime.CompilerServices;
using HarmonyLib;
using JetBrains.Annotations;

namespace EpicLoot.MagicItemEffects;

public static class Indestructible
{
	[HarmonyPatch(typeof(Inventory), "AddItem", new Type[]
	{
		typeof(ItemDrop.ItemData),
		typeof(int),
		typeof(int),
		typeof(int),
		typeof(bool)
	})]
	public static class Indestructible_Inventory_AddItem_Patch
	{
		[UsedImplicitly]
		public static void Prefix(Inventory __instance, ref ItemDrop.ItemData item)
		{
			Sync(item);
		}
	}

	[HarmonyPatch(typeof(Player), "DamageArmorDurability")]
	public static class Indestructible_Player_DamageArmorDurability_Patch
	{
		[UsedImplicitly]
		[HarmonyPriority(800)]
		public static void Prefix(Player __instance, out ArmorDurabilitySnapshot __state)
		{
			__state = new ArmorDurabilitySnapshot(__instance);
		}

		[UsedImplicitly]
		public static void Postfix(ArmorDurabilitySnapshot __state)
		{
			__state.Restore();
		}
	}

	public readonly struct ArmorDurabilitySnapshot
	{
		private readonly ItemDrop.ItemData chest;

		private readonly ItemDrop.ItemData legs;

		private readonly ItemDrop.ItemData helmet;

		private readonly ItemDrop.ItemData shoulder;

		private readonly float chestDurability;

		private readonly float legsDurability;

		private readonly float helmetDurability;

		private readonly float shoulderDurability;

		public ArmorDurabilitySnapshot(Humanoid humanoid)
		{
			chest = Keep(humanoid.m_chestItem, out chestDurability);
			legs = Keep(humanoid.m_legItem, out legsDurability);
			helmet = Keep(humanoid.m_helmetItem, out helmetDurability);
			shoulder = Keep(humanoid.m_shoulderItem, out shoulderDurability);
		}

		public void Restore()
		{
			Restore(chest, chestDurability);
			Restore(legs, legsDurability);
			Restore(helmet, helmetDurability);
			Restore(shoulder, shoulderDurability);
		}

		private static ItemDrop.ItemData Keep(ItemDrop.ItemData item, out float durability)
		{
			if (item?.m_shared == null || item.m_shared.m_useDurability)
			{
				durability = 0f;
				return null;
			}
			durability = item.m_durability;
			return item;
		}

		private static void Restore(ItemDrop.ItemData item, float durability)
		{
			if (item != null)
			{
				item.m_durability = durability;
			}
		}
	}

	private static readonly ConditionalWeakTable<ItemDrop.ItemData, ItemDrop.ItemData.SharedData> originalShared = new ConditionalWeakTable<ItemDrop.ItemData, ItemDrop.ItemData.SharedData>();

	public static void Sync(ItemDrop.ItemData item)
	{
		if (item?.m_shared == null)
		{
			return;
		}
		if (!item.HasMagicEffect(MagicEffectType.Indestructible))
		{
			Revert(item);
			return;
		}
		if (!originalShared.TryGetValue(item, out var _))
		{
			originalShared.Add(item, item.m_shared);
			item.m_shared = item.m_shared.Clone();
		}
		item.m_shared.m_useDurability = false;
	}

	public static void Revert(ItemDrop.ItemData item)
	{
		if (item != null && originalShared.TryGetValue(item, out var value))
		{
			item.m_shared = value;
			originalShared.Remove(item);
		}
	}

	public static bool OriginallyUsesDurability(ItemDrop.ItemData item)
	{
		if (item?.m_shared == null)
		{
			return false;
		}
		if (!originalShared.TryGetValue(item, out var value))
		{
			return item.m_shared.m_useDurability;
		}
		return value.m_useDurability;
	}
}
