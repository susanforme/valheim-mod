using HarmonyLib;
using UnityEngine;

namespace Magic_Supremacy;

[HarmonyPatch(typeof(ZNetView), "Awake")]
internal static class PrefabOwnerBinder_ZNetView_Awake
{
	private static void Postfix(ZNetView __instance)
	{
		if (__instance == null)
		{
			return;
		}
		GameObject gameObject = __instance.gameObject;
		string prefabName = PrefabOwnerBinderConfig.GetPrefabName(gameObject);
		if (!PrefabOwnerBinderConfig.IsAllowed(prefabName) || !__instance.IsOwner())
		{
			return;
		}
		Character character = PrefabOwnerBinderConfig.ResolveOwnerCandidate(gameObject);
		if (character == null)
		{
			return;
		}
		__instance.GetZDO()?.SetOwner(ZDOMan.GetSessionID());
		int num = 0;
		int num2 = 0;
		Aoe[] componentsInChildren = gameObject.GetComponentsInChildren<Aoe>(includeInactive: true);
		foreach (Aoe aoe in componentsInChildren)
		{
			if (aoe != null && aoe.m_owner == null)
			{
				aoe.m_owner = character;
				num++;
			}
		}
		Projectile[] componentsInChildren2 = gameObject.GetComponentsInChildren<Projectile>(includeInactive: true);
		foreach (Projectile projectile in componentsInChildren2)
		{
			if (projectile != null && projectile.m_owner == null)
			{
				projectile.m_owner = character;
				num2++;
			}
		}
	}
}
