using System.Collections.Generic;
using System.Linq;
using System.Text;
using BepInEx.Configuration;
using HarmonyLib;
using TMPro;
using UnityEngine;

namespace AllInOne.TerrainTools;

internal static class PieceDescription_Patches
{
	[HarmonyPatch(typeof(Hud), "SetupPieceInfo")]
	private static class Hud_SetupPieceInfo_Patch
	{
		private static bool Prepare() => !Settings.Dedicated;

		private static void Postfix(Hud __instance, Piece piece)
		{
			SetDescriptionSize(__instance.m_pieceDescription, piece != null && LandscapeTools.Enabled && Selection_Patches.IsUsingHoe(Player.m_localPlayer));
			string panelText = GetPanelText(piece);
			if (panelText.Length == 0)
			{
				if (_panel != null)
				{
					_panel.gameObject.SetActive(value: false);
				}
			}
			else if (EnsurePanel(__instance))
			{
				if (_panelText.text != panelText)
				{
					_panelText.text = panelText;
				}
				_panel.gameObject.SetActive(value: true);
			}
		}
	}

	private static readonly HashSet<string> ShapePieces = new HashSet<string> { "mm_flatten", "mm_cultivate_flatten", "mm_paved_flatten", "mm_raise", "mm_reset_terrain" };

	private static readonly Dictionary<string, string> Cache = new Dictionary<string, string>();

	private static ConfigFile _subscribed;

	private const string PanelName = "MyDirtyHoe_Hotkeys";

	private const float PanelWidth = 300f;

	private const float PanelGap = 8f;

	private const float PanelPadding = 10f;

	private const float FontSize = 14f;

	private const float MinFontSize = 8f;

	private const float DescriptionFontSize = 18f;

	private static RectTransform _panel;

	private static TMP_Text _panelText;

	private static TMP_Text _description;

	private static float _vanillaDescriptionSize;

	private static void SetDescriptionSize(TMP_Text description, bool hoe)
	{
		if (!(description == null))
		{
			if (description != _description)
			{
				_description = description;
				_vanillaDescriptionSize = description.fontSizeMax;
			}
			float num = (hoe ? 18f : _vanillaDescriptionSize);
			if (description.fontSizeMax != num)
			{
				description.fontSizeMax = num;
			}
		}
	}

	private static string GetPanelText(Piece piece)
	{
		if (piece == null || !LandscapeTools.Enabled || !LandscapeSettings.showHotkeysInPieces.Value || !Selection_Patches.IsUsingHoe(Player.m_localPlayer))
		{
			return "";
		}
		return GetHotkeyText(piece);
	}

	private static bool EnsurePanel(Hud hud)
	{
		if (_panel != null && _panelText != null)
		{
			return true;
		}
		TMP_Text pieceDescription = hud.m_pieceDescription;
		Transform transform = ((pieceDescription == null) ? null : FindAncestor(pieceDescription.transform, "SelectedInfo"));
		if (transform == null)
		{
			return false;
		}
		_panel = (RectTransform)new GameObject("MyDirtyHoe_Hotkeys", typeof(RectTransform))
		{
			layer = transform.gameObject.layer
		}.transform;
		_panel.SetParent(transform, worldPositionStays: false);
		_panel.anchorMin = new Vector2(1f, 0f);
		_panel.anchorMax = new Vector2(1f, 1f);
		_panel.pivot = new Vector2(0f, 0.5f);
		_panel.anchoredPosition = new Vector2(8f, 0f);
		_panel.sizeDelta = new Vector2(300f, 0f);
		Transform transform2 = transform.Find("Bkg2");
		if (transform2 != null)
		{
			RectTransform obj = (RectTransform)Object.Instantiate(transform2.gameObject, _panel, worldPositionStays: false).transform;
			obj.name = "Bkg2";
			obj.anchorMin = Vector2.zero;
			obj.anchorMax = Vector2.one;
			obj.offsetMin = Vector2.zero;
			obj.offsetMax = Vector2.zero;
		}
		_panelText = Object.Instantiate(pieceDescription.gameObject, _panel, worldPositionStays: false).GetComponent<TMP_Text>();
		_panelText.name = "hotkeys";
		RectTransform rectTransform = _panelText.rectTransform;
		rectTransform.anchorMin = Vector2.zero;
		rectTransform.anchorMax = Vector2.one;
		rectTransform.pivot = new Vector2(0.5f, 0.5f);
		rectTransform.offsetMin = new Vector2(10f, 10f);
		rectTransform.offsetMax = new Vector2(-10f, -10f);
		_panelText.enableAutoSizing = true;
		_panelText.fontSizeMin = 8f;
		_panelText.fontSizeMax = 14f;
		_panelText.fontSize = 14f;
		_panelText.alignment = TextAlignmentOptions.MidlineLeft;
		_panelText.textWrappingMode = TextWrappingModes.Normal;
		_panelText.overflowMode = TextOverflowModes.Truncate;
		_panelText.richText = true;
		_panelText.text = "";
		return true;
	}

