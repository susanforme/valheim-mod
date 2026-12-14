using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.CommunityPatch;

[HarmonyPatch(typeof(Player))]
internal static class Stamina
{
	[HarmonyPrefix, HarmonyPatch("RPC_UseStamina")]
	private static bool Valid(float v) => !(float.IsNaN(v) || float.IsInfinity(v)) || !Rules.Stamina.Active();

	[HarmonyPostfix, HarmonyPatch("Load")]
	private static void Loaded(Player __instance) => Repair(__instance);

	[HarmonyPostfix, HarmonyPatch("AddStamina")]
	private static void Repair(Player __instance)
	{
		float value = __instance.m_stamina;
		if ((!(value >= 0) || float.IsInfinity(value)) && Rules.Stamina.Active()) __instance.m_stamina = 0;
	}
}

[HarmonyPatch(typeof(Recipe), "GetAmount")]
internal static class MissingIngredient
{
	private static int Quality(ItemDrop.ItemData item) => item == null && Rules.Amount.Active() ? 1 : item.m_quality;

	private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
	{
		var quality = AccessTools.Field(typeof(ItemDrop.ItemData), "m_quality");
		var safe = AccessTools.Method(typeof(MissingIngredient), nameof(Quality));
		foreach (var op in instructions)
		{
			if (op.LoadsField(quality))
			{
				op.opcode = OpCodes.Call;
				op.operand = safe;
			}
			yield return op;
		}
	}
}

[HarmonyPatch(typeof(Player), "HaveRequirementItems", typeof(Recipe), typeof(bool), typeof(int), typeof(int))]
internal static class RecipeDiscovery
{
	[HarmonyPriority(Priority.First)]
	private static void Postfix(Player __instance, Recipe piece, bool discover, bool __runOriginal, ref bool __result)
	{
		if (!discover || __result || !__runOriginal || !piece || piece.m_resources == null ||
			!Rules.Discovery.Active() || !__instance.GetCurrentCraftingStation()) return;
		// Discovery only. Never bypass the actual crafting cost check.
		bool any = piece.m_requireOnlyOneIngredient;
		foreach (var cost in piece.m_resources)
		{
			if (cost == null || cost.m_upgraderResource || cost.m_amount <= 0) continue;
			string material = cost.m_resItem ? cost.m_resItem.m_itemData?.m_shared?.m_name : null;
			if (material == null) return;
			if (__instance.m_knownMaterial.Contains(material) == any)
			{
				__result = any;
				return;
			}
		}
		__result = !any;
	}
}

[HarmonyPatch(typeof(ArmorStand), "Awake")]
internal static class ArmorStandRepair
{
	private static void Prefix(ArmorStand __instance)
	{
		var effects = __instance.m_effects?.m_effectPrefabs;
		if (effects != null && Rules.StandEffects.Active() && Array.Exists(effects, e => e == null || !e.m_prefab))
			__instance.m_effects.m_effectPrefabs = Array.FindAll(effects, e => e != null && e.m_prefab);
	}

	private static void Postfix(ArmorStand __instance)
	{
		var view = __instance.m_nview;
		var keys = ArmorStand.s_itemKeyHashes;
		if (!view || !view.IsValid() || !view.IsOwner() || keys == null || !Rules.StandSlots.Active()) return;
		var data = view.GetZDO();
		for (int i = 0; i < keys.Length && i < __instance.m_slots.Count; i++)
		{
			int key = keys[i];
			string legacy = data.GetString(key);
			if (string.IsNullOrEmpty(legacy)) continue;
			int hash = legacy.GetStableHashCode();
			if (data.GetInt(key) == 0) data.Set(key, hash);
			if (data.GetInt(key) == hash) data.RemoveString(key);
		}
	}
}

[HarmonyPatch(typeof(SpawnArea), "Awake")]
internal static class SpawnTable
{
	private static void Postfix(SpawnArea __instance)
	{
		if (Rules.Spawners.Active()) __instance.m_prefabs?.RemoveAll(entry => entry == null || !entry.m_prefab);
	}
}

[HarmonyPatch(typeof(MonsterAI), "MakeTame")]
internal static class TamedPatrol
{
	private static void Postfix(MonsterAI __instance)
	{
		var view = __instance.m_nview;
		if (Rules.Patrol.Active() && view && view.IsValid() && view.IsOwner()) __instance.ResetPatrolPoint();
	}
}

[HarmonyPatch(typeof(EnvMan), "UpdateTimeSkip")]
internal static class Sleep
{
	private static EnvMan world;
	private static double last;
	private static void Prefix(EnvMan __instance, ref float dt)
	{
		if (!__instance.IsTimeSkipping() || !Rules.Sleep.Active()) { world = null; return; }
		double now = Time.fixedTimeAsDouble;
		if (world == __instance && now > last) dt = (float)(now - last);
		last = now;
		world = __instance;
	}
}
