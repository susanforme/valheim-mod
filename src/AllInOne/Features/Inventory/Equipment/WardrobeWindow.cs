using System.Collections.Generic;
using UnityEngine;

namespace AllInOne;

internal static partial class Wardrobe
{
	private sealed class Option
	{
		internal Look Look;
		internal string Label;
	}

	private static readonly List<Option> Options = new();
	private static readonly HashSet<string> KnownNames = new();
	private static readonly HashSet<string> OfferedNames = new();
	private static Rect window = new(160f, 145f, 510f, 452f);
	private static Vector2 scroll;
	private static Slot selectedSlot;
	private static Slot renderedSlot;
	private static float nextRefresh;
	private static string renderedLanguage;
	private static bool pendingToggle;
	internal static bool IsOpen { get; private set; }

	private static void CloseWindow()
	{
		IsOpen = false;
		pendingToggle = false;
		Options.Clear();
		KnownNames.Clear();
		OfferedNames.Clear();
		nextRefresh = 0f;
	}

	private static bool CanToggle() => Enabled && Player.m_localPlayer && !Player.m_localPlayer.IsDead() &&
		!Player.m_localPlayer.IsTeleporting() && !Menu.IsVisible() && !Console.IsVisible() && !TextInput.IsVisible() &&
		(Chat.instance == null || !Chat.instance.HasFocus()) && (IsOpen || !GameplayWindows.AnyOpen) && !BuildCamera.IsActive;

	internal static void Draw()
	{
		var currentEvent = Event.current;
		if (!Enabled || !Player.m_localPlayer || Player.m_localPlayer.IsDead() || Player.m_localPlayer.IsTeleporting())
		{
			CloseWindow();
			return;
		}
		if ((GuiKey.Pressed(key.Value) || GuiKey.IsMouse(key.Value) && key.Value.IsDown() && currentEvent.type == EventType.Layout) && CanToggle())
		{
			pendingToggle = true;
			if (currentEvent.isKey) currentEvent.Use();
		}
		if (IsOpen && currentEvent.type == EventType.KeyDown && currentEvent.keyCode == KeyCode.Escape)
		{
			pendingToggle = true;
			currentEvent.Use();
		}
		if (currentEvent.type == EventType.Layout)
		{
			if (pendingToggle)
			{
				if (IsOpen) CloseWindow();
				else IsOpen = true;
				pendingToggle = false;
			}
			if (IsOpen && (Time.unscaledTime >= nextRefresh || renderedSlot != selectedSlot || renderedLanguage != Loc.CurrentLanguage))
				FindOptions(Player.m_localPlayer, selectedSlot);
		}
		if (!IsOpen) return;
		window = GameplayWindows.Window(22132, window, DrawWindow, Loc.T("wardrobe.title"));
	}

	private static void FindOptions(Player player, Slot slot)
	{
		nextRefresh = Time.unscaledTime + .5f;
		renderedLanguage = Loc.CurrentLanguage;
		renderedSlot = slot;
		Options.Clear();
		KnownNames.Clear();
		OfferedNames.Clear();
		if (!ObjectDB.instance) return;
		foreach (var item in player.GetInventory().GetAllItems())
			if (item?.m_shared != null && item.m_shared.m_itemType == ItemTypes[(int)slot]) KnownNames.Add(item.m_shared.m_name);
		foreach (var prefab in ObjectDB.instance.m_items)
		{
			if (!prefab || !prefab.TryGetComponent<ItemDrop>(out var drop)) continue;
			var data = drop.m_itemData?.m_shared;
			if (data == null || data.m_itemType != ItemTypes[(int)slot] || data.m_icons == null || data.m_icons.Length == 0 ||
				!KnownNames.Contains(data.m_name) && !player.m_knownMaterial.Contains(data.m_name) || !OfferedNames.Add(prefab.name)) continue;
			string label = Loc.GameText(data.m_name);
			int variants = VariantCount(slot, data);
			for (int variant = 0; variant < variants; variant++)
			{
				Options.Add(new Option
				{
					Look = new Look(prefab.name.GetStableHashCode(), variant),
					Label = variants > 1 ? Loc.T("wardrobe.variant", label, variant + 1) : label
				});
			}
		}
		Options.Sort((a, b) => string.Compare(a.Label, b.Label, System.StringComparison.CurrentCulture));
	}

	private static void DrawWindow(int id)
	{
		var player = Player.m_localPlayer;
		var slot = renderedSlot;
		string[] slots = { Loc.T("wardrobe.helmet"), Loc.T("wardrobe.chest"), Loc.T("wardrobe.legs"), Loc.T("wardrobe.cape") };
		for (int i = 0; i < slots.Length; i++)
		{
			if (GUI.Toggle(new Rect(24 + i * 117, 60, 111, 36), i == (int)selectedSlot, slots[i], GameplayWindows.ButtonStyle)
				&& i != (int)selectedSlot)
			{
				selectedSlot = (Slot)i;
				scroll = Vector2.zero;
			}
		}
		var saved = ReadSaved(player)[(int)slot];
		DrawChoice(new Rect(24, 106, 226, 36), default, Loc.T("wardrobe.use_equipped"));
		DrawChoice(new Rect(260, 106, 226, 36), new Look(0, -1), Loc.T("wardrobe.hide_piece"));
		GUI.Label(new Rect(24, 154, 462, 220), GUIContent.none, GameSkin.Inset);
		if (Options.Count == 0)
			GUI.Label(new Rect(36, 164, 438, 200), Loc.T("wardrobe.no_looks"), GameSkin.Center);
		scroll = GUI.BeginScrollView(new Rect(30, 159, 450, 210), scroll, new Rect(0, 0, 432, Options.Count * 35));
		var (first, last) = WindowLayout.Visible(scroll.y, 210, 35, Options.Count);
		for (int i = first; i < last; i++)
			DrawChoice(new Rect(0, i * 35, 432, 35), Options[i].Look, Options[i].Label, true);
		GUI.EndScrollView();
		if (GUI.Button(new Rect(185, 388, 140, 40), Loc.T("close_2"))) pendingToggle = true;

		void DrawChoice(Rect area, Look look, string label, bool row = false)
		{
			bool active = saved == look;
			var style = row ? (active ? GameSkin.Selected : GameSkin.Row) : GameplayWindows.ButtonStyle;
			bool clicked = row ? GUI.Button(area, label, style) : GUI.Toggle(area, active, label, style);
			if (clicked && !active) Save(player, slot, look);
		}
	}
}
