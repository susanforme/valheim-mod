// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

[HarmonyPatch(typeof(Player), "AutoPickup")]
internal static class LootTweaksPickup
{
	private const float Vanilla = 2f;
	private const string Horse = "Raelaziel.OdinHorse", Loot = "randyknapp.mods.epicloot";

	// Both mods temporarily change the radius. HarmonyX orders finalizers like
	// prefixes, so Epic Loot can restore a mounted radius after OdinHorse exits.
	// Keep both bonuses for this call, never for the next physics tick.
	[HarmonyPrefix, HarmonyPriority(Priority.First), HarmonyBefore(Horse, Loot)]
	private static void AllInOne_CaptureReach(Player __instance, out float? __state) =>
		__state = __instance.m_autoPickupRange;

	[HarmonyFinalizer, HarmonyPriority(Priority.Last), HarmonyAfter(Horse, Loot)]
	private static void AllInOne_RestoreReach(Player __instance, float? __state)
	{
		if (__state.HasValue) __instance.m_autoPickupRange = __state.Value;
	}

	private static Player _player;

	private static float _base = -1f;

	internal static void Apply()
	{
		Player localPlayer = Player.m_localPlayer;
		if (!(localPlayer == null) && AllInOnePlugin.AutoPickupRange != null)
		{
			if ((object)localPlayer != _player)
			{
				_player = localPlayer;
				_base = localPlayer.m_autoPickupRange;
			}
			float value = AllInOnePlugin.AutoPickupRange.Value;
			localPlayer.m_autoPickupRange = ((Mathf.Abs(value - 2f) < 0.01f) ? _base : value);
		}
	}
}

internal static class LootTweaks
{
	private const int HardCap = 200;

	internal static bool MultiplierOn
	{
		get
		{
			if (AllInOnePlugin.LootMultiplierEnabled != null)
			{
				return AllInOnePlugin.LootMultiplierEnabled.Value;
			}
			return false;
		}
	}

	internal static bool InstantOn
	{
		get
		{
			if (AllInOnePlugin.InstantLootDrop != null)
			{
				return AllInOnePlugin.InstantLootDrop.Value;
			}
			return false;
		}
	}

	internal static bool ResourceMultiplierOn
	{
		get
		{
			if (AllInOnePlugin.ResourceMultiplier != null)
			{
				return AllInOnePlugin.ResourceMultiplier.Value;
			}
			return false;
		}
	}

	internal static void MultiplyResources(List<GameObject> drops)
	{
		if (drops == null || drops.Count == 0 || !ResourceMultiplierOn)
		{
			return;
		}
		float value = AllInOnePlugin.LootMultiplier.Value;
		if (value <= 1f)
		{
			return;
		}
		int count = drops.Count;
		int num = Mathf.Clamp(Mathf.RoundToInt((float)count * value), count, 200);
		int num2 = 0;
		while (drops.Count < num)
		{
			GameObject gameObject = drops[num2 % count];
			if (!(gameObject == null))
			{
				drops.Add(gameObject);
				num2++;
				continue;
			}
			break;
		}
	}

	internal static int ScaleResource(int amount, int cap)
	{
		if (amount <= 0 || !ResourceMultiplierOn)
		{
			return amount;
		}
		float value = AllInOnePlugin.LootMultiplier.Value;
		if (value <= 1f)
		{
			return amount;
		}
		return Mathf.Clamp(Mathf.RoundToInt((float)amount * value), amount, Mathf.Max(amount, Mathf.Min(cap, 200)));
	}

	internal static void Multiply(List<KeyValuePair<GameObject, int>> drops)
	{
		if (drops == null || drops.Count == 0 || !MultiplierOn)
		{
			return;
		}
		float value = AllInOnePlugin.LootMultiplier.Value;
		if (value <= 1f)
		{
			return;
		}
		for (int i = 0; i < drops.Count; i++)
		{
			KeyValuePair<GameObject, int> keyValuePair = drops[i];
			if (!(keyValuePair.Key == null))
			{
				int value2 = Mathf.RoundToInt((float)keyValuePair.Value * value);
				value2 = Mathf.Clamp(value2, 1, 200);
				if (value2 != keyValuePair.Value)
				{
					drops[i] = new KeyValuePair<GameObject, int>(keyValuePair.Key, value2);
				}
			}
		}
	}
}

[HarmonyPatch(typeof(CharacterDrop), "GenerateDropList")]
internal static class Patch_CharacterDrop_GenerateDropList
{
	private static void Postfix(List<KeyValuePair<GameObject, int>> __result)
	{
		LootTweaks.Multiply(__result);
	}
}

[HarmonyPatch(typeof(Ragdoll), "Setup")]
internal static class Patch_Ragdoll_Setup
{
	private static void Prefix(Ragdoll __instance)
	{
		if (LootTweaks.InstantOn)
		{
			__instance.m_dropItems = false;
		}
	}
}

[HarmonyPatch(typeof(DropTable), "GetDropList", new Type[] { })]
internal static class Patch_DropTable_GetDropList
{
	private static void Postfix(List<GameObject> __result)
	{
		LootTweaks.MultiplyResources(__result);
	}
}

[HarmonyPatch(typeof(Pickable), "RPC_Pick")]
internal static class Patch_Pickable_RPC_Pick
{
	private static void Prefix(Pickable __instance, ref int __state)
	{
		__state = -1;
		if (!(__instance.m_itemPrefab == null))
		{
			int num = LootTweaks.ScaleResource(__instance.m_amount, int.MaxValue);
			if (num != __instance.m_amount)
			{
				__state = __instance.m_amount;
				__instance.m_amount = num;
			}
		}
	}

	private static void Finalizer(Pickable __instance, int __state)
	{
		if (__state >= 0)
		{
			__instance.m_amount = __state;
		}
	}
}

[HarmonyPatch(typeof(DropTable), "GetDropListItems")]
internal static class Patch_DropTable_GetDropListItems
{
	private static void Postfix(List<ItemDrop.ItemData> __result)
	{
		if (__result == null || !LootTweaks.ResourceMultiplierOn)
		{
			return;
		}
		foreach (ItemDrop.ItemData item in __result)
		{
			if (item != null && item.m_shared != null)
			{
				item.m_stack = LootTweaks.ScaleResource(item.m_stack, item.m_shared.m_maxStackSize);
			}
		}
	}
}

[HarmonyPatch(typeof(PickableItem), "GetStackSize")]
internal static class Patch_PickableItem_GetStackSize
{
	private static void Postfix(PickableItem __instance, ref int __result)
	{
		if (!(__instance.m_itemPrefab == null))
		{
			__result = LootTweaks.ScaleResource(__result, __instance.m_itemPrefab.m_itemData.m_shared.m_maxStackSize);
		}
	}
}
