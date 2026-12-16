using System;
using System.Collections.Generic;
using System.Linq;
using ImmersiveTrader.Models;
using UnityEngine;

namespace ImmersiveTrader.Patches;

internal static class TraderMapPins
{
	internal const float FoundWithin = 300f;

	internal const float Scale = 0.45f;

	private const float OldPinWithin = 150f;

	private static readonly Dictionary<string, Minimap.PinData> Pins = new Dictionary<string, Minimap.PinData>(StringComparer.OrdinalIgnoreCase);

	private static readonly HashSet<string> Found = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

	private static Minimap? _map;

	private static Player? _player;

	private static string _world = string.Empty;

	private static float _next;

	internal static IEnumerable<Minimap.PinData> Shown => Pins.Values;

	private static string WorldTag
	{
		get
		{
			try
			{
				World world = ZNet.World;
				if (world != null)
				{
					return world.m_uid.ToString("x");
				}
			}
			catch (Exception)
			{
			}
			return "0";
		}
	}

	private static string Key(string world)
	{
		return "it.camps.found." + world;
	}

	internal static void Tick(Minimap map, List<Minimap.PinData> pins)
	{
		if (Time.time < _next)
		{
			return;
		}
		_next = Time.time + 2f;
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null || localPlayer.m_customData == null || ZNet.instance == null)
		{
			return;
		}
		Sprite sprite = TraderMapIcon.For(map);
		if (sprite == null)
		{
			return;
		}
		string worldTag = WorldTag;
		if (map != _map || localPlayer != _player || worldTag != _world)
		{
			Pins.Clear();
			Found.Clear();
			_map = map;
			_player = localPlayer;
			_world = worldTag;
			if (localPlayer.m_customData.TryGetValue(Key(worldTag), out var value) && !string.IsNullOrEmpty(value))
			{
				string[] array = value.Split(';');
				foreach (string text in array)
				{
					if (text.Length > 0)
					{
						Found.Add(text);
					}
				}
			}
		}
		bool flag = false;
		Vector3 position = localPlayer.transform.position;
		Dictionary<string, Vector3> dictionary = TraderLocationDirectory.Known();
		foreach (TraderDefinition trader in TraderRegistry.Traders)
		{
			if (trader.IsLegendary)
			{
				continue;
			}
			Pins.TryGetValue(trader.Id, out Minimap.PinData value2);
			if (!dictionary.TryGetValue(trader.Id, out var value3))
			{
				if (value2 != null)
				{
					map.RemovePin(value2);
					Pins.Remove(trader.Id);
				}
				continue;
			}
			List<Minimap.PinData> list = null;
			foreach (Minimap.PinData pin in pins)
			{
				if (pin.m_save && pin.m_type == Minimap.PinType.Icon3 && pin.m_name == trader.Name && Utils.DistanceXZ(pin.m_pos, value3) <= 150f)
				{
					(list ?? (list = new List<Minimap.PinData>())).Add(pin);
				}
			}
			if (list != null)
			{
				foreach (Minimap.PinData item in list)
				{
					map.RemovePin(item);
				}
				if (Found.Add(trader.Id))
				{
					flag = true;
				}
				Plugin.Log.LogInfo($"Removed {list.Count} old map pin(s) of {trader.Name}; the camp icon replaces them.");
			}
			if (!Found.Contains(trader.Id) && Utils.DistanceXZ(position, value3) <= 300f)
			{
				Found.Add(trader.Id);
				flag = true;
			}
			if (Found.Contains(trader.Id) && (value2 == null || !pins.Contains(value2) || !(Utils.DistanceXZ(value2.m_pos, value3) < 1f)))
			{
				if (value2 != null)
				{
					map.RemovePin(value2);
				}
				value2 = map.AddPin(value3, Minimap.PinType.None, "", save: false, isChecked: false, 0L);
				value2.m_icon = sprite;
				value2.m_doubleSize = true;
				Pins[trader.Id] = value2;
			}
		}
		if (flag)
		{
			localPlayer.m_customData[Key(worldTag)] = string.Join(";", Found.OrderBy((string id) => id, StringComparer.OrdinalIgnoreCase));
		}
	}
}
