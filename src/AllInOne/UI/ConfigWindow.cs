// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System;
using System.Collections.Generic;
using System.Globalization;
using BepInEx.Configuration;
using UnityEngine;

namespace AllInOne;

internal static class ConfigWindow
{
	internal static bool IsOpen;

	private static bool _chestSizesOpen;

	private static bool _stationRulesOpen;

	private static bool _pendingChestToggle;

	private static bool _pendingStationToggle;

	private const int WindowId = 22100;

	private static Rect _rect = new Rect(80f, 80f, 560f, 640f);

	private static bool _rectLoaded;

	private static Vector2 _scroll;

	private const float NavWidth = 160f;

	private const float NavGap = 6f;

	private static readonly List<string> _sectionTitles = new List<string>();

	private static readonly List<float> _sectionTops = new List<float>();

	private static int _sectionIndex;

	private static Vector2 _navScroll;

	private static GUIStyle _nav;

	private static GUIStyle _navCurrent;

	private static bool _resizing;

	private static Vector2 _resizeGrabbed;

	private static Vector2 _resizeStartSize;

	private const float GripSize = 18f;

	private static Font _unicodeFont;

	private static GUIStyle _header;

	private static GUIStyle _desc;

	private static GUIStyle _label;

	private static GUIStyle _toggle;

	private static GUIStyle _button;

	private static GUIStyle _textField;

	private static GUIStyle _window;

	private static Texture2D _windowBg;

	private static float _bgOpacity = -1f;

	private static string _styleLanguage;

	private static ConfigEntry<KeyboardShortcut> _capturing;

	private static bool _pendingToggle;

	private static string _fontLanguage;

	private static readonly Dictionary<object, string> NumberEdits = new Dictionary<object, string>();

	private static bool _skillRatesOpen;

	private static bool _autoPinChoiceOpen;

	internal static bool AnyOpen
	{
		get
		{
			if (!IsOpen && !PlayerListWindow.IsOpen && !BlueprintTool.ConfirmOpen)
			{
				return BlueprintTool.SelectOpen;
			}
			return true;
		}
	}

	internal static GUIStyle ToggleStyle => _toggle;

	internal static GUIStyle LabelStyle => _label;

	internal static GUIStyle DescStyle => _desc;

	internal static GUIStyle ButtonStyle => _button;

	internal static GUIStyle WindowStyle => _window;

	private static float NavSpace
	{
		get
		{
			if (AllInOnePlugin.ShowCategoryList == null || !AllInOnePlugin.ShowCategoryList.Value)
			{
				return 0f;
			}
			return 166f;
		}
	}

	internal static void EnsureStylesPublic()
	{
		EnsureStyles();
	}

	internal static void HandleInput()
	{
		KeyboardShortcut value = AllInOnePlugin.ToggleWindowKey.Value;
		if (GuiKey.IsMouse(value) && value.IsDown())
		{
			ToggleOpen();
		}
		if (AnyOpen)
		{
			ZCursor.LockState = CursorLockMode.None;
			ZCursor.Show();
		}
	}

	private static void ToggleOpen()
	{
		IsOpen = !IsOpen;
		_capturing = null;
	}

	internal static void Draw()
	{
		if (Event.current.type == EventType.Layout)
		{
			if (_pendingChestToggle)
			{
				_chestSizesOpen = !_chestSizesOpen;
				_pendingChestToggle = false;
			}
			if (_pendingStationToggle)
			{
				_stationRulesOpen = !_stationRulesOpen;
				_pendingStationToggle = false;
			}
		}
		if (_capturing == null && GuiKey.Pressed(AllInOnePlugin.ToggleWindowKey.Value))
		{
			_pendingToggle = true;
		}
		if (_pendingToggle && Event.current.type == EventType.Layout)
		{
			_pendingToggle = false;
			ToggleOpen();
		}
		if (!IsOpen)
		{
			if (_rectLoaded)
			{
				_resizing = false;
				Persist();
				_rectLoaded = false;
			}
			return;
		}
		EnsureStyles();
		if (Event.current.type == EventType.Layout)
		{
			if (!_rectLoaded)
			{
				_rectLoaded = true;
				_rect.x = AllInOnePlugin.WindowX.Value;
				_rect.y = AllInOnePlugin.WindowY.Value;
			}
			if (_resizing)
			{
				UpdateResize();
			}
			else
			{
				_rect.width = AllInOnePlugin.WindowWidth.Value + NavSpace;
				_rect.height = AllInOnePlugin.WindowHeight.Value;
			}
			ClampSize();
		}
		GUI.depth = 0;
		_rect = GUILayout.Window(22100, _rect, DrawContents, $"{AllInOnePlugin.PluginName} v{AllInOnePlugin.ReleaseVersion}", _window, GUILayout.Width(_rect.width), GUILayout.Height(_rect.height));
		ClampPosition();
		if (_rect.Contains(Event.current.mousePosition))
		{
			Input.ResetInputAxes();
		}
	}

	private static void Persist()
	{
		AllInOnePlugin.WindowX.Value = Mathf.Round(_rect.x);
		AllInOnePlugin.WindowY.Value = Mathf.Round(_rect.y);
		AllInOnePlugin.WindowWidth.Value = Mathf.Round(_rect.width - NavSpace);
		AllInOnePlugin.WindowHeight.Value = Mathf.Round(_rect.height);
	}

	private static void ClampSize()
	{
		float num = 380f + NavSpace;
		_rect.width = Mathf.Clamp(_rect.width, num, Mathf.Max(num, UiScale.Width));
		_rect.height = Mathf.Clamp(_rect.height, 300f, Mathf.Max(300f, UiScale.Height));
	}

	private static void ClampPosition()
	{
		_rect.x = Mathf.Clamp(_rect.x, 60f - _rect.width, UiScale.Width - 60f);
		_rect.y = Mathf.Clamp(_rect.y, 0f, UiScale.Height - 30f);
	}

	private static void UpdateResize()
	{
		if (!Input.GetMouseButton(0))
		{
			_resizing = false;
			Persist();
		}
		else
		{
			Vector2 vector = Pointer();
			_rect.width = _resizeStartSize.x + (vector.x - _resizeGrabbed.x);
			_rect.height = _resizeStartSize.y + (vector.y - _resizeGrabbed.y);
		}
	}

	private static Vector2 Pointer()
	{
		return UiScale.Pointer();
	}

	private static void EnsureStyles()
	{
		EnsureWindowStyle();
		if (_header == null || !(_styleLanguage == Loc.CurrentLanguage))
		{
			_styleLanguage = Loc.CurrentLanguage;
			bool num = Loc.CurrentLanguage != "English";
			if (num && (_unicodeFont == null || _fontLanguage != Loc.CurrentLanguage))
			{
				_fontLanguage = Loc.CurrentLanguage;
				_unicodeFont = LoadOSFont(Loc.CurrentLanguage);
			}
			Font font = (num ? _unicodeFont : null);
			_header = new GUIStyle(GUI.skin.label);
			_header.fontStyle = FontStyle.Bold;
			_header.normal.textColor = new Color(1f, 0.83f, 0.45f);
			_header.fontSize = 15;
			if (font != null)
			{
				_header.font = font;
			}
			_desc = new GUIStyle(GUI.skin.label);
			_desc.normal.textColor = new Color(0.72f, 0.72f, 0.72f);
			_desc.wordWrap = true;
			_desc.fontSize = 11;
			if (font != null)
			{
				_desc.font = font;
			}
			_label = new GUIStyle(GUI.skin.label);
			_label.fontSize = 13;
			if (font != null)
			{
				_label.font = font;
			}
			_toggle = new GUIStyle(GUI.skin.toggle);
			_toggle.fontSize = 13;
			_toggle.margin = new RectOffset(12, 4, 3, 3);
			if (font != null)
			{
				_toggle.font = font;
			}
			_button = new GUIStyle(GUI.skin.button);
			_button.fontSize = 13;
			if (font != null)
			{
				_button.font = font;
			}
			_nav = new GUIStyle(GUI.skin.button);
			_nav.fontSize = 12;
			_nav.alignment = TextAnchor.MiddleLeft;
			_nav.wordWrap = true;
			_nav.padding = new RectOffset(6, 4, 3, 3);
			_nav.margin = new RectOffset(2, 2, 1, 1);
			if (font != null)
			{
				_nav.font = font;
			}
			_navCurrent = new GUIStyle(_nav);
			_navCurrent.normal.textColor = new Color(1f, 0.83f, 0.45f);
			_navCurrent.hover.textColor = new Color(1f, 0.83f, 0.45f);
			_navCurrent.fontStyle = FontStyle.Bold;
			_textField = new GUIStyle(GUI.skin.textField);
			_textField.fontSize = 13;
			_textField.alignment = TextAnchor.MiddleRight;
			if (font != null)
			{
				_textField.font = font;
			}
		}
	}

	private static Font LoadOSFont(string language)
	{
		string[] array;
		switch (language)
		{
		case "Korean":
			array = new string[3] { "Malgun Gothic", "Noto Sans CJK KR", "NanumGothic" };
			break;
		case "Japanese":
			array = new string[4] { "Meiryo", "Yu Gothic", "MS Gothic", "Noto Sans CJK JP" };
			break;
		case "Chinese":
		case "Chinese_Trad":
			array = new string[5] { "Microsoft YaHei", "Microsoft JhengHei", "SimHei", "Noto Sans CJK SC", "Noto Sans CJK TC" };
			break;
		default:
			array = new string[0];
			break;
		}
		string[] array2 = new string[13]
		{
			"Segoe UI", "Arial", "Tahoma", "Arial Unicode MS", "DejaVu Sans", "Noto Sans", "Liberation Sans", "Malgun Gothic", "Microsoft YaHei", "Meiryo",
			"Noto Sans CJK KR", "Noto Sans CJK SC", "Noto Sans CJK JP"
		};
		HashSet<string> hashSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		try
		{
			string[] oSInstalledFontNames = Font.GetOSInstalledFontNames();
			if (oSInstalledFontNames != null)
			{
				hashSet.UnionWith(oSInstalledFontNames);
			}
		}
		catch
		{
		}
		List<string> list = new List<string>();
		string[] array3 = array;
		foreach (string item in array3)
		{
			if (hashSet.Contains(item) && !list.Contains(item))
			{
				list.Add(item);
			}
		}
		array3 = array2;
		foreach (string item2 in array3)
		{
			if (hashSet.Contains(item2) && !list.Contains(item2))
			{
				list.Add(item2);
			}
		}
		if (list.Count == 0)
		{
			return null;
		}
		try
		{
			return Font.CreateDynamicFontFromOSFont(list.ToArray(), 14);
		}
		catch
		{
			return null;
		}
	}

