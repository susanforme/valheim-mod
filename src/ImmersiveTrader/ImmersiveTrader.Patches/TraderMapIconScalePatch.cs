using HarmonyLib;
using UnityEngine;

namespace ImmersiveTrader.Patches;

[HarmonyPatch(typeof(Minimap), "UpdatePins")]
internal static class TraderMapIconScalePatch
{
	private static void Postfix()
	{
		foreach (Minimap.PinData item in TraderMapPins.Shown)
		{
			if (item.m_uiElement != null)
			{
				item.m_uiElement.localScale = Vector3.one * 0.45f;
			}
		}
	}
}
