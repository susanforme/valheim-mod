// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

internal static class AutoPinPolicy
{
	internal static string ResolveResource(int root, Func<int, string> resourceAt, Func<int, int[]> childrenAt)
	{
		Stack<int> stack = new Stack<int>();
		HashSet<int> hashSet = new HashSet<int>();
		stack.Push(root);
		while (stack.Count > 0 && hashSet.Count < 32)
		{
			int num = stack.Pop();
			if (num == 0 || !hashSet.Add(num))
			{
				continue;
			}
			string text = resourceAt(num);
			if (!string.IsNullOrEmpty(text))
			{
				return text;
			}
			int[] array = childrenAt(num);
			if (array != null)
			{
				for (int num2 = array.Length - 1; num2 >= 0; num2--)
				{
					stack.Push(array[num2]);
				}
			}
		}
		return null;
	}

	internal static bool IsSimpleDeposit(string name)
	{
		if (!(name == "MineRock_Tin"))
		{
			return name == "MineRock_Obsidian";
		}
		return true;
	}

	internal static bool IsOreDrop(string name)
	{
		if (name != null)
		{
			if (!name.EndsWith("Ore", StringComparison.Ordinal) && !name.EndsWith("Scrap", StringComparison.Ordinal) && !(name == "FlametalOreNew"))
			{
				return name == "Obsidian";
			}
			return true;
		}
		return false;
	}

	internal static bool IsLegacyResourcePin(string name, float height, bool saved, long owner, bool authored)
	{
		if (saved && owner == 0L && !authored && !float.IsNaN(height) && !float.IsInfinity(height) && Math.Abs(height) > 0.001f && name != null)
		{
			return name.StartsWith("$item_", StringComparison.Ordinal);
		}
		return false;
	}
}

internal static class AutoPins
{
	private sealed class Kind
	{
		internal string Name;

		internal bool Ore;
	}

	private const float ScanEvery = 2f;

	private const float Group = 15f;

	private const float QuietAfterTeleport = 5f;

	private const Minimap.PinType OreIcon = Minimap.PinType.Icon2;

	private const Minimap.PinType PickIcon = Minimap.PinType.Icon3;

	private static readonly AccessTools.FieldRef<ZNetScene, Dictionary<ZDO, ZNetView>> _instances = AccessTools.FieldRefAccess<ZNetScene, Dictionary<ZDO, ZNetView>>("m_instances");

	private static readonly AccessTools.FieldRef<Minimap, List<Minimap.PinData>> _pins = AccessTools.FieldRefAccess<Minimap, List<Minimap.PinData>>("m_pins");

	private static readonly Dictionary<int, Kind> Kinds = new Dictionary<int, Kind>();

	private static readonly HashSet<string> OreNames = new HashSet<string>();

	private static readonly HashSet<string> LegacyOreNames = new HashSet<string>();

	private static readonly HashSet<Minimap.PinData> Created = new HashSet<Minimap.PinData>();

	private static ZNetScene _scene;

	private static Minimap _map;

	private static readonly HashSet<string> PickNames = new HashSet<string>();

	private static readonly HashSet<string> Skip = new HashSet<string> { "Wood", "Stone", "Flint" };

	private static readonly List<Kind> Listed = new List<Kind>();

	private static bool _listedAll;

	private static List<KeyValuePair<string, bool>> _choices;

	private static int _choicesCount = -1;

	private static string _choicesLang;

	private static readonly HashSet<string> Off = new HashSet<string>();

	private static string _offRaw;

	private static readonly List<KeyValuePair<Kind, Vector3>> Seen = new List<KeyValuePair<Kind, Vector3>>();

	private static readonly List<Minimap.PinData> Remove = new List<Minimap.PinData>();

	private static float _next;

	private static float _quietUntil;

	private static Player _player;

	private static bool Ores
	{
		get
		{
			if (AllInOnePlugin.AutoPinOres != null)
			{
				return AllInOnePlugin.AutoPinOres.Value;
			}
			return false;
		}
	}

	private static bool Picks
	{
		get
		{
			if (AllInOnePlugin.AutoPinPickables != null)
			{
				return AllInOnePlugin.AutoPinPickables.Value;
			}
			return false;
		}
	}

	private static float Radius
	{
		get
		{
			if (AllInOnePlugin.AutoPinRadius == null)
			{
				return 30f;
			}
			return Mathf.Clamp(AllInOnePlugin.AutoPinRadius.Value, 10f, 40f);
		}
	}

