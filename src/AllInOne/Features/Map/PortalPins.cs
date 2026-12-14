// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

internal static class PortalPins
{
	private static readonly Dictionary<ZDOID, Minimap.PinData> Pins = new Dictionary<ZDOID, Minimap.PinData>();

	private static readonly HashSet<ZDOID> Seen = new HashSet<ZDOID>();

	private static readonly List<ZDOID> Removed = new List<ZDOID>();

	private static Minimap _map;

	private static ZDOMan _manager;

	private static Player _player;

	private static float _next;

	private static readonly Func<Minimap, Vector3, bool> Explored = AccessTools.MethodDelegate<Func<Minimap, Vector3, bool>>(AccessTools.Method(typeof(Minimap), "IsExplored"));

	internal static void Poll()
	{
		Minimap instance = Minimap.instance;
		if (instance != _map || _manager != ZDOMan.instance || _player != Player.m_localPlayer)
		{
			Clear();
			_map = instance;
			_manager = ZDOMan.instance;
			_player = Player.m_localPlayer;
			_next = 0f;
		}
		if (PortalMap.Active || instance == null || Player.m_localPlayer == null || ZDOMan.instance == null || AllInOnePlugin.AutoPinPortals == null || !AllInOnePlugin.AutoPinPortals.Value)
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
			Seen.Clear();
			foreach (ZDO portal in ZDOMan.instance.GetPortalList())
			{
				if (portal != null && Explored(instance, portal.GetPosition()))
				{
					Seen.Add(portal.m_uid);
					string text = PortalMapNetwork.FilterTag(portal.GetString(ZDOVars.s_tag), portal.GetString(ZDOVars.s_tagauthor));
					string text2 = "$piece_portal" + (string.IsNullOrEmpty(text) ? "" : (": " + text.RemoveRichTextTags()));
					if (Pins.TryGetValue(portal.m_uid, out var value) && value.m_name != text2)
					{
						instance.RemovePin(value);
						Pins.Remove(portal.m_uid);
						value = null;
					}
					if (value == null)
					{
						value = instance.AddPin(portal.GetPosition(), Minimap.PinType.Icon4, text2, save: false, isChecked: false, 0L);
						Pins[portal.m_uid] = value;
					}
					value.m_name = text2;
					value.m_pos = portal.GetPosition();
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
			foreach (ZDOID item in Removed)
			{
				instance.RemovePin(Pins[item]);
				Pins.Remove(item);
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
