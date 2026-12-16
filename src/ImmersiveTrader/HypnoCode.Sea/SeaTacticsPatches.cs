using System;
using HarmonyLib;
using UnityEngine;

namespace HypnoCode.Sea;

internal static class SeaTacticsPatches
{
	[HarmonyPatch(typeof(Character), "RPC_Damage")]
	internal static class LessStagger
	{
		private static void Prefix(Character __instance, HitData hit)
		{
			StaggerScale = 1f;
			try
			{
				if (!(__instance == null) && __instance.IsPlayer() && hit != null)
				{
					float num = ScaleOf(hit.GetAttacker());
					if (!(num >= 1f))
					{
						hit.m_staggerMultiplier *= num;
						StaggerScale = num;
					}
				}
			}
			catch (Exception)
			{
			}
		}

		private static void Finalizer()
		{
			StaggerScale = 1f;
		}
	}

	[HarmonyPatch(typeof(Character), "AddStaggerDamage")]
	internal static class LessBlockStagger
	{
		private static void Prefix(Character __instance, ref float damage, HitData hit)
		{
			if (hit == null && StaggerScale < 1f && __instance != null && __instance.IsPlayer())
			{
				damage *= StaggerScale;
			}
		}
	}

	[HarmonyPatch(typeof(Humanoid), "StartAttack")]
	internal static class MageSpacing
	{
		private static bool Prefix(Humanoid __instance, ref bool __result)
		{
			SeaCorsair seaCorsair = ((__instance != null) ? __instance.GetComponent<SeaCorsair>() : null);
			if (seaCorsair == null)
			{
				return true;
			}
			if (seaCorsair.Role == CorsairRole.Archer)
			{
				__result = false;
				return false;
			}
			if (!seaCorsair.IsMage)
			{
				return true;
			}
			if (!seaCorsair.Aimed || Time.time < seaCorsair.NextCast)
			{
				__result = false;
				return false;
			}
			seaCorsair.LastCast = Time.time;
			seaCorsair.NextCast = Time.time + 30f;
			seaCorsair.CastOpen = true;
			seaCorsair.Aimed = false;
			seaCorsair.AimSince = 0f;
			return true;
		}
	}

	[HarmonyPatch(typeof(Attack), "Update")]
	internal static class CastEnds
	{
		private static readonly AccessTools.FieldRef<Attack, int> Fired = AccessTools.FieldRefAccess<Attack, int>("m_projectileBurstsFired");

		private static readonly AccessTools.FieldRef<Attack, Humanoid> Caster = AccessTools.FieldRefAccess<Attack, Humanoid>("m_character");

		private static void Postfix(Attack __instance)
		{
			try
			{
				Humanoid humanoid = Caster(__instance);
				SeaCorsair seaCorsair = ((humanoid != null) ? humanoid.GetComponent<SeaCorsair>() : null);
				if (!(seaCorsair == null) && seaCorsair.IsMage)
				{
					if (__instance.m_projectileBursts > 1 && Fired(__instance) >= __instance.m_projectileBursts)
					{
						__instance.Abort();
					}
					if (seaCorsair.CastOpen && __instance.IsDone())
					{
						seaCorsair.CastOpen = false;
						seaCorsair.NextCast = Time.time + 5f;
					}
				}
			}
			catch (Exception)
			{
			}
		}
	}

	[HarmonyPatch(typeof(Projectile), "Setup")]
	internal static class OneArrow
	{
		private static void Postfix(Projectile __instance, Character owner)
		{
			try
			{
				SeaCorsair seaCorsair = ((owner != null) ? owner.GetComponent<SeaCorsair>() : null);
				if (seaCorsair == null || seaCorsair.Role != CorsairRole.Archer)
				{
					return;
				}
				if (Time.time - seaCorsair.LastArrow < 1f)
				{
					ZNetView component = __instance.GetComponent<ZNetView>();
					if (component != null && component.GetZDO() != null && ZNetScene.instance != null)
					{
						ZNetScene.instance.Destroy(__instance.gameObject);
					}
					else
					{
						UnityEngine.Object.Destroy(__instance.gameObject);
					}
					SeaLog.Limited("sea.archer.second", "an archer's second arrow within a second was taken away.");
				}
				else
				{
					seaCorsair.LastArrow = Time.time;
				}
			}
			catch (Exception)
			{
			}
		}
	}

	[HarmonyPatch(typeof(MonsterAI), "UpdateAI")]
	internal static class StandsToShoot
	{
		private static void Postfix(MonsterAI __instance)
		{
			try
			{
				SeaCorsair seaCorsair = SeaCorsair.Of(__instance);
				if (seaCorsair == null || seaCorsair.Human == null || (seaCorsair.Role != CorsairRole.Archer && !seaCorsair.IsMage))
				{
					return;
				}
				ZNetView component = seaCorsair.GetComponent<ZNetView>();
				if (component == null || !component.IsValid() || !component.IsOwner())
				{
					return;
				}
				Character targetCreature = __instance.GetTargetCreature();
				if (targetCreature == null || targetCreature.IsDead())
				{
					return;
				}
				if (targetCreature is Player && !__instance.IsAlerted() && (__instance.CanSeeTarget(targetCreature) || (!seaCorsair.Crew && __instance.CanHearTarget(targetCreature))))
				{
					__instance.Alert();
				}
				if (seaCorsair.Crew)
				{
					return;
				}
				if (!seaCorsair.Shooting)
				{
					seaCorsair.Brain?.GuardRetreat(targetCreature);
					return;
				}
				seaCorsair.Human.SetMoveDir(Vector3.zero);
				Vector3 vector = targetCreature.transform.position - seaCorsair.transform.position;
				vector.y = 0f;
				if (vector.sqrMagnitude > 0.01f)
				{
					seaCorsair.Human.SetLookDir(vector.normalized);
				}
			}
			catch (Exception ex)
			{
				SeaLog.Limited("sea.stands", "a ranged corsair standing to shoot: " + ex);
			}
		}
	}

	[HarmonyPatch(typeof(MonsterAI), "UpdateAI")]
	internal static class Control
	{
		private static bool Prefix(MonsterAI __instance, float dt, ref bool __result)
		{
			SeaCorsair seaCorsair = SeaCorsair.Of(__instance);
			if (seaCorsair == null || seaCorsair.Brain == null)
			{
				return true;
			}
			try
			{
				if (seaCorsair.Brain.Control(__instance, dt))
				{
					__result = true;
					return false;
				}
			}
			catch (Exception ex)
			{
				SeaLog.Limited("sea.tactics", "corsair tactics: " + ex);
			}
			return true;
		}
	}

	internal static float StaggerScale = 1f;

	private static float ScaleOf(Character attacker)
	{
		SeaCorsair seaCorsair = ((attacker != null) ? attacker.GetComponent<SeaCorsair>() : null);
		if (seaCorsair == null)
		{
			return 1f;
		}
		if (seaCorsair.Role != CorsairRole.Archer && !seaCorsair.IsMage)
		{
			return 0.5f;
		}
		return 0f;
	}
}
