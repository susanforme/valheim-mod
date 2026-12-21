using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;
using static AllInOne.RecipePins.ControlsInfoPanel;

namespace AllInOne.Signs;

[HarmonyPatch]
internal static class TargetInput
{
	private static readonly Dictionary<RectTransform, ItemDrop> Requirements = new();
	private static int hotbarDepth;
	private static int hotbarFrame = -1;
	private static HotkeyBar hidden;
	private static bool SuppressInput => TextInput.IsVisible() || Console.IsVisible() || Minimap.IsOpen() ||
		Chat.instance && Chat.instance.IsChatDialogWindowVisible() || Menu.IsVisible();

	internal static void Clear()
	{
		Requirements.Clear();
		hotbarDepth = 0;
		ShowNumbers();
	}

	internal static Component Hover(Player player)
	{
		var target = player.GetHoverObject();
		return target ? target.GetComponentInParent<Interactable>() as Component : null;
	}

	[HarmonyPostfix, HarmonyPatch(typeof(InventoryGui), "SetupRequirement")]
	private static void TrackRequirement(Transform elementRoot, Piece.Requirement req, bool __result)
	{
		if (!(elementRoot is RectTransform rect)) return;
		if (Requirements.Count >= 128 && !Requirements.ContainsKey(rect))
			foreach (var stale in Requirements.Keys.Where(r => !r).ToArray()) Requirements.Remove(stale);
		if (!__result || !req?.m_resItem) Requirements.Remove(rect);
		else Requirements[rect] = req.m_resItem;
	}

	private static ItemDrop Selected(InventoryGrid grid)
	{
		if (!grid || !grid.isActiveAndEnabled || grid.GetInventory() == null) return null;
		ItemDrop.ItemData item = null;
		if (ZInput.IsGamepadActive())
		{
			if (grid.m_uiGroup && grid.m_uiGroup.IsActive) item = grid.GetGamepadSelectedItem();
		}
		else if (GridHover.Cell(grid) is Vector2i pos)
			item = grid.GetInventory().GetItemAt(pos.x, pos.y);
		return item?.m_dropPrefab?.GetComponent<ItemDrop>();
	}

	internal static void Tick()
	{
		var player = Player.m_localPlayer;
		if (!player || player.IsDead() || !SignModule.Active || !SignModule.Search.Value || SuppressInput) return;
		if (ZInput.IsGamepadActive()
			? !ZInput.GetButton("JoyLTrigger") || !ZInput.GetButtonDown("JoyLStick")
			: SignModule.SearchKey.Value == KeyCode.None || !ZInput.GetKeyDown(SignModule.SearchKey.Value)) return;

		ItemDrop search = null;
		var gui = InventoryGui.instance;
		if (gui && InventoryGui.IsVisible())
		{
			if (gui.m_dragItem != null) return;
			search = Selected(gui.m_playerGrid);
			if (!search && gui.IsContainerOpen()) search = Selected(gui.m_containerGrid);
		}
		if (!search && !ZInput.IsGamepadActive())
		{
			foreach (var element in Requirements.Keys.Where(r => !r).ToArray()) Requirements.Remove(element);
			foreach (var pair in Requirements)
			{
				var rect = pair.Key;
				if (!rect.gameObject.activeInHierarchy || !rect.rect.Contains(rect.InverseTransformPoint(ZInput.pointerPosition))) continue;
				search = pair.Value;
				break;
			}
		}
		if (search) SignDisplay.Search(search, player.transform.position, SignModule.Radius.Value);
	}

	[HarmonyPrefix, HarmonyPatch(typeof(Fireplace), "Interact")]
	private static void Fuel(Fireplace __instance, Humanoid user, bool hold, bool alt)
	{
		if (!SignModule.Active || hold || alt || !user || user != Player.m_localPlayer || SignModule.Fuel.Value <= 0 ||
			__instance.m_infiniteFuel || !__instance.m_canRefill || !__instance.m_fuelItem ||
			!PrivateArea.CheckAccess(__instance.transform.position, 0f, false)) return;
		var view = __instance.GetComponent<ZNetView>();
		if (!view || !view.IsValid()) return;
		float fuel = view.GetZDO().GetFloat(ZDOVars.s_fuel);
		if (__instance.m_canTurnOff && fuel > 0 || Mathf.CeilToInt(fuel) >= __instance.m_maxFuel ||
			user.GetInventory().HaveItem(__instance.m_fuelItem.m_itemData.m_shared.m_name)) return;
		SignDisplay.Search(__instance.m_fuelItem, __instance.transform.position, SignModule.Fuel.Value);
	}

