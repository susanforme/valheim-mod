using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using HarmonyLib;
using Jotunn;
using Jotunn.Managers;
using Jotunn.Utils;
using AllInOne;
using AllInOne.Encyclopedia;
using Newtonsoft.Json;
using UnityEngine;
using VNEI.Logic;
using VNEI.Logic.Compatibility;
using VNEI.Patches;
using VNEI.UI;

namespace VNEI;

public sealed class Plugin
{
	public enum InputButtonWrapper
	{
		[AllInOne.LocalizedDescription("InputButtonWrapper.Left")] Left = 0,
		[AllInOne.LocalizedDescription("InputButtonWrapper.Right")] Right = 1,
		[AllInOne.LocalizedDescription("InputButtonWrapper.Middle")] Middle = 2,
		[AllInOne.LocalizedDescription("InputButtonWrapper.None")] None = -1
	}

	public const string ModName = "VNEI";

	public const string ModGuid = "com.maxsch.valheim.vnei";

	public const string ModVersion = "0.17.6";

	public static ConfigEntry<bool> useBlacklist;

	public static ConfigEntry<bool> invertScroll;

	public static ConfigEntry<bool> normalizeScroll;

	public static ConfigEntry<bool> attachToCrafting;

	public static ConfigEntry<bool> hideUIAtStartup;

	public static ConfigEntry<int> rowCount;

	public static ConfigEntry<int> columnCount;

	public static ConfigEntry<int> transparency;

	public static ConfigEntry<KeyboardShortcut> openHotkey;

	public static ConfigEntry<KeyboardShortcut> viewRecipeHotkey;

	public static ConfigEntry<InputButtonWrapper> itemCheatHotkey;

	public static ConfigEntry<InputButtonWrapper> removeRecentHotkey;

	public static ConfigEntry<KeyboardShortcut> goForwardHotkey;

	public static ConfigEntry<KeyboardShortcut> goBackHotkey;

	private static ConfigEntry<bool> showOnlyKnown;

	private static ConfigEntry<bool> forceShowOnlyKnown;

	public static ConfigEntry<bool> showRecentItems;

	public static ConfigEntry<string> tabName;

	public static ConfigEntry<bool> cheating;

	public static ConfigEntry<bool> cheatCreatures;

	public static bool isUiOpen = true;

	public Sprite noIconSprite;

	public Sprite starSprite;

	public Sprite noStarSprite;

	public Sprite inventoryIcon;

	public GameObject vneiUI;

	public GameObject displayItemTemplate;

	public GameObject craftingStationTemplate;

	public Item allStations;

	public Item handStation;

	public Item noStation;

	private static readonly Regex RichTagRegex = new Regex("<[^>]*>");

	private readonly Harmony harmony = new Harmony(AllInOnePlugin.PluginGuid + ".Encyclopedia");

	public static Plugin Instance { get; } = new Plugin();

	public static AssetBundle AssetBundle { get; private set; }

	private static HashSet<string> ItemBlacklist { get; set; } = new HashSet<string>();

	public static bool ShowOnlyKnown => showOnlyKnown.Value || forceShowOnlyKnown.Value;

	public static VneiHandler AugaHandler => MainVneiHandlerAuga.Instance;

	public static event Action OnOpenHotkey;

	internal static ConfigEntry<bool> Enabled;
	internal static ConfigEntry<string> ExtraBlacklist;
	internal static bool Active => EncyclopediaModule.Active;

