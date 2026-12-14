using SlotSettings = ExtraSlots.ExtraSlots;
using ExtraSlots;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.InventoryFeatures;

public static class ExtraUtilitySlots
{
	public static class ExtraUtilityPatches
	{
		[HarmonyPatch(typeof(Humanoid), "UpdateEquipmentStatusEffects")]
		private static class Humanoid_UpdateEquipmentStatusEffects_ExtraUtility
		{
			private static void Prefix(Humanoid __instance)
			{
				if (!Slots.IsValidPlayer(__instance))
				{
					return;
				}
				tempEffects.Clear();
				foreach (ItemDrop.ItemData equippedItem in GetEquippedItems(__instance))
				{
					if ((bool)equippedItem.m_shared.m_equipStatusEffect)
					{
						tempEffects.Add(equippedItem.m_shared.m_equipStatusEffect);
					}
					if (__instance.HaveSetEffect(equippedItem))
					{
						tempEffects.Add(equippedItem.m_shared.m_setStatusEffect);
					}
				}
			}

			private static void Postfix(Humanoid __instance)
			{
				if (!Slots.IsValidPlayer(__instance))
				{
					tempEffects.Clear();
					return;
				}
				foreach (StatusEffect tempEffect in tempEffects)
				{
					if (tempEffect != null && !__instance.m_equipmentStatusEffects.Contains(tempEffect))
					{
						__instance.m_seman.AddStatusEffect(tempEffect, resetTime: false, 0, 0f, -1);
					}
				}
				__instance.m_equipmentStatusEffects.UnionWith(tempEffects);
				tempEffects.Clear();
			}
		}

		[HarmonyPatch(typeof(SEMan), "RemoveStatusEffect", new Type[]
		{
			typeof(int),
			typeof(bool)
		})]
		private static class SEMan_RemoveStatusEffect_ExtraUtilityPreventRemoval
		{
			private static void Prefix(SEMan __instance, ref int nameHash)
			{
				if (__instance != Slots.CurrentPlayer?.GetSEMan() || tempEffects.Count == 0)
				{
					return;
				}
				foreach (StatusEffect tempEffect in tempEffects)
				{
					if (tempEffect != null && tempEffect.NameHash() == nameHash)
					{
						nameHash = 0;
					}
				}
			}
		}

		[HarmonyPatch(typeof(Humanoid), "GetEquipmentWeight")]
		private static class Humanoid_GetEquipmentWeight_ExtraUtility
		{
			private static void Postfix(Humanoid __instance, ref float __result)
			{
				if (!Slots.IsValidPlayer(__instance))
				{
					return;
				}
				foreach (ItemDrop.ItemData equippedItem in GetEquippedItems(__instance))
				{
					__result += equippedItem.m_shared.m_weight;
				}
			}
		}

		[HarmonyPatch(typeof(Humanoid), "EquipItem")]
		private static class Humanoid_EquipItem_ExtraUtility
		{
			private sealed class EquipState
			{
				internal EquipState Previous;

				internal Humanoid Humanoid;

				internal ItemDrop.ItemData Item;

				internal int Slot = -1;
			}

			private static EquipState current;

			[HarmonyPriority(800)]
			private static void Prefix(Humanoid __instance, ItemDrop.ItemData item, out EquipState __state)
			{
				__state = new EquipState
				{
					Previous = current
				};
				current = __state;
				if (Slots.IsValidPlayer(__instance) && Slots.IsUtilitySlotItem(item) && !Slots.IsCustomSlotItem(item) && !IsItemEquipped(item))
				{
					__state.Humanoid = __instance;
					__state.Item = item;
					__state.Slot = replacement.Item == item ? replacement.Slot :
						__instance.m_utilityItem == null ? -1 : GetSlotForItem(item);
				}
			}

			private static bool Matches(Humanoid humanoid, ItemDrop.ItemData item)
			{
				EquipState equipState = current;
				return equipState != null && equipState.Slot >= 0 && (object)current.Humanoid == humanoid && current.Item == item;
			}

			private static ItemDrop.ItemData GetUtilityForEquip(Humanoid humanoid, ItemDrop.ItemData item)
			{
				return Matches(humanoid, item) ? humanoid.GetExtraUtility(current.Slot) : humanoid.m_utilityItem;
			}