	[HarmonyPrefix, HarmonyPatch(typeof(InventoryGui), "OnSelectedItem")]
	private static bool Left(InventoryGui __instance, InventoryGrid grid, ItemDrop.ItemData item) =>
		!Click(__instance, grid, item, KeyCode.Mouse0);

	[HarmonyPrefix, HarmonyPatch(typeof(InventoryGui), "OnRightClickItem")]
	private static bool Right(InventoryGui __instance, InventoryGrid grid, ItemDrop.ItemData item) =>
		!Click(__instance, grid, item, KeyCode.Mouse1);

	private static bool Click(InventoryGui gui, InventoryGrid grid, ItemDrop.ItemData item, KeyCode mouse)
	{
		if (!SignModule.QuickUse) return false;
		// The game's LT + X action arrives as a Move selection.
		if (ZInput.IsGamepadActive())
			return ZInput.GetButton("JoyLTrigger") && ZInput.GetButtonDown("JoyButtonX") && TryUse(gui, grid, item);
		var shortcut = SignModule.UseKey.Value;
		if (shortcut.MainKey != mouse || !shortcut.Modifiers.Any() || !shortcut.Modifiers.All(k => ZInput.GetKey(k))) return false;
		return TryUse(gui, grid, item);
	}

	private static bool TryUse(InventoryGui gui, InventoryGrid grid, ItemDrop.ItemData item)
	{
		var player = Player.m_localPlayer;
		if (!gui || !player || grid != gui.m_playerGrid || gui.IsContainerOpen() || gui.m_dragItem != null ||
			item == null || SuppressInput || player.InAttack() || player.InDodge()) return false;
		var target = Hover(player);
		if (!target || target is Sign && !SignModule.Active) return false;
		SignAuthority.Submit(target, item, true);
		return true;
	}

	[HarmonyPostfix, HarmonyPriority(Priority.Last)]
	[HarmonyPatch(typeof(ItemDrop.ItemData), nameof(ItemDrop.ItemData.GetTooltip),
		new[] { typeof(ItemDrop.ItemData), typeof(int), typeof(bool), typeof(float), typeof(int), typeof(bool) })]
	private static void AllInOne_HorseSaddleTooltip(ItemDrop.ItemData item, bool appending, ref string __result)
	{
		if (appending || !item?.m_dropPrefab || item.m_dropPrefab.name != "rae_SaddleHorse" ||
			!Settings.Ready || !Player.m_localPlayer || string.IsNullOrEmpty(__result)) return;

		bool quick = SignModule.QuickUse;
		if (ZInput.IsGamepadActive())
			__result += Loc.T(quick ? "TargetInput.saddle.controller" : "TargetInput.saddle.hotbar");
		else
		{
			var modifier = quick ? SignModule.Hotbar.Value : KeyCode.None;
			__result += modifier == KeyCode.None
				? Loc.T("TargetInput.saddle.hotbar")
				: Loc.T("TargetInput.saddle.modified", FormatKey(modifier));
			var shortcut = SignModule.UseKey.Value;
			if (quick && shortcut.MainKey is KeyCode.Mouse0 or KeyCode.Mouse1 && shortcut.Modifiers.Any())
				__result += Loc.T("TargetInput.saddle.inventory",
					string.Join(" + ", shortcut.Modifiers.Append(shortcut.MainKey).Select(FormatKey)));
		}
		__result += Loc.T("TargetInput.saddle.ride");
	}

