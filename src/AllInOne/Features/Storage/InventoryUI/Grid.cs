// Adapted from Goldenrevolver’s Quick Stack Store Sort Trash Restock 1.4.16 (Copyright © Goldenrevolver 2022).
using System;
using System.Text;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using AllInOne;

namespace AllInOne.Storage;

[HarmonyPatch(typeof(InventoryGrid))]
internal static class BorderRenderer
{
	public static Sprite border;

	private static readonly SlotOverlay Borders = new("QuickStackStoreBorderImage");

	private static readonly SlotOverlay Kept = new("AllInOne.Kept", corner: true);
	private static readonly Color KeepColor = new(0.22f, 1f, 0.8f);

	internal static void Clear()
	{
		Borders.Clear();
		Kept.Clear();
	}

	[HarmonyPatch("UpdateGui")]
	[HarmonyPostfix]
	internal static void AllInOne_FavoriteBorders(Player player, Inventory ___m_inventory, List<InventoryElement> ___m_elements)
	{
		if (!player || player.GetInventory() != ___m_inventory) return;
		var config = UserConfig.GetPlayerConfig(player.GetPlayerID());
		bool slots = config.HasFavoriteSlots;
		if (slots)
		{
			foreach (var cell in ___m_elements)
				if (cell && config.IsSlotFavorited(cell.Position))
					Borders.Mark(cell, StorageSettings.FavoriteConfig.BorderColorFavoritedSlot.Value);
		}
		if (config.HasItemMarks || KeptItems.Any)
		{
			int width = ___m_inventory.GetWidth();
			foreach (var item in ___m_inventory.m_inventory)
			{
				int index = item.GridVectorToGridIndex(width);
				if ((uint)index >= ___m_elements.Count) continue;
				if (KeptItems.Contains(item.m_shared.m_name)) Kept.Mark(___m_elements[index], KeepColor);
				bool favorite = config.IsItemNameFavorited(item.m_shared);
				if (!favorite && !config.IsItemNameConsideredTrashFlagged(item.m_shared)) continue;
				bool slot = slots && config.IsSlotFavorited(item.m_gridPos);
				var color = favorite
					? (slot ? StorageSettings.FavoriteConfig.BorderColorFavoritedItemOnFavoritedSlot : StorageSettings.FavoriteConfig.BorderColorFavoritedItem)
					: (slot ? StorageSettings.FavoriteConfig.BorderColorTrashFlaggedItemOnFavoritedSlot : StorageSettings.FavoriteConfig.BorderColorTrashFlaggedItem);
				Borders.Mark(___m_elements[index], color.Value);
			}
		}
		Borders.Apply(border);
		Kept.Apply();
	}
}

[HarmonyPatch(typeof(Inventory))]
internal class PatchInventory
{
	[HarmonyPatch("TopFirst")]
	[HarmonyPrefix]
	[HarmonyPriority(500)]
	public static bool AllInOne_TopFirst(Inventory __instance, ref bool __result)
	{
		// Use the same policy for pickups, crafted items and warehouse delivery.
		// The broader storage setting still controls containers.
		if (AllInOne.Settings.Ready && (StorageSettings.GeneralConfig.UseTopDownLogicForEverything.Value ||
			!__instance.m_temoraryInventory && Player.m_localPlayer && __instance == Player.m_localPlayer.GetInventory()))
		{
			__result = true;
			return false;
		}
		return true;
	}
}

public static class ItemDataExtension
{
	public static int GridVectorToGridIndex(this ItemDrop.ItemData item, int width)
	{
		return item.m_gridPos.y * width + item.m_gridPos.x;
	}
}

internal class ControllerButtonHintHelper
{
	internal static void AddControllerTooltipToTrashCan(Button button, Transform parent)
	{
		if (!button.gameObject.GetComponent<UIGamePad>())
		{
			UIGamePad component = InventoryGui.instance.m_takeAllButton.GetComponent<UIGamePad>();
			GameObject hint = UnityEngine.Object.Instantiate(component.m_hint, parent);
			UIGamePad uIGamePad = button.gameObject.AddComponent<UIGamePad>();
			uIGamePad.m_hint = hint;
			InventoryGui.instance.StartCoroutine(WaitAFrameToSetupControllerHint(uIGamePad));
		}
	}

	private static IEnumerator WaitAFrameToSetupControllerHint(UIGamePad uiGamePad)
	{
		yield return null;
		SetupControllerHint(uiGamePad, "DPadRight");
	}

	internal static IEnumerator WaitAFrameToSetupControllerHint(Button button, string joyHint)
	{
		yield return null;
		if ((bool)button && button.TryGetComponent<UIGamePad>(out var uiGamePad))
		{
			SetupControllerHint(uiGamePad, joyHint);
		}
	}

