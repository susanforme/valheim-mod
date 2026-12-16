using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using HypnoCode.Dungeons;
using HypnoCode.Sea;
using UnityEngine;

namespace HypnoCode.ItIsle;

public sealed class LevIsland : MonoBehaviour
{
	internal const string PrefabName = "it_lev_island";

	internal const float OffGrid = 0.25f;

	internal static readonly List<LevIsland> All = new List<LevIsland>();

	internal Heightmap Ground;

	internal Vector3 Middle;

	internal LevShape Shape;

	private bool built;

	private bool groundless;

	private Quaternion inverse = Quaternion.identity;

	private ZNetView view;

	private static readonly FieldInfo BuildData = AccessTools.Field(typeof(Heightmap), "m_buildData");

	private static readonly FieldInfo Corners = AccessTools.Field(typeof(Heightmap), "m_cornerBiomes");

	private static readonly FieldInfo CompilerGround = AccessTools.Field(typeof(TerrainComp), "m_hmap");

	private static float Water
	{
		get
		{
			ZoneSystem instance = ZoneSystem.instance;
			if (!(instance != null))
			{
				return 30f;
			}
			return instance.m_waterLevel;
		}
	}

	internal static void Register(ZNetScene scene, GameObject storage)
	{
		Release();
		Dictionary<int, GameObject> dictionary = (Dictionary<int, GameObject>)AccessTools.Field(typeof(ZNetScene), "m_namedPrefabs").GetValue(scene);
		GameObject gameObject = new GameObject("it_lev_island");
		gameObject.transform.SetParent(storage.transform, worldPositionStays: false);
		ZNetView zNetView = gameObject.AddComponent<ZNetView>();
		zNetView.m_persistent = true;
		zNetView.m_distant = true;
		zNetView.m_type = ZDO.ObjectType.Terrain;
		zNetView.m_syncInitialScale = false;
		gameObject.AddComponent<LevIsland>();
		dictionary["it_lev_island".GetStableHashCode()] = gameObject;
		if (!scene.m_prefabs.Contains(gameObject))
		{
			scene.m_prefabs.Add(gameObject);
		}
		LevCastle.Register(scene, storage, dictionary);
	}

	internal static void Release()
	{
		All.Clear();
		LevPatches.Forget();
		LevSea.Forget();
	}

	private void Awake()
	{
		view = GetComponent<ZNetView>();
	}

	private void Start()
	{
		Ensure();
	}

	internal void CultivateRows(List<StampPiece> crops)
	{
		HeightmapBuilder.HMBuildData hMBuildData = (HeightmapBuilder.HMBuildData)BuildData.GetValue(Ground);
		Texture2D paintMask = Ground.GetPaintMask();
		foreach (StampPiece crop in crops)
		{
			Vector3 worldPos = transform.TransformPoint(crop.Position);
			Ground.WorldToVertexMask(worldPos, out var x, out var y);
			for (int i = y - 1; i <= y + 1; i++)
			{
				for (int j = x - 1; j <= x + 1; j++)
				{
					if (j >= 0 && i >= 0 && j < paintMask.width && i < paintMask.height)
					{
						Vector3 vector = Ground.VertexMaskToWorld(j, i);
						float num = vector.x - worldPos.x;
						float num2 = vector.z - worldPos.z;
						if (!(num * num + num2 * num2 > 1.7f))
						{
							hMBuildData.m_baseMask[i * paintMask.width + j] = Heightmap.m_paintMaskCultivated;
							paintMask.SetPixel(j, i, Heightmap.m_paintMaskCultivated);
						}
					}
				}
			}
		}
		paintMask.Apply();
		if (ClutterSystem.instance != null)
		{
			ClutterSystem.instance.ResetGrass(transform.TransformPoint(crops[crops.Count / 2].Position), 25f);
		}
	}

	internal bool Ensure()
	{
		if (built)
		{
			if (!(Ground != null))
			{
				return groundless;
			}
			return true;
		}
		if (view == null || !view.IsValid())
		{
			enabled = false;
			return false;
		}
		built = true;
		try
		{
			Build();
		}
		catch (Exception ex)
		{
			Host.Log.LogError("lev island: could not be built: " + ex);
		}
		if (!(Ground != null))
		{
			return groundless;
		}
		return true;
	}

	private void OnDestroy()
	{
		All.Remove(this);
	}

	private void Build()
	{
		Middle = transform.position;
		inverse = Quaternion.Inverse(transform.rotation);
		LevCastle component = GetComponent<LevCastle>();
		Shape = ((component != null) ? ((LevShape)new LevCastleShape(component.Seed, component.Layout, component.Mountain, component.Biome == 2)) : ((LevShape)new LevOval()));
		int num = ((Shape.BodyScale > 0f) ? BuildBody() : 0);
		groundless = component != null && component.Layout.NoGround;
		if (!groundless)
		{
			BuildGround();
		}
		LevPatches.BindWaiting(this);
		if (ClutterSystem.instance != null)
		{
			ClutterSystem.instance.ResetGrass(Middle, Shape.Reach + 20f);
		}
		Host.Log.LogInfo("lev island: built at " + Middle.ToString("0.00") + " (body of " + num + " part(s), ground " + ((Ground != null) ? "made" : (groundless ? "none, by its layout" : "MISSING")) + ").");
	}

