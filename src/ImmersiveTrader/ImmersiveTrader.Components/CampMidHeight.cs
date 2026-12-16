using System;
using System.Collections.Generic;
using HarmonyLib;
using ImmersiveTrader.Patches;
using UnityEngine;

namespace ImmersiveTrader.Components;

[HarmonyPatch(typeof(ZoneSystem), "SpawnLocation")]
internal static class CampMidHeight
{
	private const int Rings = 3;

	private const int Spokes = 12;

	private static readonly Dictionary<string, float> RadiusByCamp = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);

	internal static void Register(string camp, float radius)
	{
		RadiusByCamp[camp] = radius;
	}

	internal static float Level(Vector3 centre, float radius, float water, float lowest, float highest)
	{
		WorldGenerator instance = WorldGenerator.instance;
		float num = Mathf.Max(instance.GetHeight(centre.x, centre.z), water);
		float num2 = num;
		for (int i = 1; i <= 3; i++)
		{
			for (int j = 0; j < 12; j++)
			{
				double num3 = ((double)j + (double)i * 0.5) * Math.PI * 2.0 / 12.0;
				float num4 = radius * (float)i / 3f;
				float b = Mathf.Max(instance.GetHeight(centre.x + (float)Math.Cos(num3) * num4, centre.z + (float)Math.Sin(num3) * num4), water);
				num = Mathf.Min(num, b);
				num2 = Mathf.Max(num2, b);
			}
		}
		return Mathf.Clamp((num + num2) * 0.5f, water + lowest, water + highest);
	}

	private static void Prefix(ZoneSystem __instance, ZoneSystem.ZoneLocation location, ref Vector3 pos, ZoneSystem.SpawnMode mode)
	{
		if (mode != ZoneSystem.SpawnMode.Client && location != null && !location.m_snapToWater && WorldGenerator.instance != null && RadiusByCamp.TryGetValue(TraderCampSpacingPatch.NameOf(location), out var value))
		{
			float y = pos.y;
			pos.y = Level(pos, value, __instance.m_waterLevel, location.m_minAltitude, location.m_maxAltitude);
			Plugin.Log.LogInfo($"Camps: {location.m_prefabName} stands at the middle height of its ground: {pos.y - __instance.m_waterLevel:0.0} m over the water (its middle point: {y - __instance.m_waterLevel:0.0} m).");
		}
	}
}