			private static void SetUtilityForEquip(Humanoid humanoid, ItemDrop.ItemData item)
			{
				if (Matches(humanoid, item))
				{
					humanoid.SetExtraUtility(current.Slot, item);
				}
				else
				{
					humanoid.m_utilityItem = item;
				}
			}

			private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
			{
				List<CodeInstruction> code = instructions.ToList();
				FieldInfo utility = AccessTools.Field(typeof(Humanoid), "m_utilityItem");
				if (code.Count((CodeInstruction code2) => code2.LoadsField(utility)) != 1 || code.Count((CodeInstruction code2) => code2.StoresField(utility)) != 1)
				{
					throw new InvalidOperationException("Unsupported Humanoid.EquipItem utility assignment layout.");
				}
				MethodInfo get = AccessTools.Method(typeof(Humanoid_EquipItem_ExtraUtility), "GetUtilityForEquip");
				MethodInfo set = AccessTools.Method(typeof(Humanoid_EquipItem_ExtraUtility), "SetUtilityForEquip");
				foreach (CodeInstruction instruction in code)
				{
					if (instruction.LoadsField(utility))
					{
						CodeInstruction argument = new CodeInstruction(OpCodes.Ldarg_1);
						argument.labels.AddRange(instruction.labels);
						argument.blocks.AddRange(instruction.blocks);
						yield return argument;
						yield return new CodeInstruction(OpCodes.Call, get);
					}
					else if (instruction.StoresField(utility))
					{
						instruction.opcode = OpCodes.Call;
						instruction.operand = set;
						yield return instruction;
					}
					else
					{
						yield return instruction;
					}
				}
			}

			[HarmonyPriority(0)]
			private static void Finalizer(EquipState __state)
			{
				if (__state != null)
				{
					current = __state.Previous;
				}
			}
		}

		[HarmonyPatch(typeof(Humanoid), "UnequipItem")]
		public static class Humanoid_UnequipItem_ExtraUtility
		{
			[HarmonyPriority(800)]
			private static void Postfix(Humanoid __instance, ItemDrop.ItemData item)
			{
				if (item != null)
				{
					int utilityItemIndex = GetUtilityItemIndex(__instance, item);
					if (utilityItemIndex != -1)
					{
						__instance.SetExtraUtility(utilityItemIndex, null);
						__instance.SetupEquipment();
					}
				}
			}
		}

		[HarmonyPatch(typeof(Humanoid), "UnequipAllItems")]
		public static class Humanoid_UnequipAllItems_ExtraUtility
		{
			[HarmonyPriority(800)]
			private static void Postfix(Humanoid __instance)
			{
				if (!Slots.IsValidPlayer(__instance))
				{
					return;
				}
				foreach (ItemDrop.ItemData equippedItem in GetEquippedItems(__instance))
				{
					__instance.UnequipItem(equippedItem, triggerEquipEffects: false);
				}
			}
		}

		[HarmonyPatch(typeof(Humanoid), "IsItemEquiped")]
		private static class Humanoid_IsItemEquiped_ExtraUtility
		{
			private static void Postfix(Humanoid __instance, ItemDrop.ItemData item, ref bool __result)
			{
				if (Slots.IsValidPlayer(__instance))
				{
					__result = __result || GetUtilityItemIndex(__instance, item) != -1;
				}
			}
		}

		[HarmonyPatch(typeof(Player), "UnequipDeathDropItems")]
		private static class Player_UnequipDeathDropItems_ExtraUtility
		{
			private static void Prefix(Player __instance)
			{
				if (!Slots.IsValidPlayer(__instance))
				{
					return;
				}
				bool flag = false;
				for (int i = 0; i < ActiveSlots; i++)
				{
					ItemDrop.ItemData extraUtility = __instance.GetExtraUtility(i);
					if (extraUtility != null)
					{
						extraUtility.m_equipped = false;
						__instance.SetExtraUtility(i, null);
						flag = true;
					}
				}
				if (flag)
				{
					__instance.SetupEquipment();
				}
			}
		}

		[HarmonyPatch(typeof(Player), "GetEquipmentEitrRegenModifier")]
		private static class Player_GetEquipmentEitrRegenModifier_ExtraUtility
		{
			private static void Postfix(Player __instance, ref float __result)
			{
				if (!Slots.IsValidPlayer(__instance))
				{
					return;
				}
				foreach (ItemDrop.ItemData equippedItem in GetEquippedItems(__instance))
				{
					__result += equippedItem.m_shared.m_eitrRegenModifier;
				}
			}
		}

