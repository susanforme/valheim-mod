// Adapted from Goldenrevolver’s Quick Stack Store Sort Trash Restock 1.4.16 (Copyright © Goldenrevolver 2022).
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using AllInOne;

namespace AllInOne.Storage;

internal class TrashModule
{
	[HarmonyPatch(typeof(InventoryGui))]
	internal static class TrashItemsPatches
	{
		internal static bool hasOpenedInventoryOnce;

		[HarmonyPriority(300)]
		[HarmonyPatch("Show")]
		[HarmonyPostfix]
		private static void Show_Postfix(InventoryGui __instance)
		{
			hasOpenedInventoryOnce = true;
			UpdateTrashCanUI(__instance);
		}

		internal static void UpdateTrashCanUI(InventoryGui __instance)
		{
			if (hasOpenedInventoryOnce && !(__instance != InventoryGui.instance) && !(trashRoot != null) && !CompatibilitySupport.DisallowAllTrashCanFeatures() && !CompatibilitySupport.HasPlugin("randyknapp.mods.auga") && StorageSettings.GeneralConfig.OverrideButtonDisplay.Value != StorageSettings.OverrideButtonDisplay.DisableAllNewButtons && StorageSettings.TrashConfig.DisplayTrashCanUI.Value)
			{
				Transform transform = __instance.m_player.transform;
				Transform transform2 = transform.Find("Armor");
				trashRoot = UnityEngine.Object.Instantiate(transform2, transform);
				trashRoot.SetSiblingIndex(transform2.GetSiblingIndex() + 1);
				trashButton = trashRoot.gameObject.AddComponent<TrashButton>();
			}
		}

		[HarmonyPatch("Hide")]
		[HarmonyPostfix]
		private static void Hide_Postfix()
		{
			OnChoice();
		}

		[HarmonyPatch("UpdateItemDrag")]
		[HarmonyPostfix]
		private static void UpdateItemDrag_Postfix(InventoryGui __instance, ItemDrop.ItemData ___m_dragItem, Inventory ___m_dragInventory, int ___m_dragAmount)
		{
			if (!AllInOne.Settings.Ready || dialog != null || clickState == ClickState.None)
			{
				return;
			}
			if (___m_dragItem == null)
			{
				if (clickState == ClickState.ClickedQuickTrash)
				{
					DoQuickTrash();
				}
				clickState = ClickState.None;
				return;
			}
			if (___m_dragInventory == null || !___m_dragInventory.ContainsItem(___m_dragItem))
			{
				clickState = ClickState.None;
				return;
			}
			Player localPlayer = Player.m_localPlayer;
			UserConfig playerConfig = UserConfig.GetPlayerConfig(localPlayer.GetPlayerID());
			if (clickState == ClickState.ClickedTrashFlagging)
			{
				if (!playerConfig.ToggleItemNameTrashFlagging(InventoryGui.instance.m_dragItem.m_shared))
				{
					localPlayer.Message(MessageHud.MessageType.Center, LocalizationConfig.GetRelevantTranslation(LocalizationConfig.CantTrashFlagFavoritedItemWarning, "CantTrashFlagFavoritedItemWarning"), 0, (Sprite)null, false);
				}
				clickState = ClickState.None;
			}
			else
			{
				if (clickState != ClickState.ClickedTrash)
				{
					return;
				}
				if (localPlayer.GetInventory() == ___m_dragInventory && ___m_dragItem.m_gridPos.y == 0 && (StorageSettings.GeneralConfig.OverrideHotkeyBarBehavior.Value == StorageSettings.OverrideHotkeyBarBehavior.NeverAffectHotkeyBar || !StorageSettings.TrashConfig.TrashingCanAffectHotkeyBar.Value))
				{
					localPlayer.Message(MessageHud.MessageType.Center, LocalizationConfig.GetRelevantTranslation(LocalizationConfig.CantTrashHotkeyBarItemWarning, "CantTrashHotkeyBarItemWarning"), 0, (Sprite)null, false);
					clickState = ClickState.None;
					return;
				}
				if ((localPlayer.GetInventory() == ___m_dragInventory && playerConfig.IsSlotFavorited(___m_dragItem.m_gridPos)) || playerConfig.IsItemNameFavorited(___m_dragItem.m_shared))
				{
					localPlayer.Message(MessageHud.MessageType.Center, LocalizationConfig.GetRelevantTranslation(LocalizationConfig.CantTrashFavoritedItemWarning, "CantTrashFavoritedItemWarning"), 0, (Sprite)null, false);
					clickState = ClickState.None;
					return;
				}
				StorageSettings.ShowConfirmDialogOption value = StorageSettings.TrashConfig.ShowConfirmDialogForNormalItem.Value;
				if (value == StorageSettings.ShowConfirmDialogOption.Always || (value == StorageSettings.ShowConfirmDialogOption.WhenNotTrashFlagged && !playerConfig.IsItemNameConsideredTrashFlagged(___m_dragItem.m_shared)))
				{
					ShowConfirmDialog(___m_dragItem, ___m_dragAmount, delegate
					{
						TrashItem(__instance, ___m_dragInventory, ___m_dragItem, ___m_dragAmount);
					});
				}
				else
				{
					TrashItem(__instance, ___m_dragInventory, ___m_dragItem, ___m_dragAmount);
				}
				clickState = ClickState.None;
			}
		}
	}

