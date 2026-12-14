using System;
using System.Collections.Generic;
using Jotunn;
using Jotunn.Managers;
using UnityEngine;

namespace AllInOne.TerrainTools;

internal static class RockBootstrap
{
	internal const string PiecePrefix = "mm_place_";

	private const string TableName = "_DirtyHoePieceTable";

	private const string TemplatePieceName = "mm_place_rock_01";

	private const float RetryInterval = 2f;

	private const float FastRetryWindow = 10f;

	private const float CostScale = 1.75f;

	private const float CostExponent = 0.74f;

	private const int CostMax = 50;

	private const int CostFallback = 25;

	private static readonly string[] FirstPieces = new string[3] { "mm_place_stone", "mm_place_rock_01", "mm_place_rock_02" };

	private static readonly string[] LastPieces = new string[3] { "mm_place_pond_01", "mm_place_pond_02", "mm_pond_frog" };

	internal static readonly string[] PrefabNames = new string[16]
	{
		"Rock_7_meadows", "Rock_3", "Rock_4", "Rock_4_plains", "Rock_7", "BigRock", "highstone", "highstone_2", "widestone", "widestone_2",
		"RockDolmen_1", "RockDolmen_2", "RockDolmen_3", "lavarock_ashlands1", "HoleRock_root1", "HoleRock_rootBush1"
	};

	private const string DefaultCostItem = "Stone";

	private static readonly Dictionary<string, string> CostItems = new Dictionary<string, string>(StringComparer.Ordinal)
	{
		{ "lavarock_ashlands1", "Grausten" },
		{ "HoleRock_root1", "Frostwood" },
		{ "HoleRock_rootBush1", "Frostwood" }
	};

	private static readonly HashSet<string> ForeignComponents = new HashSet<string>(StringComparer.Ordinal) { "ValheimMod.RockAnimator" };

	private static readonly Dictionary<string, GameObject> Prefabs = new Dictionary<string, GameObject>(StringComparer.Ordinal);

	private static readonly Dictionary<string, Sprite> Icons = new Dictionary<string, Sprite>(StringComparer.Ordinal);

	private static GameObject _root;

	private static ZNetScene _registeredScene;

	private static ZNetScene _watchedScene;

	private static float _fastRetryUntil;

	private static float _nextTry;

	private static Transform Root
	{
		get
		{
			if (_root == null)
			{
				_root = new GameObject("MyDirtyHoe_RockPrefabs");
				_root.hideFlags = HideFlags.HideInHierarchy;
				UnityEngine.Object.DontDestroyOnLoad(_root);
				_root.SetActive(value: false);
			}
			return _root.transform;
		}
	}

	internal static void Tick()
	{
		ZNetScene instance = ZNetScene.instance;
		if (!(instance == null))
		{
			if (instance != _watchedScene)
			{
				_watchedScene = instance;
				_fastRetryUntil = Time.time + 10f;
			}
			if (!(instance == _registeredScene) && !(Time.time < _nextTry))
			{
				_nextTry = ((Time.time < _fastRetryUntil) ? 0f : (Time.time + 2f));
				TryRegister();
			}
		}
	}

	internal static void TryRegister()
	{
		try
		{
			Register();
		}
		catch (Exception ex)
		{
			_fastRetryUntil = 0f;
			_nextTry = Time.time + 2f;
			AllInOnePlugin.Log.LogError("[MyDirtyHoe] Could not add the rock pieces: " + ex);
		}
	}

