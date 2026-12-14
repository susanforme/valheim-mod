using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using BepInEx.Bootstrap;
using HarmonyLib;
using Jotunn;
using UnityEngine;

namespace AllInOne.TerrainTools;

internal static class FarmGrid
{
	private class PlantObject
	{
		public Vector3 position;

		public float growthSize;

		public PlantObject(Vector3 position, float growthSize)
		{
			this.position = position;
			this.growthSize = growthSize;
		}
	}

	[HarmonyPatch(typeof(Player), "SetupPlacementGhost")]
	private static class Player_SetupPlacementGhost_Patch
	{
		private static bool Prepare() => !Settings.Dedicated;

		private static void Postfix()
		{
			ResetCache();
			SetGhostPlant();
		}
	}

	[HarmonyPatch(typeof(Player), "UpdatePlacementGhost")]
	private static class Player_UpdatePlacementGhost_Patch
	{
		private static bool Prepare() => !Settings.Dedicated;

		private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
		{
			List<CodeInstruction> list = instructions.ToList();
			MethodInfo method = AccessTools.Method(typeof(Player), "FindClosestSnapPoints");
			MethodInfo operand = AccessTools.Method(typeof(FarmGrid), "GetFarmSnapPoints");
			int num = -1;
			for (int i = 0; i < list.Count; i++)
			{
				if (list[i].opcode == OpCodes.Brtrue || list[i].opcode == OpCodes.Brtrue_S)
				{
					num = i;
				}
				if (list[i].Calls(method) && num >= 0)
				{
					list.InsertRange(num + 1, new CodeInstruction[2]
					{
						new CodeInstruction(OpCodes.Call, operand),
						new CodeInstruction(list[num].opcode, list[num].operand)
					});
					return list;
				}
			}
			AllInOnePlugin.Log.LogWarning("Could not patch UpdatePlacementGhost; the farm grid will not snap plants.");
			return list;
		}
	}

	[HarmonyPatch(typeof(Player), "TryPlacePiece")]
	private static class Player_TryPlacePiece_Patch
	{
		private static bool Prepare() => !Settings.Dedicated;

		private static bool Prefix(Player __instance, ref bool __result)
		{
			if (!IsActive(__instance) || __instance.m_placementGhost == null)
			{
				return true;
			}
			if (GetPlantObject(__instance.m_placementGhost.GetComponent<Collider>(), out var plant) && HasOverlappingPlants(plant.position, plant.growthSize))
			{
				__instance.Message(MessageHud.MessageType.Center, RampText.Get("hoe_plant_too_close"));
				__result = false;
				return false;
			}
			return true;
		}
	}

	[HarmonyPatch(typeof(Humanoid), "SetupVisEquipment")]
	private static class Humanoid_SetupVisEquipment_Patch
	{
		private static bool Prepare() => !Settings.Dedicated;

		private static void Postfix(Humanoid __instance)
		{
			if (__instance == Player.m_localPlayer && !IsActive(Player.m_localPlayer))
			{
				HideFarmGrid();
				ResetCache();
			}
		}
	}

	[HarmonyPriority(0)]
	[HarmonyPatch(typeof(ZNetScene), "Awake")]
	private static class ZNetScene_Awake_Patch
	{
		private static void Postfix()
		{
			if (!Settings.Dedicated) SetupPlantCache();
		}
	}

	private static readonly Color GridColor = new Color(0.65f, 0.85f, 1f, 0.35f);

	private const float LineWidth = 0.015f;

	private const int MaxSections = 10;

	private const int MaxNearbyPlants = 24;

	private static readonly Dictionary<string, float> VanillaPlantDefaults = new Dictionary<string, float>
	{
		{ "BlueberryBush", 0.5f },
		{ "CloudberryBush", 0.5f },
		{ "RaspberryBush", 0.5f },
		{ "Pickable_Dandelion", 0.5f },
		{ "Pickable_Fiddlehead", 0.5f },
		{ "Pickable_Mushroom", 0.5f },
		{ "Pickable_Mushroom_blue", 0.5f },
		{ "Pickable_Mushroom_yellow", 0.5f },
		{ "Pickable_SmokePuff", 0.5f },
		{ "Pickable_Thistle", 0.5f }
	};

