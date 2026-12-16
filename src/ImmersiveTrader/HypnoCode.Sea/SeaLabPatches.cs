using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace HypnoCode.Sea;

internal static class SeaLabPatches
{
	[HarmonyPatch(typeof(WorldGenerator), "Initialize")]
	internal static class Init
	{
		private static void Postfix()
		{
			LabWorld.Detect();
		}
	}

	[HarmonyPatch(typeof(WorldGenerator), "GetBiome", new Type[]
	{
		typeof(float),
		typeof(float),
		typeof(float),
		typeof(bool)
	})]
	internal static class Biome
	{
		[HarmonyPriority(800)]
		private static void Postfix(float wx, float wy, ref Heightmap.Biome __result)
		{
			if (LabWorld.On)
			{
				__result = ((LabWorld.Land(wx, wy) > 0.02f) ? Heightmap.Biome.Meadows : Heightmap.Biome.Ocean);
			}
		}
	}

	[HarmonyPatch(typeof(WorldGenerator), "GetBiomeHeight")]
	internal static class BiomeHeight
	{
		[HarmonyPriority(800)]
		private static void Postfix(float wx, float wy, ref float __result, ref Color mask)
		{
			if (LabWorld.On)
			{
				float num = LabWorld.Land(wx, wy);
				__result = 5f + 31f * num;
				if (num > 0.02f)
				{
					mask = new Color(1f, 0f, 0f, 0f);
				}
			}
		}
	}

	[HarmonyPatch(typeof(ZoneSystem), "GenerateLocations")]
	internal static class NoLocations
	{
		private static bool Prefix(ZoneSystem __instance)
		{
			if (!LabWorld.On)
			{
				return true;
			}
			MethodInfo methodInfo = AccessTools.PropertySetter(typeof(ZoneSystem), "LocationsGenerated");
			if (methodInfo == null)
			{
				return true;
			}
			methodInfo.Invoke(__instance, new object[1] { true });
			SeaLog.Info("lab world: no locations are generated.");
			return false;
		}
	}

	[HarmonyPatch(typeof(ZoneSystem), "GetLocationIcon")]
	internal static class StartPoint
	{
		private static void Postfix(string name, ref bool __result, ref Vector3 pos)
		{
			if (!__result && LabWorld.On && !(name != "StartTemple"))
			{
				pos = new Vector3(0f, 36f, 0f);
				__result = true;
			}
		}
	}

	[HarmonyPatch(typeof(ZoneSystem), "PlaceVegetation")]
	internal static class NoVegetation
	{
		private static bool Prefix()
		{
			return !LabWorld.On;
		}
	}

	[HarmonyPatch(typeof(ClutterSystem), "LateUpdate")]
	internal static class NoGrass
	{
		private static bool Prefix()
		{
			return !LabWorld.On;
		}
	}

	[HarmonyPatch(typeof(SpawnSystem), "UpdateSpawnList")]
	internal static class NoCreatures
	{
		private static bool Prefix()
		{
			return !LabWorld.On;
		}
	}
}