	internal static void SetupControllerHint(UIGamePad uiGamePad, string joyHint)
	{
		if (!uiGamePad || !uiGamePad.m_hint)
		{
			return;
		}
		uiGamePad.m_zinputKey = null;
		if (ZInput.IsGamepadActive() && StorageSettings.ControllerConfig.UseHardcodedControllerSupport.Value)
		{
			uiGamePad.m_hint.gameObject.SetActive(value: true);
			TextMeshProUGUI componentInChildren = uiGamePad.m_hint.GetComponentInChildren<TextMeshProUGUI>(includeInactive: true);
			if ((bool)componentInChildren)
			{
				componentInChildren.text = Localization.instance.Translate("KEY_" + joyHint);
			}
		}
		else
		{
			uiGamePad.enabled = false;
			uiGamePad.m_hint.gameObject.SetActive(value: false);
		}
	}

	internal static void FixTakeAllButtonControllerHint(InventoryGui instance)
	{
		UIGamePad component = instance.m_takeAllButton.GetComponent<UIGamePad>();
		if (!component)
		{
			return;
		}
		GameObject gameObject = component.m_hint.gameObject;
		if (StorageSettings.ControllerConfig.RemoveControllerButtonHintFromTakeAllButton.Value)
		{
			component.enabled = false;
			gameObject.SetActive(value: false);
			return;
		}
		component.enabled = true;
		gameObject.SetActive(value: true);
		if (!gameObject.GetComponent<TakeAllHintFixer>())
		{
			gameObject.AddComponent<TakeAllHintFixer>();
		}
	}
}

internal class TakeAllHintFixer : MonoBehaviour
{
	private Canvas canvas;

	private GraphicRaycaster graphicRaycaster;

	private bool fixedCanvas;

	protected void Start()
	{
		if (base.transform.parent.name != "TakeAll")
		{
			UnityEngine.Object.Destroy(this);
		}
		fixedCanvas = false;
		canvas = base.gameObject.GetComponent<Canvas>();
		graphicRaycaster = base.gameObject.GetComponent<GraphicRaycaster>();
		if (!canvas)
		{
			canvas = base.gameObject.AddComponent<Canvas>();
		}
		if (!graphicRaycaster)
		{
			graphicRaycaster = base.gameObject.AddComponent<GraphicRaycaster>();
		}
	}

	protected void Update()
	{
		if (!fixedCanvas && (bool)canvas && canvas.isActiveAndEnabled)
		{
			canvas.overrideSorting = true;
			canvas.sortingOrder = 1;
			fixedCanvas = true;
			UnityEngine.Object.Destroy(this);
		}
	}
}

[HarmonyPatch(typeof(InventoryGrid))]
internal class InventoryGridButtonHandlingPatches
{
	[HarmonyPatch("OnRightDown")]
	[HarmonyPrefix]
	private static bool OnRightDown(InventoryGrid __instance, UIInputHandler element)
	{
		return HandleClick(__instance, element, isLeftClick: false);
	}

	[HarmonyPatch("OnLeftDown")]
	[HarmonyPrefix]
	private static bool OnLeftDown(InventoryGrid __instance, UIInputHandler clickHandler)
	{
		return HandleClick(__instance, clickHandler, isLeftClick: true);
	}

	private static bool HandleClick(InventoryGrid __instance, UIInputHandler clickHandler, bool isLeftClick)
	{
		if (ShouldIgnoreFavoritingClick(__instance))
		{
			return true;
		}
		Vector2i buttonPos = __instance.GetButtonPos(clickHandler.gameObject);
		return HandleClickInternal(__instance, buttonPos, isLeftClick);
	}

	[HarmonyPatch("UpdateGamepad")]
	[HarmonyTranspiler]
	private static IEnumerable<CodeInstruction> UpdateGamepad_Transpiler(IEnumerable<CodeInstruction> instructions)
	{
		MethodInfo GetButtonDownMethod = AccessTools.DeclaredMethod(typeof(ZInput), "GetButtonDown");
		MethodInfo GetButtonDownWithConfigMethod = AccessTools.DeclaredMethod(typeof(InventoryGridButtonHandlingPatches), "ReactToGetButtonDown");
		List<CodeInstruction> instructionsList = instructions.ToList();
		foreach (CodeInstruction instruction in instructionsList)
		{
			if (instruction.opcode != OpCodes.Call || !instruction.OperandIs(GetButtonDownMethod))
			{
				yield return instruction;
				continue;
			}
			yield return new CodeInstruction(OpCodes.Dup);
			yield return instruction;
			yield return new CodeInstruction(OpCodes.Ldarg_0);
			yield return new CodeInstruction(OpCodes.Call, GetButtonDownWithConfigMethod);
		}
	}

