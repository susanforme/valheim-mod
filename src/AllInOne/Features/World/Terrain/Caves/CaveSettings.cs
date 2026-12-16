using BepInEx.Configuration;
using UnityEngine;

namespace AllInOne.Terrain.Caves;

internal static class CaveSettings
{
	internal enum Toggle
	{
		[LocalizedDescription("extensions.enum.Toggle.Off")] Off,
		[LocalizedDescription("extensions.enum.Toggle.On")] On
	}

	internal enum DigShape
	{
		[LocalizedDescription("cave.shape.sphere")] Sphere,
		[LocalizedDescription("cave.shape.cube")] Cube
	}

	internal enum DigStyle
	{
		[LocalizedDescription("cave.mode.gradual")] Gradual,
		[LocalizedDescription("cave.mode.blast")] Blast
	}

	internal static bool DiggingEnabled => Settings.Ready && VoxelDigging.IsOn();
	internal static bool LocalPlayerIsAdmin => Settings.Ready && Settings.Sync.IsAdmin;
	internal static ConfigEntry<bool> ReusePreview, SkipIdle;
	internal static ConfigEntry<Toggle> VoxelDigging;
	internal static ConfigEntry<DigStyle> DigMode;
	internal static ConfigEntry<float> DigDepthPerHit;
	internal static ConfigEntry<float> CarveRadius;
	internal static ConfigEntry<DigShape> CarveShape;
	internal static ConfigEntry<float> CaveDepth;
	internal static ConfigEntry<Toggle> ToolDepthLimits;
	internal static ConfigEntry<string> ToolTierDepthList;
	internal static ConfigEntry<string> ToolTierSizeList;
	internal static ConfigEntry<Toggle> ExtendToolTierLimits;
	internal static ConfigEntry<int> MaxOpsPerZone;
	internal static ConfigEntry<string> UndergroundEnvironment;
	internal static ConfigEntry<float> UndergroundEnvironmentDepth;
	internal static ConfigEntry<Toggle> UndergroundPainting;
	internal static ConfigEntry<float> CaveWeatherCover;
	internal static ConfigEntry<string> CaveWeatherParticles;
	internal static ConfigEntry<Toggle> AllowDigCustomization;
	internal static ConfigEntry<Toggle> DropUnsupportedTerrain;
	internal static ConfigEntry<float> MaxPlayerCarveRadius;
	internal static ConfigEntry<float> RadiusCostScaling;
	internal static ConfigEntry<float> DigYieldScaling;
	internal static ConfigEntry<Toggle> RemoveModsClearsCaves;
	internal static ConfigEntry<Toggle> DigPreview;
	internal static ConfigEntry<Toggle> DigPreviewHideRunning;
	internal static ConfigEntry<float> DigReadoutTimeout;
	internal static ConfigEntry<Toggle> DigReadoutToolName;
	internal static ConfigEntry<KeyboardShortcut> DigPreviewToggleKey;
	internal static ConfigEntry<Toggle> DigPreviewFill;
	internal static ConfigEntry<Color> DigPreviewOutlineColor;
	internal static ConfigEntry<float> DigPreviewFillCenterAlpha;
	internal static ConfigEntry<float> DigPreviewFillEdgeAlpha;
	internal static ConfigEntry<Toggle> DigPreviewImpact;
	internal static ConfigEntry<float> DigPreviewImpactSize;
	internal static ConfigEntry<Toggle> DigPreviewOutline;
	internal static ConfigEntry<Color> DigPreviewColor;
	internal static ConfigEntry<float> DigPreviewWidth;
	internal static ConfigEntry<KeyboardShortcut> DigControlsModifier;
	internal static ConfigEntry<KeyboardShortcut> DigShapeKey;
	internal static ConfigEntry<KeyboardShortcut> DigModeKey;
	internal static ConfigEntry<float> DigSizeStep;
	internal static ConfigEntry<float> SavedDigRadius;
	internal static ConfigEntry<DigShape> SavedDigShape;
	internal static ConfigEntry<DigStyle> SavedDigMode;

