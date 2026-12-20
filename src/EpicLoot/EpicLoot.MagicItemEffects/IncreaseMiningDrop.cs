using HarmonyLib;
using UnityEngine;

namespace EpicLoot.MagicItemEffects;

public class IncreaseMiningDrop : IncreaseDrop
{
	[HarmonyPatch(typeof(MineRock), "RPC_Hit")]
	public static class IncreaseMiningDrop_MineRock_RPC_Hit_Patch
	{
		private static void Prefix(MineRock __instance, int hitAreaIndex, ref float __state)
		{
			__state = -1f;
			if (__instance.m_nview != null && __instance.m_nview.IsValid())
			{
				__state = __instance.m_nview.GetZDO().GetFloat("Health" + hitAreaIndex, __instance.GetHealth());
			}
		}

		private static void Postfix(MineRock __instance, HitData hit, int hitAreaIndex, float __state)
		{
			if (hit != null && !(__state <= 0f))
			{
				ZDO zDO = ((__instance.m_nview != null) ? __instance.m_nview.GetZDO() : null);
				if (zDO == null || zDO.GetFloat("Health" + hitAreaIndex, 1f) <= 0f)
				{
					Instance.Grant(hit.GetAttacker(), __instance.m_dropItems, hit.m_point - hit.m_dir * 0.2f);
				}
			}
		}
	}

	[HarmonyPatch(typeof(MineRock5), "RPC_Damage")]
	public static class IncreaseMiningDrop_MineRock5_RPC_Damage_Patch
	{
		private static void Prefix(HitData hit)
		{
			_rockAttacker = hit.GetAttacker();
			Instance.BeginBatch(hit.m_point);
		}

		private static void Finalizer()
		{
			_rockAttacker = null;
			Instance.EndBatch();
		}
	}

	[HarmonyPatch(typeof(MineRock5), "DamageArea")]
	public static class IncreaseMiningDrop_MineRock5_DamageArea_Patch
	{
		private static void Prefix(MineRock5 __instance, HitData hit, int hitAreaIndex, ref Vector3 __state)
		{
			MineRock5.HitArea hitArea = __instance.GetHitArea(hitAreaIndex);
			__state = ((__instance.m_hitEffectAreaCenter && hitArea != null && hitArea.m_collider != null) ? hitArea.m_collider.bounds.center : hit.m_point);
		}

		private static void Postfix(MineRock5 __instance, HitData hit, bool __result, Vector3 __state)
		{
			if ((hit != null) & __result)
			{
				Character attacker = ((hit.m_hitType == HitData.HitType.Structural) ? _rockAttacker : hit.GetAttacker());
				Instance.Grant(attacker, __instance.m_dropItems, __state);
			}
		}
	}

	[HarmonyPatch(typeof(Destructible), "Destroy")]
	public static class IncreaseMiningDrop_Destructible_Destroy_Patch
	{
		private static void Prefix(Destructible __instance, HitData hit)
		{
			if (hit != null && IsRock(__instance))
			{
				DropOnDestroyed component = __instance.gameObject.GetComponent<DropOnDestroyed>();
				if (component != null)
				{
					Instance.Grant(hit.GetAttacker(), component.m_dropWhenDestroyed, IncreaseDrop.GroundedDropPosition(component));
				}
			}
		}
	}

	private static Character _rockAttacker;

	public static IncreaseMiningDrop Instance { get; private set; }

	static IncreaseMiningDrop()
	{
		Instance = new IncreaseMiningDrop
		{
			MagicEffect = MagicEffectType.IncreaseMiningDrop,
			ZDOVar = "el-mining",
			LegacyValueScale = 25f,
			FillerItem = "Stone"
		};
	}

	private static bool IsRock(Destructible destructible)
	{
		if (destructible.GetDestructibleType() == DestructibleType.Default && destructible.m_damages.m_chop == HitData.DamageModifier.Immune)
		{
			return destructible.m_damages.m_pickaxe != HitData.DamageModifier.Immune;
		}
		return false;
	}
}
