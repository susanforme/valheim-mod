using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace BalrondExtraSkills;

internal static class FarmingForaging
{
	private struct PickableState
	{
		internal bool Applied;

		internal float BonusChance;

		internal int BonusAmount;
	}

	[HarmonyPatch(typeof(Pickable), "Interact", new Type[]
	{
		typeof(Humanoid),
		typeof(bool),
		typeof(bool)
	})]
	private static class PickableInteractPatch
	{
		[HarmonyPrefix]
		private static void Prefix(Pickable __instance, ref PickableState __state)
		{
			__state = default(PickableState);
			ApplyYieldConfig(__instance, ref __state);
		}

		[HarmonyPostfix]
		private static void Postfix(Pickable __instance, Humanoid __0, bool __result, ref PickableState __state)
		{
			RestoreYieldConfig(__instance, ref __state);
			if (__result && !s_aoeGuard)
			{
				Player player = __0 as Player;
				if (SkillRuntime.IsLocal(player))
				{
					TryAoeForage(__instance, player);
				}
			}
		}

		[HarmonyFinalizer]
		private static Exception Finalizer(Pickable __instance, ref PickableState __state, Exception __exception)
		{
			RestoreYieldConfig(__instance, ref __state);
			return __exception;
		}
	}

	[HarmonyPatch(typeof(Plant), "GetHoverText")]
	private static class PlantHoverPatch
	{
		[HarmonyPostfix]
		private static void Postfix(Plant __instance, ref string __result)
		{
			Player localPlayer = Player.m_localPlayer;
			ExtraSkillsConfig settings = BesRuntime.Settings;
			if (__instance == null || !SkillRuntime.IsLocal(localPlayer) || settings == null || !settings.FarmingEnhancementsEnabled.Value || !settings.FarmingGrowthTimeDisplayEnabled.Value || SkillRuntime.GetLevel(localPlayer, Skills.SkillType.Farming, signed: false) < (float)settings.FarmingGrowthTimeDisplayUnlockLevel.Value)
			{
				return;
			}
			try
			{
				double num = __instance.GetGrowTime();
				double num2 = __instance.TimeSincePlanted();
				double seconds = num - num2;
				__result = __result + "\n" + BesLocalization.Format("$tag_bes_farming_growth_line", FormatDuration(seconds));
			}
			catch
			{
			}
		}
	}

	[HarmonyPatch(typeof(Pickable), "GetHoverText")]
	private static class PickableHoverPatch
	{
		[HarmonyPostfix]
		private static void Postfix(Pickable __instance, ref string __result)
		{
			Player localPlayer = Player.m_localPlayer;
			ExtraSkillsConfig settings = BesRuntime.Settings;
			if (__instance == null || !SkillRuntime.IsLocal(localPlayer) || settings == null || !settings.FarmingEnhancementsEnabled.Value || !settings.ForagingRespawnInfoEnabled.Value || !IsFarmingPickable(__instance) || RespawnMinutes(__instance) <= 0f || !IsPicked(__instance) || SkillRuntime.GetLevel(localPlayer, Skills.SkillType.Farming, signed: false) < (float)settings.ForagingRespawnInfoUnlockLevel.Value)
			{
				return;
			}
			try
			{
				ZNetView nview = __instance.m_nview;
				if (!(nview == null) && nview.IsValid() && nview.GetZDO() != null && !(ZNet.instance == null))
				{
					long num = nview.GetZDO().GetLong(ZDOVars.s_pickedTime, 0L);
					if (num > 0)
					{
						double totalSeconds = (ZNet.instance.GetTime() - new DateTime(num)).TotalSeconds;
						double seconds = (double)RespawnMinutes(__instance) * 60.0 - totalSeconds;
						__result = __result + "\n" + BesLocalization.Format("$tag_bes_farming_respawn_line", FormatDuration(seconds));
					}
				}
			}
			catch
			{
			}
		}
	}

	private static bool s_aoeGuard;

	private static bool IsFarmingPickable(Pickable pickable)
	{
		return pickable != null && pickable.m_pickRaiseSkill == Skills.SkillType.Farming;
	}

	private static float RespawnMinutes(Pickable pickable)
	{
		return (pickable != null) ? pickable.m_respawnTimeMinutes : 0f;
	}

	private static bool IsPicked(Pickable pickable)
	{
		return pickable != null && pickable.m_picked;
	}

	private static void ApplyYieldConfig(Pickable pickable, ref PickableState state)
	{
		ExtraSkillsConfig settings = BesRuntime.Settings;
		if (!(pickable == null) && settings != null && settings.FarmingEnhancementsEnabled.Value && IsFarmingPickable(pickable))
		{
			state.BonusChance = pickable.m_maxLevelBonusChance;
			state.BonusAmount = pickable.m_bonusYieldAmount;
			state.Applied = true;
			pickable.m_maxLevelBonusChance = Mathf.Clamp01(settings.FarmingBonusHarvestChanceAt100.Value);
			pickable.m_bonusYieldAmount = Mathf.Max(0, settings.FarmingBonusHarvestAmount.Value);
		}
	}

