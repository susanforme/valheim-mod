// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

internal static class Weather
{
	internal static EnvSetup VanillaPick;

	internal static bool Enabled
	{
		get
		{
			if (AllInOnePlugin.WeatherEnabled != null)
			{
				return AllInOnePlugin.WeatherEnabled.Value;
			}
			return false;
		}
	}

	internal static float Bias
	{
		get
		{
			if (AllInOnePlugin.WeatherIntensity == null)
			{
				return 0f;
			}
			return Mathf.Clamp((AllInOnePlugin.WeatherIntensity.Value - 50f) / 50f, -1f, 1f);
		}
	}

	private static float Harshness(EnvSetup env)
	{
		if (env == null)
		{
			return 0f;
		}
		float num = 0f;
		if (env.m_isWet)
		{
			num += 1f;
		}
		num += Mathf.Clamp01(env.m_windMax) * 0.6f;
		num += Mathf.Clamp01(env.m_fogDensityDay * 20f) * 0.4f;
		num += (1f - Mathf.Clamp01(env.m_lightIntensityDay)) * 0.3f;
		if (env.m_alwaysDark)
		{
			num += 0.5f;
		}
		return num;
	}

	private static bool Skipped(EnvEntry e)
	{
		if (e != null && !e.m_ashlandsOverride)
		{
			return e.m_deepnorthOverride;
		}
		return true;
	}

	private static EnvSetup Pick(List<EnvEntry> list, float[] weights, float u)
	{
		float num = 0f;
		for (int i = 0; i < list.Count; i++)
		{
			num += weights[i];
		}
		if (num <= 0f)
		{
			return null;
		}
		float num2 = u * num;
		float num3 = 0f;
		for (int j = 0; j < list.Count; j++)
		{
			if (!(weights[j] <= 0f))
			{
				num3 += weights[j];
				if (num3 >= num2)
				{
					return list[j].m_env;
				}
			}
		}
		for (int num4 = list.Count - 1; num4 >= 0; num4--)
		{
			if (weights[num4] > 0f)
			{
				return list[num4].m_env;
			}
		}
		return null;
	}

	internal static bool TrySelect(List<EnvEntry> list, out EnvSetup result)
	{
		result = null;
		VanillaPick = null;
		if (!Enabled || list == null || list.Count == 0)
		{
			return false;
		}
		float bias = Bias;
		int count = list.Count;
		float[] array = new float[count];
		float[] array2 = new float[count];
		float num = float.MaxValue;
		float num2 = float.MinValue;
		for (int i = 0; i < count; i++)
		{
			if (Skipped(list[i]) || list[i].m_env == null)
			{
				continue;
			}
			array[i] = Mathf.Max(0f, list[i].m_weight);
			array2[i] = Harshness(list[i].m_env);
			if (!(array[i] <= 0f))
			{
				if (array2[i] < num)
				{
					num = array2[i];
				}
				if (array2[i] > num2)
				{
					num2 = array2[i];
				}
			}
		}
		if (num == float.MaxValue)
		{
			return false;
		}
		float value = UnityEngine.Random.value;
		VanillaPick = Pick(list, array, value);
		if (Mathf.Abs(bias) < 0.001f || num2 - num < 0.0001f)
		{
			result = VanillaPick;
			return result != null;
		}
		float[] array3 = new float[count];
		if (Mathf.Abs(bias) >= 0.999f)
		{
			float num3 = ((bias < 0f) ? num : num2);
			for (int j = 0; j < count; j++)
			{
				if (!(array[j] <= 0f) && Mathf.Abs(array2[j] - num3) < 0.0001f)
				{
					array3[j] = array[j];
				}
			}
		}
		else
		{
			float num4 = 1.5f * bias / (1f - Mathf.Abs(bias));
			for (int k = 0; k < count; k++)
			{
				if (!(array[k] <= 0f))
				{
					float num5 = (array2[k] - num) / (num2 - num);
					array3[k] = array[k] * Mathf.Exp(num4 * (num5 - 0.5f));
				}
			}
		}
		result = Pick(list, array3, value);
		return result != null;
	}

