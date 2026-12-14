using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using Jotunn;
using Jotunn.Configs;
using Jotunn.Entities;
using Jotunn.Managers;
using Jotunn.Utils;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace AllInOne.TerrainTools;

// Integrated from MagicMike's MyDirtyHoe 2.4.7. The original item, prefab and save IDs are retained.
internal static partial class LandscapeTools
{
	internal const string PluginGUID = "MagicMike.MyDirtyHoe";
	internal static ConfigFile ConfigFile => Settings.File;
	internal static bool Enabled => Settings.Ready && LandscapeSettings.modEnabled.Value;
	public static AssetBundle dirtyhoe;

	public static string dirtyhoeBundle = "mydirtyhoe";

	private static bool pending = true;

	public static CustomStatusEffect _hoeStamina;

	public static float lastOriginalRadius;

	public static float lastModdedRadius;

	public static float lastTotalDelta;

	private static readonly Dictionary<string, float> savedDeltas = new Dictionary<string, float>();

	private static string activePieceName;

	private static GameObject activeGhost;

	private static Player deltasLoadedFor;

	private const string SavedRadiiKey = SaveKeys.HoeRadii;

	private static class PlayerAccess
	{
		internal static readonly AccessTools.FieldRef<Player, PieceTable> BuildPieces =
			AccessTools.FieldRefAccess<Player, PieceTable>("m_buildPieces");
		internal static readonly AccessTools.FieldRef<Player, GameObject> Ghost =
			AccessTools.FieldRefAccess<Player, GameObject>("m_placementGhost");
		internal static readonly MethodInfo UpdateEffects = AccessTools.Method(typeof(Humanoid), "UpdateEquipmentStatusEffects");
	}

	internal static bool Square = true;

	private const float HotkeyRepeatInterval = 0.1f;

	private static float nextHotkeyStep;

	public static KeyboardShortcut GetHotKey()
	{
		return LandscapeSettings.hotKey.Value;
	}

	public static float GetHotKeyRadius()
	{
		return LandscapeSettings.hotKeyRadius.Value;
	}

	public static KeyCode GetToolModKey()
	{
		return LandscapeSettings.modKey.Value;
	}

	public static float GetToolRadius()
	{
		return LandscapeSettings.toolRadius.Value;
	}

	public static float Min()
	{
		if (!Enabled || !LandscapeSettings.enableHeightmap.Value)
		{
			return -8f;
		}
		return LandscapeSettings.MinHeight.Value;
	}

	public static float Max()
	{
		if (!Enabled || !LandscapeSettings.enableHeightmap.Value)
		{
			return 8f;
		}
		return LandscapeSettings.MaxHeight.Value;
	}

	public static float MinAbs()
	{
		return Math.Abs(Min());
	}

	internal static void Initialize(AllInOnePlugin plugin)
	{
		LandscapeSettings.InitConfigs();
		LoadAssetBundle();
		LoadAssets();
		LoadStatusEffect();
		LoadHoeTable();
		PrefabManager.OnVanillaPrefabsAvailable += LoadTablePrefabs;
		PieceManager.OnPiecesRegistered += OnRegistered;
		if (Settings.Dedicated) return;
		AddCommands();
		FarmGrid.SetupConfigurations();
	}

	private static void OnRegistered()
	{
		PlantingCategory.Register();
		Refresh();
	}

	internal static void Shutdown()
	{
		PieceManager.OnPiecesRegistered -= OnRegistered;
		PrefabManager.OnVanillaPrefabsAvailable -= LoadTablePrefabs;
		RestoreCosts();
		ResetTools();
	}

	private static void ResetTools()
	{
		LandscapeScale.Reset();
		HeightLock.Reset();
		RampTool.Dispose();
		RoadTool.Dispose();
		WallTool.Dispose();
		MoatTool.Dispose();
		RiverTool.Dispose();
		RiverSound.Dispose();
		TerrainUndo.Clear();
		PlantUndo.Clear();
		deltasLoadedFor = null;
		savedDeltas.Clear();
		activePieceName = null;
		activeGhost = null;
		lastTotalDelta = lastModdedRadius = lastOriginalRadius = 0;
	}

