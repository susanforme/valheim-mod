// Adapted from Goldenrevolver’s Quick Stack Store Sort Trash Restock 1.4.16 (Copyright © Goldenrevolver 2022).
using System;
using System.Collections;
using System.Collections.Generic;
using AllInOne.Logistics;
using BepInEx.Configuration;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using AllInOne;

namespace AllInOne.Storage;

internal class ButtonRenderer
{
	internal class MainButtonUpdate
	{
		internal static void UpdateInventoryGuiButtons(InventoryGui __instance)
		{
			if (!hasOpenedInventoryOnce || __instance != InventoryGui.instance)
			{
				return;
			}
			if ((bool)Player.m_localPlayer)
			{
				FavoritingMode.HasCurrentlyToggledFavoriting = false;
				StorageSettings.AutoSortBehavior value = StorageSettings.SortConfig.AutoSort.Value;
				if (value == StorageSettings.AutoSortBehavior.SortPlayerInventoryOnOpen || value == StorageSettings.AutoSortBehavior.Both)
				{
					SortModule.SortPlayerInv(Player.m_localPlayer.GetInventory(), UserConfig.GetPlayerConfig(Player.m_localPlayer.GetPlayerID()));
				}
				if ((bool)__instance.m_currentContainer && (value == StorageSettings.AutoSortBehavior.SortContainerOnOpen || value == StorageSettings.AutoSortBehavior.Both))
				{
					SortModule.SortContainer(__instance.m_currentContainer);
				}
			}
			if (!__instance.m_takeAllButton || !__instance.m_takeAllButton.TryGetComponent<RectTransform>(out var component))
			{
				return;
			}
			ControllerButtonHintHelper.FixTakeAllButtonControllerHint(__instance);
			if (origButtonLength == -1f)
			{
				origButtonLength = component.sizeDelta.x;
				origButtonPosition = component.localPosition;
			}
			if (component.sizeDelta.x == origButtonLength)
			{
				component.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, origButtonLength * 0.9f);
			}
			int num = 0;
			bool value2 = StorageSettings.StoreTakeAllConfig.DisplayStoreAllButton.Value;
			StorageSettings.ShowTwoButtons value3 = StorageSettings.QuickStackConfig.DisplayQuickStackButtons.Value;
			StorageSettings.ShowTwoButtons value4 = StorageSettings.RestockConfig.DisplayRestockButtons.Value;
			StorageSettings.ShowTwoButtons value5 = StorageSettings.SortConfig.DisplaySortButtons.Value;
			if (StorageSettings.GeneralConfig.OverrideButtonDisplay.Value != StorageSettings.OverrideButtonDisplay.DisableAllNewButtons)
			{
				if (value2)
				{
					num++;
				}
				if (value3.ShouldSpawnContainerButton())
				{
					num++;
				}
				if (value4.ShouldSpawnContainerButton())
				{
					num++;
				}
				if (value5.ShouldSpawnContainerButton())
				{
					num++;
				}
			}
			float num2 = component.sizeDelta.y + 8f;
			Vector3 vector = component.localPosition;
			if (component.localPosition == origButtonPosition)
			{
				if (num <= 1)
				{
					vector -= new Vector3(origButtonLength / 2f * 0.100000024f, 0f);
				}
				else
				{
					vector = OppositePositionOfTakeAllButton();
					bool flag = !value3.ShouldSpawnContainerButton();
					vector += new Vector3(origButtonLength - 1f, flag ? 0f : (0f - num2));
				}
				if (!CompatibilitySupport.ShouldBlockChangesToTakeAllButton())
				{
					component.localPosition = vector;
				}
			}
			if (StorageSettings.GeneralConfig.OverrideButtonDisplay.Value == StorageSettings.OverrideButtonDisplay.DisableAllNewButtons)
			{
				return;
			}
			int num3 = 0;
			bool hasSpawnedCurrencyPocketUI = false;
			Transform transform;
			if (CompatibilitySupport.HasPlugin("Azumatt.CurrencyPocket"))
			{
				hasSpawnedCurrencyPocketUI = hasCompletedOpeningInventoryOnce;
				transform = __instance.m_player.transform.Find("CoinPocketUI");
			}
			else
			{
				transform = __instance.m_player.transform.Find("Weight");
			}
			CompatibilitySupport.RandyStatus randyStatus = CompatibilitySupport.HasRandyPlugin();
			if (value5.ShouldSpawnMiniInventoryButton())
			{
				bool flag2 = value5.ShouldShowMiniInventoryButton(__instance);
				if (sortInventoryButton == null)
				{
					sortInventoryButton = CreateMiniButton(__instance, "sortInventoryButton", "Back");
					sortInventoryButton.gameObject.SetActive(flag2);
					if (flag2)
					{
						__instance.StartCoroutine(WaitAFrameToRepositionMiniButton(__instance, sortInventoryButton.transform, transform, ++num3, randyStatus, hasSpawnedCurrencyPocketUI));
					}
					sortInventoryButton.onClick.AddListener(delegate
					{
						SortModule.SortPlayerInv(Player.m_localPlayer.GetInventory(), UserConfig.GetPlayerConfig(Player.m_localPlayer.GetPlayerID()));
					});
				}
				else
				{
					sortInventoryButton.gameObject.SetActive(flag2);
					if (flag2)
					{
						RepositionMiniButton(__instance, sortInventoryButton.transform, transform, ++num3, randyStatus, hasSpawnedCurrencyPocketUI);
					}
				}
			}
			bool flag3 = CompatibilitySupport.AllowAreaStackingRestocking();
			if (flag3 && value4.ShouldSpawnMiniInventoryButton() && StorageSettings.RestockConfig.RestockFromNearbyRange.Value > 0f)
			{
				bool flag4 = value4.ShouldShowMiniInventoryButton(__instance) && (!__instance.m_currentContainer || randyStatus != CompatibilitySupport.RandyStatus.EnabledWithQuickSlots);
				if (restockAreaButton == null)
				{
					restockAreaButton = CreateMiniButton(__instance, "restockAreaButton", "DPadUp");
					restockAreaButton.gameObject.SetActive(flag4);
					if (flag4)
					{
						__instance.StartCoroutine(WaitAFrameToRepositionMiniButton(__instance, restockAreaButton.transform, transform, ++num3, randyStatus, hasSpawnedCurrencyPocketUI));
					}
					restockAreaButton.onClick.AddListener(delegate
					{
						StorageTransfers.DoRestock(Player.m_localPlayer);
					});
				}
				else
				{
					restockAreaButton.gameObject.SetActive(flag4);
					if (flag4)
					{
						RepositionMiniButton(__instance, restockAreaButton.transform, transform, ++num3, randyStatus, hasSpawnedCurrencyPocketUI);
					}
				}
			}
			if (flag3 && value3.ShouldSpawnMiniInventoryButton() && StorageSettings.QuickStackConfig.QuickStackToNearbyRange.Value > 0f)
			{
				bool flag5 = value3.ShouldShowMiniInventoryButton(__instance) && (!__instance.m_currentContainer || randyStatus != CompatibilitySupport.RandyStatus.EnabledWithQuickSlots);
				if (quickStackAreaButton == null)
				{
					quickStackAreaButton = CreateMiniButton(__instance, "quickStackAreaButton", "DPadDown");
					quickStackAreaButton.gameObject.SetActive(flag5);
					if (flag5)
					{
						__instance.StartCoroutine(WaitAFrameToRepositionMiniButton(__instance, quickStackAreaButton.transform, transform, ++num3, randyStatus, hasSpawnedCurrencyPocketUI));
					}
					quickStackAreaButton.onClick.AddListener(delegate
					{
						StorageTransfers.DoQuickStack(Player.m_localPlayer);
					});
				}
				else
				{
					quickStackAreaButton.gameObject.SetActive(flag5);
					if (flag5)
					{
						RepositionMiniButton(__instance, quickStackAreaButton.transform, transform, ++num3, randyStatus, hasSpawnedCurrencyPocketUI);
					}
				}
			}
			StorageSettings.FavoritingToggling value6 = StorageSettings.FavoriteConfig.DisplayFavoriteToggleButton.Value;
			if (value6 != StorageSettings.FavoritingToggling.Disabled)
			{
				int existingMiniButtons;
				Transform anchor;
				if (value6 == StorageSettings.FavoritingToggling.EnabledBottomButton || CompatibilitySupport.HasPlugin("Azumatt.CurrencyPocket"))
				{
					existingMiniButtons = ++num3;
					anchor = transform;
				}
				else
				{
					existingMiniButtons = -1;
					anchor = __instance.m_player.transform.Find("Armor");
				}
				bool flag6 = !__instance.m_currentContainer || randyStatus != CompatibilitySupport.RandyStatus.EnabledWithQuickSlots;
				if (favoritingTogglingButton == null)
				{
					favoritingTogglingButton = CreateMiniButton(__instance, "favoritingTogglingButton", "DPadLeft");
					favoritingTogglingButton.gameObject.SetActive(flag6);
					favoritingTogglingButtonText = favoritingTogglingButton.transform.Find("Text").GetComponent<TextMeshProUGUI>();
					FavoritingMode.RefreshDisplay();
					if (flag6)
					{
						__instance.StartCoroutine(WaitAFrameToRepositionMiniButton(__instance, favoritingTogglingButton.transform, anchor, existingMiniButtons, randyStatus, hasSpawnedCurrencyPocketUI));
					}
					favoritingTogglingButton.onClick.AddListener(delegate
					{
						FavoritingMode.ToggleFavoriteToggling();
					});
				}
				else
				{
					favoritingTogglingButton.gameObject.SetActive(flag6);
					if (flag6)
					{
						RepositionMiniButton(__instance, favoritingTogglingButton.transform, anchor, existingMiniButtons, randyStatus, hasSpawnedCurrencyPocketUI);
					}
				}
			}
			int num4 = 0;
			if (value3.ShouldSpawnContainerButton())
			{
				if (quickStackToContainerButton == null)
				{
					quickStackToContainerButton = CreateBigButton(__instance, "quickStackToContainerButton", "DPadDown");
					if (CompatibilitySupport.ShouldBlockChangesToTakeAllButton() && randyStatus != CompatibilitySupport.RandyStatus.EnabledWithQuickSlots)
					{
						MoveButtonToIndex(ref quickStackToContainerButton, vector, 0f, num, 1);
					}
					else
					{
						bool forcePutAtOppositeOfTakeAll = randyStatus == CompatibilitySupport.RandyStatus.EnabledWithQuickSlots || CompatibilitySupport.HasPlugin("Azumatt.CurrencyPocket");
						MoveButtonToIndex(ref quickStackToContainerButton, vector, 0f - num2, num, 1, forcePutAtOppositeOfTakeAll);
					}
					quickStackToContainerButton.onClick.AddListener(delegate
					{
						StorageTransfers.DoQuickStack(Player.m_localPlayer, onlyQuickStackToCurrentContainer: true);
					});
				}
				quickStackToContainerButton.gameObject.SetActive(value3.ShouldShowContainerButton(__instance));
			}
			if (value2)
			{
				if (storeAllButton == null)
				{
					storeAllButton = CreateBigButton(__instance, "storeAllButton", "RStick");
					MoveButtonToIndex(ref storeAllButton, vector, num2, num, ++num4);
					storeAllButton.onClick.AddListener(delegate
					{
						StorageTransfers.StoreAllItemsInOrder(Player.m_localPlayer);
					});
				}
				storeAllButton.gameObject.SetActive(__instance.m_currentContainer != null);
			}
			if (value4.ShouldSpawnContainerButton())
			{
				if (restockFromContainerButton == null)
				{
					restockFromContainerButton = CreateBigButton(__instance, "restockFromContainerButton", "DPadUp");
					MoveButtonToIndex(ref restockFromContainerButton, vector, num2, num, ++num4);
					restockFromContainerButton.onClick.AddListener(delegate
					{
						StorageTransfers.DoRestock(Player.m_localPlayer, RestockOnlyFromCurrentContainerOverride: true);
					});
				}
				restockFromContainerButton.gameObject.SetActive(value4.ShouldShowContainerButton(__instance));
			}
			if (value5.ShouldSpawnContainerButton())
			{
				if (sortContainerButton == null)
				{
					sortContainerButton = CreateBigButton(__instance, "sortContainerButton", "Back");
					MoveButtonToIndex(ref sortContainerButton, vector, num2, num, ++num4);
					sortContainerButton.onClick.AddListener(delegate
					{
						SortModule.SortContainer(__instance.m_currentContainer);
					});
				}
				sortContainerButton.gameObject.SetActive(value5.ShouldShowContainerButton(__instance));
			}
			if (!CompatibilitySupport.ShouldBlockChangesToTakeAllButton())
			{
				component.gameObject.SetActive(__instance.m_currentContainer != null);
			}
			if ((bool)__instance.m_stackAllButton && __instance.m_stackAllButton.TryGetComponent<RectTransform>(out var component2))
			{
				bool active = randyStatus != CompatibilitySupport.RandyStatus.EnabledWithQuickSlots && !StorageSettings.QuickStackConfig.HideBaseGamePlaceStacksButton.Value;
				component2.gameObject.SetActive(active);
			}
			OnButtonTextTranslationSettingChanged(includeTrashButton: false);
		}
	}

	internal static bool hasOpenedInventoryOnce = false;

	internal static bool hasCompletedOpeningInventoryOnce = false;

	internal static float origButtonLength = -1f;

	internal static Vector3 origButtonPosition;

	internal static TextMeshProUGUI favoritingTogglingButtonText;

	internal static Button favoritingTogglingButton;

	internal static Button quickStackAreaButton;

	internal static Button sortInventoryButton;

	internal static Button restockAreaButton;

	internal static Button quickStackToContainerButton;

	internal static Button storeAllButton;

	internal static Button sortContainerButton;

	internal static Button restockFromContainerButton;

	// Keep the actual mini buttons, including their visibility preferences,
	// controller hints, custom labels and listeners. Restore before vanilla layout.
	private static readonly Dictionary<Button, (Transform Parent, Vector2 Position, Vector2 Size, bool Enabled)> docked = new();

	internal static void DockWarehouseButtons(RectTransform rail, bool ready)
	{
		int index = 0;
		void Dock(Button button)
		{
			if (!button || !button.gameObject.activeSelf) return;
			var rect = (RectTransform)button.transform;
			if (!docked.TryGetValue(button, out var original))
			{
				original = (rect.parent, rect.anchoredPosition, rect.sizeDelta, button.interactable);
				docked.Add(button, original);
				rect.SetParent(rail, false);
				rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, rail.rect.width);
				rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, StorageLayout.ActionHeight);
				if (button == quickStackAreaButton) UpdateDepositCaption();
			}
			float center = StorageLayout.ActionTop(index++) + StorageLayout.ActionHeight / 2;
			rect.localPosition = new Vector3(rail.rect.width / 2, -center) - (Vector3)rect.rect.center;
			button.interactable = ready && original.Enabled;
		}
		Dock(sortInventoryButton);
		Dock(restockAreaButton);
		Dock(quickStackAreaButton);
	}

	internal static void RestoreWarehouseButtons()
	{
		bool restoreCaption = quickStackAreaButton && docked.ContainsKey(quickStackAreaButton);
		foreach (var pair in docked)
		{
			if (!pair.Key || !pair.Value.Parent) continue;
			var rect = (RectTransform)pair.Key.transform;
			rect.SetParent(pair.Value.Parent, false);
			rect.sizeDelta = pair.Value.Size;
			rect.anchoredPosition = pair.Value.Position;
			pair.Key.interactable = pair.Value.Enabled;
		}
		docked.Clear();
		if (restoreCaption) UpdateDepositCaption();
	}

	private const float shrinkFactor = 0.9f;

	private const int vPadding = 8;

	private const int hAlign = 1;

	private const int miniButtonSize = 38;

	private const int miniButtonHPadding = 2;

	private const float normalMiniButtonVOffset = -56f;

	private const float lowerMiniButtonVOffset = -75f;

	private static void MoveButtonToIndex(ref Button buttonToMove, Vector3 startVector, float vOffset, int visibleExtraButtons, int buttonsBelowTakeAll, bool forcePutAtOppositeOfTakeAll = false)
	{
		if (visibleExtraButtons == 1 || forcePutAtOppositeOfTakeAll)
		{
			buttonToMove.transform.localPosition = OppositePositionOfTakeAllButton();
			return;
		}
		buttonToMove.transform.localPosition = startVector;
		buttonToMove.transform.localPosition -= new Vector3(0f, (float)buttonsBelowTakeAll * vOffset);
	}

	private static Vector3 OppositePositionOfTakeAllButton()
	{
		float num = origButtonLength / 2f * 0.100000024f;
		return origButtonPosition + new Vector3(440f + num, 0f);
	}

	public static string SortCriteriaToShortHumanReadableString(StorageSettings.SortCriteriaEnum sortingCriteria)
	{
		return sortingCriteria switch
		{
			StorageSettings.SortCriteriaEnum.InternalName => LocalizationConfig.GetRelevantTranslation(LocalizationConfig.SortByInternalNameLabel, "SortByInternalNameLabel"),
			StorageSettings.SortCriteriaEnum.TranslatedName => LocalizationConfig.GetRelevantTranslation(LocalizationConfig.SortByTranslatedNameLabel, "SortByTranslatedNameLabel"),
			StorageSettings.SortCriteriaEnum.Value => LocalizationConfig.GetRelevantTranslation(LocalizationConfig.SortByValueLabel, "SortByValueLabel"),
			StorageSettings.SortCriteriaEnum.Weight => LocalizationConfig.GetRelevantTranslation(LocalizationConfig.SortByWeightLabel, "SortByWeightLabel"),
			StorageSettings.SortCriteriaEnum.Type => LocalizationConfig.GetRelevantTranslation(LocalizationConfig.SortByTypeLabel, "SortByTypeLabel"),
			_ => "invalid",
		};
	}

	private static Button CreateAbstractButton(InventoryGui instance, string name, string joyHint, Transform parent)
	{
		UIGamePad component = instance.m_takeAllButton.GetComponent<UIGamePad>();
		bool enabled = component.enabled;
		component.enabled = false;
		Button button = UnityEngine.Object.Instantiate(instance.m_takeAllButton, parent);
		component.enabled = enabled;
		button.name = name;
		button.onClick.RemoveAllListeners();
		instance.StartCoroutine(ControllerButtonHintHelper.WaitAFrameToSetupControllerHint(button, joyHint));
		return button;
	}

	private static Button CreateBigButton(InventoryGui instance, string name, string joyHint)
	{
		return CreateAbstractButton(instance, name, joyHint, instance.m_takeAllButton.transform.parent);
	}

	private static Button CreateMiniButton(InventoryGui instance, string name, string joyHint)
	{
		Button button = CreateAbstractButton(instance, name, joyHint, instance.m_player.transform);
		RectTransform rectTransform = (RectTransform)button.transform;
		rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 38f);
		rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 38f);
		return button;
	}

	private static void RepositionMiniButton(InventoryGui instance, Transform button, Transform anchor, int existingMiniButtons, CompatibilitySupport.RandyStatus randyStatus, bool hasSpawnedCurrencyPocketUI)
	{
		RestoreWarehouseButtons();
		float num = ((CompatibilitySupport.HasPlugin("Azumatt.CurrencyPocket") && !hasSpawnedCurrencyPocketUI) ? 45f : 0f);
		if (existingMiniButtons == -1)
		{
			button.localPosition = anchor.localPosition + new Vector3(1f, 70f + num);
			return;
		}
		float num2 = 40 * (existingMiniButtons - 1);
		if (randyStatus == CompatibilitySupport.RandyStatus.EnabledWithQuickSlots)
		{
			float y = 0f - num2 + -56f + num;
			button.localPosition = anchor.localPosition + new Vector3(1f, y);
			return;
		}
		float y2;
		if (CompatibilitySupport.HasPlugin("Azumatt.CurrencyPocket"))
		{
			y2 = -54f + num;
		}
		else
		{
			bool flag = CompatibilitySupport.HasPluginThatRequiresMiniButtonVMove() && (instance.m_player.Find("AzuEquipmentBkg") != null || instance.m_player.Find("EquipmentBkg") != null);
			y2 = ((flag || randyStatus == CompatibilitySupport.RandyStatus.EnabledWithoutQuickSlots) ? (-75f) : (-56f));
		}
		button.localPosition = anchor.localPosition + new Vector3(1f + num2, y2);
	}

	internal static IEnumerator WaitAFrameToRepositionMiniButton(InventoryGui instance, Transform button, Transform anchor, int existingMiniButtons, CompatibilitySupport.RandyStatus randyStatus, bool hasSpawnedCurrencyPocketUI)
	{
		yield return null;
		RepositionMiniButton(instance, button, anchor, existingMiniButtons, randyStatus, hasSpawnedCurrencyPocketUI);
	}

	internal static IEnumerator WaitAFrameToUpdateUIElements(InventoryGui instance, bool includeTrashButton)
	{
		yield return null;
		if (!(instance == null))
		{
			MainButtonUpdate.UpdateInventoryGuiButtons(instance);
			if (includeTrashButton)
			{
				TrashModule.TrashItemsPatches.UpdateTrashCanUI(instance);
			}
		}
	}

	internal static void OnButtonRelevantSettingChanged(bool includeTrashButton = false)
	{
		if (!hasOpenedInventoryOnce || !TrashModule.TrashItemsPatches.hasOpenedInventoryOnce)
		{
			return;
		}
		if (InventoryGui.instance != null)
		{
			Button takeAllButton = InventoryGui.instance.m_takeAllButton;
			if (takeAllButton != null && !CompatibilitySupport.ShouldBlockChangesToTakeAllButton())
			{
				takeAllButton.transform.localPosition = origButtonPosition;
			}
		}
		RestoreWarehouseButtons();
		Button[] array = new Button[8] { storeAllButton, quickStackToContainerButton, sortContainerButton, restockFromContainerButton, sortInventoryButton, quickStackAreaButton, restockAreaButton, favoritingTogglingButton };
		Button[] array2 = array;
		foreach (Button button in array2)
		{
			if (button != null)
			{
				UnityEngine.Object.Destroy(button.gameObject);
			}
		}
		favoritingTogglingButtonText = null;
		if (includeTrashButton && TrashModule.trashRoot != null)
		{
			UnityEngine.Object.Destroy(TrashModule.trashRoot.gameObject);
		}
		if (InventoryGui.instance) InventoryGui.instance.StartCoroutine(WaitAFrameToUpdateUIElements(InventoryGui.instance, includeTrashButton));
	}

	private static void UpdateDepositCaption()
	{
		if (!quickStackAreaButton) return;
		var label = quickStackAreaButton.GetComponentInChildren<TextMeshProUGUI>(true);
		if (!label) return;
		var custom = LocalizationConfig.QuickStackLabelCharacter;
		label.text = docked.ContainsKey(quickStackAreaButton) && string.IsNullOrWhiteSpace(custom?.Value)
			? Loc.T("logistics.window.quickStack")
			: LocalizationConfig.GetRelevantTranslation(custom, "QuickStackLabelCharacter");
	}

	private static void UpdateButtonTextTranslation(Button button, ConfigEntry<string> overrideConfig, string configName)
	{
		if (button != null)
		{
			TextMeshProUGUI componentInChildren = button.GetComponentInChildren<TextMeshProUGUI>();
			if (componentInChildren != null)
			{
				componentInChildren.text = LocalizationConfig.GetRelevantTranslation(overrideConfig, configName);
			}
		}
	}

	internal static void OnButtonTextTranslationSettingChanged(bool includeTrashButton = true)
	{
		if (InventoryGui.instance != null)
		{
			Button takeAllButton = InventoryGui.instance.m_takeAllButton;
			if (takeAllButton != null)
			{
				TextMeshProUGUI componentInChildren = takeAllButton.GetComponentInChildren<TextMeshProUGUI>();
				if (componentInChildren != null)
				{
					componentInChildren.text = ((!string.IsNullOrWhiteSpace(LocalizationConfig.TakeAllLabel.Value)) ? LocalizationConfig.TakeAllLabel.Value : Localization.instance.Translate("inventory_takeall"));
				}
			}
		}
		UpdateButtonTextTranslation(storeAllButton, LocalizationConfig.StoreAllLabel, "StoreAllLabel");
		UpdateButtonTextTranslation(quickStackToContainerButton, LocalizationConfig.QuickStackLabel, "QuickStackLabel");
		UpdateButtonTextTranslation(restockFromContainerButton, LocalizationConfig.RestockLabel, "RestockLabel");
		UpdateButtonTextTranslation(sortInventoryButton, LocalizationConfig.SortLabelCharacter, "SortLabelCharacter");
		UpdateDepositCaption();
		UpdateButtonTextTranslation(restockAreaButton, LocalizationConfig.RestockLabelCharacter, "RestockLabelCharacter");
		if (sortContainerButton != null)
		{
			TextMeshProUGUI componentInChildren2 = sortContainerButton.GetComponentInChildren<TextMeshProUGUI>();
			if (componentInChildren2 != null)
			{
				string text = LocalizationConfig.GetRelevantTranslation(LocalizationConfig.SortLabel, "SortLabel");
				if (StorageSettings.SortConfig.DisplaySortCriteriaInLabel.Value)
				{
					text = text + " (" + SortCriteriaToShortHumanReadableString(StorageSettings.SortConfig.SortCriteria.Value) + ")";
				}
				componentInChildren2.text = text;
			}
		}
		if (includeTrashButton && TrashModule.trashButton != null)
		{
			TextMeshProUGUI componentInChildren3 = TrashModule.trashButton.GetComponentInChildren<TextMeshProUGUI>();
			if (componentInChildren3 != null)
			{
				componentInChildren3.text = LocalizationConfig.GetRelevantTranslation(LocalizationConfig.TrashLabel, "TrashLabel");
			}
		}
	}
}