	internal static void Poll()
	{
		EnsureScene();
		if (!Ores && !Picks)
		{
			return;
		}
		RefreshOff();
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null || Minimap.instance == null || ZNetScene.instance == null)
		{
			return;
		}
		if (localPlayer != _player || localPlayer.IsTeleporting())
		{
			_player = localPlayer;
			_quietUntil = Time.time + 5f;
		}
		if (Time.time < _next || Time.time < _quietUntil)
		{
			return;
		}
		_next = Time.time + 2f;
		if (localPlayer.IsDead() || Character.InInterior(localPlayer.transform.position) || !ZNetScene.instance.IsAreaReady(localPlayer.transform.position))
		{
			return;
		}
		ListAll();
		Dictionary<ZDO, ZNetView> dictionary = _instances(ZNetScene.instance);
		List<Minimap.PinData> list = _pins(Minimap.instance);
		if (dictionary == null || list == null)
		{
			return;
		}
		if (Created.Count > list.Count + 16)
		{
			HashSet<Minimap.PinData> current = new HashSet<Minimap.PinData>(list);
			Created.RemoveWhere((Minimap.PinData pin) => !current.Contains(pin));
		}
		Vector3 position = localPlayer.transform.position;
		float radius = Radius;
		float num = radius + 15f;
		Seen.Clear();
		foreach (KeyValuePair<ZDO, ZNetView> item in dictionary)
		{
			ZDO key = item.Key;
			if (key == null || item.Value == null)
			{
				continue;
			}
			Vector3 position2 = item.Value.transform.position;
			if (!Character.InInterior(position2) && !(Flat(position2 - position) > num * num))
			{
				Kind kind = KindOf(key.GetPrefab());
				if (kind != null && !(kind.Ore ? (!Ores) : (!Picks)) && !Off.Contains(kind.Name) && (kind.Ore || key.GetLong(ZDOVars.s_creator, 0L) == 0L))
				{
					Seen.Add(new KeyValuePair<Kind, Vector3>(kind, position2));
				}
			}
		}
		Remove.Clear();
		foreach (Minimap.PinData item2 in list)
		{
			bool flag = item2.m_type == Minimap.PinType.Icon2 && (OreNames.Contains(item2.m_name) || LegacyOreNames.Contains(item2.m_name));
			bool flag2 = item2.m_type == Minimap.PinType.Icon3 && PickNames.Contains(item2.m_name);
			if ((flag || flag2) && !MapPins.IsImported(item2) && (Created.Contains(item2) || AutoPinPolicy.IsLegacyResourcePin(item2.m_name, item2.m_pos.y, item2.m_save, item2.m_ownerID, item2.m_author.IsValid)) && !(flag ? (!Ores) : (!Picks)))
			{
				if (Off.Contains(item2.m_name) || (flag && Character.InInterior(item2.m_pos)))
				{
					Remove.Add(item2);
				}
				else if (!(Flat(item2.m_pos - position) > radius * radius) && !Near(item2.m_name, item2.m_pos))
				{
					Remove.Add(item2);
				}
			}
		}
		foreach (Minimap.PinData item3 in Remove)
		{
			Minimap.instance.RemovePin(item3);
			Created.Remove(item3);
		}
		Remove.Clear();
		foreach (KeyValuePair<Kind, Vector3> item4 in Seen)
		{
			if (!(Flat(item4.Value - position) > radius * radius) && !HavePin(list, item4.Key.Name, item4.Value))
			{
				Created.Add(Minimap.instance.AddPin(item4.Value, item4.Key.Ore ? Minimap.PinType.Icon2 : Minimap.PinType.Icon3, item4.Key.Name, save: true, isChecked: false, 0L));
			}
		}
		Seen.Clear();
	}

	private static void EnsureScene()
	{
		if (!(_scene == ZNetScene.instance) || !(_map == Minimap.instance))
		{
			_scene = ZNetScene.instance;
			_map = Minimap.instance;
			Kinds.Clear();
			OreNames.Clear();
			PickNames.Clear();
			LegacyOreNames.Clear();
			Listed.Clear();
			Created.Clear();
			_listedAll = false;
			_choices = null;
			_choicesCount = -1;
			_player = null;
			_next = 0f;
			_quietUntil = 0f;
		}
	}

	private static float Flat(Vector3 d)
	{
		return d.x * d.x + d.z * d.z;
	}

	private static bool Near(string name, Vector3 pos)
	{
		foreach (KeyValuePair<Kind, Vector3> item in Seen)
		{
			if (item.Key.Name == name && Flat(item.Value - pos) <= 225f)
			{
				return true;
			}
		}
		return false;
	}

	private static bool HavePin(List<Minimap.PinData> pins, string name, Vector3 pos)
	{
		foreach (Minimap.PinData pin in pins)
		{
			if (pin.m_name == name && Flat(pin.m_pos - pos) <= 225f)
			{
				return true;
			}
		}
		return false;
	}

	private static Kind KindOf(int hash, GameObject prefab = null)
	{
		if (Kinds.TryGetValue(hash, out var value))
		{
			return value;
		}
		if (prefab == null)
		{
			prefab = ZNetScene.instance.GetPrefab(hash);
		}
		if (prefab == null)
		{
			return null;
		}
		value = Classify(prefab);
		Kinds[hash] = value;
		if (value != null && (value.Ore ? OreNames : PickNames).Add(value.Name))
		{
			Listed.Add(value);
		}
		return value;
	}

	internal static List<KeyValuePair<string, bool>> Choices()
	{
		EnsureScene();
		if (ZNetScene.instance == null)
		{
			return null;
		}
		ListAll();
		string text = ((Localization.instance != null) ? Localization.instance.GetSelectedLanguage() : "");
		if (_choices != null && _choicesCount == Listed.Count && _choicesLang == text)
		{
			return _choices;
		}
		List<KeyValuePair<string, bool>> list = new List<KeyValuePair<string, bool>>();
		foreach (Kind item in Listed)
		{
			list.Add(new KeyValuePair<string, bool>(item.Name, item.Ore));
		}
		list.Sort((KeyValuePair<string, bool> a, KeyValuePair<string, bool> b) => (a.Value != b.Value) ? ((!a.Value) ? 1 : (-1)) : string.Compare(Shown(a.Key), Shown(b.Key), StringComparison.CurrentCultureIgnoreCase));
		_choices = list;
		_choicesCount = Listed.Count;
		_choicesLang = text;
		return list;
	}

	private static void ListAll()
	{
		if (_listedAll || ZNetScene.instance == null)
		{
			return;
		}
		foreach (GameObject prefab in ZNetScene.instance.m_prefabs)
		{
			if (prefab != null)
			{
				KindOf(prefab.name.GetStableHashCode(), prefab);
			}
		}
		_listedAll = ZNetScene.instance.m_prefabs.Count > 0;
	}

	internal static string Shown(string name)
	{
		if (Localization.instance == null)
		{
			return name;
		}
		return Localization.instance.Localize(name);
	}

	internal static bool IsOn(string name)
	{
		RefreshOff();
		return !Off.Contains(name);
	}

	internal static void SetOn(string name, bool on)
	{
		if (AllInOnePlugin.AutoPinSkip != null)
		{
			RefreshOff();
			if (!(on ? (!Off.Remove(name)) : (!Off.Add(name))))
			{
				List<string> list = new List<string>(Off);
				list.Sort(StringComparer.Ordinal);
				AllInOnePlugin.AutoPinSkip.Value = string.Join(",", list.ToArray());
			}
		}
	}

	private static void RefreshOff()
	{
		string text = ((AllInOnePlugin.AutoPinSkip != null) ? (AllInOnePlugin.AutoPinSkip.Value ?? "") : "");
		if (text == _offRaw)
		{
			return;
		}
		_offRaw = text;
		Off.Clear();
		string[] array = text.Split(new char[1] { ',' });
		for (int i = 0; i < array.Length; i++)
		{
			string text2 = array[i].Trim();
			if (text2.Length > 0)
			{
				Off.Add(text2);
			}
		}
	}

	private static Kind Classify(GameObject prefab)
	{
		if (prefab == null)
		{
			return null;
		}
		string text = MapResourceClassifier.Find(prefab, OreIn);
		if (text != null)
		{
			return new Kind
			{
				Name = text,
				Ore = true
			};
		}
		Pickable component = prefab.GetComponent<Pickable>();
		if (component == null || component.m_respawnTimeMinutes <= 0f || component.m_itemPrefab == null)
		{
			return null;
		}
		if (Skip.Contains(component.m_itemPrefab.name))
		{
			return null;
		}
		ItemDrop component2 = component.m_itemPrefab.GetComponent<ItemDrop>();
		if (component2 == null || string.IsNullOrEmpty(component2.m_itemData.m_shared.m_name))
		{
			return null;
		}
		return new Kind
		{
			Name = component2.m_itemData.m_shared.m_name,
			Ore = false
		};
	}

	private static string OreIn(DropTable drops)
	{
		if (drops == null || drops.m_drops == null)
		{
			return null;
		}
		string text = null;
		foreach (DropTable.DropData drop in drops.m_drops)
		{
			if (drop.m_item == null || !AutoPinPolicy.IsOreDrop(drop.m_item.name))
			{
				continue;
			}
			ItemDrop component = drop.m_item.GetComponent<ItemDrop>();
			if (!(component == null) && !string.IsNullOrEmpty(component.m_itemData.m_shared.m_name))
			{
				string name = component.m_itemData.m_shared.m_name;
				LegacyOreNames.Add(name);
				if (text == null)
				{
					text = name;
				}
			}
		}
		return text;
	}
}
