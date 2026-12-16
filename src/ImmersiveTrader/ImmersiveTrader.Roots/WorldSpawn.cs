using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Jotunn.Managers;
using UnityEngine;

namespace ImmersiveTrader.Roots;

internal static class WorldSpawn
{
	internal sealed class SeedSpawn
	{
		public string Item;

		public string Pickable;

		public string Template;

		public Heightmap.Biome Biome;

		public float Chance;

		public int Model;
	}

	[HarmonyPatch(typeof(ZoneSystem), "Start")]
	private static class VegetationPatch
	{
		[HarmonyPrefix]
		private static void Prefix(ZoneSystem __instance)
		{
			try
			{
				if (__instance.m_vegetation == null)
				{
					return;
				}
				List<(string prefab, string template, Heightmap.Biome biome, float chance)> list = WildCrops.Concat(Bushes).ToList();
				int num = 0;
				foreach (var item in list)
				{
					(string prefab, string template, Heightmap.Biome biome, float chance) e = item;
					if (RootsModule.WildPercent.TryGetValue(e.prefab, out var value))
					{
						e.chance = value.Value / 100f;
					}
					if (e.chance <= 0f)
					{
						continue;
					}
					GameObject prefab = PrefabManager.Instance.GetPrefab(e.prefab);
					if ((bool)prefab && !__instance.m_vegetation.Any((ZoneSystem.ZoneVegetation v) => v.m_prefab == prefab && v.m_biome == e.biome))
					{
						ZoneSystem.ZoneVegetation zoneVegetation = __instance.m_vegetation.FirstOrDefault((ZoneSystem.ZoneVegetation v) => (bool)v.m_prefab && v.m_prefab.name == e.template);
						ZoneSystem.ZoneVegetation zoneVegetation2 = ((zoneVegetation != null) ? zoneVegetation.Clone() : new ZoneSystem.ZoneVegetation
						{
							m_enable = true,
							m_biomeArea = Heightmap.BiomeArea.Everything
						});
						zoneVegetation2.m_name = e.prefab;
						zoneVegetation2.m_prefab = prefab;
						zoneVegetation2.m_enable = true;
						zoneVegetation2.m_biome = e.biome;
						zoneVegetation2.m_min = 0f;
						zoneVegetation2.m_max = Mathf.Clamp(e.chance, 0.01f, 0.99f);
						float num2 = ((e.prefab == "IT_WildMushroomGreen") ? 2f : 1f);
						zoneVegetation2.m_groupSizeMin = 1;
						zoneVegetation2.m_groupSizeMax = 1;
						zoneVegetation2.m_scaleMin = num2;
						zoneVegetation2.m_scaleMax = num2;
						zoneVegetation2.m_inForest = false;
						if (e.prefab == "IT_WildMushroomBlue" || e.prefab == "IT_WildMushroomGreen")
						{
							zoneVegetation2.m_forcePlacement = false;
							zoneVegetation2.m_minTilt = 0f;
							zoneVegetation2.m_maxTilt = 90f;
							zoneVegetation2.m_terrainDeltaRadius = 0f;
							zoneVegetation2.m_minTerrainDelta = 0f;
							zoneVegetation2.m_maxTerrainDelta = 2f;
						}
						if (e.prefab == "IT_WildMushroomGreen")
						{
							zoneVegetation2.m_groupSizeMin = 2;
							zoneVegetation2.m_groupSizeMax = 2;
							zoneVegetation2.m_groupRadius = 1.50173f;
						}
						__instance.m_vegetation.Add(zoneVegetation2);
						num++;
					}
				}
				RootsModule.Log("Rare seeds added to the world vegetation (" + num + " kinds: seed plants and wild bushes).");
			}
			catch (Exception ex)
			{
				RootsModule.Log("World seeds failed: " + ex.Message);
			}
		}
	}

	[HarmonyPatch(typeof(ZoneSystem), "GetRandomPointInRadius")]
	private static class PairPatch
	{
		[HarmonyPrefix]
		private static bool Prefix(Vector3 center, float radius, ref Vector3 __result)
		{
			if (radius != 1.50173f)
			{
				return true;
			}
			float f = UnityEngine.Random.value * MathF.PI * 2f;
			__result = center + new Vector3(Mathf.Sin(f), 0f, Mathf.Cos(f)) * 1.50173f;
			return false;
		}
	}