	private static void Register()
	{
		ZNetScene instance = ZNetScene.instance;
		if (instance == null || instance == _registeredScene)
		{
			return;
		}
		PieceTable pieceTable = PieceManager.Instance.GetPieceTable("_DirtyHoePieceTable");
		GameObject gameObject = ((pieceTable == null) ? null : pieceTable.m_pieces.Find((GameObject gameObject3) => gameObject3 != null && gameObject3.name == "mm_place_rock_01"));
		Piece piece = ((gameObject == null) ? null : gameObject.GetComponent<Piece>());
		if (piece == null)
		{
			return;
		}
		Dictionary<string, ItemDrop> dictionary = new Dictionary<string, ItemDrop>(StringComparer.Ordinal);
		foreach (string item in new HashSet<string>(CostItems.Values) { "Stone" })
		{
			ItemDrop itemDrop = FindItem(instance, item);
			if (itemDrop == null)
			{
				return;
			}
			dictionary[item] = itemDrop;
		}
		pieceTable.m_pieces.RemoveAll((GameObject gameObject3) => gameObject3 == null || (gameObject3.name.StartsWith("mm_place_", StringComparison.Ordinal) && Prefabs.ContainsKey(gameObject3.name)));
		foreach (GameObject value in Prefabs.Values)
		{
			if (value != null)
			{
				UnityEngine.Object.Destroy(value);
			}
		}
		Prefabs.Clear();
		int num = 0;
		List<string> list = new List<string>();
		string[] prefabNames = PrefabNames;
		foreach (string text in prefabNames)
		{
			GameObject gameObject2 = FindVanilla(instance, text);
			if (gameObject2 == null)
			{
				list.Add(text);
				continue;
			}
			try
			{
				if (AddToTable(instance, pieceTable, CreateRock(gameObject2, piece, CostItemFor(dictionary, text))))
				{
					num++;
				}
			}
			catch (Exception ex)
			{
				AllInOnePlugin.Log.LogWarning("[MyDirtyHoe] Skipped rock '" + text + "': " + ex.Message);
			}
		}
		MoveBeforeRocks(pieceTable, FirstPieces);
		MoveToEnd(pieceTable, LastPieces);
		_registeredScene = instance;
		LandscapeTools.Invalidate();
		if (!Settings.Dedicated) ApplyHd();
		AllInOnePlugin.Log.LogInfo("[MyDirtyHoe] Added " + num + " rocks to the Landscaping category");
		if (list.Count > 0)
		{
			AllInOnePlugin.Log.LogWarning("[MyDirtyHoe] Vanilla rocks not found, so they have no piece: " + string.Join(", ", list));
		}
	}

	private static void MoveBeforeRocks(PieceTable table, string[] names)
	{
		List<GameObject> list = new List<GameObject>();
		foreach (string name in names)
		{
			GameObject gameObject = table.m_pieces.Find((GameObject piece) => piece != null && piece.name == name);
			if (gameObject != null)
			{
				list.Add(gameObject);
			}
		}
		table.m_pieces.RemoveAll(list.Contains);
		int num = table.m_pieces.FindIndex((GameObject piece) => piece != null && Prefabs.ContainsKey(piece.name));
		table.m_pieces.InsertRange((num < 0) ? table.m_pieces.Count : num, list);
	}

	private static void MoveToEnd(PieceTable table, string[] names)
	{
		foreach (string name in names)
		{
			GameObject gameObject = table.m_pieces.Find((GameObject piece) => piece != null && piece.name == name);
			if (gameObject != null)
			{
				table.m_pieces.Remove(gameObject);
				table.m_pieces.Add(gameObject);
			}
		}
	}

	internal static void ApplyHd()
	{
		ZNetScene instance = ZNetScene.instance;
		if (instance == null)
		{
			return;
		}
		bool value = LandscapeSettings.hdTextures.Value;
		foreach (GameObject prefab in instance.m_prefabs)
		{
			if (prefab != null && prefab.name.StartsWith("mm_place_", StringComparison.Ordinal))
			{
				HdTextures.Apply(prefab, value, "assets/gameobject/hd/rocks/");
			}
		}
		Piece[] array = UnityEngine.Object.FindObjectsByType<Piece>(FindObjectsSortMode.None);
		foreach (Piece piece in array)
		{
			if (Utils.GetPrefabName(piece.gameObject).StartsWith("mm_place_", StringComparison.Ordinal))
			{
				HdTextures.Apply(piece.gameObject, value, "assets/gameobject/hd/rocks/");
			}
		}
	}