	private static readonly Dictionary<string, float> CustomPlants = new Dictionary<string, float>();

	private static readonly Dictionary<string, float> PlantSizes = new Dictionary<string, float>();

	private static readonly int PlantObjectMask = LayerMask.GetMask("Default", "Default_small", "item", "piece", "piece_nonsolid", "static_solid");

	private static Vector3 _plantSnapPoint = Vector3.zero;

	private static GameObject[] _farmGrid;

	private static bool _farmGridVisible;

	private static PlantObject _plantGhost;

	private static Vector3 _plantGhostPosition = Vector3.zero;

	private static Material _lineMaterial;

	private static bool _freeDraw = true;

	private static readonly string[] PlantingModGuids = new string[4] { "com.orianaventure.mod.VentureFarmGrid", "Moopfam.FarmGridRemake", "dev.duenas.valheim.farminggrid", "advize.PlantEasily" };

	private static bool? _plantingModLoaded;

	private static bool Enabled
	{
		get
		{
			if (LandscapeTools.Enabled && LandscapeSettings.farmGridEnabled.Value)
			{
				return !PlantingModLoaded;
			}
			return false;
		}
	}

	private static bool PlantingModLoaded
	{
		get
		{
			if (!_plantingModLoaded.HasValue)
			{
				string text = PlantingModGuids.FirstOrDefault(Chainloader.PluginInfos.ContainsKey);
				_plantingModLoaded = text != null;
				if (text != null)
				{
					AllInOnePlugin.Log.LogInfo(Chainloader.PluginInfos[text].Metadata.Name + " is installed, so the Dirty Hoe's farm grid is turned off.");
				}
			}
			return _plantingModLoaded.Value;
		}
	}

	private static int Sections => Math.Max(0, Math.Min(LandscapeSettings.farmGridSections.Value, 10));

	private static bool IsActive(Player player)
	{
		if (Enabled)
		{
			return Selection_Patches.IsUsingHoe(player);
		}
		return false;
	}

	private static void SetupPlantCache()
	{
		if (ZNetScene.instance == null)
		{
			return;
		}
		PlantSizes.Clear();
		foreach (GameObject prefab in ZNetScene.instance.m_prefabs)
		{
			Plant plant = ((prefab == null) ? null : prefab.GetComponent<Plant>());
			if (plant == null || PlantSizes.ContainsKey(plant.name))
			{
				continue;
			}
			PlantSizes.Add(plant.name, plant.m_growRadius);
			GameObject[] grownPrefabs = plant.m_grownPrefabs;
			foreach (GameObject gameObject in grownPrefabs)
			{
				if (gameObject != null && !PlantSizes.ContainsKey(gameObject.name))
				{
					PlantSizes.Add(gameObject.name, plant.m_growRadius);
				}
			}
		}
		foreach (KeyValuePair<string, float> vanillaPlantDefault in VanillaPlantDefaults)
		{
			if (!PlantSizes.ContainsKey(vanillaPlantDefault.Key))
			{
				PlantSizes.Add(vanillaPlantDefault.Key, vanillaPlantDefault.Value);
			}
		}
	}

	internal static void SetupConfigurations()
	{
		CustomPlants.Clear();
		string[] array = LandscapeSettings.farmGridCustomPlants.Value.Split(new char[1] { ',' }, StringSplitOptions.RemoveEmptyEntries);
		for (int i = 0; i < array.Length; i++)
		{
			string[] array2 = array[i].Split(new string[1] { ":" }, StringSplitOptions.RemoveEmptyEntries);
			if (array2.Length == 2 && float.TryParse(array2[1].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var result))
			{
				CustomPlants[array2[0].Trim()] = result;
			}
		}
		DestroyFarmGrid();
		ResetCache();
		SetGhostPlant();
	}