	private static Transform FindAncestor(Transform transform, string name)
	{
		Transform transform2 = transform;
		while (transform2 != null)
		{
			if (transform2.name == name)
			{
				return transform2;
			}
			transform2 = transform2.parent;
		}
		if (!(transform.parent != null))
		{
			return null;
		}
		return transform.parent.parent;
	}

	private static string GetHotkeyText(Piece piece)
	{
		if (_subscribed != LandscapeTools.ConfigFile)
		{
			_subscribed = LandscapeTools.ConfigFile;
			_subscribed.SettingChanged += delegate
			{
				Cache.Clear();
			};
		}
		string prefabName = Utils.GetPrefabName(piece.gameObject.name);
		if (!Cache.TryGetValue(prefabName, out var value))
		{
			value = BuildHotkeyText(piece, prefabName);
			Cache[prefabName] = value;
		}
		return value;
	}

	private static string BuildHotkeyText(Piece piece, string name)
	{
		StringBuilder stringBuilder = new StringBuilder();
		switch (name)
		{
		case "mm_ramp":
			AddLine(stringBuilder, RampText.Get("hoe_key_scroll"), "hoe_key_ramp_paint");
			AddLine(stringBuilder, LandscapeSettings.rampCancelKey.Value, "hoe_key_ramp_back");
			AddLine(stringBuilder, LandscapeSettings.undoHotKey.Value, "hoe_key_undo");
			break;
		case "mm_terrace":
			AddLine(stringBuilder, RampText.Get("hoe_key_scroll"), "hoe_key_terrace_step");
			AddLine(stringBuilder, LandscapeSettings.rampCancelKey.Value, "hoe_key_ramp_back");
			AddLine(stringBuilder, LandscapeSettings.undoHotKey.Value, "hoe_key_undo");
			break;
		case "mm_road":
			AddLine(stringBuilder, RampText.Get("hoe_key_click"), "hoe_key_road_build");
			AddLine(stringBuilder, RampText.Get("hoe_key_scroll"), "hoe_key_road_width");
			if (LandscapeSettings.roadPaintModKey.Value != KeyCode.None)
			{
				AddLine(stringBuilder, KeyName(LandscapeSettings.roadPaintModKey.Value) + " + " + RampText.Get("hoe_key_scroll"), "hoe_key_road_paint");
			}
			AddLine(stringBuilder, LandscapeSettings.rampCancelKey.Value, "hoe_key_road_back");
			AddLine(stringBuilder, LandscapeSettings.undoHotKey.Value, "hoe_key_undo");
			break;
		case "mm_wall":
			AddLine(stringBuilder, RampText.Get("hoe_key_click"), "hoe_key_wall_build");
			AddLine(stringBuilder, RampText.Get("hoe_key_scroll"), "hoe_key_wall_width");
			if (LandscapeSettings.wallHeightModKey.Value != KeyCode.None)
			{
				AddLine(stringBuilder, KeyName(LandscapeSettings.wallHeightModKey.Value) + " + " + RampText.Get("hoe_key_scroll"), "hoe_key_wall_height");
			}
			AddLine(stringBuilder, LandscapeSettings.rampCancelKey.Value, "hoe_key_road_back");
			AddLine(stringBuilder, LandscapeSettings.undoHotKey.Value, "hoe_key_undo");
			break;
		case "mm_moat":
			AddLine(stringBuilder, RampText.Get("hoe_key_click"), "hoe_key_moat_build");
			AddLine(stringBuilder, RampText.Get("hoe_key_scroll"), "hoe_key_moat_width");
			if (LandscapeSettings.riverDepthModKey.Value != KeyCode.None)
			{
				AddLine(stringBuilder, KeyName(LandscapeSettings.riverDepthModKey.Value) + " + " + RampText.Get("hoe_key_scroll"), "hoe_key_moat_depth");
			}
			AddLine(stringBuilder, LandscapeSettings.riverRemoveKey.Value, "hoe_key_moat_remove");
			AddLine(stringBuilder, LandscapeSettings.rampCancelKey.Value, "hoe_key_road_back");
			AddLine(stringBuilder, LandscapeSettings.undoHotKey.Value, "hoe_key_undo");
			break;
		case "mm_river":
			AddLine(stringBuilder, RampText.Get("hoe_key_click"), "hoe_key_river_build");
			AddLine(stringBuilder, RampText.Get("hoe_key_scroll"), "hoe_key_river_width");
			if (LandscapeSettings.riverDepthModKey.Value != KeyCode.None)
			{
				AddLine(stringBuilder, KeyName(LandscapeSettings.riverDepthModKey.Value) + " + " + RampText.Get("hoe_key_scroll"), "hoe_key_river_depth");
			}
			AddLine(stringBuilder, LandscapeSettings.riverRemoveKey.Value, "hoe_key_river_remove");
			AddLine(stringBuilder, LandscapeSettings.rampCancelKey.Value, "hoe_key_road_back");
			AddLine(stringBuilder, LandscapeSettings.undoHotKey.Value, "hoe_key_undo");
			break;
		default:
			if (PlantingCategory.IsPlantingPiece(piece))
			{
				AddLine(stringBuilder, LandscapeSettings.rampCancelKey.Value, "hoe_key_plant_undo");
			}
			else if (piece.GetComponent<ClutterBrush>() != null)
			{
				AddRadiusLines(stringBuilder);
				if (!string.IsNullOrEmpty(piece.GetComponent<ClutterBrush>().PrefabName))
				{
					AddLine(stringBuilder, LandscapeSettings.hdHotKey.Value, "hoe_key_hd");
				}
			}
			else if (name == "mm_reset_terrain")
			{
				AddRadiusLines(stringBuilder);
				AddLine(stringBuilder, LandscapeSettings.shapeHotKey.Value, "hoe_key_shape");
				AddLine(stringBuilder, LandscapeSettings.undoHotKey.Value, "hoe_key_undo");
				if (LandscapeSettings.hotKey.Value.MainKey != KeyCode.None)
				{
					AddLabelledLine(stringBuilder, FormatShortcut(LandscapeSettings.hotKey.Value), RampText.Get("hoe_key_reset_hotkey", LandscapeSettings.hotKeyRadius.Value.ToString("0.#")));
				}
			}
			else if (piece.GetComponent<TerrainOp>() != null)
			{
				AddRadiusLines(stringBuilder);
				if (ShapePieces.Contains(name))
				{
					AddLine(stringBuilder, LandscapeSettings.shapeHotKey.Value, "hoe_key_shape");
				}
				if (HeightLock.IsLevelTool(piece))
				{
					AddLine(stringBuilder, LandscapeSettings.heightLockKey.Value, HeightLock.IsLocked ? "hoe_key_height_unlock" : "hoe_key_height_lock");
				}
				AddLine(stringBuilder, LandscapeSettings.undoHotKey.Value, "hoe_key_undo");
				if (LandscapeSettings.modKey.Value != KeyCode.None)
				{
					AddLine(stringBuilder, KeyName(LandscapeSettings.modKey.Value) + " + " + RampText.Get("hoe_key_click"), "hoe_key_reset_tool");
				}
			}
			else if (LandscapeScale.IsScalable(name) && LandscapeSettings.enableScaling.Value)
			{
				AddScaleLines(stringBuilder);
			}
			break;
		}
		return stringBuilder.ToString();
	}

