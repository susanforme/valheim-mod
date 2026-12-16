using HarmonyLib;
using UnityEngine;

namespace ImmersiveTrader.Patches;

[HarmonyPatch(typeof(ItemStand), "SetVisualItem")]
internal static class RelicStandVisualPatch
{
	private static void Postfix(ItemStand __instance, GameObject ___m_visualItem, ItemDrop ___m_visualItemDrop)
	{
		if ((bool)___m_visualItem && (bool)___m_visualItemDrop && RelicStandCanAttachPatch.IsCore(___m_visualItemDrop.gameObject.name))
		{
			Vector3 forward = __instance.transform.forward;
			forward.y = 0f;
			if (forward.sqrMagnitude < 0.0001f)
			{
				forward = Vector3.forward;
			}
			___m_visualItem.transform.rotation = Quaternion.LookRotation(forward.normalized, Vector3.up);
		}
	}
}
