using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace DreadRifts.Runtime;

internal static class BiomeTerrain
{
	private static readonly MethodInfo poke = AccessTools.Method(typeof(ZoneSystem), "PokeLocalZone");
	private static readonly Heightmap.Biome[] biomes = new Heightmap.Biome[8]
	{
		Heightmap.Biome.Meadows,
		Heightmap.Biome.BlackForest,
		Heightmap.Biome.Swamp,
		Heightmap.Biome.Mountain,
		Heightmap.Biome.Plains,
		Heightmap.Biome.Mistlands,
		Heightmap.Biome.AshLands,
		Heightmap.Biome.DeepNorth
	};
	public static Heightmap.Biome StageBiome(int stage)
	{
		if (stage < 0 || stage >= biomes.Length)
		{
			throw new ArgumentOutOfRangeException("stage");
		}
		return biomes[stage];
	}

	public static bool Finite(Vector3 point)
	{
		if (!float.IsNaN(point.x) && !float.IsNaN(point.y) && !float.IsNaN(point.z) && !float.IsInfinity(point.x) && !float.IsInfinity(point.y))
		{
			return !float.IsInfinity(point.z);
		}
		return false;
	}

	public static bool Prepare(Vector3 origin, float radius = 40f)
	{
		if (!ZoneSystem.instance || HeightmapBuilder.instance == null)
		{
			return false;
		}
		Vector2s zone = ZoneSystem.GetZone(origin - new Vector3(radius, 0f, radius));
		Vector2s zone2 = ZoneSystem.GetZone(origin + new Vector3(radius, 0f, radius));
		bool flag = true;
		for (int i = zone.x; i <= zone2.x; i++)
		{
			for (int j = zone.y; j <= zone2.y; j++)
			{
				Vector2s vector2s = new Vector2s(i, j);
				poke.Invoke(ZoneSystem.instance, new object[1] { vector2s });
				flag &= ZoneSystem.instance.IsZoneLoaded(vector2s);
			}
		}
		if (flag)
		{
			return !Heightmap.HaveQueuedRebuild(origin, radius);
		}
		return false;
	}

	public static bool TryFloor(Vector3 point, out Vector3 floor, bool checkObstacles = true)
	{
		floor = Vector3.zero;
		Heightmap heightmap = Heightmap.FindHeightmap(point);
		if (!heightmap || !ZoneSystem.instance.IsZoneLoaded(point) || !heightmap.GetWorldHeight(point, out var height))
		{
			return false;
		}
		if (!Physics.Raycast(new Vector3(point.x, height + 3f, point.z), Vector3.down, out var hitInfo, 6f, LayerMask.GetMask("terrain"), QueryTriggerInteraction.Ignore) || hitInfo.normal.y < 0.88f)
		{
			return false;
		}
		if (hitInfo.point.y <= ZoneSystem.instance.m_waterLevel + 0.5f || heightmap.IsLava(hitInfo.point))
		{
			return false;
		}
		if (checkObstacles && Physics.OverlapCapsule(hitInfo.point + Vector3.up * 0.5f, hitInfo.point + Vector3.up * 2.1f, 0.4f, -1, QueryTriggerInteraction.Ignore).Any((Collider c) => (bool)c && !c.GetComponentInParent<Character>() && !c.GetComponentInParent<ItemDrop>()))
		{
			return false;
		}
		floor = hitInfo.point;
		return true;
	}

	public static List<Vector3> FloorSamples(Vector3 origin, float radius, float spacing)
	{
		List<Vector3> list = new List<Vector3>();
		for (float num = 0f - radius; num <= radius; num += spacing)
		{
			for (float num2 = 0f - radius; num2 <= radius; num2 += spacing)
			{
				if (num * num + num2 * num2 <= radius * radius && TryFloor(origin + new Vector3(num, 0f, num2), out var floor))
				{
					list.Add(floor);
				}
			}
		}
		return list;
	}

	public static bool SuitableGeneratedGround(Vector3 origin, int stage, out float averageHeight, out string reason, out float range)
	{
		if (stage == 6)
		{
			return SuitableAshlandsGround(origin, out averageHeight, out reason, out range);
		}
		averageHeight = 0f;
		reason = "";
		range = float.PositiveInfinity;
		Heightmap.Biome biome = StageBiome(stage);
		float num = float.MaxValue;
		float num2 = float.MinValue;
		for (float num3 = -36f; num3 <= 36f; num3 += 4f)
		{
			for (float num4 = -36f; num4 <= 36f; num4 += 4f)
			{
				if (!(num3 * num3 + num4 * num4 > 1296f))
				{
					Vector3 point = origin + new Vector3(num3, 0f, num4);
					if (WorldGenerator.instance.GetBiome(point) != biome)
					{
						reason = "biome_edge";
						return false;
					}
					float height = WorldGenerator.instance.GetHeight(point.x, point.z, out var mask);
					if (stage == 6 && mask.a > 0.45f)
					{
						reason = "lava";
						return false;
					}
					if (float.IsNaN(height) || float.IsInfinity(height) || height <= ZoneSystem.instance.m_waterLevel - ((stage == 2) ? 5f : (-1f)))
					{
						reason = "water";
						return false;
					}
					num = Mathf.Min(num, height);
					num2 = Mathf.Max(num2, height);
				}
			}
		}
		range = num2 - num;
		averageHeight = Math.Max(ZoneSystem.instance.m_waterLevel + 1.5f, (num2 + num) * 0.5f);
		if (Math.Max(num2 - averageHeight, averageHeight - num) > 7.5f)
		{
			reason = "slope";
			return false;
		}
		return true;
	}

	private static bool SuitableAshlandsGround(Vector3 origin, out float height, out string reason, out float range)
	{
		height = 0f;
		range = float.PositiveInfinity;
		reason = "";
		float waterLevel = ZoneSystem.instance.m_waterLevel;
		float height2 = WorldGenerator.instance.GetHeight(origin.x, origin.z);
		if (float.IsNaN(height2) || float.IsInfinity(height2) || height2 <= waterLevel + 1f)
		{
			reason = "water_centre";
			return false;
		}
		float num = height2;
		float num2 = height2;
		for (float num3 = -40f; num3 <= 40f; num3 += 4f)
		{
			for (float num4 = -40f; num4 <= 40f; num4 += 4f)
			{
				if (!(num3 * num3 + num4 * num4 > 1600f))
				{
					Vector3 point = origin + new Vector3(num3, 0f, num4);
					if (WorldGenerator.instance.GetBiome(point) != Heightmap.Biome.AshLands)
					{
						reason = "biome_edge";
						return false;
					}
					float height3 = WorldGenerator.instance.GetHeight(point.x, point.z);
					if (float.IsNaN(height3) || float.IsInfinity(height3) || height3 < waterLevel - 20f)
					{
						reason = "deep_water";
						return false;
					}
					num = Mathf.Min(num, height3);
					num2 = Mathf.Max(num2, height3);
				}
			}
		}
		range = num2 - num;
		height = Mathf.Max(waterLevel + 3f, (num + num2) * 0.5f);
		return true;
	}
}
