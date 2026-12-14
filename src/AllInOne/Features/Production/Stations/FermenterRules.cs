// Device-specific processing adapted from LazyVikings. See Modules.md.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.Stations;

[HarmonyPatch]
public class FermenterPatch
{
	private static readonly MethodInfo _methodDepositToContainers = AccessTools.Method(typeof(FermenterPatch), "DepositToContainers");

	[HarmonyTranspiler]
	[HarmonyPatch(typeof(Fermenter), "DelayedTap")]
	private static IEnumerable<CodeInstruction> DelayedTapTranspiler(IEnumerable<CodeInstruction> instructions)
	{
		List<CodeInstruction> list = instructions.ToList();
		for (int i = 0; i < list.Count; i++)
		{
			if (list[i].opcode == OpCodes.Brfalse)
			{
				int index = i;
				list.Insert(++i, new CodeInstruction(OpCodes.Ldarg_0));
				list.Insert(++i, new CodeInstruction(OpCodes.Ldloca, 0));
				list.Insert(++i, new CodeInstruction(OpCodes.Call, _methodDepositToContainers));
				list.Insert(++i, new CodeInstruction(OpCodes.Brtrue, list[index].operand));
				return list.AsEnumerable();
			}
		}
		return instructions;
	}

	private static bool DepositToContainers(Fermenter __instance, ref Fermenter.ItemConversion itemConversion)
	{
		if (!AllInOne.Settings.StationRules || DeviceRules._enableFermenter.Value == Toggle.Off ||
			!__instance.m_nview || !__instance.m_nview.IsValid() || !__instance.m_nview.IsOwner() ||
			DeviceRules._fermenterAutomation.Value == Automation.Fuel) return false;
		float radius = DeviceRules._fermenterRadius.Value;
		bool flag = DeviceRules._fermenterIgnorePrivateAreaCheck.Value == Toggle.On;
		var nearbyContainers = DeviceSupply.GetNearbyContainers(__instance.gameObject, radius, !flag);
		int stored = 0;
		bool cheated = __instance.m_delayedTapItemCheated;
		while (stored < itemConversion.m_producedItems &&
			nearbyContainers.TryStore(itemConversion.m_to, 1,
				DeviceRules._mustHave.Value == Toggle.On, cheated)) stored++;
		if (stored == itemConversion.m_producedItems) return true;
		if (stored > 0)
		{
			// Pass only the remainder to vanilla without changing the shared recipe.
			itemConversion = new Fermenter.ItemConversion
			{
				m_from = itemConversion.m_from,
				m_to = itemConversion.m_to,
				m_producedItems = itemConversion.m_producedItems - stored
			};
		}
		return false;
	}

	private static void Tap(Fermenter __instance)
	{
		if (!AllInOne.Settings.StationRules || DeviceRules._enableFermenter.Value == Toggle.Off ||
			!__instance.m_nview || !__instance.m_nview.IsValid() || !__instance.m_nview.IsOwner()) return;
		if (DeviceRules._fermenterAutomation.Value == Automation.Deposit || DeviceRules._fermenterAutomation.Value == Automation.Both)
		{
			__instance.m_nview.InvokeRPC("RPC_Tap");
		}
	}

	internal static void Supply(Fermenter __instance)
	{
		if ((int)__instance.GetStatus() == 3)
		{
			Tap(__instance);
			return;
		}
		if (!AllInOne.Settings.StationRules || DeviceRules._enableFermenter.Value == Toggle.Off ||
			!__instance.m_nview || !__instance.m_nview.IsValid() || !__instance.m_nview.IsOwner()) return;
		if (DeviceRules._fermenterAutomation.Value == Automation.Deposit || __instance.GetStatus() != Fermenter.Status.Empty ||
			!__instance.m_hasRoof || __instance.m_exposed)
		{
			return;
		}
		Stopwatch gameObjectStopwatch = DeviceSupply.GetGameObjectStopwatch(__instance.gameObject);
		if (gameObjectStopwatch.IsRunning && gameObjectStopwatch.ElapsedMilliseconds <= 1000)
		{
			return;
		}
		float radius = DeviceRules._fermenterRadius.Value;
		bool flag = DeviceRules._fermenterIgnorePrivateAreaCheck.Value == Toggle.On;
		var sources = DeviceSupply.GetNearbyContainers(__instance.gameObject, radius, !flag);
		foreach (var box in sources.Boxes)
		{
			foreach (var conversion in __instance.m_conversion)
			{
				if (conversion == null || !conversion.m_from || !sources.TryTake(box,
					conversion.m_from.m_itemData.m_shared.m_name, DeviceSupply.Reserve, out var cheated)) continue;
				__instance.m_nview.InvokeRPC("RPC_AddItem", conversion.m_from.gameObject.name.GetStableHashCode(), cheated);
				gameObjectStopwatch.Restart();
				return;
			}
		}
		gameObjectStopwatch.Restart();
	}
}