	internal static void Tick()
	{
		Poll();
		if (Settings.Dedicated || !Enabled || !ZNetScene.instance || !Player.m_localPlayer) return;
		bool rampPlacing = RampTool.IsPlacing || RoadTool.IsPlacing || WallTool.IsPlacing || MoatTool.IsPlacing || RiverTool.IsPlacing;
		Clutter_Patches.RecordPlaceClick();
		PlantUndo.Update();
		RoadTravel.Update();
		HeightLock.Update();
		LandscapeScale.Update();
		if (LandscapeSettings.enableRamp.Value || LandscapeSettings.enableTerrace.Value)
		{
			RampTool.Update();
		}
		if (LandscapeSettings.enableRoad.Value)
		{
			RoadTool.Update();
		}
		if (LandscapeSettings.enableWall.Value)
		{
			WallTool.Update();
		}
		if (LandscapeSettings.enableMoat.Value)
		{
			MoatTool.Update();
		}
		if (LandscapeSettings.enableRiver.Value)
		{
			RiverTool.Update();
			RiverSound.Update();
		}

		CheckResetHotkey();
		if (!Selection_Patches.IsUsingHoe(Player.m_localPlayer) || Hud.IsPieceSelectionVisible())
		{
			StashActivePiece();
			if (lastOriginalRadius != 0f)
			{
				lastOriginalRadius = 0f;
				lastModdedRadius = 0f;
				ResetGhostScale();
			}
		}
		else
		{
			SyncSelectedPiece();
		}
		if (activePieceName != null && !TerrainReset_Patches.IgnoreKeyPresses())
		{
			CheckShapeHotkey();
			CheckHdHotkey();
			CheckUndoHotkey(rampPlacing);
			if (LandscapeSettings.useScrollWheel.Value && (LandscapeSettings.scrollModKey.Value == KeyCode.None || Input.GetKey(LandscapeSettings.scrollModKey.Value)) && Input.mouseScrollDelta.y != 0f)
			{
				SetRadius(Input.mouseScrollDelta.y * LandscapeSettings.scrollWheelScale.Value);
			}
			else if (Input.GetKey(LandscapeSettings.increaseHotKey.Value))
			{
				StepRadius(LandscapeSettings.hotkeyScale.Value);
			}
			else if (Input.GetKey(LandscapeSettings.decreaseHotKey.Value))
			{
				StepRadius(0f - LandscapeSettings.hotkeyScale.Value);
			}
		}
	}

	private static void CheckResetHotkey()
	{
		KeyboardShortcut hotKey = GetHotKey();
		if (LandscapeTools.Enabled && hotKey.MainKey != KeyCode.None && (bool)Player.m_localPlayer && !TerrainReset_Patches.IgnoreKeyPresses() && TerrainReset_Patches.CheckShortcutDown(hotKey))
		{
			var centre = Player.m_localPlayer.transform.position;
			var radius = GetHotKeyRadius();
			HoeAuthority.Run(HoeAuthority.Operation.Reset, centre, radius, () =>
			{
				int count = TerrainReset_Patches.ResetTerrain(centre, radius, LandscapeSettings.resetShape.Value == LandscapeSettings.Shape.Square);
				Player.m_localPlayer.Message(MessageHud.MessageType.TopLeft, Loc.T("MyDirtyHoeMod.Reset_terrain_changes", count));
			});
		}
	}

	private static void CheckShapeHotkey()
	{
		KeyboardShortcut value = LandscapeSettings.shapeHotKey.Value;
		if (value.MainKey != KeyCode.None && TerrainReset_Patches.CheckShortcutDown(value))
		{
			LandscapeSettings.Shape shape = ((LandscapeSettings.toolShape.Value != LandscapeSettings.Shape.Square) ? LandscapeSettings.Shape.Square : LandscapeSettings.Shape.Circle);
			LandscapeSettings.toolShape.Value = shape;
			LandscapeSettings.raiseShape.Value = shape;
			LandscapeSettings.resetShape.Value = shape;
			UpdateHoeSettings();

			string text = RampText.Get((shape == LandscapeSettings.Shape.Square) ? "hoe_shape_square" : "hoe_shape_circle");
			Player.m_localPlayer.Message(MessageHud.MessageType.Center, RampText.Get("hoe_shape_changed", text));
		}
	}

