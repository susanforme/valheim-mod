using DreadRifts.Core;
using HarmonyLib;
using UnityEngine;

namespace DreadRifts.Runtime;

internal sealed class ArenaBallistaBolt : MonoBehaviour
{
	[HarmonyPatch(typeof(Projectile), "IsValidTarget")]
	private static class ProtectAllies
	{
		[HarmonyPriority(0)]
		private static void Postfix(Projectile __instance, IDestructible destr, ref bool __result)
		{
			ArenaBallistaBolt arenaBallistaBolt = Resolve(__instance);
			if ((bool)arenaBallistaBolt)
			{
				__result = __result && arenaBallistaBolt.CombatActive && destr is Character character && ArenaBallista.IsEnemy(character, arenaBallistaBolt.runId);
			}
		}
	}

	[HarmonyPatch(typeof(Projectile), "Awake")]
	private static class RestoreIdentity
	{
		private static void Postfix(Projectile __instance)
		{
			Resolve(__instance);
		}
	}

	private const string RunKey = "dr_bolt_run";
	private const string ArenaKey = "dr_bolt_arena";
	private string runId;
	private string arenaId;
	private Projectile projectile;
	private bool CombatActive
	{
		get
		{
			if (!Plugin.Instance)
			{
				return false;
			}
			RunState runState = Plugin.Instance.Server.FindRun(runId) ?? ((Plugin.Instance.Client.Run?.Id == runId) ? Plugin.Instance.Client.Run : null);
			if (runState != null && runState.Phase == RunPhase.Combat && runState.HasCheckpoint)
			{
				return runState.ArenaId == arenaId;
			}
			return false;
		}
	}

	internal static void Attach(Projectile shot, string run, string arena)
	{
		ArenaBallistaBolt arenaBallistaBolt = shot.GetComponent<ArenaBallistaBolt>() ?? shot.gameObject.AddComponent<ArenaBallistaBolt>();
		arenaBallistaBolt.runId = run;
		arenaBallistaBolt.arenaId = arena;
		arenaBallistaBolt.projectile = shot;
		ZNetView component = shot.GetComponent<ZNetView>();
		if ((bool)component && component.IsValid() && component.IsOwner())
		{
			component.GetZDO().Set("dr_bolt_run", run);
			component.GetZDO().Set("dr_bolt_arena", arena);
		}
	}

	private static ArenaBallistaBolt Resolve(Projectile shot)
	{
		ArenaBallistaBolt component = shot.GetComponent<ArenaBallistaBolt>();
		if ((bool)component)
		{
			return component;
		}
		ZNetView component2 = shot.GetComponent<ZNetView>();
		if (!component2 || !component2.IsValid() || component2.GetZDO().GetString("dr_bolt_run").Length == 0)
		{
			return null;
		}
		Attach(shot, component2.GetZDO().GetString("dr_bolt_run"), component2.GetZDO().GetString("dr_bolt_arena"));
		return shot.GetComponent<ArenaBallistaBolt>();
	}

	private void FixedUpdate()
	{
		if ((bool)projectile && !CombatActive)
		{
			projectile.m_damage = default;
			ZNetView component = GetComponent<ZNetView>();
			if ((bool)component && component.IsValid() && component.IsOwner())
			{
				ZNetScene.instance.Destroy(gameObject);
			}
		}
	}
}
