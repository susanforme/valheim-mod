using System;
using System.Collections.Generic;
using Jotunn;
using Jotunn.Managers;
using UnityEngine;

namespace AllInOne.TerrainTools;

internal static class ClutterBootstrap
{
	internal const string PiecePrefix = "mm_clutter_";

	internal const string EraserName = "mm_clutter_clear";

	internal const string ForestryName = "mm_clear_forestry";

	internal const string TableName = "_DirtyHoePieceTable";

	private const string TemplatePieceName = "mm_paint_grass";

	private const string EraserIconName = "mm_clear_paint";

	private const float RetryInterval = 2f;

	private const float FastRetryWindow = 10f;

	private const float FallbackRadius = 2f;

	private static readonly Dictionary<string, GameObject> Prefabs = new Dictionary<string, GameObject>(StringComparer.Ordinal);

	private static readonly List<string> MissingIcons = new List<string>();

	private static GameObject _root;

	private static GameObject _eraser;

	private static GameObject _forestry;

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
				_root = new GameObject("MyDirtyHoe_ClutterPrefabs");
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
			AllInOnePlugin.Log.LogError("[MyDirtyHoe] Could not add the clutter brushes: " + ex);
		}
	}

	private static void Register()
	{
		ZNetScene instance = ZNetScene.instance;
		if (instance == null || instance == _registeredScene)
		{
			return;
		}
		PebbleClear.Register(instance);
		bool flag = IsDedicatedServer();
		if (!flag && !ClutterCatalog.EnsureLoaded())
		{
			return;
		}
		PieceTable pieceTable = PieceManager.Instance.GetPieceTable("_DirtyHoePieceTable");
		GameObject gameObject = ((pieceTable == null) ? null : pieceTable.m_pieces.Find((GameObject gameObject3) => gameObject3 != null && gameObject3.name == "mm_paint_grass"));
		Piece piece = ((gameObject == null) ? null : gameObject.GetComponent<Piece>());
		if (piece == null)
		{
			return;
		}
		float baseRadius = BaseRadiusOf(gameObject);
		int num = 0;
		string[] allPrefabNames = ClutterCatalog.AllPrefabNames;
		foreach (string text in allPrefabNames)
		{
			if (!Prefabs.TryGetValue(text, out var value) || value == null)
			{
				try
				{
					value = CreateBrush(text, piece, baseRadius);
				}
				catch (Exception ex)
				{
					AllInOnePlugin.Log.LogWarning("[MyDirtyHoe] Skipped clutter '" + text + "': " + ex.Message);
					continue;
				}
				Prefabs[text] = value;
			}
			ClutterDefinition definition;
			if (!RegisterInZNetScene(value))
			{
				AllInOnePlugin.Log.LogWarning("[MyDirtyHoe] Clutter prefab name clash: " + value.name);
			}
			else if (flag || ClutterCatalog.TryGet(text, out definition))
			{
				AddToTable(pieceTable, value);
				num++;
			}
		}
		if (_eraser == null)
		{
			_eraser = CreateEraser(piece, baseRadius);
		}
		MoveToEnd(pieceTable, _eraser);
		if (_forestry == null) _forestry = CreateForestryBrush(piece, baseRadius);
		MoveToEnd(pieceTable, _forestry);
		LandscapeTools.Invalidate();
		GameObject gameObject2 = pieceTable.m_pieces.Find((GameObject gameObject3) => gameObject3 != null && gameObject3.name == "mm_reset_terrain");
		if (gameObject2 != null)
		{
			MoveToEnd(pieceTable, gameObject2);
		}
		_registeredScene = instance;
		AllInOnePlugin.Log.LogInfo("[MyDirtyHoe] Added " + num + " clutter brushes to the Paint category");
		if (MissingIcons.Count > 0)
		{
			AllInOnePlugin.Log.LogInfo("[MyDirtyHoe] No icon in the asset bundle for: " + string.Join(", ", MissingIcons) + " (using the Paint icon)");
			MissingIcons.Clear();
		}
	}

	private static GameObject CreateBrush(string prefabName, Piece template, float baseRadius)
	{
		GameObject gameObject = NewPrefabObject("mm_clutter_" + prefabName);
		gameObject.AddComponent<ZNetView>().m_persistent = true;
		Piece piece = gameObject.AddComponent<Piece>();
		ConfigurePiece(piece, template);
		piece.m_name = "$clutter_" + prefabName;
		piece.m_description = "$clutter_brush_desc";
		piece.m_icon = LoadIcon(ClutterCatalog.IsBundlePrefab(prefabName) ? (prefabName + "_icon") : prefabName) ?? template.m_icon;
		SphereCollider sphereCollider = gameObject.AddComponent<SphereCollider>();
		sphereCollider.radius = 0.65f;
		sphereCollider.center = new Vector3(0f, 0.35f, 0f);
		ClutterBrush clutterBrush = gameObject.AddComponent<ClutterBrush>();
		clutterBrush.PrefabName = prefabName;
		clutterBrush.BaseRadius = baseRadius;
		gameObject.AddComponent<ClutterPatch>();
		gameObject.AddComponent<ClutterBrushGhost>();
		return gameObject;
	}

	private static GameObject CreateEraser(Piece template, float baseRadius)
	{
		GameObject gameObject = NewPrefabObject("mm_clutter_clear");
		Piece piece = gameObject.AddComponent<Piece>();
		ConfigurePiece(piece, template);
		piece.m_name = "$clutter_eraser";
		piece.m_description = "$clutter_eraser_desc";
		piece.m_icon = LoadIcon("mm_clear_paint") ?? template.m_icon;
		piece.m_canBeRemoved = false;
		ClutterBrush clutterBrush = gameObject.AddComponent<ClutterBrush>();
		clutterBrush.BaseRadius = baseRadius;
		clutterBrush.EraseMode = true;
		gameObject.AddComponent<ClutterBrushGhost>();
		return gameObject;
	}

	private static GameObject CreateForestryBrush(Piece template, float baseRadius)
	{
		GameObject gameObject = NewPrefabObject("mm_clear_forestry");
		Piece piece = gameObject.AddComponent<Piece>();
		ConfigurePiece(piece, template);
		piece.m_name = "$piece_hoe_clear_forestry";
		piece.m_description = "$piece_hoe_clear_forestry_desc";
		piece.m_icon = LoadIcon("mm_clear_forestry") ?? template.m_icon;
		piece.m_canBeRemoved = false;
		ClutterBrush clutterBrush = gameObject.AddComponent<ClutterBrush>();
		clutterBrush.BaseRadius = baseRadius;
		clutterBrush.ClearForestry = true;
		gameObject.AddComponent<ClutterBrushGhost>();
		return gameObject;
	}

	private static GameObject NewPrefabObject(string name)
	{
		GameObject gameObject = new GameObject(name);
		gameObject.transform.SetParent(Root, worldPositionStays: false);
		int num = LayerMask.NameToLayer("piece_nonsolid");
		gameObject.layer = ((num >= 0) ? num : LayerMask.NameToLayer("piece"));
		return gameObject;
	}

	private static void ConfigurePiece(Piece piece, Piece template)
	{
		piece.m_category = template.m_category;
		piece.m_usage = template.m_usage;
		piece.m_enabled = true;
		piece.m_groundPiece = true;
		piece.m_groundOnly = true;
		piece.m_allowAltGroundPlacement = true;
		piece.m_canRotate = false;
		piece.m_resources = new Piece.Requirement[0];
		if (AddPrefabs.buildCultivater != null)
		{
			piece.m_placeEffect = AddPrefabs.buildCultivater;
		}
	}

	private static Sprite LoadIcon(string assetName)
	{
		if (IsDedicatedServer())
		{
			return null;
		}
		Sprite sprite = LandscapeTools.LoadBundleIcon(assetName);
		if (sprite == null)
		{
			MissingIcons.Add(assetName);
		}
		return sprite;
	}

	private static bool RegisterInZNetScene(GameObject prefab)
	{
		ZNetScene instance = ZNetScene.instance;
		if (prefab == null || instance == null)
		{
			return false;
		}
		int stableHashCode = prefab.name.GetStableHashCode();
		if (instance.m_namedPrefabs.TryGetValue(stableHashCode, out var value))
		{
			return value == prefab;
		}
		if (!instance.m_prefabs.Contains(prefab))
		{
			instance.m_prefabs.Add(prefab);
		}
		instance.m_namedPrefabs.Add(stableHashCode, prefab);
		return true;
	}

	private static float BaseRadiusOf(GameObject paintPrefab)
	{
		TerrainOp component = paintPrefab.GetComponent<TerrainOp>();
		float num = 0f;
		if (component != null && component.m_settings != null)
		{
			TerrainOp.Settings settings = component.m_settings;
			if (settings.m_level)
			{
				num = Mathf.Max(num, settings.m_levelRadius);
			}
			if (settings.m_raise)
			{
				num = Mathf.Max(num, settings.m_raiseRadius);
			}
			if (settings.m_smooth)
			{
				num = Mathf.Max(num, settings.m_smoothRadius);
			}
			if (settings.m_paintCleared)
			{
				num = Mathf.Max(num, settings.m_paintRadius);
			}
		}
		if (!(num > 0f))
		{
			return 2f;
		}
		return num;
	}

	private static void AddToTable(PieceTable table, GameObject prefab)
	{
		if (!table.m_pieces.Exists((GameObject piece) => piece != null && piece.name == prefab.name))
		{
			table.m_pieces.Add(prefab);
		}
	}

	private static void MoveToEnd(PieceTable table, GameObject prefab)
	{
		table.m_pieces.RemoveAll((GameObject piece) => piece != null && piece.name == prefab.name);
		table.m_pieces.Add(prefab);
	}

	private static bool IsDedicatedServer()
	{
		if (ZNet.instance != null)
		{
			return ZNet.instance.IsDedicated();
		}
		return false;
	}
}
