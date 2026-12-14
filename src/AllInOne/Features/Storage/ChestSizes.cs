// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

internal static class ChestSizes
{
	private static ZNetScene _scene;

	private static readonly List<GameObject> Types = new List<GameObject>();

	private static Dictionary<string, int> Rows = new Dictionary<string, int>();

	private static string _raw;

	private static float _next;

	private static ZNetScene _activeScene;

	private static readonly Dictionary<Container, ChestSizeState> Original = new Dictionary<Container, ChestSizeState>();

	private static readonly List<Container> Dead = new List<Container>();

	internal static string Key(GameObject go)
	{
		string name = go.name;
		int num = name.IndexOf("(Clone)", StringComparison.Ordinal);
		if (num >= 0)
		{
			return name.Substring(0, num);
		}
		return name;
	}

	internal static bool IsChest(Container c)
	{
		if (c != null && c.GetComponent<Piece>() != null && c.GetComponentInParent<TombStone>() == null && c.GetComponentInParent<Incinerator>() == null && c.GetComponentInParent<Ship>() == null && c.GetComponentInParent<Vagon>() == null && c.m_rootObjectOverride == null)
		{
			if (c.m_defaultItems != null && c.m_defaultItems.m_drops != null)
			{
				return c.m_defaultItems.m_drops.Count == 0;
			}
			return true;
		}
		return false;
	}

	private static void Refresh()
	{
		string text = ((AllInOnePlugin.ChestRows != null) ? AllInOnePlugin.ChestRows.Value : "");
		if (!(text == _raw))
		{
			_raw = text;
			Rows = FeaturePolicy.ReadRows(text);
		}
	}

	internal static void Apply(Container c)
	{
		SyncScene();
		if (!IsChest(c) || c.GetInventory() == null)
		{
			return;
		}
		Refresh();
		int value = 0;
		if (AllInOnePlugin.ChestSizeEnabled != null && AllInOnePlugin.ChestSizeEnabled.Value)
		{
			Rows.TryGetValue(Key(c.gameObject), out value);
		}
		if (!Original.TryGetValue(c, out var value2))
		{
			if (value == 0)
			{
				return;
			}
			value2 = new ChestSizeState();
			Original[c] = value2;
		}
		int num = 0;
		foreach (ItemDrop.ItemData allItem in c.GetInventory().GetAllItems())
		{
			num = Math.Max(num, allItem.m_gridPos.y + 1);
		}
		int? num2 = value2.Apply(c.m_height, c.GetInventory().GetHeight(), value, num);
		if (num2.HasValue && c.GetInventory().GetHeight() != num2.Value)
		{
			c.GetInventory().SetHeight(num2.Value);
		}
		if (!value2.Tracking)
		{
			Original.Remove(c);
		}
	}

	private static void SyncScene()
	{
		if (_activeScene != ZNetScene.instance)
		{
			Original.Clear();
			_activeScene = ZNetScene.instance;
			_next = 0f;
		}
	}

	internal static void Poll()
	{
		SyncScene();
		if (Time.time < _next)
		{
			return;
		}
		_next = Time.time + 1f;
		Dead.Clear();
		foreach (Container key in Original.Keys)
		{
			if (key == null)
			{
				Dead.Add(key);
			}
		}
		foreach (Container item in Dead)
		{
			Original.Remove(item);
		}
		foreach (Container item2 in ContainerScanner.All)
		{
			if (item2 != null)
			{
				Apply(item2);
			}
		}
	}

	internal static void Draw()
	{
		if (ZNetScene.instance == null)
		{
			GUILayout.Label(Loc.T("auto_pin_choose_world", "Load into a world to see the list."), ConfigWindow.DescStyle);
			return;
		}
		if (_scene != ZNetScene.instance)
		{
			_scene = ZNetScene.instance;
			Types.Clear();
			foreach (GameObject prefab in _scene.m_prefabs)
			{
				if (prefab != null && IsChest(prefab.GetComponent<Container>()))
				{
					Types.Add(prefab);
				}
			}
			Types.Sort((GameObject a, GameObject b) => string.Compare(a.name, b.name, StringComparison.Ordinal));
		}
		Refresh();
		foreach (GameObject type in Types)
		{
			Rows.TryGetValue(type.name, out var value);
			Container component = type.GetComponent<Container>();
			string text = (string.IsNullOrEmpty(component.m_name) ? type.name : component.m_name);
			GUILayout.Label((Localization.instance != null) ? Localization.instance.Localize(text) : text, ConfigWindow.LabelStyle);
			GUILayout.BeginHorizontal();
			int num = value;
			if (GUILayout.Button("-", ConfigWindow.ButtonStyle, GUILayout.Width(35f)))
			{
				num = Math.Max(0, value - 1);
			}
			GUILayout.Label((value == 0) ? Loc.T("chest_native_rows", "Original size") : value.ToString(), ConfigWindow.LabelStyle);
			if (GUILayout.Button("+", ConfigWindow.ButtonStyle, GUILayout.Width(35f)))
			{
				num = Math.Min(20, value + 1);
			}
			GUILayout.EndHorizontal();
			if (num != value)
			{
				Rows[type.name] = num;
				AllInOnePlugin.ChestRows.Value = FeaturePolicy.WriteRows(Rows);
				_raw = AllInOnePlugin.ChestRows.Value;
				_next = 0f;
			}
		}
	}
}

[HarmonyPatch(typeof(Container), "Awake")]
internal static class Patch_Container_Awake_Size
{
	private static void Postfix(Container __instance)
	{
		ChestSizes.Apply(__instance);
	}
}

[HarmonyPatch(typeof(Container), "UpdateRows")]
internal static class Patch_Container_UpdateRows_Size
{
	private static void Postfix(Container __instance)
	{
		ChestSizes.Apply(__instance);
	}
}

internal sealed class ChestSizeState
{
	private int _original;

	internal bool Tracking { get; private set; }

	internal int? Apply(int native, int current, int requested, int occupied)
	{
		if (!Tracking)
		{
			if (requested == 0)
			{
				return null;
			}
			_original = FeaturePolicy.ChestBaseline(native, current, occupied);
			Tracking = true;
		}
		int value = FeaturePolicy.ChestHeight(_original, requested, occupied);
		if (requested == 0 && occupied <= _original)
		{
			Tracking = false;
		}
		return value;
	}
}
