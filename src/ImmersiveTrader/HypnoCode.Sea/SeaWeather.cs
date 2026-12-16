using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace HypnoCode.Sea;

internal static class SeaWeather
{
	[HarmonyPatch(typeof(EnvMan), "SetEnv")]
	internal static class Drawn
	{
		private static void Prefix(EnvMan __instance, ref EnvSetup env)
		{
			try
			{
				env = Mix(__instance, env);
			}
			catch (Exception ex)
			{
				SeaLog.Limited("sea.weather", "events: the storm's weather failed: " + ex.Message);
			}
		}
	}

	[HarmonyPatch(typeof(EnvMan), "GetCurrentEnvironment")]
	internal static class Felt
	{
		private static void Postfix(EnvMan __instance, ref EnvSetup __result)
		{
			try
			{
				__result = Mix(__instance, __result);
			}
			catch (Exception ex)
			{
				SeaLog.Limited("sea.weather", "events: the storm's weather failed: " + ex.Message);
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

	private static float share = -1f;

	private static int frame = -1;

	private static bool busy;

	private static EnvSetup Mix(EnvMan env, EnvSetup now)
	{
		float weather = SeaEventClient.Weather;
		if (busy || weather <= 0.002f || now == null || env == null || now == mixed || Blend == null)
		{
			return now;
		}
		if (now.m_name == "ThunderStorm")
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
			EnvSetup envSetup = ((Find != null) ? ((EnvSetup)Find.Invoke(env, new object[1] { "ThunderStorm" })) : null);
			if (envSetup == null)
			{
				return now;
			}
			if (mixed == null || now != from || Mathf.Abs(weather - share) > 0.01f || frame != Time.frameCount)
			{
				mixed = (EnvSetup)Blend.Invoke(env, new object[3] { now, envSetup, weather });
				if (weather < 0.5f)
				{
					mixed.m_name = now.m_name;
				}
				else
				{
					mixed.m_psystems = envSetup.m_psystems;
					mixed.m_psystemsOutsideOnly = envSetup.m_psystemsOutsideOnly;
					mixed.m_envObject = envSetup.m_envObject;
					mixed.m_isWet = envSetup.m_isWet;
				}
				from = now;
				share = weather;
				frame = Time.frameCount;
			}
			return mixed;
		}
		finally
		{
			busy = false;
		}
	}
}