	private static void CheckHdHotkey()
	{
		KeyboardShortcut value = LandscapeSettings.hdHotKey.Value;
		if (value.MainKey != KeyCode.None && TerrainReset_Patches.CheckShortcutDown(value))
		{
			LandscapeSettings.hdTextures.Value = !LandscapeSettings.hdTextures.Value;

			Player.m_localPlayer.Message(MessageHud.MessageType.Center, RampText.Get(LandscapeSettings.hdTextures.Value ? "hoe_hd_on" : "hoe_hd_off"));
		}
	}

	private static void CheckUndoHotkey(bool rampPlacing)
	{
		KeyboardShortcut value = LandscapeSettings.undoHotKey.Value;
		if (!(value.MainKey == KeyCode.None || rampPlacing) && TerrainReset_Patches.CheckShortcutDown(value))
		{
			if (TerrainUndo.Count == 0)
			{
				Player.m_localPlayer.Message(MessageHud.MessageType.Center, RampText.Get("hoe_undo_empty"));
			}
			else TerrainUndo.RequestUndo();
		}
	}

	private static void StashActivePiece()
	{
		if (activePieceName != null)
		{
			savedDeltas[activePieceName] = lastTotalDelta;
			activePieceName = null;
		}
		activeGhost = null;
		lastTotalDelta = 0f;
	}