	private static void RestoreYieldConfig(Pickable pickable, ref PickableState state)
	{
		if (state.Applied && !(pickable == null))
		{
			pickable.m_maxLevelBonusChance = state.BonusChance;
			pickable.m_bonusYieldAmount = state.BonusAmount;
			state.Applied = false;
		}
	}

	private static bool InvokePick(Pickable pickable, Player player)
	{
		if (pickable == null || player == null)
		{
			return false;
		}
		try
		{
			return pickable.Interact(player, repeat: false, alt: false);
		}
		catch (Exception ex)
		{
			if (BesRuntime.Settings != null && BesRuntime.Settings.LogCompatibility.Value)
			{
				BesRuntime.Log?.LogWarning("[BES Farming] Nearby Pickable interaction failed: " + ex.Message);
			}
			return false;
		}
	}

	private static void TryAoeForage(Pickable source, Player player)
	{
		if (s_aoeGuard || source == null || player == null)
		{
			return;
		}
		ExtraSkillsConfig settings = BesRuntime.Settings;
		if (settings == null || !settings.FarmingEnhancementsEnabled.Value || !settings.ForagingAoeHarvestEnabled.Value || !IsFarmingPickable(source) || (settings.ForagingAoeRespawningOnly.Value && RespawnMinutes(source) <= 0f))
		{
			return;
		}
		float level = SkillRuntime.GetLevel(player, Skills.SkillType.Farming, signed: false);
		int num = Mathf.Clamp(settings.ForagingAoeUnlockLevel.Value, 0, 100);
		if (level < (float)num)
		{
			return;
		}
		float num2 = ((num < 100) ? Mathf.InverseLerp(num, 100f, level) : ((level >= 100f) ? 1f : 0f));
		float num3 = Mathf.Lerp(Mathf.Max(0.5f, settings.ForagingAoeRadiusAtUnlock.Value), Mathf.Max(0.5f, settings.ForagingAoeRadiusAt100.Value), num2);
		int num4 = Mathf.Max(0, settings.ForagingAoeMaxExtraPickablesAt100.Value);
		int num5 = ((num4 > 0) ? Mathf.Clamp(Mathf.CeilToInt((float)num4 * Mathf.Max(0.01f, num2)), 1, num4) : 0);
		if (num5 <= 0 || num3 <= 0f)
		{
			return;
		}
		Collider[] array;
		try
		{
			array = Physics.OverlapSphere(source.transform.position, num3);
		}
		catch
		{
			return;
		}
		if (array == null || array.Length == 0)
		{
			return;
		}
		HashSet<Pickable> hashSet = new HashSet<Pickable>();
		List<Pickable> list = new List<Pickable>();
		foreach (Collider collider in array)
		{
			if (!(collider == null))
			{
				Pickable componentInParent = collider.GetComponentInParent<Pickable>();
				if (!(componentInParent == null) && !(componentInParent == source) && hashSet.Add(componentInParent) && componentInParent.gameObject.activeInHierarchy && !IsPicked(componentInParent) && IsFarmingPickable(componentInParent) && (!settings.ForagingAoeRespawningOnly.Value || !(RespawnMinutes(componentInParent) <= 0f)))
				{
					list.Add(componentInParent);
				}
			}
		}
		list.Sort((Pickable a, Pickable b) => Vector3.SqrMagnitude(a.transform.position - source.transform.position).CompareTo(Vector3.SqrMagnitude(b.transform.position - source.transform.position)));
		s_aoeGuard = true;
		try
		{
			int num6 = 0;
			for (int num7 = 0; num7 < list.Count; num7++)
			{
				if (num6 >= num5)
				{
					break;
				}
				if (InvokePick(list[num7], player))
				{
					num6++;
				}
			}
		}
		finally
		{
			s_aoeGuard = false;
		}
	}

	private static string FormatDuration(double seconds)
	{
		if (double.IsNaN(seconds) || double.IsInfinity(seconds))
		{
			return "?";
		}
		if (seconds <= 0.0)
		{
			return BesLocalization.Text("$tag_bes_time_ready");
		}
		TimeSpan timeSpan = TimeSpan.FromSeconds(seconds);
		if (timeSpan.TotalHours >= 1.0)
		{
			return BesLocalization.Format("$tag_bes_time_hours_minutes", (int)timeSpan.TotalHours, timeSpan.Minutes);
		}
		if (timeSpan.TotalMinutes >= 1.0)
		{
			return BesLocalization.Format("$tag_bes_time_minutes_seconds", (int)timeSpan.TotalMinutes, timeSpan.Seconds);
		}
		return BesLocalization.Format("$tag_bes_time_seconds", Math.Max(1, timeSpan.Seconds));
	}
}
