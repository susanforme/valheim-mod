using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace HypnoCode.Sea;

internal static class SeaTerrain
{
	private static volatile TerrainSite[] table = new TerrainSite[0];

	[ThreadStatic]
	private static bool bypass;

	private const float ShelfReach = 60f;

	private const float BiomeReach = 14f;

	private const float SectorReach = 78f;

	private static bool blocked;

	private const string RegeneratedKey = "td_sea_terrain_2";

	internal static TerrainSite[] Table => table;

	internal static bool Active
	{
		get
		{
			if (table.Length != 0)
			{
				return !bypass;
			}
			return false;
		}
	}

	internal static bool Bypass
	{
		get
		{
			return bypass;
		}
		set
		{
			bypass = value;
		}
	}

	internal static float BiomeDistance => 14f;

	internal static float SectorDistance => 78f;

	internal static bool Has(int index)
	{
		TerrainSite[] array = table;
		for (int i = 0; i < array.Length; i++)
		{
			if (array[i].Index == index)
			{
				return true;
			}
		}
		return false;
	}

	internal static Land LandOf(int index)
	{
		TerrainSite[] array = table;
		foreach (TerrainSite terrainSite in array)
		{
			if (terrainSite.Index == index)
			{
				return terrainSite.Land;
			}
		}
		return null;
	}

	internal static void Clear()
	{
		table = new TerrainSite[0];
		blocked = false;
	}

	internal static void BlockRocks()
	{
		ZoneSystem instance = ZoneSystem.instance;
		if (blocked || instance == null || instance.m_vegetation == null || instance.m_vegetation.Count == 0)
		{
			return;
		}
		List<string> list = new List<string>();
		foreach (ZoneSystem.ZoneVegetation item in instance.m_vegetation)
		{
			if (item.m_prefab != null && item.m_prefab.name.IndexOf("rock", StringComparison.OrdinalIgnoreCase) >= 0)
			{
				list.Add(item.m_name);
			}
		}
		TerrainSite[] array = table;
		foreach (TerrainSite terrainSite in array)
		{
			if (terrainSite.Sector == null)
			{
				continue;
			}
			foreach (AltBiome altBiome in terrainSite.Sector.AltBiomes)
			{
				altBiome.m_blockVegetationNames = list;
			}
		}
		blocked = true;
		SeaLog.Info("terrain: the islands' biomes forbid " + list.Count + " kind(s) of rock.");
	}

	private static BiomeSector MakeSector(string name, Heightmap.Biome biome)
	{
		return new BiomeSector(null, biome)
		{
			AltBiomes =
			{
				new AltBiome
				{
					m_name = name.Replace(" ", ""),
					m_biome = biome,
					m_nameOverride = name
				}
			}
		};
	}

	internal static bool NearIsland(Vector3 p, float extra)
	{
		TerrainSite site;
		float lx;
		float lz;
		return InBiome(p.x, p.z, extra, out site, out lx, out lz);
	}

	internal static void Rebuild()
	{
		table = new TerrainSite[0];
		if (!SeaSettings.RealTerrain || !SeaSettings.Islands || WorldGenerator.instance == null || WorldGenerator.instance.m_world == null || WorldGenerator.instance.m_world.m_menu)
		{
			return;
		}
		bypass = true;
		try
		{
			List<TerrainSite> list = new List<TerrainSite>();
			foreach (SeaSite island in SeaWorld.Islands)
			{
				if (island.Found)
				{
					Land land = IslandPlans.TerrainLand(island.Kind, island.Index);
					if (land != null)
					{
						float f = island.Yaw * (MathF.PI / 180f);
						list.Add(new TerrainSite
						{
							Index = island.Index,
							Kind = island.Kind,
							X = island.Pos.x,
							Z = island.Pos.z,
							Cos = Mathf.Cos(f),
							Sin = Mathf.Sin(f),
							Reach = land.Yard.Reach,
							WaterY = 30f,
							Land = land,
							Biome = IslandPlans.HeightBiome(IslandPlans.StyleFor(island.Kind, island.Index)),
							Sector = MakeSector(IslandPlans.BiomeName(island.Kind), IslandPlans.HeightBiome(IslandPlans.StyleFor(island.Kind, island.Index)))
						});
					}
				}
			}
			table = list.ToArray();
			SeaLog.Info("terrain: " + table.Length + " island(s) are real ground of this world.");
		}
		catch (Exception ex)
		{
			SeaLog.Error("terrain: the islands' ground could not be set up: " + ex);
			table = new TerrainSite[0];
		}
		finally
		{
			bypass = false;
		}
	}

	internal static bool Locate(TerrainSite s, float wx, float wz, out float lx, out float lz)
	{
		float num = wx - s.X;
		float num2 = wz - s.Z;
		lx = 0f;
		lz = 0f;
		if (num * num + num2 * num2 > s.Reach * s.Reach)
		{
			return false;
		}
		lx = num * s.Cos - num2 * s.Sin;
		lz = num * s.Sin + num2 * s.Cos;
		return true;
	}

