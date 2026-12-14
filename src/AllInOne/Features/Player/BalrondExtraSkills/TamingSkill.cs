using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using BalrondExtraSkills.Compatibility;
using HarmonyLib;
using UnityEngine;

namespace BalrondExtraSkills;

public sealed class TamingSkill : BaseSkill
{
	private sealed class ComponentCache
	{
		internal bool CharacterResolved;

		internal Character Character;

		internal bool ObservationInitialized;

		internal float LastTameness;

		internal bool LastTamed;
	}

	private struct TamingTimeState
	{
		internal bool CanAdjustProgress;

		internal float RemainingBefore;

		internal float TimeMultiplier;
	}

	[HarmonyPatch(typeof(Tameable), "TamingUpdate")]
	private static class Tameable_TamingUpdate_Patch
	{
		[HarmonyPrefix]
		private static void Prefix(Tameable __instance, ref TamingTimeState __state)
		{
			__state = default(TamingTimeState);
			if (__instance == null || MonsterMayhemTamingCompat.OwnsTamingRuntime)
			{
				return;
			}
			Player responsibleLocalPlayer = GetResponsibleLocalPlayer(__instance.transform.position);
			ObserveTamingProgress(__instance, responsibleLocalPlayer);
			if (IsTamed(__instance))
			{
				return;
			}
			ExtraSkillsConfig settings = BesRuntime.Settings;
			if (settings != null && settings.TamingEnabled.Value && !(responsibleLocalPlayer == null))
			{
				float tamingTimeMultiplier = TamingIntegrationApi.GetTamingTimeMultiplier(responsibleLocalPlayer);
				if (!Mathf.Approximately(tamingTimeMultiplier, 1f) && IsAuthoritativeOwner(__instance) && TryGetRemainingTime(__instance, out var remaining))
				{
					__state.CanAdjustProgress = true;
					__state.RemainingBefore = remaining;
					__state.TimeMultiplier = tamingTimeMultiplier;
				}
			}
		}

		[HarmonyPostfix]
		private static void Postfix(Tameable __instance, TamingTimeState __state)
		{
			if (!(__instance == null) && !MonsterMayhemTamingCompat.OwnsTamingRuntime)
			{
				ApplyObservedTamingSpeed(__instance, __state);
				ObserveTamingProgress(__instance, GetResponsibleLocalPlayer(__instance.transform.position));
			}
		}

		[HarmonyFinalizer]
		private static Exception Finalizer(Tameable __instance, TamingTimeState __state, Exception __exception)
		{
			return __exception;
		}
	}

	[HarmonyPatch(typeof(Procreation), "MakePregnant")]
	private static class Procreation_MakePregnant_Patch
	{
		[HarmonyPrefix]
		private static void Prefix(Procreation __instance, ref bool __state)
		{
			__state = __instance != null && __instance.IsPregnant();
		}

		[HarmonyPostfix]
		private static void Postfix(Procreation __instance, bool __state)
		{
			if (__instance == null || __state || !__instance.IsPregnant() || MonsterMayhemTamingCompat.OwnsTamingRuntime)
			{
				return;
			}
			Player responsibleLocalPlayer = GetResponsibleLocalPlayer(__instance.transform.position);
			if (!(responsibleLocalPlayer == null))
			{
				ExtraSkillsConfig settings = BesRuntime.Settings;
				if (settings != null && settings.TamingEnabled.Value)
				{
					TamingIntegrationApi.ReportBreeding(responsibleLocalPlayer);
				}
			}
		}
	}

	private static TamingSkill _instance;

	private static ConditionalWeakTable<Tameable, ComponentCache> Components = new ConditionalWeakTable<Tameable, ComponentCache>();

	private static readonly MethodInfo GetTamenessMethod = AccessTools.Method(typeof(Tameable), "GetTameness");

	private static readonly MethodInfo GetRemainingTimeMethod = AccessTools.Method(typeof(Tameable), "GetRemainingTime");

	private static readonly MethodInfo DecreaseRemainingTimeMethod = AccessTools.Method(typeof(Tameable), "DecreaseRemainingTime");

	public static TamingSkill Instance => _instance ?? (_instance = new TamingSkill());

	private TamingSkill()
		: base(15008, "tamingskill", "taming")
	{
	}

	internal static void ResetRuntimeState()
	{
		Components = new ConditionalWeakTable<Tameable, ComponentCache>();
	}

	private static ComponentCache GetComponents(Tameable tameable)
	{
		if (!Components.TryGetValue(tameable, out var value))
		{
			value = new ComponentCache();
			Components.Add(tameable, value);
		}
		return value;
	}

	private static Character GetCharacter(Tameable tameable)
	{
		if (tameable == null)
		{
			return null;
		}
		ComponentCache components = GetComponents(tameable);
		if (!components.CharacterResolved)
		{
			components.CharacterResolved = true;
			components.Character = tameable.GetComponent<Character>();
		}
		return components.Character;
	}