	private static void EnsureWindowStyle()
	{
		float num = ((AllInOnePlugin.WindowOpacity != null) ? AllInOnePlugin.WindowOpacity.Value : 0.8f);
		if (_window == null || !Mathf.Approximately(_bgOpacity, num))
		{
			_bgOpacity = num;
			if (_windowBg == null)
			{
				_windowBg = new Texture2D(1, 1);
				_windowBg.wrapMode = TextureWrapMode.Repeat;
			}
			_windowBg.SetPixel(0, 0, new Color(0.07f, 0.09f, 0.12f, num));
			_windowBg.Apply();
			_window = new GUIStyle(GUI.skin.window);
			_window.normal.background = _windowBg;
			_window.onNormal.background = _windowBg;
			_window.focused.background = _windowBg;
			_window.onFocused.background = _windowBg;
			_window.normal.textColor = new Color(1f, 0.83f, 0.45f);
			_window.onNormal.textColor = new Color(1f, 0.83f, 0.45f);
		}
	}

	private static void DrawContents(int id)
	{
		if (_capturing != null && Event.current.type == EventType.MouseDown && Event.current.button >= 2)
		{
			KeyCode keyCode = (KeyCode)(323 + Event.current.button);
			if (keyCode <= KeyCode.Mouse6)
			{
				_capturing.Value = new KeyboardShortcut(keyCode);
			}
			_capturing = null;
			Event.current.Use();
		}
		if (_capturing != null && Event.current.type == EventType.KeyDown)
		{
			if (Event.current.keyCode != KeyCode.None && Event.current.keyCode != KeyCode.Escape)
			{
				_capturing.Value = new KeyboardShortcut(Event.current.keyCode);
				GuiKey.MarkHeld(Event.current.keyCode);
			}
			_capturing = null;
			Event.current.Use();
		}
		_sectionIndex = 0;
		bool flag = NavSpace > 0f;
		if (flag)
		{
			GUILayout.BeginHorizontal();
		}
		_scroll = GUILayout.BeginScrollView(_scroll);
		Section(Loc.T("1_death", "1. Death"));
		Toggle(AllInOnePlugin.KeepInventory, Loc.T("keep_items", "Keep items"), Loc.T("keep_full_inventory_equipment_death_no", "Keep your full inventory and equipment on death. No tombstone is created."));
		Toggle(AllInOnePlugin.KeepGearOnDeath, Loc.T("keep_gear_on_death", "Keep gear and hotbar only"), Loc.T("keep_gear_on_death_desc", "On death, keep your equipped gear and hotbar (top row) and drop only the rest of your bag into the tombstone. \"Keep items\" above takes priority when it is on."));
		Toggle(AllInOnePlugin.KeepSkills, Loc.T("keep_skills", "Keep skills"), Loc.T("skill_levels_reduced_death", "Skill levels are not reduced on death."));
		Toggle(AllInOnePlugin.KeepFood, Loc.T("keep_food_buffs", "Keep food buffs"), Loc.T("food_effects_survive_death", "Food effects survive death."));
		Section(Loc.T("2_portals", "2. Portals"));
		Toggle(AllInOnePlugin.UnrestrictedPortals, Loc.T("unrestricted_portals", "Unrestricted portals"), Loc.T("carry_ores_ingots_every_other_item", "Carry ores, ingots and every other item through portals."));
		Slider(AllInOnePlugin.TeleportLoadSeconds, Loc.T("teleport_load_seconds", "Loading screen time (s, 8 = vanilla)"), 2f, 8f, 1);
		GUILayout.Label("      " + Loc.T("teleport_load_seconds_desc", "Minimum time the loading screen stays up when you travel far by portal, home teleport or map teleport. 8 is vanilla. Once the destination has loaded you arrive as soon as this time has passed. If it has not finished loading, you wait as in vanilla. Joining someone else's game still takes about 3 seconds, so the host can send you the destination."), _desc);
		Section(Loc.T("3_weight", "3. Weight"));
		Toggle(AllInOnePlugin.NoWeightLimit, Loc.T("no_weight_limit", "No weight limit"), Loc.T("never_become_encumbered", "You never become encumbered."));
		Slider(AllInOnePlugin.MaxCarryWeight, Loc.T("base_carry_weight", "Base carry weight (belts add on top)"), 300f, 100000f);
		Section(Loc.T("4_craft_from_containers", "4. Craft from Containers"));
		Toggle(AllInOnePlugin.CraftFromContainers, Loc.T("use_nearby_containers", "Use nearby containers"), Loc.T("materials_nearby_chests_count_as_if", "Materials in nearby chests count as if they were in your inventory. Applies to crafting, building, upgrading and repairing."));
		Slider(AllInOnePlugin.CraftRange, Loc.T("search_radius_m_2", "Search radius (m)"), 5f, 200f);
		Toggle(AllInOnePlugin.ShowHaveCount, Loc.T("show_have_count", "Show required / owned"), Loc.T("show_have_count_desc", "Shows the required amount and how many you have next to each material in the crafting and building menus (for example 10/50). With Craft from Containers on, nearby chests are counted too."));
		Section(Loc.T("5_quick_stack", "5. Quick Stack"));
		Toggle(AllInOnePlugin.QuickStackEnabled, Loc.T("enable_hotkeys", "Enable hotkeys"), null);
		Slider(AllInOnePlugin.QuickStackRange, Loc.T("search_radius_m", "Search radius (m)"), 5f, 200f);
		KeyRow(AllInOnePlugin.QuickStackKey, Loc.T("stack_into_chests", "Stack into chests"));
		KeyRow(AllInOnePlugin.SortKey, Loc.T("sort_inventory", "Sort inventory (or the chest under the mouse)"));
		KeyRow(AllInOnePlugin.RestockKey, Loc.T("restock_key", "Restock from chests"), clearable: true);
		GUILayout.Label("      " + Loc.T("restock_desc", "Key that tops up partial stacks on your hotbar (top row), in locked slots and your equipped arrows from nearby chests. Leave it empty to turn it off. Uses the search radius above."), _desc);
		Toggle(AllInOnePlugin.ProtectHotbar, Loc.T("protect_hotbar", "Protect hotbar"), Loc.T("top_row_equipped_gear_left_untouched", "The top row and equipped gear are left untouched."));
		Section(Loc.T("6_durability", "6. Durability"));
		Toggle(AllInOnePlugin.InfiniteDurability, Loc.T("infinite_durability", "Infinite durability"), Loc.T("weapons_tools_armor_never_wear_down", "Applies to weapons, tools and armor. Leave the slider at 0 for no wear at all, which also restores gear that is already worn, or raise it to just make things last longer."));
		Slider(AllInOnePlugin.DurabilityLossRate, Loc.T("durability_loss_rate", "Durability loss (%, 0 = none)"), 0f, 100f);
		Toggle(AllInOnePlugin.AutoRepair, Loc.T("auto_repair", "Auto repair at stations"), Loc.T("auto_repair_desc", "Opening a crafting station repairs everything it can repair at once."));
		Section(Loc.T("7_build_camera", "7. Build Camera"));
		Toggle(AllInOnePlugin.BuildCameraEnabled, Loc.T("build_camera_2", "Build camera"), Loc.T("hammer_equipped_press_key_detach_camera", "With the hammer equipped, press the key to detach the camera. WASD to fly, Space up, Ctrl down, Shift faster."));
		KeyRow(AllInOnePlugin.BuildCameraKey, Loc.T("toggle_build_camera", "Toggle build camera"));
		Slider(AllInOnePlugin.BuildCameraSpeed, Loc.T("camera_speed", "Camera speed"), 2f, 40f);
		Slider(AllInOnePlugin.BuildCameraFastMultiplier, Loc.T("shift_multiplier", "Shift multiplier"), 1f, 10f, 1);
		Slider(AllInOnePlugin.BuildCameraSensitivity, Loc.T("mouse_sensitivity", "Mouse sensitivity"), 0.5f, 10f, 1);
		Slider(AllInOnePlugin.BuildCameraPlaceDistance, Loc.T("range_while_active", "Range while active"), 10f, 60f);
		Section(Loc.T("8_archery", "8. Archery"));
		Toggle(AllInOnePlugin.ArcheryTweaks, Loc.T("arrow_trajectory_tweaks", "Arrow trajectory tweaks"), Loc.T("only_affects_projectiles_fire_enemy_projectiles", "Only affects projectiles you fire. Enemy projectiles are untouched."));
		Slider(AllInOnePlugin.ProjectileGravity, Loc.T("arrow_drop_1_vanilla_0_flat", "Arrow drop (1 = vanilla, 0 = flat)"), 0f, 1f, 2);
		Slider(AllInOnePlugin.ProjectileVelocity, Loc.T("arrow_speed_1_vanilla", "Arrow speed (1 = vanilla)"), 1f, 4f, 2);
		Toggle(AllInOnePlugin.ConvergeAim, Loc.T("arrows_hit_crosshair", "Arrows hit the crosshair"), Loc.T("vanilla_fires_parallel_camera_from_bow", "Vanilla fires parallel to the camera from the bow, so arrows always land a bit below the crosshair. This aims at the point you are actually looking at."));
		Toggle(AllInOnePlugin.NoProjectileSpread, Loc.T("no_projectile_spread", "No spread"), Loc.T("no_projectile_spread_desc", "Your arrows and magic fly straight to where you aim, with no random spread. Multi-shot magic like ice shards lands on one spot."));
		Section(Loc.T("9_inventory", "9. Inventory"));
		Toggle(AllInOnePlugin.InventoryRows, Loc.T("more_inventory_rows", "More inventory rows"), Loc.T("width_stays_at_8_because_top", "Width stays at 8 because the top row is bound to keys 1-8."));
		Slider(AllInOnePlugin.InventoryRowCount, Loc.T("rows_vanilla_4", "Rows (vanilla 4)"), 4, 9);
		GUILayout.Label(Loc.T("lowering_blocked_while_rows_being_removed", "      Lowering this is blocked while the rows being removed still hold items."), _desc);
		Toggle(AllInOnePlugin.BigStacks, Loc.T("bigger_stacks", "Bigger stacks"), Loc.T("weapons_armor_unaffected_they_cannot_stack", "Weapons and armor are unaffected - they cannot stack in vanilla either."));
		Slider(AllInOnePlugin.MaxStackSize, Loc.T("max_stack_size", "Max stack size"), 50, 9999);
		Toggle(AllInOnePlugin.ShowUsedIn, Loc.T("show_used_in", "Show what a material is used in"), Loc.T("show_used_in_desc", "Shows what an item can be crafted into in its inventory tooltip. Only recipes you already know are listed, and building pieces are left out."));
		Toggle(AllInOnePlugin.SlotLockEnabled, Loc.T("slot_lock", "Slot locks"), Loc.T("slot_lock_desc", "Point at a slot in your inventory and press the key below to lock it. Quick stack, sort, the chest's Place stacks and recycle leave locked slots alone. Locks are saved with your character."));
		KeyRow(AllInOnePlugin.SlotLockKey, Loc.T("slot_lock_key", "Lock / unlock slot"), clearable: true);
		Toggle(AllInOnePlugin.ShowChestSlots, Loc.T("show_chest_slots", "Show chest slots"), Loc.T("show_chest_slots_desc", "Shows how many slots are used out of the total next to a chest's name when you look at it."));
		Toggle(AllInOnePlugin.ChestSizeEnabled, Loc.T("chest_sizes", "Change chest sizes"), Loc.T("chest_sizes_desc", "Set rows separately for each chest type. Width stays the same. Occupied rows are kept when reducing the size or switching this off."));
		if (GUILayout.Button(Loc.T("chest_rows", "Choose chest rows (0 = original)"), _button))
		{
			_pendingChestToggle = true;
		}
		if (_chestSizesOpen)
		{
			ChestSizes.Draw();
		}
		Section(Loc.T("10_teleport_home", "10. Teleport Home"));
		Toggle(AllInOnePlugin.TeleportHomeEnabled, Loc.T("teleport_home", "Teleport home"), Loc.T("teleports_bed_last_slept_sleep_bed", "Teleports to the bed you last slept in. Sleep in a bed once to set it."));
		KeyRow(AllInOnePlugin.TeleportHomeKey, Loc.T("teleport_key", "Teleport key"));
		Slider(AllInOnePlugin.TeleportChannelSeconds, Loc.T("cast_time_0_instant", "Cast time (0 = instant)"), 0f, 10f, 1);
		Slider(AllInOnePlugin.TeleportCooldown, Loc.T("cooldown_0_none_2", "Cooldown (0 = none)"), 0f, 7200f);
		Toggle(AllInOnePlugin.TeleportBlockInCombat, Loc.T("block_while_combat", "Block while in combat"), Loc.T("blocked_if_took_damage_last_5", "Blocked if you took damage in the last 5 seconds."));
		Section(Loc.T("11_teleport_player", "11. Teleport to Player"));
		Toggle(AllInOnePlugin.TeleportPlayerEnabled, Loc.T("teleport_player", "Teleport to player"), Loc.T("opens_list_online_players_they_must", "Opens a list of online players. They must have map position sharing ON."));
		KeyRow(AllInOnePlugin.TeleportPlayerKey, Loc.T("open_player_list", "Open player list"));
		Slider(AllInOnePlugin.TeleportPlayerCooldown, Loc.T("cooldown_0_none", "Cooldown (0 = none)"), 0f, 7200f);
		Section(Loc.T("12_quick_slots", "12. Quick Slots"));
		Toggle(AllInOnePlugin.QuickSlotsEnabled, Loc.T("quick_slots", "Quick slots"), Loc.T("hold_modifier_press_1_8_use", "Hold the modifier and press 1-8 to use items in the bottom inventory row without opening it."));
		KeyRow(AllInOnePlugin.QuickSlotModifier, Loc.T("modifier_key", "Modifier key"));
		GUILayout.Label("      " + Loc.T("quick_slot_keys_desc", "Optional: give a slot its own key and that key alone uses it. Pick keys the game does not use. X clears."), _desc);
		for (int i = 0; i < AllInOnePlugin.QuickSlotKeys.Length; i++)
		{
			KeyRow(AllInOnePlugin.QuickSlotKeys[i], Loc.F("quick_slot_key", "Slot {0} key", i + 1), clearable: true);
		}
		Slider(AllInOnePlugin.QuickSlotRowFromBottom, Loc.T("row_from_bottom", "Row from bottom"), 1, 5);
		Toggle(AllInOnePlugin.ShowQuickSlotBar, Loc.T("show_screen_bar", "Show on-screen bar"), null);
		Slider(AllInOnePlugin.QuickSlotBarX, Loc.T("bar_x_0_left_1_right", "Bar X (0 left, 1 right)"), 0f, 1f, 2);
		Slider(AllInOnePlugin.QuickSlotBarY, Loc.T("bar_y_0_top_1_bottom", "Bar Y (0 top, 1 bottom)"), 0f, 1f, 2);
		Slider(AllInOnePlugin.QuickSlotBarSize, Loc.T("slot_size_px", "Slot size (px)"), 28f, 80f);
		Slider(AllInOnePlugin.QuickSlotBarOpacity, Loc.T("bar_opacity", "Bar background opacity"), 0f, 1f, 2);
		Toggle(AllInOnePlugin.QuickSlotBarHideInInventory, Loc.T("hide_bar_in_inventory", "Hide the bar while the inventory is open"), null);
		Section(Loc.T("13_equipment_area", "13. Equipment Area"));
		Toggle(AllInOnePlugin.EquipmentRowEnabled, Loc.T("reserve_rows_equipment", "Reserve rows for equipment"), Loc.T("equipped_gear_moves_bottom_rows_automatically", "Equipped gear moves to the bottom rows automatically, and picked-up items never land there. Items stay in the normal inventory, so nothing is lost if the mod is removed."));
		Slider(AllInOnePlugin.EquipmentRowFromBottom, Loc.T("start_row_from_bottom", "Start row from bottom"), 1, 8);
		Slider(AllInOnePlugin.EquipmentRowCount, Loc.T("reserved_rows", "Reserved rows"), 1, 3);
		GUILayout.Label(Loc.T("1_bottom_row_2_row_above", "      1 = bottom row, 2 = the row above it. Same counting as quick slots. Items on the vanilla hotbar (top row) are never moved."), _desc);
		Section(Loc.T("14_skills", "14. Skills"));
		Slider(AllInOnePlugin.SkillGainRate, Loc.T("skill_gain_rate_1_vanilla", "Skill gain rate (1 = vanilla)"), 0.1f, 20f, 1);
		GUILayout.Label(Loc.T("applies_every_skill_level_cap_stays", "      Applies to every skill. The level cap stays at 100."), _desc);
		if (GUILayout.Button(Loc.T("per_skill_rates", "Per-skill rates") + (_skillRatesOpen ? "  ▲" : "  ▼"), _button, GUILayout.Height(24f)))
		{
			_skillRatesOpen = !_skillRatesOpen;
		}
		if (_skillRatesOpen)
		{
			GUILayout.Label("      " + Loc.T("per_skill_rates_desc", "Each one multiplies the overall rate above. 0 stops that skill from rising any further."), _desc);
			Skills.SkillType[] types = SkillRates.Types;
			foreach (Skills.SkillType skillType in types)
			{
				if (SkillRates.Rates.TryGetValue(skillType, out var value))
				{
					Slider(value, SkillRates.Name(skillType), 0f, 10f, 1);
				}
			}
		}
		Section(Loc.T("15_nameplates", "15. Nameplates"));
		Slider(AllInOnePlugin.PlayerNameplateDistance, Loc.T("player_nameplate_range_vanilla_10", "Player nameplate range (vanilla 10)"), 10f, 500f);
		GUILayout.Label(Loc.T("enemy_health_bars_keep_their_vanilla", "      Enemy health bars keep their vanilla range."), _desc);
		Section(Loc.T("16_slot_colors", "16. Slot Colors"));
		Toggle(AllInOnePlugin.HighlightRows, Loc.T("highlight_reserved_rows", "Highlight reserved rows"), Loc.T("tints_quick_slot_row_blue_equipment", "Tints the quick slot row (blue) and the equipment rows (gold) in the inventory."));
		GUILayout.Label(Loc.T("colors_set_config_file_as_rrggbbaa", "      Colors are set in the config file as #RRGGBBAA."), _desc);
		Toggle(AllInOnePlugin.QualityColors, Loc.T("quality_colors", "Color quality levels"), Loc.T("quality_colors_desc", "Colors the quality number in your inventory by level (2 green, 3 blue, 4 purple, 5 orange)."));
		Toggle(AllInOnePlugin.DurabilityColors, Loc.T("durability_colors", "Color durability bars"), Loc.T("durability_colors_desc", "Colors durability bars green, yellow or red by how much is left. Applies to the inventory and the hotbar."));
		Toggle(AllInOnePlugin.HotbarAmmoCount, Loc.T("hotbar_ammo", "Arrow count on the hotbar"), Loc.T("hotbar_ammo_desc", "Shows how many arrows or bolts you carry on the bow and crossbow slots of the hotbar."));
		Section(Loc.T("17_forsaken_power", "17. Forsaken Power"));
		Toggle(AllInOnePlugin.PassiveGuardianPower, Loc.T("always_active", "Always active"), Loc.T("every_power_have_obtained_stays_permanently", "Every power you have obtained stays on permanently. No activation key, no cooldown. A power is remembered the first time you select it at the sacrificial stones."));
		Slider(AllInOnePlugin.GuardianPowerCooldown, Loc.T("guardian_cooldown", "Power cooldown when not always active (%, 100 = vanilla)"), 0f, 100f);
		Section(Loc.T("18_blueprint", "18. Blueprint"));
		Toggle(AllInOnePlugin.BlueprintEnabled, Loc.T("blueprint_tool", "Blueprint tool"), Loc.T("copy_everything_around_rebuild_elsewhere_chest", "Copy everything around you and rebuild it elsewhere. Chest contents, sign text and other state come along. The original is never removed."));
		KeyRow(AllInOnePlugin.BlueprintCopyKey, Loc.T("copy_2", "Copy"));
		KeyRow(AllInOnePlugin.BlueprintPasteKey, Loc.T("paste", "Paste"));
		Slider(AllInOnePlugin.BlueprintRadius, Loc.T("radius_m", "Radius (m)"), 5f, 100f);
		Slider(AllInOnePlugin.BlueprintUp, Loc.T("height_above_m", "Height above (m)"), 5f, 100f);
		Slider(AllInOnePlugin.BlueprintDown, Loc.T("depth_below_m", "Depth below (m)"), 5f, 100f);
		Slider(AllInOnePlugin.BlueprintPiecesPerFrame, Loc.T("pieces_per_frame", "Pieces per frame"), 1, 200);
		Toggle(AllInOnePlugin.BlueprintCopyTerrain, Loc.T("copy_terrain_too", "Copy terrain too"), Loc.T("levels_ground_at_new_spot_match", "Levels the ground at the new spot to match the original. Sampled every 1m within the radius."));
		Toggle(AllInOnePlugin.BlueprintNoCollapse, Loc.T("pasted_buildings_never_collapse", "Pasted buildings never collapse"), Loc.T("marked_object_data_so_survives_reloads", "Marked in the object data, so it survives reloads. Buildings you built yourself are unaffected."));
		Section(Loc.T("19_building", "19. Building"));
		Toggle(AllInOnePlugin.NoRainDamage, Loc.T("no_rain_damage", "No rain damage on buildings"), Loc.T("no_rain_damage_desc", "Buildings without a roof no longer wear down in the rain. Collapsing for lack of support is handled by the structural integrity option."));
		Toggle(AllInOnePlugin.IgnoreStructuralIntegrity, Loc.T("ignore_structural_integrity", "Ignore structural integrity"), Loc.T("build_anywhere_without_supports_warning_turning", "Build anywhere without supports. WARNING: turning this back off makes unsupported structures collapse immediately."));
		Toggle(AllInOnePlugin.BuildInNoBuildZones, Loc.T("build_in_no_build_zones", "Build in no-build zones"), Loc.T("build_in_no_build_zones_desc", "Lets you place and remove pieces and edit terrain where building is blocked ('A mystical force in this area stops you'), such as around the traders. Other players' wards still apply. Only affects the player who turns it on."));
		Toggle(AllInOnePlugin.NoBuildCost, Loc.T("no_build_cost", "No build cost"), Loc.T("no_build_cost_desc", "Build pieces without materials, like the 'No Build Cost' world modifier. You still need to know the recipe and be near a workbench. While on, removed pieces give back no materials. Only affects the player who turns it on."));
		Toggle(AllInOnePlugin.NoCraftCost, Loc.T("no_craft_cost", "No crafting cost"), Loc.T("no_craft_cost_desc", "Craft and upgrade items without materials. You still need to know the recipe and have the right station level. Only affects the player who turns it on."));
		Slider(AllInOnePlugin.AreaRepairRadius, Loc.T("area_repair_radius", "Area repair radius (m, 0 = vanilla)"), 0f, 30f);
		GUILayout.Label("      " + Loc.T("area_repair_desc", "When you repair a piece with the hammer, damaged pieces within this radius (m) are repaired too. 0 is vanilla, only the piece you aim at. It does not matter who built them. As in vanilla, the piece's crafting station must be nearby, and pieces inside other players' wards are skipped. Stamina and hammer durability are used once per swing."), _desc);
		Slider(AllInOnePlugin.TerrainToolRadius, Loc.T("terrain_tool_radius", "Hoe and cultivator radius (%, 100 = vanilla)"), 50f, 300f);
		GUILayout.Label("      " + Loc.T("terrain_tool_radius_desc", "Work radius of tools that reshape the ground, like the hoe and cultivator (%). 100 is vanilla, 200 is twice as wide. Digging with a pickaxe is unchanged. In multiplayer the player who owns that ground decides."), _desc);
		Toggle(AllInOnePlugin.ExtraSnapPoints, Loc.T("extra_snap_points", "Extra snap points"), Loc.T("extra_snap_points_desc", "Adds snap points to the middle of poles and beams, the middle of wall and floor edges, and the base of furniture. They also show up in the points you pick with Q/E."));
		Toggle(AllInOnePlugin.SnapTargetEnabled, Loc.T("snap_target_enabled", "Pick where to snap"), Loc.T("snap_target_enabled_desc", "While building, press the key to pick a snap point on the piece you are looking at, and the piece you place attaches there from any distance. Looking elsewhere or cycling past the last point goes back to automatic."));
		KeyRow(AllInOnePlugin.SnapTargetKey, Loc.T("snap_target_key", "Next snap point"));
		Toggle(AllInOnePlugin.BuildTilt, Loc.T("build_tilt", "Tilt pieces"), Loc.T("build_tilt_desc", "Hold a modifier key and scroll to tilt pieces forward or sideways. One step is 22.5 degrees."));
		KeyRow(AllInOnePlugin.TiltKeyX, Loc.T("tilt_key_x", "Tilt forward/back"));
		KeyRow(AllInOnePlugin.TiltKeyZ, Loc.T("tilt_key_z", "Tilt sideways"));
		KeyRow(AllInOnePlugin.TiltResetKey, Loc.T("tilt_reset_key", "Reset tilt"));
		Toggle(AllInOnePlugin.ReturnAllBuildMaterials, Loc.T("refund_all", "Return all building ingredients"), Loc.T("refund_all_desc", "Hammer dismantling also returns normally non-recoverable ingredients such as resin. Free building, planted pickables and feasts keep their safeguards. In multiplayer the building owner needs this enabled."));
		Section(Loc.T("20_station_range", "20. Station Range"));
		Toggle(AllInOnePlugin.StationRangeEnabled, Loc.T("custom_station_range", "Custom station range"), Loc.T("applies_workbench_forge_rest_no_spawn", "Applies to workbench, forge and the rest. The no-spawn area grows with it, so you do not need extra stations dotted around."));
		Slider(AllInOnePlugin.StationBuildRange, Loc.T("build_range_vanilla_10", "Build range (vanilla 10)"), 10f, 100f);
		Section(Loc.T("21_feed_stations", "21. Feed Stations"));
		Toggle(AllInOnePlugin.FeedFromContainers, Loc.T("feed_from_nearby_chests", "Feed from nearby chests"), Loc.T("covers_kilns_smelters_cooking_stations_fermenter", "Covers kilns, smelters, cooking stations, fermenters, fires, ballistae and shield generators. Uses the search radius from section 4."));
		Toggle(AllInOnePlugin.FeedCookingStations, Loc.T("feed_cooking", "Cooking stations take from chests too"), Loc.T("feed_cooking_desc", "Cooking stations, iron cooking stations and ovens also take food and fuel from nearby chests. Turn it off and only what you carry goes on them, handy when you keep raw meat in chests for recipes."));
		Slider(AllInOnePlugin.HoldFillRate, Loc.T("hold_fill_rate", "Items per second while holding E (5 = vanilla)"), 5f, 20f);
		Toggle(AllInOnePlugin.ProtectRareWood, Loc.T("protect_rare_wood", "Keep rare wood out"), Loc.T("protect_rare_wood_desc", "When pulling from chests, keep fine wood, core wood, yggdrasil wood and blackwood out of kilns and other stations. What you carry yourself works as in vanilla."));
		Section(Loc.T("22_melee", "22. Melee"));
		Slider(AllInOnePlugin.MeleeAimAngle, Loc.T("melee_aim_angle", "Up/down aim angle (0 = vanilla)"), 0f, 90f);
		GUILayout.Label("      " + Loc.T("melee_aim_angle_desc", "How far (degrees) melee attacks follow where you look up or down. 0 is vanilla, where swings and stabs always go straight ahead. Helps hit enemies a little below or above you on slopes. Only affects your own attacks."), _desc);
		Section(Loc.T("23_map", "23. Map"));
		GUILayout.Label(Loc.T("marks_every_boss_altar_map_as", "      Marks every boss altar on your map, as if you had found and used all the runestones. Traders and other landmarks are not included."), _desc);
		GUILayout.Space(4f);
		if (GUILayout.Button(Loc.T("reveal_boss_locations", "Reveal boss locations"), _button, GUILayout.Height(28f)))
		{
			BossLocator.RevealAll();
		}
		GUILayout.Space(8f);
		GUILayout.Label(Loc.T("marks_dungeons_desc", "      Marks dungeon entrances and landmarks: crypts, caves, dvergr towns, traders and the like. Nearest first, so keep the range sensible unless you want the whole map covered."), _desc);
		Slider(AllInOnePlugin.DungeonPinRange, Loc.T("dungeon_range", "Search range (m, 0 = whole map)"), 0f, 10000f);
		Slider(AllInOnePlugin.DungeonPinRarity, Loc.T("dungeon_rarity", "Skip types more common than (0 = keep all)"), 0, 500);
		Slider(AllInOnePlugin.DungeonPinMax, Loc.T("dungeon_max_pins", "Most pins at once"), 10, 1000);
		Slider(AllInOnePlugin.ExploreRadius, Loc.T("explore_radius", "Map reveal radius (%, 100 = vanilla)"), 100f, 1000f);
		GUILayout.Label("      " + Loc.T("explore_radius_desc", "How far the map is revealed around you while exploring (%). 100 is vanilla, 300 reveals three times as far. Revealed areas stay revealed."), _desc);
		Toggle(AllInOnePlugin.AutoPinDungeons, Loc.T("auto_pin_dungeons", "Pin nearby caves and dungeons automatically"), Loc.T("auto_pin_dungeons_desc", "Saves nearby ground-level entrances as you explore. Uses the automatic pin range, without the manual reveal button's rarity filter."));
		Toggle(AllInOnePlugin.AutoPinPortals, Loc.T("pin_portals", "Show portals"), Loc.T("pin_portals_desc", "Shows portals in explored areas with their tags. Temporary pins follow renaming and removal, and leave your own pins alone."));
		Toggle(AllInOnePlugin.AutoPinMistlands, Loc.T("pin_mistlands", "Show nearby Mistlands resources"), Loc.T("pin_mistlands_desc", "Shows ancient roots, soft tissue and black marble within the automatic pin range while the area is loaded. Use the dungeon button for entrances and landmarks."));
		Toggle(AllInOnePlugin.AutoPinOres, Loc.T("auto_pin_ores", "Pin ore deposits automatically"), Loc.T("auto_pin_ores_desc", "Pins ore deposits you come near on the map, like copper, tin, silver, obsidian, scrap piles and meteorites. The pin is removed once the deposit is mined out."));
		Toggle(AllInOnePlugin.AutoPinPickables, Loc.T("auto_pin_pickables", "Pin berries, mushrooms and herbs automatically"), Loc.T("auto_pin_pickables_desc", "Pins things that grow back, like raspberries, blueberries, cloudberries, mushrooms and thistle, on the map when you come near. Nearby ones share one pin. Things you planted yourself are not pinned."));
		Slider(AllInOnePlugin.AutoPinRadius, Loc.T("auto_pin_radius", "Automatic pin range (m)"), 10f, 40f);
		if (GUILayout.Button(Loc.T("auto_pin_choose", "Choose what to pin") + (_autoPinChoiceOpen ? "  ▲" : "  ▼"), _button, GUILayout.Height(24f)))
		{
			_autoPinChoiceOpen = !_autoPinChoiceOpen;
		}
		if (_autoPinChoiceOpen)
		{
			List<KeyValuePair<string, bool>> list = AutoPins.Choices();
			if (list == null)
			{
				GUILayout.Label("      " + Loc.T("auto_pin_choose_world", "Load into a world to see the list."), _desc);
			}
			else
			{
				GUILayout.Label("      " + Loc.T("auto_pin_choose_desc", "Untick anything you don't want pinned, like dandelions. Pins already placed for it are removed too."), _desc);
				foreach (KeyValuePair<string, bool> item in list)
				{
					bool flag2 = AutoPins.IsOn(item.Key);
					GUILayout.BeginHorizontal();
					GUILayout.Space(18f);
					bool flag3 = GUILayout.Toggle(flag2, " " + AutoPins.Shown(item.Key), _toggle);
					GUILayout.EndHorizontal();
					if (flag3 != flag2)
					{
						AutoPins.SetOn(item.Key, flag3);
					}
				}
			}
		}
		GUILayout.Space(4f);
		if (GUILayout.Button(Loc.T("reveal_dungeons", "Reveal dungeons and landmarks"), _button, GUILayout.Height(28f)))
		{
			BossLocator.RevealPlaces();
		}
		Section(Loc.T("24_reforging", "24. Reforging"));
		Toggle(AllInOnePlugin.UpgradeNeverBreak, Loc.T("never_destroy_item", "Never destroy the item"), Loc.T("failed_reforge_only_lowers_level_instead", "A failed reforge only lowers the level instead of destroying the item."));
		Toggle(AllInOnePlugin.UpgradeAlwaysSucceed, Loc.T("always_succeed", "Always succeed"), Loc.T("removes_failure_entirely", "Removes failure entirely."));
		Section(Loc.T("25_shelter", "25. Shelter"));
		Toggle(AllInOnePlugin.NoRoofNeeded, Loc.T("stations_work_without_roof", "Stations work without a roof"), Loc.T("workbenches_forges_smelters_fermenters_no_longer", "Workbenches, forges, smelters and fermenters no longer need shelter. Other requirements such as fire are unchanged."));
		Section(Loc.T("26_recycle", "26. Recycle"));
		Toggle(AllInOnePlugin.RecycleEnabled, Loc.T("break_items_back_into_materials", "Break items back into materials"), Loc.T("inventory_put_cursor_item_hold_key", "In your inventory, put the cursor on an item and hold the key. You get back exactly what crafting and upgrading it consumed. Hold Shift to do the whole stack. The amount is shown in the item tooltip."));
		KeyRow(AllInOnePlugin.RecycleKey, Loc.T("break_down_hold", "Break down (hold)"));
		Slider(AllInOnePlugin.RecycleRate, Loc.T("recovery_rate", "Recovery rate (%)"), 10f, 300f);
		GUILayout.Label("      " + Loc.T("recovery_rate_desc", "How much of the materials you get back (%). 100 returns everything that went in. Above 100, crafting and recycling over and over multiplies your materials."), _desc);
		Slider(AllInOnePlugin.RecycleHoldSeconds, Loc.T("hold_time_seconds", "Hold time (seconds)"), 0.1f, 3f, 2);
		Section(Loc.T("27_loot", "27. Loot"));
		Toggle(AllInOnePlugin.LootMultiplierEnabled, Loc.T("loot_multiplier", "Loot multiplier"), Loc.T("multiplies_how_much_enemies_drop_what", "Multiplies how much enemies drop. What they drop does not change, only how many."));
		Slider(AllInOnePlugin.LootMultiplier, Loc.T("multiplier", "Multiplier"), 1f, 10f, 1);
		Toggle(AllInOnePlugin.ResourceMultiplier, Loc.T("resource_multiplier", "Apply to mining and logging too"), Loc.T("resource_multiplier_desc", "The same multiplier applies to ore, wood and anything else you break open, chests and foraged plants included."));
		Slider(AllInOnePlugin.AutoPickupRange, Loc.T("auto_pickup_range", "Auto pickup range (m, 2 = vanilla)"), 1f, 20f, 1);
		Toggle(AllInOnePlugin.FloatingItems, Loc.T("floating_items", "Items float on water"), Loc.T("floating_items_desc", "Dropped items float on water like wood instead of sinking. Applies to items that appear or load after turning it on."));
		Toggle(AllInOnePlugin.InstantLootDrop, Loc.T("drop_loot_immediately", "Drop loot immediately"), Loc.T("loot_appears_moment_enemy_dies_instead", "Loot appears the moment an enemy dies instead of when the corpse rots away. The corpse still stays."));
		Section(Loc.T("28_map_teleport", "28. Map Teleport"));
		Toggle(AllInOnePlugin.PortalMapEnabled, Loc.T("portal_map", "Portal From Map"), Loc.T("portal_map_desc", "Enter a portal, then click another portal on the map. Disables free map teleport. The server needs the same mod version. Close the map to cancel; step 3 m away before re-entering."));
		Toggle(AllInOnePlugin.PortalMapRestrictItems, Loc.T("portal_map_items", "Apply portal item restrictions"), Loc.T("portal_map_items_desc", "Uses the departure portal type and world rules, even with Unrestricted Portals enabled. Turn off to allow restricted cargo. The controls below apply to free map teleport only."));
		bool enabled = GUI.enabled;
		GUI.enabled = enabled && !AllInOnePlugin.PortalMapEnabled.Value;
		Toggle(AllInOnePlugin.TeleportMapEnabled, Loc.T("teleport_explored", "Teleport to explored places"), Loc.T("teleport_explored_desc", "Open the map, put the cursor where you want to go and hold the key. Places you have not explored are refused."));
		KeyRow(AllInOnePlugin.TeleportMapKey, Loc.T("teleport_key", "Teleport key"));
		Slider(AllInOnePlugin.TeleportMapHoldSeconds, Loc.T("hold_time_seconds", "Hold time (seconds)"), 0.1f, 3f, 2);
		Slider(AllInOnePlugin.TeleportMapCooldown, Loc.T("cooldown_0_none", "Cooldown (0 = none)"), 0f, 7200f);
		Toggle(AllInOnePlugin.TeleportMapBlockInCombat, Loc.T("block_while_combat", "Block while in combat"), Loc.T("blocked_if_took_damage_last_5", "Blocked if you took damage in the last 5 seconds."));
		GUI.enabled = enabled;
		Section(Loc.T("29_stamina", "29. Stamina"));
		Slider(AllInOnePlugin.StaminaCost, Loc.T("stamina_cost_rate", "Stamina cost (%, 100 = vanilla, 0 = free)"), 0f, 100f);
		GUILayout.Label("      " + Loc.T("infinite_stamina_desc", "100 is vanilla, 50 is half, 0 never drains. Covers running, jumping, attacking, dodging, gathering and crafting."), _desc);
		Slider(AllInOnePlugin.EitrCost, Loc.T("eitr_cost", "Magic eitr cost (%, 100 = vanilla, 0 = free)"), 0f, 100f);
		Slider(AllInOnePlugin.BuildStaminaRate, Loc.T("build_stamina", "Hammer, hoe and cultivator stamina (%, 100 = vanilla)"), 0f, 100f);
		Slider(AllInOnePlugin.StaminaRegenPercent, Loc.T("stamina_regen", "Stamina regen speed (%, 100 = vanilla)"), 100f, 500f);
		Slider(AllInOnePlugin.StaminaRegenDelayPercent, Loc.T("stamina_regen_delay", "Stamina regen delay (%, 100 = vanilla)"), 0f, 100f);
		GUILayout.Label("      " + Loc.T("stamina_regen_desc", "How fast stamina refills, and how long it waits after you use it before refilling. Only affects your own character."), _desc);
		Section(Loc.T("30_always_run", "30. Always Run"));
		Toggle(AllInOnePlugin.AlwaysRunEnabled, Loc.T("always_run", "Always run"), Loc.T("always_run_desc", "You run without holding Shift. Sneaking and the walk toggle are left alone, so switching to walk is still how you slow down."));
		KeyRow(AllInOnePlugin.AlwaysRunKey, Loc.T("toggle_always_run", "Toggle always run"));
		Section(Loc.T("31_weapon_swap", "31. Weapon Swap"));
		Toggle(AllInOnePlugin.EquipWhileRunning, Loc.T("equip_while_running", "Swap weapons while running"), Loc.T("equip_while_running_desc", "Vanilla wipes the equip queue every frame you are running, so a swap only goes through once you stop or swing. Other queued actions such as reloading are left alone."));
		Toggle(AllInOnePlugin.ReloadWhileRunning, Loc.T("reload_while_running", "Reload while running"), Loc.T("reload_while_running_desc", "Crossbows keep reloading while you run. In vanilla, running cancels the reload."));
		Toggle(AllInOnePlugin.KeepWeaponsInWater, Loc.T("keep_weapons_water", "Keep weapons out while swimming"), Loc.T("keep_weapons_water_desc", "Weapons and shields stay in your hands while swimming. You still cannot attack in water, as in vanilla."));
		Toggle(AllInOnePlugin.AutoEquipShield, Loc.T("auto_equip_shield", "Equip a shield with one-handed weapons"), Loc.T("auto_equip_shield_desc", "When you equip a one-handed weapon with nothing in your left hand, the shield with the best block power in your bag is equipped too."));
		Section(Loc.T("32_pets", "32. Pets"));
		Toggle(AllInOnePlugin.TeleportPets, Loc.T("teleport_pets", "Tamed animals come with you"), Loc.T("teleport_pets_desc", "Animals you told to follow travel with you through portals and map teleports. Ones told to stay are left where they are."));
		Toggle(AllInOnePlugin.CommandAllTamed, Loc.T("command_all_tamed", "Every tamed animal can follow"), Loc.T("command_all_tamed_desc", "Press E on any tamed animal, not only wolves, to switch between follow and stay: boars, lox, moose, hens, asksvin and tamed animals from other mods. This replaces petting them. Summons work as in vanilla."));
		Slider(AllInOnePlugin.TamingTime, Loc.T("taming_time", "Taming time (%, 100 = vanilla)"), 5f, 100f);
		Slider(AllInOnePlugin.TamedBuildDamage, Loc.T("tamed_build_damage", "Damage to buildings (%, 100 = vanilla)"), 0f, 100f);
		GUILayout.Label("      " + Loc.T("tamed_build_damage_desc", "How much damage tamed animals and summons deal to buildings (%). 0 means none. Lox chip away at walls just by running into them. In multiplayer it applies when the building's owner has the mod."), _desc);
		Slider(AllInOnePlugin.TeleportPetRange, Loc.T("pet_pickup_range", "Pick-up range (m)"), 5f, 100f);
		Toggle(AllInOnePlugin.ShowTameInfo, Loc.T("show_tame_info", "Show animal and egg timers"), Loc.T("show_tame_info_desc", "Shows how long a tamed or taming animal stays fed, how long until it is tamed, and how long until a young one grows up, when you look at it. Warm eggs show how long until they hatch."));
		Section(Loc.T("33_food", "33. Food"));
		Toggle(AllInOnePlugin.NoFoodDecay, Loc.T("no_food_decay", "No food decay"), Loc.T("no_food_decay_desc", "Food keeps its full health and stamina bonus for its whole duration instead of fading out. The timer is unchanged, so food still runs out when it normally would."));
		Slider(AllInOnePlugin.FoodMinStrength, Loc.T("food_min_strength", "Lowest strength (%, 100 = no decay)"), 0f, 100f);
		Slider(AllInOnePlugin.FoodTimerSpeed, Loc.T("food_timer_speed", "Timer speed (%, 100 = vanilla, 0 = never runs out)"), 0f, 100f);
		Slider(AllInOnePlugin.MeadCooldown, Loc.T("mead_cooldown", "Mead cooldown (%, 100 = vanilla, 0 = none)"), 0f, 100f);
		GUILayout.Label("      " + Loc.T("food_timer_speed_desc", "Below 100 you can also swap food when all slots are full; the one with the least time left is replaced."), _desc);
		Slider(AllInOnePlugin.MeadDuration, Loc.T("mead_duration", "Mead duration (%, 100 = vanilla)"), 100f, 1000f);
		GUILayout.Label("      " + Loc.T("mead_duration_desc", "How long mead effects last (%). 100 is vanilla, 200 lasts twice as long. Covers resistance, speed, lingering regen meads and the like. Meads that refill health, stamina or eitr right away are unchanged. You cannot drink the same mead while its effect is still on, so lower the mead cooldown if you want to drink again early."), _desc);
		Toggle(AllInOnePlugin.AutoEat, Loc.T("auto_eat", "Auto eat"), Loc.T("auto_eat_desc", "When a food you have eaten runs down to the level below, the same food from your inventory is eaten again. Only the foods you are already eating are topped up; empty slots are not filled with new food."));
		Slider(AllInOnePlugin.AutoEatPercent, Loc.T("auto_eat_percent", "Eat again below (%)"), 1f, 50f);
		GUILayout.Label("      " + Loc.T("auto_eat_percent_desc", "Eat again once the time left drops below this (%). The game only lets you eat the same food again below half, so 50 is the earliest."), _desc);
		KeyRow(AllInOnePlugin.AutoEatKey, Loc.T("auto_eat_key", "Auto eat on/off"));
		Section(Loc.T("34_sailing", "34. Sailing"));
		Slider(AllInOnePlugin.BoatSpeed, Loc.T("boat_speed", "Boat speed (%, 100 = vanilla)"), 100f, 300f);
		GUILayout.Label("      " + Loc.T("boat_speed_desc", "Top speed of boats (%). 100 is vanilla, 200 is twice as fast and speeds up twice as quickly. Works for both sail and paddling, and the turning circle stays the same. The faster you go, the harder rocks hit. In multiplayer the boat owner's value is used, so everyone should use the same value."), _desc);
		Section(Loc.T("35_weather", "35. Weather"));
		Toggle(AllInOnePlugin.WeatherEnabled, Loc.T("weather_enabled", "Adjust weather"), Loc.T("weather_enabled_desc", "Leans the weather toward calm or rough. It only chooses among the weather each area already has, so mountains stay snowy and cold even when calm. Raids and boss fights keep their own weather."));
		Slider(AllInOnePlugin.WeatherIntensity, Loc.T("weather_intensity", "Intensity (0 calm, 50 vanilla, 100 rough)"), 0f, 100f);
		Toggle(AllInOnePlugin.KeepSailWind, Loc.T("keep_sail_wind", "Keep vanilla wind for sailing"), Loc.T("keep_sail_wind_desc", "Calm weather also has weak wind. With this on, the wind stays as it would have been, so sailing is not slowed down."));
		Slider(AllInOnePlugin.FogDensity, Loc.T("fog_density", "Fog density (%, 100 = vanilla)"), 0f, 200f);
		GUILayout.Label("      " + Loc.T("fog_density_desc", "Fog density (%). 100 is vanilla, 50 is half, 0 removes fog. Works separately from the weather settings above and only changes your own screen. The mist in the Mistlands is not affected."), _desc);
		Slider(AllInOnePlugin.DaylightPercent, Loc.T("daylight_percent", "Daylight share (%, 70 = vanilla)"), 30f, 90f);
		GUILayout.Label("      " + Loc.T("daylight_percent_desc", "Share of the 30-minute day that is daylight (%). 70 is vanilla (21 min day, 9 min night), 80 gives a 24 min day and a 6 min night. The day length and day counter stay the same, and sleeping wakes you at the new dawn. In multiplayer, everyone should use the same value."), _desc);
		Toggle(AllInOnePlugin.FreezeTime, Loc.T("freeze_time", "Freeze time of day"), Loc.T("freeze_time_desc", "Stops the time of day at the hour below. Only the sun and day and night stop. Days, crops, fermenters and smelters keep going. Stopped at night, monsters spawn as they do at night. Only applies to your own game, so in multiplayer others still see the real time."));
		Slider(AllInOnePlugin.FreezeTimeHour, Loc.T("freeze_time_hour", "Hour (6 sunrise, 12 noon, 18 sunset)"), 0f, 24f, 1);
		Section(Loc.T("36_production", "36. Production"));
		Slider(AllInOnePlugin.ProductionSpeed, Loc.T("production_speed", "Speed (x, 1 = vanilla)"), 1f, 10f, 1);
		Slider(AllInOnePlugin.ProductionCapacity, Loc.T("production_capacity", "Capacity (x, 1 = vanilla)"), 1f, 10f, 1);
		GUILayout.Label("      " + Loc.T("production_desc", "Smelters, kilns, blast furnaces, windmills, spinning wheels, eitr refineries, fermenters, beehives, sap extractors and cooking stations. Fuel per product stays the same."), _desc);
		Toggle(AllInOnePlugin.AutoDeposit, Loc.T("auto_deposit", "Put products into chests"), Loc.T("auto_deposit_desc", "Puts finished products (coal, bars, flour, thread, honey, meads, sap) into nearby chests instead of dropping them. Chests that already hold the item are filled first. If nothing fits, they drop as usual."));
		Toggle(AllInOnePlugin.AutoFuel, Loc.T("auto_fuel", "Refuel fires from chests"), Loc.T("auto_fuel_desc", "Refuels lit fires (campfires, hearths, torches and so on) with wood, resin and other fuel from nearby chests."));
		Toggle(AllInOnePlugin.AutoFuelSmelters, Loc.T("auto_fuel_smelters", "Refuel smelters from chests"), Loc.T("auto_fuel_smelters_desc", "Refuels smelters and blast furnaces that have ore in them with coal and other fuel from nearby chests."));
		Toggle(AllInOnePlugin.AutoLoadInputs, Loc.T("auto_load_inputs", "Load materials from chests"), Loc.T("auto_load_inputs_desc", "Loads wood into kilns, ore into smelters and blast furnaces, flax into spinning wheels, barley into windmills, soft tissue into eitr refineries, raw meat into lit cooking stations and mead bases into fermenters from nearby chests. Rare wood is skipped while rare wood protection is on. Also puts ice into frigid kilns."));
		Slider(AllInOnePlugin.InputReserve, Loc.T("input_reserve", "Keep in chests (per item)"), 0, 1000);
		Slider(AllInOnePlugin.FuelReserve, Loc.T("fuel_reserve", "Keep fuel in chests (per item)"), 0, 1000);
		GUILayout.Label("      " + Loc.T("fuel_reserve_desc", "When refueling smelters, keeps at least this many of each fuel in nearby chests. This covers coal and sap. Sap is also used for food and meads. 0 uses everything."), _desc);
		Toggle(AllInOnePlugin.AutoCooking, Loc.T("auto_cooking", "Include cooking stations"), Loc.T("auto_cooking_desc", "Cooking stations and ovens are included in the automation above (loading, collecting and fuel). Turn off to cook by hand."));
		Slider(AllInOnePlugin.CookingReserve, Loc.T("cooking_reserve", "Keep raw food in chests (per item)"), 0, 1000);
		GUILayout.Label("      " + Loc.T("cooking_auto_desc", "Cooking stations and ovens are included. The options above also put raw food on while the fire is lit, take cooked food off before it burns, and refuel ovens. Food taken off this way gives no cooking skill or bonus. While someone stands right at the station, cooked food is left for them, but it is still taken before it burns. Raw food is only put on when cooked food is also collected, so nothing is left to burn."), _desc);
		if (GUILayout.Button(Loc.T("station_rules", "Choose automation per station type"), _button))
		{
			_pendingStationToggle = true;
		}
		if (_stationRulesOpen)
		{
			GUILayout.Label(Loc.T("station_rules_desc", "Choose automatic loading, fuel and collection separately. The global switches above still apply. Manual interaction is unchanged."), _desc);
			GUILayout.Label(Loc.T("station_owner", "Multiplayer: the station owner's settings apply."), _desc);
			AutomationRules.Draw();
		}
		Slider(AllInOnePlugin.ProductionChestRange, Loc.T("production_range", "Chest range (m)"), 2f, 200f);
		Toggle(AllInOnePlugin.InfiniteFireFuel, Loc.T("infinite_fire", "Fires never run out of fuel"), Loc.T("infinite_fire_desc", "Campfires, hearths, torches and other fires keep burning without fuel. In multiplayer the player who owns that fire decides."));
		Toggle(AllInOnePlugin.ShowProductionTime, Loc.T("show_production_time", "Show time left"), Loc.T("show_production_time_desc", "Shows how long until the next product and until everything is done when you look at smelters, kilns, blast furnaces, windmills, spinning wheels, eitr refineries, fermenters, beehives and sap extractors. Cooking stations and ovens show when the food is done and when it burns."));
		Section(Loc.T("37_planting", "37. Planting"));
		Toggle(AllInOnePlugin.PlantEverything, Loc.T("plant_everything", "Plant everything"), Loc.T("plant_everything_desc", "Lets you plant raspberry, blueberry and cloudberry bushes, mushrooms, thistle, dandelions and more with the cultivator. They are normal pickables and grow back after picking. Planted ones can be removed with the hammer, like other pieces."));
		Toggle(AllInOnePlugin.CropsAnyBiome, Loc.T("crops_any_biome", "Crops grow in any biome"), Loc.T("crops_any_biome_desc", "Seeds and saplings grow outside their own biome. In vanilla, barley or flax planted in the Meadows disappears when it is due to grow. Cultivated ground, sunlight, space, and the cold and heat of mountains and the Ashlands still apply. In multiplayer the player who owns that area decides."));
		Slider(AllInOnePlugin.PickableRegrowPercent, Loc.T("pickable_regrow", "Regrow time (%, 100 = vanilla)"), 10f, 300f);
		GUILayout.Label("      " + Loc.T("pickable_regrow_desc", "How long picked berries, mushrooms, flowers and the like take to grow back (%). 100 is vanilla, 50 is half, 200 is double. Applies to wild and planted ones. In multiplayer the player who owns that area decides."), _desc);
		Toggle(AllInOnePlugin.ShowRegrowTime, Loc.T("show_regrow_time", "Show time until regrow"), Loc.T("show_regrow_time_desc", "Shows how long until a picked bush grows back, and how long a planted crop or sapling still needs to grow, when you look at it. Mushrooms and flowers disappear completely when picked, so there is nothing to look at."));
		Toggle(AllInOnePlugin.MassHarvest, Loc.T("mass_harvest", "Shift-pick everything around"), Loc.T("mass_harvest_desc", "Holding Shift while picking something also picks every matching one around you. Works for crops, berries and mushrooms. Replanting also applies if it is on."));
		Slider(AllInOnePlugin.MassHarvestRadius, Loc.T("mass_harvest_radius", "Shift-pick radius (m)"), 2f, 20f);
		Toggle(AllInOnePlugin.ReplantCrops, Loc.T("replant_crops", "Replant harvested crops"), Loc.T("replant_crops_desc", "Harvesting a grown crop on cultivated ground plants the same crop again in its place. You need a cultivator in your inventory, and seeds are used just as when planting with the cultivator. Nothing is planted without seeds. Wild ones are not replanted."));
		Section(Loc.T("38_map_share", "38. Map Sharing"));
		Toggle(AllInOnePlugin.MapShare, Loc.T("map_share", "Share explored map"), Loc.T("map_share_desc", "Automatically shares the explored map with other players. They need this mod too."));
		Section(Loc.T("39_display", "39. Display"));
		Toggle(AllInOnePlugin.ShowClock, Loc.T("show_clock", "Show clock"), Loc.T("show_clock_desc", "Shows the in-game day and time at the top of the screen."));
		Slider(AllInOnePlugin.ClockX, Loc.T("clock_x", "Clock X (0 left, 1 right)"), 0f, 1f, 2);
		Slider(AllInOnePlugin.ClockY, Loc.T("clock_y", "Clock Y (0 top, 1 bottom)"), 0f, 1f, 2);
		Slider(AllInOnePlugin.ClockSize, Loc.T("clock_size", "Clock size (%)"), 50f, 200f);
		Slider(AllInOnePlugin.CameraFov, Loc.T("camera_fov", "Field of view (65 = vanilla)"), 40f, 120f);
		Slider(AllInOnePlugin.CameraMaxDistance, Loc.T("camera_distance", "Max camera distance (m, 6 = vanilla)"), 2f, 30f);
		Slider(AllInOnePlugin.WispRange, Loc.T("wisp_range", "Wisplight mist-clearing range (%, 100 = vanilla)"), 50f, 500f);
		Toggle(AllInOnePlugin.NoDamageFlash, Loc.T("no_damage_flash", "No red flash when hit"), Loc.T("no_damage_flash_desc", "Stops the red screen flash when you get hit."));
		Slider(AllInOnePlugin.CameraShakePercent, Loc.T("camera_shake", "Camera shake (%, 100 = vanilla)"), 0f, 100f);
		Section(Loc.T("40_fishing", "40. Fishing"));
		Slider(AllInOnePlugin.FishingReelSpeed, Loc.T("fishing_reel_speed", "Reel speed (%, 100 = vanilla)"), 100f, 500f);
		Toggle(AllInOnePlugin.FishingInstant, Loc.T("fishing_instant", "Instant catch"), Loc.T("fishing_instant_desc", "Fish are hooked the moment they bite and landed the moment they are hooked. No reeling and no stamina needed."));
		Section(Loc.T("41_achievements", "41. Achievements"));
		Toggle(AllInOnePlugin.AllowAchievements, Loc.T("allow_achievements", "Allow achievements after cheats"), Loc.T("allow_achievements_desc", "Lets you earn achievements again on characters that used console cheats (devcommands) or on worlds changed with commands. Works the same as the game's hidden command yesiuseddevcommandsbutiwantmyachievementsanyway."));
		Section(Loc.T("42_mining", "42. Mining"));
		Toggle(AllInOnePlugin.VeinMineOre, Loc.T("vein_mine_ore", "Vein mine ores"), Loc.T("vein_mine_ore_desc", "Breaking one piece of an ore deposit with a pickaxe breaks the rest of it too. Covers anything that drops ore or scrap, like copper and silver deposits, muddy scrap piles and meteorites. Your pickaxe must be able to mine that deposit. Tin and obsidian are a single piece to begin with, so they are unchanged. In multiplayer only the player mining needs this mod."));
		Toggle(AllInOnePlugin.VeinMineStone, Loc.T("vein_mine_stone", "Vein mine rocks and others"), Loc.T("vein_mine_stone_desc", "Breaking one piece of a large rock with a pickaxe breaks the rest of it too. Covers things that do not drop ore, like stone, black marble, ice and Leviathan barnacles. Small rocks are a single piece to begin with, so they are unchanged. In multiplayer only the player mining needs this mod."));
		Toggle(AllInOnePlugin.TreeFellLogs, Loc.T("tree_fell_logs", "Felled trees split into wood"), Loc.T("tree_fell_logs_desc", "When you fell a tree with an axe, the fallen log keeps splitting on its own until it is all wood. Logs that split several times, like oak, are covered too. The amount of wood and the axe tier needed are the same as in vanilla, and other standing trees are left alone. In multiplayer only the player chopping needs this mod."));
		Section(Loc.T("43_crafting", "43. Crafting"));
		Slider(AllInOnePlugin.MultiCraftAmount, Loc.T("multi_craft_amount", "Shift-craft amount (5 = vanilla)"), 2, 50);
		GUILayout.Label("      " + Loc.T("multi_craft_amount_desc", "How many you make at once when you hold Shift while crafting. 5 is vanilla."), _desc);
		Section(Loc.T("44_movement", "44. Movement"));
		Slider(AllInOnePlugin.PathSpeedPercent, Loc.T("path_speed", "Speed on paths and floors (%, 100 = vanilla)"), 100f, 200f);
		GUILayout.Label("      " + Loc.T("path_speed_desc", "Walking and running speed on dirt paths, paved roads and building floors (%). 100 is vanilla. Only affects your own character."), _desc);
		Slider(AllInOnePlugin.SwimSpeedPercent, Loc.T("swim_speed", "Swim speed (%, 100 = vanilla)"), 100f, 300f);
		Slider(AllInOnePlugin.SwimStaminaPercent, Loc.T("swim_stamina", "Swim stamina use (%, 100 = vanilla)"), 0f, 100f);
		GUILayout.Label("      " + Loc.T("swim_desc", "Swimming speed and the stamina it uses. 0 stamina use means you can swim as long as you like. Only affects your own character."), _desc);
		Slider(AllInOnePlugin.WalkSpeedPercent, Loc.T("walk_speed", "Walk speed (%, 100 = vanilla)"), 50f, 200f);
		Slider(AllInOnePlugin.RunSpeedPercent, Loc.T("run_speed", "Run speed (%, 100 = vanilla)"), 50f, 200f);
		Slider(AllInOnePlugin.SneakSpeedPercent, Loc.T("sneak_speed", "Sneak speed (%, 100 = vanilla)"), 50f, 200f);
		Slider(AllInOnePlugin.JumpHeightPercent, Loc.T("jump_height", "Jump height (%, 100 = vanilla)"), 25f, 200f);
		Slider(AllInOnePlugin.RunStaminaPercent, Loc.T("run_stamina", "Run stamina use (%, 100 = vanilla)"), 0f, 200f);
		Slider(AllInOnePlugin.SneakStaminaPercent, Loc.T("sneak_stamina", "Sneak stamina use (%, 100 = vanilla)"), 0f, 200f);
		Slider(AllInOnePlugin.JumpStaminaPercent, Loc.T("jump_stamina", "Jump stamina use (%, 100 = vanilla)"), 0f, 200f);
		GUILayout.Label("      " + Loc.T("land_move_desc", "Walk means normal movement without sprinting. The Run and Jump skill bonuses still apply on top, so go below 100 if a high skill makes you too fast or jump too high. Walking uses no stamina in vanilla. Only affects your own character."), _desc);
		Section(Loc.T("45_comfort", "45. Comfort"));
		Toggle(AllInOnePlugin.SleepAnyBed, Loc.T("sleep_any_bed", "Sleep in any bed"), Loc.T("sleep_any_bed_desc", "Lets you sleep in other players' beds with E. In your own beds that are not your spawn point, Shift+E sleeps without moving your spawn point. When you can sleep (night, roof, fire, no enemies) works as in vanilla."));
		Toggle(AllInOnePlugin.AutoDoors, Loc.T("auto_doors", "Automatic doors"), Loc.T("auto_doors_desc", "Doors built by players open as you walk toward them and close once you have moved away. Only doors you opened are closed, and not while someone else is next to them. Doors that need a key and dungeon doors are unchanged."));
		Slider(AllInOnePlugin.RestedDelay, Loc.T("rested_delay", "Seconds of resting before Rested (20 = vanilla)"), 0f, 20f);
		Toggle(AllInOnePlugin.PassThroughTamed, Loc.T("pass_through_tamed", "Walk through tamed animals and summons"), Loc.T("pass_through_tamed_desc", "You no longer bump into or get stuck on tamed animals and summons (skeletons, spirit summons). Tamed animals from other mods count too. Attacks and arrows hit as before. Only affects your own character."));
		Toggle(AllInOnePlugin.SkipIntro, Loc.T("skip_intro", "Skip the intro"), Loc.T("skip_intro_desc", "Skips the Valkyrie intro for new characters and puts you straight at the starting point."));
		Section(Loc.T("window", "Window"));
		Toggle(AllInOnePlugin.UiAutoScale, Loc.T("ui_auto_scale", "Scale up on large screens"), Loc.T("ui_auto_scale_desc", "On screens bigger than 1080p, windows and text grow to match. On 4K they are twice as big."));
		Slider(AllInOnePlugin.UiScalePercent, Loc.T("ui_scale", "Window and text size (%)"), 50f, 300f);
		Slider(AllInOnePlugin.WindowOpacity, Loc.T("window_opacity", "Window opacity"), 0.3f, 1f, 2);
		Toggle(AllInOnePlugin.ShowCategoryList, Loc.T("show_category_list", "Category list on the right"), Loc.T("show_category_list_desc", "Adds a list of categories to the right side of this window. Click one to jump straight to it."));
		Slider(AllInOnePlugin.WindowWidth, Loc.T("window_width", "Window width"), 380f, 1600f);
		Slider(AllInOnePlugin.WindowHeight, Loc.T("window_height", "Window height"), 300f, 1400f);
		GUILayout.Label(Loc.T("window_move_desc", "      Drag the title bar to move the window, or the bottom-right corner to resize it. Both are remembered."), _desc);
		if (GUILayout.Button(Loc.T("reset_window", "Reset window"), _button, GUILayout.Height(24f)))
		{
			AllInOnePlugin.WindowWidth.Value = 560f;
			AllInOnePlugin.WindowHeight.Value = 640f;
			AllInOnePlugin.WindowX.Value = 80f;
			AllInOnePlugin.WindowY.Value = 80f;
			_rect = new Rect(80f, 80f, 560f + NavSpace, 640f);
			_resizing = false;
		}
		LanguageRow();
		KeyRow(AllInOnePlugin.ToggleWindowKey, Loc.T("open_close_window", "Open / close this window"));
		GUILayout.Space(10f);
		if (GUILayout.Button(Loc.T("close", "Close"), _button, GUILayout.Height(26f)))
		{
			IsOpen = false;
		}
		GUILayout.EndScrollView();
		if (flag)
		{
			GUILayout.Space(6f);
			DrawCategoryList();
			GUILayout.EndHorizontal();
		}
		DrawResizeGrip();
		GUI.DragWindow(new Rect(0f, 0f, 10000f, 22f));
	}

