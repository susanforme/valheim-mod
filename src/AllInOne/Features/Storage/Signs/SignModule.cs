// ZenDragon ZenSign 1.9.6 / ZenUseItem 1.2.0, integrated without Zen.ModLib.
using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;
using UnityEngine;

namespace AllInOne.Signs;

internal static class SignModule
{
	private const string General = "Signs - General", Controls = "Signs - Input", Quick = "UseItem - General";
	private static readonly string Group = Loc.T("SignModule.Smart_signs"), InputGroup = Loc.T("SignModule.Find_items"), QuickGroup = Loc.T("SignModule.Quick_item_use");
	private static ConfigEntry<bool> enabled, quick, stackable;
	internal static ConfigEntry<bool> Search, Icons, NoTags, Focus, HideNumbers;
	internal static ConfigEntry<float> Radius, Fuel, Duration;
	internal static ConfigEntry<KeyCode> SearchKey, Invert, Hotbar;
	internal static ConfigEntry<KeyboardShortcut> UseKey;
	internal static ConfigEntry<Color> TextColor;
	private static ConfigEntry<string> costs, station;
	private static readonly HashSet<string> Ignored = new(StringComparer.OrdinalIgnoreCase);
	internal static readonly HashSet<string> Excluded = new(StringComparer.OrdinalIgnoreCase);
	internal static readonly Dictionary<string, HashSet<string>> Piles = new(StringComparer.OrdinalIgnoreCase);
	private static ZNet session;
	private static Piece sign;
	private static Piece.Requirement[] originalCosts;
	private static CraftingStation originalStation;
	private static bool recipeChanged;
	internal static bool Active => enabled?.Value == true && Settings.Ready && ZNet.instance;
	internal static bool QuickUse => quick?.Value == true && Settings.Ready && ZNet.instance;

	internal static void Initialize()
	{
		LegacySettings.Import();
		enabled = Settings.Module(General, "Enabled", true, Group, Loc.T("SignModule.Enabled"), Loc.T("config.SignModule.Enabled.help"));
		Radius = Settings.Module(General, "Sign Search Radius", 20f, Group, Loc.T("SignModule.Sign_Search_Radius"), Loc.T("config.SignModule.Sign_Search_Radius.help"), range: new AcceptableValueRange<float>(1, 50));
		TextColor = Settings.Module(General, "Sign Text Color", new Color(224/255f, 231/255f, 218/255f), Group, Loc.T("SignModule.Sign_Text_Color"), Loc.T("config.SignModule.Sign_Text_Color.help"), local: true);
		Icons = Settings.Module(General, "Show Icons", true, Group, Loc.T("SignModule.Show_Icons"), Loc.T("config.SignModule.Show_Icons.help"), local: true);
		stackable = Settings.Module(General, "Stackable Items Only", false, Group, Loc.T("SignModule.Stackable_Items_Only"), Loc.T("config.SignModule.Stackable_Items_Only.help"));
		var items = Settings.Module(General, "Ignored Items", "", Group, Loc.T("SignModule.Ignored_Items"), Loc.T("config.SignModule.Ignored_Items.help"));
		var pieces = Settings.Module(General, "Ignored Pieces", "", Group, Loc.T("SignModule.Ignored_Pieces"), Loc.T("config.SignModule.Ignored_Pieces.help"));
		var piles = Settings.Module(General, "Static Resource Pieces", "piece_chest_treasure:Coins:Ruby:SilverNecklace", Group, Loc.T("SignModule.Static_Resource_Pieces"), Loc.T("config.SignModule.Static_Resource_Pieces.help"));
		void Refresh(object sender, EventArgs args)
		{
			Ignored.Clear();
			Excluded.Clear();
			Piles.Clear();
			foreach (var name in Names(items.Value)) Ignored.Add(name);
			foreach (var name in Names(pieces.Value)) Excluded.Add(name);
			foreach (var spec in Names(piles.Value))
			{
				var parts = spec.Split(':');
				Piles[parts[0]] = new HashSet<string>(parts.Skip(1).Select(v => v.Trim()), StringComparer.OrdinalIgnoreCase);
			}
		}
		items.SettingChanged += Refresh;
		pieces.SettingChanged += Refresh;
		piles.SettingChanged += Refresh;
		Refresh(null, null);
		NoTags = Settings.Module(Controls, "No Rich Text Tags", true, Group, Loc.T("SignModule.No_Rich_Text_Tags"), Loc.T("config.SignModule.No_Rich_Text_Tags.help"));
		costs = Settings.Module("Signs - Crafting", "Crafting Requirements", "Wood:2, Coal:1", Group, Loc.T("SignModule.Crafting_Requirements"), Loc.T("config.SignModule.Crafting_Requirements.help"));
		station = Settings.Module("Signs - Crafting", "Crafting Station", "None", Group, Loc.T("Rules.Crafting_Station"), Loc.T("config.SignModule.Crafting_Station.help"));
		costs.SettingChanged += (_, _) => recipeChanged = true;
		station.SettingChanged += (_, _) => recipeChanged = true;
		Duration = Settings.Module(General, "Highlight Duration", 10f, InputGroup, Loc.T("SignModule.Highlight_Duration"), Loc.T("config.SignModule.Highlight_Duration.help"), local: true, range: new AcceptableValueRange<float>(0, 60));
		Fuel = Settings.Module("Signs - Fuel", "Fuel Search Range", 25f, InputGroup, Loc.T("SignModule.Fuel_Search_Range"), Loc.T("config.SignModule.Fuel_Search_Range.help"), range: new AcceptableValueRange<float>(0, 50));
		Search = Settings.Module(Controls, "Inventory Search", true, InputGroup, Loc.T("SignModule.Input_Inventory_Search"), Loc.T("config.SignModule.Inventory_Search.help"), local: true);
		SearchKey = Settings.Module(Controls, "Inventory Search Key", KeyCode.Mouse2, InputGroup, Loc.T("SignModule.Inventory_Search_Key"), Loc.T("config.SignModule.Inventory_Search_Key.help"), local: true);
		Invert = Settings.Module(Controls, "Focus Camera Toggle", KeyCode.LeftShift, InputGroup, Loc.T("SignModule.Search_Result_Focus_Camera_Toggle"), Loc.T("config.SignModule.Focus_Camera_Toggle.help"), local: true);
		Focus = Settings.Module(Controls, "Focus Camera", true, InputGroup, Loc.T("SignModule.Search_Result_Focus_Camera_Default"), Loc.T("config.SignModule.Focus_Camera.help"), local: true);
		quick = Settings.Module(Quick, "Enabled", true, QuickGroup, Loc.T("SignModule.Enabled_2"), Loc.T("SignModule.Use_items_directly_on_the_target_without"));
		UseKey = Settings.Module(Quick, "Inventory - Use Item", new KeyboardShortcut(KeyCode.Mouse0, KeyCode.LeftControl), QuickGroup, Loc.T("SignModule.Inventory_Use_Item"), Loc.T("config.SignModule.Inventory_Use_Item.help"), local: true);
		Hotbar = Settings.Module(Quick, "Hotbar - Modifier Key", KeyCode.LeftShift, QuickGroup, Loc.T("SignModule.Hotbar_Modifier_Key"), Loc.T("config.SignModule.Hotbar_Modifier_Key.help"), local: true);
		HideNumbers = Settings.Module(Quick, "Hotbar - Hide Numbers", true, QuickGroup, Loc.T("SignModule.Hotbar_Hide_Numbers"), Loc.T("config.SignModule.Hotbar_Hide_Numbers.help"), local: true);
		if (!Settings.Dedicated) Settings.File.SettingChanged += OnSettingChanged;
	}