	[HarmonyPostfix, HarmonyPatch(typeof(Hud), "UpdateCrosshair")]
	private static void AllInOne_TargetHint(Hud __instance, Player player)
	{
		if (!SignModule.QuickUse || player != Player.m_localPlayer || !player || !InventoryGui.IsVisible() ||
			!__instance.m_hoverName || !InventoryGui.instance || InventoryGui.instance.IsContainerOpen() || !Hover(player)) return;
		// Tab can leave a stale keyboard selection even when the cursor is elsewhere.
		if (ZInput.IsGamepadActive() ? !ZInput.GetButton("JoyLTrigger") :
			!SignModule.UseKey.Value.Modifiers.Any() || !SignModule.UseKey.Value.Modifiers.All(k => ZInput.GetKey(k))) return;
		var item = Selected(InventoryGui.instance.m_playerGrid);
		if (!item) return;
		string key = ZInput.IsGamepadActive() ? "LT + X" : SignModule.UseKey.Value.ToString();
		string hint = Loc.T("TargetInput.Use_on_target", key) + global::Localization.instance.Localize(item.m_itemData.m_shared.m_name);
		if (!__instance.m_hoverName.text.EndsWith(hint)) __instance.m_hoverName.text += hint;
	}

	[HarmonyPrefix, HarmonyPatch(typeof(Player), "UseHotbarItem")]
	private static void StartHotbar()
	{
		hotbarFrame = Time.frameCount;
		hotbarDepth++;
	}

	[HarmonyFinalizer, HarmonyPatch(typeof(Player), "UseHotbarItem")]
	private static void EndHotbar() => hotbarDepth--;

	[HarmonyPrefix, HarmonyPatch(typeof(Humanoid), "UseItem")]
	private static bool Hotbar(Humanoid __instance, ItemDrop.ItemData item, ref bool fromInventoryGui)
	{
		if (hotbarDepth <= 0 || !SignModule.QuickUse || __instance != Player.m_localPlayer ||
			SignModule.Hotbar.Value == KeyCode.None) return true;
		fromInventoryGui = !(ZInput.IsGamepadActive() ? ZInput.GetButton("JoyAltKeys") : ZInput.GetKey(SignModule.Hotbar.Value));
		if (fromInventoryGui) return true;
		var target = Hover(Player.m_localPlayer);
		if (!target || target is Sign && !SignModule.Active) return true;
		SignAuthority.Submit(target, item, true);
		return false;
	}

	private static void ShowNumbers()
	{
		if (hidden) hidden.ToggleBindingHint(true);
		hidden = null;
	}

	[HarmonyPostfix, HarmonyPatch(typeof(HotkeyBar), "Update")]
	private static void Numbers(HotkeyBar __instance)
	{
		// Harmony also runs this postfix on the extra bars whose Update was skipped.
		// Their labels and gamepad actions belong to QuickBars.
		if (!__instance || __instance.name != InventoryFeatures.QuickBars.vanillaBarName) return;
		var player = Player.m_localPlayer;
		// Vanilla filters out JoyAltKeys while handling JoyHotbarUse. If another
		// patch already dispatched this frame, never replay the item interaction.
		if (player && SignModule.QuickUse && ZInput.IsGamepadActive() && hotbarFrame != Time.frameCount &&
			ZInput.GetButtonDown("JoyHotbarUse") && ZInput.GetButton("JoyAltKeys") && !SuppressInput &&
			!InventoryGui.IsVisible() && !GameCamera.InFreeFly() && !Hud.IsPieceSelectionVisible() &&
			!StoreGui.IsVisible() && !Hud.InRadial() && !player.IsDead() && !player.IsTeleporting() && Hover(player))
			player.UseHotbarItem(__instance.m_selected + 1);
		if (!player || !SignModule.QuickUse || !SignModule.HideNumbers.Value || ZInput.IsGamepadActive() ||
			SignModule.Hotbar.Value != KeyCode.None && ZInput.GetKey(SignModule.Hotbar.Value) &&
			player.GetVelocity().sqrMagnitude < 1f && !SuppressInput)
		{
			ShowNumbers();
			return;
		}
		if (__instance == hidden) return;
		__instance.ToggleBindingHint(false);
		hidden = __instance;
	}
}