	internal static void Bind()
	{
		Log.Init(AllInOnePlugin.Log);
		const string section = "Encyclopedia";
		string group = Loc.T("Plugin.Item_encyclopedia");
		Enabled = AllInOne.Settings.Module(section, "Enabled", false, group, Loc.T("Plugin.Enabled"),
			Loc.T("config.Plugin.Enabled.help"), local: true);
		useBlacklist = AllInOne.Settings.Module(section, "Use Item Blacklist", true, group, Loc.T("Plugin.UseItemBlacklist"),
			Loc.T("config.Plugin.Use_Item_Blacklist.help"));
		showOnlyKnown = AllInOne.Settings.Module(section, "Show Only Known", false, group, Loc.T("Plugin.Show_Only_Known"),
			Loc.T("config.Plugin.Show_Only_Known.help"), local: true);
		forceShowOnlyKnown = AllInOne.Settings.Module(section, "Force Show Only Known", false, group, Loc.T("Plugin.Force_Show_Only_Known"),
			Loc.T("config.Plugin.Force_Show_Only_Known.help"));
		showRecentItems = AllInOne.Settings.Module(section, "Show Recent Items", true, group, Loc.T("Plugin.ShowRecentItems"),
			Loc.T("config.Plugin.Show_Recent_Items.help"), local: true);
		invertScroll = AllInOne.Settings.Module(section, "Invert Scroll", false, group, Loc.T("Plugin.InvertScroll"),
			Loc.T("config.Plugin.Invert_Scroll.help"), local: true);
		normalizeScroll = AllInOne.Settings.Module(section, "Normalize Scroll", true, group, Loc.T("Plugin.Normalize_Scroll"),
			Loc.T("config.Plugin.Normalize_Scroll.help"), local: true);
		openHotkey = AllInOne.Settings.Module(section, "Open UI Hotkey", new KeyboardShortcut(KeyCode.H, KeyCode.LeftAlt), group, Loc.T("Plugin.Open_UI_Hotkey"),
			Loc.T("config.Plugin.Open_UI_Hotkey.help"), local: true);
		viewRecipeHotkey = AllInOne.Settings.Module(section, "View Recipe Hotkey", new KeyboardShortcut(KeyCode.R), group, Loc.T("Plugin.View_Recipe_Hotkey"),
			Loc.T("config.Plugin.View_Recipe_Hotkey.help"), local: true);
		itemCheatHotkey = AllInOne.Settings.Module(section, "Item Cheat Mouse Button", InputButtonWrapper.Right, group, Loc.T("Plugin.Item_Cheat_Mouse_Button"),
			Loc.T("config.Plugin.Item_Cheat_Mouse_Button.help"), local: true);
		removeRecentHotkey = AllInOne.Settings.Module(section, "Remove Recent Item Mouse Button", InputButtonWrapper.Middle, group, Loc.T("Plugin.Remove_Recent_Item_Mouse_Button"),
			Loc.T("config.Plugin.Remove_Recent_Item_Mouse_Button.help"), local: true);
		goForwardHotkey = AllInOne.Settings.Module(section, "Go Forward Hotkey", new KeyboardShortcut(KeyCode.RightArrow), group, Loc.T("Plugin.Go_Forward_Hotkey"),
			Loc.T("config.Plugin.Go_Forward_Hotkey.help"), local: true);
		goBackHotkey = AllInOne.Settings.Module(section, "Go Back Hotkey", new KeyboardShortcut(KeyCode.LeftArrow), group, Loc.T("Plugin.Go_Back_Hotkey"),
			Loc.T("config.Plugin.Go_Back_Hotkey.help"), local: true);
		columnCount = AllInOne.Settings.Module(section, "Items Horizontal", 12, group, Loc.T("Plugin.ItemsHorizontal"),
			Loc.T("config.Plugin.Items_Horizontal.help"), local: true, range: new AcceptableValueRange<int>(1, 25));
		rowCount = AllInOne.Settings.Module(section, "Items Vertical", 6, group, Loc.T("Plugin.ItemsVertical"),
			Loc.T("config.Plugin.Items_Vertical.help"), local: true, range: new AcceptableValueRange<int>(1, 25));
		attachToCrafting = AllInOne.Settings.Module(section, "Attach To Crafting", true, group, Loc.T("Plugin.Attach_To_Crafting"),
			Loc.T("config.Plugin.Attach_To_Crafting.help"), local: true);
		hideUIAtStartup = AllInOne.Settings.Module(section, "Hide GUI At Start", false, group, Loc.T("Plugin.Hide_GUI_At_Start"),
			Loc.T("config.Plugin.Hide_GUI_At_Start.help"), local: true);
		transparency = AllInOne.Settings.Module(section, "Background Transparency", 0, group, Loc.T("Plugin.Background_Transparency"),
			Loc.T("config.Plugin.Background_Transparency.help"), local: true, range: new AcceptableValueRange<int>(0, 100));
		tabName = AllInOne.Settings.Module(section, "Tab Name", Loc.T("Plugin.VNEI"), group, Loc.T("Plugin.TabName"),
			Loc.T("config.Plugin.Tab_Name.help"), local: true);
		cheating = AllInOne.Settings.Module(section, "Enable Cheating", false, group, Loc.T("Plugin.Enable_cheats"),
			Loc.T("config.Plugin.Enable_Cheating.help"));
		cheatCreatures = AllInOne.Settings.Module(section, "Enable Spawning Creatures", false, group, Loc.T("Plugin.Enable_Spawning_Creatures"),
			Loc.T("config.Plugin.Enable_Spawning_Creatures.help"));
		ExtraBlacklist = AllInOne.Settings.Module(section, "Additional Blacklist", "", group, Loc.T("Plugin.Additional_Blacklist"),
			Loc.T("config.Plugin.Additional_Blacklist.help"));
	}

