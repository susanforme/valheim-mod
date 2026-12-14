// HUDCompass 1.2.1 (Neobotics). Use the game's pin sprites and AllInOne's shared portal pins.
using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

internal static class Compass
{
	private static ConfigEntry<bool> enabled, visible, facePlayer, hideMap, hideMist, hideFog, hideCombat,
		hideIndoors, hideRunning, centerMark, players, dynamicHud, fullNames, removeDeath;
	private static ConfigEntry<float> scale, min, max, combatDelay, size, smallest;
	private static ConfigEntry<int> offset;
	private static ConfigEntry<KeyboardShortcut> toggle;
	private static ConfigEntry<Color> ink, pinColor, needle;
	private static readonly Filter IgnoreNames = new(), IgnoreTypes = new(), FullSize = new();
	private static readonly List<Mark> Marks = new();

	// Private game fields in some builds. Keep bindings out of config registration on a dedicated server.
	private static class Access
	{
		internal static readonly AccessTools.FieldRef<Minimap, List<Minimap.PinData>> Pins = AccessTools.FieldRefAccess<Minimap, List<Minimap.PinData>>("m_pins");
		internal static readonly AccessTools.FieldRef<Minimap, List<Minimap.PinData>> Players = AccessTools.FieldRefAccess<Minimap, List<Minimap.PinData>>("m_playerPins");
		internal static readonly AccessTools.FieldRef<Minimap, List<Minimap.PinData>> Pings = AccessTools.FieldRefAccess<Minimap, List<Minimap.PinData>>("m_pingPins");
		internal static readonly AccessTools.FieldRef<Minimap, List<Minimap.PinData>> Shouts = AccessTools.FieldRefAccess<Minimap, List<Minimap.PinData>>("m_shoutPins");
		internal static readonly AccessTools.FieldRef<Minimap, Minimap.PinData> Death = AccessTools.FieldRefAccess<Minimap, Minimap.PinData>("m_deathPin");
		internal static readonly AccessTools.FieldRef<Minimap, Dictionary<Vector3,Minimap.PinData>> Locations = AccessTools.FieldRefAccess<Minimap, Dictionary<Vector3,Minimap.PinData>>("m_locationPins");
		internal static readonly AccessTools.FieldRef<Minimap, bool[]> Visible = AccessTools.FieldRefAccess<Minimap, bool[]>("m_visibleIconTypes");
	}
	private static readonly string[] Directions = { "Compass.N", "Compass.NE", "Compass.E", "Compass.SE", "Compass.S", "Compass.SW", "Compass.W", "Compass.NW" };
	private static GUIStyle label;
	private static float combatUntil, refresh;
	private static bool hidden;
	private static Player player;
	private static Minimap map;

	internal static bool Enabled => Settings.Ready && enabled?.Value == true;
	internal static bool HasMap => !Game.m_noMap && ZoneSystem.instance && !ZoneSystem.instance.GetGlobalKey("nomap");