	public static bool ReactToGetButtonDown(string keybindName, bool originalReturnValue, InventoryGrid __instance)
	{
		if (__instance != InventoryGui.instance.m_playerGrid)
		{
			return originalReturnValue;
		}
		if (!__instance.m_uiGroup.IsActive)
		{
			return originalReturnValue;
		}
		switch (keybindName)
		{
		case "JoyDPadLeft":
		case "JoyDPadRight":
		case "JoyDPadDown":
		case "JoyDPadUp":
			if (originalReturnValue && ShouldSuppressDPad())
			{
				return false;
			}
			return originalReturnValue;
		case "JoyButtonA":
		case "JoyButtonX":
			if (!originalReturnValue || ShouldIgnoreFavoritingClick(__instance))
			{
				return originalReturnValue;
			}
			return HandleClickInternal(__instance, __instance.m_selected, keybindName == "JoyButtonA");
		default:
			return originalReturnValue;
		}
	}

	private static bool ShouldSuppressDPad()
	{
		return StorageSettings.ControllerConfig.ControllerDPadUsageInInventoryGrid.Value switch
		{
			StorageSettings.DPadUsage.InventorySlotMovement => false,
			StorageSettings.DPadUsage.KeybindsWhileHoldingModifierKey => StorageSettings.ControllerConfig.ControllerDPadUsageModifierKeybind.Value.IsKeyHeld(),
			_ => true,
		};
	}

	private static bool ShouldIgnoreFavoritingClick(InventoryGrid __instance)
	{
		if (__instance != InventoryGui.instance.m_playerGrid)
		{
			return true;
		}
		if (Player.m_localPlayer.IsTeleporting())
		{
			return true;
		}
		if ((bool)InventoryGui.instance.m_dragGo)
		{
			return true;
		}
		if (!FavoritingMode.IsInFavoritingMode())
		{
			return true;
		}
		return false;
	}

	private static bool HandleClickInternal(InventoryGrid __instance, Vector2i buttonPos, bool isLeftClick)
	{
		if (buttonPos == new Vector2i(-1, -1))
		{
			return true;
		}
		Player localPlayer = Player.m_localPlayer;
		if (!isLeftClick)
		{
			UserConfig.GetPlayerConfig(localPlayer.GetPlayerID()).ToggleSlotFavoriting(buttonPos);
		}
		else
		{
			ItemDrop.ItemData itemAt = __instance.m_inventory.GetItemAt(buttonPos.x, buttonPos.y);
			if (itemAt == null)
			{
				return true;
			}
			if (!UserConfig.GetPlayerConfig(localPlayer.GetPlayerID()).ToggleItemNameFavoriting(itemAt.m_shared))
			{
				localPlayer.Message(MessageHud.MessageType.Center, Loc.T("token.quickstackstore_cantfavoritetrashflaggeditemwarning"), 0, (Sprite)null, false);
			}
		}
		return false;
	}
}

[HarmonyPatch(typeof(ItemDrop.ItemData))]
internal static class TooltipRenderer
{
	[HarmonyPatch("GetTooltip", new Type[]
	{
		typeof(ItemDrop.ItemData),
		typeof(int),
		typeof(bool),
		typeof(float),
		typeof(int),
		typeof(bool)
	})]
	[HarmonyPostfix]
	public static void AllInOne_FavoriteTooltip(ItemDrop.ItemData item, bool crafting, ref string __result)
	{
		if (!crafting && Player.m_localPlayer && item?.m_shared != null && StorageSettings.FavoriteConfig.DisplayTooltipHint.Value)
		{
			StringBuilder stringBuilder = new StringBuilder(256);
			stringBuilder.Append(__result);
			var bag = Player.m_localPlayer.GetInventory();
			if (bag != null && bag.ContainsItem(item) && StorageSettings.GeneralConfig.OverrideKeybindBehavior.Value != StorageSettings.OverrideKeybindBehavior.DisableAllNewHotkeys)
			{
				var key = StorageSettings.FavoriteConfig.KeepItemKey.Value;
				if (key.MainKey != KeyCode.None)
					stringBuilder.Append("\n<color=#38FFCC>").Append(Loc.T(KeptItems.Contains(item.m_shared.m_name)
						? "storage.keep.active" : "storage.keep.hint", key)).Append("</color>");
			}
			UserConfig playerConfig = UserConfig.GetPlayerConfig(Player.m_localPlayer.GetPlayerID());
			if (playerConfig.IsItemNameFavorited(item.m_shared))
			{
				string text = ColorUtility.ToHtmlStringRGB(StorageSettings.FavoriteConfig.BorderColorFavoritedItem.Value);
				stringBuilder.Append("\n<color=#" + text + ">" + Loc.T("token.quickstackstore_favoriteditemtooltip") + "</color>");
			}
			else if (playerConfig.IsItemNameConsideredTrashFlagged(item.m_shared))
			{
				string text2 = ColorUtility.ToHtmlStringRGB(StorageSettings.FavoriteConfig.BorderColorTrashFlaggedItem.Value);
				stringBuilder.Append("\n<color=#" + text2 + ">" + Loc.T("token.quickstackstore_trashflaggeditemtooltip") + "</color>");
			}
			__result = stringBuilder.ToString();
		}
	}
}
