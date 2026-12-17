// Adapted from KadrioS RecipePinner 1.7.0. See Modules.md for provenance.
using AllInOne.Recipes;
using System;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.RecipePins;

[HarmonyPatch]
internal sealed partial class PinModule
{
	private void Update()
	{
		if (EnableChestScanning.Value && Player.m_localPlayer != null && RecipeMgr.CachedPins.Count > 0)
		{
			ContainerMgr.UpdateScanning();
		}
		bool flag = (RecipeSettings.ToggleUIKeyBind.Value.IsKeyDown() || Input.GetKeyDown(HotkeyPin.Value) || Input.GetKeyDown(HotkeyClearAll.Value) || Input.GetKeyDown(HotkeyPageSwitch.Value) || Input.GetKeyDown(HotkeyGatheringList.Value) || Input.GetKeyDown(HotkeyPinCount.Value)) && (Player.m_localPlayer == null || Player.m_localPlayer.IsDead() || AreRecipePinnerHotkeysBlocked());
		KeyCode key = ((HotkeyPinCount.Value != KeyCode.None && HotkeyPinCount.Value != HotkeyPin.Value) ? HotkeyPinCount.Value : HotkeyPin.Value);
		if (PinCountPanel.IsOpen && Input.GetKeyDown(key))
		{
			DebugLogger.Log("PinCountPanel: closed by the open key");
			PinCountPanel.CloseIfOpen();
		}
		if (RecipeSettings.ToggleUIKeyBind.Value.IsKeyDown() && !flag)
		{
			_isUiVisible = !_isUiVisible;
			DebugLogger.Log($"UI visibility toggled: {_isUiVisible}");
		}
		if (Player.m_localPlayer != null)
		{
			UpdatePlayerSession();
		}
		if (!Enabled) return;
		bool flag2 = Player.m_localPlayer != null && (Player.m_localPlayer.InPlaceMode() || Hud.InBuildUi());
		bool flag3 = HotkeyPinCount.Value != KeyCode.None && HotkeyPinCount.Value != HotkeyPin.Value;
		if (Input.GetKeyDown(HotkeyPin.Value) && !flag)
		{
			if (flag3 || RecipeMgr.IsUnpinHotkeyHeld())
			{
				DispatchPinKey(null);
			}
			else if ((InventoryGui.instance != null && InventoryGui.IsVisible()) || flag2)
			{
				_pinKeyTracking = true;
				_pinHoldFired = false;
				_pinKeyDownTime = Time.unscaledTime;
				_pinKeyDownPos = Input.mousePosition;
			}
		}
		if (_pinKeyTracking)
		{
			if (Player.m_localPlayer == null || Player.m_localPlayer.IsDead() || AreRecipePinnerHotkeysBlocked())
			{
				_pinKeyTracking = false;
			}
			else if (!Input.GetKey(HotkeyPin.Value))
			{
				_pinKeyTracking = false;
				if (!_pinHoldFired)
				{
					DispatchPinKey(null);
				}
			}
			else if (!_pinHoldFired && Time.unscaledTime - _pinKeyDownTime >= PinHoldSeconds)
			{
				_pinHoldFired = true;
				DispatchPinKey(delegate(string key2)
				{
					OpenPinCountPanel(key2, _pinKeyDownPos);
				});
			}
		}
		if (flag3 && Input.GetKeyDown(HotkeyPinCount.Value) && !flag)
		{
			_pinKeyDownPos = Input.mousePosition;
			DispatchPinKey(delegate(string key2)
			{
				OpenPinCountPanel(key2, _pinKeyDownPos);
			});
		}
		if (Input.GetKeyDown(HotkeyClearAll.Value) && !flag && (RecipeMgr.PinnedRecipes.Count > 0 || RecipeMgr.PinGroups.Count > 0))
		{
			if (Time.unscaledTime <= _clearAllArmedUntil)
			{
				_clearAllArmedUntil = 0f;
				int count = RecipeMgr.PinnedRecipes.Count;
				int count2 = RecipeMgr.PinGroups.Count;
				RecipeMgr.PinnedRecipes.Clear();
				RecipeMgr.PinnedRecipeOrder.Clear();
				RecipeMgr.PinGroups.Clear();
				_isUiVisible = true;
				RecipeMgr.RefreshRecipeCache();
				UIMgr.CloseGatheringList();
				UIMgr.RefreshMyPinsList();
				DataMgr.SavePins();
				Player.m_localPlayer?.Message(MessageHud.MessageType.Center, LocalizationMgr.GetText("cleared"));
				DebugLogger.Log($"Cleared {count} pinned recipes and {count2} groups");
			}
			else
			{
				_clearAllArmedUntil = Time.unscaledTime + ClearAllConfirmWindow;
				Player.m_localPlayer?.Message(MessageHud.MessageType.Center, LocalizationMgr.GetText("clear_confirm_hotkey"));
				DebugLogger.Log("Clear-all armed - press again to confirm");
			}
		}
		if (Localization.instance != null)
		{
			string selectedLanguage = Loc.CurrentLanguage;
			if (_lastLanguage != selectedLanguage)
			{
				DebugLogger.Log("Language changed from " + _lastLanguage + " to " + selectedLanguage);
				_lastLanguage = selectedLanguage;

				KeyHintInjector.RefreshKeys();
				if (ObjectDB.instance != null)
				{
					RecipeMgr.RefreshRecipeCache();
				}
				UIMgr?.DestroyUI();
				UIMgr?.DestroyMyPinsUI();
			}
		}
		if (Input.GetKeyDown(HotkeyPageSwitch.Value) && _isUiVisible && !flag)
		{
			UIMgr?.CyclePage();
		}
		if (Input.GetKeyDown(HotkeyGatheringList.Value) && !flag && EnableGatheringList.Value)
		{
			UIMgr?.ToggleGatheringList();
		}
		if (Player.m_localPlayer != null)
		{
			UIMgr?.UpdateMyPinsInventoryState();
		}
	}

