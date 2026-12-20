// Adapted from Goldenrevolver’s Quick Stack Store Sort Trash Restock 1.4.16 (Copyright © Goldenrevolver 2022).
using System.Linq;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;
using AllInOne;

namespace AllInOne.Storage;

internal class FavoritingMode
{
	private static bool hasCurrentlyToggledFavoriting;

	private const string blackStar = "★";

	private const string whiteStar = "☆";

	internal static bool HasCurrentlyToggledFavoriting
	{
		get
		{
			return hasCurrentlyToggledFavoriting;
		}
		set
		{
			hasCurrentlyToggledFavoriting = value;
			if ((bool)ButtonRenderer.favoritingTogglingButtonText)
			{
				if (StorageSettings.FavoriteConfig.FavoriteToggleButtonStyle.Value == StorageSettings.FavoriteToggleButtonStyle.TextStarInItemFavoriteColor)
				{
					string text = ColorUtility.ToHtmlStringRGB(StorageSettings.FavoriteConfig.BorderColorFavoritedItem.Value);
					ButtonRenderer.favoritingTogglingButtonText.text = "<color=#" + text + ">" + (value ? "★" : "☆") + "</color>";
				}
				else
				{
					ButtonRenderer.favoritingTogglingButtonText.text = (value ? "★" : "☆");
				}
			}
		}
	}

	internal static void RefreshDisplay()
	{
		HasCurrentlyToggledFavoriting = HasCurrentlyToggledFavoriting;
	}

	internal static void ToggleFavoriteToggling()
	{
		HasCurrentlyToggledFavoriting = !HasCurrentlyToggledFavoriting;
	}

	internal static bool IsInFavoritingMode()
	{
		return HasCurrentlyToggledFavoriting || StorageSettings.FavoriteConfig.FavoritingModifierKeybind1.Value.IsKeyHeld() || StorageSettings.FavoriteConfig.FavoritingModifierKeybind2.Value.IsKeyHeld();
	}
}

[HarmonyPatch]
public static class KeybindChecker
{
	[HarmonyPatch(typeof(Player))]
	public static class Player_Update_Patch
	{
		[HarmonyPatch("Update")]
		[HarmonyPostfix]
		public static void AllInOne_StorageKeys(Player __instance)
		{
			if (AllInOne.Settings.Ready && Player.m_localPlayer == __instance && !IgnoreKeyPresses())
			{
				if (ZInput.IsGamepadActive() && StorageSettings.ControllerConfig.UseHardcodedControllerSupport.Value)
				{
					HandleControllerKeys(__instance);
				}
				else
				{
					HandleGenericKeys(__instance);
				}
			}
		}

		private static void HandleGenericKeys(Player player)
		{
			if (StorageSettings.GeneralConfig.OverrideKeybindBehavior.Value == StorageSettings.OverrideKeybindBehavior.DisableAllNewHotkeys)
			{
				return;
			}
			if (InventoryGui.IsVisible() && StorageSettings.FavoriteConfig.KeepItemKey.Value.IsDown())
			{
				var gui = InventoryGui.instance;
				if (gui.m_dragItem != null || gui.m_splitDialog.IsActive || GridSelection.Dragging ||
					GridHover.Cell(gui.m_playerGrid) is not { } slot) return;
				var item = player.GetInventory().GetItemAt(slot.x, slot.y);
				if (item == null) return;
				KeptItems.Toggle(player, item);
				gui.UpdateCraftingPanel(false);
				return;
			}
			if (StorageSettings.QuickStackConfig.QuickStackKeybind.Value.IsKeyDown())
			{
				StorageTransfers.DoQuickStack(player);
			}
			else if (StorageSettings.RestockConfig.RestockKeybind.Value.IsKeyDown())
			{
				StorageTransfers.DoRestock(player);
			}
			else
			{
				if (!InventoryGui.IsVisible())
				{
					return;
				}
				if (StorageSettings.SortConfig.SortKeybind.Value.IsKeyDown())
				{
					SortModule.DoSort(player);
					return;
				}
				if (!CompatibilitySupport.DisallowAllTrashCanFeatures())
				{
					if (StorageSettings.TrashConfig.QuickTrashKeybind.Value.IsKeyDown())
					{
						TrashModule.AttemptQuickTrash();
						return;
					}
					if (StorageSettings.TrashConfig.TrashKeybind.Value.IsKeyDown())
					{
						TrashModule.TrashOrTrashFlagItem();
						return;
					}
				}
				if (StorageSettings.StoreTakeAllConfig.TakeAllKeybind.Value.IsKeyDown())
				{
					StorageTransfers.DoTakeAllWithKeybind(player);
				}
				else if (StorageSettings.StoreTakeAllConfig.StoreAllKeybind.Value.IsKeyDown())
				{
					StorageTransfers.DoStoreAllWithKeybind(player);
				}
			}
		}