	private static void DrawResizeGrip()
	{
		Rect position = new Rect(_rect.width - 18f, _rect.height - 18f, 18f, 18f);
		GUI.Box(position, GUIContent.none);
		Event current = Event.current;
		if (current.type == EventType.MouseDown && current.button == 0 && position.Contains(current.mousePosition))
		{
			_resizing = true;
			_resizeGrabbed = Pointer();
			_resizeStartSize = new Vector2(_rect.width, _rect.height);
			current.Use();
		}
	}

	private static void LanguageRow()
	{
		string currentLanguage = Loc.CurrentLanguage;
		bool flag = Loc.IsTranslated(currentLanguage);
		GUILayout.BeginHorizontal();
		GUILayout.Label(Loc.T("language", "Language") + ": " + currentLanguage + (flag ? "" : ("  (" + Loc.T("not_translated", "not translated yet, using English") + ")")), _label);
		if (GUILayout.Button(Loc.T("reload_translations", "Reload"), _button, GUILayout.Width(90f), GUILayout.Height(22f)))
		{
			Loc.Reload();
		}
		GUILayout.EndHorizontal();
		GUILayout.Label(Loc.T("language_hint", "      Follows the game's language. To add one, copy the English file in " + DataPaths.LanguageDirectoryHint + ", translate it, and name it after the game's language."), _desc);
	}