	[HarmonyPatch(typeof(Player))]
	internal static class TrashItemPlayerPatches
	{
		[HarmonyPatch("AutoPickup")]
		[HarmonyTranspiler]
		private static IEnumerable<CodeInstruction> AutoPickupTranspiler(IEnumerable<CodeInstruction> instructions)
		{
			FieldInfo autoPickupField = AccessTools.DeclaredField(typeof(ItemDrop), "m_autoPickup");
			MethodInfo operand = AccessTools.DeclaredMethod(typeof(TrashItemPlayerPatches), "ShouldAutoPickup");
			return new CodeMatcher(instructions).MatchForward(false, new CodeMatch((CodeInstruction i) => i.LoadsField(autoPickupField))).InsertAndAdvance(new CodeInstruction(OpCodes.Dup)).Advance(1)
				.InsertAndAdvance(new CodeInstruction(OpCodes.Ldarg_0))
				.InsertAndAdvance(new CodeInstruction(OpCodes.Call, operand))
				.Instructions();
		}

		public static bool ShouldAutoPickup(ItemDrop itemDrop, bool isAutoPickupable, Player player)
		{
			if (!itemDrop || itemDrop.m_itemData == null || itemDrop.m_itemData.m_shared == null)
			{
				return isAutoPickupable;
			}
			if (!AllInOne.Settings.Ready || player == null || player != Player.m_localPlayer || !StorageSettings.TrashConfig.PreventAutoPickupOfTrashFlaggedItems.Value)
			{
				return isAutoPickupable;
			}
			if (!isAutoPickupable)
			{
				return isAutoPickupable;
			}
			UserConfig playerConfig = UserConfig.GetPlayerConfig(player.GetPlayerID());
			return !playerConfig.IsItemNameConsideredTrashFlagged(itemDrop.m_itemData.m_shared);
		}
	}

	public class TrashButton : MonoBehaviour
	{
		protected RectTransform rectTransform;

		protected GameObject buttonGo;

		protected void Awake()
		{
			if (InventoryGui.instance == null)
			{
				return;
			}
			Transform transform = InventoryGui.instance.m_player.transform;
			GetComponent<RectTransform>().anchoredPosition -= new Vector2(0f, 78f);
			Transform transform2 = base.transform.Find("ac_text");
			Transform transform3 = base.transform.Find("armor_icon");
			if (!transform2 || !transform3)
			{
				if (!transform2)
				{
					Helper.LogO("ac_text not found!");
				}
				if (!transform3)
				{
					Helper.LogO("armor_icon not found!");
				}
				Helper.LogO("If you are using Better UI Reforged, this happens the moment you edit the config to reenable the trash can UI while already ingame. A simple log out to main menu and log back in will fix this, don't worry about it. If not, please report this on the mod page or on github.");
				return;
			}
			transform2.GetComponent<TextMeshProUGUI>().text = LocalizationConfig.GetRelevantTranslation(LocalizationConfig.TrashLabel, "TrashLabel");
			transform2.GetComponent<TextMeshProUGUI>().color = StorageSettings.TrashConfig.TrashLabelColor.Value;
			transform2.GetComponent<RectTransform>().sizeDelta -= new Vector2(9f, 0f);
			transform3.GetComponent<Image>().sprite = trashSprite;
			base.transform.gameObject.name = "Trash";
			buttonGo = new GameObject("ButtonCanvas");
			rectTransform = buttonGo.AddComponent<RectTransform>();
			rectTransform.transform.SetParent(base.transform.transform, worldPositionStays: true);
			rectTransform.anchoredPosition = Vector2.zero;
			rectTransform.sizeDelta = new Vector2(70f, 74f);
			Button button = buttonGo.AddComponent<Button>();
			button.onClick.AddListener(delegate
			{
				TrashOrTrashFlagItem();
			});
			ControllerButtonHintHelper.AddControllerTooltipToTrashCan(button, transform3);
			Image image = buttonGo.AddComponent<Image>();
			image.color = new Color(0f, 0f, 0f, 0f);
			Transform transform4 = transform.Find("selected_frame");
			GameObject gameObject = UnityEngine.Object.Instantiate(transform4.GetChild(0).gameObject, base.transform);
			gameObject.GetComponent<Image>().sprite = bgSprite;
			gameObject.transform.SetAsFirstSibling();
			gameObject.GetComponent<RectTransform>().sizeDelta = new Vector2(-8f, 22f);
			gameObject.GetComponent<RectTransform>().anchoredPosition = new Vector2(6f, 7.5f);
			base.gameObject.AddComponent<TrashFrameHandler>().frame = gameObject;
		}
	}

