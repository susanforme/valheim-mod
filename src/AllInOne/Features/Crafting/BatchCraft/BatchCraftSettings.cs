// Adapted from Azumatt AAA_Crafting 2.1.12. See Modules.md for provenance.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using AzuAntiArthriticCrafting.Compatibility;
using AzuAntiArthriticCrafting.Compatibility.AzuCraftyBoxes;
using AzuAntiArthriticCrafting.Patches;
using AzuAntiArthriticCrafting.Utilities;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using BepInEx.Logging;
using UnityEngine;

namespace AzuAntiArthriticCrafting
{
	internal static class BatchCraftSettings
	{
		public enum Toggle
		{
			On = 1,
			Off = 0
		}

		public enum GridSize
		{
			Default,
			Medium,
			Large
		}

		private static bool externalContainers;
		internal static bool CfcLoaded => externalContainers || AllInOne.CraftFromContainers.Enabled;

		internal static AssetBundle? Asset;

		internal static AssetBundle? ShaderAssetBundle;

		internal static Shader? overlayShader;

		internal static ManualLogSource Log => AllInOne.AllInOnePlugin.Log;

		public static BaseUnityPlugin RandyInstance;

		public static ConfigEntry<Toggle> ResetCraftingValueOnRecChange;

		public static ConfigEntry<Toggle> VanillaLike;

		public static ConfigEntry<GridSize> GridSizeOption;

		public static ConfigEntry<Toggle> Paginator;

		public static ConfigEntry<Toggle> FavoritingSystem;

		public static ConfigEntry<int> IncrementalAmount;

		public static ConfigEntry<Toggle> ShowMaxCraftAmountToggle;

		public static ConfigEntry<Toggle> configNoCostLimitRecipesToStation;

		public static ConfigEntry<Toggle> configNoCostRespectStationLevel;

		public static ConfigEntry<Toggle> OverrideCraftingDuration;

		public static ConfigEntry<float> CraftingDuration;

		public static ConfigEntry<Color> InputTextColor;

		public static ConfigEntry<KeyboardShortcut> MinusKeybind;

		public static ConfigEntry<KeyboardShortcut> ToggleUIKeyBind;

		public static ConfigEntry<KeyboardShortcut> MaxCraftModifier;

		public static ConfigEntry<KeyboardShortcut> IncrementalModifier;

		public static ConfigEntry<KeyboardShortcut> FavoriteToggle;

		public static (Vector2 CellSize, Vector2 Spacing, int Columns, int PerPage, int IconSize, int FilterBtnSize) GetGridPreset(GridSize size)
		{
			return size switch
			{
				GridSize.Medium => (CellSize: new Vector2(65f, 62f), Spacing: new Vector2(5f, 5f), Columns: 4, PerPage: 24, IconSize: 55, FilterBtnSize: 35),
				GridSize.Large => (CellSize: new Vector2(88f, 76f), Spacing: new Vector2(5f, 5f), Columns: 3, PerPage: 15, IconSize: 65, FilterBtnSize: 35),
				_ => (CellSize: new Vector2(51f, 51f), Spacing: new Vector2(5f, 7f), Columns: 5, PerPage: 35, IconSize: 43, FilterBtnSize: 35),
			};
		}