	internal static void RegisterClient()
	{
		ModQuery.Enable();
		CommandManager.Instance.AddConsoleCommand(new SelectUITest.ToggleUIConsoleCommand());
		CommandManager.Instance.AddConsoleCommand(new FileWriterControllerCSV());
		CommandManager.Instance.AddConsoleCommand(new FileWriterControllerYAML());
		CommandManager.Instance.AddConsoleCommand(new FileWriterControllerText());
		CommandManager.Instance.AddConsoleCommand(new IconExport());
	}

	private static string ReadText(string file)
	{
		using var input = typeof(Plugin).Assembly.GetManifestResourceStream("AllInOne.Encyclopedia." + file);
		using var reader = new StreamReader(input);
		return reader.ReadToEnd();
	}

	internal void LoadAssets()
	{
		if (AssetBundle) return;
		using var input = typeof(Plugin).Assembly.GetManifestResourceStream("AllInOne.Encyclopedia.vnei");
		using var data = new MemoryStream();
		input.CopyTo(data);
		AssetBundle = AssetBundle.LoadFromMemory(data.ToArray());
		noIconSprite = AssetBundle.LoadAsset<Sprite>("NoSprite.png");
		starSprite = AssetBundle.LoadAsset<Sprite>("Star.png");
		noStarSprite = AssetBundle.LoadAsset<Sprite>("NoStar.png");
		inventoryIcon = AssetBundle.LoadAsset<Sprite>("Hand.png");
		vneiUI = AssetBundle.LoadAsset<GameObject>("VNEI");
		displayItemTemplate = AssetBundle.LoadAsset<GameObject>("_Template");
		craftingStationTemplate = AssetBundle.LoadAsset<GameObject>("CraftingStationTemplate");
		ApplyMocks();
		ModCompat.Init(harmony);
		VNEI.Logic.Compatibility.PlanBuild.Init();
		EpicLootCompat.Init();
		WackysDatabaseCompat.Init();
	}

	internal static void LoadBlacklist(string file)
	{
		ItemBlacklist = new HashSet<string>(JsonConvert.DeserializeObject<List<string>>(ReadText("ItemBlacklist.json")), StringComparer.OrdinalIgnoreCase);
		foreach (var entry in (ExtraBlacklist.Value + "," + file).Split(','))
			if (!string.IsNullOrWhiteSpace(entry)) ItemBlacklist.Add(entry.Trim());
	}

	internal void Shutdown()
	{
		harmony.UnpatchSelf();
		if (AssetBundle) AssetBundle.Unload(true);
		AssetBundle = null;
	}

	internal void Update()
	{
		if (!AttachToCrafting() && openHotkey.Value.IsKeyDown())
		{
			OpenUI();
		}
		if (!viewRecipeHotkey.Value.IsKeyDown() || !UITooltip.m_current)
		{
			return;
		}
		string text = UITooltip.m_current.m_topic?.Trim() ?? "";
		string text2 = UITooltip.m_current.m_text?.Trim() ?? "";
		Item item = null;
		if (text.Length > 0)
		{
			item = Indexing.GetItem(text);
		}
		if (item == null && text2.Length > 0)
		{
			item = Indexing.GetItem(text2);
		}
		if (item == null && RichTagRegex.IsMatch(text))
		{
			string text3 = RichTagRegex.Replace(text, string.Empty).Trim();
			item = Indexing.GetItem(text3);
		}
		if (item != null && item.IsKnown && (!useBlacklist.Value || !item.isOnBlacklist))
		{
			if (attachToCrafting.Value)
			{
				GetMainUI().SetTabActive();
			}
			BaseUI baseUI = GetMainUI().GetBaseUI();
			baseUI.ShowRecipe(item, trackHistory: true);
		}
	}

	public static void OpenUI()
	{
		isUiOpen = !isUiOpen;
		Plugin.OnOpenHotkey?.Invoke();
	}

	public static bool AttachToCrafting()
	{
		return attachToCrafting.Value;
	}

	private void ApplyMocks()
	{
		vneiUI.FixReferences(recursive: true);
		displayItemTemplate.FixReferences(recursive: true);
		craftingStationTemplate.FixReferences(recursive: true);
	}

	internal static bool IsBlacklisted(string name) => useBlacklist.Value &&
		(ItemBlacklist.Contains(name) || ItemBlacklist.Contains(Indexing.CleanupName(name)));

	public static bool IsItemBlacklisted(Item item)
	{
		return ItemBlacklist.Contains(item.internalName) || ItemBlacklist.Contains(Indexing.CleanupName(item.internalName));
	}

	public static VneiHandler GetMainUI()
	{
		if (IsAugaLoaded())
		{
			return AugaHandler;
		}
		return MainVneiHandler.Instance;
	}

	public static bool IsAugaLoaded()
	{
		return Chainloader.PluginInfos.ContainsKey("randyknapp.mods.auga") && MainVneiHandlerAuga.Available;
	}
}
