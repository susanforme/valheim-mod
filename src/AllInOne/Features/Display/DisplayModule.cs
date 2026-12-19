// Adapted from shudnal My Little UI 1.2.35. See Modules.md.
using System;
using System.ComponentModel;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;
using AioSettings = AllInOne.Settings;

namespace AllInOne.Display;

public partial class DisplayModule : MonoBehaviour
{
	public enum StationHover
	{
		[AllInOne.LocalizedDescription("MyLittleUI.Vanilla")] Vanilla,
		[AllInOne.LocalizedDescription("MyLittleUI.value_Percentage")] Percentage,
		[AllInOne.LocalizedDescription("MyLittleUI.Minutes_and_seconds")] MinutesSeconds,
		[AllInOne.LocalizedDescription("MyLittleUI.Bar")] Bar
	}

	public enum ChestItemsHover
	{
		[AllInOne.LocalizedDescription("MyLittleUI.Vanilla")] Vanilla,
		[AllInOne.LocalizedDescription("MyLittleUI.value_Percentage")] Percentage,
		[AllInOne.LocalizedDescription("MyLittleUI.Used_total_slots")] ItemsMaxRoom,
		[AllInOne.LocalizedDescription("MyLittleUI.Free_slots")] FreeSlots
	}

	public enum ChestNameHover
	{
		[AllInOne.LocalizedDescription("MyLittleUI.Vanilla")] Vanilla,
		[AllInOne.LocalizedDescription("MyLittleUI.value_CustomName")] CustomName,
		[AllInOne.LocalizedDescription("MyLittleUI.Type_then_name")] TypeThenCustomName,
		[AllInOne.LocalizedDescription("MyLittleUI.Name_then_type")] CustomNameThenType
	}

	public enum ListDirection
	{
		[AllInOne.LocalizedDescription("MyLittleUI.value_RightToLeft")] RightToLeft,
		[AllInOne.LocalizedDescription("MyLittleUI.value_LeftToRight")] LeftToRight,
		[AllInOne.LocalizedDescription("MyLittleUI.value_TopToBottom")] TopToBottom,
		[AllInOne.LocalizedDescription("MyLittleUI.value_BottomToTop")] BottomToTop
	}

	public enum ContentSortType
	{
		[AllInOne.LocalizedDescription("MyLittleUI.Slot_position")] Position,
		[AllInOne.LocalizedDescription("Window.Name")] Name,
		[AllInOne.LocalizedDescription("MyLittleUI.Weight")] Weight,
		[AllInOne.LocalizedDescription("MyLittleUI.value_Amount")] Amount,
		[AllInOne.LocalizedDescription("MyLittleUI.value")] Value
	}

	public enum ContentSortDir
	{
		[AllInOne.LocalizedDescription("MyLittleUI.value_Asc")] Asc,
		[AllInOne.LocalizedDescription("MyLittleUI.Descending")] Desc
	}

	public enum ClockTimeType
	{
		[AllInOne.LocalizedDescription("MyLittleUI.value_GameTime")] GameTime,
		[AllInOne.LocalizedDescription("MyLittleUI.Approximate_time")] Fuzzy,
		[AllInOne.LocalizedDescription("MyLittleUI.Real_time")] RealTime,
		[AllInOne.LocalizedDescription("MyLittleUI.Game_and_real_time")] GameAndRealTime
	}

	public enum ElementAnchor
	{
		[AllInOne.LocalizedDescription("MyLittleUI.value_TopLeft")] TopLeft,
		[AllInOne.LocalizedDescription("MyLittleUI.value_Top")] Top,
		[AllInOne.LocalizedDescription("MyLittleUI.value_TopRight")] TopRight,
		[AllInOne.LocalizedDescription("MyLittleUI.value_RightSide")] Right,
		[AllInOne.LocalizedDescription("MyLittleUI.value_BottomRight")] BottomRight,
		[AllInOne.LocalizedDescription("MyLittleUI.value_Bottom")] Bottom,
		[AllInOne.LocalizedDescription("MyLittleUI.value_BottomLeft")] BottomLeft,
		[AllInOne.LocalizedDescription("MyLittleUI.value_LeftSide")] Left,
		[AllInOne.LocalizedDescription("MyLittleUI.Center")] Middle
	}

