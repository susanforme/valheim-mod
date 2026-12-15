using System;
using HarmonyLib;
using UnityEngine;

namespace DreadRifts.Runtime;

internal static class GuardianProtection
{
	[HarmonyPatch(typeof(WearNTear), "Damage")]
	private static class BuildingHit
	{
		private static bool Prefix(HitData hit)
		{
			return !IsGuardian(hit);
		}
	}

	[HarmonyPatch(typeof(WearNTear), "RPC_Damage")]
	private static class BuildingOwnerHit
	{
		private static bool Prefix(HitData hit)
		{
			return !IsGuardian(hit);
		}
	}

	[HarmonyPatch(typeof(Aoe), "Setup")]
	private static class GuardianAreaDamage
	{
		private static void Postfix(Aoe __instance, Character owner)
		{
			if ((bool)owner || guardianImpact != 0)
			{
				HitData hitData = new HitData();
				hitData.SetAttacker(owner);
				if (IsGuardian(hitData))
				{
					ProtectArea(__instance);
				}
			}
		}
	}

	private sealed class GuardianProjectile : MonoBehaviour
	{
	}

	[HarmonyPatch(typeof(Projectile), "Setup")]
	private static class MarkProjectile
	{
		private static void Postfix(Projectile __instance, Character owner)
		{
			HitData hitData = new HitData();
			hitData.SetAttacker(owner);
			if (IsGuardian(hitData) && !__instance.GetComponent<GuardianProjectile>())
			{
				__instance.gameObject.AddComponent<GuardianProjectile>();
			}
		}
	}

	[HarmonyPatch(typeof(Projectile), "OnHit")]
	private static class ProjectileImpact
	{
		private static void Prefix(Projectile __instance, out bool __state)
		{
			__state = __instance.GetComponent<GuardianProjectile>();
			if (__state)
			{
				guardianImpact++;
			}
		}

		private static Exception Finalizer(Exception __exception, bool __state)
		{
			if (__state)
			{
				guardianImpact--;
			}
			return __exception;
		}
	}

	[HarmonyPatch(typeof(Aoe), "Awake")]
	private static class ImpactArea
	{
		private static void Postfix(Aoe __instance)
		{
			if (guardianImpact > 0)
			{
				ProtectArea(__instance);
			}
		}
	}

	[ThreadStatic]
	private static int guardianImpact;
	internal static bool IsGuardian(HitData hit)
	{
		if (guardianImpact > 0)
		{
			return true;
		}
		if (hit == null || ZDOMan.instance == null || hit.m_attacker.IsNone())
		{
			return false;
		}
		ZDO zDO = ZDOMan.instance.GetZDO(hit.m_attacker);
		if (zDO != null && zDO.GetPrefab() == "DreadRifts_Guardian".GetStableHashCode())
		{
			return zDO.GetString("dr_gate").Length > 0;
		}
		return false;
	}

	private static void ProtectArea(Aoe area)
	{
		area.m_hitProps = false;
		area.m_hitTerrain = false;
		area.m_spawnOnHitTerrain = null;
		area.m_groundLavaValue = -1f;
	}
}