	private static void Section(string title)
	{
		GUILayout.Space(10f);
		GUILayout.Label(title, _header);
		int num = _sectionIndex++;
		if (num < _sectionTitles.Count)
		{
			_sectionTitles[num] = title;
		}
		else
		{
			_sectionTitles.Add(title);
		}
		if (num >= _sectionTops.Count)
		{
			_sectionTops.Add(0f);
		}
		if (Event.current.type == EventType.Repaint)
		{
			_sectionTops[num] = GUILayoutUtility.GetLastRect().y;
		}
	}

	private static void DrawCategoryList()
	{
		int num = Mathf.Min(_sectionIndex, _sectionTitles.Count);
		int num2 = 0;
		for (int i = 0; i < num && i < _sectionTops.Count; i++)
		{
			if (_sectionTops[i] <= _scroll.y + 12f)
			{
				num2 = i;
			}
		}
		_navScroll = GUILayout.BeginScrollView(_navScroll, false, false, GUIStyle.none, GUI.skin.verticalScrollbar, GUILayout.Width(160f));
		for (int j = 0; j < num; j++)
		{
			if (GUILayout.Button(_sectionTitles[j], (j == num2) ? _navCurrent : _nav) && j < _sectionTops.Count)
			{
				_scroll.y = Mathf.Max(0f, _sectionTops[j] - 10f);
			}
		}
		GUILayout.EndScrollView();
	}

