// XPortal's gameplay dialog and controller layout, using AllInOne's shared window/input support.
using System.Collections.Generic;
using UnityEngine;

namespace AllInOne.Portals;

internal static class PortalDialog
{
	private const float Row = 36, Width = 768, Height = 288;
	private const float Left = 196, FieldWidth = Width - Left - 28, TargetY = 116;
	private const int PopupId = 22105;
	private const string Field = "AllInOne.PortalList.Name";
	private static Destination source;
	private static List<Destination> choices;
	private static ZDOID pending;
	private static string name;
	private static bool preferred, expanded, focus;
	private static int selected, openedFrame;
	private static float expires, height, popupWidth;
	private static Vector2 scroll;
	private static Rect rect;

	internal static int ClosedFrame { get; private set; } = -1;
	internal static bool IsOpen => source != null;
	private static ZDOID Target => selected == 0 ? ZDOID.None : choices[selected - 1].Id;

	internal static void Open(ZDOID id)
	{
		if (IsOpen || GameplayWindows.AnyOpen) return;
		if (!PortalDirectory.Find(id, out var portal))
		{
			pending = id;
			expires = Time.unscaledTime + 5f;
			PortalDirectory.Refresh();
			return;
		}
		pending = ZDOID.None;
		source = portal;
		choices = PortalDirectory.Options(id);
		selected = choices.FindIndex(p => p.Id == source.Target) + 1;
		name = source.Display;
		preferred = PortalDomain.IsDefault(source);
		expanded = false;
		focus = true;
		scroll = Vector2.zero;
		openedFrame = Time.frameCount;
		height = Row;
		rect = new Rect((UiScale.Width - Width) / 2, (UiScale.Height - Height) / 2, Width, Height);
	}

	internal static void Close()
	{
		if (IsOpen) ClosedFrame = Time.frameCount;
		source = null;
		choices = null;
		name = null;
		pending = ZDOID.None;
	}

	internal static void Input()
	{
		if (!pending.IsNone())
		{
			if (Time.unscaledTime >= expires || !Player.m_localPlayer) Close();
			else Open(pending);
		}
		if (!IsOpen || Time.frameCount == openedFrame) return;
		var player = Player.m_localPlayer;
		if (!player || player.IsDead() || player.IsTeleporting() || PortalMap.Active ||
			(player.transform.position - source.Position).sqrMagnitude > 36f || !PortalDirectory.Find(source.Id, out _))
		{
			Close();
			return;
		}
		if (ConfigActions.ManagerOpen) return;
		if (ZInput.GetButtonDown("JoyButtonB") || UnityEngine.Input.GetKeyDown(KeyCode.Escape))
		{
			if (expanded) expanded = false;
			else Close();
			return;
		}
		if (ZInput.GetButtonDown("JoyButtonA") || UnityEngine.Input.GetKeyDown(KeyCode.Return) ||
			UnityEngine.Input.GetKeyDown(KeyCode.KeypadEnter))
		{
			if (expanded) expanded = false;
			else Submit();
			return;
		}
		if (ZInput.GetButtonDown("JoyButtonY")) { Ping(); return; }
		if (ZInput.GetButtonDown("JoyLStick")) preferred = !preferred;
		if (ZInput.GetButtonDown("JoyButtonX")) { expanded = !expanded; RevealSelection(); }
		if (ZInput.GetButtonDown("JoyDPadUp") || UnityEngine.Input.GetKeyDown(KeyCode.UpArrow))
			Select(selected - 1);
		if (ZInput.GetButtonDown("JoyDPadDown") || UnityEngine.Input.GetKeyDown(KeyCode.DownArrow))
			Select(selected + 1);
	}

	private static void Select(int index)
	{
		selected = Mathf.Clamp(index, 0, choices.Count);
		RevealSelection();
	}

	private static void RevealSelection()
	{
		scroll.y = Mathf.Clamp(scroll.y, (selected + 1) * Row - height, selected * Row);
	}

	private static void Submit()
	{
		PortalDomain.SetDefault(source, preferred);
		if (name != source.Display || source.Target != Target)
			PortalDirectory.Edit(source, Target, name == source.Display ? source.Name : name);
		Close();
	}

	private static void Ping()
	{
		if (selected == 0 || !PortalDomain.CanPing) return;
		PortalDirectory.Ping(source.Id, Target);
		Close();
	}

