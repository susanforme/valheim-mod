using EpicLoot.Adventure;
using EpicLoot.GatedItemType;
using HarmonyLib;

namespace EpicLoot;

[HarmonyPatch(typeof(ZNet), "Awake")]
public static class ZNetPatches
{
	public static void Postfix(ZNet __instance)
	{
		if (__instance.IsServer())
		{
			__instance.gameObject.AddComponent<BountyManagmentSystem>();
		}
		AdventureDataManager.Bounties.RegisterRPC(__instance.m_routedRpc);
		AdventureSpawnSaveMarker.RegisterRPC(__instance.m_routedRpc);
		GradualUnlock.RegisterRPC(__instance.m_routedRpc);
	}
}
