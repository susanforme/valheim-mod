using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace HypnoCode.ItIsle;

internal static class LevSea
{
	[HarmonyPatch(typeof(WaterVolume), "Start")]
	internal static class NewWater
	{
		private static void Postfix(WaterVolume __instance)
		{
			Shallow(__instance);
		}
	}

	[HarmonyPatch(typeof(EnvMan), "GetBiome")]
	internal static class Weather
	{
		private static void Postfix(ref BiomeSector __result)
		{
			Camera mainCamera = Utils.GetMainCamera();
			if (!(mainCamera == null) && LevCastle.All.Count != 0)
			{
				BiomeSector biomeSector = At(mainCamera.transform.position);
				if (biomeSector != null)
				{
					__result = biomeSector;
				}
			}
		}
	}

	[HarmonyPatch(typeof(Player), "UpdateBiome")]
	internal static class Where
	{
		private static readonly FieldInfo Current = AccessTools.Field(typeof(Player), "m_currentBiome");

		private static readonly FieldInfo Data = AccessTools.Field(typeof(Player), "m_currentBiomeData");

		private static readonly MethodInfo Known = AccessTools.Method(typeof(Player), "AddKnownBiome");

		private static bool Prefix(Player __instance)
		{
			if (LevCastle.All.Count == 0 || __instance != Player.m_localPlayer || Player.m_localPlayer.InIntro() || MessageHud.instance == null)
			{
				return true;
			}
			BiomeSector biomeSector = At(__instance.transform.position);
			if (biomeSector == null)
			{
				return true;
			}
			if (Data.GetValue(__instance) != biomeSector)
			{
				Current.SetValue(__instance, biomeSector.Biome);
				Data.SetValue(__instance, biomeSector);
				Known.Invoke(__instance, new object[1] { biomeSector });
			}
			return false;
		}
	}

	internal const string Name = "Pirate Den";

	private const float BiomeReach = 30f;

	private const float Calm = 15f;

	private const float Grading = 60f;

	private static readonly Dictionary<Heightmap.Biome, BiomeSector> sectors = new Dictionary<Heightmap.Biome, BiomeSector>();

	private static readonly FieldInfo Depths = AccessTools.Field(typeof(WaterVolume), "m_normalizedDepth");

	private static readonly FieldInfo OneDepth = AccessTools.Field(typeof(WaterVolume), "m_oneDepth");

	private static readonly MethodInfo Detect = AccessTools.Method(typeof(WaterVolume), "DetectWaterDepth");

	private static readonly MethodInfo Material = AccessTools.Method(typeof(WaterVolume), "SetupMaterial");

	private static readonly HashSet<WaterVolume> shallowed = new HashSet<WaterVolume>();

	private static BiomeSector Make(Heightmap.Biome biome)
	{
		return new BiomeSector(null, biome)
		{
			AltBiomes =
			{
				new AltBiome
				{
					m_name = "PirateDen",
					m_biome = biome,
					m_nameOverride = "Pirate Den"
				}
			}
		};
	}

	private static BiomeSector At(Vector3 point)
	{
		foreach (LevCastle item in LevCastle.All)
		{
			if (!(item == null) && !(item.Island == null) && item.Island.Shape != null && !(Offshore(item, point) > 30f))
			{
				if (!sectors.TryGetValue(item.Land, out var value))
				{
					value = (sectors[item.Land] = Make(item.Land));
				}
				return value;
			}
		}
		return null;
	}

	private static float Offshore(LevCastle castle, Vector3 point)
	{
		Vector3 vector = castle.Island.Local(point);
		if (!(castle.Island.Shape is LevCastleShape levCastleShape))
		{
			return 1000f;
		}
		if (Mathf.Abs(vector.x) < (float)(levCastleShape.Half - 4) && Mathf.Abs(vector.z) < (float)(levCastleShape.Half - 4))
		{
			return 0f - levCastleShape.Inland(vector.x, vector.z);
		}
		return new Vector2(vector.x, vector.z).magnitude - (55f + castle.Far);
	}

	internal static void IslandsChanged()
	{
		shallowed.RemoveWhere((WaterVolume v) => v == null);
		foreach (WaterVolume instance in WaterVolume.Instances)
		{
			Shallow(instance);
		}
	}

	private static void Shallow(WaterVolume water)
	{
		if (water == null || water.m_heightmap == null || water.m_forceDepth >= 0f)
		{
			return;
		}
		bool flag = false;
		foreach (LevCastle item in LevCastle.All)
		{
			if (item != null && item.Island != null && item.Island.Shape != null && Vector3.Distance(Flat(water.transform.position), Flat(item.transform.position)) < 260f)
			{
				flag = true;
				break;
			}
		}
		if (!flag && !shallowed.Contains(water))
		{
			return;
		}
		OneDepth.SetValue(water, -1f);
		Detect.Invoke(water, null);
		bool flag2 = false;
		float[] array = (float[])Depths.GetValue(water);
		Vector2[] array2 = new Vector2[4]
		{
			new Vector2(-32f, 32f),
			new Vector2(32f, 32f),
			new Vector2(32f, -32f),
			new Vector2(-32f, -32f)
		};
		for (int i = 0; i < 4; i++)
		{
			Vector3 point = water.transform.position + new Vector3(array2[i].x, 0f, array2[i].y);
			foreach (LevCastle item2 in LevCastle.All)
			{
				if (!(item2 == null) && !(item2.Island == null) && item2.Island.Shape != null)
				{
					float num = Mathf.Clamp01((Offshore(item2, point) - 15f) / 60f);
					if (num < 1f)
					{
						array[i] *= num;
						flag2 = true;
					}
				}
			}
		}
		if (flag2)
		{
			bool flag3 = array[0].Equals(array[1]) && array[0].Equals(array[2]) && array[0].Equals(array[3]);
			OneDepth.SetValue(water, flag3 ? array[0] : (-1f));
			shallowed.Add(water);
		}
		else
		{
			shallowed.Remove(water);
		}
		Material.Invoke(water, null);
	}

	private static Vector3 Flat(Vector3 p)
	{
		p.y = 0f;
		return p;
	}

	internal static void Forget()
	{
		shallowed.Clear();
	}
}