	internal static void Initialize()
	{
		string section = "Compass - General", group = Loc.T("Compass.HUD_compass");
		ConfigEntry<T> Bind<T>(string key, T value, string name, string help, bool local = false, AcceptableValueBase range = null) =>
			Settings.Module(section, key, value, group, name, help, local, range);
		enabled = Bind("Enabled", true, Loc.T("Compass.Enable_Compass"), Loc.T("config.Compass.Enabled.help"));
		visible = Bind("Visible", true, Loc.T("Compass.Show_Compass"), Loc.T("Compass.Visible"), true);
		toggle = Bind("Toggle", new KeyboardShortcut(KeyCode.C, KeyCode.LeftAlt), Loc.T("Compass.Toggle_Compass_Key"), Loc.T("Compass.Toggle"), true);
		facePlayer = Bind("PlayerDirection", false, Loc.T("Compass.Use_Player_Direction"), Loc.T("config.Compass.PlayerDirection.help"), true);
		scale = Bind("Scale", .75f, Loc.T("Compass.Compass_Scale"), Loc.T("Compass.Scale"), true, new AcceptableValueRange<float>(.4f, 2f));
		offset = Bind("OffsetY", 0, Loc.T("Compass.Offset_Y"), Loc.T("Compass.Offset_Y_2"), true, new AcceptableValueRange<int>(0, 1000));
		min = Bind("MinimumDistance", 1f, Loc.T("Compass.Distance_Minimum"), Loc.T("config.Compass.MinimumDistance.help"), range: new AcceptableValueRange<float>(0, 1000));
		max = Bind("MaximumDistance", 300f, Loc.T("Compass.Distance_Maximum"), Loc.T("config.Compass.MaximumDistance.help"), range: new AcceptableValueRange<float>(1, 20000));
		size = Bind("PinScale", 1f, Loc.T("Compass.Pins_Scale"), Loc.T("Compass.Pin_Scale"), true, new AcceptableValueRange<float>(.3f, 3f));
		smallest = Bind("MinimumPinSize", .25f, Loc.T("Compass.Minimum_Pin_Size"), Loc.T("config.Compass.MinimumPinSize.help"), true, new AcceptableValueRange<float>(.1f, 1f));
		centerMark = Bind("Center", true, Loc.T("Compass.Show_Center_Mark"), Loc.T("Compass.Center"), true);
		hideMap = Bind("HideOnMap", true, Loc.T("Compass.Hide_HUD_While_Map_Open"), Loc.T("config.Compass.HideOnMap.help"), true);
		players = Bind("Players", true, Loc.T("Compass.Player_Pin_Visibility"), Loc.T("config.Compass.Players.help"));
		dynamicHud = Bind("Dynamic", true, Loc.T("Compass.Show_dynamic_pins_on_compass"), Loc.T("config.Compass.Dynamic.help"), true);
		fullNames = Bind("Names", true, Loc.T("Compass.Names"), Loc.T("config.Compass.Names.help"), true);
		ink = Bind("Color", new Color(1f,.87f,.62f), Loc.T("Compass.Compass_Color"), Loc.T("Compass.Color"), true);
		pinColor = Bind("PinColor", Color.white, Loc.T("Compass.Pin_Color"), Loc.T("Compass.Pin_Color_2"), true);
		needle = Bind("Needle", Color.yellow, Loc.T("Compass.Center_Mark_Color"), Loc.T("Compass.Needle"), true);
		IgnoreNames.Bind("IgnoreNames", Loc.T("Compass.Pin_Names"), "");
		IgnoreTypes.Bind("IgnoreTypes", Loc.T("Compass.Pin_Types"), "Shout,Ping");
		FullSize.Bind("FullSize", Loc.T("Compass.Always_Visible"), "");
		hideMist = Bind("HideInMist", false, Loc.T("Compass.Hide_Compass_in_Mist"), Loc.T("Compass.Hide_In_Mist"));
		hideFog = Bind("HideInFog", false, Loc.T("Compass.Hide_Compass_in_Fog"), Loc.T("config.Compass.HideInFog.help"));
		hideRunning = Bind("HideRunning", false, Loc.T("Compass.Hide_Compass_While_Running"), Loc.T("Compass.Hide_Running"));
		hideIndoors = Bind("HideIndoors", false, Loc.T("Compass.Hide_Compass_Indoors"), Loc.T("Compass.Hide_Indoors"));
		hideCombat = Bind("HideCombat", false, Loc.T("Compass.Hide_Compass_in_Combat"), Loc.T("Compass.Hide_Combat"));
		combatDelay = Bind("CombatDelay", 2f, Loc.T("Compass.Hide_Compass_in_Combat_delay"), Loc.T("Compass.Combat_Delay"), range: new AcceptableValueRange<float>(0, 60));
		removeDeath = Bind("RemoveDeath", false, Loc.T("Compass.Auto_Remove_Death_Pin"), Loc.T("config.Compass.RemoveDeath.help"), true);
		PortalPins.Bind();
		VehicleNames.Bind();
	}

	private sealed class Filter
	{
		private string[] patterns = Array.Empty<string>();
		internal void Bind(string key, string name, string initial)
		{
			var entry = Settings.Module("Compass - Filters", key, initial, Loc.T("Compass.Compass_pin_filter"), name,
				Loc.T("config.Compass.Compass_Filters.help"), local: true);
			void Load() => patterns = entry.Value.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
			entry.SettingChanged += (_, _) => Load();
			Load();
		}
		internal bool Matches(string text)
		{
			if (string.IsNullOrEmpty(text)) return false;
			foreach (var pattern in patterns)
			{
				var key = pattern.Trim();
				if (key.StartsWith("*") ? text.EndsWith(key.Substring(1), StringComparison.OrdinalIgnoreCase)
					: key.EndsWith("*") ? text.StartsWith(key.Substring(0, key.Length - 1), StringComparison.OrdinalIgnoreCase)
					: text.Equals(key, StringComparison.OrdinalIgnoreCase)) return true;
			}
			return false;
		}
	}

