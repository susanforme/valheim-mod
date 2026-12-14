// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System;
using System.Collections.Generic;
using System.IO;
using HarmonyLib;
using PlanBuild;
using Splatform;
using UnityEngine;

namespace AllInOne;

[HarmonyPatch(typeof(WearNTear), "HaveSupport")]
internal static class Patch_WearNTear_HaveSupport
{
	private static readonly int LegacySupportHash = SaveKeys.LegacyBlueprintNoSupport.GetStableHashCode();
	internal static readonly int NoSupportHash = SaveKeys.BlueprintNoSupport.GetStableHashCode();

	private static void Postfix(WearNTear __instance, ref bool __result)
	{
		if (__result || !Settings.Ready)
		{
			return;
		}
		if (AllInOnePlugin.IgnoreStructuralIntegrity != null && AllInOnePlugin.IgnoreStructuralIntegrity.Value)
		{
			__result = true;
		}
		else if (AllInOnePlugin.BlueprintNoCollapse != null && AllInOnePlugin.BlueprintNoCollapse.Value)
		{
			ZNetView component = __instance.GetComponent<ZNetView>();
			if (!(component == null) && component.IsValid() &&
				(component.GetZDO().GetBool(NoSupportHash) || component.GetZDO().GetBool(LegacySupportHash)))
			{
				__result = true;
			}
		}
	}
}

internal static class BlueprintTool
{
	internal static bool ConfirmOpen;

	internal static bool SelectOpen;

	private static Blueprint _captured;

	private static int _capturedStateful;

	private static float _capturedFarthest;

	private static Blueprint _pasting;

	private static int _pasteIndex;

	private static Vector3 _pasteAnchor;

	private static float _pasteYaw;

	private static int _pasteFailed;

	private static Vector3 _selectAnchor;

	private static float _selectYaw;

	private const float YawStep = 22.5f;

	private static Blueprint _offsetFor;

	private static float _offsetValue;

	private static Rect _rect = new Rect(150f, 150f, 420f, 300f);

	private static float _extraYaw;

	private static Rect _selectRect = new Rect(150f, 150f, 420f, 320f);

	internal static bool IsPasting => _pasting != null;
	private static Player builder;
	private static ZNet session;
	private static float permitRadius;
	private static bool terrainPermitted;

	internal static void Reset()
	{
		builder = null;
		session = null;
		terrainPermitted = false;
		_pasting = _captured = _offsetFor = null;
		ConfirmOpen = SelectOpen = false;
		BlueprintPreview.Reset();
	}

	private static bool Active(Player player) => PlanAuthority.Ready && AllInOnePlugin.BlueprintEnabled.Value &&
		player && player == Player.m_localPlayer && player.IsOwner() && !player.IsDead();

	internal static void HandleInput()
	{
		if (!Active(Player.m_localPlayer))
		{
			if (IsPasting || SelectOpen || ConfirmOpen) Reset();
			return;
		}
		Player localPlayer = Player.m_localPlayer;
		if (!(localPlayer == null) && !localPlayer.IsDead() && !GameplayWindows.AnyOpen && !BuildCamera.IsActive && (!(Chat.instance != null) || !Chat.instance.HasFocus()) && !Console.IsVisible() && !TextInput.IsVisible())
		{
			if (!IsPasting && AllInOnePlugin.BlueprintCopyKey.Value.IsDown())
			{
				BlueprintPreview.Reset();
				SelectOpen = true;
				_selectAnchor = localPlayer.transform.position;
				_selectYaw = SnapYaw(localPlayer.transform.eulerAngles.y, 0f);
			}
			if (AllInOnePlugin.BlueprintPasteKey.Value.IsDown() && !FarmingModule.UsesToggleKey(AllInOnePlugin.BlueprintPasteKey.Value))
			{
				OpenConfirm(localPlayer);
			}
		}
	}

