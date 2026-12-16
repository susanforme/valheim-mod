using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using Spawn = SpawnSystem.SpawnData;

namespace AllInOne.CommunityPatch;

// Publish actual active effects, not +1/-1 RPCs. Repeated setup, expiry and ownership
// changes must not accumulate a permanent buff. A replica only consumes the owner's data.
[HarmonyPatch(typeof(SEMan), "Update")]
internal static class Pheromones
{
	private static readonly Counter Attraction = new(SaveKeys.Attraction, SaveKeys.LegacyAttraction);
	private static readonly Dictionary<string, Counter> Repellents = new(StringComparer.Ordinal);
	private static readonly HashSet<string> Active = new(StringComparer.Ordinal);
	private static ZDO published;
	private static List<StatusEffect> last;
	private static int revision;
	private static bool attract, repel;

	private static Counter Repellent(string target)
	{
		if (!Repellents.TryGetValue(target, out var key))
			Repellents.Add(target, key = new Counter(SaveKeys.Repellent + target, SaveKeys.LegacyRepellent + target));
		return key;
	}

	internal static void Reset()
	{
		published = null;
		last = null;
		Active.Clear();
		Repellents.Clear();
	}

	private static void Postfix(SEMan __instance, ZDO zdo)
	{
		if (zdo == null || __instance.m_character is not Player player) return;
		var view = player.m_nview;
		if (!view || !view.IsValid() || !view.IsOwner() || !Settings.Ready) return;
		var effects = __instance.GetStatusEffects();
		var read = ListVersion<StatusEffect>.Read;
		int version = read == null ? 0 : read(effects);
		if (read != null && ReferenceEquals(published, zdo) && effects == last && revision == version &&
			attract == Rules.Attraction.Value && repel == Rules.Repellent.Value) return;

		published = zdo;
		last = effects;
		revision = version;
		attract = Rules.Attraction.Value;
		repel = Rules.Repellent.Value;
		Active.Clear();
		int attraction = 0;
		foreach (var effect in effects)
		{
			if (effect is not SE_Stats stats || !stats.m_pheromoneTarget) continue;
			if (repel && stats.m_pheromoneFlee && stats.m_pheromoneTarget.TryGetComponent<Character>(out var target))
			{
				Repellent(target.m_name);
				Active.Add(target.m_name);
			}
			if (attract && attraction == 0 && (stats.m_pheromoneSpawnChanceOverride > 0 ||
				stats.m_pheromoneMaxInstanceOverride > 0 || stats.m_pheromoneSpawnMinLevel > 0 ||
				stats.m_pheromoneLevelUpMultiplier > 1)) attraction = stats.NameHash();
		}
		// These fields are transient. Supersede any old value with the live effects, including zero.
		Attraction.Write(zdo, attraction);
		foreach (var pair in Repellents) pair.Value.Write(zdo, Active.Contains(pair.Key) ? 1 : 0);
	}

	[HarmonyPatch(typeof(MonsterAI), "PheromoneFleeCheck")]
	internal static class Repel
	{
		private static void Postfix(MonsterAI __instance, Character target, ref bool __result)
		{
			if (__result || target is not Player || !Rules.Repellent.Active() || !__instance.m_character) return;
			var view = target.m_nview;
			if (view && view.IsValid() && !view.IsOwner())
				__result = Repellent(__instance.m_character.m_name).Read(view.GetZDO()) > 0;
		}
	}

	// Use private clones only for affected rows in this spawn pass. In particular, do
	// not mutate the base game lists or the shared Spawn That rules across zones.
	[HarmonyPatch(typeof(SpawnSystem), "UpdateSpawnList")]
	internal static class Attract
	{
		private static readonly Dictionary<Spawn, float> Multipliers = new();

		private static void Prefix(ref List<Spawn> spawners, out List<Spawn> __state)
		{
			__state = null;
			using var trace = new FrameTrace.SpawnTimer(Phase.SpawnAttract);
			if (spawners == null || !Rules.Attraction.Active() || !ObjectDB.instance) return;
			List<Spawn> adjusted = null;
			foreach (var player in SpawnSystem.m_tempNearPlayers)
			{
				if (!player || !player.m_nview || !player.m_nview.IsValid()) continue;
				int hash = Attraction.Read(player.m_nview.GetZDO());
				if (hash == 0 || ObjectDB.instance.GetStatusEffect(hash) is not SE_Stats stats || !stats.m_pheromoneTarget) continue;
				for (int i = 0; i < spawners.Count; ++i)
				{
					var original = spawners[i];
					if (original == null || original.m_prefab != stats.m_pheromoneTarget) continue;
					adjusted ??= new List<Spawn>(spawners);
					if (ReferenceEquals(adjusted[i], original)) adjusted[i] = original.Clone();
					var row = adjusted[i];
					row.m_spawnChance = Math.Max(row.m_spawnChance, stats.m_pheromoneSpawnChanceOverride);
					if (row.m_maxSpawned > 0) row.m_maxSpawned = Math.Max(row.m_maxSpawned, stats.m_pheromoneMaxInstanceOverride);
					if (row.m_minLevel < stats.m_pheromoneSpawnMinLevel)
					{
						row.m_minLevel = stats.m_pheromoneSpawnMinLevel;
						row.m_maxLevel = Math.Max(row.m_maxLevel, row.m_minLevel + 1);
					}
					Multipliers.TryGetValue(row, out float factor);
					Multipliers[row] = Math.Max(1f, Math.Max(factor, stats.m_pheromoneLevelUpMultiplier));
				}
			}
			if (adjusted != null) spawners = __state = adjusted;
		}

		private static void Finalizer(List<Spawn> __state)
		{
			if (__state != null)
				foreach (var row in __state)
					if (row != null) Multipliers.Remove(row);
		}

		[HarmonyPatch(typeof(SpawnSystem), "GetLevelUpChance", typeof(Vector3), typeof(Spawn))]
		internal static class Stars
		{
			private static void Postfix(Spawn creature, ref float __result)
			{
				if (creature != null && Multipliers.TryGetValue(creature, out float factor)) __result *= factor;
			}
		}
	}
}
