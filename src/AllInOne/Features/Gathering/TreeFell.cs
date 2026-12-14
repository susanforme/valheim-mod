// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

internal static class TreeFell
{
	private class Spot
	{
		public Vector3 Pos;

		public float Until;

		public HitData Hit;
	}

	private class Pending
	{
		public TreeLog Log;

		public float At;

		public HitData Hit;
	}

	private const float Window = 4f;

	private const float Radius = 20f;

	private const float Delay = 0.35f;

	private static readonly List<Spot> Spots = new List<Spot>();

	private static readonly List<Pending> Queue = new List<Pending>();

	private static readonly AccessTools.FieldRef<TreeLog, ZNetView> _nview = AccessTools.FieldRefAccess<TreeLog, ZNetView>("m_nview");

	private static bool Enabled
	{
		get
		{
			if (Settings.Ready && AllInOnePlugin.TreeFellLogs != null)
			{
				return AllInOnePlugin.TreeFellLogs.Value;
			}
			return false;
		}
	}

	private static bool Mine(HitData hit)
	{
		if (hit == null || Player.m_localPlayer == null)
		{
			return false;
		}
		if (hit.m_damage.m_chop <= 0f)
		{
			return false;
		}
		return hit.GetAttacker() == Player.m_localPlayer;
	}

	private static void Remember(Vector3 pos, HitData hit)
	{
		Spots.Add(new Spot
		{
			Pos = pos,
			Until = Time.time + Window,
			Hit = hit.Clone()
		});
	}

	internal static void OnHit(MonoBehaviour target, HitData hit)
	{
		if (Enabled && !(target == null) && Mine(hit))
		{
			Remember(target.transform.position, hit);
		}
	}

	internal static void OnLogSpawned(TreeLog log)
	{
		if (!Enabled || log == null)
		{
			return;
		}
		ZNetView zNetView = _nview(log);
		if (zNetView == null || !zNetView.IsValid())
		{
			return;
		}
		float time = Time.time;
		Vector3 position = log.transform.position;
		for (int i = 0; i < Spots.Count; i++)
		{
			Spot spot = Spots[i];
			if (!(time > spot.Until) && !((spot.Pos - position).sqrMagnitude > Radius * Radius))
			{
				Queue.Add(new Pending
				{
					Log = log,
					At = time + Delay,
					Hit = spot.Hit
				});
				break;
			}
		}
	}

	internal static void Reset()
	{
		Spots.Clear();
		Queue.Clear();
	}

	internal static void Poll()
	{
		if (Spots.Count == 0 && Queue.Count == 0) return;
		if (!Enabled || Player.m_localPlayer == null || Player.m_localPlayer.IsDead())
		{
			Reset();
			return;
		}
		float now = Time.time;
		// Spots are appended in time order. Remove the expired prefix in one move.
		int expired = 0;
		while (expired < Spots.Count && now > Spots[expired].Until) expired++;
		if (expired > 0) Spots.RemoveRange(0, expired);
		for (int num = Queue.Count - 1; num >= 0; num--)
		{
			Pending pending = Queue[num];
			if (!Enabled) { Reset(); return; }
			if (pending.Log == null)
			{
				Queue.RemoveAt(num);
			}
			else if (!(now < pending.At))
			{
				Queue.RemoveAt(num);
				Split(pending.Log, pending.Hit);
			}
		}
	}

	private static void Split(TreeLog log, HitData from)
	{
		ZNetView zNetView = _nview(log);
		if (zNetView == null || !zNetView.IsValid())
		{
			return;
		}
		float num = zNetView.GetZDO().GetFloat(ZDOVars.s_health, -1f);
		if (num != 0f)
		{
			if (num < 0f)
			{
				num = log.m_health * 10f;
			}
			HitData hitData = from.Clone();
			hitData.m_damage = default(HitData.DamageTypes);
			hitData.m_damage.m_chop = num * 4f + 10f;
			hitData.m_point = log.transform.position;
			hitData.m_dir = Vector3.down;
			hitData.m_pushForce = 0f;
			hitData.m_skill = Skills.SkillType.None;
			hitData.m_statusEffectHash = 0;
			log.Damage(hitData);
		}
	}
}

[HarmonyPatch(typeof(TreeBase), "Damage")]
internal static class Patch_TreeBase_Damage_Fell
{
	private static void Prefix(TreeBase __instance, HitData hit)
	{
		TreeFell.OnHit(__instance, hit);
	}
}

[HarmonyPatch(typeof(TreeLog), "Damage")]
internal static class Patch_TreeLog_Damage_Fell
{
	private static void Prefix(TreeLog __instance, HitData hit)
	{
		TreeFell.OnHit(__instance, hit);
	}
}

[HarmonyPatch(typeof(TreeLog), "Awake")]
internal static class Patch_TreeLog_Awake_Fell
{
	private static void Postfix(TreeLog __instance)
	{
		TreeFell.OnLogSpawned(__instance);
	}
}
