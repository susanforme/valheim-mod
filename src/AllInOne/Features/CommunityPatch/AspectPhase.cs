using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.CommunityPatch;

[HarmonyPatch]
internal static class AspectPhase
{
	private static readonly Counter Kills = new(SaveKeys.AspectKills, SaveKeys.LegacyAspectKills);
	private static readonly HashSet<int> Aspects = new();
	private static readonly Dictionary<Character, float> Bosses = new();
	private static readonly List<Character> Pending = new();
	private static int phase;
	private static float next;

	internal static void Reset()
	{
		phase = 0;
		next = 0;
		Bosses.Clear();
		Pending.Clear();
		Aspects.Clear();
	}

	[HarmonyPostfix, HarmonyPatch(typeof(ZNetScene), "Awake")]
	private static void Resolve(ZNetScene __instance)
	{
		Reset();
		var king = __instance.GetPrefab("FrozenKing");
		if (!king || !king.TryGetComponent<Character>(out var root) || root.m_deathEffects?.m_effectPrefabs == null) return;
		var queue = new Stack<GameObject>();
		var seen = new HashSet<GameObject>();
		foreach (var effect in root.m_deathEffects.m_effectPrefabs)
		{
			if (effect == null || !effect.m_prefab) continue;
			if (effect.m_prefab.GetComponent<Character>()) phase = effect.m_prefab.name.GetStableHashCode();
			else queue.Push(effect.m_prefab);
		}
		while (queue.Count > 0)
		{
			var node = queue.Pop();
			if (!node || !seen.Add(node)) continue;
			if (node.TryGetComponent<Projectile>(out var projectile))
			{
				queue.Push(projectile.m_spawnOnHit);
				if (projectile.m_randomSpawnOnHit != null)
					foreach (var child in projectile.m_randomSpawnOnHit) queue.Push(child);
			}
			if (node.TryGetComponent<SpawnAbility>(out var ability) && ability.m_spawnPrefab != null)
				foreach (var child in ability.m_spawnPrefab) queue.Push(child);
			if (!node.TryGetComponent<Character>(out var aspect)) continue;
			Aspects.Add(node.name.GetStableHashCode());
			if (aspect.m_deathEffects?.m_effectPrefabs != null)
				foreach (var child in aspect.m_deathEffects.m_effectPrefabs) queue.Push(child?.m_prefab);
		}
		Aspects.Remove(phase);
		if (Aspects.Count == 0) phase = 0;
	}

	private static int Prefab(Character character)
	{
		var view = character.m_nview;
		return view && view.IsValid() ? view.GetZDO().GetPrefab() : 0;
	}

	[HarmonyPostfix, HarmonyPatch(typeof(Character), "Awake")]
	private static void Track(Character __instance)
	{
		if (phase != 0 && Prefab(__instance) == phase) Bosses[__instance] = Time.time;
	}

	[HarmonyPrefix, HarmonyPriority(Priority.Last), HarmonyPatch(typeof(Character), "RPC_Damage")]
	private static bool Filter(Character __instance, HitData hit, out bool __state)
	{
		__state = false;
		if (phase == 0 || hit == null || !Rules.Aspects.Active()) return true;
		int id = Prefab(__instance);
		if (id == phase)
			__state = __instance.m_nview.IsOwner() && !hit.HaveAttacker() && hit.m_damage.m_nonPlayer > 0;
		else if (Aspects.Contains(id))
		{
			var attacker = hit.GetAttacker();
			if (attacker && !attacker.IsPlayer() && !BaseAI.IsEnemy(attacker, __instance)) return false;
		}
		return true;
	}

	[HarmonyPostfix, HarmonyPatch(typeof(Character), "RPC_Damage")]
	private static void Finish(Character __instance, bool __state, bool __runOriginal)
	{
		if (!__state || !__runOriginal || !__instance || __instance.IsDead() || Prefab(__instance) != phase ||
			!__instance.m_nview.IsOwner()) return;
		var data = __instance.m_nview.GetZDO();
		int count = Math.Max(0, Math.Min(Aspects.Count, Kills.Import(data))) + 1;
		Kills.Write(data, count);
		float cap = __instance.GetMaxHealth() * Math.Max(0f, 1f - (float)count / Aspects.Count);
		if (__instance.GetHealth() > cap) __instance.SetHealth(cap);
	}

	// No full character scan in normal worlds. Restart the grace period on owner change.
	[HarmonyPostfix, HarmonyPatch(typeof(ZDOMan), "Update")]
	private static void Check()
	{
		if (Bosses.Count == 0 || Time.time < next) return;
		float now = Time.time;
		next = now + 1;
		Pending.Clear();
		Pending.AddRange(Bosses.Keys);
		foreach (var boss in Pending)
		{
			if (!boss || Prefab(boss) != phase || boss.IsDead()) { Bosses.Remove(boss); continue; }
			if (!Rules.Aspects.Active() || !boss.m_nview.IsOwner()) { Bosses[boss] = now; continue; }
			foreach (var other in Character.GetAllCharacters())
				if (other && Aspects.Contains(Prefab(other))) { Bosses[boss] = now; break; }
			if (now - Bosses[boss] < 60) continue;
			Bosses.Remove(boss);
			boss.SetHealth(0);
		}
		Pending.Clear();
	}
}
