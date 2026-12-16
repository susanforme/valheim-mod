using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace ImmersiveTrader.Quests;

internal static class QuestSnowStorm
{
	[HarmonyPatch(typeof(EnvMan), "SetEnv")]
	internal static class Drawn
	{
		[HarmonyPriority(200)]
		private static void Prefix(EnvMan __instance, ref EnvSetup env)
		{
			try
			{
				env = Mix(__instance, env);
			}
			catch (Exception ex)
			{
				ImmersiveTrader.Plugin.Log.LogWarning("Quest snow storm: " + ex.Message);
			}
		}
	}

	[HarmonyPatch(typeof(EnvMan), "GetCurrentEnvironment")]
	internal static class Felt
	{
		[HarmonyPriority(200)]
		private static void Postfix(EnvMan __instance, ref EnvSetup __result)
		{
			try
			{
				__result = Mix(__instance, __result);
			}
			catch (Exception ex)
			{
				ImmersiveTrader.Plugin.Log.LogWarning("Quest snow storm: " + ex.Message);
			}
		}
	}

	private static readonly MethodInfo Blend = AccessTools.Method(typeof(EnvMan), "InterpolateEnvironment", new Type[3]
	{
		typeof(EnvSetup),
		typeof(EnvSetup),
		typeof(float)
	});

	private static readonly MethodInfo Find = AccessTools.Method(typeof(EnvMan), "GetEnv", new Type[1] { typeof(string) });

	private static EnvSetup from;

	private static EnvSetup mixed;

	private static int frame = -1;

	private static bool busy;

	private static bool told;

	private static EnvSetup Mix(EnvMan env, EnvSetup now)
	{
		float snow = QuestHideout.Snow;
		if (busy || snow <= 0.002f || now == null || env == null || now == mixed || Blend == null || Find == null)
		{
			return now;
		}
		if (now == from && frame == Time.frameCount)
		{
			return mixed;
		}
		busy = true;
		try
		{
			EnvSetup envSetup = (EnvSetup)Find.Invoke(env, new object[1] { "SnowStorm" });
			if (envSetup == null)
			{
				return now;
			}
			EnvSetup envSetup2 = (EnvSetup)Find.Invoke(env, new object[1] { "ThunderStorm" });
			EnvSetup envSetup3 = (EnvSetup)Blend.Invoke(env, new object[3] { now, envSetup, snow });
			if (snow < 0.5f)
			{
				envSetup3.m_name = now.m_name;
			}
			else
			{
				envSetup3.m_psystems = envSetup.m_psystems;
				envSetup3.m_psystemsOutsideOnly = envSetup.m_psystemsOutsideOnly;
				ref GameObject envObject = ref envSetup3.m_envObject;
				GameObject gameObject;
				if (envSetup.m_envObject != null)
				{
					gameObject = envSetup.m_envObject;
				}
				else
				{
					gameObject = ((envSetup2 != null) ? envSetup2.m_envObject : now.m_envObject);
				}
				envObject = gameObject;
				envSetup3.m_isWet = envSetup.m_isWet;
				envSetup3.m_isFreezing = envSetup.m_isFreezing;
				envSetup3.m_isFreezingAtNight = envSetup.m_isFreezingAtNight;
				envSetup3.m_isCold = envSetup.m_isCold;
				envSetup3.m_isColdAtNight = envSetup.m_isColdAtNight;
				if (!told)
				{
					told = true;
					ImmersiveTrader.Plugin.Log.Check("Quest hrothgar_04_firewood: the Mountains' snow storm is over the hideout (thunder with it: " + ((envSetup.m_envObject == null && envSetup2 != null && envSetup2.m_envObject != null) ? "yes" : "no") + ").");
				}
			}
			from = now;
			mixed = envSetup3;
			frame = Time.frameCount;
			return mixed;
		}
		finally
		{
			busy = false;
		}
	}
}