	internal static void Initialize()
	{
		// Keep the two existing file keys and sync scopes for upgrades.
		ReusePreview = ExtensionSettings.Bind("CommunityPatch", "Fixes", "HearthBelow: reuse dig preview fit", true, local: true);
		SkipIdle = ExtensionSettings.Bind("CommunityPatch", "Fixes", "HearthBelow: skip idle zone sorting", true);
		VoxelDigging = ExtensionSettings.Bind("HearthBelow", "2 - Digging", "Voxel Digging", Toggle.On);
		DigMode = ExtensionSettings.Bind("HearthBelow", "2 - Digging", "Dig Mode", DigStyle.Gradual);
		DigDepthPerHit = ExtensionSettings.Bind("HearthBelow", "2 - Digging", "Dig Depth Per Hit", 0.75f, new AcceptableValueRange<float>(0.25f, 2f));
		CarveRadius = ExtensionSettings.Bind("HearthBelow", "2 - Digging", "Carve Radius", 1.6f, new AcceptableValueRange<float>(1f, 3f));
		CarveShape = ExtensionSettings.Bind("HearthBelow", "2 - Digging", "Dig Shape", DigShape.Cube);
		CaveDepth = ExtensionSettings.Bind("HearthBelow", "2 - Digging", "Max Cave Depth", 128f, new AcceptableValueRange<float>(4f, 256f));
		ToolDepthLimits = ExtensionSettings.Bind("HearthBelow", "2 - Digging", "Tool Depth Limits", Toggle.On);
		ToolTierDepthList = ExtensionSettings.Bind("HearthBelow", "2 - Digging", "Tool Tier Depth Limits", "0:8,1:16,2:48,3:128");
		ToolTierSizeList = ExtensionSettings.Bind("HearthBelow", "2 - Digging", "Tool Tier Size Limits", "");
		ExtendToolTierLimits = ExtensionSettings.Bind("HearthBelow", "2 - Digging", "Extend Tool Tier Limits", Toggle.On);
		MaxOpsPerZone = ExtensionSettings.Bind("HearthBelow", "2 - Digging", "Max Carves Per Zone", 5000, new AcceptableValueRange<int>(100, 20000));
		AllowDigCustomization = ExtensionSettings.Bind("HearthBelow", "2 - Digging", "Allow Dig Customization", Toggle.On);
		RadiusCostScaling = ExtensionSettings.Bind("HearthBelow", "2 - Digging", "Radius Cost Scaling", 2f, new AcceptableValueRange<float>(0f, 3f));
		DigYieldScaling = ExtensionSettings.Bind("HearthBelow", "2 - Digging", "Dig Yield Scaling", 3f, new AcceptableValueRange<float>(0f, 3f));
		RemoveModsClearsCaves = ExtensionSettings.Bind("HearthBelow", "2 - Digging", "Remove Terrain Modifications Clears Caves", Toggle.On);
		DropUnsupportedTerrain = ExtensionSettings.Bind("HearthBelow", "2 - Digging", "Drop Unsupported Terrain", Toggle.On);
		MaxPlayerCarveRadius = ExtensionSettings.Bind("HearthBelow", "2 - Digging", "Max Player Carve Radius", 3f, new AcceptableValueRange<float>(1f, 8f));
		UndergroundEnvironment = ExtensionSettings.Bind("HearthBelow", "3 - Underground", "Underground Environment", "Darklands_dark", local: true);
		UndergroundEnvironmentDepth = ExtensionSettings.Bind("HearthBelow", "3 - Underground", "Underground Environment Depth", 16f, new AcceptableValueRange<float>(2f, 32f), local: true);
		UndergroundPainting = ExtensionSettings.Bind("HearthBelow", "3 - Underground", "Underground Painting", Toggle.On);
		CaveWeatherCover = ExtensionSettings.Bind("HearthBelow", "3 - Underground", "Cave Weather Shelter Cover", 0.6f, new AcceptableValueRange<float>(0.3f, 1f));
		CaveWeatherParticles = ExtensionSettings.Bind("HearthBelow", "3 - Underground", "Cave Weather Particles", "rain,snow,sleet,hail,ash", local: true);
		DigPreview = ExtensionSettings.Bind("HearthBelow", "4 - Dig Controls", "Dig Preview", Toggle.On, local: true);
		DigPreviewHideRunning = ExtensionSettings.Bind("HearthBelow", "4 - Dig Controls", "Hide Preview While Running", Toggle.On, local: true);
		DigReadoutTimeout = ExtensionSettings.Bind("HearthBelow", "4 - Dig Controls", "Dig Readout Timeout", 4f, new AcceptableValueRange<float>(0f, 30f), local: true);
		DigReadoutToolName = ExtensionSettings.Bind("HearthBelow", "4 - Dig Controls", "Dig Readout Tool Name", Toggle.Off, local: true);
		DigPreviewToggleKey = ExtensionSettings.Bind("HearthBelow", "4 - Dig Controls", "Toggle Dig Preview", new KeyboardShortcut(KeyCode.B, KeyCode.LeftAlt), local: true);
		DigPreviewFill = ExtensionSettings.Bind("HearthBelow", "4 - Dig Controls", "Dig Preview Fill", Toggle.On, local: true);
		DigPreviewOutlineColor = ExtensionSettings.Bind("HearthBelow", "4 - Dig Controls", "Dig Preview Outline Color", new Color(0.5059f, 0.5804f, 0.7059f, 1f), local: true);
		DigPreviewFillCenterAlpha = ExtensionSettings.Bind("HearthBelow", "4 - Dig Controls", "Dig Preview Fill Center Alpha", 0.1f, new AcceptableValueRange<float>(0f, 1f), local: true);
		DigPreviewFillEdgeAlpha = ExtensionSettings.Bind("HearthBelow", "4 - Dig Controls", "Dig Preview Fill Edge Alpha", 0.42f, new AcceptableValueRange<float>(0f, 1f), local: true);
		DigPreviewImpact = ExtensionSettings.Bind("HearthBelow", "4 - Dig Controls", "Dig Preview Impact Marker", Toggle.On, local: true);
		DigPreviewImpactSize = ExtensionSettings.Bind("HearthBelow", "4 - Dig Controls", "Dig Preview Impact Marker Size", 0.14f, new AcceptableValueRange<float>(0.05f, 1f), local: true);
		DigPreviewOutline = ExtensionSettings.Bind("HearthBelow", "4 - Dig Controls", "Dig Preview Outline", Toggle.On, local: true);
		DigPreviewColor = ExtensionSettings.Bind("HearthBelow", "4 - Dig Controls", "Dig Preview Color", new Color(0.2392f, 0.302f, 0.4039f, 1f), local: true);
		DigPreviewWidth = ExtensionSettings.Bind("HearthBelow", "4 - Dig Controls", "Dig Preview Line Width", 0.03f, new AcceptableValueRange<float>(0.01f, 0.3f), local: true);
		DigControlsModifier = ExtensionSettings.Bind("HearthBelow", "4 - Dig Controls", "Dig Controls Modifier", new KeyboardShortcut(KeyCode.LeftAlt), local: true);
		DigShapeKey = ExtensionSettings.Bind("HearthBelow", "4 - Dig Controls", "Cycle Dig Shape", new KeyboardShortcut(KeyCode.Z), local: true);
		DigModeKey = ExtensionSettings.Bind("HearthBelow", "4 - Dig Controls", "Cycle Dig Mode", new KeyboardShortcut(KeyCode.V), local: true);
		DigSizeStep = ExtensionSettings.Bind("HearthBelow", "4 - Dig Controls", "Dig Size Step", 0.2f, new AcceptableValueRange<float>(0.1f, 2f), local: true);
		SavedDigRadius = ExtensionSettings.Bind("HearthBelow", "4 - Dig Controls", "Saved Dig Radius", 0f, local: true);
		SavedDigShape = ExtensionSettings.Bind("HearthBelow", "4 - Dig Controls", "Saved Dig Shape", DigShape.Cube, local: true);
		SavedDigMode = ExtensionSettings.Bind("HearthBelow", "4 - Dig Controls", "Saved Dig Mode", DigStyle.Gradual, local: true);

		foreach (var entry in new ConfigEntryBase[] { SavedDigRadius, SavedDigShape, SavedDigMode })
			foreach (var tag in entry.Description.Tags)
				if (tag is ServerSync.ConfigurationManagerAttributes stored) stored.Hidden = true;
		if (!Settings.Dedicated)
			foreach (var tag in UndergroundEnvironment.Description.Tags)
				if (tag is ServerSync.ConfigurationManagerAttributes attributes)
					attributes.CustomDrawer = DrawEnvironment;
	}

