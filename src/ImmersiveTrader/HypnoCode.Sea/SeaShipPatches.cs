using System;
using HarmonyLib;
using UnityEngine;

namespace HypnoCode.Sea;

internal static class SeaShipPatches
{
	[HarmonyPatch(typeof(Ship), "Start")]
	internal static class ShipStart
	{
		private static void Postfix(Ship __instance)
		{
			PirateShip.Watch(__instance);
			if (PirateShip.HasMark(__instance) && !(__instance.GetComponent<PirateShip>() != null))
			{
				__instance.gameObject.AddComponent<PirateShip>();
				if (__instance.GetComponent<PirateLook>() == null)
				{
					__instance.gameObject.AddComponent<PirateLook>();
				}
				if (__instance.GetComponent<PirateAddonLooks>() == null)
				{
					__instance.gameObject.AddComponent<PirateAddonLooks>();
				}
			}
		}
	}

	[HarmonyPatch(typeof(Character), "CalculateLiquidDepth")]
	internal static class CrewDry
	{
		private static readonly AccessTools.FieldRef<Character, float> Depth = AccessTools.FieldRefAccess<Character, float>("m_cashedInLiquidDepth");

		private static void Postfix(Character __instance)
		{
			if (DeckPost.DeckOf(__instance) != null)
			{
				Depth(__instance) = 0f;
			}
		}
	}

	[HarmonyPatch(typeof(Ship), "CustomFixedUpdate")]
	internal static class ShipPhysics
	{
		private static bool Prefix(Ship __instance, float fixedDeltaTime)
		{
			PirateShip component = __instance.GetComponent<PirateShip>();
			if (component == null || component.Yielded)
			{
				return true;
			}
			try
			{
				component.Step(fixedDeltaTime);
			}
			catch (Exception ex)
			{
				SeaLog.Limited("sea.pirate.step", "pirate helm: " + ex.Message);
			}
			return false;
		}
	}

	[HarmonyPatch(typeof(Humanoid), "CustomFixedUpdate")]
	internal static class CrewPlace
	{
		private static void Postfix(Humanoid __instance)
		{
			DeckPost deckPost = DeckPost.Of(__instance);
			if (deckPost == null)
			{
				return;
			}
			try
			{
				deckPost.Step(Time.fixedDeltaTime);
			}
			catch (Exception ex)
			{
				SeaLog.Limited("sea.crew.step", "crew place: " + ex.Message);
			}
		}
	}

	[HarmonyPatch(typeof(Character), "SetMoveDir")]
	internal static class CrewStays
	{
		private static void Prefix(Character __instance, ref Vector3 dir)
		{
			if (DeckPost.Steers(__instance, dir, out var dir2))
			{
				dir = dir2;
			}
			else if (DeckPost.IsHeld(__instance))
			{
				dir = Vector3.zero;
			}
		}
	}

	[HarmonyPatch(typeof(Character), "SetLookDir")]
	internal static class CrewFaces
	{
		private static void Prefix(Character __instance, ref Vector3 dir)
		{
			if (DeckPost.Faces(__instance, out var dir2))
			{
				dir = dir2;
			}
		}
	}

	[HarmonyPatch(typeof(BaseAI), "IdleMovement")]
	internal static class CrewNoIdleWalk
	{
		private static bool Prefix(BaseAI __instance)
		{
			MonsterAI monsterAI = __instance as MonsterAI;
			SeaCorsair seaCorsair = ((monsterAI != null) ? SeaCorsair.Of(monsterAI) : null);
			if (!(seaCorsair == null))
			{
				return !seaCorsair.Crew;
			}
			return true;
		}
	}

	[HarmonyPatch(typeof(ZSyncAnimation), "SetFloat", new Type[]
	{
		typeof(int),
		typeof(float)
	})]
	internal static class CrewDoesNotRun
	{
		private static readonly int Forward = ZSyncAnimation.GetHash("forward_speed");

		private static readonly int Sideway = ZSyncAnimation.GetHash("sideway_speed");

		private static readonly int Turn = ZSyncAnimation.GetHash("turn_speed");

		private static void Prefix(ZSyncAnimation __instance, int hash, ref float value)
		{
			if (hash == Forward || hash == Sideway || hash == Turn)
			{
				DeckPost deckPost = DeckPost.OfAnimation(__instance);
				if (deckPost != null)
				{
					deckPost.Animate(hash == Forward, hash == Sideway, ref value);
				}
			}
		}
	}

	[HarmonyPatch(typeof(ImpactEffect), "OnCollisionEnter")]
	internal static class CrewNoImpact
	{
		private static bool Prefix(ImpactEffect __instance, Collision info)
		{
			if (info == null || info.collider == null)
			{
				return true;
			}
			Ship component = __instance.GetComponent<Ship>();
			if (component == null)
			{
				return true;
			}
			Ship componentInParent = info.collider.GetComponentInParent<Ship>();
			if (componentInParent != null && componentInParent != component && PirateShip.HookedTogether(component, componentInParent))
			{
				return false;
			}
			if (!PirateShip.Is(component))
			{
				return true;
			}
			return info.collider.GetComponentInParent<SeaCorsair>() == null;
		}
	}