		internal static void Bind()
		{
			VanillaLike = AllInOne.Settings.Module("BatchCraft - 1 - General", "Vanilla-Like", Toggle.Off, Loc.T("BatchCraftSettings.Batch_crafting_and_recipes"), Loc.T("BatchCraftSettings.Vanilla_Like"), Loc.T("config.BatchCraftSettings.Vanilla_Like.help"), local: true);
			GridSizeOption = AllInOne.Settings.Module("BatchCraft - 1 - General", "Grid Size", GridSize.Default, Loc.T("BatchCraftSettings.Batch_crafting_and_recipes"), Loc.T("BatchCraftSettings.Grid_Size"), Loc.T("config.BatchCraftSettings.Grid_Size.help"), local: true);
			VanillaLike.SettingChanged += delegate
			{
				AzuAntiArthriticCrafting.Utilities.Utilities.SetGrid();
			};
			GridSizeOption.SettingChanged += delegate
			{
				AzuAntiArthriticCrafting.Utilities.Utilities.SetGrid();
				if ((bool)InventoryGui.instance)
				{
					InventoryGui.instance.UpdateCraftingPanel(false);
				}
			};
			ResetCraftingValueOnRecChange = AllInOne.Settings.Module("BatchCraft - 1 - Crafting Tweaks", "Reset Crafting Value", Toggle.On, Loc.T("BatchCraftSettings.Batch_crafting_and_recipes"), Loc.T("BatchCraftSettings.Reset_Crafting_Value"), Loc.T("config.BatchCraftSettings.Reset_Crafting_Value.help"), local: false);
			Paginator = AllInOne.Settings.Module("BatchCraft - 1 - Crafting Tweaks", "Paginator", Toggle.On, Loc.T("BatchCraftSettings.Batch_crafting_and_recipes"), Loc.T("BatchCraftSettings.Paginator"), Loc.T("config.BatchCraftSettings.Paginator.help"), local: true);
			Paginator.SettingChanged += delegate
			{
				if (!InventoryGui.instance) return;
				if (!PaginatorPatches.CraftingWindowPaginator)
					AzuAntiArthriticCrafting.Utilities.Utilities.CreatePaginator(InventoryGui.instance);
				if (PaginatorPatches.CraftingWindowPaginator)
					PaginatorPatches.CraftingWindowPaginator.SetActive(Paginator.IsOn());
				if (Paginator.IsOff() && PaginatorPatches.CraftingWindowInputField)
					PaginatorPatches.CraftingWindowInputField.SetTextWithoutNotify(string.Empty);
				AzuAntiArthriticCrafting.Utilities.Utilities.OnFilterChanged();
			};
			FavoritingSystem = AllInOne.Settings.Module("BatchCraft - 1 - Crafting Tweaks", "Favorting System", Toggle.On, Loc.T("BatchCraftSettings.Batch_crafting_and_recipes"), Loc.T("BatchCraftSettings.Favorting_System"), Loc.T("config.BatchCraftSettings.Favorting_System.help"), local: true);
			IncrementalAmount = AllInOne.Settings.Module("BatchCraft - 1 - Crafting Tweaks", "Incremental Amount", 10, Loc.T("BatchCraftSettings.Batch_crafting_and_recipes"), Loc.T("BatchCraftSettings.Incremental_Amount"), Loc.T("config.BatchCraftSettings.Incremental_Amount.help"), local: true, range: new AcceptableValueRange<int>(1, 100));
			ShowMaxCraftAmountToggle = AllInOne.Settings.Module("BatchCraft - 1 - Crafting Tweaks", "Show Max Craft Amount", Toggle.On, Loc.T("BatchCraftSettings.Batch_crafting_and_recipes"), Loc.T("BatchCraftSettings.Show_Max_Craft_Amount"), Loc.T("config.BatchCraftSettings.Show_Max_Craft_Amount.help"), local: true);
			configNoCostLimitRecipesToStation = AllInOne.Settings.Module("BatchCraft - 1 - Crafting Tweaks", "Limit recipes to station with nocost mode", Toggle.Off, Loc.T("BatchCraftSettings.Batch_crafting_and_recipes"), Loc.T("BatchCraftSettings.Limit_recipes_to_station_with_nocost_mode"), Loc.T("config.BatchCraftSettings.Limit_recipes_to_station_with_nocost_mode.help"), local: false);
			configNoCostRespectStationLevel = AllInOne.Settings.Module("BatchCraft - 1 - Crafting Tweaks", "Respect station level with nocost mode", Toggle.Off, Loc.T("BatchCraftSettings.Batch_crafting_and_recipes"), Loc.T("BatchCraftSettings.Respect_station_level_with_nocost_mode"), Loc.T("config.BatchCraftSettings.Respect_station_level_with_nocost_mode.help"), local: false);
			OverrideCraftingDuration = AllInOne.Settings.Module("BatchCraft - 2 - Game", "Override Crafting Speed", Toggle.Off, Loc.T("BatchCraftSettings.Crafting_time"), Loc.T("BatchCraftSettings.Override_Crafting_Speed"), Loc.T("config.BatchCraftSettings.Override_Crafting_Speed.help"), local: false);
			CraftingDuration = AllInOne.Settings.Module("BatchCraft - 2 - Game", "Crafting Speed", 2f, Loc.T("BatchCraftSettings.Crafting_time"), Loc.T("BatchCraftSettings.Crafting_Speed"), Loc.T("config.BatchCraftSettings.Crafting_Speed.help"), local: false, range: new AcceptableValueRange<float>(0f, 3600f));
			InputTextColor = AllInOne.Settings.Module("BatchCraft - 3 - Input Tweaks", "Input Text Color", new Color(1f, 61f / 85f, 49f / 136f, 1f), Loc.T("BatchCraftSettings.Batch_crafting_and_recipes"), Loc.T("BatchCraftSettings.Input_Text_Color"), Loc.T("config.BatchCraftSettings.Input_Text_Color.help"), local: true);
			InputTextColor.SettingChanged += delegate
			{
				if (!(InventoryGui.instance == null) && !(AAACraft.inputAmount == null))
				{
					AAACraft.inputAmount.textComponent.color = InputTextColor.Value;
				}
			};
			MinusKeybind = AllInOne.Settings.Module("BatchCraft - 4 - Keys", "Show Minus Button", new KeyboardShortcut(KeyCode.LeftControl), Loc.T("BatchCraftSettings.Crafting_and_tracking_shortcuts"), Loc.T("BatchCraftSettings.Show_Minus_Button"), Loc.T("config.BatchCraftSettings.Show_Minus_Button.help"), local: true);
			ToggleUIKeyBind = AllInOne.Settings.Module("BatchCraft - 4 - Keys", "Toggle RecipeUI", new KeyboardShortcut(KeyCode.PageUp, KeyCode.LeftShift), Loc.T("BatchCraftSettings.Crafting_and_tracking_shortcuts"), Loc.T("BatchCraftSettings.Toggle_Recipe_UI"), Loc.T("config.BatchCraftSettings.Toggle_RecipeUI.help"), local: true);
			MaxCraftModifier = AllInOne.Settings.Module("BatchCraft - 4 - Keys", "Max Craft Modifier", new KeyboardShortcut(KeyCode.LeftControl), Loc.T("BatchCraftSettings.Crafting_and_tracking_shortcuts"), Loc.T("BatchCraftSettings.Max_Craft_Modifier"), Loc.T("config.BatchCraftSettings.Max_Craft_Modifier.help"), local: true);
			IncrementalModifier = AllInOne.Settings.Module("BatchCraft - 4 - Keys", "Incremental Modifier", new KeyboardShortcut(KeyCode.LeftShift), Loc.T("BatchCraftSettings.Crafting_and_tracking_shortcuts"), Loc.T("BatchCraftSettings.Incremental_Modifier"), Loc.T("config.BatchCraftSettings.Incremental_Modifier.help"), local: true);
			FavoriteToggle = AllInOne.Settings.Module("BatchCraft - 4 - Keys", "Favorite Toggle", new KeyboardShortcut(KeyCode.F), Loc.T("BatchCraftSettings.Crafting_and_tracking_shortcuts"), Loc.T("BatchCraftSettings.Favorite_Toggle"), Loc.T("config.BatchCraftSettings.Favorite_Toggle.help"), local: true);
		}

