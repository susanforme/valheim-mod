// Adapted from shudnal My Little UI 1.2.35. See Modules.md.
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.Display;

internal class ChestItem
{
	public int m_stack;

	public int m_value;

	public string m_name;

	public float m_weight;

	public ItemDrop.ItemData.ItemType m_itemType;

	public ChestItem(ItemDrop.ItemData itemData)
	{
		m_name = itemData.m_shared.m_name;
		m_itemType = itemData.m_shared.m_itemType;
	}
}

internal static class ChestHoverText
{
	internal static string RenameHint => ZInput.IsNonClassicFunctionality() && ZInput.IsGamepadActive()
		? "[<color=#ffff00ff><b>$KEY_JoyAltKeys + $KEY_Use</b></color>] $hud_rename"
		: "[<color=#ffff00ff><b>$KEY_AltPlace + $KEY_Use</b></color>] $hud_rename";

	[HarmonyPatch(typeof(Container), "OnContainerChanged")]
	private static class Container_OnContainerChanged_HoverCacheReset
	{
		private static void Postfix(Container __instance)
		{
			if (DisplayModule.Enabled)
			{
				ResetCache(__instance);
			}
		}
	}

	[HarmonyPatch(typeof(Container), "GetHoverText")]
	private static class Container_GetHoverText_Duration
	{
		private static readonly StringBuilder result = new StringBuilder();

		private static void ReorderItemList(ref List<ChestItem> itemsInChest)
		{
			if (DisplayModule.chestContentSortType.Value == DisplayModule.ContentSortType.Position)
			{
				return;
			}
			if (DisplayModule.chestContentSortDir.Value == DisplayModule.ContentSortDir.Desc)
			{
				if (DisplayModule.chestContentSortType.Value == DisplayModule.ContentSortType.Name)
				{
					itemsInChest = itemsInChest.OrderByDescending((ChestItem item) => item.m_name).ToList();
				}
				else if (DisplayModule.chestContentSortType.Value == DisplayModule.ContentSortType.Weight)
				{
					itemsInChest = itemsInChest.OrderByDescending((ChestItem item) => item.m_weight).ToList();
				}
				else if (DisplayModule.chestContentSortType.Value == DisplayModule.ContentSortType.Amount)
				{
					itemsInChest = itemsInChest.OrderByDescending((ChestItem item) => item.m_stack).ToList();
				}
				else if (DisplayModule.chestContentSortType.Value == DisplayModule.ContentSortType.Value)
				{
					itemsInChest = itemsInChest.OrderByDescending((ChestItem item) => item.m_value).ToList();
				}
			}
			else if (DisplayModule.chestContentSortType.Value == DisplayModule.ContentSortType.Name)
			{
				itemsInChest = itemsInChest.OrderBy((ChestItem item) => item.m_name).ToList();
			}
			else if (DisplayModule.chestContentSortType.Value == DisplayModule.ContentSortType.Weight)
			{
				itemsInChest = itemsInChest.OrderBy((ChestItem item) => item.m_weight).ToList();
			}
			else if (DisplayModule.chestContentSortType.Value == DisplayModule.ContentSortType.Amount)
			{
				itemsInChest = itemsInChest.OrderBy((ChestItem item) => item.m_stack).ToList();
			}
			else if (DisplayModule.chestContentSortType.Value == DisplayModule.ContentSortType.Value)
			{
				itemsInChest = itemsInChest.OrderBy((ChestItem item) => item.m_value).ToList();
			}
		}