	private void DispatchPinKey(Action<string> onKey)
	{
		if (InventoryGui.instance != null && InventoryGui.IsVisible())
		{
			RecipeMgr.TryPinHoveredRecipe(InventoryGui.instance, onKey);
		}
		else if (Player.m_localPlayer != null && (Player.m_localPlayer.InPlaceMode() || Hud.InBuildUi()))
		{
			RecipeMgr.TryPinHoveredPiece(onKey);
		}
	}

	private void OpenPinCountPanel(string key, Vector2 screenPos)
	{
		DebugLogger.Log($"Pin count panel requested for {key} at {screenPos}");
		UIMgr?.ShowPinCountPanel(key, screenPos);
	}

	private bool AreRecipePinnerHotkeysBlocked()
	{
		if (GameplayWindows.AnyOpen || InputHelper.IsInputBlocked())
		{
			return true;
		}
		if (UIMgr != null && UIMgr.IsMyPinsPanelOpen)
		{
			return true;
		}
		if (ControlsInfoPanel.IsOpen)
		{
			return true;
		}
		InventoryGui instance = InventoryGui.instance;
		if (instance != null && InventoryGui.IsVisible() && InventoryUi.IsBlockingInventoryPanelOpen(instance))
		{
			return true;
		}
		return false;
	}

	private void UpdatePlayerSession()
	{
		if (Player.m_localPlayer == null || Player.m_localPlayer.IsDead())
		{
			UIMgr?.UpdateUI(isVisible: false);
			return;
		}
		string playerName = Player.m_localPlayer.GetPlayerName();
		if (string.IsNullOrEmpty(playerName))
		{
			return;
		}
		if (_currentSessionPlayer != playerName)
		{
			DebugLogger.Log("Player session changed from '" + _currentSessionPlayer + "' to '" + playerName + "'");
			RecipeMgr.PinnedRecipes.Clear();
			RecipeMgr.PinnedRecipeOrder.Clear();
			RecipeMgr.CachedPins.Clear();
			RecipeMgr.PinGroups.Clear();
			UIMgr.DestroyUI();
			UIMgr.DestroyMyPinsUI();
			UIMgr.ResetPinCountSeed();
			_currentSessionPlayer = playerName;
			LoadPinsForPlayer(playerName);
			RecipeMgr.RefreshRecipeCache();
		}
		else if (_pinsLoadedFor != playerName && Time.unscaledTime >= _nextLoadRetry)
		{
			LoadPinsForPlayer(playerName);
			if (_pinsLoadedFor == playerName)
			{
				DebugLogger.Log("Pins for '" + playerName + "' loaded on retry");
				RecipeMgr.RefreshRecipeCache();
			}
		}
		if (IsPinDataLoaded) UIMgr.UpdateUI(_isUiVisible);
	}

