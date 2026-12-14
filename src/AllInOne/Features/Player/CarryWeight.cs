// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

[HarmonyPatch(typeof(Player), "GetMaxCarryWeight")]
internal static class Patch_Player_GetMaxCarryWeight
{
	private static readonly AccessTools.FieldRef<Character, SEMan> _seman = AccessTools.FieldRefAccess<Character, SEMan>("m_seman");

	private static void Postfix(Player __instance, ref float __result)
	{
		if (AllInOnePlugin.NoWeightLimit.Value)
		{
			float limit = Mathf.Max(AllInOnePlugin.MaxCarryWeight.Value, __instance.m_maxCarryWeight);
			_seman(__instance)?.ModifyMaxCarryWeight(limit, ref limit);
			limit *= Game.m_carryWeightRate;
			if (limit > __result)
			{
				__result = limit;
			}
		}
	}
}