	private enum ClickState
	{
		None,
		ClickedTrash,
		ClickedTrashFlagging,
		ClickedQuickTrash
	}

	private static ClickState clickState;

	public static Sprite trashSprite;

	public static Sprite bgSprite;

	public static GameObject dialog;

	public static Transform trashRoot;

	public static TrashButton trashButton;

	private static void DoQuickTrash()
	{
		if (StorageSettings.TrashConfig.ShowConfirmDialogForQuickTrash.Value)
		{
			ShowBaseConfirmDialog(null, LocalizationConfig.GetRelevantTranslation(LocalizationConfig.QuickTrashConfirmation, "QuickTrashConfirmation"), string.Empty, QuickTrash);
		}
		else
		{
			QuickTrash();
		}
	}

	private static void QuickTrash()
	{
		Player localPlayer = Player.m_localPlayer;
		if (!AllInOne.Settings.Ready || !localPlayer || !StorageSettings.TrashConfig.EnableQuickTrash.Value || !InventoryGui.IsVisible()) return;
		UserConfig playerConfig = UserConfig.GetPlayerConfig(localPlayer.GetPlayerID());
		int num = 0;
		List<ItemDrop.ItemData> inventory = localPlayer.GetInventory().m_inventory;
		for (int num2 = inventory.Count - 1; num2 >= 0; num2--)
		{
			ItemDrop.ItemData itemData = inventory[num2];
			if ((itemData.m_gridPos.y != 0 || (StorageSettings.GeneralConfig.OverrideHotkeyBarBehavior.Value != StorageSettings.OverrideHotkeyBarBehavior.NeverAffectHotkeyBar && StorageSettings.TrashConfig.TrashingCanAffectHotkeyBar.Value)) && !playerConfig.IsSlotFavorited(itemData.m_gridPos) && playerConfig.IsItemNameConsideredTrashFlagged(itemData.m_shared))
			{
				num++;
				localPlayer.RemoveEquipAction(itemData);
				localPlayer.UnequipItem(itemData, triggerEquipEffects: false);
				localPlayer.GetInventory().RemoveItem(itemData);
			}
		}
		InventoryGui.instance.SetupDragItem((ItemDrop.ItemData)null, (Inventory)null, 0);
		InventoryGui.instance.UpdateCraftingPanel(false);
		Helper.Log($"Quick trashed {num} item/s from player inventory");
		localPlayer.GetInventory().Changed(false, false);
	}

	private static void TrashItem(InventoryGui __instance, Inventory ___m_dragInventory, ItemDrop.ItemData ___m_dragItem, int ___m_dragAmount)
	{
		Player player = Player.m_localPlayer;
		if (!AllInOne.Settings.Ready || !player || !InventoryGui.IsVisible() ||
			!___m_dragInventory.ContainsItem(___m_dragItem) || ___m_dragAmount <= 0 || ___m_dragAmount > ___m_dragItem.m_stack) return;
		var config = UserConfig.GetPlayerConfig(player.GetPlayerID());
		if (config.IsItemNameFavorited(___m_dragItem.m_shared)) return;
		if (___m_dragInventory == player.GetInventory())
		{
			if (config.IsSlotFavorited(___m_dragItem.m_gridPos)) return;
			if (___m_dragItem.m_gridPos.y == 0 && (StorageSettings.GeneralConfig.OverrideHotkeyBarBehavior.Value ==
				StorageSettings.OverrideHotkeyBarBehavior.NeverAffectHotkeyBar || !StorageSettings.TrashConfig.TrashingCanAffectHotkeyBar.Value)) return;
		}
		else if (!StorageTransfers.CanAccess(__instance.m_currentContainer, player) ||
			__instance.m_currentContainer.m_inventory != ___m_dragInventory) return;
		if (AllInOne.MultiUser.ChestModule.Remote(___m_dragInventory, out var shared))
		{
			if (!AllInOne.MultiUser.Client.ChestTransfers.Start(shared, null, AllInOne.MultiUser.ActionKind.Trash,
				___m_dragItem, ___m_dragAmount, AllInOne.MultiUser.ChestOrder.Any)) return;
		}
		else if (___m_dragAmount == ___m_dragItem.m_stack)
		{
			Player.m_localPlayer.RemoveEquipAction(___m_dragItem);
			Player.m_localPlayer.UnequipItem(___m_dragItem, triggerEquipEffects: false);
			___m_dragInventory.RemoveItem(___m_dragItem);
		}
		else
		{
			___m_dragInventory.RemoveItem(___m_dragItem, ___m_dragAmount);
		}
		__instance.SetupDragItem((ItemDrop.ItemData)null, (Inventory)null, 0);
		__instance.UpdateCraftingPanel(false);
	}

