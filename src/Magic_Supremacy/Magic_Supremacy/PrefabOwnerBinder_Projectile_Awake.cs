using HarmonyLib;
using UnityEngine;

namespace Magic_Supremacy;

[HarmonyPatch(typeof(Projectile), "Awake")]
internal static class PrefabOwnerBinder_Projectile_Awake
{
	private static void Postfix(Projectile __instance)
	{
		if (__instance == null || __instance.m_owner != null)
		{
			return;
		}
		GameObject gameObject = __instance.gameObject;
		ZNetView component = gameObject.GetComponent<ZNetView>();
		string prefabName = PrefabOwnerBinderConfig.GetPrefabName(gameObject);
		if (PrefabOwnerBinderConfig.IsAllowed(prefabName))
		{
			if (component != null && component.IsOwner())
			{
				Character character = PrefabOwnerBinderConfig.ResolveOwnerCandidate(gameObject);
				if (character != null)
				{
					__instance.m_owner = character;
				}
			}
			return;
		}
		ZNetView componentInParent = gameObject.GetComponentInParent<ZNetView>();
		if (!(componentInParent != null) || !componentInParent.IsOwner())
		{
			return;
		}
		string prefabName2 = PrefabOwnerBinderConfig.GetPrefabName(componentInParent.gameObject);
		if (PrefabOwnerBinderConfig.IsAllowed(prefabName2))
		{
			Character character2 = PrefabOwnerBinderConfig.ResolveOwnerCandidate(gameObject);
			if (character2 != null)
			{
				__instance.m_owner = character2;
			}
		}
	}
}