internal class ButtonUIPatches
{
	[HarmonyPatch(typeof(InventoryGui))]
	internal static class PatchInventoryGui
	{
		[HarmonyPriority(300)]
		[HarmonyPatch("Show")]
		[HarmonyPostfix]
		private static void Show_Postfix(InventoryGui __instance)
		{
			ButtonRenderer.hasOpenedInventoryOnce = true;
			ButtonRenderer.MainButtonUpdate.UpdateInventoryGuiButtons(__instance);
			ButtonRenderer.hasCompletedOpeningInventoryOnce = true;
		}

		[HarmonyPriority(300)]
		[HarmonyPatch("Hide")]
		[HarmonyPostfix]
		private static void CloseInventory_Postfix()
		{
			FavoritingMode.HasCurrentlyToggledFavoriting = false;
		}

		[HarmonyPriority(300)]
		[HarmonyPatch("CloseContainer")]
		[HarmonyPostfix]
		public static void CloseContainer_Postfix(InventoryGui __instance)
		{
			if (__instance.m_currentContainer != null)
			{
				return;
			}
			Button[] array = new Button[4]
			{
				ButtonRenderer.storeAllButton,
				ButtonRenderer.quickStackToContainerButton,
				ButtonRenderer.sortContainerButton,
				ButtonRenderer.restockFromContainerButton
			};
			Button[] array2 = array;
			foreach (Button button in array2)
			{
				if (!(button == null))
				{
					button.gameObject.SetActive(value: false);
				}
			}
		}
	}