	private static void Capture(Player player)
	{
		Vector3 selectAnchor = _selectAnchor;
		float selectYaw = _selectYaw;
		_captured = Blueprint.Capture("bp_" + DateTime.Now.ToString("yyyyMMdd_HHmmss"), selectAnchor, selectYaw, AllInOnePlugin.BlueprintRadius.Value, AllInOnePlugin.BlueprintUp.Value, AllInOnePlugin.BlueprintDown.Value, out _capturedStateful, out _capturedFarthest);
		if (_captured.Count == 0)
		{
			player.Message(MessageHud.MessageType.Center, Loc.T("nothing_copy_here"));
			_captured = null;
			return;
		}
		if (AllInOnePlugin.BlueprintCopyTerrain.Value && PlanAuthority.Terrain)
		{
			_captured.Terrain = TerrainCopier.Sample(selectAnchor, selectYaw, AllInOnePlugin.BlueprintRadius.Value, out var size);
			_captured.TerrainSize = size;
		}
		_captured.Save();
		SelectOpen = false;
		player.Message(MessageHud.MessageType.Center, Loc.T("pieces_copied", _captured.Count));
		AllInOnePlugin.Log.LogInfo("Blueprint saved: " + _captured.Name + " / pieces " + _captured.Count + " / with contents " + _capturedStateful + " / farthest " + _capturedFarthest.ToString("F1") + "m");
	}

	private static void OpenConfirm(Player player)
	{
		if (_captured == null)
		{
			player.Message(MessageHud.MessageType.Center, Loc.T("copy_something_first"));
		}
		else if (!IsPasting)
		{
			ConfirmOpen = true;
		}
	}

	private static float SnapYaw(float yaw, float offset)
	{
		return Mathf.Round((yaw + offset) / 22.5f) * 22.5f - offset;
	}

	private static float PasteYaw(Blueprint bp, float yaw)
	{
		if (bp != _offsetFor)
		{
			_offsetFor = bp;
			_offsetValue = BakedOffset(bp);
		}
		return SnapYaw(yaw, _offsetValue);
	}

	private static float BakedOffset(Blueprint bp)
	{
		if (bp == null || bp.Entries == null || bp.Entries.Count == 0)
		{
			return 0f;
		}
		int num = Mathf.RoundToInt(45f);
		int count = bp.Entries.Count;
		float[] array = new float[count];
		Dictionary<int, int> dictionary = new Dictionary<int, int>();
		for (int i = 0; i < count; i++)
		{
			int key = Mathf.RoundToInt((array[i] = Mathf.Repeat(bp.Entries[i].Rotation.eulerAngles.y, 22.5f)) / 0.5f) % num;
			dictionary[key] = ((!dictionary.TryGetValue(key, out var value)) ? 1 : (value + 1));
		}
		int num2 = 0;
		int num3 = -1;
		foreach (KeyValuePair<int, int> item in dictionary)
		{
			if (item.Value > num3)
			{
				num2 = item.Key;
				num3 = item.Value;
			}
		}
		float num4 = (float)num2 * 0.5f;
		List<float> list = new List<float>();
		for (int j = 0; j < count; j++)
		{
			if (Mathf.RoundToInt(array[j] / 0.5f) % num == num2)
			{
				float num5 = array[j] - num4;
				if (num5 > 11.25f)
				{
					num5 -= 22.5f;
				}
				else if (num5 < -11.25f)
				{
					num5 += 22.5f;
				}
				list.Add(num5);
			}
		}
		if (list.Count == 0)
		{
			return 0f;
		}
		list.Sort();
		return Mathf.Repeat(num4 + list[list.Count / 2], 22.5f);
	}

