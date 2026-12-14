using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;
using static AllInOne.Sailing.SailingModule;

namespace AllInOne.Sailing;

[HarmonyPatch(typeof(Hud), nameof(Hud.UpdateShipHud))]
internal static class ShipSenseHud
{
	private enum SpeedUnit
	{
		[AllInOne.LocalizedDescription("sailing.unit.knots")] Knots,
		[AllInOne.LocalizedDescription("sailing.unit.mps")] MetersPerSecond,
		[AllInOne.LocalizedDescription("sailing.unit.kmh")] KilometersPerHour,
		[AllInOne.LocalizedDescription("sailing.unit.mph")] MilesPerHour
	}

	private enum HealthFormat
	{
		[AllInOne.LocalizedDescription("sailing.format.both")] Both,
		[AllInOne.LocalizedDescription("sailing.format.hp")] CurrentAndMax,
		[AllInOne.LocalizedDescription("sailing.format.percent")] PercentageOnly
	}

	private enum HudPosition
	{
		[AllInOne.LocalizedDescription("sailing.position.below")] BelowCompass,
		[AllInOne.LocalizedDescription("sailing.position.above")] AboveCompass,
		[AllInOne.LocalizedDescription("sailing.position.left")] LeftOfCompass,
		[AllInOne.LocalizedDescription("sailing.position.right")] BottomRight,
		[AllInOne.LocalizedDescription("sailing.position.center")] BottomCenter,
		[AllInOne.LocalizedDescription("sailing.position.custom")] Custom
	}

	private static ConfigEntry<bool> instruments, passenger, compass, speed, trend, health, bar, warnings, badge;
	private static ConfigEntry<float> threshold, offsetX, offsetY, scale;
	private static ConfigEntry<SpeedUnit> unit;
	private static ConfigEntry<HealthFormat> format;
	private static ConfigEntry<HudPosition> position;
	private static Ship ship;
	private static Vector3 previous;
	private static float lastSample, velocity, change, warnAt;
	private static bool reversing;
	private static GUIStyle label;
	private static string language;
	private static GameObject hiddenControls;

	internal static void Initialize()
	{
		instruments = Bind("ShipHud", true, Loc.T("sailing.config.hud"), Loc.T("sailing.config.hud.help"), local: true);
		passenger = Bind("PassengerHud", true, Loc.T("sailing.config.passenger"), Loc.T("sailing.config.passenger.help"), local: true);
		compass = Bind("ShowCompassForPassengers", true, Loc.T("sailing.config.compass"), Loc.T("sailing.config.compass.help"), local: true);
		speed = Bind("ShowSpeed", true, Loc.T("sailing.config.showSpeed"), Loc.T("sailing.config.showSpeed.help"), local: true);
		unit = Bind("SpeedUnit", SpeedUnit.Knots, Loc.T("sailing.config.unit"), Loc.T("sailing.config.unit.help"), local: true);
		trend = Bind("ShowTrendIndicator", true, Loc.T("sailing.config.trend"), Loc.T("sailing.config.trend.help"), local: true);
		health = Bind("ShowHealth", true, Loc.T("sailing.config.health"), Loc.T("sailing.config.health.help"), local: true);
		format = Bind("HealthFormat", HealthFormat.Both, Loc.T("sailing.config.format"), Loc.T("sailing.config.format.help"), local: true);
		bar = Bind("ShowHealthBar", true, Loc.T("sailing.config.bar"), Loc.T("sailing.config.bar.help"), local: true);
		warnings = Bind("LowHealthWarning", true, Loc.T("sailing.config.warning"), Loc.T("sailing.config.warning.help"), local: true);
		threshold = Bind("LowHealthThreshold", .3f, Loc.T("sailing.config.threshold"), Loc.T("sailing.config.threshold.help"), local: true, range: new AcceptableValueRange<float>(0, 1));
		badge = Bind("ShowTailwindBadge", true, Loc.T("sailing.config.badge"), Loc.T("sailing.config.badge.help"), local: true);
		position = Bind("HudPosition", HudPosition.BelowCompass, Loc.T("sailing.config.position"), Loc.T("sailing.config.position.help"), local: true);
		offsetX = Bind("HudOffsetX", 0f, Loc.T("sailing.config.offsetX"), Loc.T("sailing.config.offsetX.help"), local: true);
		offsetY = Bind("HudOffsetY", 0f, Loc.T("sailing.config.offsetY"), Loc.T("sailing.config.offsetY.help"), local: true);
		scale = Bind("HudScale", 1f, Loc.T("sailing.config.scale"), Loc.T("sailing.config.scale.help"), local: true, range: new AcceptableValueRange<float>(.5f, 2f));
	}

	internal static void Reset()
	{
		ship = null;
		lastSample = warnAt = velocity = change = 0f;
		reversing = false;
		RestoreControls();
	}

