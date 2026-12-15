using System;
using System.Linq;
using DreadRifts.Core;
using HarmonyLib;
using UnityEngine;

namespace DreadRifts.Runtime;

internal sealed class ArenaBallista : MonoBehaviour
{
	[HarmonyPatch(typeof(Turret), "Awake")]
	private static class Attach
	{
		private static void Postfix(Turret __instance)
		{
			ZNetView component = __instance.GetComponent<ZNetView>();
			if ((bool)component && component.IsValid() && component.GetZDO().GetString("dr_ballista_run").Length != 0)
			{
				(__instance.GetComponent<ArenaBallista>() ?? __instance.gameObject.AddComponent<ArenaBallista>()).Configure();
			}
		}
	}

	[HarmonyPatch(typeof(Turret), "FixedUpdate")]
	private static class CombatOnly
	{
		private static bool Prefix(Turret __instance)
		{
			ArenaBallista component = __instance.GetComponent<ArenaBallista>();
			if (!component)
			{
				return true;
			}
			if (component.Active && (bool)__instance.m_defaultAmmo)
			{
				return true;
			}
			if ((bool)component.view && component.view.IsValid() && component.view.IsOwner() && (bool)component.target)
			{
				component.target = null;
				component.view.InvokeRPC(ZNetView.Everybody, "RPC_SetTarget", ZDOID.None);
			}
			return false;
		}
	}

	[HarmonyPatch(typeof(Turret), "UpdateTarget")]
	private static class ArenaTargets
	{
		private static bool Prefix(Turret __instance)
		{
			ArenaBallista component = __instance.GetComponent<ArenaBallista>();
			if (!component)
			{
				return true;
			}
			component.Scan();
			return false;
		}
	}

	[HarmonyPatch(typeof(Turret), "UseItem")]
	private static class NoManualAmmo
	{
		private static bool Prefix(Turret __instance, ref bool __result)
		{
			if (!__instance.GetComponent<ArenaBallista>())
			{
				return true;
			}
			__result = false;
			return false;
		}
	}

	[HarmonyPatch(typeof(Turret), "GetHoverText")]
	private static class Hover
	{
		private static bool Prefix(Turret __instance, ref string __result)
		{
			if (!__instance.GetComponent<ArenaBallista>())
			{
				return true;
			}
			__result = RiftLocalization.Text("⟦dr_ballista⟧\n⟦dr_ballista_danger⟧");
			return false;
		}
	}

	[HarmonyPatch(typeof(WearNTear), "Damage")]
	private static class NoDamage
	{
		private static bool Prefix(WearNTear __instance)
		{
			return !__instance.GetComponent<ArenaBallista>();
		}
	}

	[HarmonyPatch(typeof(WearNTear), "UpdateWear")]
	private static class NoStructuralWear
	{
		private static bool Prefix(WearNTear __instance)
		{
			return !__instance.GetComponent<ArenaBallista>();
		}
	}

	[HarmonyPatch(typeof(Turret), "ShootProjectile")]
	private static class Shot
	{
		private static bool Prefix(Turret __instance, out ArenaBallista __state)
		{
			__state = firing;
			ArenaBallista component = __instance.GetComponent<ArenaBallista>();
			if ((bool)component && (!component.Active || !IsEnemy(component.target, component.view.GetZDO().GetString("dr_ballista_run"))))
			{
				return false;
			}
			firing = component;
			return true;
		}

		private static Exception Finalizer(Exception __exception, ArenaBallista __state)
		{
			firing = __state;
			return __exception;
		}
	}

	[HarmonyPatch(typeof(Projectile), "Setup")]
	private static class ArenaBoltSetup
	{
		private static void Postfix(Projectile __instance)
		{
			if ((bool)firing)
			{
				__instance.m_hitFriendly = false;
				__instance.m_noDamageFriendly = false;
				__instance.m_aoe = 0f;
				__instance.m_respawnItemOnHit = false;
				__instance.m_spawnItem = null;
				ArenaBallistaBolt.Attach(__instance, firing.view.GetZDO().GetString("dr_ballista_run"), firing.view.GetZDO().GetString("dr_ballista_arena"));
			}
		}
	}