	internal static void ApplyStation()
	{
		foreach (GameObject value in Prefabs.Values)
		{
			AddPrefabs.ApplyPavingStation(value);
		}
	}

	private static bool AddToTable(ZNetScene scene, PieceTable table, GameObject prefab)
	{
		if (!RegisterInZNetScene(scene, prefab))
		{
			AllInOnePlugin.Log.LogWarning("[MyDirtyHoe] Rock prefab name clash: " + prefab.name);
			UnityEngine.Object.Destroy(prefab);
			return false;
		}
		Prefabs[prefab.name] = prefab;
		table.m_pieces.Add(prefab);
		return true;
	}

	private static GameObject FindVanilla(ZNetScene scene, string name)
	{
		GameObject prefab = scene.GetPrefab(name);
		if (!(prefab != null) || !(prefab.GetComponent<ZNetView>() != null))
		{
			return null;
		}
		return prefab;
	}

	private static ItemDrop CostItemFor(Dictionary<string, ItemDrop> costItems, string prefabName)
	{
		if (!CostItems.TryGetValue(prefabName, out var value))
		{
			value = "Stone";
		}
		if (!costItems.TryGetValue(value, out var value2))
		{
			return null;
		}
		return value2;
	}

	private static ItemDrop FindItem(ZNetScene scene, string name)
	{
		GameObject prefab = scene.GetPrefab(name);
		if (!(prefab == null))
		{
			return prefab.GetComponent<ItemDrop>();
		}
		return null;
	}

	private static GameObject CreateRock(GameObject vanilla, Piece template, ItemDrop costItem)
	{
		GameObject gameObject = UnityEngine.Object.Instantiate(vanilla, Root, worldPositionStays: false);
		gameObject.name = "mm_place_" + vanilla.name;
		DestroyAll<LodFadeInOut>(gameObject);
		DestroyAll<StaticPhysics>(gameObject);
		DestroyAll<ZSyncTransform>(gameObject);
		DestroyAll<Rigidbody>(gameObject);
		DestroyAll<Piece>(gameObject);
		DestroyForeign(gameObject);
		gameObject.GetComponent<ZNetView>().m_persistent = true;
		LandscapeScale.EnableScaleSync(gameObject);
		Piece piece = gameObject.AddComponent<Piece>();
		piece.m_name = "$piece_hoe_rock_" + vanilla.name.ToLowerInvariant();
		piece.m_description = "$piece_hoe_rock_desc";
		piece.m_icon = Settings.Dedicated ? template.m_icon : IconFor(vanilla) ?? template.m_icon;
		piece.m_category = template.m_category;
		piece.m_enabled = true;
		piece.m_groundPiece = true;
		piece.m_canRotate = true;
		piece.m_canBeRemoved = false;
		piece.m_placeEffect = template.m_placeEffect;
		SetDestroyedEffect(gameObject);
		AddPrefabs.ApplyPavingStation(gameObject);
		piece.m_resources = ((costItem == null) ? new Piece.Requirement[0] : new Piece.Requirement[1]
		{
			new Piece.Requirement
			{
				m_resItem = costItem,
				m_amount = ResourceCost(vanilla),
				m_recover = true
			}
		});
		return gameObject;
	}

	private static void SetDestroyedEffect(GameObject prefab)
	{
		EffectList pickableDestroy = AddPrefabs.pickableDestroy;
		if (pickableDestroy != null)
		{
			Destructible[] componentsInChildren = prefab.GetComponentsInChildren<Destructible>(includeInactive: true);
			for (int i = 0; i < componentsInChildren.Length; i++)
			{
				componentsInChildren[i].m_destroyedEffect = pickableDestroy;
			}
			MineRock[] componentsInChildren2 = prefab.GetComponentsInChildren<MineRock>(includeInactive: true);
			for (int i = 0; i < componentsInChildren2.Length; i++)
			{
				componentsInChildren2[i].m_destroyedEffect = pickableDestroy;
			}
			MineRock5[] componentsInChildren3 = prefab.GetComponentsInChildren<MineRock5>(includeInactive: true);
			for (int i = 0; i < componentsInChildren3.Length; i++)
			{
				componentsInChildren3[i].m_destroyedEffect = pickableDestroy;
			}
			WearNTear[] componentsInChildren4 = prefab.GetComponentsInChildren<WearNTear>(includeInactive: true);
			for (int i = 0; i < componentsInChildren4.Length; i++)
			{
				componentsInChildren4[i].m_destroyedEffect = pickableDestroy;
			}
		}
	}