	private int BuildBody()
	{
		GameObject prefab = ZNetScene.instance.GetPrefab("Leviathan");
		Transform transform = ((prefab != null) ? prefab.transform.Find("visual") : null);
		if (transform == null)
		{
			Host.Log.LogError("lev island: the game's Leviathan has no 'visual': the island has no body.");
			return 0;
		}
		GameObject gameObject = new GameObject("body");
		gameObject.SetActive(value: false);
		gameObject.transform.SetParent(base.transform, worldPositionStays: false);
		gameObject.transform.localPosition = Shape.BodyShift + Vector3.down * Shape.BodySink;
		gameObject.transform.localScale = Vector3.one * Shape.BodyScale;
		GameObject gameObject2 = UnityEngine.Object.Instantiate(transform.gameObject, gameObject.transform, worldPositionStays: false);
		gameObject2.name = "visual";
		List<GameObject> list = new List<GameObject>();
		Transform[] componentsInChildren = gameObject2.GetComponentsInChildren<Transform>(includeInactive: true);
		foreach (Transform transform2 in componentsInChildren)
		{
			if (transform2 != null && (transform2.name == "minestuff" || transform2.name.StartsWith("Pine_tree", StringComparison.Ordinal)))
			{
				list.Add(transform2.gameObject);
			}
		}
		foreach (GameObject item in list)
		{
			if (item != null)
			{
				UnityEngine.Object.DestroyImmediate(item);
			}
		}
		MonoBehaviour[] componentsInChildren2 = gameObject2.GetComponentsInChildren<MonoBehaviour>(includeInactive: true);
		foreach (MonoBehaviour monoBehaviour in componentsInChildren2)
		{
			if (monoBehaviour != null)
			{
				UnityEngine.Object.DestroyImmediate(monoBehaviour);
			}
		}
		int result = gameObject2.GetComponentsInChildren<MeshRenderer>(includeInactive: true).Length;
		gameObject.SetActive(value: true);
		return result;
	}

	private void BuildGround()
	{
		ZoneSystem instance = ZoneSystem.instance;
		Heightmap heightmap = ((instance != null && instance.m_zonePrefab != null) ? instance.m_zonePrefab.GetComponentInChildren<Heightmap>(includeInactive: true) : null);
		if (heightmap == null)
		{
			Host.Log.LogError("lev island: the game's zone has no terrain to copy.");
			return;
		}
		GameObject gameObject = new GameObject("ground");
		gameObject.SetActive(value: false);
		gameObject.transform.SetParent(transform, worldPositionStays: false);
		GameObject gameObject2 = UnityEngine.Object.Instantiate(heightmap.gameObject, gameObject.transform, worldPositionStays: false);
		gameObject2.name = "ground";
		for (int num = gameObject2.transform.childCount - 1; num >= 0; num--)
		{
			UnityEngine.Object.DestroyImmediate(gameObject2.transform.GetChild(num).gameObject);
		}
		gameObject2.transform.position = new Vector3(Middle.x, 0f, Middle.z);
		gameObject2.transform.rotation = Quaternion.identity;
		Heightmap component = gameObject2.GetComponent<Heightmap>();
		int num2 = (component.m_width = Shape.Width);
		component.m_scale = 1f;
		int num3 = num2 + 1;
		LevCastle component2 = GetComponent<LevCastle>();
		BiomeSector biomeSector;
		if (component2 == null || component2.Biome == 0)
		{
			biomeSector = BiomeSector.EmptyMeadows;
		}
		else
		{
			biomeSector = ((component2.Biome == 1) ? BiomeSector.EmptyBlackForest : new BiomeSector(null, component2.Land));
		}
		BiomeSector[] array = new BiomeSector[4] { biomeSector, biomeSector, biomeSector, biomeSector };
		bool flag = component2 != null && component2.Layout.MistKeep;
		HeightmapBuilder.HMBuildData hMBuildData = new HeightmapBuilder.HMBuildData(gameObject2.transform.position, num2, 1f, distantLod: false, WorldGenerator.instance);
		hMBuildData.m_cornerBiomes = array;
		hMBuildData.m_baseHeights = new List<float>(num3 * num3);
		hMBuildData.m_baseMask = new Color[num3 * num3];
		LevCastle component3 = GetComponent<LevCastle>();
		LevTemplate levTemplate = ((component3 != null) ? component3.Template : null);
		for (int i = 0; i < num3; i++)
		{
			for (int j = 0; j < num3; j++)
			{
				float num4 = gameObject2.transform.position.x - (float)num2 * 0.5f + (float)j;
				float num5 = gameObject2.transform.position.z - (float)num2 * 0.5f + (float)i;
				bool flag2 = (j == 0 || j == num2) && (i == 0 || i == num2);
				Vector3 vector = Local(new Vector3(num4, 0f, num5));
				float num6 = WorldGenerator.instance.GetHeight(num4, num5) - Water;
				float num7 = Shape.GroundHeight(vector.x, vector.z, num6);
				LevCastleShape levCastleShape = Shape as LevCastleShape;
				Color color = (flag ? levCastleShape.MistPaint(vector.x, vector.z) : (levCastleShape?.Paint(vector.x, vector.z) ?? new Color(0f, 0f, 0f, 1f)));
				if (levTemplate != null && !levTemplate.Old(component3.Layout) && !float.IsNaN(Shape.Height(vector.x, vector.z)) && (!component3.Mountain || levCastleShape.OnSummit(vector.x, vector.z)))
				{
					if (levTemplate.Height(vector.x, vector.z, out var height))
					{
						num7 = height + component3.Lift;
					}
					if (levTemplate.Paint(vector.x, vector.z, out var color2))
					{
						color = color2;
					}
				}
				if (component2 != null && component2.Biome == 6)
				{
					color.a = 0f;
				}
				hMBuildData.m_baseHeights.Add(Water + (flag2 ? (-1f) : (float.IsNaN(num7) ? (num6 - 1f) : num7)));
				hMBuildData.m_baseMask[i * num3 + j] = color;
			}
		}
		BuildData.SetValue(component, hMBuildData);
		Corners.SetValue(component, array);
		component.m_cornerBiomeList.Clear();
		component.m_cornerBiomeList.Add(biomeSector);
		Ground = component;
		All.Add(this);
		gameObject.SetActive(value: true);
		MeshRenderer component4 = gameObject2.GetComponent<MeshRenderer>();
		if (Shape.Sand > 0f && component4 != null && component4.sharedMaterial != null)
		{
			component4.sharedMaterial.SetFloat("_WaterLevel", flag ? Water : (Water + Shape.Sand));
		}
	}