	private static void OnSettingChanged(object sender, SettingChangedEventArgs args)
	{
		if (ConfigSchema.InGroup(args.ChangedSetting.Definition.Section, ConfigSchema.Signs))
			SignDisplay.RulesChanged();
	}

	private static IEnumerable<string> Names(string value) => value.Split(',').Select(v => v.Trim()).Where(v => v.Length > 0);
	internal static bool Allowed(ItemDrop item) => item && !Ignored.Contains(Utils.GetPrefabName(item.gameObject)) &&
		(!stackable.Value || item.m_itemData.m_shared.m_maxStackSize > 1);

	internal static void Tick()
	{
		var net = ZNet.instance;
		if (!ReferenceEquals(net, session))
		{
			Shutdown();
			session = net;
		}
		if (!net) return;
		SignAuthority.Tick(net);
		if (!Active || !ObjectDB.instance || !ZNetScene.instance) RestoreRecipe();
		else if (!sign || recipeChanged) ApplyRecipe();
		if (Settings.Dedicated) return;
		SignDisplay.Tick();
		TargetInput.Tick();
	}

	internal static void Shutdown()
	{
		RestoreRecipe();
		SignAuthority.Clear();
		if (!Settings.Dedicated)
		{
			SignDisplay.Clear();
			TargetInput.Clear();
		}
		session = null;
	}

	private static void RestoreRecipe()
	{
		if (sign)
		{
			sign.m_resources = originalCosts;
			sign.m_craftingStation = originalStation;
		}
		sign = null;
		originalCosts = null;
		originalStation = null;
	}

	private static void ApplyRecipe()
	{
		RestoreRecipe();
		var scene = ZNetScene.instance;
		var prefab = scene.GetPrefab("sign");
		if (!prefab || !prefab.TryGetComponent(out sign) || !ObjectDB.instance.GetItemPrefab("Wood")) { sign = null; return; }
		originalCosts = sign.m_resources;
		originalStation = sign.m_craftingStation;
		recipeChanged = false;
		var result = new List<Piece.Requirement>();
		foreach (var spec in Names(costs.Value))
		{
			var pair = spec.Split(':');
			var resource = ObjectDB.instance.GetItemPrefab(pair[0].Trim())?.GetComponent<ItemDrop>();
			if (pair.Length != 2 || !resource || !int.TryParse(pair[1], out var amount) || amount < 1 || amount > 9999)
			{
				AllInOnePlugin.Log.LogWarning(Loc.T("SignModule.Invalid_sign_costs_Keeping_original_recipe", spec));
				return;
			}
			result.Add(new Piece.Requirement { m_resItem = resource, m_amount = amount, m_recover = true });
		}
		var key = station.Value.Trim();
		var table = key == "None" ? null : scene.GetPrefab(key)?.GetComponent<CraftingStation>();
		if (result.Count == 0 || key != "None" && !table)
		{
			AllInOnePlugin.Log.LogWarning(Loc.T("SignModule.Invalid_sign_station_or_materials_Keeping_original"));
			return;
		}
		sign.m_resources = result.ToArray();
		sign.m_craftingStation = table;
	}
}
