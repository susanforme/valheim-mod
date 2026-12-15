// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

internal static class MistlandsPins
{
	private static readonly AccessTools.FieldRef<ZNetScene, Dictionary<ZDO, ZNetView>> Instances = AccessTools.FieldRefAccess<ZNetScene, Dictionary<ZDO, ZNetView>>("m_instances");

	private static readonly Dictionary<int, string> Kinds = new Dictionary<int, string>();

	private static readonly Dictionary<ZDOID, Minimap.PinData> Pins = new Dictionary<ZDOID, Minimap.PinData>();

	private static readonly HashSet<ZDOID> Seen = new HashSet<ZDOID>();

	private static readonly List<ZDOID> Removed = new List<ZDOID>();

	private static Minimap _map;

	private static ZNetScene _scene;

	private static float _next;

	private static string Resource(DropTable table)
	{
		if (table == null || table.m_drops == null)
		{
			return null;
		}
		foreach (DropTable.DropData drop in table.m_drops)
		{
			if (!(drop.m_item == null) && (!(drop.m_item.name != "Softtissue") || !(drop.m_item.name != "BlackMarble")))
			{
				ItemDrop component = drop.m_item.GetComponent<ItemDrop>();
				if (component != null)
				{
					return component.m_itemData.m_shared.m_name;
				}
			}
		}
		return null;
	}

	private static string Name(int hash)
	{
		if (Kinds.TryGetValue(hash, out var value))
		{
			return value;
		}
		GameObject prefab = _scene.GetPrefab(hash);
		if (prefab == null)
		{
			return null;
		}
		if (prefab != null)
		{
			ResourceRoot component = prefab.GetComponent<ResourceRoot>();
			if (component != null)
			{
				value = component.m_name;
			}
			if (value == null)
			{
				value = MapResourceClassifier.Find(prefab, Resource);
			}
		}
		Kinds[hash] = value;
		return value;
	}

	internal static void Poll()
	{
		if (_map != Minimap.instance || _scene != ZNetScene.instance)
		{
			Clear();
			_map = Minimap.instance;
			_scene = ZNetScene.instance;
			Kinds.Clear();
			_next = 0f;
		}
		if (_map == null || _scene == null || Player.m_localPlayer == null || AllInOnePlugin.AutoPinMistlands == null || !AllInOnePlugin.AutoPinMistlands.Value)
		{
			Clear();
		}
		else if (Character.InInterior(Player.m_localPlayer.transform.position))
		{
			Clear();
		}
		else
		{
			if (Time.time < _next)
			{
				return;
			}
			_next = Time.time + 2f;
			float num = Mathf.Clamp(AllInOnePlugin.AutoPinRadius.Value, 10f, 40f);
			Vector3 position = Player.m_localPlayer.transform.position;
			Seen.Clear();
			foreach (KeyValuePair<ZDO, ZNetView> item in Instances(_scene))
			{
				if (item.Key == null || item.Value == null)
				{
					continue;
				}
				if (Kinds.TryGetValue(item.Key.GetPrefab(), out var known) && string.IsNullOrEmpty(known)) continue;
				Vector3 position2 = item.Value.transform.position;
				if (Character.InInterior(position2))
				{
					continue;
				}
				Vector3 vector = position2 - position;
				if (vector.x * vector.x + vector.z * vector.z > num * num)
				{
					continue;
				}
				string text = Name(item.Key.GetPrefab());
				if (!string.IsNullOrEmpty(text))
				{
					Seen.Add(item.Key.m_uid);
					if (!Pins.ContainsKey(item.Key.m_uid))
					{
						Pins[item.Key.m_uid] = _map.AddPin(position2, Minimap.PinType.Icon1, text, save: false, isChecked: false, 0L);
					}
				}
			}
			Removed.Clear();
			foreach (ZDOID key in Pins.Keys)
			{
				if (!Seen.Contains(key))
				{
					Removed.Add(key);
				}
			}
			foreach (ZDOID item2 in Removed)
			{
				_map.RemovePin(Pins[item2]);
				Pins.Remove(item2);
			}
		}
	}

	private static void Clear()
	{
		if (_map != null)
		{
			foreach (Minimap.PinData value in Pins.Values)
			{
				_map.RemovePin(value);
			}
		}
		Pins.Clear();
	}
}