	private static void RestoreControls()
	{
		if (hiddenControls) hiddenControls.SetActive(true);
		hiddenControls = null;
	}

	private static Ship FindShip(Player player)
	{
		var current = player.GetControlledShip();
		if (!current && passenger.Value)
		{
			current = player.GetStandingOnShip();
			if (!current) current = Ship.GetLocalShip();
		}
		return current;
	}

	// Vanilla hides the whole ship HUD for passengers. Retain the native compass
	// and its position from LittleUI, without showing the previous helm controls.
	private static void Postfix(Hud __instance, Player player)
	{
		if (!Settings.Ready || !instruments.Value || !passenger.Value || !compass.Value || !player ||
			player.IsDead() || player.IsTeleporting() || player.GetControlledShip() || !__instance.IsVisible() ||
			!__instance.m_shipHudRoot || FindShip(player) is not Ship aboard || !aboard)
		{
			RestoreControls();
			return;
		}
		var controls = __instance.m_shipControlsRoot;
		if (controls && controls.activeSelf && controls != __instance.m_shipHudRoot &&
			__instance.m_shipWindIndicatorRoot && !__instance.m_shipWindIndicatorRoot.IsChildOf(controls.transform))
		{
			hiddenControls = controls;
			controls.SetActive(false);
		}
		__instance.m_shipHudRoot.SetActive(true);
		if (__instance.m_shipWindIndicatorRoot)
			__instance.m_shipWindIndicatorRoot.localRotation = Quaternion.Euler(0, 0, aboard.GetShipYawAngle());
		if (__instance.m_shipWindIconRoot)
			__instance.m_shipWindIconRoot.localRotation = Quaternion.Euler(0, 0, aboard.GetWindAngle());
		if (__instance.m_shipWindIcon)
			__instance.m_shipWindIcon.color = Color.Lerp(Color.gray, Color.white, aboard.GetWindAngleFactor());
	}

	internal static bool TryHealth(Ship vessel, out float current, out float maximum)
	{
		current = maximum = 0;
		if (!vessel.TryGetComponent(out WearNTear hull) || hull.m_health <= 0) return false;
		maximum = hull.m_health;
		current = maximum * Mathf.Clamp01(hull.GetHealthPercentage());
		return true;
	}

	internal static string Hull(float current, float maximum)
	{
		int percent = Mathf.RoundToInt(100f * current / maximum);
		int hp = Mathf.CeilToInt(current), max = Mathf.CeilToInt(maximum);
		return format.Value switch
		{
			HealthFormat.CurrentAndMax => Loc.T("sailing.hull", hp, max),
			HealthFormat.PercentageOnly => Loc.T("sailing.percent", percent),
			_ => Loc.T("sailing.hullBoth", hp, max, percent)
		};
	}

	internal static void Tick(Player player)
	{
		var active = instruments.Value ? FindShip(player) : null;
		if (!active) { ship = null; return; }
		float now = Time.unscaledTime;
		Vector3 point = active.transform.position;
		if (ship != active)
		{
			ship = active;
			previous = point;
			lastSample = now;
			change = velocity = warnAt = 0;
			reversing = false;
		}
		if (now - lastSample < .3f) return;
		var delta = point - previous;
		delta.y = 0;
		var motion = delta / (now - lastSample);
		if (ship.m_nview && ship.m_nview.IsOwner() && ship.m_body)
		{
			motion = ship.m_body.linearVelocity;
			motion.y = 0;
		}
		reversing = delta.sqrMagnitude <= 400 && Vector3.Dot(motion, ship.transform.forward) < -.25f;
		float sample = delta.sqrMagnitude > 400 ? 0 : Mathf.Lerp(velocity, motion.magnitude, .65f);
		change = sample - velocity;
		velocity = sample;
		previous = point;
		lastSample = now;
		if (warnings.Value && now >= warnAt && Hud.instance && Hud.instance.IsVisible() &&
			TryHealth(active, out float current, out float max) && current / max <= threshold.Value)
		{
			warnAt = now + 20f;
			player.Message(MessageHud.MessageType.Center, Loc.T("sailing.lowHull"));
		}
	}

	private static string Speed()
	{
		string text = unit.Value switch
		{
			SpeedUnit.KilometersPerHour => Loc.T("sailing.kmh", velocity * 3.6f),
			SpeedUnit.MilesPerHour => Loc.T("sailing.mph", velocity * 2.2369363f),
			SpeedUnit.MetersPerSecond => Loc.T("sailing.mps", velocity),
			_ => Loc.T("sailing.knots", velocity * 1.9438445f)
		};
		if (ShipPhysics.Anchored(ship.m_nview?.GetZDO())) return Loc.T("sailing.anchoredSpeed", text);
		if (reversing) text = Loc.T("sailing.reverse", text);
		if (!trend.Value) return text;
		return change > .05f ? Loc.T("sailing.accelerating", text) :
			change < -.05f ? Loc.T("sailing.decelerating", text) : Loc.T("sailing.cruising", text);
	}

