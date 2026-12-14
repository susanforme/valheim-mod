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
	private static Rect window = new(160f, 145f, 390f, 340f);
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
		GameplayWindows.EnsureStyles();
		window.width = Mathf.Min(410f, UiScale.Width - 12f);
		window.height = Mathf.Min(360f, UiScale.Height - 12f);
		window.x = Mathf.Clamp(window.x, 0f, UiScale.Width - window.width);
		window.y = Mathf.Clamp(window.y, 0f, UiScale.Height - window.height);
		window = GUILayout.Window(22132, window, DrawWindow, Loc.T("wardrobe.title"), GameplayWindows.WindowStyle);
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
		int tab = GUILayout.Toolbar((int)selectedSlot, slots, GameplayWindows.ButtonStyle);
		if (tab != (int)slot)
		{
			selectedSlot = (Slot)tab;
			scroll = Vector2.zero;
		}
		var saved = ReadSaved(player)[(int)slot];
		GUILayout.BeginHorizontal();
		DrawChoice(player, slot, saved, default, Loc.T("wardrobe.use_equipped"));
		DrawChoice(player, slot, saved, new Look(0, -1), Loc.T("wardrobe.hide_piece"));
		GUILayout.EndHorizontal();
		scroll = GUILayout.BeginScrollView(scroll);
		foreach (var option in Options) DrawChoice(player, slot, saved, option.Look, option.Label);
		if (Options.Count == 0) GUILayout.Label(Loc.T("wardrobe.no_looks"), GameplayWindows.DescStyle);
		GUILayout.EndScrollView();
		if (GUILayout.Button(Loc.T("close_2"), GameplayWindows.ButtonStyle)) pendingToggle = true;
		GUI.DragWindow(new Rect(0f, 0f, window.width, 21f));
	}

	private static void DrawChoice(Player player, Slot slot, Look saved, Look look, string label)
	{
		bool active = saved == look;
		var color = GUI.color;
		if (active) GUI.color = new Color(1f, .83f, .45f, color.a);
		if (GUILayout.Button(label, GameplayWindows.ButtonStyle) && !active) Save(player, slot, look);
		GUI.color = color;
	}
}
