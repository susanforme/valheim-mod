using HarmonyLib;

namespace EpicLoot;

[HarmonyPatch(typeof(Container), "Awake")]
public static class Container_Awake_PendingLoot_Patch
{
	public static void Postfix(Container __instance)
	{
		ZDO zDO = ((__instance.m_nview == null) ? null : __instance.m_nview.GetZDO());
		if (zDO != null && zDO.IsValid() && zDO.GetBool(PendingChestLoot.PendingKeyHash))
		{
			PendingChestLoot.Register(__instance);
		}
	}
}