	private static void ShowConfirmDialog(ItemDrop.ItemData item, int itemAmount, UnityAction onConfirm)
	{
		ShowBaseConfirmDialog(item.GetIcon(), Localization.instance.Localize(item.m_shared.m_name), $"{itemAmount}/{item.m_shared.m_maxStackSize}", onConfirm);
	}

	private static void ShowBaseConfirmDialog(Sprite potentialIcon, string name, string amountText, UnityAction onConfirm)
	{
		if (!(InventoryGui.instance == null) && !(dialog != null))
		{
			dialog = UnityEngine.Object.Instantiate(InventoryGui.instance.m_splitDialog.gameObject, InventoryGui.instance.transform);
			Button component = dialog.transform.Find("win_bkg/Button_ok").GetComponent<Button>();
			component.onClick.RemoveAllListeners();
			component.onClick.AddListener(OnChoice);
			component.onClick.AddListener(onConfirm);
			component.GetComponentInChildren<TextMeshProUGUI>().text = LocalizationConfig.GetRelevantTranslation(LocalizationConfig.TrashConfirmationOkayButton, "TrashConfirmationOkayButton");
			component.GetComponentInChildren<TextMeshProUGUI>().color = new Color(1f, 0.2f, 0.1f);
			Button component2 = dialog.transform.Find("win_bkg/Button_cancel").GetComponent<Button>();
			component2.onClick.RemoveAllListeners();
			component2.onClick.AddListener(OnChoice);
			dialog.transform.Find("win_bkg/Slider").gameObject.SetActive(value: false);
			TextMeshProUGUI component3 = dialog.transform.Find("win_bkg/Text").GetComponent<TextMeshProUGUI>();
			component3.text = name;
			Image component4 = dialog.transform.Find("win_bkg/Icon_bkg/Icon").GetComponent<Image>();
			if ((bool)potentialIcon)
			{
				component4.sprite = potentialIcon;
			}
			else
			{
				component4.sprite = trashSprite;
			}
			TextMeshProUGUI component5 = dialog.transform.Find("win_bkg/amount").GetComponent<TextMeshProUGUI>();
			dialog.gameObject.SetActive(value: true);
			component5.text = amountText;
		}
	}

	private static void OnChoice()
	{
		clickState = ClickState.None;
		if (dialog != null)
		{
			UnityEngine.Object.Destroy(dialog);
			dialog = null;
		}
	}

	public static void TrashOrTrashFlagItem(bool usedFromHotkey = false)
	{
		if (!AllInOne.Settings.Ready || CompatibilitySupport.DisallowAllTrashCanFeatures())
		{
			return;
		}
		Helper.Log("Trash Item called!");
		if (clickState != ClickState.None || InventoryGui.instance == null)
		{
			return;
		}
		if (InventoryGui.instance.m_dragGo != null)
		{
			if (FavoritingMode.IsInFavoritingMode())
			{
				clickState = ClickState.ClickedTrashFlagging;
			}
			else
			{
				clickState = ClickState.ClickedTrash;
			}
		}
		else if (!usedFromHotkey && StorageSettings.TrashConfig.EnableQuickTrash.Value && !FavoritingMode.IsInFavoritingMode())
		{
			clickState = ClickState.ClickedQuickTrash;
		}
	}

	public static void AttemptQuickTrash()
	{
		if (AllInOne.Settings.Ready && !CompatibilitySupport.DisallowAllTrashCanFeatures())
		{
			Helper.Log("Quick Trash Item called!");
			if (clickState == ClickState.None && !(InventoryGui.instance == null) && !(InventoryGui.instance.m_dragGo != null) && StorageSettings.TrashConfig.EnableQuickTrash.Value && !FavoritingMode.IsInFavoritingMode())
			{
				clickState = ClickState.ClickedQuickTrash;
			}
		}
	}
}
public class TrashFrameHandler : MonoBehaviour
{
	internal GameObject frame;

	protected void Update()
	{
		frame.SetActive(ZInput.IsGamepadActive() && InventoryGui.instance.m_activeGroup == 1);
	}
}
