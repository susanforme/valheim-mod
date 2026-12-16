using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using ImmersiveTrader.Models;
using UnityEngine;

namespace ImmersiveTrader;

[HarmonyPatch]
internal static class ContractItemIconPatch
{
	private static IEnumerable<MethodBase> TargetMethods()
	{
		return from method in typeof(ItemDrop.ItemData).GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
			where method.Name == "GetIcon" && method.ReturnType == typeof(Sprite)
			select method;
	}

	private static void Postfix(ItemDrop.ItemData __instance, ref Sprite __result)
	{
		if (ContractMetadata.TryRead(__instance, out string id, out string issuer, out int _))
		{
			TraderActivityDefinition traderActivityDefinition = TraderActivityRegistry.Activities.FirstOrDefault((TraderActivityDefinition x) => x.Id == id && x.TraderId == issuer);
			if (traderActivityDefinition != null)
			{
				__result = ContractIconRegistry.ForSkill(ContractMetadata.GetRewardSkill(__instance, id, traderActivityDefinition.RewardSkill)) ?? __result;
			}
		}
	}
}
