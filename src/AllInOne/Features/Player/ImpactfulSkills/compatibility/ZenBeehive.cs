using System;
using System.Reflection;
using HarmonyLib;
using ImpactfulSkills.patches;
using UnityEngine;

namespace ImpactfulSkills.compatibility;

internal static class ZenBeehive
{
	[HarmonyPatch]
	internal static class ContainerShowsBonus
	{
		private static bool Prepare()
		{
			return BonusSupported;
		}

		private static MethodBase TargetMethod()
		{
			return ZenMethod("LoadInventory");
		}

		private static void Prefix(object __instance)
		{
			open_hive = GetHive(__instance);
			AnimalWhisper.armed_hive = open_hive;
		}

		private static void Postfix()
		{
			AnimalWhisper.armed_hive = null;
		}
	}

	[HarmonyPatch]
	internal static class ContainerHarvest
	{
		private static bool Prepare(MethodBase original)
		{
			if (original == null && BonusSupported)
			{
				Logger.LogInfo("ZenBeehive detected, bee bonuses will be shown in its container rather than applied to the extract.");
			}
			return BonusSupported;
		}

		private static MethodBase TargetMethod()
		{
			return ZenMethod("SetHoneyLevel");
		}

		private static void Prefix(object __instance, ref int level)
		{
			Beehive hive = GetHive(__instance);
			if (hive == null)
			{
				return;
			}
			int honeyLevel = hive.GetHoneyLevel();
			int num = AnimalWhisper.ShownHoneyBonus(hive, honeyLevel);
			int num2 = level;
			int num3 = Mathf.Max(0, honeyLevel + num - num2);
			int num4 = Mathf.Clamp(num2 - num, 0, honeyLevel);
			AnimalWhisper.RememberShownHoneyBonus(hive, num4, num2 - num4);
			level = num4;
			if (num3 > 0)
			{
				Logger.LogDebug(string.Format("ZenBeehive container harvest: {0} from {1} ({2} honey + {3} bonus, {4} left)", new object[5] { num3, hive.name, honeyLevel, num, num4 }));
				AnimalWhisper.GrantHoneyHarvestXP(num3);
				int num5 = num3 - (honeyLevel - num4);
				if (num5 > 0 && Game.instance != null)
				{
					Game.instance.IncrementPlayerStat(PlayerStatType.BeesHarvested, num5);
				}
			}
		}
	}

	[HarmonyPatch(typeof(InventoryGrid), "UpdateGui")]
	internal static class ContainerCapacityText
	{
		private static bool Prepare()
		{
			return BonusSupported;
		}

		[HarmonyPriority(0)]
		private static void Postfix(InventoryGrid __instance)
		{
			if (open_hive == null || __instance == null || __instance.m_elements.Count == 0 || InventoryGui.instance == null || __instance != InventoryGui.instance.ContainerGrid)
			{
				return;
			}
			Inventory inventory = __instance.GetInventory();
			if (inventory != null && inventory.m_width == 1 && inventory.m_height == 1 && !(open_hive.m_piece == null) && !(inventory.GetName() != open_hive.m_piece.m_name))
			{
				ItemDrop.ItemData itemAt = inventory.GetItemAt(0, 0);
				if (itemAt != null && itemAt.m_stack > open_hive.m_maxHoney)
				{
					__instance.m_elements[0].m_amount.text = $"{itemAt.m_stack}/{itemAt.m_stack}";
				}
			}
		}
	}

	[HarmonyPatch]
	internal static class ContainerHarvestXPOnly
	{
		private static bool Prepare(MethodBase original)
		{
			if (!Modcheck.IsZenBeehiveEnabled || BonusSupported)
			{
				return false;
			}
			bool flag = ZenMethod("UpdateHoneyFromInventory") != null;
			if (original == null)
			{
				Logger.LogWarning(flag ? "ZenBeehive is installed but ZenBeehive.BeehiveInventory.SetHoneyLevel was not found, so hives will not show bonus honey. Harvesting one still grants Animal Handling XP." : "ZenBeehive is installed but ZenBeehive.BeehiveInventory does not look the way this mod expects, so honey taken from a hive will not grant Animal Handling XP or a skill bonus. This mod may need an update to match the installed ZenBeehive version.");
			}
			return flag;
		}

		private static MethodBase TargetMethod()
		{
			return ZenMethod("UpdateHoneyFromInventory");
		}

		private static void Prefix(object __instance, out int __state)
		{
			__state = HoneyLevel(__instance);
		}

		private static void Postfix(object __instance, int __state)
		{
			int num = __state - HoneyLevel(__instance);
			if (num > 0)
			{
				AnimalWhisper.GrantHoneyHarvestXP(num);
			}
		}

		private static int HoneyLevel(object beehive_inventory)
		{
			Beehive hive = GetHive(beehive_inventory);
			if (hive == null)
			{
				return 0;
			}
			return hive.GetHoneyLevel();
		}
	}

	internal const string PluginGUID = "ZenDragon.ZenBeehive";

	private const string InventoryType = "ZenBeehive.BeehiveInventory";

	private const string LoadInventoryMethod = "LoadInventory";

	private const string SetHoneyLevelMethod = "SetHoneyLevel";

	private const string UpdateHoneyMethod = "UpdateHoneyFromInventory";

	private static bool? bonus_supported;

	private static Beehive open_hive;

	internal static bool HandlesExtraction => Modcheck.IsZenBeehiveEnabled;

	internal static bool BonusSupported
	{
		get
		{
			if (!bonus_supported.HasValue)
			{
				bonus_supported = Modcheck.IsZenBeehiveEnabled && ZenMethod("LoadInventory") != null && ZenMethod("SetHoneyLevel") != null;
			}
			return bonus_supported.Value;
		}
	}

	private static MethodBase ZenMethod(string name)
	{
		Type type = AccessTools.TypeByName("ZenBeehive.BeehiveInventory");
		if (type == null)
		{
			return null;
		}
		return AccessTools.Method(type, name);
	}

	internal static int StackRoom(Beehive hive, int level)
	{
		if (hive.m_honeyItem == null)
		{
			return 0;
		}
		return Mathf.Max(0, hive.m_honeyItem.m_itemData.m_shared.m_maxStackSize - level);
	}

	private static Beehive GetHive(object beehive_inventory)
	{
		Component component = beehive_inventory as Component;
		if (component == null)
		{
			return null;
		}
		return component.GetComponent<Beehive>();
	}
}