	internal static void StartPaste(Player player, float extraYaw)
	{
		if (_captured == null || !Active(player) || IsPasting) return;
		var blueprint = _captured;
		var world = ZNet.instance;
		float radius = AllInOnePlugin.BlueprintRadius.Value;
		var hashes = new HashSet<int>();
		foreach (var entry in blueprint.Entries)
		{
			var p = entry.Position;
			if (!(WorldRange.Near(p.x, 0f, p.z, radius + .0001f) &&
				p.y <= AllInOnePlugin.BlueprintUp.Value && -p.y <= AllInOnePlugin.BlueprintDown.Value)) return;
			hashes.Add(entry.PrefabName.GetStableHashCode());
		}
		var anchor = player.transform.position;
		float yaw = PasteYaw(blueprint, player.transform.eulerAngles.y + extraYaw);
		bool terrain = blueprint.Terrain != null && Blueprint.CanPaste(PlanAuthority.Admin, true);
		var action = terrain ? PlanAction.AreaPaste | PlanAction.Terrain : PlanAction.AreaPaste;
		PlanAuthority.Run(action, anchor, () =>
		{
			if (!ConfirmOpen || !Active(player) || world != ZNet.instance || blueprint != _captured || IsPasting) return;
			session = world;
			builder = player;
			permitRadius = radius;
			terrainPermitted = terrain;
			_pasting = blueprint;
			_pasteIndex = _pasteFailed = 0;
			_pasteAnchor = anchor;
			_pasteYaw = yaw;
			_pasting.Entries.Sort((a, b) => a.Position.y.CompareTo(b.Position.y));
			ConfirmOpen = false;
			player.Message(MessageHud.MessageType.Center, Loc.T("building"));
		}, radius, pieces: hashes);
	}

	internal static void UpdatePaste()
	{
		if (_pasting == null)
		{
			return;
		}
		if (session != ZNet.instance || !Active(builder) || !Blueprint.CanPaste(PlanAuthority.Admin, false) ||
			AllInOnePlugin.BlueprintRadius.Value < permitRadius)
		{
			Reset();
			return;
		}
		int value = AllInOnePlugin.BlueprintPiecesPerFrame.Value;
		Quaternion yawRot = Quaternion.Euler(0f, _pasteYaw, 0f);
		int num = 0;
		while (num < value && _pasteIndex < _pasting.Entries.Count)
		{
			if (!PlaceEntry(_pasting.Entries[_pasteIndex], yawRot))
			{
				_pasteFailed++;
			}
			num++;
			_pasteIndex++;
		}
		if (_pasteIndex >= _pasting.Entries.Count)
		{
			int count = _pasting.Entries.Count;
			int num2 = 0;
			if (terrainPermitted && Blueprint.CanPaste(PlanAuthority.Admin, true) && _pasting.Terrain != null && _pasting.TerrainSize > 0 &&
				_pasting.TerrainSize <= 2 * Mathf.Ceil(permitRadius) + 1 && _pasting.Terrain.Length == _pasting.TerrainSize * _pasting.TerrainSize &&
				PrivateArea.CheckAccess(_pasteAnchor, permitRadius, false))
			{
				num2 = TerrainCopier.Apply(_pasteAnchor, _pasteYaw, _pasting.Terrain, _pasting.TerrainSize, permitRadius);
			}
			_pasting = null;
			Player localPlayer = Player.m_localPlayer;
			if (localPlayer != null)
			{
				string msg = ((_pasteFailed > 0) ? Loc.T("placed_failed", count - _pasteFailed, _pasteFailed) : Loc.T("pieces_placed", count));
				localPlayer.Message(MessageHud.MessageType.Center, msg);
			}
			AllInOnePlugin.Log.LogInfo("Blueprint placed. Failed " + _pasteFailed + " pieces, terrain vertices " + num2 + " changed.");
		}
	}