		private static AssetBundle? GetAssetBundleFromResources(string filename)
		{
			try
			{
				Assembly executingAssembly = Assembly.GetExecutingAssembly();
				string[] manifestResourceNames = executingAssembly.GetManifestResourceNames();
				string text = manifestResourceNames.SingleOrDefault((string str) => str.EndsWith(filename, StringComparison.OrdinalIgnoreCase));
				if (text == null)
				{
					Log.LogError("Resource '" + filename + "' not found in embedded resources.");
					throw new InvalidOperationException("Resource '" + filename + "' not found.");
				}
				using Stream stream = executingAssembly.GetManifestResourceStream(text);
				if (stream != null)
				{
					return AssetBundle.LoadFromStream(stream);
				}
				Log.LogError("Failed to load asset bundle stream for resource: " + text);
				throw new InvalidOperationException("Failed to load asset bundle stream for resource: " + text);
			}
			catch (Exception ex)
			{
				Log.LogError("Error loading AssetBundle '" + filename + "': " + ex.Message);
				throw;
			}
		}

		private static byte[] ReadEmbeddedFileBytes(string name)
		{
			try
			{
				using MemoryStream memoryStream = new MemoryStream();
				string text = Assembly.GetExecutingAssembly().GetName().Name + "." + name;
				using Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(text);
				if (stream == null)
				{
					Log.LogError("Embedded file '" + name + "' not found.");
					throw new InvalidOperationException("Embedded file '" + name + "' not found.");
				}
				stream.CopyTo(memoryStream);
				return memoryStream.ToArray();
			}
			catch (Exception ex)
			{
				Log.LogError("Error reading embedded file '" + name + "': " + ex.Message);
				throw;
			}
		}

		internal static Sprite loadSprite(string name, bool isEmbed = false)
		{
			Texture2D texture2D = loadTexture(name, isEmbed);
			if (!(texture2D != null))
			{
				return null;
			}
			return Sprite.Create(texture2D, new Rect(0f, 0f, texture2D.width, texture2D.height), Vector2.zero);
		}

