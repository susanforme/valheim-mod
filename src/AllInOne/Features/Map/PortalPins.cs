using System.Collections.Generic;
using BepInEx.Configuration;
using UnityEngine;
using HarmonyLib;

namespace AllInOne;

// One transient marker per ZDO. Choosing a destination temporarily hands portal pins to PortalMap.
internal static class PortalPins
{
	private sealed class Marker
	{
		internal Minimap.PinData Pin;
		internal Vector3 Position;
		internal string Name, Type;
		internal Sprite Icon;
		internal Color Tint;
	}

	private static class Access
	{
		internal static readonly AccessTools.FieldRef<ZDOMan, Dictionary<ZDOID, ZDO>> Objects =
			AccessTools.FieldRefAccess<ZDOMan, Dictionary<ZDOID, ZDO>>("m_objectsByID");
		internal static readonly System.Func<Minimap, Vector3, bool> Explored =
			AccessTools.MethodDelegate<System.Func<Minimap, Vector3, bool>>(AccessTools.Method(typeof(Minimap), "IsExplored", new[] { typeof(Vector3) }));
	}

	private static readonly Dictionary<ZDOID, Marker> Markers = new();
	private static readonly HashSet<Minimap.PinData> Dynamic = new();
	private static readonly Dictionary<int, (string type, Piece piece)> Vehicles = new();
	private static readonly HashSet<ZDOID> Seen = new();
	private static readonly List<ZDOID> Removed = new();
	private static ConfigEntry<bool> ships, carts, names, mapPins;
	private static ConfigEntry<Color> shipColor, cartColor, portalColor, activeColor;
	private static Minimap map;
	private static ZDOMan manager;
	private static float next;
	private static bool choosing;

	internal static void Bind()
	{
		string section = "Compass - Dynamic", group = Loc.T("PortalPins.Dynamic_compass_and_map_pins");
		ships = Settings.Module(section, "Ships", true, group, Loc.T("PortalPins.Show_Ships"), Loc.T("config.PortalPins.Ships.help"), local: true);
		carts = Settings.Module(section, "Carts", true, group, Loc.T("PortalPins.Show_Carts"), Loc.T("config.PortalPins.Carts.help"), local: true);
		mapPins = Settings.Module(section, "OnMap", true, group, Loc.T("PortalPins.Show_dynamic_pins_on_map"), Loc.T("config.PortalPins.OnMap.help"), local: true);
		names = Settings.Module(section, "Names", true, group, Loc.T("PortalPins.Show_dynamic_names_on_map"), Loc.T("config.PortalPins.Names.help"), local: true);
		shipColor = Settings.Module(section, "ShipColor", Color.yellow, group, Loc.T("PortalPins.Ship_color"), Loc.T("config.PortalPins.ShipColor.help"), local: true);
		cartColor = Settings.Module(section, "CartColor", Color.cyan, group, Loc.T("PortalPins.Cart_color"), Loc.T("config.PortalPins.CartColor.help"), local: true);
		portalColor = Settings.Module(section, "PortalColor", Color.white, group, Loc.T("PortalPins.Portal_color"), Loc.T("config.PortalPins.PortalColor.help"), local: true);
		activeColor = Settings.Module(section, "ConnectedColor", new Color(1,.6f,.2f), group, Loc.T("PortalPins.Active_portal_color_on_map"), Loc.T("config.PortalPins.ConnectedColor.help"), local: true);
		Settings.File.SettingChanged += (_, e) =>
		{
			if (e.ChangedSetting == AllInOnePlugin.AutoPinPortals ||
				ConfigSchema.InGroup(e.ChangedSetting.Definition.Section, ConfigSchema.Compass)) next = 0;
		};
	}

	internal static bool IsDynamic(Minimap.PinData pin) => Dynamic.Contains(pin);
	internal static void Collect(Vector3 pos)
	{
		foreach (var m in Markers.Values)
			Compass.Add(pos, m.Position, m.Name, m.Icon, m.Tint, m.Type);
	}

