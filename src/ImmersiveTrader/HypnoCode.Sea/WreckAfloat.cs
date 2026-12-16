using System;
using HarmonyLib;
using HypnoCode.Dungeons;

namespace HypnoCode.Sea;

[HarmonyPatch(typeof(WearNTear), "Awake")]
internal static class WreckAfloat
{
	private static void Postfix(WearNTear __instance)
	{
		try
		{
			if (__instance == null)
			{
				return;
			}
			ZNetView component = __instance.GetComponent<ZNetView>();
			if (component != null && component.IsValid() && component.GetZDO().GetInt(SeaNames.Key("pirateWreck")) == 1 && __instance.GetComponent<PirateLook>() == null)
			{
				__instance.gameObject.AddComponent<PirateLook>();
			}
			if (!(__instance.GetComponent<WreckBob>() != null) && (Host.SeaIslands || (!(component == null) && component.IsValid() && component.GetZDO().GetInt(SeaKeys.Event) != 0)))
			{
				string prefabName = Utils.GetPrefabName(__instance.gameObject);
				if (prefabName.StartsWith("shipwreck_", StringComparison.OrdinalIgnoreCase) && !prefabName.EndsWith("_chest", StringComparison.OrdinalIgnoreCase))
				{
					__instance.gameObject.AddComponent<WreckBob>();
					__instance.m_noSupportWear = false;
					__instance.m_noRoofWear = false;
				}
			}
		}
		catch (Exception)
		{
		}
	}
}