	private static void SyncSelectedPiece()
	{
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer != deltasLoadedFor)
		{
			LoadDeltas(localPlayer);
		}
		Piece piece = PlayerAccess.BuildPieces(localPlayer)?.GetSelectedPiece();
		string text = ((piece != null) ? piece.gameObject.name : null);
		GameObject gameObject = PlayerAccess.Ghost(localPlayer);
		if (!(text == activePieceName) || !(gameObject == activeGhost))
		{
			if (text != activePieceName)
			{
				StashActivePiece();
				activePieceName = text;
				lastTotalDelta = ((text != null && savedDeltas.TryGetValue(text, out var value)) ? value : 0f);
			}
			activeGhost = gameObject;
			lastOriginalRadius = 0f;
			lastModdedRadius = 0f;
			if (text != null && lastTotalDelta != 0f)
			{
				SetRadius(0f);
			}
		}
	}

	private static void LoadDeltas(Player player)
	{
		deltasLoadedFor = player;
		savedDeltas.Clear();
		activePieceName = null;
		activeGhost = null;
		if (!player.m_customData.TryGetValue(SaveKeys.HoeRadii, out var value) || string.IsNullOrEmpty(value))
		{
			return;
		}
		string[] array = value.Split(new char[1] { ';' });
		foreach (string text in array)
		{
			int num = text.LastIndexOf('=');
			if (num > 0 && float.TryParse(text.Substring(num + 1), NumberStyles.Float, CultureInfo.InvariantCulture, out var result) && !float.IsNaN(result) && !float.IsInfinity(result))
			{
				savedDeltas[text.Substring(0, num)] = result;
			}
		}
	}

	private static void SaveDeltas(Player player)
	{
		if (activePieceName != null)
		{
			savedDeltas[activePieceName] = lastTotalDelta;
		}
		StringBuilder stringBuilder = new StringBuilder();
		foreach (KeyValuePair<string, float> savedDelta in savedDeltas)
		{
			if (savedDelta.Value != 0f)
			{
				if (stringBuilder.Length > 0)
				{
					stringBuilder.Append(';');
				}
				stringBuilder.Append(savedDelta.Key).Append('=').Append(savedDelta.Value.ToString("R", CultureInfo.InvariantCulture));
			}
		}
		if (stringBuilder.Length > 0)
		{
			player.m_customData[SaveKeys.HoeRadii] = stringBuilder.ToString();
		}
		else
		{
			player.m_customData.Remove(SaveKeys.HoeRadii);
		}
	}

	private static void StepRadius(float delta)
	{
		if (!(Time.time < nextHotkeyStep))
		{
			nextHotkeyStep = Time.time + 0.1f;
			SetRadius(delta);
		}
	}

	private static void ResetGhostScale()
	{
		if ((bool)Player.m_localPlayer)
		{
			Transform transform = PlayerAccess.Ghost(Player.m_localPlayer)?.transform.Find("_GhostOnly");
			if (transform != null)
			{
				transform.localScale = Vector3.one;
			}
		}
	}

	public static void LoadAssetBundle()
	{
		dirtyhoe = LoadBundleFromResources(dirtyhoeBundle);
		if (dirtyhoe == null)
		{
			AllInOnePlugin.Log.LogError("Failed to load asset bundle with name: " + dirtyhoeBundle);
		}
	}

	private static AssetBundle LoadBundleFromResources(string bundleName)
	{
		byte[] array = ReadResource(bundleName);
		if (array == null)
		{
			return null;
		}
		return AssetBundle.LoadFromMemory(array);
	}

	private static byte[] ReadResource(string nameEnd)
	{
		Assembly executingAssembly = Assembly.GetExecutingAssembly();
		string text = null;
		string[] manifestResourceNames = AllInOne.CommunityPatch.PackAssets.ResourcesFor(executingAssembly);
		foreach (string text2 in manifestResourceNames)
		{
			if (text2.EndsWith(nameEnd, StringComparison.Ordinal))
			{
				text = text2;
				break;
			}
		}
		if (text == null)
		{
			return null;
		}
		using Stream stream = executingAssembly.GetManifestResourceStream(text);
		if (stream == null)
		{
			return null;
		}
		byte[] array = new byte[stream.Length];
		int num;
		for (int j = 0; j < array.Length; j += num)
		{
			num = stream.Read(array, j, array.Length - j);
			if (num <= 0)
			{
				break;
			}
		}
		return array;
	}

	internal static Sprite LoadBundleIcon(string assetName)
	{
		if (dirtyhoe == null)
		{
			return null;
		}
		string[] array = new string[2]
		{
			assetName,
			assetName + ".png"
		};
		foreach (string text in array)
		{
			Sprite sprite = dirtyhoe.LoadAsset<Sprite>(text);
			if (sprite != null)
			{
				return sprite;
			}
		}
		Texture2D texture2D = dirtyhoe.LoadAsset<Texture2D>(assetName);
		if (texture2D != null)
		{
			return Sprite.Create(texture2D, new Rect(0f, 0f, texture2D.width, texture2D.height), new Vector2(0.5f, 0.5f));
		}
		return null;
	}

	public static void LoadAssets()
	{
		GameObject itemPrefab = dirtyhoe.LoadAsset<GameObject>("mm_stone");
		ItemManager.Instance.AddItem(new CustomItem(itemPrefab, fixReference: true));
	}

	public static void LoadStatusEffect()
	{
		_hoeStamina = new CustomStatusEffect(dirtyhoe.LoadAsset<SE_Stats>("SE_Hoe_Stamina"), fixReference: false);
		ItemManager.Instance.AddStatusEffect(_hoeStamina);
	}

	private static void AddCommands()
	{
		CommandManager.Instance.AddConsoleCommand(new RemoveForestry());
		CommandManager.Instance.AddConsoleCommand(new RemovePieces());
	}

	private static void LoadHoeTable()
	{
		PieceTableConfig pieceTableConfig = new PieceTableConfig();
		pieceTableConfig.CanRemovePieces = true;
		pieceTableConfig.GuessUsage = false;
		PieceManager.Instance.AddPieceTable(new CustomPieceTable(dirtyhoe, "_DirtyHoePieceTable", pieceTableConfig));
		LoadHoeTool();
	}

	private static void LoadHoeTool()
	{
		GameObject gameObject = dirtyhoe.LoadAsset<GameObject>("DirtyHoe");
		CustomItem customItem = new CustomItem(gameObject, fixReference: true, new ItemConfig
		{
			Amount = 1,
			CraftingStation = "piece_workbench",
			RepairStation = "piece_workbench",
			MinStationLevel = 1,
			Requirements = new RequirementConfig[2]
			{
				new RequirementConfig
				{
					Item = "Wood",
					Amount = 1,
					AmountPerLevel = 1
				},
				new RequirementConfig
				{
					Item = "Stone",
					Amount = 1,
					AmountPerLevel = 1
				}
			}
		});
		if (LandscapeSettings.durabilityDrain.Value)
		{
			gameObject.GetComponent<ItemDrop>().m_itemData.m_shared.m_useDurabilityDrain = 1f;
		}
		if (LandscapeSettings.staminaUsage.Value)
		{
			gameObject.GetComponent<ItemDrop>().m_itemData.m_shared.m_attack.m_attackStamina = 5f;
		}
		ApplyHoeStatusEffect(gameObject);
		ItemManager.Instance.AddItem(customItem);
	}

	private static void LoadTablePrefabs()
	{
		try
		{
			AddPrefabs.LoadPrefabs();
		}
		catch (Exception ex)
		{
			AllInOnePlugin.Log.LogError("Exception caught while loading Hoe Table Prefabs: " + ex);
		}
		finally
		{
			PrefabManager.OnVanillaPrefabsAvailable -= LoadTablePrefabs;
		RestoreCosts();
		}
	}

	public static bool IsHeadless()
	{
		return Settings.Dedicated || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null;
	}

	public static void SetRadius(float delta)
	{
		Piece piece = PlayerAccess.BuildPieces(Player.m_localPlayer)?.GetSelectedPiece();
		if ((object)piece == null || TerrainReset_Patches.UsesConfigRadius(piece))
		{
			return;
		}
		TerrainOp terrainOp = piece?.gameObject.GetComponent<TerrainOp>();
		if (!TerrainOP_Registry_Patches.IsOurs(terrainOp))
		{
			terrainOp = null;
		}
		ClutterBrush clutterBrush = piece?.gameObject.GetComponent<ClutterBrush>();
		if (terrainOp == null && clutterBrush == null)
		{
			return;
		}
		float num = 0f;
		lastTotalDelta += delta;
		if (lastOriginalRadius == 0f)
		{
			if (clutterBrush != null)
			{
				num = clutterBrush.BaseRadius;
			}
			if (terrainOp != null && terrainOp.m_settings.m_level && num < terrainOp.m_settings.m_levelRadius)
			{
				num = terrainOp.m_settings.m_levelRadius;
			}
			if (terrainOp != null && terrainOp.m_settings.m_raise && num < terrainOp.m_settings.m_raiseRadius)
			{
				num = terrainOp.m_settings.m_raiseRadius;
			}
			if (terrainOp != null && terrainOp.m_settings.m_smooth && num < terrainOp.m_settings.m_smoothRadius)
			{
				num = terrainOp.m_settings.m_smoothRadius;
			}
			if (terrainOp != null && terrainOp.m_settings.m_paintCleared && num < terrainOp.m_settings.m_paintRadius)
			{
				num = terrainOp.m_settings.m_paintRadius;
			}
			lastOriginalRadius = num;
		}
		float b;
		if (clutterBrush != null)
		{
			lastTotalDelta = Mathf.Clamp(lastTotalDelta, 0.5f - clutterBrush.BaseRadius, 20f - clutterBrush.BaseRadius);
			b = clutterBrush.CurrentRadius;
		}
		else
		{
			if (lastOriginalRadius > 0f)
			{
				lastTotalDelta = Mathf.Clamp(lastTotalDelta, -lastOriginalRadius, 256f - lastOriginalRadius);
			}
			b = Mathf.Max(lastOriginalRadius + lastTotalDelta, 0f);
		}
		float a = lastModdedRadius;
		lastModdedRadius = b;
		if (delta != 0f && lastOriginalRadius > 0f && !Mathf.Approximately(a, b))
		{
			Player.m_localPlayer.Message(MessageHud.MessageType.Center, RampText.Get("hoe_radius_changed", b.ToString("0.0")));
		}
		if (delta != 0f)
		{
			SaveDeltas(Player.m_localPlayer);
		}
		if (lastOriginalRadius > 0f && lastModdedRadius > 0f)
		{
			Transform transform = PlayerAccess.Ghost(Player.m_localPlayer)?.transform.Find("_GhostOnly");
			if (transform != null)
			{
				transform.localScale = new Vector3(lastModdedRadius / lastOriginalRadius, lastModdedRadius / lastOriginalRadius, lastModdedRadius / lastOriginalRadius);
			}
		}
	}

	internal static void ApplyHoeStatusEffect(GameObject prefab)
	{
		ItemDrop itemDrop = ((prefab != null) ? prefab.GetComponent<ItemDrop>() : null);
		if (!(itemDrop == null))
		{
			ApplyHoeStatusEffect(itemDrop.m_itemData);
		}
	}

	internal static void ApplyHoeStatusEffect(Humanoid humanoid)
	{
		if (humanoid == null)
		{
			return;
		}
		ItemDrop.ItemData[] array = new ItemDrop.ItemData[2] { humanoid.RightItem, humanoid.LeftItem };
		foreach (ItemDrop.ItemData itemData in array)
		{
			if (itemData != null && itemData.m_dropPrefab != null && itemData.m_dropPrefab.name == "DirtyHoe")
			{
				ApplyHoeStatusEffect(itemData);
			}
		}
	}

	private static void ApplyHoeStatusEffect(ItemDrop.ItemData item)
	{
		item.m_shared.m_equipStatusEffect = ((Enabled && LandscapeSettings.enableSE.Value && _hoeStamina != null) ? _hoeStamina.StatusEffect : null);
	}

	private static void RefreshEquipmentStatusEffects(Humanoid humanoid)
	{
		if (humanoid != null)
		{
			PlayerAccess.UpdateEffects?.Invoke(humanoid, null);
		}
	}

	private static void UpdateHoeSettings()
	{
		Square = LandscapeSettings.toolShape.Value != LandscapeSettings.Shape.Circle;
		string[] array = new string[3] { "mm_flatten", "mm_cultivate_flatten", "mm_paved_flatten" };
		foreach (string text in array)
		{
			TerrainOp terrainOp = PrefabManager.Instance.GetPrefab(text)?.GetComponent<TerrainOp>();
			if (terrainOp != null)
			{
				terrainOp.m_settings.m_square = Square;
			}
		}
		TerrainOp terrainOp2 = PrefabManager.Instance.GetPrefab("mm_raise")?.GetComponent<TerrainOp>();
		if (terrainOp2 != null)
		{
			terrainOp2.m_settings.m_square = LandscapeSettings.raiseShape.Value == LandscapeSettings.Shape.Square;
		}
		GameObject prefab = PrefabManager.Instance.GetPrefab("DirtyHoe");
		if (prefab != null)
		{
			if (LandscapeSettings.durabilityDrain.Value)
			{
				prefab.GetComponent<ItemDrop>().m_itemData.m_shared.m_useDurabilityDrain = 1f;
			}
			else
			{
				prefab.GetComponent<ItemDrop>().m_itemData.m_shared.m_useDurabilityDrain = 0f;
			}
			if (LandscapeSettings.staminaUsage.Value)
			{
				prefab.GetComponent<ItemDrop>().m_itemData.m_shared.m_attack.m_attackStamina = 5f;
			}
			else
			{
				prefab.GetComponent<ItemDrop>().m_itemData.m_shared.m_attack.m_attackStamina = 0f;
			}
			ApplyHoeStatusEffect(prefab);
			if (!Settings.Dedicated) RefreshEquipmentStatusEffects(Player.m_localPlayer);
			array = new string[8] { "mm_paved_smooth", "mm_paved_flatten", "mm_paint_paved", "mm_place_stone", "mm_place_rock_01", "mm_place_rock_02", "mm_place_pond_01", "mm_place_pond_02" };
			foreach (string text2 in array)
			{
				AddPrefabs.ApplyPavingStation(PrefabManager.Instance.GetPrefab(text2));
			}
			RockBootstrap.ApplyStation();
		}
	}
}
