using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;
using UnityEngine;

namespace Common;

internal static class ConfigDrawHelpers
{
	private static readonly Dictionary<object, string> TextBuffer = new Dictionary<object, string>();

	private static readonly Dictionary<object, float> SliderPending = new Dictionary<object, float>();

	private static GUIStyle _headerButton;

	private static GUIStyle _groupLabel;

	private static GUIStyle _dim;

	internal static GUIStyle HeaderButton => _headerButton;

	internal static GUIStyle Dim => _dim;

	internal static void EnsureStyles()
	{
		if (_headerButton == null)
		{
			_headerButton = new GUIStyle(GUI.skin.button)
			{
				alignment = TextAnchor.MiddleLeft,
				fontStyle = FontStyle.Bold
			};
			_groupLabel = new GUIStyle(GUI.skin.label)
			{
				fontStyle = FontStyle.Bold
			};
			_dim = new GUIStyle(GUI.skin.label)
			{
				fontStyle = FontStyle.Italic,
				fontSize = 11
			};
		}
	}

	internal static ConfigurationManagerAttributes GetAttributes(ConfigEntryBase entry)
	{
		if (entry == null)
		{
			return null;
		}
		ConfigDescription description = entry.Description;
		if (description == null)
		{
			return null;
		}
		object[] tags = description.Tags;
		if (tags == null)
		{
			return null;
		}
		return tags.OfType<ConfigurationManagerAttributes>().FirstOrDefault();
	}

	internal static void Hide(ConfigEntryBase entry)
	{
		ConfigurationManagerAttributes attributes = GetAttributes(entry);
		if (attributes != null)
		{
			attributes.Browsable = false;
		}
	}

	internal static void GroupHeader(string text)
	{
		GUILayout.Space(4f);
		GUILayout.Label(EpicText.Display(text), _groupLabel);
	}

	private static bool EnterPressed()
	{
		if (Event.current.type == EventType.KeyDown)
		{
			if (Event.current.keyCode != KeyCode.Return)
			{
				return Event.current.keyCode == KeyCode.KeypadEnter;
			}
			return true;
		}
		return false;
	}

	internal static void DrawBool(string label, ConfigEntry<bool> cfg)
	{
		bool flag = GUILayout.Toggle(cfg.Value, " " + label);
		if (flag != cfg.Value)
		{
			cfg.Value = flag;
		}
	}

	internal static void DrawString(string label, ConfigEntry<string> cfg)
	{
		GUILayout.BeginHorizontal();
		GUILayout.Label(EpicText.Display(label), GUILayout.Width(230f));
		string text = "str_" + cfg.GetHashCode();
		GUI.SetNextControlName(text);
		bool flag = GUI.GetNameOfFocusedControl() == text;
		string text2 = GUILayout.TextField((flag && TextBuffer.TryGetValue(cfg, out var value)) ? value : cfg.Value, GUILayout.Width(230f));
		string value2;
		if (flag)
		{
			TextBuffer[cfg] = text2;
			if (EnterPressed() && cfg.Value != text2)
			{
				cfg.Value = text2;
			}
		}
		else if (TextBuffer.TryGetValue(cfg, out value2))
		{
			if (cfg.Value != value2)
			{
				cfg.Value = value2;
			}
			TextBuffer.Remove(cfg);
		}
		GUILayout.EndHorizontal();
	}

	internal static void DrawChoice(string label, ConfigEntry<string> cfg)
	{
		GUILayout.BeginHorizontal();
		GUILayout.Label(EpicText.Display(label), GUILayout.Width(230f));
		if (cfg.Description.AcceptableValues is AcceptableValueList<string> acceptableValueList && acceptableValueList.AcceptableValues.Length != 0)
		{
			string[] acceptableValues = acceptableValueList.AcceptableValues;
			int num = Array.IndexOf(acceptableValues, cfg.Value);
			if (num < 0)
			{
				num = 0;
			}
			if (GUILayout.Button("◄", GUILayout.Width(26f)))
			{
				cfg.Value = acceptableValues[(num - 1 + acceptableValues.Length) % acceptableValues.Length];
			}
			GUILayout.Label(cfg.Value, GUILayout.Width(160f));
			if (GUILayout.Button("►", GUILayout.Width(26f)))
			{
				cfg.Value = acceptableValues[(num + 1) % acceptableValues.Length];
			}
		}
		else
		{
			GUILayout.Label(cfg.Value);
		}
		GUILayout.EndHorizontal();
	}

	internal static void DrawFloat(string label, ConfigEntry<float> cfg)
	{
		float min = 0f;
		float max = Mathf.Max(100f, cfg.Value);
		if (cfg.Description.AcceptableValues is AcceptableValueRange<float> acceptableValueRange)
		{
			min = acceptableValueRange.MinValue;
			max = acceptableValueRange.MaxValue;
		}
		float num = DrawSliderRow(label, cfg, cfg.Value, min, max, isInt: false);
		if (num != cfg.Value)
		{
			cfg.Value = Mathf.Clamp(num, min, max);
		}
	}

	internal static void DrawInt(string label, ConfigEntry<int> cfg)
	{
		float num = 0f;
		float num2 = Mathf.Max(100f, cfg.Value);
		if (cfg.Description.AcceptableValues is AcceptableValueRange<int> acceptableValueRange)
		{
			num = acceptableValueRange.MinValue;
			num2 = acceptableValueRange.MaxValue;
		}
		int num3 = Mathf.Clamp(Mathf.RoundToInt(DrawSliderRow(label, cfg, cfg.Value, num, num2, isInt: true)), (int)num, (int)num2);
		if (num3 != cfg.Value)
		{
			cfg.Value = num3;
		}
	}

	private static float DrawSliderRow(string label, object key, float current, float min, float max, bool isInt)
	{
		float num = current;
		GUILayout.BeginHorizontal();
		GUILayout.Label(EpicText.Display(label), GUILayout.Width(230f));
		float num2 = (SliderPending.TryGetValue(key, out var value) ? value : current);
		float num3 = GUILayout.HorizontalSlider(num2, min, max, GUILayout.Width(150f));
		if (Mathf.Abs(num3 - num2) > Mathf.Epsilon)
		{
			SliderPending[key] = num3;
		}
		if (SliderPending.TryGetValue(key, out var value2) && !Input.GetMouseButton(0))
		{
			SliderPending.Remove(key);
			num = value2;
		}
		float f = (SliderPending.TryGetValue(key, out var value3) ? value3 : num);
		string text = "num_" + key.GetHashCode();
		GUI.SetNextControlName(text);
		bool flag = GUI.GetNameOfFocusedControl() == text;
		string text2 = (isInt ? Mathf.RoundToInt(f).ToString() : f.ToString("0.###"));
		string text3 = GUILayout.TextField((flag && TextBuffer.TryGetValue(key, out var value4)) ? value4 : text2, GUILayout.Width(70f));
		string value5;
		if (flag)
		{
			TextBuffer[key] = text3;
			if (EnterPressed() && float.TryParse(text3, out var result))
			{
				num = result;
			}
		}
		else if (TextBuffer.TryGetValue(key, out value5))
		{
			if (float.TryParse(value5, out var result2))
			{
				num = result2;
			}
			TextBuffer.Remove(key);
		}
		GUILayout.Label("[" + (isInt ? min.ToString() : min.ToString("0.#")) + " - " + (isInt ? max.ToString() : max.ToString("0.#")) + "]", _dim, GUILayout.Width(90f));
		GUILayout.EndHorizontal();
		return num;
	}
}