		private static void AddChestContent(Inventory inventory)
		{
			if (inventory.NrOfItems() == 0)
			{
				return;
			}
			result.Append("\n");
			List<ChestItem> itemsInChest = new List<ChestItem>();
			foreach (ItemDrop.ItemData itemData in inventory.GetAllItemsInGridOrder())
			{
				ChestItem chestItem = itemsInChest.Find((ChestItem item) => item.m_name == itemData.m_shared.m_name);
				if (chestItem == null)
				{
					chestItem = new ChestItem(itemData);
					itemsInChest.Add(chestItem);
				}
				chestItem.m_stack += itemData.m_stack;
				chestItem.m_value += itemData.GetValue();
				chestItem.m_weight += itemData.GetWeight();
			}
			ReorderItemList(ref itemsInChest);
			string itemFormat = "<color=#" + ColorUtility.ToHtmlStringRGBA(DisplayModule.chestContentItemColor.Value) + ">{0}</color>";
			string amountFormat = "<color=#" + ColorUtility.ToHtmlStringRGBA(DisplayModule.chestContentAmountColor.Value) + ">{0}</color>";
			int num = 0;
			int num2 = 0;
			int num3 = 0;
			int num4 = 0;
			int num5 = 0;
			for (int num6 = 0; num6 < itemsInChest.Count; num6++)
			{
				ChestItem chestItem2 = itemsInChest[num6];
				if (num6 < DisplayModule.chestContentLinesToShow.Value)
				{
					AddItemLine(chestItem2.m_name, chestItem2.m_stack);
					continue;
				}
				switch (chestItem2.m_itemType)
				{
				case ItemDrop.ItemData.ItemType.Consumable:
					num3++;
					break;
				case ItemDrop.ItemData.ItemType.Material:
					num5++;
					break;
				case ItemDrop.ItemData.ItemType.OneHandedWeapon:
				case ItemDrop.ItemData.ItemType.Bow:
				case ItemDrop.ItemData.ItemType.Shield:
				case ItemDrop.ItemData.ItemType.TwoHandedWeapon:
				case ItemDrop.ItemData.ItemType.Torch:
				case ItemDrop.ItemData.ItemType.Tool:
				case ItemDrop.ItemData.ItemType.Attach_Atgeir:
				case ItemDrop.ItemData.ItemType.TwoHandedWeaponLeft:
					num4++;
					break;
				case ItemDrop.ItemData.ItemType.Helmet:
				case ItemDrop.ItemData.ItemType.Chest:
				case ItemDrop.ItemData.ItemType.Customization:
				case ItemDrop.ItemData.ItemType.Legs:
				case ItemDrop.ItemData.ItemType.Hands:
				case ItemDrop.ItemData.ItemType.Shoulder:
				case ItemDrop.ItemData.ItemType.Utility:
					num2++;
					break;
				default:
					num++;
					break;
				}
			}
			if (num + num2 + num3 + num4 + num5 != 0)
			{
				result.Append("\n+");
				if (num4 != 0)
				{
					AddItemLine("$radial_handitems", num4);
				}
				if (num2 != 0)
				{
					AddItemLine("$radial_armor_utility", num2);
				}
				if (num3 != 0)
				{
					AddItemLine("$radial_consumables", num3);
				}
				if (num5 != 0)
				{
					AddItemLine("$hud_crafting", num5);
				}
				if (num != 0)
				{
					AddItemLine("$hud_misc", num);
				}
			}
			void AddItemLine(string itemName, int amount)
			{
				ChestPreviewText.Append(result, DisplayModule.chestContentEntryFormat.Value, itemFormat, amountFormat, itemName, amount);
			}
		}

		[HarmonyPostfix]
		private static void AllInOne_ChestHover(Container __instance, ref string __result, bool ___m_checkGuardStone, string ___m_name, Inventory ___m_inventory, bool __runOriginal)
		{
			if (!__runOriginal || !DisplayModule.Enabled) return;
			bool preview = DisplayModule.chestContentEnabled.Value;
			if (IsPlanBuildTotem(__instance) ||
				!__instance.m_nview || !__instance.m_nview.IsValid() || ___m_inventory == null) return;

			// Access can change while the player is still looking at a cached chest.
			if (___m_checkGuardStone && !PrivateArea.CheckAccess(__instance.transform.position, 0f, flash: false)) return;
			if (!__instance.CheckAccess(Game.instance.GetPlayerProfile().GetPlayerID())) return;
			if (previewRevision != Loc.Revision)
			{
				ResetHoverCache();
				previewRevision = Loc.Revision;
			}
			var record = __instance.m_nview.GetZDO();
			string source = PieceLabel.BoxName(record);
			if (hoverTextCache.TryGetValue(record.m_uid, out var cached) && cached.Source == source)
			{
				__result = cached.Hover;
				return;
			}
			__result = FormatHover(___m_name, source, ___m_inventory);
			if (preview)
			{
				result.Clear();
				AddChestContent(___m_inventory);
				__result += result.ToString();
			}
			hoverTextCache[record.m_uid] = (source, __result);
		}

		private static string FormatHover(string name, string text, Inventory inventory)
		{
			result.Clear();
			result.Append(" ");
			if (DisplayModule.chestHoverItems.Value == DisplayModule.ChestItemsHover.Percentage)
			{
				result.Append($"{inventory.SlotsUsedPercentage():F0}%");
			}
			else if (DisplayModule.chestHoverItems.Value == DisplayModule.ChestItemsHover.FreeSlots)
			{
				result.Append($"{inventory.GetEmptySlots()}");
			}
			else if (DisplayModule.chestHoverItems.Value == DisplayModule.ChestItemsHover.ItemsMaxRoom)
			{
				result.Append($"{inventory.NrOfItems()}/{inventory.GetWidth() * inventory.GetHeight()}");
			}
			else if (inventory.NrOfItems() == 0)
			{
				result.Append("( $piece_container_empty )");
			}
			result.Append("\n[<color=#ffff00ff><b>$KEY_Use</b></color>] $piece_container_open");
			if (DisplayModule.chestShowHoldToStack.Value)
			{
				result.Append(" $msg_stackall_hover");
			}
			if (DisplayModule.chestCustomName.Value && DisplayModule.chestShowRename.Value)
				result.Append('\n').Append(RenameHint);
			// A player's name can contain a literal game token such as "$KEY_Use".
			return PieceLabel.Format(Loc.GameText(name), text) + Localization.instance.Localize(result.ToString());
		}
	}

