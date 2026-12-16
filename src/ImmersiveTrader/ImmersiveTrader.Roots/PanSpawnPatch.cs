using HarmonyLib;
using UnityEngine;

namespace ImmersiveTrader.Roots;

[HarmonyPatch(typeof(Smelter), "Spawn")]
internal static class PanSpawnPatch
{
	private static bool Prefix(Smelter __instance, string __0, int __1)
	{
		if (!PanMachine.Is(__instance))
		{
			return true;
		}
		ZNetView component = __instance.GetComponent<ZNetView>();
		if (!component || !component.IsValid())
		{
			return false;
		}
		ZDO zDO = component.GetZDO();
		int num = zDO.GetInt("rnr_stones") + __1;
		int num2 = num / 4;
		zDO.Set("rnr_stones", num % 4);
		if (num2 <= 0 || __instance.m_conversion.Count == 0)
		{
			return false;
		}
		ItemDrop to = __instance.m_conversion[0].m_to;
		__instance.m_produceEffects.Create(__instance.transform.position, __instance.transform.rotation);
		ItemDrop component2 = Object.Instantiate(to.gameObject, __instance.m_outputPoint.position + new Vector3(Random.Range(-0.15f, 0.15f), 0f, Random.Range(-0.1f, 0.1f)), __instance.m_outputPoint.rotation).GetComponent<ItemDrop>();
		component2.m_itemData.m_stack = num2;
		ItemDrop.OnCreateNew(component2);
		return false;
	}
}