		[HarmonyPatch(typeof(Humanoid), "UpdateEquipment")]
		private static class Humanoid_UpdateEquipment_ExtraUtilityDurabilityDrain
		{
			private static void Postfix(Humanoid __instance, float dt)
			{
				if (!Slots.IsValidPlayer(__instance))
				{
					return;
				}
				foreach (ItemDrop.ItemData equippedItem in GetEquippedItems(__instance))
				{
					if (equippedItem.m_shared.m_useDurability)
					{
						__instance.DrainEquipedItemDurability(equippedItem, dt);
					}
				}
			}
		}

		[HarmonyPatch(typeof(Player), "ApplyArmorDamageMods")]
		private static class Player_ApplyArmorDamageMods_ExtraUtility
		{
			private static void Postfix(Player __instance, ref HitData.DamageModifiers mods)
			{
				if (!Slots.IsValidPlayer(__instance))
				{
					return;
				}
				foreach (ItemDrop.ItemData equippedItem in GetEquippedItems(__instance))
				{
					mods.Apply(equippedItem.m_shared.m_damageModifiers);
				}
			}
		}

		[HarmonyPatch(typeof(Player), "UpdateModifiers")]
		private static class Player_UpdateModifiers_ExtraUtility
		{
			private static void Postfix(Player __instance)
			{
				if (!Slots.IsValidPlayer(__instance) || Player.s_equipmentModifierSourceFields == null)
				{
					return;
				}
				for (int i = 0; i < __instance.m_equipmentModifierValues.Length; i++)
				{
					float num = 0f;
					for (int j = 0; j < ActiveSlots; j++)
					{
						ItemDrop.ItemData extraUtility = __instance.GetExtraUtility(j);
						if (extraUtility != null)
						{
							num += (float)Player.s_equipmentModifierSourceFields[i].GetValue(extraUtility.m_shared);
						}
					}
					__instance.m_equipmentModifierValues[i] += num;
				}
			}
		}

		[HarmonyPatch(typeof(Player), "OnInventoryChanged")]
		private static class Player_OnInventoryChanged_ValidateExtraUtilitySlots
		{
			private static void Postfix(Player __instance)
			{
				if (!Slots.IsValidPlayer(__instance) || __instance.m_isLoading)
				{
					return;
				}
				bool flag = false;
				for (int i = 0; i < ActiveSlots; i++)
				{
					ItemDrop.ItemData extraUtility = __instance.GetExtraUtility(i);
					if (extraUtility != null && !Slots.PlayerInventory.ContainsItem(extraUtility))
					{
						__instance.SetExtraUtility(i, null);
						flag = true;
					}
				}
				if (flag)
				{
					__instance.SetupEquipment();
				}
			}
		}

		[HarmonyPatch(typeof(Humanoid), "GetSetCount")]
		private static class Humanoid_GetSetCount_ExtraUtility
		{
			private static void Postfix(Humanoid __instance, string setName, ref int __result)
			{
				if (!Slots.IsValidPlayer(__instance))
				{
					return;
				}
				foreach (ItemDrop.ItemData equippedItem in GetEquippedItems(__instance))
				{
					if (equippedItem.m_shared.m_setName == setName)
					{
						__result++;
					}
				}
			}
		}
	}

	private static readonly List<ItemDrop.ItemData> emptyItems = new List<ItemDrop.ItemData>(0);

	private static readonly HashSet<StatusEffect> tempEffects = new HashSet<StatusEffect>();

	private static readonly List<HashSet<string>> uniqueEquipped = new List<HashSet<string>>();

	// Visual utility slots can be reordered. Target the worn instance, not the UI index.
	private static (ItemDrop.ItemData Item, int Slot) replacement;

	internal static bool EquipReplacing(Player player, ItemDrop.ItemData item, ItemDrop.ItemData resident)
	{
		if (!Slots.IsUtilitySlotItem(item) || Slots.IsCustomSlotItem(item)) return player.EquipItem(item);

		bool Conflicts(ItemDrop.ItemData other) => other != null && other != resident &&
			uniqueEquipped.Any(group => group.Contains(item.m_shared.m_name) && group.Contains(other.m_shared.m_name));
		if (Conflicts(player.m_utilityItem) || GetEquippedItems(player).Any(Conflicts)) return false;
		if (resident == null || !player.IsItemEquiped(resident))
			return (player.m_utilityItem == null || GetEmptySlot() >= 0) && player.EquipItem(item);

		var previous = replacement;
		replacement = (item, GetUtilityItemIndex(player, resident));
		try { return player.EquipItem(item); }
		finally { replacement = previous; }
	}

