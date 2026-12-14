// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System;
using System.Collections.Generic;
using System.IO;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

[HarmonyPatch(typeof(WearNTear), "HaveSupport")]
internal static class Patch_WearNTear_HaveSupport
{
	internal static readonly int NoSupportHash = SaveKeys.BlueprintNoSupport.GetStableHashCode();

	private static void Postfix(WearNTear __instance, ref bool __result)
	{
		if (__result)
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
			if (!(component == null) && component.IsValid() && component.GetZDO().GetBool(NoSupportHash))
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

	internal static void HandleInput()
	{
		if (!AllInOnePlugin.BlueprintEnabled.Value)
		{
			return;
		}
		Player localPlayer = Player.m_localPlayer;
		if (!(localPlayer == null) && !localPlayer.IsDead() && !ConfigWindow.AnyOpen && !BuildCamera.IsActive && (!(Chat.instance != null) || !Chat.instance.HasFocus()) && !Console.IsVisible() && !TextInput.IsVisible())
		{
			if (AllInOnePlugin.BlueprintCopyKey.Value.IsDown())
			{
				SelectOpen = true;
				_selectAnchor = localPlayer.transform.position;
				_selectYaw = SnapYaw(localPlayer.transform.eulerAngles.y, 0f);
			}
			if (AllInOnePlugin.BlueprintPasteKey.Value.IsDown())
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
			player.Message(MessageHud.MessageType.Center, Loc.T("nothing_copy_here", "Nothing to copy here"));
			_captured = null;
			return;
		}
		if (AllInOnePlugin.BlueprintCopyTerrain.Value)
		{
			_captured.Terrain = TerrainCopier.Sample(selectAnchor, selectYaw, AllInOnePlugin.BlueprintRadius.Value, out var size);
			_captured.TerrainSize = size;
		}
		_captured.Save();
		SelectOpen = false;
		player.Message(MessageHud.MessageType.Center, Loc.F("pieces_copied", "{0} pieces copied", _captured.Count));
		AllInOnePlugin.Log.LogInfo("Blueprint saved: " + _captured.Name + " / pieces " + _captured.Count + " / with contents " + _capturedStateful + " / farthest " + _capturedFarthest.ToString("F1") + "m");
	}

	private static void OpenConfirm(Player player)
	{
		if (_captured == null)
		{
			player.Message(MessageHud.MessageType.Center, Loc.T("copy_something_first", "Copy something first"));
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
		if (_captured != null)
		{
			_pasting = _captured;
			_pasteIndex = 0;
			_pasteFailed = 0;
			_pasteAnchor = player.transform.position;
			_pasteYaw = PasteYaw(_captured, player.transform.eulerAngles.y + extraYaw);
			_pasting.Entries.Sort((Blueprint.Entry a, Blueprint.Entry b) => a.Position.y.CompareTo(b.Position.y));
			ConfirmOpen = false;
			player.Message(MessageHud.MessageType.Center, Loc.T("building", "Building..."));
		}
	}

	internal static void UpdatePaste()
	{
		if (_pasting == null)
		{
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
			if (AllInOnePlugin.BlueprintCopyTerrain.Value && _pasting.Terrain != null && _pasting.TerrainSize > 0)
			{
				num2 = TerrainCopier.Apply(_pasteAnchor, _pasteYaw, _pasting.Terrain, _pasting.TerrainSize);
			}
			_pasting = null;
			Player localPlayer = Player.m_localPlayer;
			if (localPlayer != null)
			{
				string msg = ((_pasteFailed > 0) ? Loc.F("placed_failed", "{0} placed, {1} failed", count - _pasteFailed, _pasteFailed) : Loc.F("pieces_placed", "{0} pieces placed", count));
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
		if (prefab == null)
		{
			AllInOnePlugin.Log.LogWarning("Prefab not found: " + entry.PrefabName);
			return false;
		}
		Vector3 position = _pasteAnchor + yawRot * entry.Position;
		Quaternion rotation = yawRot * entry.Rotation;
		GameObject gameObject = UnityEngine.Object.Instantiate(prefab, position, rotation);
		if (gameObject == null)
		{
			return false;
		}
		ZNetView component = gameObject.GetComponent<ZNetView>();
		if (component != null && component.IsValid() && entry.ZdoData != null && entry.ZdoData.Length != 0)
		{
			try
			{
				ZPackage pkg = new ZPackage(entry.ZdoData);
				ZDO zDO = component.GetZDO();
				zDO.Deserialize(pkg);
				zDO.SetPosition(position);
				zDO.SetRotation(rotation);
				zDO.Set(Patch_WearNTear_HaveSupport.NoSupportHash, value: true);
			}
			catch (Exception ex)
			{
				AllInOnePlugin.Log.LogWarning("ZDO restore failed (" + entry.PrefabName + "): " + ex.Message);
			}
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
		if (SelectOpen)
		{
			DrawSelect();
		}
		if (ConfirmOpen)
		{
			ConfigWindow.EnsureStylesPublic();
			_rect = GUILayout.Window(22102, _rect, DrawContents, Loc.T("paste_blueprint", "Paste blueprint"), ConfigWindow.WindowStyle);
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
		GUILayout.Label("  " + Loc.T("pieces_2", "Pieces") + ": " + _captured.Count, ConfigWindow.LabelStyle);
		GUILayout.Label("  " + Loc.T("contents_chests_etc", "With contents (chests etc.)") + ": " + _capturedStateful, ConfigWindow.LabelStyle);
		GUILayout.Label("  " + Loc.T("farthest_piece", "Farthest piece") + ": " + _capturedFarthest.ToString("F1") + "m / " + AllInOnePlugin.BlueprintRadius.Value.ToString("F0") + "m", ConfigWindow.LabelStyle);
		if (_capturedFarthest > AllInOnePlugin.BlueprintRadius.Value - 2f)
		{
			GUILayout.Label("  " + Loc.T("close_edge_something_may_be_cut", "Close to the edge - something may be cut off. Raise the radius and copy again."), ConfigWindow.DescStyle);
		}
		if (_captured.Count > 1000)
		{
			GUILayout.Label("  " + Loc.T("over_1000_pieces_placing_will_take", "Over 1000 pieces - placing will take a while."), ConfigWindow.DescStyle);
		}
		GUILayout.Space(8f);
		GUILayout.Label("  " + Loc.T("rotation", "Rotation") + ": " + _extraYaw.ToString("F0") + "°", ConfigWindow.LabelStyle);
		GUILayout.BeginHorizontal();
		if (GUILayout.Button("↺ 90", ConfigWindow.ButtonStyle))
		{
			_extraYaw = (_extraYaw - 90f) % 360f;
		}
		if (GUILayout.Button("↻ 90", ConfigWindow.ButtonStyle))
		{
			_extraYaw = (_extraYaw + 90f) % 360f;
		}
		GUILayout.EndHorizontal();
		GUILayout.Space(10f);
		GUILayout.Label("  " + Loc.T("original_left_untouched", "The original is left untouched."), ConfigWindow.DescStyle);
		GUILayout.Space(6f);
		GUILayout.BeginHorizontal();
		if (GUILayout.Button(Loc.T("place_here", "Place here"), ConfigWindow.ButtonStyle, GUILayout.Height(28f)))
		{
			StartPaste(Player.m_localPlayer, _extraYaw);
		}
		if (GUILayout.Button(Loc.T("cancel_2", "Cancel"), ConfigWindow.ButtonStyle, GUILayout.Height(28f)))
		{
			ConfirmOpen = false;
		}
		GUILayout.EndHorizontal();
		GUI.DragWindow(new Rect(0f, 0f, 10000f, 22f));
	}

	private static void DrawSelect()
	{
		ConfigWindow.EnsureStylesPublic();
		_selectRect = GUILayout.Window(22103, _selectRect, DrawSelectContents, Loc.T("select_area_copy", "Select area to copy"), ConfigWindow.WindowStyle);
		if (_selectRect.Contains(Event.current.mousePosition))
		{
			Input.ResetInputAxes();
		}
	}

	private static void RangeRow(string label, ConfigEntry<float> entry, float min, float max)
	{
		GUILayout.BeginHorizontal();
		GUILayout.Label("  " + label, ConfigWindow.LabelStyle, GUILayout.Width(70f));
		if (GUILayout.Button("-5", ConfigWindow.ButtonStyle, GUILayout.Width(45f)))
		{
			entry.Value = Mathf.Max(min, entry.Value - 5f);
		}
		GUILayout.Label(entry.Value.ToString("F0") + "m", ConfigWindow.LabelStyle, GUILayout.Width(50f));
		if (GUILayout.Button("+5", ConfigWindow.ButtonStyle, GUILayout.Width(45f)))
		{
			entry.Value = Mathf.Min(max, entry.Value + 5f);
		}
		GUILayout.EndHorizontal();
	}

	private static void DrawSelectContents(int id)
	{
		float value = AllInOnePlugin.BlueprintRadius.Value;
		float value2 = AllInOnePlugin.BlueprintUp.Value;
		float value3 = AllInOnePlugin.BlueprintDown.Value;
		List<Piece> list = Blueprint.FindPieces(_selectAnchor, value, value2, value3);
		int num = 0;
		float num2 = 0f;
		for (int i = 0; i < list.Count; i++)
		{
			if (list[i].GetComponent<Container>() != null)
			{
				num++;
			}
			Vector3 vector = list[i].transform.position - _selectAnchor;
			float magnitude = new Vector2(vector.x, vector.z).magnitude;
			if (magnitude > num2)
			{
				num2 = magnitude;
			}
		}
		GUILayout.Space(6f);
		GUILayout.Label("  " + Loc.T("highlighted_pieces_what_gets_copied", "Highlighted pieces are what gets copied."), ConfigWindow.DescStyle);
		GUILayout.Space(6f);
		GUILayout.Label("  " + Loc.T("pieces", "Pieces") + ": " + list.Count, ConfigWindow.LabelStyle);
		GUILayout.Label("  " + Loc.T("chests", "Chests") + ": " + num, ConfigWindow.LabelStyle);
		GUILayout.Label("  " + Loc.T("farthest", "Farthest") + ": " + num2.ToString("F1") + "m / " + value.ToString("F0") + "m", ConfigWindow.LabelStyle);
		if (num2 > value - 2f)
		{
			GUILayout.Label("  " + Loc.T("close_edge_raise_radius", "Close to the edge - raise the radius."), ConfigWindow.DescStyle);
		}
		GUILayout.Space(8f);
		RangeRow(Loc.T("radius", "Radius"), AllInOnePlugin.BlueprintRadius, 5f, 100f);
		RangeRow(Loc.T("up", "Up"), AllInOnePlugin.BlueprintUp, 5f, 100f);
		RangeRow(Loc.T("down", "Down"), AllInOnePlugin.BlueprintDown, 5f, 100f);
		GUILayout.Space(10f);
		GUILayout.BeginHorizontal();
		if (GUILayout.Button(Loc.T("copy", "Copy"), ConfigWindow.ButtonStyle, GUILayout.Height(28f)))
		{
			Capture(Player.m_localPlayer);
		}
		if (GUILayout.Button(Loc.T("cancel", "Cancel"), ConfigWindow.ButtonStyle, GUILayout.Height(28f)))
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