		private static void HandleControllerKeys(Player player)
		{
			if (!InventoryGui.IsVisible())
			{
				return;
			}
			if (ZInput.GetButtonDown("JoyBack"))
			{
				SortModule.DoSort(player);
			}
			else if (ZInput.GetButtonDown("JoyRStick"))
			{
				StorageTransfers.DoStoreAllWithKeybind(player);
			}
			else if (StorageSettings.ControllerConfig.ControllerDPadUsageInInventoryGrid.Value != StorageSettings.DPadUsage.InventorySlotMovement && (StorageSettings.ControllerConfig.ControllerDPadUsageInInventoryGrid.Value != StorageSettings.DPadUsage.KeybindsWhileHoldingModifierKey || StorageSettings.ControllerConfig.ControllerDPadUsageModifierKeybind.Value.IsKeyHeld()))
			{
				if (ZInput.GetButtonDown("JoyDPadDown"))
				{
					StorageTransfers.DoQuickStack(player);
				}
				else if (ZInput.GetButtonDown("JoyDPadUp"))
				{
					StorageTransfers.DoRestock(player);
				}
				else if (ZInput.GetButtonDown("JoyDPadLeft"))
				{
					FavoritingMode.ToggleFavoriteToggling();
				}
				else if (!CompatibilitySupport.DisallowAllTrashCanFeatures() && ZInput.GetButtonDown("JoyDPadRight"))
				{
					TrashModule.TrashOrTrashFlagItem();
				}
			}
		}
	}

	internal const string joyTranslationPrefix = "KEY_";

	internal const string joyGetButtonDownPrefix = "Joy";

	internal const string joySort = "Back";

	internal const string joyStoreAll = "RStick";

	internal const string joyQuickStack = "DPadDown";

	internal const string joyRestock = "DPadUp";

	internal const string joyFavoriteToggling = "DPadLeft";

	internal const string joyTrash = "DPadRight";

	public static bool IgnoreKeyPresses() => TrashDialog.BlocksInput || GameplayWindows.AnyOpen || InputBlocked();

	internal static bool InputBlocked()
	{
		return ConfigActions.ManagerOpen || IgnoreKeyPressesDueToPlayer(Player.m_localPlayer) || !ZNetScene.instance || Minimap.IsOpen() || Menu.IsVisible() || Console.IsVisible() || StoreGui.IsVisible() || TextInput.IsVisible() || ((bool)Chat.instance && Chat.instance.HasFocus()) || ((bool)ZNet.instance && ZNet.instance.InPasswordDialog()) || ((bool)TextViewer.instance && TextViewer.instance.IsVisible());
	}

	private static bool IgnoreKeyPressesDueToPlayer(Player player)
	{
		return !player || player.InCutscene() || player.IsTeleporting() || player.IsDead() || player.InPlaceMode();
	}

	public static bool IsKeyDown(this KeyboardShortcut shortcut)
	{
		return shortcut.MainKey != KeyCode.None && Input.GetKeyDown(shortcut.MainKey) && shortcut.Modifiers.All(Input.GetKey);
	}

	public static bool IsKeyHeld(this KeyboardShortcut shortcut)
	{
		return shortcut.MainKey != KeyCode.None && Input.GetKey(shortcut.MainKey) && shortcut.Modifiers.All(Input.GetKey);
	}
}
