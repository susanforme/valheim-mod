// Adapted from Azumatt Recycle_N_Reclaim 1.4.5. See Modules.md.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace AllInOne.Reclaim;

internal static class KeyboardExtensions
{
	public static bool IsKeyDown(this KeyboardShortcut shortcut)
	{
		if (shortcut.MainKey != KeyCode.None && Input.GetKeyDown(shortcut.MainKey))
		{
			return shortcut.Modifiers.All(Input.GetKey);
		}
		return false;
	}

	public static bool IsKeyHeld(this KeyboardShortcut shortcut)
	{
		if (shortcut.MainKey != KeyCode.None && Input.GetKey(shortcut.MainKey))
		{
			return shortcut.Modifiers.All(Input.GetKey);
		}
		return false;
	}
}
internal static class ToggleExtensions
{
	public static bool IsOn(this ReclaimModule.Toggle toggle)
	{
		return toggle == ReclaimModule.Toggle.On;
	}

	public static bool IsOff(this ReclaimModule.Toggle toggle)
	{
		return toggle == ReclaimModule.Toggle.Off;
	}
}

[HarmonyPatch(typeof(InventoryGrid), "UpdateGui")]
internal static class InventoryGridUpdateGuiPatch
{
	public static Sprite border;
	internal static readonly SlotOverlay Borders = new("RecycleNReclaimBorderImage");

	[HarmonyPostfix, HarmonyAfter(new string[] { "Azumatt.AzuAutoStore", "goldenrevolver.quick_stack_store" })]
	internal static void AllInOne_RecycleMarks(Player player, Inventory ___m_inventory, List<InventoryElement> ___m_elements)
	{
		if (player == null || player.m_inventory != ___m_inventory) return;
		if (!ReclaimModule.InventoryActive)
		{
			Borders.Clear();
			return;
		}
		int width = ___m_inventory.GetWidth();
		UserConfig playerConfig = UserConfig.GetPlayerConfig(player.GetPlayerID());
		foreach (var pos in playerConfig.Marks)
		{
			int index = pos.y * width + pos.x;
			if ((uint)index < ___m_elements.Count && (uint)pos.x < width)
				Borders.Mark(___m_elements[index], ReclaimModule.BorderColorTrashedSlot.Value);
		}
		Borders.Apply(border);
		if (ReclaimModule.TrashingModifierKeybind1.Value.IsKeyHeld() && ReclaimModule.TrashingKeybind.Value.IsKeyDown())
		{
			List<ItemDrop.ItemData> list = new List<ItemDrop.ItemData>();
			List<ItemDrop.ItemData> allItems = ___m_inventory.GetAllItems();
			for (int j = 0; j < allItems.Count; j++)
			{
				ItemDrop.ItemData itemData = allItems[j];
				if (!Storage.KeptItems.Protects(___m_inventory, itemData) && UserConfig.GetPlayerConfig(Player.m_localPlayer.GetPlayerID()).IsSlotTrashed(itemData.m_gridPos))
				{
					list.Add(itemData);
				}
			}
			if (list.Count > 0)
			{
				var items = list.Select(item => (item, item.m_stack, item.m_gridPos)).ToArray();
				ReclaimModule.AuthorizeDiscard(() =>
				{
					foreach (var (item, count, slot) in items)
						if (item.m_gridPos == slot && item.m_stack == count && !Storage.KeptItems.Protects(___m_inventory, item))
							Disposal.InventoryRecycleItem(item, count, ___m_inventory);
				});
			}
			UserConfig.ResetAllTrashing();
		}
		if (!ReclaimModule.TrashingModifierKeybind1.Value.IsKeyHeld())
		{
			UserConfig.ResetAllTrashing();
		}
	}
}
[HarmonyPatch(typeof(InventoryGrid))]
internal class InventoryGridButtonHandlingPatches
{
	[HarmonyPatch("OnLeftClick")]
	[HarmonyPrefix]
	internal static bool OnLeftClick(InventoryGrid __instance, UIInputHandler clickHandler)
	{
		return HandleClick(__instance, clickHandler, isLeftClick: true);
	}

	internal static bool HandleClick(InventoryGrid __instance, UIInputHandler clickHandler, bool isLeftClick)
	{
		Vector2i buttonPos = __instance.GetButtonPos(clickHandler.gameObject);
		return HandleClick(__instance, buttonPos, isLeftClick);
	}

	[HarmonyPatch("UpdateGamepad")]
	private static void Postfix(InventoryGrid __instance)
	{
		if (!(__instance != InventoryGui.instance.m_playerGrid) && __instance.m_uiGroup.IsActive)
		{
			if (ZInput.GetButtonDown("JoyButtonA"))
			{
				HandleClick(__instance, __instance.m_selected, isLeftClick: true);
			}
			else if (ZInput.GetButtonDown("JoyButtonX"))
			{
				HandleClick(__instance, __instance.m_selected, isLeftClick: false);
			}
		}
	}