	private static bool HasCustomSize(string prefab, out float size)
	{
		string prefabName = Utils.GetPrefabName(prefab);
		if (CustomPlants.TryGetValue(prefabName, out size))
		{
			return true;
		}
		return PlantSizes.TryGetValue(prefabName, out size);
	}

	private static float GetCollisionRadius(PlantObject plant)
	{
		return GetPlantSpacing(plant.growthSize) * (float)(Sections + 1);
	}

	private static float GetPlantSpacing(float growthSize)
	{
		return growthSize * 2f + LandscapeSettings.farmGridPlantSpacing.Value;
	}

	private static void DrawFarmGrid(Vector3 pos, Vector3 gridDir, float gridSize)
	{
		if (_farmGrid == null || _farmGrid[0] == null)
		{
			InitFarmGrid();
		}
		Vector3 vector = new Vector3(gridDir.z, gridDir.y, 0f - gridDir.x);
		int sections = Sections;
		for (int i = -sections; i <= sections; i++)
		{
			DrawSegments(sections, gridSize, _farmGrid[i + sections], pos + gridDir * i * gridSize, vector);
			DrawSegments(sections, gridSize, _farmGrid[i + sections + (sections * 2 + 1)], pos + vector * i * gridSize, gridDir);
		}
		_farmGridVisible = true;
	}

	private static void DrawSegments(int sections, float gridSize, GameObject grid, Vector3 position, Vector3 pivot)
	{
		grid.transform.position = position;
		LineRenderer component = grid.GetComponent<LineRenderer>();
		component.widthMultiplier = 0.015f;
		component.enabled = true;
		float value = LandscapeSettings.farmGridYOffset.Value;
		for (int i = -sections; i <= sections; i++)
		{
			Vector3 position2 = position + pivot * i * gridSize;
			position2.y = GetGroundHeight(position2) + value;
			component.SetPosition(i + sections, position2);
		}
	}

	private static float GetGroundHeight(Vector3 position)
	{
		return ZoneSystem.instance.GetGroundHeight(position);
	}

	private static void DestroyFarmGrid()
	{
		if (_farmGrid == null)
		{
			return;
		}
		GameObject[] farmGrid = _farmGrid;
		foreach (GameObject gameObject in farmGrid)
		{
			if (gameObject != null)
			{
				UnityEngine.Object.Destroy(gameObject);
			}
		}
		_farmGrid = null;
		_farmGridVisible = false;
	}

	private static void InitFarmGrid()
	{
		if (_lineMaterial == null)
		{
			_lineMaterial = Resources.FindObjectsOfTypeAll<Material>().FirstOrDefault((Material material) => material.name == "Default-Line");
			if (_lineMaterial == null)
			{
				_lineMaterial = new Material(Shader.Find("Sprites/Default"));
			}
		}
		int sections = Sections;
		_farmGrid = new GameObject[(sections * 2 + 1) * 2];
		for (int num = 0; num < _farmGrid.Length; num++)
		{
			GameObject gameObject = new GameObject("_MDH_FarmGridLine");
			LineRenderer lineRenderer = gameObject.AddComponent<LineRenderer>();
			lineRenderer.material = _lineMaterial;
			lineRenderer.startColor = GridColor;
			lineRenderer.endColor = GridColor;
			lineRenderer.positionCount = sections * 2 + 1;
			_farmGrid[num] = gameObject;
		}
	}

	private static void HideFarmGrid()
	{
		if (_farmGridVisible && _farmGrid != null && _farmGrid[0] != null)
		{
			GameObject[] farmGrid = _farmGrid;
			for (int i = 0; i < farmGrid.Length; i++)
			{
				farmGrid[i].GetComponent<LineRenderer>().enabled = false;
			}
			_farmGridVisible = false;
			_freeDraw = true;
		}
	}