	private static bool PlaceEntry(Blueprint.Entry entry, Quaternion yawRot)
	{
		if (ZNetScene.instance == null)
		{
			return false;
		}
		GameObject prefab = ZNetScene.instance.GetPrefab(entry.PrefabName);
		if (!prefab)
		{
			AllInOnePlugin.Log.LogWarning("Prefab not found: " + entry.PrefabName);
			return false;
		}
		if (!prefab.GetComponent<Piece>() || !PlanAuthority.Allows(prefab, PlanAuthority.Admin) ||
			entry.Position.y > AllInOnePlugin.BlueprintUp.Value || -entry.Position.y > AllInOnePlugin.BlueprintDown.Value)
			return false;
		Vector3 position = _pasteAnchor + yawRot * entry.Position;
		if (!PrivateArea.CheckAccess(position, 0f, false) || Location.IsInsideNoBuildLocation(position)) return false;
		Quaternion rotation = yawRot * entry.Rotation;
		GameObject gameObject = UnityEngine.Object.Instantiate(prefab, position, rotation);
		if (gameObject == null)
		{
			return false;
		}
		ZNetView component = gameObject.GetComponent<ZNetView>();
		if (component && component.IsValid() && component.IsOwner())
		{
			gameObject.GetComponent<Piece>().SetCreator(Player.m_localPlayer.GetPlayerID(), PlatformUserID.None);
			component.GetZDO().Set(Patch_WearNTear_HaveSupport.NoSupportHash, value: true);
		}
		PrivateArea component2 = gameObject.GetComponent<PrivateArea>();
		if (component2 != null && Game.instance != null)
		{
			component2.Setup(Game.instance.GetPlayerProfile().GetName());
		}
		WearNTear component3 = gameObject.GetComponent<WearNTear>();
		if (component3 != null)
		{
			component3.OnPlaced();
		}
		List<IPlaced> list = new List<IPlaced>();
		gameObject.GetComponents(list);
		for (int i = 0; i < list.Count; i++)
		{
			list[i].OnPlaced();
		}
		return true;
	}

	internal static void Draw()
	{
		if (!Active(Player.m_localPlayer)) return;
		if (SelectOpen)
		{
			DrawSelect();
		}
		if (ConfirmOpen)
		{
			GameplayWindows.EnsureStyles();
			_rect = GUILayout.Window(22102, _rect, DrawContents, Loc.T("paste_blueprint"), GameplayWindows.WindowStyle);
			if (_rect.Contains(Event.current.mousePosition))
			{
				Input.ResetInputAxes();
			}
		}
	}

	private static void DrawContents(int id)
	{
		if (_captured == null)
		{
			ConfirmOpen = false;
			return;
		}
		GUILayout.Space(6f);
		GUILayout.Label("  " + Loc.T("pieces_2") + ": " + _captured.Count, GameplayWindows.LabelStyle);
		GUILayout.Label("  " + Loc.T("contents_chests_etc") + ": " + _capturedStateful, GameplayWindows.LabelStyle);
		GUILayout.Label("  " + Loc.T("blueprint.farthestPiece", _capturedFarthest, AllInOnePlugin.BlueprintRadius.Value), GameplayWindows.LabelStyle);
		if (_capturedFarthest > AllInOnePlugin.BlueprintRadius.Value - 2f)
		{
			GUILayout.Label("  " + Loc.T("close_edge_something_may_be_cut"), GameplayWindows.DescStyle);
		}
		if (_captured.Count > 1000)
		{
			GUILayout.Label("  " + Loc.T("over_1000_pieces_placing_will_take"), GameplayWindows.DescStyle);
		}
		GUILayout.Space(8f);
		GUILayout.Label("  " + Loc.T("rotation") + ": " + _extraYaw.ToString("F0") + "°", GameplayWindows.LabelStyle);
		GUILayout.BeginHorizontal();
		if (GUILayout.Button("↺ 90", GameplayWindows.ButtonStyle))
		{
			_extraYaw = (_extraYaw - 90f) % 360f;
		}
		if (GUILayout.Button("↻ 90", GameplayWindows.ButtonStyle))
		{
			_extraYaw = (_extraYaw + 90f) % 360f;
		}
		GUILayout.EndHorizontal();
		GUILayout.Space(10f);
		GUILayout.Label("  " + Loc.T("original_left_untouched"), GameplayWindows.DescStyle);
		GUILayout.Space(6f);
		GUILayout.BeginHorizontal();
		if (GUILayout.Button(Loc.T("place_here"), GameplayWindows.ButtonStyle, GUILayout.Height(28f)))
		{
			StartPaste(Player.m_localPlayer, _extraYaw);
		}
		if (GUILayout.Button(Loc.T("cancel_2"), GameplayWindows.ButtonStyle, GUILayout.Height(28f)))
		{
			ConfirmOpen = false;
		}
		GUILayout.EndHorizontal();
		GUI.DragWindow(new Rect(0f, 0f, 10000f, 22f));
	}