	internal const string RunKey = "dr_ballista_run";
	internal const string ArenaKey = "dr_ballista_arena";
	private static readonly int targetMask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "terrain", "character", "character_net", "character_ghost", "vehicle");
	private ZNetView view;
	private Turret turret;
	private float nextScan;
	private Character target;
	[ThreadStatic]
	private static ArenaBallista firing;
	private RunState State
	{
		get
		{
			RunState runState = Plugin.Instance.Server.FindRun(view.GetZDO().GetString("dr_ballista_run"));
			if (runState == null)
			{
				if (!(Plugin.Instance.Client.Run?.Id == view.GetZDO().GetString("dr_ballista_run")))
				{
					return null;
				}
				runState = Plugin.Instance.Client.Run;
			}
			return runState;
		}
	}

	private bool Active
	{
		get
		{
			if (!view || !view.IsValid() || !Plugin.Instance)
			{
				return false;
			}
			RunState state = State;
			if (view.GetZDO().GetBool("dr_ballista_active") && state != null && state.Phase == RunPhase.Combat && state.HasCheckpoint)
			{
				return state.ArenaId == view.GetZDO().GetString("dr_ballista_arena");
			}
			return false;
		}
	}

	internal static GameObject NativePrefab()
	{
		if (!ZNetScene.instance)
		{
			return null;
		}
		GameObject prefab = ZNetScene.instance.GetPrefab("piece_turret");
		if (!prefab || !prefab.GetComponent<Turret>())
		{
			return null;
		}
		return prefab;
	}

	private void Awake()
	{
		view = GetComponent<ZNetView>();
		turret = GetComponent<Turret>();
	}

	private bool Inside(Vector3 point)
	{
		Vector3 vec = view.GetZDO().GetVec3("dr_ballista_origin", Vector3.zero);
		if (point.y >= vec.y - 3f && point.y <= vec.y + 45f)
		{
			return new Vector2(point.x - vec.x, point.z - vec.z).sqrMagnitude <= 961f;
		}
		return false;
	}

	private void Configure()
	{
		turret.m_name = "⟦dr_ballista⟧";
		turret.m_targetPlayers = (turret.m_targetTamed = false);
		turret.m_targetEnemies = true;
		turret.m_maxAmmo = 0;
		turret.m_returnAmmoOnDestroy = false;
		turret.m_horizontalAngle = 85f;
		turret.m_verticalAngle = 80f;
		turret.m_viewDistance = 65f;
		turret.m_attackCooldown = 4f;
		turret.m_turnRate = 80f;
		GameObject prefab = ZNetScene.instance.GetPrefab("TurretBoltWood");
		if ((bool)prefab)
		{
			turret.m_defaultAmmo = prefab.GetComponent<ItemDrop>();
		}
		else if (turret.m_allowedAmmo.Count > 0)
		{
			turret.m_defaultAmmo = turret.m_allowedAmmo[0].m_ammo;
		}
		Piece component = GetComponent<Piece>();
		if ((bool)component)
		{
			component.m_canBeRemoved = false;
		}
		WearNTear component2 = GetComponent<WearNTear>();
		if ((bool)component2)
		{
			component2.enabled = false;
		}
	}

	internal static bool IsEnemy(Character character, string runId)
	{
		if (!character || character.IsPlayer() || character.IsTamed() || character.IsDead())
		{
			return false;
		}
		RiftActor component = character.GetComponent<RiftActor>();
		if ((bool)component && (bool)component.View && component.View.IsValid())
		{
			return component.RunId == runId;
		}
		return false;
	}

	private void Scan()
	{
		if (!view.IsOwner() || Time.time < nextScan)
		{
			return;
		}
		nextScan = Time.time + 0.7f;
		Character character = null;
		Vector3 eye = turret.m_eye.transform.position;
		foreach (Character candidate in from c in Character.GetAllCharacters()
			where IsEnemy(c, view.GetZDO().GetString("dr_ballista_run")) && Inside(c.transform.position)
			orderby (c.transform.position - eye).sqrMagnitude
			select c)
		{
			Vector3 vector = candidate.GetCenterPoint() - eye;
			Vector3 to = vector;
			to.y = 0f;
			if (!(Vector3.Angle(transform.forward, to) > turret.m_horizontalAngle) && !Physics.RaycastAll(eye, vector.normalized, vector.magnitude, targetMask, QueryTriggerInteraction.Ignore).Any((RaycastHit h) => !h.collider.transform.IsChildOf(transform) && h.collider.GetComponentInParent<Character>() != candidate))
			{
				character = candidate;
				break;
			}
		}
		if (character != target)
		{
			target = character;
			view.InvokeRPC(ZNetView.Everybody, "RPC_SetTarget", target ? target.GetZDOID() : ZDOID.None);
		}
	}
}
