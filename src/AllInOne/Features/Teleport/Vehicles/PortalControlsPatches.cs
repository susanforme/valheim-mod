// Adapted from OdinPlus TeleportEverything 3.0.19. See Modules.md.
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.Vehicles;

[HarmonyPatch]
internal static class PortalActivationPatches
{
	private sealed class ChangedPortal
	{
		internal readonly float OriginalRange;

		internal float AppliedRange;

		internal ChangedPortal(float originalRange, float appliedRange)
		{
			OriginalRange = originalRange;
			AppliedRange = appliedRange;
		}
	}

	private static readonly ConditionalWeakTable<TeleportWorld, ChangedPortal> OriginalRanges = new ConditionalWeakTable<TeleportWorld, ChangedPortal>();

	private static readonly List<WeakReference<TeleportWorld>> ChangedPortals = new List<WeakReference<TeleportWorld>>();

	internal static void RestoreAll()
	{
		foreach (WeakReference<TeleportWorld> changedPortal in ChangedPortals)
		{
			if (changedPortal.TryGetTarget(out var target) && !(target == null))
			{
				if (OriginalRanges.TryGetValue(target, out ChangedPortal value) && Mathf.Approximately(target.m_activationRange, value.AppliedRange))
				{
					target.m_activationRange = value.OriginalRange;
				}
				OriginalRanges.Remove(target);
			}
		}
		ChangedPortals.Clear();
	}

	[HarmonyPostfix]
	[HarmonyPatch(typeof(TeleportWorld), "Awake")]
	private static void AwakePostfix(TeleportWorld __instance)
	{
		Apply(__instance);
	}

	[HarmonyPrefix]
	[HarmonyPriority(0)]
	[HarmonyPatch(typeof(TeleportWorld), "UpdatePortal")]
	private static void UpdatePortalPrefix(TeleportWorld __instance)
	{
		Apply(__instance);
	}

	private static void Apply(TeleportWorld portal)
	{
		try
		{
			if (!VehicleModule.IsEnabled || ZNet.instance == null || ZNet.instance.IsDedicated() || Player.m_localPlayer == null)
			{
				return;
			}
			float value = VehicleModule.PortalTargetDetectionRadius.Value;
			if (Mathf.Approximately(portal.m_activationRange, value))
			{
				return;
			}
			if (!OriginalRanges.TryGetValue(portal, out ChangedPortal value2))
			{
				ChangedPortals.RemoveAll((WeakReference<TeleportWorld> reference) => !reference.TryGetTarget(out TeleportWorld target) || target == null);
				value2 = new ChangedPortal(portal.m_activationRange, value);
				OriginalRanges.Add(portal, value2);
				ChangedPortals.Add(new WeakReference<TeleportWorld>(portal));
			}
			else
			{
				value2.AppliedRange = value;
			}
			portal.m_activationRange = value;
		}
		catch (Exception error)
		{
			VehicleModule.LogPortalFailure("activation range", error);
		}
	}
}

[HarmonyPatch(typeof(TeleportWorld), "GetHoverOffset")]
internal static class PortalHoverPatches
{
	[HarmonyPostfix]
	private static void GetHoverOffsetPostfix(ref float __result)
	{
		try
		{
			if (VehicleModule.IsEnabled && !(ZNet.instance == null) && !ZNet.instance.IsDedicated() && !(Player.m_localPlayer == null))
			{
				__result += VehicleModule.PortalInteractionDistanceBonus.Value;
			}
		}
		catch (Exception error)
		{
			VehicleModule.LogPortalFailure("portal interaction reach", error);
		}
	}
}

[HarmonyPatch]
internal static class PortalSoundPatches
{
	private sealed class OriginalVolume
	{
		internal float Value { get; }

		internal OriginalVolume(float value)
		{
			Value = value;
		}
	}

	private static readonly ConditionalWeakTable<EffectFade, OriginalVolume> OriginalVolumes = new ConditionalWeakTable<EffectFade, OriginalVolume>();

	[HarmonyPostfix]
	[HarmonyPatch(typeof(EffectFade), "Awake")]
	private static void AwakePostfix(EffectFade __instance, float ___m_baseVolume)
	{
		try
		{
			if (IsPortalEffect(__instance))
			{
				OriginalVolumes.Remove(__instance);
				OriginalVolumes.Add(__instance, new OriginalVolume(___m_baseVolume));
			}
		}
		catch (Exception error)
		{
			VehicleModule.LogPortalFailure("portal sound volume", error);
		}
	}

	[HarmonyPostfix]
	[HarmonyPriority(0)]
	[HarmonyPatch(typeof(EffectFade), "Update")]
	private static void UpdatePostfix(EffectFade __instance, AudioSource ___m_audioSource, ref float ___m_intensity)
	{
		try
		{
			if (!VehicleModule.IsEnabled || ZNet.instance == null || ZNet.instance.IsDedicated() || Player.m_localPlayer == null || !IsPortalEffect(__instance) || ___m_audioSource == null)
			{
				return;
			}
			if (!OriginalVolumes.TryGetValue(__instance, out OriginalVolume value))
			{
				VehicleModule.LogPortalFailure("portal sound volume", new InvalidOperationException("The original portal sound volume was not captured during EffectFade.Awake."));
				return;
			}
			float num = Mathf.Clamp01(VehicleModule.PortalSoundVolume.Value);
			float num2 = value.Value * num * Mathf.Clamp01(___m_intensity);
			if (!Mathf.Approximately(___m_audioSource.volume, num2))
			{
				___m_audioSource.volume = num2;
			}
		}
		catch (Exception error)
		{
			VehicleModule.LogPortalFailure("portal sound volume", error);
		}
	}

	private static bool IsPortalEffect(EffectFade effect)
	{
		if (effect != null)
		{
			return effect.name.StartsWith("_target_found_red", StringComparison.Ordinal);
		}
		return false;
	}
}

[HarmonyPatch(typeof(Teleport), "GetHoverOffset")]
internal static class TeleportPatches
{
	[HarmonyPostfix]
	private static void GetHoverOffsetPostfix(ref float __result)
	{
		try
		{
			if (VehicleModule.IsEnabled && !(ZNet.instance == null) && !ZNet.instance.IsDedicated() && !(Player.m_localPlayer == null))
			{
				__result += VehicleModule.DungeonInteractionDistanceBonus.Value;
			}
		}
		catch (Exception error)
		{
			VehicleModule.LogPortalFailure("dungeon interaction reach", error);
		}
	}
}
