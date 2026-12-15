using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace Magic_Supremacy.Patches;

[HarmonyPatch(typeof(Aoe), "Setup")]
public static class AoeCount
{
	private sealed class LimitedAoeConfig
	{
		public string PrefabName;
		public int MaxCount;
		public LimitedAoeConfig(string prefabName, int maxCount)
		{
			PrefabName = prefabName;
			MaxCount = maxCount;
		}
	}

	private sealed class TrackedAoeEntry
	{
		public GameObject GameObject;
		public int InstanceId;
		public long Sequence;
		public string PrefabName;
		public long PlayerId;
	}

	private const bool DebugLogs = false;
	private static readonly LimitedAoeConfig[] LimitedAoes = new LimitedAoeConfig[9]
	{
		new LimitedAoeConfig("aoe_mushroomcaller_set_DO", 6),
		new LimitedAoeConfig("aoe_mushroomcaller_staff_trap_DO", 6),
		new LimitedAoeConfig("aoe_mushroomcaller_staff_light_DO", 4),
		new LimitedAoeConfig("aoe_totemcaller_staff_pull_DO", 2),
		new LimitedAoeConfig("aoe_totemcaller_staff_buff_DO", 2),
		new LimitedAoeConfig("aoe_frostcaller_staff_bow_trap_DO", 3),
		new LimitedAoeConfig("aoe_lightcaller_staff_sigil_DO", 3),
		new LimitedAoeConfig("aoe_lightcaller_staff_light_DO", 3),
		new LimitedAoeConfig("aoe_stormcaller_staff_sphere_trap_DO", 6)
	};
	private static readonly Dictionary<string, int> LimitedAoeMap = BuildConfigMap();
	private static readonly Dictionary<long, Dictionary<string, List<TrackedAoeEntry>>> ActiveAoesByPlayer = new Dictionary<long, Dictionary<string, List<TrackedAoeEntry>>>();
	private static readonly HashSet<int> RegisteredInstanceIds = new HashSet<int>();
	private static long _spawnSequence = 0L;
	private static void Postfix(Aoe __instance, Character owner)
	{
		try
		{
			if (__instance == null)
			{
				Log("Setup postfix skipped: __instance is null.");
				return;
			}
			GameObject gameObject = __instance.gameObject;
			if (gameObject == null)
			{
				Log("Setup postfix skipped: aoeObject is null.");
				return;
			}
			string text = NormalizeName(gameObject.name);
			if (!LimitedAoeMap.TryGetValue(text, out var value))
			{
				return;
			}
			if (value <= 0)
			{
				Log($"Prefab '{text}' is configured with invalid maxCount={value}. Skipping.");
				return;
			}
			if (!(owner is Player player))
			{
				Log("Prefab '" + text + "' skipped: owner is not Player.");
				return;
			}
			long playerID = player.GetPlayerID();
			if (playerID == 0L)
			{
				Log("Prefab '" + text + "' skipped: playerId is 0.");
				return;
			}
			int instanceID = gameObject.GetInstanceID();
			if (RegisteredInstanceIds.Contains(instanceID))
			{
				Log($"Duplicate Setup registration skipped for '{text}', instanceId={instanceID}, playerId={playerID}");
				return;
			}
			if (!ActiveAoesByPlayer.TryGetValue(playerID, out var value2))
			{
				value2 = new Dictionary<string, List<TrackedAoeEntry>>();
				ActiveAoesByPlayer[playerID] = value2;
			}
			if (!value2.TryGetValue(text, out var value3))
			{
				value3 = (value2[text] = new List<TrackedAoeEntry>());
			}
			CleanupDeadEntries(value3);
			TrackedAoeEntry item = new TrackedAoeEntry
			{
				GameObject = gameObject,
				InstanceId = instanceID,
				Sequence = ++_spawnSequence,
				PrefabName = text,
				PlayerId = playerID
			};
			value3.Add(item);
			RegisteredInstanceIds.Add(instanceID);
			Log($"Registered AOE '{text}' for playerId={playerID}. Count={value3.Count}/{value}. Pos={gameObject.transform.position}");
			EnforceLimit(value3, value, text, playerID);
		}
		catch (Exception arg)
		{
			Debug.LogError($"[AoeCount] Exception in Setup postfix: {arg}");
		}
	}

