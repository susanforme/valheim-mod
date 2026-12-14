using AllInOne.InventoryFeatures.Interface;
using BepInEx.Configuration;
using UnityEngine;
using Vapok.Common.Abstractions;
using Vapok.Common.Managers.Configuration;

namespace AdventureBackpacks.Configuration;

public class ConfigRegistry : ConfigSyncBase
{
	public enum ModelStyle
	{
		Modern,
		Classic
	}

	internal static ConfigEntry<KeyboardShortcut> HotKeyOpen;

	internal static ConfigEntry<KeyboardShortcut> HotKeyDrop;

	internal static ConfigEntry<bool> OpenWithInventory;

	internal static ConfigEntry<bool> OpenWithCraftingStation;

	internal static ConfigEntry<bool> OpenWithHoverInteract;

	internal static ConfigEntry<bool> EnableContainerTabs;

	internal static ConfigEntry<string> ContainerTabsGamepadButton;

	internal static ConfigEntry<bool> CloseInventory;

	internal static ConfigEntry<bool> OutwardMode;

	internal static ConfigEntry<bool> ReplaceShader;

	public static Waiting Waiter;

	public ConfigRegistry(IPluginInfo mod)
		: base(mod)
	{
		Waiter = new Waiting();
		InitializeConfigurationSettings();
	}

	public sealed override void InitializeConfigurationSettings()
	{
		if (ConfigSyncBase._config == null)
		{
			return;
		}
		ConfigSyncBase.UnsyncedConfig("Local Config", "Open Backpack", new KeyboardShortcut(KeyCode.I), new ConfigDescription(string.Empty, null, new ConfigurationManagerAttributes
		{
			Order = 3
		}), ref HotKeyOpen);
		ConfigSyncBase.UnsyncedConfig("Local Config", "Quickdrop Backpack", new KeyboardShortcut(KeyCode.Y), new ConfigDescription(string.Empty, null, new ConfigurationManagerAttributes
		{
			Order = 1
		}), ref HotKeyDrop);
		ConfigSyncBase.UnsyncedConfig("Local Config", "Open with Inventory", value: false, new ConfigDescription(string.Empty, null, new ConfigurationManagerAttributes
		{
			Order = 3
		}), ref OpenWithInventory);
		ConfigSyncBase.UnsyncedConfig("Local Config", "Open with Crafting Station", value: true, new ConfigDescription(string.Empty, null, new ConfigurationManagerAttributes
		{
			Order = 3
		}), ref OpenWithCraftingStation);
		ConfigSyncBase.UnsyncedConfig("Local Config", "Open with Interactive Hover", value: false, new ConfigDescription(string.Empty, null, new ConfigurationManagerAttributes
		{
			Order = 3
		}), ref OpenWithHoverInteract);
		ConfigSyncBase.UnsyncedConfig("Local Config", "Enable Container Tabs", value: true, new ConfigDescription(string.Empty, null, new ConfigurationManagerAttributes
		{
			Order = 3
		}), ref EnableContainerTabs);
		EnableContainerTabs.SettingChanged += delegate
		{
			if (!EnableContainerTabs.Value)
			{
				ContainerTabs.OnConfigDisabled();
			}
			else
			{
				ContainerTabs.OnConfigEnabled();
			}
		};
		ConfigSyncBase.UnsyncedConfig("Local Config", "Container Tabs Gamepad Button", "JoyRTrigger + JoyRStick", new ConfigDescription(string.Empty, new AcceptableValueList<string>("JoyRStick", "JoyLStick", "JoyTabLeft", "JoyTabRight", "JoyButtonY", "JoyButtonX", "JoyButtonA", "JoyButtonB", "JoyBack", "JoyStart", "JoyDPadUp", "JoyDPadDown", "JoyDPadLeft", "JoyDPadRight", "JoyLTrigger", "JoyRTrigger", "JoyLTrigger + JoyButtonY", "JoyLTrigger + JoyTabLeft", "JoyLTrigger + JoyTabRight", "JoyLTrigger + JoyRStick", "JoyLTrigger + JoyLStick", "JoyRTrigger + JoyButtonY", "JoyRTrigger + JoyRStick", "JoyTabLeft + JoyTabRight", "None"), new ConfigurationManagerAttributes
		{
			Order = 3
		}), ref ContainerTabsGamepadButton);
		ConfigSyncBase.UnsyncedConfig("Local Config", "Close Inventory", value: true, new ConfigDescription(string.Empty, null, new ConfigurationManagerAttributes
		{
			Order = 2
		}), ref CloseInventory);
		ConfigSyncBase.UnsyncedConfig("Local Config", "Outward Mode", value: false, new ConfigDescription(string.Empty, null, new ConfigurationManagerAttributes
		{
			Order = 1
		}), ref OutwardMode);
		ConfigSyncBase.UnsyncedConfig("Local Config", "Replace Shader", value: true, new ConfigDescription(string.Empty, null, new ConfigurationManagerAttributes
		{
			Order = 1
		}), ref ReplaceShader);

	}
}