	internal static bool HandleClick(InventoryGrid __instance, Vector2i buttonPos, bool isLeftClick)
	{
		if (!ReclaimModule.InventoryActive || InventoryGui.instance.m_playerGrid != __instance)
		{
			return true;
		}
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer.IsTeleporting())
		{
			return true;
		}
		if ((bool)InventoryGui.instance.m_dragGo)
		{
			return true;
		}
		if (!ReclaimModule.TrashingModifierKeybind1.Value.IsKeyHeld())
		{
			return true;
		}
		if (buttonPos == new Vector2i(-1, -1))
		{
			return true;
		}
		if (isLeftClick)
		{
			InventoryElement inventoryElement = ((__instance.m_uiGroup.IsActive && ZInput.IsGamepadActive()) ? __instance.GetElement(__instance.m_selected.x, __instance.m_selected.y, __instance.m_inventory.GetWidth()) : __instance.GetHoveredElement());
			if ((object)inventoryElement != null && inventoryElement.m_used)
			{
				UserConfig.GetPlayerConfig(localPlayer.GetPlayerID()).ToggleSlotTrashing(buttonPos);
			}
		}
		return false;
	}
}
[HarmonyPatch(typeof(InventoryGui), "Hide")]
internal static class InventoryGuiHidePatch
{
	[HarmonyPriority(300)]
	private static void Postfix() => UserConfig.ResetAllTrashing();
}

[HarmonyPatch(typeof(ItemDrop.ItemData))]
internal static class TooltipRenderer
{
	[HarmonyPostfix]
	[HarmonyPatch("GetTooltip", new Type[]
	{
		typeof(ItemDrop.ItemData),
		typeof(int),
		typeof(bool),
		typeof(float),
		typeof(int),
		typeof(bool)
	})]
	public static void GetTooltip(ItemDrop.ItemData item, bool crafting, ref string __result)
	{
		if (crafting || item == null || !Settings.Ready || Player.m_localPlayer == null || (!ReclaimModule.DisplayTooltipHint.Value && !ReclaimModule.ShowRecycleYieldInTooltip.Value))
		{
			return;
		}
		StringBuilder stringBuilder = new StringBuilder(256);
		stringBuilder.Append(__result);
		if (ReclaimModule.DisplayTooltipHint.Value && UserConfig.GetPlayerConfig(Player.m_localPlayer.GetPlayerID()).IsSlotTrashed(item.m_gridPos))
		{
			string text = ColorUtility.ToHtmlStringRGB(ReclaimModule.BorderColorTrashedSlot.Value);
			stringBuilder.Append(Environment.NewLine + "<color=#" + text + ">" + Loc.T("ReclaimModule.Slot_is_Trashed_and_will_be_a") + "</color>");
		}
		if (ReclaimModule.ShowRecycleYieldInTooltip.Value)
		{
			RecyclingAnalysisContext recyclingAnalysisContext = new RecyclingAnalysisContext(item);
			if (Reclaimer.TryAnalyzeOneItem(recyclingAnalysisContext, Player.m_localPlayer.GetInventory(), Player.m_localPlayer))
			{
				List<RecyclingAnalysisContext.ReclaimingYieldEntry> list = recyclingAnalysisContext.Entries.Where((RecyclingAnalysisContext.ReclaimingYieldEntry e) => e.Amount > 0).ToList();
				if (list.Count > 0)
				{
					stringBuilder.Append("\n\n<color=orange>" + ReclaimModule.Localize("$allinone_reclaim_tooltip_yield_header") + "</color>");
					foreach (RecyclingAnalysisContext.ReclaimingYieldEntry item2 in list)
					{
						stringBuilder.Append($"\n  {item2.Amount}x {ReclaimModule.Localize(item2.RecipeItemData.m_shared.m_name)}");
					}
					if (recyclingAnalysisContext.RecyclingImpediments.Count > 0)
					{
						stringBuilder.Append("\n<color=red>" + string.Join(", ", recyclingAnalysisContext.RecyclingImpediments) + "</color>");
					}
				}
			}
		}
		__result = stringBuilder.ToString();
	}
}

// A mark only lasts while the modifier is held. Never reload stale deletion marks.
internal sealed class UserConfig
{
	private static readonly UserConfig Active = new UserConfig();
	private readonly HashSet<Vector2i> marks = new HashSet<Vector2i>();
	private long player;
	internal static UserConfig GetPlayerConfig(long id)
	{
		if (Active.player != id) { Active.player = id; ResetAllTrashing(); }
		return Active;
	}
	internal HashSet<Vector2i> Marks => marks;

	internal static void ResetAllTrashing()
	{
		Active.marks.Clear();
		InventoryGridUpdateGuiPatch.Borders.Clear();
	}
	internal void ToggleSlotTrashing(Vector2i pos)
	{
		if (!marks.Add(pos)) marks.Remove(pos);
	}
	internal bool IsSlotTrashed(Vector2i pos) => marks.Contains(pos);
}