	private struct Mark
	{
		internal float Angle, Distance, Size;
		internal Color Tint;
		internal string Name;
		internal Sprite Icon;
	}

	internal static void Tick()
	{
		VehicleNames.Tick();
		if (Settings.Dedicated) return;
		if (!ReferenceEquals(player, Player.m_localPlayer) || !ReferenceEquals(map, Minimap.instance) || !Settings.Ready)
		{
			Reset();
			player = Player.m_localPlayer;
			map = Minimap.instance;
		}
		if (!player || !map || !Enabled) return;
		if (!GameplayWindows.AnyOpen && !InventoryGui.IsVisible() && !TextInput.IsVisible() && (!Chat.instance || !Chat.instance.HasFocus()) &&
			toggle.Value.IsDown()) visible.Value = !visible.Value;
		if (!visible.Value) return;
		if (hideCombat.Value && (player.InAttack() || player.IsStaggering())) combatUntil = Time.time + combatDelay.Value;
		if (Time.unscaledTime < refresh) return;
		refresh = Time.unscaledTime + .2f;
		var pos = player.transform.position;
		hidden = (hideMist.Value && ParticleMist.IsInMist(pos)) || (hideFog.Value && RenderSettings.fog && RenderSettings.fogDensity > .5f)
			|| (hideIndoors.Value && (player.InInterior() || player.InShelter())) || (hideRunning.Value && player.IsRunning());
		Marks.Clear();
		if (hidden || !HasMap) return;
		foreach (var pin in Access.Pins(map))
			if (!PortalPins.IsDynamic(pin)) Add(pin, pos);
		foreach (var pin in Access.Locations(map).Values) Add(pin, pos);
		if (players.Value) foreach (var pin in Access.Players(map)) Add(pin, pos);
		foreach (var pin in Access.Pings(map)) Add(pin, pos);
		foreach (var pin in Access.Shouts(map)) Add(pin, pos);
		if (Access.Death(map) != null && !Access.Pins(map).Contains(Access.Death(map))) Add(Access.Death(map), pos);
		if (dynamicHud.Value) PortalPins.Collect(pos);
		Marks.Sort((a,b) => b.Distance.CompareTo(a.Distance));
	}

	private static void Add(Minimap.PinData pin, Vector3 pos)
	{
		if (pin == null || pin.m_checked || !pin.m_icon || pin.m_type == Minimap.PinType.Player && !players.Value) return;
		int type = (int)pin.m_type;
		if (type >= 0 && type < Access.Visible(map).Length && !Access.Visible(map)[type]) return;
		Add(pos, pin.m_pos, pin.m_name, pin.m_icon, pinColor.Value, pin.m_type.ToString());
	}

	internal static void Add(Vector3 pos, Vector3 target, string name, Sprite icon, Color tint, string type)
	{
		Vector3 delta = target - pos;
		float distance = Mathf.Sqrt(delta.x * delta.x + delta.z * delta.z);
		if (!(distance >= min.Value && distance <= max.Value) || IgnoreTypes.Matches(type)) return;
		name = Localization.instance.Localize(name ?? "").RemoveRichTextTags();
		if (IgnoreNames.Matches(name)) return;
		float ratio = FullSize.Matches(type) || FullSize.Matches(name) ? 1 : Mathf.Lerp(1, smallest.Value, distance / max.Value);
		Marks.Add(new Mark { Angle = Mathf.Atan2(delta.x, delta.z) * Mathf.Rad2Deg, Distance = distance,
			Name = name, Icon = icon, Tint = tint, Size = ratio * size.Value * 26f });
	}