	private static void AddScaleLines(StringBuilder sb)
	{
		KeyCode value = LandscapeSettings.scaleUpKey.Value;
		KeyCode value2 = LandscapeSettings.scaleDownKey.Value;
		if (value != KeyCode.None || value2 != KeyCode.None)
		{
			AddLine(sb, (value != KeyCode.None && value2 != KeyCode.None) ? (KeyName(value) + "] [" + KeyName(value2)) : KeyName((value != KeyCode.None) ? value : value2), "hoe_key_scale");
			KeyCode value3 = LandscapeSettings.scaleXModifier.Value;
			KeyCode value4 = LandscapeSettings.scaleYModifier.Value;
			AddLine(sb, value3, "hoe_key_scale_x");
			AddLine(sb, value4, "hoe_key_scale_y");
			if (value3 != KeyCode.None && value4 != KeyCode.None)
			{
				AddLine(sb, KeyName(value3) + " + " + KeyName(value4), "hoe_key_scale_z");
			}
			AddLine(sb, LandscapeSettings.scaleResetKey.Value, "hoe_key_scale_reset");
		}
	}

	private static void AddRadiusLines(StringBuilder sb)
	{
		if (LandscapeSettings.useScrollWheel.Value)
		{
			string text = RampText.Get("hoe_key_scroll");
			AddLine(sb, (LandscapeSettings.scrollModKey.Value == KeyCode.None) ? text : (KeyName(LandscapeSettings.scrollModKey.Value) + " + " + text), "hoe_key_radius");
		}
		KeyCode value = LandscapeSettings.increaseHotKey.Value;
		KeyCode value2 = LandscapeSettings.decreaseHotKey.Value;
		if (value != KeyCode.None && value2 != KeyCode.None)
		{
			AddLine(sb, KeyName(value) + "] [" + KeyName(value2), "hoe_key_radius");
			return;
		}
		AddLine(sb, value, "hoe_key_radius_up");
		AddLine(sb, value2, "hoe_key_radius_down");
	}