	private void LoadPinsForPlayer(string playerName)
	{
		if (DataMgr.LoadPins())
		{
			_pinsLoadedFor = playerName;
			return;
		}
		_pinsLoadedFor = null;
		_nextLoadRetry = Time.unscaledTime + LoadRetryInterval;
		DebugLogger.Warning(string.Format("Could not read pins for {0}. Retrying in {1:0} seconds.", playerName, LoadRetryInterval));
		Player.m_localPlayer?.Message(MessageHud.MessageType.TopLeft, Loc.T("PinInput.Cannot_read_pins_Saving_paused_until_retry"));
	}

	[HarmonyPatch(typeof(Game), nameof(Game.SavePlayerProfile)), HarmonyPostfix]
	private static void AutoSavePinsHook()
	{
		if (Enabled) Instance.DataMgr.SavePins();
	}

	[HarmonyPatch(typeof(TextInput), "IsVisible"), HarmonyPostfix]
	public static void TextInput_IsVisible_WhileNaming(ref bool __result)
	{
		if (DialogOpen && (GroupNameDialog.IsDialogOpen || PinCountPanel.FieldFocused)) __result = true;
	}

	[HarmonyPatch(typeof(InventoryGui), "UseButtonHeld"), HarmonyPostfix]
	public static void InventoryGui_UseButtonHeld_WhileNaming(ref bool __result)
	{
		if (DialogOpen && (GroupNameDialog.IsDialogOpen || PinCountPanel.FieldFocused)) __result = false;
	}

	[HarmonyPatch(typeof(InventoryGui), "Hide")]
	[HarmonyPrefix]
	public static bool InventoryGui_Hide_BlockDuringDialog()
	{
		if (!DialogOpen) return true;
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null || localPlayer.IsDead() || localPlayer.InCutscene() || localPlayer.IsTeleporting())
		{
			UIManager uIManager = ((Instance != null) ? Instance.UIMgr : null);
			if (GroupNameDialog.IsDialogOpen || ConfirmDialog.IsDialogOpen || ControlsInfoPanel.IsOpen || PinCountPanel.IsOpen || (uIManager != null && uIManager.IsMyPinsPanelOpen))
			{
				uIManager?.CloseMyPinsPanel();
				PinCountPanel.CloseIfOpen();
				DebugLogger.Log("InventoryGui.Hide forced - My Pins panel and dialogs closed");
			}
			return true;
		}
		if (GroupNameDialog.IsDialogOpen)
		{
			DebugLogger.Verbose("InventoryGui.Hide blocked - GroupNameDialog is open");
			return false;
		}
		if (ConfirmDialog.IsDialogOpen)
		{
			DebugLogger.Verbose("InventoryGui.Hide blocked - ConfirmDialog is open");
			return false;
		}
		if (PinCountPanel.IsOpen)
		{
			DebugLogger.Verbose("InventoryGui.Hide blocked - PinCountPanel is open");
			return false;
		}
		if (ControlsInfoPanel.IsOpen)
		{
			ControlsInfoPanel.Instance?.Hide();
			DebugLogger.Log("InventoryGui.Hide intercepted (ESC) - closing ControlsInfoPanel only");
			return false;
		}
		if (Instance?.UIMgr != null && Instance.UIMgr.IsMyPinsPanelOpen)
		{
			bool keyDown = Input.GetKeyDown(KeyCode.Escape);
			Instance.UIMgr.ToggleMyPinsPanel();
			if (keyDown)
			{
				DebugLogger.Log("InventoryGui.Hide intercepted (ESC) - closing My Pins panel only");
				return false;
			}
			DebugLogger.Log("InventoryGui.Hide intercepted (Tab) - closing My Pins panel + inventory");
			return true;
		}
		return true;
	}
}
