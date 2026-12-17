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
	private static readonly CompassFilter IgnoreNames = new(), IgnoreTypes = new(), FullSize = new();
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
	private static Texture2D ruler;
	private static readonly GUIContent[] Titles = new GUIContent[8];
	private static readonly HashSet<string> Prepared = new(StringComparer.Ordinal);
	private static string language, focusName;
	private static GUIContent focusText, fallbackIcon;
	private static int focusDistance;
	private static bool warmTitles;
	private static float combatUntil, refresh;
	private static bool hidden;
	private static Player player => MapDomain.Viewer;
	private static Minimap map => MapDomain.Map;

	internal static bool Enabled => Settings.Ready && enabled?.Value == true;
	internal static bool HasMap => !Game.m_noMap && ZoneSystem.instance && !ZoneSystem.instance.GetGlobalKey("nomap");

	internal static void Initialize()
	{
		string section = "Compass - General", group = Loc.T("Compass.HUD_compass");
		ConfigEntry<T> Bind<T>(string key, T value, string name, string help, AcceptableValueBase range = null) =>
			Settings.Module(section, key, value, group, name, help, local: true, range: range);
		enabled = Bind("Enabled", true, Loc.T("Compass.Enable_Compass"), Loc.T("config.Compass.Enabled.help"));
		visible = Bind("Visible", true, Loc.T("Compass.Show_Compass"), Loc.T("Compass.Visible"));
		toggle = Bind("Toggle", new KeyboardShortcut(KeyCode.C, KeyCode.LeftAlt), Loc.T("Compass.Toggle_Compass_Key"), Loc.T("Compass.Toggle"));
		facePlayer = Bind("PlayerDirection", false, Loc.T("Compass.Use_Player_Direction"), Loc.T("config.Compass.PlayerDirection.help"));
		scale = Bind("Scale", .75f, Loc.T("Compass.Compass_Scale"), Loc.T("Compass.Scale"), new AcceptableValueRange<float>(.4f, 2f));
		offset = Bind("OffsetY", 0, Loc.T("Compass.Offset_Y"), Loc.T("Compass.Offset_Y_2"), new AcceptableValueRange<int>(0, 1000));
		min = Bind("MinimumDistance", 1f, Loc.T("Compass.Distance_Minimum"), Loc.T("config.Compass.MinimumDistance.help"), range: new AcceptableValueRange<float>(0, 1000));
		max = Bind("MaximumDistance", 300f, Loc.T("Compass.Distance_Maximum"), Loc.T("config.Compass.MaximumDistance.help"), range: new AcceptableValueRange<float>(1, 20000));
		size = Bind("PinScale", 1f, Loc.T("Compass.Pins_Scale"), Loc.T("Compass.Pin_Scale"), new AcceptableValueRange<float>(.3f, 3f));
		smallest = Bind("MinimumPinSize", .25f, Loc.T("Compass.Minimum_Pin_Size"), Loc.T("config.Compass.MinimumPinSize.help"), new AcceptableValueRange<float>(.1f, 1f));
		centerMark = Bind("Center", true, Loc.T("Compass.Show_Center_Mark"), Loc.T("Compass.Center"));
		hideMap = Bind("HideOnMap", true, Loc.T("Compass.Hide_HUD_While_Map_Open"), Loc.T("config.Compass.HideOnMap.help"));
		players = Bind("Players", true, Loc.T("Compass.Player_Pin_Visibility"), Loc.T("config.Compass.Players.help"));
		dynamicHud = Bind("Dynamic", true, Loc.T("Compass.Show_dynamic_pins_on_compass"), Loc.T("config.Compass.Dynamic.help"));
		fullNames = Bind("Names", true, Loc.T("Compass.Names"), Loc.T("config.Compass.Names.help"));
		ink = Bind("Color", new Color(1f,.87f,.62f), Loc.T("Compass.Compass_Color"), Loc.T("Compass.Color"));
		pinColor = Bind("PinColor", Color.white, Loc.T("Compass.Pin_Color"), Loc.T("Compass.Pin_Color_2"));
		needle = Bind("Needle", Color.yellow, Loc.T("Compass.Center_Mark_Color"), Loc.T("Compass.Needle"));
		BindFilter(IgnoreNames, "IgnoreNames", Loc.T("Compass.Pin_Names"), "");
		BindFilter(IgnoreTypes, "IgnoreTypes", Loc.T("Compass.Pin_Types"), "Shout,Ping");
		BindFilter(FullSize, "FullSize", Loc.T("Compass.Always_Visible"), "");
		hideMist = Bind("HideInMist", false, Loc.T("Compass.Hide_Compass_in_Mist"), Loc.T("Compass.Hide_In_Mist"));
		hideFog = Bind("HideInFog", false, Loc.T("Compass.Hide_Compass_in_Fog"), Loc.T("config.Compass.HideInFog.help"));
		hideRunning = Bind("HideRunning", false, Loc.T("Compass.Hide_Compass_While_Running"), Loc.T("Compass.Hide_Running"));
		hideIndoors = Bind("HideIndoors", false, Loc.T("Compass.Hide_Compass_Indoors"), Loc.T("Compass.Hide_Indoors"));
		hideCombat = Bind("HideCombat", false, Loc.T("Compass.Hide_Compass_in_Combat"), Loc.T("Compass.Hide_Combat"));
		combatDelay = Bind("CombatDelay", 2f, Loc.T("Compass.Hide_Compass_in_Combat_delay"), Loc.T("Compass.Combat_Delay"), range: new AcceptableValueRange<float>(0, 60));
		removeDeath = Bind("RemoveDeath", false, Loc.T("Compass.Auto_Remove_Death_Pin"), Loc.T("config.Compass.RemoveDeath.help"));
		PortalPins.Bind();
		VehicleNames.Bind();
	}

	private static void BindFilter(CompassFilter filter, string key, string name, string initial)
	{
		var entry = Settings.Module("Compass - Filters", key, initial, Loc.T("Compass.Compass_pin_filter"), name,
			Loc.T("config.Compass.Compass_Filters.help"), local: true);
		entry.SettingChanged += (_, _) => filter.Load(entry.Value);
		filter.Load(entry.Value);
	}

	private struct Mark
	{
		internal float Angle, Distance, Size;
		internal Color Tint;
		internal string Name;
		internal Texture2D Texture;
		internal Rect UV;
	}

	internal static void Tick()
	{
		if (!player || !map || !Enabled)
		{
			Hide();
			return;
		}
		if (!GameplayWindows.AnyOpen && !InventoryGui.IsVisible() && !TextInput.IsVisible() && (!Chat.instance || !Chat.instance.HasFocus()) &&
			toggle.Value.IsDown()) visible.Value = !visible.Value;
		if (!visible.Value)
		{
			Hide();
			return;
		}
		if (hideCombat.Value && (player.InAttack() || player.IsStaggering())) combatUntil = Time.time + combatDelay.Value;
		if (Time.unscaledTime < refresh) return;
		refresh = Time.unscaledTime + .2f;
		var pos = player.transform.position;
		hidden = (hideMist.Value && ParticleMist.IsInMist(pos)) || (hideFog.Value && RenderSettings.fog && RenderSettings.fogDensity > .5f)
			|| (hideIndoors.Value && (player.InInterior() || player.InShelter())) || (hideRunning.Value && player.IsRunning());
		Marks.Clear();
		if (hidden || !HasMap) return;
		try
		{
			var shown = Access.Visible(map);
			foreach (var pin in Access.Pins(map)) Add(pin, pos, shown);
			foreach (var pin in Access.Locations(map).Values) Add(pin, pos, shown);
			if (players.Value) foreach (var pin in Access.Players(map)) Add(pin, pos, shown);
			foreach (var pin in Access.Pings(map)) Add(pin, pos, shown);
			foreach (var pin in Access.Shouts(map)) Add(pin, pos, shown);
			Add(Access.Death(map), pos, shown);
		}
		finally { CompassPins.EndScan(); }
		if (dynamicHud.Value) PortalPins.Collect(pos);
		Marks.Sort((a,b) => b.Distance.CompareTo(a.Distance));
		PrepareText();
	}

	private static void Hide()
	{
		if (Marks.Count > 0) Marks.Clear();
		refresh = 0;
	}

	private static void Add(Minimap.PinData pin, Vector3 pos, bool[] shown)
	{
		if (pin == null || pin.m_checked || pin.m_type == Minimap.PinType.Player && !players.Value) return;
		int type = (int)pin.m_type;
		if (type >= 0 && type < shown.Length && !shown[type]) return;
		Add(pos, pin.m_pos, pin.m_name, pin.m_icon, pinColor.Value, null, pin);
	}

	internal static void Add(Vector3 pos, Vector3 target, string name, Sprite icon, Color tint, string type, Minimap.PinData pin = null)
	{
		Vector3 delta = target - pos;
		float distance = Mathf.Sqrt(delta.x * delta.x + delta.z * delta.z);
		if (!(distance >= min.Value && distance <= max.Value)) return;
		if (pin != null)
		{
			if (!CompassPins.FirstVisit(pin) || PortalPins.IsDynamic(pin) || !icon) return;
			type = CompassPins.TypeName(pin.m_type);
		}
		if (IgnoreTypes.Matches(type)) return;
		if (!string.IsNullOrEmpty(name))
		{
			name = Localization.instance.Localize(name);
			if (name.IndexOf('<') >= 0) name = name.RemoveRichTextTags();
		}
		if (IgnoreNames.Matches(name)) return;
		float ratio = FullSize.Matches(type) || FullSize.Matches(name) ? 1 : Mathf.Lerp(1, smallest.Value, distance / max.Value);
		var mark = new Mark { Angle = Mathf.Atan2(delta.x, delta.z) * Mathf.Rad2Deg, Distance = distance,
			Name = name, Tint = tint, Size = ratio * size.Value * 26f };
		// Resolve atlas coordinates on the existing pin refresh, outside OnGUI.
		if (icon && (!icon.packed || icon.packingMode != SpritePackingMode.Tight) && icon.texture)
		{
			var texture = icon.texture;
			var r = icon.textureRect;
			float w = texture.width, h = texture.height;
			mark.Texture = texture;
			mark.UV = new Rect(r.x / w, r.y / h, r.width / w, r.height / h);
		}
		Marks.Add(mark);
	}

	private static Texture2D Ruler()
	{
		if (ruler) return ruler;
		const int width = CompassRuler.Width, height = CompassRuler.Height;
		// Transparent white padding avoids dark edges and vertical wrapping.
		var pixels = new Color32[width * (height + 2)];
		for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32(255, 255, 255, 0);
		for (int i = 0; i < 72; ++i)
			for (int row = 0; row < CompassRuler.TickHeight(i); ++row)
				pixels[(row + 1) * width + i * 20] = new Color32(255, 255, 255, 255);
		ruler = new Texture2D(width, height + 2, TextureFormat.RGBA32, false)
		{
			hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear
		};
		ruler.SetPixels32(pixels);
		ruler.Apply(false, true);
		return ruler;
	}

	private static void Style(int fontSize)
	{
		var source = GameplayWindows.LabelStyle;
		var font = source.font ? source.font : GUI.skin.font;
		if (label != null && label.font == font && label.fontSize == fontSize && language == Loc.CurrentLanguage) return;
		label = new GUIStyle(source) { font = font, alignment = TextAnchor.MiddleCenter, richText = false, fontSize = fontSize };
		language = Loc.CurrentLanguage;
		for (int i = 0; i < Titles.Length; ++i) Titles[i] = new GUIContent(Loc.T(Directions[i]));
		// GUI.Label(string) rebuilds GUIContent.Temp's whitespace suffix on every repaint.
		fallbackIcon ??= new GUIContent("◆");
		focusText ??= new GUIContent();
		focusName = null;
		warmTitles = true;
		Prepared.Clear();
	}

	// Bound glyph work to a single request per pin refresh. Dynamic fonts can
	// evict glyphs, so normal GUI.Label rendering remains the source of truth.
	private static void PrepareText()
	{
		if (label == null || !label.font || !label.font.dynamic || language != Loc.CurrentLanguage) return;
		using var trace = FrameTrace.Measure(Phase.CompassGlyphs);
		if (warmTitles)
		{
			warmTitles = false;
			string text = Loc.T("Compass.m", "0123456789", 0) + fallbackIcon.text;
			foreach (var title in Titles) text += title.text;
			label.font.RequestCharactersInTexture(text, label.fontSize, label.fontStyle);
			return;
		}
		if (!fullNames.Value || Prepared.Count >= 128 || Marks.Count == 0 || Time.unscaledDeltaTime > .020f ||
			FrameBudget.Busy || FrameBudget.RemainingMs <= 0) return;
		var cam = Utils.GetMainCamera();
		if (!cam) return;
		float heading = (facePlayer.Value ? player.transform : cam.transform).eulerAngles.y;
		// A fast turn can cover many pins between refreshes. Warm the next
		// likely focus first, using distance only to break ties.
		float best = float.MaxValue, other = float.MaxValue;
		string next = null, second = null;
		for (int i = Marks.Count - 1; i >= 0; --i)
		{
			string text = Marks[i].Name;
			if (string.IsNullOrEmpty(text) || text.Length > 48 || Prepared.Contains(text)) continue;
			float angle = Mathf.Abs(Mathf.DeltaAngle(heading, Marks[i].Angle));
			if (angle >= other || text == next) continue;
			if (angle >= best) { other = angle; second = text; continue; }
			other = best;
			second = next;
			best = angle;
			next = text;
		}
		if (next == null) return;
		Prepared.Add(next);
		if (second != null && Prepared.Count < 128 && next.Length + second.Length <= 48)
		{
			Prepared.Add(second);
			next += second;
		}
		label.font.RequestCharactersInTexture(next, label.fontSize, label.fontStyle);
	}

	internal static void Draw()
	{
		if (Event.current.type != EventType.Repaint || !Enabled || !visible.Value || !player || !map || hidden ||
			!Hud.instance || Hud.IsUserHidden() || (hideMap.Value && map.m_mode == Minimap.MapMode.Large) ||
			(hideCombat.Value && Time.time < combatUntil) || player.IsDead()) return;
		using var trace = FrameTrace.Measure(Phase.CompassDraw);
		var cam = Utils.GetMainCamera();
		if (!cam) return;
		float heading = (facePlayer.Value ? player.transform : cam.transform).eulerAngles.y;
		float s = Mathf.Min(scale.Value, UiScale.Width / 830f);
		float top = offset.Value;
		if (AllInOnePlugin.ShowClock.Value && Mathf.Abs(AllInOnePlugin.ClockX.Value - .5f) < .25f && AllInOnePlugin.ClockY.Value == 0)
			top = Mathf.Max(top, 6f + .28f * AllInOnePlugin.ClockSize.Value);
		float x = UiScale.Width / 2, y = Mathf.Min(UiScale.Height - 68*s, top + 26*s);
		Style(Mathf.RoundToInt(17*s));
		var old = GUI.color;
		try
		{
			using (FrameTrace.Measure(Phase.CompassScale))
			{
				GameplayWindows.Panel(new Rect(x-380*s,y-29*s,760*s,58*s), .82f);
				GUI.color = ink.Value;
				GUI.DrawTexture(new Rect(x-360*s,y+13*s,720*s,s), Texture2D.whiteTexture);
				GUI.DrawTextureWithTexCoords(new Rect(x-360*s,y+4*s,720*s,9*s), Ruler(),
					new Rect(CompassRuler.Left(heading), 1f/11f, .5f, 9f/11f));
			}
			using (FrameTrace.Measure(Phase.CompassTitles))
			{
				for (int i = 0; i < Titles.Length; ++i)
				{
					float angle = Mathf.DeltaAngle(heading, i*45f);
					if (Mathf.Abs(angle) > 90) continue;
					GUI.Label(new Rect(x + angle*4*s-32*s,y-20*s,64*s,24*s), Titles[i], label);
				}
				if (centerMark.Value)
				{
					GUI.color = needle.Value;
					GUI.DrawTexture(new Rect(x-s,y+3*s,2*s,18*s),Texture2D.whiteTexture);
				}
			}
			float nearest = 6;
			Mark focus = default;
			using (FrameTrace.Measure(Phase.CompassIcons))
			{
				foreach (var mark in Marks)
				{
					float angle = Mathf.DeltaAngle(heading, mark.Angle);
					if (Mathf.Abs(angle) > 90) continue;
					float u = x+angle*4*s, d = mark.Size*s;
					GUI.color = mark.Tint;
					if (mark.Texture) GUI.DrawTextureWithTexCoords(new Rect(u-d/2,y+24*s-d/2,d,d), mark.Texture, mark.UV);
					else GUI.Label(new Rect(u-12*s,y+11*s,24*s,26*s),fallbackIcon,label);
					if (Mathf.Abs(angle) <= nearest) { nearest = Mathf.Abs(angle); focus = mark; }
				}
			}
			if (fullNames.Value && !string.IsNullOrEmpty(focus.Name))
			{
				using var focusTrace = FrameTrace.Measure(Phase.CompassFocus);
				int meters = Mathf.FloorToInt(focus.Distance + .5f);
				if (focus.Name != focusName || meters != focusDistance)
				{
					using var format = FrameTrace.Measure(Phase.CompassFormat);
					focusName = focus.Name;
					focusDistance = meters;
					focusText.text = Loc.T("Compass.m", focusName, focusDistance);
				}
				GUI.color = Color.white;
				using var draw = FrameTrace.Measure(Phase.CompassLabel);
				GUI.Label(new Rect(x-170*s,y+38*s,340*s,26*s), focusText, label);
			}
		}
		finally { GUI.color = old; }
	}

	internal static void Reset()
	{
		Marks.Clear();
		Marks.Capacity = 0;
		CompassPins.Reset();
		Prepared.Clear();
		if (ruler) UnityEngine.Object.Destroy(ruler);
		ruler = null;
		label = null;
		language = focusName = null;
		focusText = fallbackIcon = null;
		refresh = combatUntil = 0;
		hidden = false;
	}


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
