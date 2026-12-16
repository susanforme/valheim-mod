using HarmonyLib;
using UnityEngine;

namespace ImmersiveTrader.Roots;

[HarmonyPatch(typeof(Smelter), "GetItemConversion")]
internal static class PanStoneConversionPatch
{
	private static bool Prefix(Smelter __instance, string __0, ref Smelter.ItemConversion __result)
	{
		if (__0 != "Stone" || !PanMachine.Is(__instance) || __instance.m_conversion.Count == 0)
		{
			return true;
		}
		GameObject gameObject = (ObjectDB.instance ? ObjectDB.instance.GetItemPrefab("Stone") : null);
		if (!gameObject)
		{
			return true;
		}
		__result = new Smelter.ItemConversion
		{
			m_from = gameObject.GetComponent<ItemDrop>(),
			m_to = __instance.m_conversion[0].m_to
		};
		return false;
	}
}