	[HarmonyPatch(typeof(Container), "AddDefaultItems")]
	private static class LootPatch
	{
		[HarmonyPostfix]
		private static void Postfix(Container __instance)
		{
			try
			{
				if ((bool)__instance && IsLootChest(__instance))
				{
					WorldRefresh.Stamp(__instance);
					if (ItemSources.WorldItems)
					{
						Roll(__instance);
					}
				}
			}
			catch (Exception ex)
			{
				RootsModule.Log("Chest loot failed: " + ex.Message);
			}
		}
	}

	private static readonly SeedSpawn[] Seeds = new SeedSpawn[2]
	{
		new SeedSpawn
		{
			Item = "IT_SunflowerSeeds",
			Pickable = "IT_Pickable_SunflowerSeeds",
			Template = "Pickable_SeedCarrot",
			Biome = (Heightmap.Biome.Meadows | Heightmap.Biome.Plains),
			Chance = 0.15f,
			Model = 0
		},
		new SeedSpawn
		{
			Item = "IT_MugwortSeeds",
			Pickable = "IT_Pickable_MugwortSeeds",
			Template = "Pickable_SeedTurnip",
			Biome = (Heightmap.Biome.Swamp | Heightmap.Biome.BlackForest),
			Chance = 0.15f,
			Model = 9
		}
	};

	private static readonly (string prefab, string template, Heightmap.Biome biome, float chance)[] WildCrops = new (string, string, Heightmap.Biome, float)[2]
	{
		("IT_Crop1_Mature", "Pickable_SeedCarrot", Heightmap.Biome.Meadows | Heightmap.Biome.Plains, 0.15f),
		("IT_MugwortSeedPlant_Mature", "Pickable_SeedTurnip", Heightmap.Biome.Swamp | Heightmap.Biome.BlackForest, 0.15f)
	};

	private static readonly (string prefab, string template, Heightmap.Biome biome, float chance)[] Bushes = new (string, string, Heightmap.Biome, float)[6]
	{
		("IT_Crop4_Mature", "BlueberryBush", Heightmap.Biome.BlackForest, 0.08f),
		("IT_Crop6_Mature", "RaspberryBush", Heightmap.Biome.Meadows | Heightmap.Biome.Plains, 0.08f),
		("IT_RowanBush1", "RaspberryBush", Heightmap.Biome.Mountain, 0.25f),
		("IT_RowanBush2", "RaspberryBush", Heightmap.Biome.Mountain, 0.25f),
		("IT_WildMushroomBlue", "RaspberryBush", Heightmap.Biome.Mountain, 0.8f),
		("IT_WildMushroomGreen", "RaspberryBush", Heightmap.Biome.Plains, 0.8f)
	};

	private static readonly Dictionary<string, (string item, float percent)[]> ChestLoot = new Dictionary<string, (string, float)[]>
	{
		{
			"TreasureChest_meadows",
			new (string, float)[3]
			{
				("IT_Clay", 12f),
				("IT_SunflowerSeeds", 10f),
				("IT_MugwortSeeds", 8f)
			}
		},
		{
			"TreasureChest_blackforest",
			new (string, float)[5]
			{
				("IT_Clay", 10f),
				("IT_MugwortSeeds", 7f),
				("IT_FoxgloveFlowers", 6f),
				("IT_LavenderFlowers", 6f),
				("IT_OysterMycelium", 6f)
			}
		},
		{
			"TreasureChest_forestcrypt",
			new (string, float)[5]
			{
				("IT_OysterMycelium", 12f),
				("IT_Clay", 10f),
				("IT_FoxgloveFlowers", 6f),
				("IT_LavenderFlowers", 6f),
				("IT_MugwortSeeds", 6f)
			}
		},
		{
			"TreasureChest_fCrypt",
			new (string, float)[5]
			{
				("IT_OysterMycelium", 12f),
				("IT_Clay", 10f),
				("IT_FoxgloveFlowers", 6f),
				("IT_LavenderFlowers", 6f),
				("IT_MugwortSeeds", 6f)
			}
		},
		{
			"TreasureChest_trollcave",
			new (string, float)[2]
			{
				("IT_OysterMycelium", 20f),
				("IT_Clay", 20f)
			}
		},
		{
			"TreasureChest_swamp",
			new (string, float)[5]
			{
				("IT_RosemaryRoot", 10f),
				("IT_Clay", 8f),
				("IT_PressCrank", 7f),
				("IT_LavenderFlowers", 5f),
				("IT_FoxgloveFlowers", 5f)
			}
		},
		{
			"TreasureChest_sunkencrypt",
			new (string, float)[5]
			{
				("IT_LiveFlytrap", 12f),
				("IT_RosemaryRoot", 10f),
				("IT_PressCrank", 8f),
				("IT_OysterMycelium", 8f),
				("IT_Clay", 7f)
			}
		},
		{
			"TreasureChest_mountains",
			new (string, float)[5]
			{
				("IT_RosemaryRoot", 10f),
				("IT_Clay", 10f),
				("IT_PressCrank", 7f),
				("IT_LavenderFlowers", 5f),
				("IT_FoxgloveFlowers", 5f)
			}
		},
		{
			"TreasureChest_mountaincave",
			new (string, float)[5]
			{
				("IT_OysterMycelium", 10f),
				("IT_LiveFlytrap", 8f),
				("IT_PressCrank", 8f),
				("IT_RosemaryRoot", 6f),
				("IT_Clay", 6f)
			}
		},
		{
			"TreasureChest_heath",
			new (string, float)[5]
			{
				("IT_MosquitoNet", 12f),
				("IT_SunflowerSeeds", 10f),
				("IT_PressCrank", 7f),
				("IT_LavenderFlowers", 7f),
				("IT_Clay", 6f)
			}
		},
		{
			"TreasureChest_plains_stone",
			new (string, float)[4]
			{
				("IT_SunflowerSeeds", 12f),
				("IT_Clay", 10f),
				("IT_MosquitoNet", 8f),
				("IT_PressCrank", 7f)
			}
		}
	};