	private static void EnforceLimit(List<TrackedAoeEntry> entries, int maxCount, string prefabName, long playerId)
	{
		CleanupDeadEntries(entries);
		while (entries.Count > maxCount)
		{
			TrackedAoeEntry trackedAoeEntry = FindOldest(entries);
			if (trackedAoeEntry == null)
			{
				Log($"EnforceLimit: oldest entry is null for prefab='{prefabName}', playerId={playerId}");
				break;
			}
			Log($"Limit exceeded for prefab='{prefabName}', playerId={playerId}. Count={entries.Count}, limit={maxCount}. Removing oldest instanceId={trackedAoeEntry.InstanceId}, sequence={trackedAoeEntry.Sequence}");
			DestroyTrackedEntry(trackedAoeEntry);
			entries.Remove(trackedAoeEntry);
		}
		CleanupDeadEntries(entries);
		Log($"Post-limit state for prefab='{prefabName}', playerId={playerId}: Count={entries.Count}/{maxCount}");
	}

	private static TrackedAoeEntry FindOldest(List<TrackedAoeEntry> entries)
	{
		TrackedAoeEntry trackedAoeEntry = null;
		for (int i = 0; i < entries.Count; i++)
		{
			TrackedAoeEntry trackedAoeEntry2 = entries[i];
			if (trackedAoeEntry2 != null && (trackedAoeEntry == null || trackedAoeEntry2.Sequence < trackedAoeEntry.Sequence))
			{
				trackedAoeEntry = trackedAoeEntry2;
			}
		}
		return trackedAoeEntry;
	}

	private static void DestroyTrackedEntry(TrackedAoeEntry entry)
	{
		if (entry == null)
		{
			return;
		}
		RegisteredInstanceIds.Remove(entry.InstanceId);
		if (entry.GameObject == null)
		{
			Log($"DestroyTrackedEntry skipped: GameObject already null for instanceId={entry.InstanceId}");
			return;
		}
		string prefabName = entry.PrefabName;
		Vector3 position = entry.GameObject.transform.position;
		if (ZNetScene.instance != null)
		{
			Log($"Destroying oldest AOE via ZNetScene.Destroy: prefab='{prefabName}', instanceId={entry.InstanceId}, pos={position}");
			ZNetScene.instance.Destroy(entry.GameObject);
		}
		else
		{
			Log($"ZNetScene.instance is null, fallback Object.Destroy: prefab='{prefabName}', instanceId={entry.InstanceId}, pos={position}");
			UnityEngine.Object.Destroy(entry.GameObject);
		}
	}

	private static void CleanupDeadEntries(List<TrackedAoeEntry> entries)
	{
		if (entries == null || entries.Count == 0)
		{
			return;
		}
		for (int num = entries.Count - 1; num >= 0; num--)
		{
			TrackedAoeEntry trackedAoeEntry = entries[num];
			if (trackedAoeEntry == null || trackedAoeEntry.GameObject == null)
			{
				if (trackedAoeEntry != null)
				{
					RegisteredInstanceIds.Remove(trackedAoeEntry.InstanceId);
				}
				entries.RemoveAt(num);
			}
		}
	}

	private static Dictionary<string, int> BuildConfigMap()
	{
		Dictionary<string, int> dictionary = new Dictionary<string, int>(StringComparer.Ordinal);
		for (int i = 0; i < LimitedAoes.Length; i++)
		{
			LimitedAoeConfig limitedAoeConfig = LimitedAoes[i];
			if (limitedAoeConfig == null)
			{
				continue;
			}
			string text = NormalizeName(limitedAoeConfig.PrefabName);
			if (string.IsNullOrWhiteSpace(text))
			{
				continue;
			}
			if (limitedAoeConfig.MaxCount <= 0)
			{
				Debug.LogWarning("[AoeCount] Config skipped for '" + text + "': MaxCount must be > 0.");
				continue;
			}
			if (dictionary.ContainsKey(text))
			{
				Debug.LogWarning("[AoeCount] Duplicate config for prefab '" + text + "'. Last value wins.");
			}
			dictionary[text] = limitedAoeConfig.MaxCount;
		}
		return dictionary;
	}

	private static string NormalizeName(string name)
	{
		if (string.IsNullOrEmpty(name))
		{
			return string.Empty;
		}
		int num = name.IndexOf("(Clone)", StringComparison.Ordinal);
		if (num >= 0)
		{
			name = name.Substring(0, num);
		}
		return name.Trim();
	}

	private static void Log(string message)
	{
	}
}