	[Flags]
	public enum ChatItemLinkStyle
	{
		[AllInOne.LocalizedDescription("MainConfig.value_None")] None = 0,
		[AllInOne.LocalizedDescription("MyLittleUI.value_Bold")] Bold = 1,
		[AllInOne.LocalizedDescription("MyLittleUI.value_Italic")] Italic = 2,
		[AllInOne.LocalizedDescription("MyLittleUI.value_Underline")] Underline = 4
	}

	internal static bool Enabled => AioSettings.Ready && modEnabled?.Value == true;
	internal ConfigFile Config => AioSettings.File;
	public static DisplayModule instance;

	private static readonly Dictionary<string, string> characterNames = new Dictionary<string, string>();

	public static Assembly epicLootAssembly;

	public static int layerUI { get; private set; }

	public static bool AAA_Crafting { get; private set; }

	public static bool ZenUI { get; private set; }

	public static bool Jewelcrafting { get; private set; }

	private static bool envManOnMorning;

	public static Sprite GetJewelcraftingIcon()
	{
		if (!Chainloader.PluginInfos.TryGetValue("org.bepinex.plugins.jewelcrafting", out var value))
		{
			return null;
		}
		object obj = AccessTools.Field(Assembly.GetAssembly(value.Instance.GetType()).GetType("Jewelcrafting.Jewelcrafting"), "jewelcrafting")?.GetValue(null);
		if (obj == null)
		{
			return null;
		}
		FieldInfo fieldInfo = AccessTools.Field(obj.GetType(), "skillDef");
		if (fieldInfo == null)
		{
			return null;
		}
		return ((Skills.SkillDef)fieldInfo.GetValue(obj))?.m_icon;
	}

	internal static void Initialize(AllInOne.AllInOnePlugin host)
	{
		ConfigInit();
		if (AioSettings.Dedicated) return;
		Loc.Changed += InfoBlocks.RefreshLanguage;
		AAA_Crafting = Chainloader.PluginInfos.ContainsKey("Azumatt.AzuAntiArthriticCrafting");
		ZenUI = Chainloader.PluginInfos.ContainsKey("ZenDragon.ZenUI");
		Jewelcrafting = Chainloader.PluginInfos.ContainsKey("org.bepinex.plugins.jewelcrafting");
		instance = host.gameObject.AddComponent<DisplayModule>();
		layerUI = LayerMask.NameToLayer("UI");
		if (Chainloader.PluginInfos.TryGetValue("randyknapp.mods.epicloot", out var value) && (object)epicLootAssembly == null)
		{
			epicLootAssembly = Assembly.GetAssembly(value.Instance.GetType());
		}
		ItemTooltip.Initialize();
		LoadIcons();
	}

	internal static void Shutdown()
	{
		if (!instance) return;
		NetworkPing.Reset();
		Loc.Changed -= InfoBlocks.RefreshLanguage;
		SeasonsHoverCompatibility.Shutdown();
		StationRepair.StopWorker();
		HoldToFuel.StopWorker();
		AmmoCountIcon.Shutdown();
		ZInput_GetBoundKeyString_NonlocalizedButtons.OnChange();
		Destroy(instance);
		instance = null;
	}

	private void OnDisable()
	{
		StationRepair.StopWorker();
		HoldToFuel.StopWorker();
	}

	// ServerSync applies the first snapshot before InitialSyncDone. Reconcile even
	// when the last entry in that snapshot had the same value as the local config.
	private bool wasEnabled;
	internal static void ResetSession()
	{
		Network.InteractionAuthority.ResetSession();
		if (!instance) return;
		NetworkPing.Reset();
		ItemTooltip.ClearCache();
		instance.wasEnabled = false;
		MultiCraft.ResetSession();
	}

	internal static void Tick()
	{
		if (!instance) return;
		instance.Refresh();
		NetworkPing.Tick();
	}

	private void Refresh()
	{
		if (wasEnabled == Enabled) return;
		wasEnabled = Enabled;
		if (wasEnabled && Hud.instance && Hud.instance.m_rootObject && !InfoBlocks.parentObject)
			InfoBlocks.Hud_Awake_AddInfoBlocks.Postfix(Hud.instance);
		else InfoBlocks.UpdateVisibility();
		CustomStatusEffectsList.UpdateStatusEffectList();
		ZInput_GetBoundKeyString_NonlocalizedButtons.OnChange();
		RadialMenuHover.ApplyHoverTextWidth();
		AmmoCountIcon.UpdateVisibility();
		CraftFilter.UpdateVisibility();
		MultiCraft.UpdateMulticraftPanel();
		if (Player.m_localPlayer) CraftSort.CheckPanels();
		ChestHoverText.ResetHoverCache();
		SeasonsHoverCompatibility.ReconcileHoverOwnerships();
		SetInventoryAnimationSpeed();
	}