	private static Rect Bounds(float width, float height)
	{
		float x = UiScale.Width - width - 24, y = UiScale.Height - height - 24;
		var wind = Hud.instance.m_shipWindIndicatorRoot;
		if (position.Value == HudPosition.Custom) x = y = 0;
		else if (position.Value == HudPosition.BottomCenter) x = (UiScale.Width - width) / 2;
		else if (position.Value != HudPosition.BottomRight && wind && wind.gameObject.activeInHierarchy)
		{
			var canvas = wind.GetComponentInParent<Canvas>();
			var camera = canvas ? canvas.worldCamera : null;
			Vector3 center = wind.TransformPoint(wind.rect.center);
			var screen = RectTransformUtility.WorldToScreenPoint(camera, center);
			float radius = Vector2.Distance(screen, RectTransformUtility.WorldToScreenPoint(camera,
				wind.TransformPoint(wind.rect.center + Vector2.right * (wind.rect.width * .5f)))) / UiScale.Current + 6;
			float cx = screen.x / UiScale.Current, cy = UiScale.Height - screen.y / UiScale.Current;
			x = cx - width / 2;
			y = cy + radius;
			if (position.Value == HudPosition.AboveCompass) y = cy - radius - height;
			if (position.Value == HudPosition.LeftOfCompass || y + height > UiScale.Height || y < 0)
			{
				x = cx - radius - width;
				y = cy - height / 2;
			}
		}
		return new Rect(Mathf.Clamp(x + offsetX.Value, 0, Mathf.Max(0, UiScale.Width - width)),
			Mathf.Clamp(y + offsetY.Value, 0, Mathf.Max(0, UiScale.Height - height)), width, height);
	}

	internal static void Draw(Ship rowShip, int gear)
	{
		if (!ship || !instruments.Value || !Hud.instance || !Hud.instance.IsVisible() ||
			Event.current.type != EventType.Repaint || GameplayWindows.AnyOpen || InventoryGui.IsVisible() || Menu.IsVisible()) return;
		GameplayWindows.EnsureStyles();
		if (label == null || language != Loc.CurrentLanguage)
		{
			language = Loc.CurrentLanguage;
			label = new GUIStyle(GameplayWindows.LabelStyle) { alignment = TextAnchor.MiddleCenter };
			label.normal.textColor = Color.white;
		}
		float current = 0, max = 0;
		bool hp = health.Value && TryHealth(ship, out current, out max);
		bool wind = badge.Value && ShipSenseWind.Allowed;
		int count = RowVisuals.Count(ship);
		int lines = (hp ? 1 : 0) + (speed.Value ? 1 : 0) + (wind ? 1 : 0) + (rowShip == ship || count > 0 ? 1 : 0);
		if (lines == 0) return;
		bool title = ship.TryGetComponent(out Piece piece) && !string.IsNullOrWhiteSpace(piece.m_name);
		if (title) lines++;
		float s = scale.Value;
		label.fontSize = Mathf.RoundToInt(13 * s);
		float line = 21 * s;
		var area = Bounds(248 * s, lines * line + (hp && bar.Value ? 6 : 0) * s + 8 * s);
		var old = GUI.color;
		GUI.color = new Color(.07f, .09f, .12f, .85f);
		GUI.DrawTexture(area, Texture2D.whiteTexture);
		GUI.color = old;
		float y = area.y + 4 * s;
		void Write(string text)
		{
			GUI.Label(new Rect(area.x, y, area.width, line), text, label);
			y += line;
		}
		if (title)
		{
			GUI.color = new Color(1f, .83f, .45f);
			Write(Loc.GameText(piece.m_name));
			GUI.color = old;
		}
		if (hp)
		{
			float ratio = current / max;
			bool low = warnings.Value && ratio <= threshold.Value;
			if (low) GUI.color = new Color(1f, .45f, .32f);
			Write(Hull(current, max));
			if (bar.Value)
			{
				GUI.color = low || ratio < .3f ? new Color(1f, .24f, .2f, low ? .75f + .25f * Mathf.Sin(Time.unscaledTime * 6) : 1) :
					ratio <= .6f ? new Color(1f, .72f, .2f) : new Color(.34f, .8f, .55f);
				GUI.DrawTexture(new Rect(area.x + 10 * s, y, (area.width - 20 * s) * ratio, 4 * s), Texture2D.whiteTexture);
				y += 6 * s;
			}
			GUI.color = old;
		}
		if (speed.Value) Write(Speed());
		if (wind) Write(ShipSenseWind.Status(ship));
		if (rowShip == ship) Write(Loc.T("sailing.gear", gear));
		else if (count > 0) Write(Loc.T("sailing.crew", count));
	}
}