	internal static void Poll()
	{
		if (!ReferenceEquals(map, Minimap.instance) || manager != ZDOMan.instance) Reset();
		if (!Minimap.instance || !Player.m_localPlayer || !ZNetScene.instance || ZDOMan.instance == null || !Compass.HasMap)
		{
			if (map) Reset();
			return;
		}
		if (!map)
		{
			map = Minimap.instance;
			manager = ZDOMan.instance;
			foreach (var prefab in ZNetScene.instance.m_prefabs)
			{
				if (!prefab || !prefab.TryGetComponent(out Piece piece)) continue;
				if (prefab.GetComponent<Ship>()) Vehicles[prefab.name.GetStableHashCode()] = ("Ship", piece);
				else if (prefab.GetComponent<Vagon>()) Vehicles[prefab.name.GetStableHashCode()] = ("Cart", piece);
			}
		}
		if (Time.unscaledTime < next && choosing == PortalMap.Active) return;
		choosing = PortalMap.Active;
		next = Time.unscaledTime + 2f;
		Seen.Clear();
		if (!choosing && AllInOnePlugin.AutoPinPortals.Value)
		{
			foreach (var portal in manager.GetPortalList())
			{
				if (portal == null || !portal.IsValid() || !Access.Explored(map, portal.GetPosition())) continue;
				string tag = PortalMapNetwork.FilterTag(portal.GetString(ZDOVars.s_tag), portal.GetString(ZDOVars.s_tagauthor));
				var prefab = ZNetScene.instance.GetPrefab(portal.GetPrefab());
				var piece = prefab ? prefab.GetComponent<Piece>() : null;
				Update(portal, "Portal", "$piece_portal" + (tag.Length > 0 ? ": " + tag.RemoveRichTextTags() : ""),
					piece ? piece.m_icon : null, portal.GetConnectionZDOID(ZDOExtraData.ConnectionType.Portal).IsNone() ? portalColor.Value : activeColor.Value);
			}
		}
		if (Compass.Enabled && (ships.Value || carts.Value))
		{
			foreach (var obj in Access.Objects(manager).Values)
			{
				if (obj == null || !Vehicles.TryGetValue(obj.GetPrefab(), out var model) || !obj.IsValid() ||
					!(model.type == "Ship" ? ships.Value : carts.Value) || !Access.Explored(map, obj.GetPosition())) continue;
				var name = VehicleNames.Display(obj);
				Update(obj, model.type, name.Length == 0 ? model.piece.m_name : name, model.piece.m_icon,
					model.type == "Ship" ? shipColor.Value : cartColor.Value);
			}
		}
		Removed.Clear();
		foreach (var id in Markers.Keys) if (!Seen.Contains(id)) Removed.Add(id);
		foreach (var id in Removed)
		{
			Remove(Markers[id]);
			Markers.Remove(id);
		}
	}

	private static void Update(ZDO obj, string type, string name, Sprite icon, Color color)
	{
		if (!Seen.Add(obj.m_uid)) return;
		if (!Markers.TryGetValue(obj.m_uid, out var m)) Markers[obj.m_uid] = m = new Marker();
		m.Position = obj.GetPosition();
		m.Name = name;
		m.Type = type;
		m.Icon = icon;
		m.Tint = color;
		string text = names.Value ? name : "";
		if (m.Pin != null && (!mapPins.Value || m.Pin.m_name != text)) Remove(m);
		if (!mapPins.Value) return;
		if (m.Pin == null)
		{
			m.Pin = map.AddPin(m.Position, Minimap.PinType.Icon4, text, save: false, isChecked: false, 0L);
			if (icon) m.Pin.m_icon = icon;
			Dynamic.Add(m.Pin);
		}
		m.Pin.m_pos = m.Position;
		if (m.Pin.m_iconElement) m.Pin.m_iconElement.color = color;
	}

	private static void Remove(Marker m)
	{
		if (m.Pin == null) return;
		if (map) map.RemovePin(m.Pin);
		Dynamic.Remove(m.Pin);
		m.Pin = null;
	}

	internal static void Reset()
	{
		foreach (var m in Markers.Values) Remove(m);
		Markers.Clear();
		Vehicles.Clear();
		Dynamic.Clear();
		Seen.Clear();
		Removed.Clear();
		map = null;
		manager = null;
		next = 0;
	}
}