	internal Vector3 Local(Vector3 point)
	{
		Vector3 vector = point - Middle;
		vector.y = 0f;
		return inverse * vector;
	}

	internal float HeightAt(float wx, float wz)
	{
		Vector3 vector = inverse * new Vector3(wx - Middle.x, 0f, wz - Middle.z);
		return Shape.Height(vector.x, vector.z);
	}

	internal bool InMesh(Vector3 point)
	{
		Vector3 vector = Local(point);
		return Shape.Meshed(vector.x, vector.z);
	}

	internal bool Covers(Vector3 point)
	{
		if (Shape == null || (Ground == null && !groundless))
		{
			return false;
		}
		float num = point.x - Middle.x;
		float num2 = point.z - Middle.z;
		if (num * num + num2 * num2 > Shape.Reach * Shape.Reach)
		{
			return false;
		}
		if (groundless)
		{
			Vector3 vector = Local(point);
			if (Shape is LevCastleShape levCastleShape)
			{
				return levCastleShape.Inland(vector.x, vector.z) >= 0f;
			}
			return false;
		}
		return !float.IsNaN(HeightAt(point.x, point.z));
	}

	internal static LevIsland At(Vector3 point)
	{
		foreach (LevIsland item in All)
		{
			if (item != null && item.Covers(point))
			{
				return item;
			}
		}
		return null;
	}

	internal static LevIsland Of(Heightmap map)
	{
		if (map == null)
		{
			return null;
		}
		foreach (LevIsland item in All)
		{
			if (item != null && item.Ground == map)
			{
				return item;
			}
		}
		return null;
	}

	internal static LevIsland WithMiddle(Vector3 point)
	{
		foreach (LevIsland item in All)
		{
			if (item != null && item.Ground != null && Mathf.Abs(item.Middle.x - point.x) < 0.05f && Mathf.Abs(item.Middle.z - point.z) < 0.05f)
			{
				return item;
			}
		}
		return null;
	}

	internal static bool IsIslandSpot(Vector3 p)
	{
		if (Mathf.Abs(Mathf.Repeat(p.x, 1f) - 0.25f) < 0.002f)
		{
			return Mathf.Abs(Mathf.Repeat(p.z, 1f) - 0.25f) < 0.002f;
		}
		return false;
	}

	internal static bool IsZoneSpot(Vector3 p)
	{
		float num = Mathf.Repeat(p.x, 64f);
		float num2 = Mathf.Repeat(p.z, 64f);
		if (num < 0.002f || num > 63.998f)
		{
			if (!(num2 < 0.002f))
			{
				return num2 > 63.998f;
			}
			return true;
		}
		return false;
	}

	internal static void SetGround(TerrainComp compiler, Heightmap map)
	{
		CompilerGround.SetValue(compiler, map);
	}

	internal static Heightmap GroundOf(TerrainComp compiler)
	{
		return CompilerGround.GetValue(compiler) as Heightmap;
	}
}
