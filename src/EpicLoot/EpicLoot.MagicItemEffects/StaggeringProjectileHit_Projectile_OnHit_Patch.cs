using HarmonyLib;
using JetBrains.Annotations;
using UnityEngine;

namespace EpicLoot.MagicItemEffects;

[HarmonyPatch(typeof(Projectile), "OnHit")]
public class StaggeringProjectileHit_Projectile_OnHit_Patch
{
	[UsedImplicitly]
	private static void Prefix(Projectile __instance, Collider collider)
	{
		if (collider == null)
		{
			return;
		}
		GameObject gameObject = Projectile.FindHitObject(collider);
		if (!(gameObject != null))
		{
			return;
		}
		Character component = gameObject.GetComponent<Character>();
		if (component != null && __instance.m_nview != null)
		{
			ZDO zDO = __instance.m_nview.GetZDO();
			if (zDO != null)
			{
				float staggerValue = zDO.GetFloat("el-sd", 1f);
				ModifyStaggerDuration.TagTarget(component, staggerValue);
			}
		}
	}
}