	internal static void Draw()
	{
		if (!IsOpen || ConfigActions.ManagerOpen) return;
		var (x, y, scale) = WindowLayout.Fit(UiScale.Width, UiScale.Height, rect.x, rect.y, Width, Height);
		if (scale <= 0) return;
		var (top, visible) = WindowLayout.Dropdown(UiScale.Height / scale, y + TargetY, y + TargetY + Row, Row, choices.Count + 1);
		if (height != visible) { height = visible; RevealSelection(); }
		popupWidth = FieldWidth - (selected != 0 && PortalDomain.CanPing ? 122 : 0);
		var popup = new Rect(x + Left, top, popupWidth, height);
		if (expanded && Event.current.type == EventType.MouseDown && !popup.Contains(Event.current.mousePosition / scale))
		{
			expanded = false;
			Event.current.Use();
		}
		rect = GameplayWindows.Window(22104, rect, Contents, PortalText.Current.Title);
		if (!IsOpen || !expanded) return;
		var matrix = GUI.matrix;
		try
		{
			if (scale < 1) GUI.matrix = matrix * Matrix4x4.Scale(new Vector3(scale, scale, 1));
			GUI.Window(PopupId, popup, Options, GUIContent.none, GameSkin.PortalRow);
			GUI.BringWindowToFront(PopupId);
		}
		finally { GUI.matrix = matrix; }
	}

	private static void Contents(int id)
	{
		const float left = Left, width = FieldWidth;
		var text = PortalText.Current;
		bool pad = ZInput.IsGamepadActive();
		GUI.Label(new Rect(28, 64, left - 32, Row), text.Name, GameSkin.Caption);
		GUI.SetNextControlName(Field);
		name = GUI.TextField(new Rect(left, 64, width, Row), name);
		if (focus && Time.frameCount != openedFrame && Event.current.type == EventType.Repaint)
		{
			GUI.FocusControl(Field);
			focus = false;
		}
		GUI.Label(new Rect(28, 116, left - 32, Row), (pad ? "X ↑↓  " : "") + text.Target, GameSkin.Caption);
		bool ping = selected != 0 && PortalDomain.CanPing;
		var target = new Rect(left, TargetY, popupWidth, Row);
		if (GUI.Button(target, GUIContent.none, GameSkin.PortalRow))
		{
			GUI.FocusControl(null);
			expanded = !expanded;
			RevealSelection();
		}
		target.width -= 30;
		DrawOption(target, selected);
		GUI.Label(new Rect(target.xMax, target.y, 26, Row), expanded ? "▲" : "▼", GameSkin.Center);
		if (ping && GUI.Button(new Rect(Width - 138, 116, 110, Row),
			(pad ? "Y  " : "") + Localization.instance.Localize("$hud_ping")))
		{
			Ping();
			return;
		}

		const float y = 168;
		if (GUI.Button(new Rect(28, y, left + 32, Row), GUIContent.none, GameSkin.Row)) preferred = !preferred;
		GUI.Label(new Rect(28, y, left - 32, Row), (pad ? "L3  " : "") + text.Default, GameSkin.Caption);
		GameSkin.DrawCheck(new Rect(left, y + 4, 28, 28), preferred);
		if (GUI.Button(new Rect(Width - 284, y + 52, 120, 42),
			(pad ? "B  " : "") + Localization.instance.Localize("$menu_cancel"))) Close();
		else if (GUI.Button(new Rect(Width - 148, y + 52, 120, 42),
			(pad ? "A  " : "") + Localization.instance.Localize("$menu_ok"))) Submit();
	}

	private static void Options(int id)
	{
		float width = popupWidth - (Row * (choices.Count + 1) > height ? 18 : 0);
		scroll = GUI.BeginScrollView(new Rect(0, 0, popupWidth, height), scroll,
			new Rect(0, 0, width, Row * (choices.Count + 1)));
		var (first, last) = WindowLayout.Visible(scroll.y, height, Row, choices.Count + 1);
		for (int i = first; i < last; ++i)
		{
			var row = new Rect(0, i * Row, width, Row);
			if (GUI.Button(row, GUIContent.none, i == selected ? GameSkin.PortalSelected : GameSkin.PortalRow))
			{
				selected = i;
				expanded = false;
			}
			DrawOption(row, i);
		}
		GUI.EndScrollView();
	}

	private static void DrawOption(Rect row, int index)
	{
		var portal = index == 0 ? null : choices[index - 1];
		string distance = portal?.Distance(source.Position) ?? "";
		float right = distance.Length == 0 ? 0 : 125;
		GUI.Label(new Rect(row.x + 12, row.y, row.width - 24 - right, Row),
			portal?.Label ?? PortalText.Current.None, GameSkin.PortalName);
		if (right > 0) GUI.Label(new Rect(row.xMax - right - 12, row.y, right, Row), distance, GameSkin.Distance);
	}
}
