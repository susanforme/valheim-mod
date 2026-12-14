using System;
using BepInEx.Bootstrap;
using BepInEx.Configuration;

namespace AllInOne;

// Bind one-shot actions as optional keys. Loading a config must never reveal the map.
internal static class ConfigActions
{
	internal const string ManagerGuid = "_shudnal.ConfigurationManager";
	private static ConfigEntry<KeyboardShortcut> revealBosses, revealPlaces, reloadTranslations;
	private static Func<bool> managerVisible, managerSearching;
	internal static Action<bool> ShowManager { get; private set; }
	internal static bool ManagerSearching => managerSearching?.Invoke() == true;
	internal static bool ManagerOpen => managerVisible?.Invoke() == true;

	internal static void FindManager()
	{
		// The dedicated server and standalone installations can run without the manager.
		if (!Chainloader.PluginInfos.TryGetValue(ManagerGuid, out var plugin) || !plugin.Instance)
			return;
		var setter = plugin.Instance.GetType().GetProperty("DisplayingWindow")?.GetSetMethod();
		if (setter != null)
			ShowManager = (Action<bool>)Delegate.CreateDelegate(typeof(Action<bool>), plugin.Instance, setter, false);
		managerVisible = ReadFlag("DisplayingWindow");
		managerSearching = ReadFlag("IsSearching");

		Func<bool> ReadFlag(string name)
		{
			var getter = plugin.Instance.GetType().GetProperty(name)?.GetGetMethod();
			return getter == null ? null : (Func<bool>)Delegate.CreateDelegate(typeof(Func<bool>), plugin.Instance, getter, false);
		}
	}

	internal static void BindMapKeys()
	{
		revealBosses = Settings.Bind("23. Map", "RevealBossesKey", KeyboardShortcut.Empty, Loc.T("ConfigActions.Reveal_Bosses_Key"), Loc.T("config.ConfigActions.RevealBossesKey.help"));
		revealPlaces = Settings.Bind("23. Map", "RevealPlacesKey", KeyboardShortcut.Empty, Loc.T("ConfigActions.Reveal_Places_Key"), Loc.T("config.ConfigActions.RevealPlacesKey.help"));
	}

	internal static void BindTranslationKey()
	{
		reloadTranslations = Settings.Bind("0. Menu", "ReloadTranslationsKey", KeyboardShortcut.Empty, Loc.T("ConfigActions.Reload_Translations_Key"), Loc.T("config.ConfigActions.ReloadTranslationsKey.help"));
	}

	internal static void Poll()
	{
		if (GameplayWindows.AnyOpen || Console.IsVisible() || TextInput.IsVisible() ||
			(Chat.instance && Chat.instance.HasFocus())) return;
		if (reloadTranslations.Value.IsDown()) Loc.Reload();
		if (!Player.m_localPlayer || Player.m_localPlayer.IsDead() || Menu.IsActive() || InventoryGui.IsVisible()) return;
		if (revealBosses.Value.IsDown()) BossLocator.RevealAll();
		if (revealPlaces.Value.IsDown()) BossLocator.RevealPlaces();
	}
}