	private static Player GetResponsibleLocalPlayer(Vector3 position)
	{
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null || !BalrondSkillSystem.IsSkillEnabled(Instance.SkillType))
		{
			return null;
		}
		ExtraSkillsConfig settings = BesRuntime.Settings;
		float num = ((settings != null) ? Mathf.Max(1f, settings.TamingInfluenceRadius.Value) : 30f);
		if ((localPlayer.transform.position - position).sqrMagnitude > num * num)
		{
			return null;
		}
		try
		{
			Player closestPlayer = Player.GetClosestPlayer(position, num);
			if (closestPlayer != null && closestPlayer != localPlayer)
			{
				return null;
			}
		}
		catch
		{
		}
		return localPlayer;
	}

	private static bool IsTamed(Tameable tameable)
	{
		if (tameable == null)
		{
			return false;
		}
		Character character = GetCharacter(tameable);
		return character != null && character.IsTamed();
	}

	private static bool TryGetTameness(Tameable tameable, out float tameness)
	{
		tameness = 0f;
		if (tameable == null || GetTamenessMethod == null)
		{
			return false;
		}
		try
		{
			object obj = GetTamenessMethod.Invoke(tameable, null);
			if (obj == null)
			{
				return false;
			}
			tameness = Convert.ToSingle(obj);
			if (float.IsNaN(tameness) || float.IsInfinity(tameness))
			{
				return false;
			}
			if (tameness > 1.0001f && tameness <= 100f)
			{
				tameness *= 0.01f;
			}
			tameness = Mathf.Clamp01(tameness);
			return true;
		}
		catch
		{
			return false;
		}
	}

	private static void ObserveTamingProgress(Tameable tameable, Player responsiblePlayer)
	{
		if (tameable == null)
		{
			return;
		}
		ComponentCache components = GetComponents(tameable);
		bool flag = IsTamed(tameable);
		float tameness;
		bool flag2 = TryGetTameness(tameable, out tameness);
		if (!components.ObservationInitialized)
		{
			components.ObservationInitialized = true;
			components.LastTamed = flag;
			components.LastTameness = (flag2 ? tameness : (flag ? 1f : 0f));
			return;
		}
		float lastTameness = components.LastTameness;
		bool lastTamed = components.LastTamed;
		components.LastTamed = flag;
		if (flag2)
		{
			components.LastTameness = tameness;
		}
		else if (flag)
		{
			components.LastTameness = 1f;
		}
		if (responsiblePlayer == null)
		{
			return;
		}
		ExtraSkillsConfig settings = BesRuntime.Settings;
		if (settings == null || !settings.TamingEnabled.Value)
		{
			return;
		}
		if (flag2)
		{
			float num = Mathf.Clamp01(tameness - lastTameness);
			if (num > 0f)
			{
				TamingIntegrationApi.ReportProgress(responsiblePlayer, num);
			}
		}
		if (!lastTamed && flag)
		{
			TamingIntegrationApi.ReportCompletion(responsiblePlayer);
		}
	}

	private static bool TryGetRemainingTime(Tameable tameable, out float remaining)
	{
		remaining = 0f;
		if (tameable == null || GetRemainingTimeMethod == null)
		{
			return false;
		}
		try
		{
			object obj = GetRemainingTimeMethod.Invoke(tameable, null);
			if (obj == null)
			{
				return false;
			}
			remaining = Convert.ToSingle(obj);
			return !float.IsNaN(remaining) && !float.IsInfinity(remaining) && remaining >= 0f;
		}
		catch
		{
			return false;
		}
	}

	private static bool IsAuthoritativeOwner(Tameable tameable)
	{
		if (tameable == null)
		{
			return false;
		}
		try
		{
			ZNetView component = tameable.GetComponent<ZNetView>();
			return component != null && component.IsValid() && component.IsOwner();
		}
		catch
		{
			return false;
		}
	}

	private static void ApplyObservedTamingSpeed(Tameable tameable, TamingTimeState state)
	{
		if (tameable == null || !state.CanAdjustProgress || Mathf.Approximately(state.TimeMultiplier, 1f) || !IsAuthoritativeOwner(tameable) || IsTamed(tameable) || !TryGetRemainingTime(tameable, out var remaining))
		{
			return;
		}
		float num = state.RemainingBefore - remaining;
		if (num <= 0.0001f)
		{
			return;
		}
		float num2 = num / Mathf.Max(0.1f, state.TimeMultiplier);
		float num3 = num2 - num;
		if (num3 > 0.0001f && DecreaseRemainingTimeMethod != null)
		{
			try
			{
				DecreaseRemainingTimeMethod.Invoke(tameable, new object[1] { num3 });
				return;
			}
			catch
			{
				return;
			}
		}
		if (!(num3 < -0.0001f))
		{
			return;
		}
		try
		{
			ZNetView component = tameable.GetComponent<ZNetView>();
			ZDO zDO = ((component != null && component.IsValid()) ? component.GetZDO() : null);
			if (zDO != null)
			{
				float value = Mathf.Max(0f, state.RemainingBefore - num2);
				zDO.Set(ZDOVars.s_tameTimeLeft, value);
			}
		}
		catch
		{
		}
	}
}