	public static void LogInfo(object data)
	{
		AllInOne.AllInOnePlugin.Log.LogInfo(data);
	}

	internal static void LogWarning(object data)
	{
		AllInOne.AllInOnePlugin.Log.LogWarning(data);
	}

	internal static bool UseNomapLayout()
	{
		return Game.m_noMap || (disableMinimap?.Value ?? false);
	}
	private static void LoadIcons()
	{
		LoadIcon("Clear.png", ref WeatherForecast.iconClear);
		LoadIcon("Rain.png", ref WeatherForecast.iconRain);
		LoadIcon("Snow.png", ref WeatherForecast.iconSnow);
		LoadIcon("Thunder.png", ref WeatherForecast.iconThunder);
		LoadIcon("Mist.png", ref WeatherForecast.iconMist);
		LoadIcon("RainCinder.png", ref WeatherForecast.iconRainCinder);
	}

	internal static void LoadIcon(string filename, ref Sprite icon)
	{
		Texture2D tex = new Texture2D(2, 2);
		if (LoadTexture(filename, ref tex))
		{
			icon = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), Vector2.zero);
		}
	}

	internal static bool LoadTexture(string filename, ref Texture2D tex)
	{
		string path = Path.Combine(Paths.PluginPath, filename);
		if (File.Exists(path))
		{
			try
			{
				if (AllInOne.UiImages.LoadImage(tex, File.ReadAllBytes(path))) return true;
			}
			catch (IOException e) { LogWarning("Could not load weather icons. Using built-in icons. " + e.Message); }
		}
		using Stream stream = typeof(DisplayModule).Assembly.GetManifestResourceStream("MyLittleUI.Assets." + filename);
		if (stream == null) { LogWarning("Missing built-in weather icon " + filename); return false; }
		using var reader = new BinaryReader(stream);
		tex.name = Path.GetFileNameWithoutExtension(filename);
		return AllInOne.UiImages.LoadImage(tex, reader.ReadBytes((int)stream.Length));
	}

	internal static string FromSeconds(double seconds)
	{
		TimeSpan timeSpan = TimeSpan.FromSeconds(seconds);
		return timeSpan.ToString((timeSpan.Hours > 0) ? "h\\:mm\\:ss" : "m\\:ss");
	}

	internal static string FromRemainingSeconds(double seconds)
	{
		if (double.IsPositiveInfinity(seconds))
		{
			return "∞";
		}
		if (double.IsNaN(seconds) || double.IsNegativeInfinity(seconds))
		{
			seconds = 0.0;
		}
		return FromSeconds(Math.Max(0.0, seconds));
	}

	internal static double GetProgressRatio(double elapsedSeconds, double totalSeconds)
	{
		if (double.IsPositiveInfinity(totalSeconds))
		{
			return 0.0;
		}
		if (double.IsNaN(totalSeconds) || totalSeconds <= 0.0)
		{
			return (elapsedSeconds > 0.0) ? 1.0 : 0.0;
		}
		return elapsedSeconds / totalSeconds;
	}

	internal static string FromPercent(double percent)
	{
		return GetBar(Mathf.RoundToInt((float)percent * 10f), 10);
	}

	private static string GetBar(int amount, int total, char symbol = '▀')
	{
		return ("<sup><alpha=#ff>" + new string(symbol, total) + "<alpha=#ff></sup>").Insert(Mathf.Clamp(amount, 0, total) + 16, "<alpha=#33>");
	}

	private static void SetInventoryAnimationSpeed()
	{
		if ((bool)InventoryGui.instance && (bool)InventoryGui.instance.m_animator)
		{
			InventoryGui.instance.m_animator.speed = Enabled ? Mathf.Max(inventoryOpenCloseAnimationSpeed.Value, 0f) : 1f;
		}
	}

	public void UpdateCraftingPanel()
	{
		CraftFilter.UpdateCraftingPanel();
	}
}