	private static Sprite IconFor(GameObject vanilla)
	{
		if (Icons.TryGetValue(vanilla.name, out var value) && value != null)
		{
			return value;
		}
		try
		{
			value = RenderManager.Instance.Render(new RenderManager.RenderRequest(vanilla)
			{
				Rotation = RenderManager.IsometricRotation,
				UseCache = true
			});
		}
		catch (Exception ex)
		{
			AllInOnePlugin.Log.LogWarning("[MyDirtyHoe] Could not render an icon for '" + vanilla.name + "': " + ex.Message);
			value = null;
		}
		Icons[vanilla.name] = value;
		return value;
	}

	private static int ResourceCost(GameObject prefab)
	{
		Matrix4x4 worldToLocalMatrix = prefab.transform.worldToLocalMatrix;
		Bounds bounds = default(Bounds);
		bool flag = false;
		MeshFilter[] componentsInChildren = prefab.GetComponentsInChildren<MeshFilter>();
		foreach (MeshFilter meshFilter in componentsInChildren)
		{
			Mesh sharedMesh = meshFilter.sharedMesh;
			if (sharedMesh == null)
			{
				continue;
			}
			Matrix4x4 matrix4x = worldToLocalMatrix * meshFilter.transform.localToWorldMatrix;
			Vector3 center = sharedMesh.bounds.center;
			Vector3 extents = sharedMesh.bounds.extents;
			for (int j = 0; j < 8; j++)
			{
				Vector3 point = center + Vector3.Scale(extents, new Vector3(((j & 1) == 0) ? (-1f) : 1f, ((j & 2) == 0) ? (-1f) : 1f, ((j & 4) == 0) ? (-1f) : 1f));
				Vector3 vector = matrix4x.MultiplyPoint3x4(point);
				if (flag)
				{
					bounds.Encapsulate(vector);
					continue;
				}
				bounds = new Bounds(vector, Vector3.zero);
				flag = true;
			}
		}
		if (!flag)
		{
			return 25;
		}
		float f = bounds.size.x * bounds.size.y * bounds.size.z;
		return Mathf.Clamp(Mathf.RoundToInt(1.75f * Mathf.Pow(f, 0.74f)), 1, 50);
	}

	private static bool RegisterInZNetScene(ZNetScene scene, GameObject prefab)
	{
		int stableHashCode = prefab.name.GetStableHashCode();
		if (scene.m_namedPrefabs.TryGetValue(stableHashCode, out var value))
		{
			return value == prefab;
		}
		if (!scene.m_prefabs.Contains(prefab))
		{
			scene.m_prefabs.Add(prefab);
		}
		scene.m_namedPrefabs.Add(stableHashCode, prefab);
		return true;
	}

	private static void DestroyForeign(GameObject root)
	{
		MonoBehaviour[] componentsInChildren = root.GetComponentsInChildren<MonoBehaviour>(includeInactive: true);
		foreach (MonoBehaviour monoBehaviour in componentsInChildren)
		{
			if (monoBehaviour != null && ForeignComponents.Contains(monoBehaviour.GetType().FullName))
			{
				UnityEngine.Object.DestroyImmediate(monoBehaviour);
			}
		}
	}

	private static void DestroyAll<T>(GameObject root) where T : Component
	{
		T[] componentsInChildren = root.GetComponentsInChildren<T>(includeInactive: true);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			UnityEngine.Object.DestroyImmediate(componentsInChildren[i]);
		}
	}
}