		internal static Texture2D loadTexture(string name, bool isEmbed = false)
		{
			Texture2D texture2D = new Texture2D(0, 0);
			if (isEmbed)
			{
				AllInOne.UiImages.LoadImage(texture2D, ReadEmbeddedFileBytes("assets." + name));
			}
			else
			{
				string directoryName = Path.GetDirectoryName(Paths.ConfigPath);
				if (directoryName == null)
				{
					return texture2D;
				}
				List<string> list = Directory.GetFiles(directoryName, "AAA_favorite.png", SearchOption.AllDirectories).OrderBy(Path.GetFileName).ToList();
				try
				{
					byte[] data = File.ReadAllBytes(list.Find((string x) => x.Contains(name)));
					AllInOne.UiImages.LoadImage(texture2D, data);
				}
				catch (Exception arg)
				{
					Log.LogWarning($"The file {name} couldn't be found in the directory path {directoryName}. Please make sure you are naming the file AAA_favorite.png and it is located somewhere in the BepInEx/config folder.\n{arg}");
					texture2D = null;
				}
			}
			return texture2D;
		}

		internal static void LoadAssets()
		{
			Asset = GetAssetBundleFromResources("paginator");
			ShaderAssetBundle = GetAssetBundleFromResources("aaa_shader");
			if (ShaderAssetBundle != null)
			{
				overlayShader = ShaderAssetBundle?.LoadAsset<Shader>("OverlayWithHole");
				if (overlayShader != null)
				{
					ShaderAssetBundle.Unload(unloadAllLoadedObjects: false);
				}
				else
				{
					Log.LogError("Failed to load overlay shader");
				}
			}
		}

		internal static void Start()
		{
			AssetLoadTracker.MapPrefabsToBundles();
			AssetLoadTracker.MapBundlesToAssemblies();
			if (JewelcraftingBridge.IsLoaded())
			{
				JewelcraftingBridge.Register();
			}
			Chainloader.PluginInfos.TryGetValue("Azumatt.AzuCraftyBoxes", out var value);
			Chainloader.PluginInfos.TryGetValue("aedenthorn.CraftFromContainers", out var value2);
			Chainloader.PluginInfos.TryGetValue("com.odinplusqol.mod", out var value3);
			Chainloader.PluginInfos.TryGetValue("kwilson.TillValhalla", out var value4);
			Chainloader.PluginInfos.TryGetValue("randyknapp.mods.improvedbuildhud", out var value5);
			Chainloader.PluginInfos.TryGetValue("shudnal.MyLittleUI", out var value6);
			Chainloader.PluginInfos.TryGetValue("ZenDragon.ZenUI", out var value7);
			if (value != null && (bool)value.Instance)
			{
				externalContainers = true;
				AzuCraftyBoxes.Init(value);
			}
			if (value3 != null && (bool)value3.Instance)
			{
				externalContainers = true;
			}
			if (value2 != null && (bool)value2.Instance)
			{
				externalContainers = true;
			}
			if (value4 != null && (bool)value4.Instance)
			{
				externalContainers = true;
			}
			if (value5 != null && (bool)value5.Instance)
			{
				RandyInstance = value5.Instance;
			}
			// Prevent the other local UI providers from also creating a search bar or multicraft buttons.
			if (value6 != null && (bool)value6.Instance)
			{
				if (value6.Instance.Config.TryGetEntry("Item - Available resources amount", "Multicraft", out ConfigEntry<bool> entry) && entry.Value)
				{
					entry.Value = false;
				}
				if (value6.Instance.Config.TryGetEntry("Item - Crafting - Filter", "Enabled", out ConfigEntry<bool> entry2) && entry2.Value)
				{
					entry2.Value = false;
				}
				value6.Instance.Config.Save();
			}
			if (value7 != null && value7.Instance != null)
			{
				foreach (var entry in value7.Instance.Config.Where(entry => entry.Key.Section == "Crafting Panel").ToList())
				{
					if (entry.Value.BoxedValue is true)
						entry.Value.BoxedValue = false;
				}
				value7.Instance.Config.Save();
			}
		}
	}
	public static class KeyboardExtensions
	{
		public static bool IsKeyDown(this KeyboardShortcut shortcut)
		{
			if (shortcut.MainKey != KeyCode.None && Input.GetKeyDown(shortcut.MainKey))
			{
				return shortcut.Modifiers.All(Input.GetKey);
			}
			return false;
		}

		public static bool IsKeyHeld(this KeyboardShortcut shortcut)
		{
			if (shortcut.MainKey != KeyCode.None && Input.GetKey(shortcut.MainKey))
			{
				return shortcut.Modifiers.All(Input.GetKey);
			}
			return false;
		}
	}
	internal static class ToggleExtensions
	{
		public static bool IsOn(this ConfigEntry<BatchCraftSettings.Toggle> toggle)
		{
			return toggle.Value == BatchCraftSettings.Toggle.On;
		}

		public static bool IsOff(this ConfigEntry<BatchCraftSettings.Toggle> toggle)
		{
			return toggle.Value == BatchCraftSettings.Toggle.Off;
		}
	}
}