	[HarmonyPatch(typeof(Container), nameof(Container.GetHoverName))]
	private static class ChestName
	{
		[HarmonyPostfix]
		private static void AllInOne_ChestName(Container __instance, ref string __result)
		{
			if (!PieceLabel.BoxNames || !__instance.m_nview || !__instance.m_nview.IsValid()) return;
			var name = PieceLabel.BoxName(__instance.m_nview.GetZDO());
			if (string.IsNullOrWhiteSpace(name) || !Player.m_localPlayer || IsPlanBuildTotem(__instance) ||
				!__instance.CheckAccess(Player.m_localPlayer.GetPlayerID()) ||
				__instance.m_checkGuardStone && !PrivateArea.CheckAccess(__instance.transform.position, 0f, false)) return;
			__result = PieceLabel.Format(Loc.GameText(__result), name);
		}
	}

	[HarmonyPatch(typeof(InventoryGui), nameof(InventoryGui.UpdateContainer))]
	private static class ChestTitle
	{
		// Insert after the game's localization, before the single text assignment.
		// Do not change Inventory.GetName(), also used for game rules and sorting.
		[HarmonyTranspiler]
		private static IEnumerable<CodeInstruction> AllInOne_ChestTitle(IEnumerable<CodeInstruction> instructions)
		{
			bool title = false;
			foreach (var op in instructions)
			{
				if (op.opcode == OpCodes.Ldfld && op.operand is FieldInfo { Name: nameof(InventoryGui.m_containerName) })
					title = true;
				if (title && op.operand is MethodInfo { Name: "set_text" })
				{
					title = false;
					yield return new CodeInstruction(OpCodes.Ldarg_0);
					yield return new CodeInstruction(OpCodes.Call, typeof(ChestTitle).GetMethod(nameof(Title), BindingFlags.Static | BindingFlags.NonPublic));
				}
				yield return op;
			}
		}

		private static string Title(string type, InventoryGui gui) => PieceLabel.Box(gui.m_currentContainer, type);
	}

	[HarmonyPatch(typeof(Container), "Interact")]
	private class Container_Interact_ChestRename
	{
		[HarmonyPriority(0)]
		private static bool Prefix(Container __instance, Humanoid character, bool hold, bool alt, bool ___m_checkGuardStone, bool __runOriginal)
		{
			if (!__runOriginal)
			{
				return false;
			}
			if (!DisplayModule.Enabled)
			{
				return true;
			}
			if (IsPlanBuildTotem(__instance))
			{
				return true;
			}
			if (!DisplayModule.chestCustomName.Value || !__instance.m_nview || !__instance.m_nview.IsValid())
			{
				return true;
			}
			if (!alt)
			{
				return true;
			}
			if (hold)
			{
				return true;
			}
			if (___m_checkGuardStone && !PrivateArea.CheckAccess(__instance.transform.position))
			{
				character.Message(MessageHud.MessageType.Center, "$piece_noaccess");
				return true;
			}
			long playerID = Game.instance.GetPlayerProfile().GetPlayerID();
			if (!__instance.CheckAccess(playerID))
			{
				character.Message(MessageHud.MessageType.Center, "$piece_noaccess");
				return true;
			}
			textInputForContainer = __instance;
			initialName = __instance.m_nview.GetZDO().GetString(ZDOVars.s_text);
			TextInput.instance.m_queuedSign = null;
			TextInput.instance.Show("$hud_rename " + __instance.m_name, __instance.m_nview.GetZDO().GetString(ZDOVars.s_text), 32);
			return false;
		}
	}

	[HarmonyPatch(typeof(TextInput), "setText")]
	private class TextInput_setText_ChestRename
	{
		private static void Postfix(string text)
		{
			if (textInputForContainer != null)
			{
				Network.InteractionAuthority.Rename(textInputForContainer, initialName, text);
				textInputForContainer = null;
			}
		}
	}

	[HarmonyPatch(typeof(TextInput), "Hide")]
	private class TextInput_Hide_ChestRename
	{
		private static void Postfix()
		{
			if (textInputForContainer != null)
			{
				textInputForContainer = null;
			}
		}
	}

	private const string PlanBuildTotemPrefab = "piece_plan_totem";

	internal static Container textInputForContainer;
	private static string initialName;

	private static readonly Dictionary<ZDOID, (string Source, string Hover)> hoverTextCache = new();
	private static int previewRevision;

	private static bool IsPlanBuildTotem(Container container)
	{
		return (bool)container && Utils.GetPrefabName(container.gameObject) == "piece_plan_totem";
	}

	internal static void ResetCache(Container container)
	{
		if (!(container == null) && !(container.m_nview == null) && container.m_nview.IsValid())
		{
			hoverTextCache.Remove(container.m_nview.GetZDO().m_uid);
		}
	}

	internal static void ResetHoverCache()
	{
		hoverTextCache.Clear();
	}
}