	private static void AddLine(StringBuilder sb, KeyCode key, string token)
	{
		if (key != KeyCode.None)
		{
			AddLine(sb, KeyName(key), token);
		}
	}

	private static void AddLine(StringBuilder sb, KeyboardShortcut key, string token)
	{
		if (key.MainKey != KeyCode.None)
		{
			AddLine(sb, FormatShortcut(key), token);
		}
	}

	private static void AddLine(StringBuilder sb, string keys, string token)
	{
		AddLabelledLine(sb, keys, RampText.Get(token));
	}

	private static void AddLabelledLine(StringBuilder sb, string keys, string label)
	{
		if (sb.Length > 0)
		{
			sb.Append('\n');
		}
		sb.Append("<color=yellow>[").Append(keys).Append("]</color> ")
			.Append(label);
	}

	private static string FormatShortcut(KeyboardShortcut key)
	{
		return string.Join(" + ", key.Modifiers.Select(KeyName).Concat(new string[1] { KeyName(key.MainKey) }));
	}

	private static string KeyName(KeyCode key)
	{
		switch (key)
		{
		case KeyCode.Mouse0:
			return "LMB";
		case KeyCode.Mouse1:
			return "RMB";
		case KeyCode.Mouse2:
			return "MMB";
		case KeyCode.Period:
			return ".";
		case KeyCode.Comma:
			return ",";
		case KeyCode.Minus:
			return "-";
		case KeyCode.Equals:
			return "=";
		case KeyCode.Plus:
			return "+";
		case KeyCode.LeftBracket:
			return "[";
		case KeyCode.RightBracket:
			return "]";
		case KeyCode.Slash:
			return "/";
		case KeyCode.Backslash:
			return "\\";
		case KeyCode.Semicolon:
			return ";";
		case KeyCode.Quote:
			return "'";
		case KeyCode.BackQuote:
			return "`";
		default:
		{
			string text = key.ToString();
			if (text.StartsWith("Alpha"))
			{
				return text.Substring(5);
			}
			if (text.StartsWith("Keypad"))
			{
				return "Num" + text.Substring(6);
			}
			return text.Replace("Left", "L").Replace("Right", "R").Replace("Control", "Ctrl");
		}
		}
	}
}