	internal static void Draw()
	{
		if (Event.current.type != EventType.Repaint || !Enabled || !visible.Value || !player || !map || hidden ||
			!Hud.instance || Hud.IsUserHidden() || (hideMap.Value && map.m_mode == Minimap.MapMode.Large) ||
			(hideCombat.Value && Time.time < combatUntil) || player.IsDead()) return;
		var cam = Utils.GetMainCamera();
		if (!cam) return;
		float heading = (facePlayer.Value ? player.transform : cam.transform).eulerAngles.y;
		float s = Mathf.Min(scale.Value, UiScale.Width / 830f);
		float top = offset.Value;
		if (AllInOnePlugin.ShowClock.Value && Mathf.Abs(AllInOnePlugin.ClockX.Value - .5f) < .25f && AllInOnePlugin.ClockY.Value == 0)
			top = Mathf.Max(top, 6f + .28f * AllInOnePlugin.ClockSize.Value);
		float x = UiScale.Width / 2, y = Mathf.Min(UiScale.Height - 68*s, top + 26*s);
		GameplayWindows.EnsureStyles();
		label ??= new GUIStyle(GameplayWindows.LabelStyle) { alignment = TextAnchor.MiddleCenter, richText = false };
		label.fontSize = Mathf.RoundToInt(17*s);
		var old = GUI.color;
		try
		{
			GUI.color = new Color(.045f,.034f,.025f,.65f);
			GUI.DrawTexture(new Rect(x-368*s,y-21*s,736*s,42*s), Texture2D.whiteTexture);
			GUI.color = ink.Value;
			GUI.DrawTexture(new Rect(x-360*s,y+13*s,720*s,s), Texture2D.whiteTexture);
			for (int i = 0; i < 72; ++i)
			{
				float angle = Mathf.DeltaAngle(heading, i*5f);
				if (Mathf.Abs(angle) > 90) continue;
				float u = x + angle*4*s;
				float height = i%9 == 0 ? 9 : i%3 == 0 ? 6 : 3;
				GUI.DrawTexture(new Rect(u,y+(13-height)*s,s,height*s),Texture2D.whiteTexture);
				if (i%9 == 0) GUI.Label(new Rect(u-32*s,y-20*s,64*s,24*s),Loc.T(Directions[i/9]),label);
			}
			if (centerMark.Value)
			{
				GUI.color = needle.Value;
				GUI.DrawTexture(new Rect(x-s,y+3*s,2*s,18*s),Texture2D.whiteTexture);
			}
			float nearest = 6;
			Mark focus = default;
			foreach (var mark in Marks)
			{
				float angle = Mathf.DeltaAngle(heading, mark.Angle);
				if (Mathf.Abs(angle) > 90) continue;
				float u = x+angle*4*s, d = mark.Size*s;
				GUI.color = mark.Tint;
				var icon = mark.Icon;
				if (icon && icon.texture && (!icon.packed || icon.packingMode != SpritePackingMode.Tight))
				{
					var r = icon.textureRect;
					float w = icon.texture.width, h = icon.texture.height;
					GUI.DrawTextureWithTexCoords(new Rect(u-d/2,y+24*s-d/2,d,d),icon.texture,new Rect(r.x/w,r.y/h,r.width/w,r.height/h));
				}
				else GUI.Label(new Rect(u-12*s,y+11*s,24*s,26*s),"◆",label);
				if (Mathf.Abs(angle) <= nearest) { nearest = Mathf.Abs(angle); focus = mark; }
			}
			if (fullNames.Value && !string.IsNullOrEmpty(focus.Name))
			{
				GUI.color = Color.white;
				GUI.Label(new Rect(x-170*s,y+38*s,340*s,26*s),Loc.T("Compass.m", focus.Name, focus.Distance),label);
			}
		}
		finally { GUI.color = old; }
	}

	private static void Reset()
	{
		Marks.Clear();
		PortalPins.Reset();
		refresh = combatUntil = 0;
		hidden = false;
		map = null;
		player = null;
	}

	internal static void Shutdown() { Reset(); VehicleNames.Reset(); }

	[HarmonyPatch(typeof(TombStone), "OnTakeAllSuccess")]
	private static class Recovered
	{
		private static void Prefix(TombStone __instance)
		{
			if (!Enabled || !removeDeath.Value || !player || !map || !__instance) return;
			var zdo = __instance.GetComponent<ZNetView>()?.GetZDO();
			if (zdo == null || zdo.GetLong(ZDOVars.s_owner) != player.GetPlayerID()) return;
			var location = zdo.GetVec3(ZDOVars.s_spawnPoint, __instance.transform.position);
			foreach (var pin in Access.Pins(map))
				if (pin.m_type == Minimap.PinType.Death && new Vector2(pin.m_pos.x - location.x, pin.m_pos.z - location.z).sqrMagnitude < .01f)
				{
					map.RemovePin(pin);
					break;
				}
		}
	}
}
