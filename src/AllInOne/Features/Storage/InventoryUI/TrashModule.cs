// Adapted from Goldenrevolver’s Quick Stack Store Sort Trash Restock 1.4.16 (Copyright © Goldenrevolver 2022).
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using AllInOne.InventoryFeatures.Storage;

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
		private static void AllInOne_Show(InventoryGui __instance)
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

		[HarmonyPatch("Hide"), HarmonyPostfix]
		private static void AllInOne_Hide() => TrashDialog.Cancel();

		[HarmonyPatch("Update"), HarmonyPrefix]
		private static bool AllInOne_TrashDialogInput() => TrashDialog.HandleInput();

		[HarmonyPatch("UpdateItemDrag"), HarmonyPostfix]
		private static void AllInOne_ReleaseOnTrash(InventoryGui __instance)
		{
			if (!trashButton || !trashButton.isActiveAndEnabled || !__instance.m_dragGo || __instance.m_dragItem == null ||
				!ZInput.IsMouseActive() || ZInput.IsTouchActive() || !ZInput.GetMouseButtonUp(0) || TrashDialog.BlocksInput) return;
			var hit = GridSelection.PointerTarget(__instance, out _, out _);
			if (hit && hit.transform.IsChildOf(trashRoot)) TrashOrTrashFlagItem();
		}
	}

	[HarmonyPatch(typeof(Player))]
	internal static class TrashItemPlayerPatches
	{
		[HarmonyPatch("AutoPickup")]
		[HarmonyTranspiler]
		private static IEnumerable<CodeInstruction> AutoPickupTranspiler(IEnumerable<CodeInstruction> instructions)
		{
			FieldInfo autoPickupField = typeof(ItemDrop).GetField(nameof(ItemDrop.m_autoPickup));
			MethodInfo operand = typeof(TrashItemPlayerPatches).GetMethod(nameof(ShouldAutoPickup));
			return new CodeMatcher(instructions).MatchForward(false, new CodeMatch((CodeInstruction i) => i.LoadsField(autoPickupField))).InsertAndAdvance(new CodeInstruction(OpCodes.Dup)).Advance(1)
				.InsertAndAdvance(new CodeInstruction(OpCodes.Ldarg_0))
				.InsertAndAdvance(new CodeInstruction(OpCodes.Call, operand))
				.Instructions();
		}

		public static bool ShouldAutoPickup(ItemDrop itemDrop, bool isAutoPickupable, Player player)
		{
			if (!isAutoPickupable || !itemDrop || Planting.HarvestDelivery.InTransit(itemDrop) ||
				!InventoryFeatures.AutomaticPickup.Allowed(player, itemDrop.m_itemData))
				return false;
			if (!StorageSettings.TrashConfig.PreventAutoPickupOfTrashFlaggedItems.Value) return true;
			UserConfig playerConfig = UserConfig.GetPlayerConfig(player.GetPlayerID());
			return !playerConfig.IsItemNameConsideredTrashFlagged(itemDrop.m_itemData.m_shared);
		}
	}

	public class TrashButton : MonoBehaviour
	{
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
			var caption = transform2.GetComponent<TextMeshProUGUI>();
			caption.text = Loc.T("token.quickstackstore_trashlabel");
			caption.color = StorageSettings.TrashConfig.TrashLabelColor.Value;
			caption.enableAutoSizing = true;
			caption.fontSizeMax = caption.fontSize;
			caption.fontSizeMin = 12;
			transform3.GetComponent<Image>().sprite = trashSprite;
			base.gameObject.name = "Trash";
			// Keep the icon and caption inside one hit area at every inventory scale.
			var target = new GameObject("ButtonCanvas", typeof(RectTransform));
			target.layer = base.gameObject.layer;
			var rect = (RectTransform)target.transform;
			rect.SetParent(base.transform, false);
			rect.anchorMin = Vector2.zero;
			rect.anchorMax = Vector2.one;
			rect.anchoredPosition = Vector2.zero;
			var bounds = GetComponent<RectTransform>().rect;
			rect.sizeDelta = new Vector2(Mathf.Max(0f, 78f - bounds.width), Mathf.Max(0f, 76f - bounds.height));
			var image = target.AddComponent<Image>();
			image.color = Color.clear;
			image.raycastTarget = true;
			var button = target.AddComponent<Button>();
			button.targetGraphic = image;
			button.navigation = new Navigation { mode = Navigation.Mode.None };
			button.onClick.AddListener(TrashOrTrashFlagItem);
			ControllerButtonHintHelper.AddControllerTooltipToTrashCan(button, transform3);
			Transform transform4 = transform.Find("selected_frame");
			GameObject gameObject = UnityEngine.Object.Instantiate(transform4.GetChild(0).gameObject, base.transform);
			gameObject.GetComponent<Image>().sprite = bgSprite;
			gameObject.GetComponent<Image>().raycastTarget = false;
			gameObject.transform.SetAsFirstSibling();
			gameObject.GetComponent<RectTransform>().sizeDelta = new Vector2(-8f, 22f);
			gameObject.GetComponent<RectTransform>().anchoredPosition = new Vector2(6f, 7.5f);
			target.AddComponent<TrashFrameHandler>().frame = gameObject;
		}
	}

	private static int handledFrame = -1;

	public static Sprite trashSprite;

	public static Sprite bgSprite;

	public static Transform trashRoot;

	public static TrashButton trashButton;

	// Both modules default to Delete. A trash request must not also recycle the stack.
	internal static bool ClaimsDiscardKey() => TrashDialog.BlocksInput || handledFrame == Time.frameCount ||
		StorageSettings.GeneralConfig.OverrideKeybindBehavior.Value != StorageSettings.OverrideKeybindBehavior.DisableAllNewHotkeys &&
		!CompatibilitySupport.DisallowAllTrashCanFeatures() && StorageSettings.TrashConfig.TrashKeybind.Value.IsKeyDown();

	private static bool CanUse(InventoryGui gui, Player player) =>
		Settings.Ready && gui && player && !player.IsDead() && !player.IsTeleporting() && InventoryGui.IsVisible() &&
		Application.isFocused && !gui.m_splitDialog.IsActive && !TrashDialog.BlocksInput && !GameplayWindows.AnyOpen &&
		!Menu.IsVisible() && !Console.IsVisible() && !CompatibilitySupport.DisallowAllTrashCanFeatures() &&
		!GridSelection.Dragging && !MultiUser.Client.ChestTransfers.Busy && !StorageTransfers.WaitingForOwner &&
		handledFrame != Time.frameCount;

	private static bool ProtectedBar(ItemDrop.ItemData item) => item.m_gridPos.y == 0 &&
		(StorageSettings.GeneralConfig.OverrideHotkeyBarBehavior.Value == StorageSettings.OverrideHotkeyBarBehavior.NeverAffectHotkeyBar ||
		 !StorageSettings.TrashConfig.TrashingCanAffectHotkeyBar.Value);

	public static void TrashOrTrashFlagItem()
	{
		var gui = InventoryGui.instance;
		var player = Player.m_localPlayer;
		if (!CanUse(gui, player)) return;
		var item = gui.m_dragItem;
		if (!gui.m_dragGo || item == null) return;
		var source = gui.m_dragInventory;
		int amount = gui.m_dragAmount;
		if (source == null || !source.ContainsItem(item) || amount <= 0 || amount > item.m_stack) return;
		// Button.onClick and the mouse release patch may both run in the same frame.
		handledFrame = Time.frameCount;
		var config = UserConfig.GetPlayerConfig(player.GetPlayerID());
		if (FavoritingMode.IsInFavoritingMode())
		{
			if (!config.ToggleItemNameTrashFlagging(item.m_shared))
				player.Message(MessageHud.MessageType.Center, Loc.T("token.quickstackstore_canttrashflagfavoriteditemwarning"));
			return;
		}
		bool inBag = source == player.GetInventory();
		if (inBag && ProtectedBar(item))
		{
			player.Message(MessageHud.MessageType.Center, Loc.T("token.quickstackstore_canttrashhotkeybaritemwarning"));
			return;
		}
		if ((inBag && config.IsSlotFavorited(item.m_gridPos)) || config.IsItemNameFavorited(item.m_shared))
		{
			player.Message(MessageHud.MessageType.Center, Loc.T("token.quickstackstore_canttrashfavoriteditemwarning"));
			return;
		}
		var mode = StorageSettings.TrashConfig.ShowConfirmDialogForNormalItem.Value;
		if (mode == StorageSettings.ShowConfirmDialogOption.Always ||
			mode == StorageSettings.ShowConfirmDialogOption.WhenNotTrashFlagged && !config.IsItemNameConsideredTrashFlagged(item.m_shared))
		{
			var slot = item.m_gridPos;
			int stack = item.m_stack;
			// End the visual drag without removing anything. Cancel leaves the original stack untouched.
			gui.SetupDragItem(null, null, 0);
			gui.IsSplitDropping = false;
			TrashDialog.Show(item.GetIcon(), Loc.T("storage.trash.confirm", Loc.GameText(item.m_shared.m_name), amount), () =>
			{
				if (gui && gui == InventoryGui.instance && gui.m_dragItem == null && slot == item.m_gridPos && stack == item.m_stack)
					TrashItem(gui, source, item, amount);
			});
		}
		else TrashItem(gui, source, item, amount);
	}

	internal static void TrashSelection(InventoryGui gui, List<SelectedStack> stacks)
	{
		var player = Player.m_localPlayer;
		if (!CanUse(gui, player) || !trashButton || !trashButton.isActiveAndEnabled ||
			!StorageSettings.TrashConfig.EnableQuickTrash.Value || stacks.Count == 0) return;
		var bag = player.GetInventory();
		bool Valid(SelectedStack entry) => entry.Box is null && entry.Current(player) && !ProtectedBar(entry.Item) &&
			!player.IsItemEquiped(entry.Item) && !KeptItems.Protects(bag, entry.Item) && !UserConfig.GetPlayerConfig(player.GetPlayerID()).IsItemNameOrSlotFavorited(entry.Item);
		if (!stacks.TrueForAll(Valid)) return;
		handledFrame = Time.frameCount;
		TrashDialog.Show(trashSprite, Loc.T("storage.trash.selection", stacks.Count), () =>
		{
			if (!Settings.Ready || !player || player != Player.m_localPlayer || player.IsDead() || player.IsTeleporting() ||
				player.GetInventory() != bag || !gui || gui != InventoryGui.instance || !InventoryGui.IsVisible() || gui.m_dragItem != null ||
				!StorageSettings.TrashConfig.EnableQuickTrash.Value || CompatibilitySupport.DisallowAllTrashCanFeatures() ||
				!stacks.TrueForAll(Valid)) return;
			foreach (var entry in stacks)
			{
				player.RemoveEquipAction(entry.Item);
				bag.RemoveItem(entry.Item);
			}
			gui.UpdateCraftingPanel(false);
		});
	}

	public static void AttemptQuickTrash()
	{
		var gui = InventoryGui.instance;
		var player = Player.m_localPlayer;
		if (!CanUse(gui, player) || gui.m_dragGo || gui.m_dragItem != null || !StorageSettings.TrashConfig.EnableQuickTrash.Value ||
			FavoritingMode.IsInFavoritingMode()) return;
		handledFrame = Time.frameCount;
		var bag = player.GetInventory();
		var config = UserConfig.GetPlayerConfig(player.GetPlayerID());
		bool Eligible(ItemDrop.ItemData item) => !ProtectedBar(item) && !KeptItems.Protects(bag, item) && !config.IsItemNameOrSlotFavorited(item) &&
			config.IsItemNameConsideredTrashFlagged(item.m_shared);
		var targets = new List<(ItemDrop.ItemData Item, Vector2i Slot, int Count)>();
		foreach (var item in bag.m_inventory)
			if (Eligible(item)) targets.Add((item, item.m_gridPos, item.m_stack));
		if (targets.Count == 0) return;

		void Commit()
		{
			if (!Settings.Ready || !player || player != Player.m_localPlayer || bag != player.GetInventory() ||
				!StorageSettings.TrashConfig.EnableQuickTrash.Value || !gui || gui.m_dragItem != null) return;
			foreach (var (item, slot, count) in targets)
			{
				if (!bag.ContainsItem(item) || item.m_gridPos != slot || item.m_stack != count || !Eligible(item)) continue;
				player.RemoveEquipAction(item);
				player.UnequipItem(item, triggerEquipEffects: false);
				bag.RemoveItem(item);
			}
			gui.UpdateCraftingPanel(false);
		}
		if (StorageSettings.TrashConfig.ShowConfirmDialogForQuickTrash.Value)
			TrashDialog.Show(trashSprite, Loc.T("token.quickstackstore_quicktrashconfirmation", targets.Count), Commit);
		else Commit();
	}

	private static void TrashItem(InventoryGui gui, Inventory source, ItemDrop.ItemData item, int amount)
	{
		var player = Player.m_localPlayer;
		if (!Settings.Ready || !player || !InventoryGui.IsVisible() || !source.ContainsItem(item) ||
			amount <= 0 || amount > item.m_stack || MultiUser.Client.ChestTransfers.Busy || StorageTransfers.WaitingForOwner) return;
		var config = UserConfig.GetPlayerConfig(player.GetPlayerID());
		if (config.IsItemNameFavorited(item.m_shared)) return;
		bool inBag = source == player.GetInventory();
		if (inBag)
		{
			if (config.IsSlotFavorited(item.m_gridPos) || ProtectedBar(item)) return;
		}
		else
		{
			var box = gui.m_currentContainer;
			if (!StorageTransfers.CanAccess(box, player) || box.m_inventory != source || box.m_loading) return;
			if (!box.IsBackpackProxy() && !box.m_nview.IsOwner())
			{
				if (!MultiUser.ChestModule.Remote(source, out var shared) || shared != box ||
					!MultiUser.Client.ChestTransfers.Start(shared, null, MultiUser.ActionKind.Trash, item, amount,
						MultiUser.ChestOrder.Any)) return;
				FinishDrag(gui);
				return;
			}
		}
		if (amount == item.m_stack)
		{
			if (inBag)
			{
				player.RemoveEquipAction(item);
				player.UnequipItem(item, triggerEquipEffects: false);
			}
			source.RemoveItem(item);
		}
		else source.RemoveItem(item, amount);
		FinishDrag(gui);
	}

	private static void FinishDrag(InventoryGui gui)
	{
		if (gui.m_dragItem != null) gui.SetupDragItem(null, null, 0);
		gui.IsSplitDropping = false;
		gui.UpdateCraftingPanel(false);
	}
}

public class TrashFrameHandler : MonoBehaviour
{
	internal GameObject frame;

	protected void Update()
	{
		bool gamepad = ZInput.IsGamepadActive();
		frame.SetActive(!TrashDialog.Open && InventoryGui.instance.m_dragGo && (gamepad ? InventoryGui.instance.m_activeGroup == 1 :
			((RectTransform)transform).rect.Contains(transform.InverseTransformPoint(ZInput.pointerPosition))));
	}
}
