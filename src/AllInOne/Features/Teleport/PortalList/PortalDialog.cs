// XPortal's gameplay dialog and controller layout, using AllInOne's shared window/input support.
using System.Collections.Generic;
using UnityEngine;

namespace AllInOne.PortalList;

internal static class PortalDialog
{
	private const float Row = 28;
	private const string Field = "AllInOne.PortalList.Name";
	private static Destination source;
	private static List<Destination> choices;
	private static ZDOID pending;
	private static string name;
	private static bool preferred, expanded, focus;
	private static int selected, openedFrame;
	private static float expires, height;
	private static Vector2 scroll;
	private static GUIStyle option, field;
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
		preferred = PortalListModule.IsDefault(source);
		expanded = false;
		focus = true;
		scroll = Vector2.zero;
		openedFrame = Time.frameCount;
		float width = Mathf.Min(760, UiScale.Width - 16);
		height = Mathf.Clamp(UiScale.Height - 250, Row, Row * 11);
		rect = new Rect((UiScale.Width - width) / 2, Mathf.Max(8, (UiScale.Height - 220 - height) / 2), width, 220);
	}

	internal static void Close()
	{
		if (IsOpen) ClosedFrame = Time.frameCount;
		source = null;
		choices = null;
		name = null;
		pending = ZDOID.None;
		field = option = null;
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
		if (ZInput.GetButtonDown("JoyButtonB") || UnityEngine.Input.GetKeyDown(KeyCode.Escape)) { Close(); return; }
		if (ZInput.GetButtonDown("JoyButtonA") || UnityEngine.Input.GetKeyDown(KeyCode.Return) ||
			UnityEngine.Input.GetKeyDown(KeyCode.KeypadEnter)) { Submit(); return; }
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
		PortalListModule.SetDefault(source, preferred);
		if (name != source.Display || source.Target != Target)
			PortalDirectory.Edit(source, Target, name == source.Display ? source.Name : name);
		Close();
	}

	private static void Ping()
	{
		if (selected == 0 || !PortalListModule.CanPing) return;
		PortalDirectory.Ping(source.Id, Target);
		Close();
	}

	internal static void Draw()
	{
		if (!IsOpen || ConfigActions.ManagerOpen) return;
		GameplayWindows.EnsureStyles();
		field ??= new GUIStyle(GUI.skin.textField) { font = GameplayWindows.LabelStyle.font, fontSize = 16 };
		option ??= new GUIStyle(GameplayWindows.ButtonStyle)
		{
			alignment = TextAnchor.MiddleLeft, richText = true, clipping = TextClipping.Clip, wordWrap = false
		};
		rect.height = 220 + (expanded ? height : 0);
		rect.y = Mathf.Clamp(rect.y, 0, Mathf.Max(0, UiScale.Height - rect.height));
		rect = GUI.Window(22104, rect, Contents, PortalText.Current.Title, GameplayWindows.WindowStyle);
	}

	private static void Contents(int id)
	{
		var text = PortalText.Current;
		var label = GameplayWindows.LabelStyle;
		var button = GameplayWindows.ButtonStyle;
		bool pad = ZInput.IsGamepadActive();
		float left = Mathf.Min(rect.width * .28f, 180f);
		float width = rect.width - left - 18f;
		GUI.Label(new Rect(18, 42, left - 24, Row), text.Name, label);
		GUI.SetNextControlName(Field);
		name = GUI.TextField(new Rect(left, 40, width, Row), name, field);
		if (focus && Time.frameCount != openedFrame && Event.current.type == EventType.Repaint)
		{
			GUI.FocusControl(Field);
			focus = false;
		}
		GUI.Label(new Rect(18, 80, left - 24, Row), (pad ? "X ↑↓  " : "") + text.Target, label);
		bool ping = selected != 0 && PortalListModule.CanPing;
		float listWidth = width - (ping ? 104 : 0);
		if (GUI.Button(new Rect(left, 78, listWidth, Row), (expanded ? "▲  " : "▼  ") + Option(selected), option))
		{
			expanded = !expanded;
			RevealSelection();
		}
		if (ping && GUI.Button(new Rect(rect.width - 114, 78, 96, Row),
			(pad ? "Y  " : "") + Localization.instance.Localize("$hud_ping"), button))
		{
			Ping();
			return;
		}
		float y = 116;
		if (expanded)
		{
			scroll = GUI.BeginScrollView(new Rect(left, y, width, height), scroll,
				new Rect(0, 0, width - 24, Row * (choices.Count + 1)));
			int first = Mathf.Max(0, Mathf.FloorToInt(scroll.y / Row));
			int last = Mathf.Min(choices.Count, first + Mathf.CeilToInt(height / Row));
			for (int i = first; i <= last; ++i)
			{
				if (GUI.Button(new Rect(0, i * Row, width - 24, Row - 1), (i == selected ? "●  " : "    ") + Option(i), option))
				{
					selected = i;
					expanded = false;
				}
			}
			GUI.EndScrollView();
			y += height;
		}
		if (GUI.Button(new Rect(left, y, width, Row),
			(preferred ? "[✓]  " : "[   ]  ") + (pad ? "L3  " : "") + text.Default, option))
			preferred = !preferred;
		if (GUI.Button(new Rect(rect.width - 272, y + 46, 120, 36),
			(pad ? "B  " : "") + Localization.instance.Localize("$menu_cancel"), button)) Close();
		else if (GUI.Button(new Rect(rect.width - 138, y + 46, 120, 36),
			(pad ? "A  " : "") + Localization.instance.Localize("$menu_ok"), button)) Submit();
		GUI.DragWindow(new Rect(0, 0, rect.width, 30));
	}

	private static string Option(int index) => index == 0 ? PortalText.Current.None : choices[index - 1].Option(source.Position);
}
