using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace Magic_Supremacy;

[HarmonyPatch(typeof(SEMan), "AddStatusEffect", new Type[]
{
	typeof(StatusEffect),
	typeof(bool),
	typeof(int),
	typeof(float),
	typeof(short)
})]
public static class SeCount
{
	private sealed class SeGroupConfig
	{
		public string GroupName;
		public int MaxCount;
		public bool IsMainGroup;
		public string[] EffectNames;
		public HashSet<int> EffectHashes;
		public SeGroupConfig(string groupName, int maxCount, bool isMainGroup, params string[] effectNames)
		{
			GroupName = groupName;
			MaxCount = maxCount;
			IsMainGroup = isMainGroup;
			EffectNames = effectNames ?? Array.Empty<string>();
			EffectHashes = new HashSet<int>();
		}
	}

	private const bool DebugLogs = false;
	private static readonly SeGroupConfig[] Groups = new SeGroupConfig[2]
	{
		new SeGroupConfig("MagicSupremacy_MainBuffs", 2, true, "SE_TotemcallerOrbit_DO", "SE_FirecallerOrbit_DO", "SE_WindcallerShield_DO", "SE_WindcallerPetal_DO", "SE_StormcallerOrbit_DO", "SE_BloodcallerBuff_DO", "Staff_shield"),
		new SeGroupConfig("MagicSupremacy_Shields", 1, false, "SE_WindcallerShield_DO", "Staff_shield")
	};
	private static bool _initialized = false;
	private static SeGroupConfig _mainGroup = null;
	private static readonly List<SeGroupConfig> _specialGroups = new List<SeGroupConfig>();
	private static void Prefix(SEMan __instance, StatusEffect statusEffect, bool resetTime, int itemLevel, float skillLevel, short variant)
	{
		try
		{
			EnsureInitialized();
			if (__instance == null)
			{
				Log("Prefix skipped: __instance is null.");
				return;
			}
			if (statusEffect == null)
			{
				Log("Prefix skipped: incoming statusEffect is null.");
				return;
			}
			int num = statusEffect.NameHash();
			if (num == 0)
			{
				Log("Prefix skipped: incoming statusEffect hash is 0.");
				return;
			}
			if (__instance.GetStatusEffect(num) != null)
			{
				Log($"Incoming SE already active, skipping replacement logic: {GetSafeEffectName(statusEffect)} ({num})");
				return;
			}
			List<StatusEffect> statusEffects = __instance.GetStatusEffects();
			if (statusEffects == null)
			{
				Log("Active effects list is null.");
				return;
			}
			HashSet<int> hashSet = new HashSet<int>();
			for (int i = 0; i < _specialGroups.Count; i++)
			{
				SeGroupConfig seGroupConfig = _specialGroups[i];
				if (seGroupConfig != null && seGroupConfig.EffectHashes.Contains(num))
				{
					ProcessGroup(seGroupConfig, num, statusEffects, hashSet, includeIncoming: true);
				}
			}
			if (_mainGroup != null && _mainGroup.EffectHashes.Contains(num))
			{
				ProcessGroup(_mainGroup, num, statusEffects, hashSet, includeIncoming: true);
			}
			if (hashSet.Count == 0)
			{
				Log($"No replacements needed for incoming SE: {GetSafeEffectName(statusEffect)} ({num})");
				return;
			}
			foreach (int item in hashSet)
			{
				StatusEffect statusEffect2 = __instance.GetStatusEffect(item);
				if (statusEffect2 == null)
				{
					Log($"Removal skipped: SE hash not found anymore: {item}");
				}
				else if (__instance.RemoveStatusEffect(item, quiet: true))
				{
					Log($"Removed old SE due to group limit: {GetSafeEffectName(statusEffect2)} ({item})");
				}
				else
				{
					Log($"Failed to remove old SE: {GetSafeEffectName(statusEffect2)} ({item})");
				}
			}
		}
		catch (Exception arg)
		{
			Debug.LogError($"[SeCount] Exception in Prefix: {arg}");
		}
	}

