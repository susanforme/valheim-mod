using System;
using HarmonyLib;
using UnityEngine;

namespace HypnoCode.Sea;

internal static class SeaEventWrecks
{
	[HarmonyPatch(typeof(Destructible), "Awake")]
	internal static class Loose
	{
		private static void Postfix(Destructible __instance)
		{
			if (__instance != null)
			{
				Dress(__instance.gameObject);
			}
		}
	}

	[HarmonyPatch(typeof(WearNTear), "Awake")]
	internal static class Built
	{
		private static void Postfix(WearNTear __instance)
		{
			if (!(__instance == null))
			{
				Dress(__instance.gameObject);
				ZNetView component = __instance.GetComponent<ZNetView>();
				if (component != null && component.IsValid() && component.GetZDO().GetInt(SeaKeys.Event) != 0 && __instance.GetComponent<Ship>() == null)
				{
					__instance.m_noSupportWear = false;
					__instance.m_noRoofWear = false;
				}
			}
		}
	}

	private static void Dress(GameObject go)
	{
		try
		{
			ZNetView component = go.GetComponent<ZNetView>();
			if (component == null || !component.IsValid() || component.GetZDO().GetInt(SeaKeys.Event) == 0 || go.GetComponent<WreckBob>() != null)
			{
				return;
			}
			string prefabName = Utils.GetPrefabName(go);
			bool flag = prefabName.StartsWith("frozenship", StringComparison.OrdinalIgnoreCase);
			if (flag || prefabName.StartsWith("ShipWreck0", StringComparison.Ordinal))
			{
				if (flag)
				{
					IslandBuilder.StripWinter(go);
					SeaWrecks.Thaw(go);
				}
				SeaWrecks.Float(go);
			}
		}
		catch (Exception ex)
		{
			SeaLog.Limited("sea.wreck.dress", "events: a wreck: " + ex.Message);
		}
	}
}