	[HarmonyPatch(typeof(Game))]
	internal static class PatchGame
	{
		[HarmonyPatch("Logout")]
		[HarmonyPrefix]
		internal static void ResetOnLogout()
		{
			ContainerScanner.Reset();
			UserConfig.Clear();
			ButtonRenderer.hasOpenedInventoryOnce = false;
			TrashModule.TrashItemsPatches.hasOpenedInventoryOnce = false;
			ButtonRenderer.hasCompletedOpeningInventoryOnce = false;
			ButtonRenderer.origButtonLength = -1f;
			ButtonRenderer.origButtonPosition = default(Vector3);
		}
	}
}
internal static class TwoButtonExtension
{
	internal static bool ShouldSpawnMiniInventoryButton(this StorageSettings.ShowTwoButtons showTwoButtons)
	{
		if ((uint)showTwoButtons <= 1u || showTwoButtons == StorageSettings.ShowTwoButtons.BothButDependingOnContext)
		{
			return true;
		}
		return false;
	}

	internal static bool ShouldShowMiniInventoryButton(this StorageSettings.ShowTwoButtons showTwoButtons, InventoryGui gui)
	{
		switch (showTwoButtons)
		{
		case StorageSettings.ShowTwoButtons.Both:
		case StorageSettings.ShowTwoButtons.OnlyInventoryButton:
			return true;
		case StorageSettings.ShowTwoButtons.BothButDependingOnContext:
			return !gui.m_currentContainer;
		default:
			return false;
		}
	}

	internal static bool ShouldSpawnContainerButton(this StorageSettings.ShowTwoButtons showTwoButtons)
	{
		if (showTwoButtons == StorageSettings.ShowTwoButtons.Both || (uint)(showTwoButtons - 2) <= 1u)
		{
			return true;
		}
		return false;
	}

	internal static bool ShouldShowContainerButton(this StorageSettings.ShowTwoButtons showTwoButtons, InventoryGui gui)
	{
		switch (showTwoButtons)
		{
		case StorageSettings.ShowTwoButtons.Both:
		case StorageSettings.ShowTwoButtons.OnlyContainerButton:
			return true;
		case StorageSettings.ShowTwoButtons.BothButDependingOnContext:
			return gui.m_currentContainer;
		default:
			return false;
		}
	}
}