	private static void ResetCache()
	{
		_plantGhost = null;
		_plantSnapPoint = Vector3.zero;
		_freeDraw = true;
	}

	private static void SetGhostPlant()
	{
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer != null && localPlayer.m_placementGhost != null && IsActive(localPlayer) && GetPlantObject(localPlayer.m_placementGhost.GetComponentInChildren<Collider>(), out var plant))
		{
			_plantGhost = plant;
			_plantGhostPosition = _plantGhost.position;
		}
	}

	private static bool GetFarmSnapPoints()
	{
		Player localPlayer = Player.m_localPlayer;
		GameObject gameObject = ((localPlayer == null) ? null : localPlayer.m_placementGhost);
		if (_plantGhost == null || gameObject == null || !IsActive(localPlayer))
		{
			HideFarmGrid();
			ResetCache();
			return false;
		}
		float sqrMagnitude = (_plantGhostPosition - gameObject.transform.position).sqrMagnitude;
		if (((!_farmGridVisible || _freeDraw) && sqrMagnitude < 0.0001f) || (_farmGridVisible && !_freeDraw && sqrMagnitude < 0.02f))
		{
			if (_plantSnapPoint != Vector3.zero)
			{
				gameObject.transform.position = _plantSnapPoint;
			}
			return true;
		}
		_plantSnapPoint = Vector3.zero;
		_plantGhost.position = gameObject.transform.position;
		_plantGhostPosition = _plantGhost.position;
		List<PlantObject> otherPlants = GetOtherPlants(_plantGhost.position, GetCollisionRadius(_plantGhost));
		if (otherPlants.Count < 1)
		{
			HideFarmGrid();
		}
		else if (otherPlants.Count == 1)
		{
			DrawFreeGrid(otherPlants[0]);
		}
		else
		{
			DrawFixedGrid(otherPlants);
		}
		return true;
	}

	private static void DrawFreeGrid(PlantObject otherPlant)
	{
		if (!GetFixedGridDir(otherPlant, out var gridDir))
		{
			gridDir = _plantGhost.position - otherPlant.position;
			gridDir.y = 0f;
			gridDir.Normalize();
		}
		_freeDraw = true;
		float plantSpacing = GetPlantSpacing(Mathf.Max(_plantGhost.growthSize, otherPlant.growthSize));
		_plantSnapPoint = otherPlant.position + gridDir * plantSpacing;
		_plantSnapPoint.y = GetGroundHeight(_plantSnapPoint);
		Player.m_localPlayer.m_placementGhost.transform.position = _plantSnapPoint;
		DrawFarmGrid(_plantSnapPoint, gridDir, plantSpacing);
	}

	private static void DrawFixedGrid(List<PlantObject> otherPlants)
	{
		if (!GetGridDir(otherPlants, out var gridDir, out var chosen) || chosen == null)
		{
			DrawFreeGrid(otherPlants[0]);
			return;
		}
		_freeDraw = false;
		float plantSpacing = GetPlantSpacing(Mathf.Max(_plantGhost.growthSize, chosen.growthSize));
		List<Vector3> gridLocations = GetGridLocations(_plantGhost.position, chosen.position, gridDir, plantSpacing);
		_plantSnapPoint = gridLocations[0];
		foreach (Vector3 item in gridLocations)
		{
			if (!HasOverlappingPlants(item, otherPlants, _plantGhost.growthSize))
			{
				_plantSnapPoint = item;
				break;
			}
		}
		_plantSnapPoint.y = GetGroundHeight(_plantSnapPoint);
		Player.m_localPlayer.m_placementGhost.transform.position = _plantSnapPoint;
		DrawFarmGrid(_plantSnapPoint, gridDir, plantSpacing);
	}

	private static List<Vector3> GetGridLocations(Vector3 position, Vector3 otherPlantPosition, Vector3 gridDir, float gridSize)
	{
		List<Vector3> list = new List<Vector3>();
		Vector3 vector = new Vector3(gridDir.z, gridDir.y, 0f - gridDir.x);
		for (int i = -2; i <= 2; i++)
		{
			for (int j = -2; j <= 2; j++)
			{
				if (i != 0 || j != 0)
				{
					list.Add(otherPlantPosition + gridDir * i * gridSize + vector * j * gridSize);
				}
			}
		}
		return list.OrderBy((Vector3 location) => (location - position).sqrMagnitude).ToList();
	}

	private static bool GetFixedGridDir(PlantObject plant, out Vector3 gridDir)
	{
		gridDir = default(Vector3);
		int value = LandscapeSettings.farmGridSnapAngles.Value;
		if (value == 0)
		{
			return false;
		}
		float num = (float)Math.PI * 2f / (float)value;
		Vector3 vector = _plantGhost.position - plant.position;
		float f = Mathf.Round(Mathf.Atan2(vector.z, vector.x) / num) * num;
		gridDir = new Vector3(Mathf.Cos(f), 0f, Mathf.Sin(f)).normalized;
		return true;
	}

	private static bool GetGridDir(List<PlantObject> plants, out Vector3 gridDir, out PlantObject chosen)
	{
		for (int i = 0; i < 2; i++)
		{
			chosen = plants[i];
			for (int j = 1; j < plants.Count; j++)
			{
				gridDir = chosen.position - plants[j].position;
				gridDir.y = 0f;
				float plantSpacing = GetPlantSpacing(Mathf.Max(Mathf.Max(chosen.growthSize, plants[j].growthSize), _plantGhost.growthSize));
				float num = gridDir.magnitude - plantSpacing;
				if (num > -0.01f && num < 0.01f * plantSpacing)
				{
					gridDir = gridDir.normalized;
					return true;
				}
			}
		}
		gridDir = Vector3.zero;
		chosen = null;
		return false;
	}

	private static List<PlantObject> GetOtherPlants(Vector3 position, float collisionRadius)
	{
		int count = Physics.OverlapSphereNonAlloc(position, collisionRadius, Piece.s_pieceColliders, PlantObjectMask);
		List<PlantObject> list = new List<PlantObject>();
		foreach (Collider item in from collider in Piece.s_pieceColliders.Take(count)
			orderby (collider.transform.position - _plantGhost.position).sqrMagnitude
			select collider)
		{
			if (GetPlantObject(item, out var plant))
			{
				list.Add(plant);
				if (list.Count == 24)
				{
					break;
				}
			}
		}
		return list;
	}

	private static bool HasOverlappingPlants(Vector3 pos, List<PlantObject> otherPlants, float collisionRadius)
	{
		foreach (PlantObject otherPlant in otherPlants)
		{
			if ((pos - otherPlant.position).magnitude <= collisionRadius + otherPlant.growthSize)
			{
				return true;
			}
		}
		return false;
	}

	private static bool HasOverlappingPlants(Vector3 pos, float collisionRadius)
	{
		float num = PlantSizes.Values.Concat(CustomPlants.Values).DefaultIfEmpty(0f).Max();
		int num2 = Physics.OverlapSphereNonAlloc(pos, collisionRadius + num, Piece.s_pieceColliders, PlantObjectMask);
		for (int i = 0; i < num2; i++)
		{
			if (GetPlantObject(Piece.s_pieceColliders[i], out var plant) && (pos - plant.position).magnitude <= collisionRadius + plant.growthSize)
			{
				return true;
			}
		}
		return false;
	}

	private static bool GetPlantObject(Collider collider, out PlantObject plant)
	{
		if (collider != null && HasCustomSize(collider.transform.root.name, out var size))
		{
			plant = new PlantObject(collider.transform.position, size);
			return true;
		}
		plant = null;
		return false;
	}
}
