// Adapted from Goldenrevolver’s Quick Stack Store Sort Trash Restock 1.4.16 (Copyright © Goldenrevolver 2022).
using System.Linq;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;
using AllInOne;

namespace QuickStackStore;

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
				if (QSSConfig.FavoriteConfig.FavoriteToggleButtonStyle.Value == QSSConfig.FavoriteToggleButtonStyle.TextStarInItemFavoriteColor)
				{
					string text = ColorUtility.ToHtmlStringRGB(QSSConfig.FavoriteConfig.BorderColorFavoritedItem.Value);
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
		return HasCurrentlyToggledFavoriting || QSSConfig.FavoriteConfig.FavoritingModifierKeybind1.Value.IsKeyHeld() || QSSConfig.FavoriteConfig.FavoritingModifierKeybind2.Value.IsKeyHeld();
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
		public static void Postfix_Patch(Player __instance)
		{
			if (AllInOne.Settings.Ready && Player.m_localPlayer == __instance && !IgnoreKeyPresses())
			{
				if (ZInput.IsGamepadActive() && QSSConfig.ControllerConfig.UseHardcodedControllerSupport.Value)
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
			if (QSSConfig.GeneralConfig.OverrideKeybindBehavior.Value == QSSConfig.OverrideKeybindBehavior.DisableAllNewHotkeys)
			{
				return;
			}
			if (QSSConfig.QuickStackConfig.QuickStackKeybind.Value.IsKeyDown())
			{
				QuickStackModule.DoQuickStack(player);
			}
			else if (QSSConfig.RestockConfig.RestockKeybind.Value.IsKeyDown())
			{
				RestockModule.DoRestock(player);
			}
			else
			{
				if (!InventoryGui.IsVisible())
				{
					return;
				}
				if (QSSConfig.SortConfig.SortKeybind.Value.IsKeyDown())
				{
					SortModule.DoSort(player);
					return;
				}
				if (!CompatibilitySupport.DisallowAllTrashCanFeatures())
				{
					if (QSSConfig.TrashConfig.QuickTrashKeybind.Value.IsKeyDown())
					{
						TrashModule.AttemptQuickTrash();
						return;
					}
					if (QSSConfig.TrashConfig.TrashKeybind.Value.IsKeyDown())
					{
						TrashModule.TrashOrTrashFlagItem(usedFromHotkey: true);
						return;
					}
				}
				if (QSSConfig.StoreTakeAllConfig.TakeAllKeybind.Value.IsKeyDown())
				{
					StoreTakeAllModule.DoTakeAllWithKeybind(player);
				}
				else if (QSSConfig.StoreTakeAllConfig.StoreAllKeybind.Value.IsKeyDown())
				{
					StoreTakeAllModule.DoStoreAllWithKeybind(player);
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
				StoreTakeAllModule.DoStoreAllWithKeybind(player);
			}
			else if (QSSConfig.ControllerConfig.ControllerDPadUsageInInventoryGrid.Value != QSSConfig.DPadUsage.InventorySlotMovement && (QSSConfig.ControllerConfig.ControllerDPadUsageInInventoryGrid.Value != QSSConfig.DPadUsage.KeybindsWhileHoldingModifierKey || QSSConfig.ControllerConfig.ControllerDPadUsageModifierKeybind.Value.IsKeyHeld()))
			{
				if (ZInput.GetButtonDown("JoyDPadDown"))
				{
					QuickStackModule.DoQuickStack(player);
				}
				else if (ZInput.GetButtonDown("JoyDPadUp"))
				{
					RestockModule.DoRestock(player);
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

	public static bool IgnoreKeyPresses() => GameplayWindows.AnyOpen || InputBlocked();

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
