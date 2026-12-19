// Device-specific processing adapted from LazyVikings. See Modules.md.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.Stations;

[HarmonyPatch]
public class FermenterPatch
{
	[HarmonyTranspiler]
	[HarmonyPatch(typeof(Fermenter), "DelayedTap")]
	private static IEnumerable<CodeInstruction> DelayedTapTranspiler(IEnumerable<CodeInstruction> instructions)
	{
		var code = instructions.ToList();
		// The later branch checks the output flag. Only intercept the recipe null check.
		var conversion = typeof(Fermenter).GetMethod("GetItemConversion",
			BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, new[] { typeof(int) }, null);
		int lookup = conversion?.ReturnType == typeof(Fermenter.ItemConversion)
			? code.FindIndex(op => op.Calls(conversion)) : -1;
		int branch = lookup + 3;
		if (lookup < 0 || branch >= code.Count || code[lookup + 1].opcode != OpCodes.Stloc_0 ||
			code[lookup + 2].opcode != OpCodes.Ldloc_0 ||
			(code[branch].opcode != OpCodes.Brfalse && code[branch].opcode != OpCodes.Brfalse_S) ||
			code[branch].operand is not Label done || !code.Any(op => op.labels.Contains(done) && op.opcode == OpCodes.Ret))
		{
			CommunityPatch.QueryHooks.Warn(typeof(Fermenter), "DelayedTap");
			return code;
		}
		code[branch].opcode = OpCodes.Brfalse;
		code.InsertRange(branch + 1, new[]
		{
			new CodeInstruction(OpCodes.Ldarg_0),
			new CodeInstruction(OpCodes.Ldloca_S, (byte)0),
			new CodeInstruction(OpCodes.Call, typeof(FermenterPatch).GetMethod(nameof(DepositToContainers),
				BindingFlags.NonPublic | BindingFlags.Static)),
			new CodeInstruction(OpCodes.Brtrue, done)
		});
		return code;
	}

	private static bool DepositToContainers(Fermenter __instance, ref Fermenter.ItemConversion itemConversion)
	{
		if (!__instance || !DeviceSupply.CanRun(__instance.m_nview) || DeviceRules._enableFermenter.Value == Toggle.Off ||
			DeviceRules._fermenterAutomation.Value == Automation.Fuel) return false;
		float radius = DeviceRules._fermenterRadius.Value;
		bool flag = DeviceRules._fermenterIgnorePrivateAreaCheck.Value == Toggle.On;
		int stored = 0;
		bool cheated = ProductionContainers.OutputCheated(__instance.m_nview.GetZDO(), __instance.m_delayedTapItemCheated);
		if (LineDispatch.Enqueue(__instance.m_nview.GetZDO(), itemConversion.m_to, itemConversion.m_producedItems, cheated)) return true;
		var nearbyContainers = DeviceSupply.GetNearbyContainers(__instance.gameObject, radius, !flag);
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

	internal static void Supply(Fermenter __instance)
	{
		if (!__instance || !DeviceSupply.CanRun(__instance.m_nview) || DeviceRules._enableFermenter.Value == Toggle.Off) return;
		var mode = DeviceRules._fermenterAutomation.Value;
		var status = __instance.GetStatus();
		if (status == Fermenter.Status.Ready)
		{
			if (mode is Automation.Deposit or Automation.Both) __instance.m_nview.InvokeRPC("RPC_Tap");
			return;
		}
		if (mode == Automation.Deposit || status != Fermenter.Status.Empty || !__instance.m_hasRoof || __instance.m_exposed) return;
		DeviceSupply.SupplyWhenDue(__instance, Scan);
	}

	private static void Scan(Fermenter __instance)
	{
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
				return;
			}
		}
	}
}