	private static void Toggle(ConfigEntry<bool> entry, string label, string description)
	{
		bool flag = GUILayout.Toggle(entry.Value, " " + label, _toggle);
		if (flag != entry.Value)
		{
			entry.Value = flag;
		}
		if (!string.IsNullOrEmpty(description))
		{
			GUILayout.Label("      " + description, _desc);
		}
	}

	private static void NumberField(object key, string current, Action<string> apply)
	{
		string text = "AllInOne.Number." + key.GetHashCode();
		bool flag = GUI.GetNameOfFocusedControl() == text;
		if (!flag || !NumberEdits.TryGetValue(key, out var value))
		{
			value = current;
		}
		GUI.SetNextControlName(text);
		string text2 = GUILayout.TextField(value, 8, _textField, GUILayout.Width(74f));
		if (text2 != value)
		{
			NumberEdits[key] = text2;
			apply(text2);
		}
		else if (!flag)
		{
			NumberEdits.Remove(key);
		}
	}

	private static void Slider(ConfigEntry<float> entry, string label, float min, float max, int decimals = 0)
	{
		GUILayout.BeginHorizontal();
		GUILayout.Label("  " + label, _label, GUILayout.Width(170f));
		float num = GUILayout.HorizontalSlider(entry.Value, min, max);
		float num2 = Mathf.Pow(10f, decimals);
		num = Mathf.Round(num * num2) / num2;
		if (!Mathf.Approximately(num, entry.Value))
		{
			entry.Value = num;
			NumberEdits.Remove(entry);
		}
		NumberField(entry, entry.Value.ToString("F" + decimals), delegate(string text)
		{
			if (float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var result))
			{
				entry.Value = Mathf.Clamp(result, min, max);
			}
		});
		GUILayout.EndHorizontal();
	}

	private static void Slider(ConfigEntry<int> entry, string label, int min, int max)
	{
		GUILayout.BeginHorizontal();
		GUILayout.Label("  " + label, _label, GUILayout.Width(170f));
		int num = Mathf.RoundToInt(GUILayout.HorizontalSlider(entry.Value, min, max));
		if (num != entry.Value)
		{
			entry.Value = num;
			NumberEdits.Remove(entry);
		}
		NumberField(entry, entry.Value.ToString(), delegate(string text)
		{
			if (int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result))
			{
				entry.Value = Mathf.Clamp(result, min, max);
			}
		});
		GUILayout.EndHorizontal();
	}

	private static void KeyRow(ConfigEntry<KeyboardShortcut> entry, string label, bool clearable = false)
	{
		GUILayout.BeginHorizontal();
		GUILayout.Label("  " + label, _label, GUILayout.Width(170f));
		bool flag = _capturing == entry;
		if (GUILayout.Button(flag ? Loc.T("press_key", "Press a key...") : ((entry.Value.MainKey == KeyCode.None) ? "-" : entry.Value.MainKey.ToString()), _button, GUILayout.Width(150f)))
		{
			_capturing = (flag ? null : entry);
		}
		if (clearable && GUILayout.Button("X", _button, GUILayout.Width(28f)))
		{
			entry.Value = KeyboardShortcut.Empty;
			if (flag)
			{
				_capturing = null;
			}
		}
		GUILayout.EndHorizontal();
	}
}