	public static int ActiveSlots => Mathf.Clamp(SlotSettings.extraUtilitySlotsAmount.Value, 0, 4);

	public static ItemDrop.ItemData GetItem(int index)
	{
		return Player.m_localPlayer?.GetExtraUtility(index);
	}

	public static bool IsItemEquipped(ItemDrop.ItemData item)
	{
		return GetUtilityItemIndex(item) != -1;
	}

	public static int GetEmptySlot()
	{
		for (int i = 0; i < ActiveSlots; i++)
		{
			if (IsSlotAvailable(i))
			{
				return i;
			}
		}
		return -1;
	}

	public static int GetSlotForItem(ItemDrop.ItemData item)
	{
		if (item?.m_shared == null || !Player.m_localPlayer)
		{
			return -1;
		}
		foreach (HashSet<string> item3 in uniqueEquipped)
		{
			if (!item3.Contains(item.m_shared.m_name))
			{
				continue;
			}
			if (Player.m_localPlayer.m_utilityItem?.m_shared != null && item3.Contains(Player.m_localPlayer.m_utilityItem.m_shared.m_name))
			{
				return -1;
			}
			for (int i = 0; i < ActiveSlots; i++)
			{
				ItemDrop.ItemData item2 = GetItem(i);
				if (item2 != null && item2.m_shared != null && item3.Contains(item2.m_shared.m_name))
				{
					return i;
				}
			}
		}
		return GetEmptySlot();
	}

	private static bool IsSlotAvailable(int index)
	{
		return Slots.IsExtraUtilitySlotAvailable(index) && GetItem(index) == null;
	}

	public static List<ItemDrop.ItemData> GetEquippedItems()
	{
		return GetEquippedItems(Player.m_localPlayer);
	}

	public static List<ItemDrop.ItemData> GetEquippedItems(Humanoid humanoid)
	{
		if (humanoid == null)
		{
			return emptyItems;
		}
		HumanoidExtraUtilitySlots extraUtilityData = humanoid.GetExtraUtilityData();
		int activeSlots = ActiveSlots;
		if (!extraUtilityData.equippedItemsDirty && extraUtilityData.equippedItemsCachedActiveSlots == activeSlots && extraUtilityData.equippedItemsCache != null)
		{
			return extraUtilityData.equippedItemsCache;
		}
		List<ItemDrop.ItemData> list = new List<ItemDrop.ItemData>(activeSlots);
		for (int i = 0; i < activeSlots; i++)
		{
			ItemDrop.ItemData extraUtility = humanoid.GetExtraUtility(i);
			if (extraUtility != null)
			{
				list.Add(extraUtility);
			}
		}
		extraUtilityData.equippedItemsCache = list;
		extraUtilityData.equippedItemsCachedActiveSlots = activeSlots;
		extraUtilityData.equippedItemsDirty = false;
		return extraUtilityData.equippedItemsCache;
	}

	public static int GetUtilityItemIndex(ItemDrop.ItemData item)
	{
		return GetUtilityItemIndex(Player.m_localPlayer, item);
	}

	public static int GetUtilityItemIndex(Humanoid humanoid, ItemDrop.ItemData item)
	{
		if (humanoid == null || item == null)
		{
			return -1;
		}
		for (int i = 0; i < ActiveSlots; i++)
		{
			ItemDrop.ItemData extraUtility = humanoid.GetExtraUtility(i);
			if (extraUtility != null && extraUtility == item)
			{
				return i;
			}
		}
		return -1;
	}

	public static void UpdateUniqueEquipped()
	{
		uniqueEquipped.Clear();
		string[] array = SlotSettings.preventUniqueUtilityItemsEquip.Value.Split(new char[1] { ',' }, StringSplitOptions.RemoveEmptyEntries);
		foreach (string text in array)
		{
			string[] array2 = text.Split(new char[1] { ':' }, StringSplitOptions.RemoveEmptyEntries);
			if (array2.Length != 0)
			{
				uniqueEquipped.Add(new HashSet<string>(array2.Select((string item) => item.GetItemName())));
			}
		}
	}
}
