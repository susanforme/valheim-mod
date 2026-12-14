using AzuAntiArthriticCrafting.Patches;
using UnityEngine;

namespace AllInOne.RecipePins;

// Fixed recipes are local notes. They never grant items, submit crafts, or reserve materials.
internal sealed partial class PinModule
{
	private ZNet _session;
	private long _playerId;

	internal static bool Enabled => !Settings.Dedicated && Settings.Ready && EnableMod?.Value == true &&
		Instance?.UIMgr != null && Instance._session == ZNet.instance && Instance.IsPinDataLoaded;

	internal static bool DialogOpen => Enabled && (GroupNameDialog.IsDialogOpen || ConfirmDialog.IsDialogOpen ||
		PinCountPanel.IsOpen || ControlsInfoPanel.IsOpen || Instance.UIMgr.IsMyPinsPanelOpen);

	internal static void Initialize()
	{
		Instance = new PinModule();
		Instance.BindConfigs();
		EnableChestScanning.SettingChanged += Invalidate;
		ChestScanInterval.SettingChanged += Invalidate;
		ChestScanRange.SettingChanged += Invalidate;
		Settings.File.SettingChanged += OnContainerSettingChanged;
	}

	private static void OnContainerSettingChanged(object sender, BepInEx.Configuration.SettingChangedEventArgs args)
	{
		string section = args.ChangedSetting.Definition.Section;
		if (section == "4. Craft from Containers" || section.StartsWith("Containers - ", System.StringComparison.Ordinal))
			Invalidate(sender, args);
	}

	private static void Invalidate(object sender, System.EventArgs args)
	{
		Instance?.ContainerMgr?.Invalidate();
	}

	internal static int GetTrackerCount(string itemName)
	{
		var player = Player.m_localPlayer;
		if (!player || string.IsNullOrEmpty(itemName)) return 0;
		int count = player.GetInventory().CountItems(itemName);
		if (!Enabled || !EnableChestScanning.Value) return count;
		Instance.ContainerMgr.UpdateScanning();
		return Instance.ContainerMgr.ContainerCache.TryGetValue(itemName, out var stored) ? count + stored : count;
	}

	internal static void Tick()
	{
		if (Settings.Dedicated || Instance == null) return;
		var mod = Instance;
		var player = Player.m_localPlayer;
		var playerId = player ? player.GetPlayerID() : 0;
		if (!Settings.Ready || !EnableMod.Value || playerId == 0 || !ObjectDB.instance ||
			!ZNet.instance || !ZNetScene.instance || !Hud.instance || !InventoryGui.instance || Localization.instance == null ||
			ObjectDB.instance.m_recipes == null || ObjectDB.instance.m_recipes.Count == 0)
		{
			mod.EndSession();
			return;
		}

		if (mod._session != ZNet.instance || mod._playerId != playerId)
		{
			mod.EndSession();
			mod._session = ZNet.instance;
			mod._playerId = playerId;
			mod.RecipeMgr = new RecipeManager();
			mod.ContainerMgr = new PinScanner();
			mod.UIMgr = new UIManager();
			mod.DataMgr = new DataPersistence();
			mod._lastLanguage = Loc.CurrentLanguage;
		}
		mod.Update();
	}

	private void EndSession()
	{
		if (UIMgr == null) return;
		UIMgr.DestroyUI();
		UIMgr.DestroyMyPinsUI();
		KeyHintInjector.HideAll();
		RecipeMgr.Cleanup();
		UIMgr = null;
		RecipeMgr = null;
		ContainerMgr = null;
		DataMgr = null;
		_playerId = 0;
		_session = null;
		_currentSessionPlayer = _pinsLoadedFor = null;
		_pinKeyTracking = _pinHoldFired = false;
		_clearAllArmedUntil = _nextLoadRetry = 0f;
		_isUiVisible = true;
	}

	internal static void Shutdown()
	{
		if (Instance == null) return;
		EnableChestScanning.SettingChanged -= Invalidate;
		ChestScanInterval.SettingChanged -= Invalidate;
		ChestScanRange.SettingChanged -= Invalidate;
		Settings.File.SettingChanged -= OnContainerSettingChanged;
		if (Enabled) Instance.DataMgr.SavePins();
		Instance?.EndSession();
		Instance = null;
	}

	private static string Key(Piece piece) => Utils.GetPrefabName(piece.gameObject);

	internal static bool IsPinned(Piece piece) => Enabled && piece && Instance.RecipeMgr.PinnedRecipes.ContainsKey(Key(piece));

	internal static void Pin(Piece piece, int count = 1)
	{
		if (Enabled && piece && piece.m_resources?.Length > 0)
			Add(Key(piece), count);
	}

	internal static void Unpin(Piece piece)
	{
		if (IsPinned(piece)) Instance.RecipeMgr.TogglePin(Key(piece), forceUnpin: true);
	}

	private static void Add(string key, int count)
	{
		var manager = Instance.RecipeMgr;
		if (manager.GetRecipeByName(key) == null || count < 1) return;
		manager.SetPinCount(key, manager.GetIndividualPinCount(key) + Mathf.Min(count, 99));
	}

	internal static void TrackSelected(InventoryGui gui, bool remove)
	{
		if (!Enabled || !gui || DialogOpen) return;
		var manager = Instance.RecipeMgr;
		var key = manager.KeyFor(gui.m_selectedRecipe);
		if (key == null) return;
		var upgrade = gui.m_selectedRecipe.ItemData;
		if (remove) manager.RemoveIndividualPins(key);
		else Add(key, upgrade == null ? AAACraft.SelectedAmount : 1);
	}
}