	private static void ProcessGroup(SeGroupConfig group, int incomingHash, List<StatusEffect> activeEffects, HashSet<int> hashesToRemove, bool includeIncoming)
	{
		if (group == null)
		{
			return;
		}
		if (group.MaxCount <= 0)
		{
			Log($"Group '{group.GroupName}' skipped: invalid MaxCount={group.MaxCount}");
			return;
		}
		List<StatusEffect> list = new List<StatusEffect>();
		for (int i = 0; i < activeEffects.Count; i++)
		{
			StatusEffect statusEffect = activeEffects[i];
			if (!(statusEffect == null))
			{
				int num = statusEffect.NameHash();
				if (num != 0 && group.EffectHashes.Contains(num) && !hashesToRemove.Contains(num))
				{
					list.Add(statusEffect);
				}
			}
		}
		int count = list.Count;
		int num2 = count + (includeIncoming ? 1 : 0);
		Log($"Group '{group.GroupName}': active={count}, projected={num2}, max={group.MaxCount}, incomingHash={incomingHash}");
		if (num2 <= group.MaxCount)
		{
			return;
		}
		int num3 = num2 - group.MaxCount;
		Log($"Group '{group.GroupName}' exceeded. Need to remove {num3} old effect(s).");
		for (int j = 0; j < list.Count; j++)
		{
			if (num3 <= 0)
			{
				break;
			}
			StatusEffect statusEffect2 = list[j];
			if (!(statusEffect2 == null))
			{
				int num4 = statusEffect2.NameHash();
				if (num4 != 0 && hashesToRemove.Add(num4))
				{
					num3--;
					Log($"Marked for removal from group '{group.GroupName}': {GetSafeEffectName(statusEffect2)} ({num4})");
				}
			}
		}
	}

	private static void EnsureInitialized()
	{
		if (_initialized)
		{
			return;
		}
		_mainGroup = null;
		_specialGroups.Clear();
		for (int i = 0; i < Groups.Length; i++)
		{
			SeGroupConfig seGroupConfig = Groups[i];
			if (seGroupConfig == null)
			{
				continue;
			}
			seGroupConfig.EffectHashes.Clear();
			if (string.IsNullOrWhiteSpace(seGroupConfig.GroupName))
			{
				seGroupConfig.GroupName = $"Group_{i}";
			}
			if (seGroupConfig.EffectNames != null)
			{
				for (int j = 0; j < seGroupConfig.EffectNames.Length; j++)
				{
					string text = seGroupConfig.EffectNames[j];
					if (!string.IsNullOrWhiteSpace(text))
					{
						string text2 = text.Trim();
						int stableHashCode = text2.GetStableHashCode();
						if (!seGroupConfig.EffectHashes.Add(stableHashCode))
						{
							Log("Duplicate effect '" + text2 + "' in group '" + seGroupConfig.GroupName + "'");
						}
					}
				}
			}
			if (seGroupConfig.IsMainGroup)
			{
				if (_mainGroup != null)
				{
					Debug.LogWarning("[SeCount] Multiple main groups detected. Last one wins: '" + seGroupConfig.GroupName + "'");
				}
				_mainGroup = seGroupConfig;
			}
			else
			{
				_specialGroups.Add(seGroupConfig);
			}
			Log($"Initialized group '{seGroupConfig.GroupName}' | Main={seGroupConfig.IsMainGroup} | MaxCount={seGroupConfig.MaxCount} | Entries={seGroupConfig.EffectHashes.Count}");
		}
		if (_mainGroup == null)
		{
			Log("No main group configured.");
		}
		_initialized = true;
	}

	private static string GetSafeEffectName(StatusEffect se)
	{
		if (se == null)
		{
			return "<null>";
		}
		if (!string.IsNullOrEmpty(se.name))
		{
			return se.name;
		}
		return se.GetType().Name;
	}

	private static void Log(string message)
	{
	}
}