	internal static float RestoreWind(EnvMan env, float intensity)
	{
		if (!Enabled)
		{
			return intensity;
		}
		if (AllInOnePlugin.KeepSailWind == null || !AllInOnePlugin.KeepSailWind.Value)
		{
			return intensity;
		}
		if (VanillaPick == null || env == null)
		{
			return intensity;
		}
		EnvSetup currentEnvironment = env.GetCurrentEnvironment();
		if (currentEnvironment == null)
		{
			return intensity;
		}
		if (currentEnvironment == VanillaPick)
		{
			return intensity;
		}
		float num = currentEnvironment.m_windMax - currentEnvironment.m_windMin;
		float t = ((num > 0.0001f) ? Mathf.Clamp01((intensity - currentEnvironment.m_windMin) / num) : 0.5f);
		return Mathf.Lerp(VanillaPick.m_windMin, VanillaPick.m_windMax, t);
	}
}

[HarmonyPatch(typeof(EnvMan), "SelectWeightedEnvironment")]
internal static class Patch_EnvMan_SelectWeightedEnvironment
{
	private static bool Prefix(List<EnvEntry> environments, ref EnvSetup __result)
	{
		if (!Weather.TrySelect(environments, out var result))
		{
			return true;
		}
		__result = result;
		return false;
	}
}

[HarmonyPatch(typeof(EnvMan), "SetEnv")]
internal static class Patch_EnvMan_SetEnv_Fog
{
	private static void Postfix(EnvMan __instance)
	{
		if (AllInOnePlugin.FogDensity != null)
		{
			float num = Mathf.Clamp(AllInOnePlugin.FogDensity.Value, 0f, 200f);
			FogParticles.Apply(__instance, Mathf.Min(1f, num / 100f));
			if (!(Mathf.Abs(num - 100f) < 0.01f))
			{
				RenderSettings.fogDensity *= num / 100f;
			}
		}
	}
}

internal static class FogParticles
{
	private sealed class Original
	{
		internal ParticleSystem System;

		internal int MaxParticles;

		internal float Rate;
	}

	private static readonly string[] Paths = new string[5] { "FollowPlayer/Mist", "FollowPlayer/GroundMist", "FollowPlayer/FogClouds", "OceanMist", "Distant_fog_planes" };

	private static readonly List<Original> Systems = new List<Original>();

	private static EnvMan _owner;

	private static float _applied = -1f;

	internal static void Apply(EnvMan env, float scale)
	{
		if (env == null)
		{
			return;
		}
		if ((object)env != _owner)
		{
			_owner = env;
			_applied = -1f;
			Collect(env);
		}
		if (Mathf.Abs(scale - _applied) < 0.001f)
		{
			return;
		}
		_applied = scale;
		for (int i = 0; i < Systems.Count; i++)
		{
			Original original = Systems[i];
			if (!(original.System == null))
			{
				ParticleSystem.MainModule main = original.System.main;
				main.maxParticles = Mathf.RoundToInt((float)original.MaxParticles * scale);
				ParticleSystem.EmissionModule emission = original.System.emission;
				emission.rateOverTimeMultiplier = original.Rate * scale;
				if (scale <= 0f)
				{
					original.System.Clear();
				}
			}
		}
	}

	private static void Collect(EnvMan env)
	{
		Systems.Clear();
		for (int i = 0; i < Paths.Length; i++)
		{
			Transform transform = env.transform.Find(Paths[i]);
			if (!(transform == null))
			{
				ParticleSystem[] componentsInChildren = transform.GetComponentsInChildren<ParticleSystem>(includeInactive: true);
				for (int j = 0; j < componentsInChildren.Length; j++)
				{
					Systems.Add(new Original
					{
						System = componentsInChildren[j],
						MaxParticles = componentsInChildren[j].main.maxParticles,
						Rate = componentsInChildren[j].emission.rateOverTimeMultiplier
					});
				}
			}
		}
	}
}

[HarmonyPatch(typeof(EnvMan), "SetTargetWind")]
internal static class Patch_EnvMan_SetTargetWind
{
	private static void Prefix(EnvMan __instance, ref float intensity)
	{
		if (!__instance.m_debugWind)
		{
			intensity = Weather.RestoreWind(__instance, intensity);
		}
	}
}