	private static float Smooth(float u)
	{
		u = ((u < 0f) ? 0f : ((u > 1f) ? 1f : u));
		return u * u * (3f - 2f * u);
	}

	internal static void Height(float wx, float wz, ref float height, ref Color mask)
	{
		TerrainSite[] array = table;
		foreach (TerrainSite terrainSite in array)
		{
			if (!Locate(terrainSite, wx, wz, out var lx, out var lz))
			{
				continue;
			}
			float num = terrainSite.Land.ShoreDistance(lx, lz);
			if (num > 60f)
			{
				continue;
			}
			float num2 = terrainSite.WaterY + terrainSite.Land.Height(lx, lz);
			if (!(num > 0f) || !(num2 < height))
			{
				float num3 = ((num <= 10f) ? 1f : (1f - Smooth((num - 10f) / 50f)));
				height += (num2 - height) * num3;
				YardShape yard = terrainSite.Land.Yard;
				if (num <= 0f && terrainSite.Land.PavedWeight(lx, lz) > 0.4f)
				{
					mask = new Color(0f, 0f, 1f, 1f);
				}
				if (yard.BareX > 0f && lx > 0f - yard.BareX && lx < yard.BareX && lz > yard.BareZ0 && lz < yard.BareZ1)
				{
					mask = new Color(1f, 0f, 0f, 0f);
				}
			}
			break;
		}
	}

	internal static bool InBiome(float wx, float wz, float reach, out TerrainSite site, out float lx, out float lz)
	{
		TerrainSite[] array = table;
		foreach (TerrainSite terrainSite in array)
		{
			if (Locate(terrainSite, wx, wz, out lx, out lz) && terrainSite.Land.ShoreDistance(lx, lz) <= reach)
			{
				site = terrainSite;
				return true;
			}
		}
		site = null;
		lx = 0f;
		lz = 0f;
		return false;
	}

	internal static void RegenerateZones()
	{
		ZoneSystem instance = ZoneSystem.instance;
		if (instance == null || !Active || ZNet.instance == null || !ZNet.instance.IsServer() || ZNetScene.instance == null || instance.GetGlobalKey("td_sea_terrain_2"))
		{
			return;
		}
		FieldInfo fieldInfo = AccessTools.Field(typeof(ZoneSystem), "m_generatedZones");
		HashSet<Vector2s> hashSet = ((fieldInfo != null) ? (fieldInfo.GetValue(instance) as HashSet<Vector2s>) : null);
		if (hashSet == null)
		{
			SeaLog.Warn("terrain: the list of made zones was not found; the islands' zones are not made afresh.");
			return;
		}
		List<Vector2s> list = new List<Vector2s>();
		TerrainSite[] array = table;
		foreach (TerrainSite terrainSite in array)
		{
			Vector2s zone = ZoneSystem.GetZone(new Vector3(terrainSite.X - terrainSite.Reach, 0f, terrainSite.Z - terrainSite.Reach));
			Vector2s zone2 = ZoneSystem.GetZone(new Vector3(terrainSite.X + terrainSite.Reach, 0f, terrainSite.Z + terrainSite.Reach));
			for (int j = zone.x; j <= zone2.x; j++)
			{
				for (int k = zone.y; k <= zone2.y; k++)
				{
					list.Add(new Vector2s(j, k));
				}
			}
		}
		foreach (Vector2s item in list)
		{
			if (instance.IsZoneLoaded(item))
			{
				SeaLog.Limited("sea.terrain.loaded", "terrain: a zone of an island is loaded now; the zones are made afresh as soon as no one is near them.");
				return;
			}
		}
		HashSet<string> hashSet2 = new HashSet<string>();
		foreach (ZoneSystem.ZoneVegetation item2 in instance.m_vegetation)
		{
			if (item2.m_prefab != null)
			{
				hashSet2.Add(item2.m_prefab.name);
			}
		}
		int num = 0;
		array = table;
		foreach (TerrainSite terrainSite2 in array)
		{
			foreach (ZDO item3 in SeaPieces.Gather(new Vector3(terrainSite2.X, 0f, terrainSite2.Z), terrainSite2.Reach))
			{
				if (!SeaPieces.IsOurs(item3))
				{
					GameObject prefab = ZNetScene.instance.GetPrefab(item3.GetPrefab());
					if (prefab != null && hashSet2.Contains(prefab.name))
					{
						SeaIslandDirector.Remove(item3);
						num++;
					}
				}
			}
		}
		int num2 = 0;
		foreach (Vector2s item4 in list)
		{
			if (hashSet.Remove(item4))
			{
				num2++;
			}
		}
		instance.SetGlobalKey("td_sea_terrain_2");
		SeaLog.Info("terrain: " + num2 + " zone(s) round the islands are made afresh and " + num + " plant(s) of the old ground are gone (the game will place its vegetation there).");
	}
}