	private static readonly string[] VanillaSeedTemplates = new string[2] { "Pickable_SeedCarrot", "Pickable_SeedTurnip" };

	private const float PairGap = 1.50173f;

	internal static void Register(Action<string> error)
	{
		SeedSpawn[] seeds = Seeds;
		foreach (SeedSpawn seedSpawn in seeds)
		{
			try
			{
				if (!PrefabManager.Instance.GetPrefab(seedSpawn.Pickable))
				{
					GameObject prefab = PrefabManager.Instance.GetPrefab(seedSpawn.Item);
					GameObject prefab2 = PrefabManager.Instance.GetPrefab(seedSpawn.Template);
					if (!prefab || !prefab2)
					{
						throw new Exception("missing " + (prefab ? seedSpawn.Template : seedSpawn.Item));
					}
					GameObject gameObject = RootsModule.Clone(seedSpawn.Pickable, prefab2);
					Pickable component = gameObject.GetComponent<Pickable>();
					component.m_itemPrefab = prefab;
					component.m_amount = 1;
					component.m_overrideName = "";
					PlantModels.HideOriginal(gameObject);
					PlantModels.Visual(gameObject, seedSpawn.Model, 0f);
					component.m_hideWhenPicked = null;
					PrefabManager.Instance.AddPrefab(gameObject);
				}
			}
			catch (Exception ex)
			{
				error("World seed " + seedSpawn.Item + ": " + ex.Message);
			}
		}
	}

	internal static bool IsLootChest(Container chest)
	{
		return ChestLoot.ContainsKey(Utils.GetPrefabName(chest.gameObject));
	}

	internal static bool Roll(Container chest)
	{
		if (!ChestLoot.TryGetValue(Utils.GetPrefabName(chest.gameObject), out (string, float)[] value))
		{
			return false;
		}
		float num = UnityEngine.Random.Range(0f, 100f);
		(string, float)[] array = value;
		for (int i = 0; i < array.Length; i++)
		{
			(string, float) tuple = array[i];
			if (num >= tuple.Item2)
			{
				num -= tuple.Item2;
				continue;
			}
			GameObject gameObject = (ObjectDB.instance ? ObjectDB.instance.GetItemPrefab(tuple.Item1) : null);
			if ((bool)gameObject)
			{
				return chest.GetInventory().AddItem(gameObject, 1);
			}
			return false;
		}
		return false;
	}

	internal static HashSet<string> VegetationPrefabs()
	{
		return new HashSet<string>(WildCrops.Select(((string prefab, string template, Heightmap.Biome biome, float chance) c) => c.prefab).Concat(Bushes.Select(((string prefab, string template, Heightmap.Biome biome, float chance) b) => b.prefab)));
	}
}