	[HarmonyPatch(typeof(Character), "ApplyPushback", new Type[]
	{
		typeof(Vector3),
		typeof(float)
	})]
	internal static class Knocked
	{
		private static void Postfix(Character __instance, Vector3 dir, float pushForce)
		{
			if (pushForce > 0f && dir != Vector3.zero)
			{
				SeaKnock.Mark(__instance);
			}
		}
	}

	[HarmonyPatch(typeof(Character), "ApplyGroundForce")]
	internal static class KnockedFree
	{
		private static readonly AccessTools.FieldRef<Character, Rigidbody> Held = AccessTools.FieldRefAccess<Character, Rigidbody>("m_lastAttachBody");

		private static void Prefix(Character __instance, ref Vector3 vel)
		{
			if (SeaKnock.Is(__instance))
			{
				Held(__instance) = null;
				vel.y = Mathf.Min(vel.y, 3f);
			}
		}
	}

	[HarmonyPatch(typeof(Projectile), "OnHit")]
	internal static class HarpoonSkipsOwnShip
	{
		private static bool Prefix(Projectile __instance, Collider collider)
		{
			if (collider == null || PirateShip.HarpoonShip.Count == 0)
			{
				return true;
			}
			if (!PirateShip.HarpoonShip.TryGetValue(__instance, out var value))
			{
				return true;
			}
			if (value != null && collider.GetComponentInParent<Ship>() == value)
			{
				return false;
			}
			return collider.GetComponentInParent<SeaCorsair>() == null;
		}
	}

	[HarmonyPatch(typeof(WearNTear), "RPC_Damage")]
	internal static class OwnHull
	{
		private static int logged;

		private static bool Prefix(WearNTear __instance, HitData hit)
		{
			if (hit == null)
			{
				return true;
			}
			Ship component = __instance.GetComponent<Ship>();
			if (component == null || !PirateShip.Is(component))
			{
				return true;
			}
			Character attacker = hit.GetAttacker();
			if (attacker != null && attacker.IsPlayer())
			{
				PirateShip component2 = __instance.GetComponent<PirateShip>();
				if (component2 != null)
				{
					component2.Alarm("its hull is struck");
				}
			}
			bool flag = true;
			if (attacker != null)
			{
				if (attacker.GetComponent<SeaCorsair>() != null)
				{
					flag = false;
				}
				else if (attacker.IsPlayer())
				{
					if (hit.m_ranged)
					{
						hit.m_damage.m_frost *= 1.25f;
						hit.m_damage.m_lightning *= 1.25f;
						hit.m_damage.m_fire *= 1.5f;
					}
					else if (PirateHits.CrewUp(component))
					{
						flag = false;
					}
				}
			}
			Report(component, hit, attacker, flag);
			return flag;
		}

		private static void Report(Ship ship, HitData hit, Character attacker, bool allow)
		{
			if (logged < 100)
			{
				logged++;
				string text = ((attacker == null) ? "nobody (no attacker: the game's own damage, a wave or a collision)" : (Utils.GetPrefabName(attacker.gameObject) + (attacker.IsPlayer() ? (" (a player who stands on " + ((attacker.GetStandingOnShip() != null) ? Utils.GetPrefabName(attacker.GetStandingOnShip().gameObject) : "no ship") + ")") : "")));
				HitData.DamageTypes damage = hit.m_damage;
				SeaLog.Info("hull hit: " + Utils.GetPrefabName(ship.gameObject) + " takes " + (allow ? "" : "NOT ") + hit.GetTotalDamage().ToString("0") + " (blunt " + damage.m_blunt.ToString("0") + ", slash " + damage.m_slash.ToString("0") + ", pierce " + damage.m_pierce.ToString("0") + ") from " + text + ", hit type " + hit.m_hitType.ToString() + ", " + Vector3.Distance(hit.m_point, ship.transform.position).ToString("0.0") + " m from the middle, crew up " + PirateHits.CrewUp(ship) + ".");
			}
		}
	}

	[HarmonyPatch(typeof(Container), "CheckAccess")]
	internal static class StorageShut
	{
		private static void Postfix(Container __instance, ref bool __result)
		{
			if (__result && PirateShip.Guarded(ShipOf(__instance)))
			{
				__result = false;
			}
		}
	}

	[HarmonyPatch(typeof(Container), "GetHoverText")]
	internal static class StorageShutHover
	{
		private static void Postfix(Container __instance, ref string __result)
		{
			if (PirateShip.Guarded(ShipOf(__instance)))
			{
				__result = Localization.instance.Localize(__instance.m_name + "\n$piece_noaccess");
			}
		}
	}

	[HarmonyPatch(typeof(Piece), "DropResources")]
	internal static class NoMaterials
	{
		private static bool Prefix(Piece __instance)
		{
			Ship component = __instance.GetComponent<Ship>();
			if (component == null || !PirateShip.HasMark(component))
			{
				return true;
			}
			SeaLog.Info("pirates: the " + Utils.GetPrefabName(__instance.gameObject) + " leaves no building materials.");
			return false;
		}
	}

	private static Ship ShipOf(Container box)
	{
		if (!(box.m_rootObjectOverride != null))
		{
			return box.GetComponentInParent<Ship>();
		}
		return box.m_rootObjectOverride.GetComponent<Ship>();
	}
}