	private static bool _environmentChoicesOpen;
	private static Vector2 _environmentChoicesScroll;

	private static void DrawEnvironment(ConfigEntryBase configEntry)
	{
		GUILayout.BeginVertical();
		GUILayout.BeginHorizontal();
		string text = (string)configEntry.BoxedValue;
		string text2 = GUILayout.TextField(text);
		if (text2 != text)
		{
			configEntry.BoxedValue = text2;
		}
		if (GUILayout.Button(_environmentChoicesOpen ? "▲" : "▼", GUILayout.Width(28f)))
		{
			_environmentChoicesOpen = !_environmentChoicesOpen;
		}
		GUILayout.EndHorizontal();
		EnvMan instance = EnvMan.instance;
		if (_environmentChoicesOpen && instance != null)
		{
			_environmentChoicesScroll = GUILayout.BeginScrollView(_environmentChoicesScroll, GUILayout.Height(180f));
			if (GUILayout.Button(Loc.T("cave.outside")))
			{
				configEntry.BoxedValue = "";
				_environmentChoicesOpen = false;
			}
			foreach (EnvSetup environment in instance.m_environments)
			{
				if (GUILayout.Button(environment.m_name))
				{
					configEntry.BoxedValue = environment.m_name;
					_environmentChoicesOpen = false;
				}
			}
			GUILayout.EndScrollView();
		}
		GUILayout.EndVertical();
	}
}

internal static class ToggleExtensions
{
	internal static bool IsOn(this CaveSettings.Toggle value) => value == CaveSettings.Toggle.On;
	internal static bool IsOff(this CaveSettings.Toggle value) => value == CaveSettings.Toggle.Off;
	internal static bool IsOn(this ConfigEntry<CaveSettings.Toggle> entry) => entry.Value.IsOn();
	internal static bool IsOff(this ConfigEntry<CaveSettings.Toggle> entry) => entry.Value.IsOff();
	internal static CaveSettings.Toggle ToToggle(this bool value) => value ? CaveSettings.Toggle.On : CaveSettings.Toggle.Off;
}