	private static void DrawSelect()
	{
		GameplayWindows.EnsureStyles();
		_selectRect = GUILayout.Window(22103, _selectRect, DrawSelectContents, Loc.T("select_area_copy"), GameplayWindows.WindowStyle);
		if (_selectRect.Contains(Event.current.mousePosition))
		{
			Input.ResetInputAxes();
		}
	}

	private static void DrawSelectContents(int id)
	{
		float value = AllInOnePlugin.BlueprintRadius.Value;
		float value2 = AllInOnePlugin.BlueprintUp.Value;
		float value3 = AllInOnePlugin.BlueprintDown.Value;
		var (count, containers, farthest) = BlueprintPreview.Selection;
		GUILayout.Space(6f);
		GUILayout.Label("  " + Loc.T("highlighted_pieces_what_gets_copied"), GameplayWindows.DescStyle);
		GUILayout.Space(6f);
		GUILayout.Label("  " + Loc.T("pieces") + ": " + count, GameplayWindows.LabelStyle);
		GUILayout.Label("  " + Loc.T("chests") + ": " + containers, GameplayWindows.LabelStyle);
		GUILayout.Label("  " + Loc.T("blueprint.farthest", farthest, value), GameplayWindows.LabelStyle);
		if (farthest > value - 2f)
		{
			GUILayout.Label("  " + Loc.T("close_edge_raise_radius"), GameplayWindows.DescStyle);
		}
		GUILayout.Space(8f);
		GUILayout.Label("  " + Loc.T("blueprint.bounds", value, value2, value3), GameplayWindows.LabelStyle);
		GUILayout.Space(10f);
		GUILayout.BeginHorizontal();
		if (GUILayout.Button(Loc.T("copy"), GameplayWindows.ButtonStyle, GUILayout.Height(28f)))
		{
			Capture(Player.m_localPlayer);
		}
		if (GUILayout.Button(Loc.T("cancel"), GameplayWindows.ButtonStyle, GUILayout.Height(28f)))
		{
			SelectOpen = false;
		}
		GUILayout.EndHorizontal();
		GUI.DragWindow(new Rect(0f, 0f, 10000f, 22f));
	}

	internal static void UpdatePreview()
	{
		if (SelectOpen)
		{
			BlueprintPreview.HighlightSelection(_selectAnchor, AllInOnePlugin.BlueprintRadius.Value, AllInOnePlugin.BlueprintUp.Value, AllInOnePlugin.BlueprintDown.Value);
			BlueprintPreview.HideBox();
		}
		else if (ConfirmOpen && _captured != null)
		{
			Player localPlayer = Player.m_localPlayer;
			if (localPlayer != null)
			{
				BlueprintPreview.ShowBox(_captured, localPlayer.transform.position, PasteYaw(_captured, localPlayer.transform.eulerAngles.y + _extraYaw));
			}
		}
		else
		{
			BlueprintPreview.HideBox();
		}
	}

	internal static void LoadLatestIfNeeded()
	{
		if (_captured != null)
		{
			return;
		}
		List<string> list = Blueprint.ListFiles();
		if (list.Count == 0)
		{
			return;
		}
		string text = null;
		DateTime dateTime = DateTime.MinValue;
		for (int i = 0; i < list.Count; i++)
		{
			DateTime lastWriteTime = File.GetLastWriteTime(list[i]);
			if (lastWriteTime > dateTime)
			{
				dateTime = lastWriteTime;
				text = list[i];
			}
		}
		if (text != null)
		{
			_captured = Blueprint.Load(text);
			if (_captured != null)
			{
				_capturedStateful = 0;
				_capturedFarthest = 0f;
				AllInOnePlugin.Log.LogInfo("Blueprint loaded: " + _captured.Name + " (pieces " + _captured.Count + ")");
			}
		}
	}
}
