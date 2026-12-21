using AllInOne.InventoryFeatures;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;
using Valheim.UI;

namespace ExtraSlots.HotBars;

public static class HotbarRows
{
	public enum RowMode
	{
		Hold,
		Persistent
	}

	[HarmonyPatch(typeof(Minimap), "UpdateMap")]
	private static class Minimap_UpdateMap_GamepadRowSwitching
	{
		private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
		{
			List<CodeInstruction> list = instructions.ToList();
			List<CodeInstruction> list2 = list.Select((CodeInstruction instruction) => new CodeInstruction(instruction)).ToList();
			MethodInfo method = AccessTools.Method(typeof(ZInput), "GetButtonDown");
			MethodInfo method2 = AccessTools.PropertyGetter(typeof(GameObject), "activeSelf");
			MethodInfo operand = AccessTools.Method(typeof(HotbarRows), "AllowMinimapZoom");
			List<(int, object)> list3 = new List<(int, object)>(2);
			for (int num = 0; num + 2 < list2.Count; num++)
			{
				if (list2[num].opcode != OpCodes.Ldstr || !(list2[num].operand is string text) || (text != "JoyMiniMapZoomIn" && text != "JoyMiniMapZoomOut") || !list2[num + 1].Calls(method))
				{
					continue;
				}
				if (list2[num + 2].opcode != OpCodes.Brfalse && list2[num + 2].opcode != OpCodes.Brfalse_S)
				{
					return Unsupported(list);
				}
				bool flag = false;
				for (int num2 = num + 3; num2 + 1 < list2.Count && num2 < num + 12; num2++)
				{
					if (list2[num2].Calls(method2) && (!(list2[num2 + 1].opcode != OpCodes.Brtrue) || !(list2[num2 + 1].opcode != OpCodes.Brtrue_S)))
					{
						list3.Add((num2 + 2, list2[num2 + 1].operand));
						flag = true;
						break;
					}
				}
				if (!flag)
				{
					return Unsupported(list);
				}
			}
			if (list3.Count != 2 || list3[0].Item1 == list3[1].Item1)
			{
				return Unsupported(list);
			}
			for (int num3 = list3.Count - 1; num3 >= 0; num3--)
			{
				var (num4, operand2) = list3[num3];
				list2.Insert(num4, new CodeInstruction(OpCodes.Call, operand));
				list2.Insert(num4 + 1, new CodeInstruction(OpCodes.Brfalse, operand2));
			}
			return list2;
		}

		private static IEnumerable<CodeInstruction> Unsupported(List<CodeInstruction> original)
		{
			ExtraSlots.LogWarning("Cannot patch minimap zoom for hotbar row switching.");
			return original;
		}
	}

	[HarmonyPatch(typeof(ZInput), "GetMouseScrollWheel")]
	private static class ZInput_GetMouseScrollWheel_SwitchHotbarRow
	{
		private static void Postfix(ref float __result)
		{
			if (__result != 0f && ConsumingMouseWheel())
			{
				__result = 0f;
			}
		}
	}

	[HarmonyPatch(typeof(Inventory), "GetHotbar")]
	private static class Inventory_GetHotbar_SelectedRow
	{
		private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
		{
			List<CodeInstruction> list = instructions.ToList();
			List<CodeInstruction> list2 = list.Select((CodeInstruction instruction) => new CodeInstruction(instruction)).ToList();
			MethodInfo operand = AccessTools.Method(typeof(HotbarRows), "FilterHotbarRow");
			int num = 0;
			for (int num2 = 0; num2 < list2.Count; num2++)
			{
				if (list2[num2].operand is MethodInfo methodInfo && !(methodInfo.DeclaringType != typeof(Enumerable)) && !(methodInfo.Name != "Where") && methodInfo.IsGenericMethod && !(methodInfo.GetGenericArguments()[0] != typeof(ItemDrop.ItemData)))
				{
					ParameterInfo[] parameters = methodInfo.GetParameters();
					if (parameters.Length == 2 && !(parameters[1].ParameterType != typeof(Func<ItemDrop.ItemData, bool>)))
					{
						list2[num2].opcode = OpCodes.Call;
						list2[num2].operand = operand;
						num++;
					}
				}
			}
			if (num == 2)
			{
				return list2;
			}
			ExtraSlots.LogWarning($"Cannot patch GetHotbar row filtering: found {num} predicates.");
			return list;
		}
	}

	[HarmonyPatch(typeof(HotbarGroupConfig), "InitRadialConfig")]
	private static class HotbarGroupConfig_InitRadialConfig_TrackRow
	{
		private static void Postfix()
		{
			renderedRadialRow = CurrentRow;
		}
	}

	[HarmonyPatch(typeof(RadialBase), "Update")]
	private static class RadialBase_Update_SelectedHotbarRow
	{
		private static void Prefix(RadialBase __instance)
		{
			if (__instance.Active && !__instance.m_isClosing && !__instance.m_closeQueued && __instance.m_queuedOpenConfigs.openConfig == null && __instance.CurrentConfig is HotbarGroupConfig && renderedRadialRow != CurrentRow)
			{
				__instance.Refresh();
			}
		}
	}

	[HarmonyPatch(typeof(Inventory), "GetBoundItems")]
	private static class Inventory_GetBoundItems_SelectedRow
	{
		private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
		{
			List<CodeInstruction> list = instructions.Select((CodeInstruction instruction) => new CodeInstruction(instruction)).ToList();
			FieldInfo field = AccessTools.Field(typeof(Vector2i), "y");
			MethodInfo operand = AccessTools.Method(typeof(HotbarRows), "GetRowForInventory");
			int num = -1;
			for (int num2 = 0; num2 < list.Count - 1; num2++)
			{
				if (list[num2].LoadsField(field))
				{
					if (num >= 0)
					{
						ExtraSlots.LogWarning("Cannot patch GetBoundItems: multiple row comparisons.");
						return list;
					}
					num = num2 + 1;
				}
			}
			if (num < 0)
			{
				ExtraSlots.LogWarning("Cannot patch GetBoundItems: row comparison not found.");
				return list;
			}
			if (list[num].opcode == OpCodes.Ldc_I4_0)
			{
				list[num].opcode = OpCodes.Ldarg_0;
				list[num].operand = null;
				list.Insert(num + 1, new CodeInstruction(OpCodes.Call, operand));
				return list;
			}
			OpCode opcode = list[num].opcode;
			if (opcode != OpCodes.Brtrue && opcode != OpCodes.Brtrue_S && opcode != OpCodes.Brfalse && opcode != OpCodes.Brfalse_S)
			{
				ExtraSlots.LogWarning("Cannot patch GetBoundItems: unexpected row comparison.");
				return list;
			}
			CodeInstruction codeInstruction = list[num];
			codeInstruction.opcode = ((!(opcode == OpCodes.Brtrue) && !(opcode == OpCodes.Brtrue_S)) ? ((opcode == OpCodes.Brfalse_S) ? OpCodes.Beq_S : OpCodes.Beq) : ((opcode == OpCodes.Brtrue_S) ? OpCodes.Bne_Un_S : OpCodes.Bne_Un));
			CodeInstruction codeInstruction2 = new CodeInstruction(OpCodes.Ldarg_0);
			codeInstruction2.labels.AddRange(codeInstruction.labels);
			codeInstruction.labels.Clear();
			codeInstruction2.blocks.AddRange(codeInstruction.blocks);
			codeInstruction.blocks.Clear();
			list.Insert(num, codeInstruction2);
			list.Insert(num + 1, new CodeInstruction(OpCodes.Call, operand));
			return list;
		}
	}

	[HarmonyPatch(typeof(Player), "UseHotbarItem")]
	private static class Player_UseHotbarItem_SelectedRow
	{
		private static bool Prefix(Player __instance, bool __runOriginal) =>
			__runOriginal && (__instance != Player.m_localPlayer || !AllInOne.QuickSlots.ModifierHeld);

		private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
		{
			List<CodeInstruction> list = instructions.Select((CodeInstruction instruction) => new CodeInstruction(instruction)).ToList();
			MethodInfo method = AccessTools.Method(typeof(Inventory), "GetItemAt", new Type[2]
			{
				typeof(int),
				typeof(int)
			});
			MethodInfo operand = AccessTools.Method(typeof(HotbarRows), "GetRowForPlayer");
			int num = -1;
			for (int num2 = 1; num2 < list.Count; num2++)
			{
				if (list[num2].Calls(method))
				{
					if (num >= 0 || list[num2 - 1].opcode != OpCodes.Ldc_I4_0)
					{
						ExtraSlots.LogWarning("Cannot patch UseHotbarItem: unexpected inventory lookup.");
						return list;
					}
					num = num2 - 1;
				}
			}
			if (num < 0)
			{
				ExtraSlots.LogWarning("Cannot patch UseHotbarItem: inventory lookup not found.");
				return list;
			}
			list[num].opcode = OpCodes.Ldarg_0;
			list[num].operand = null;
			list.Insert(num + 1, new CodeInstruction(OpCodes.Call, operand));
			return list;
		}
	}

	private static Player currentPlayer;

	private static int currentRow;

	private static int selectedRow;

	private static bool holdWasActive;

	internal static bool HoldingRow => holdWasActive;

	private static RowMode lastMode;

	private static bool readingScroll;

	private static int renderedRadialRow = -1;

	private static readonly Func<ItemDrop.ItemData, bool> selectedHotbarRowFilter = (ItemDrop.ItemData item) => item.m_gridPos.y == CurrentRow;

	internal static int CurrentRow => (ExtraSlots.vanillaHotbarRowsEnabled.Value || ExtraSlots.vanillaHotbarGamepadRowSwitching.Value) ? currentRow : 0;

	internal static void Reset()
	{
		currentPlayer = null;
		currentRow = selectedRow = 0;
		holdWasActive = readingScroll = false;
		renderedRadialRow = -1;
	}

	internal static void UpdateInput(Player player)
	{
		if ((object)currentPlayer != player)
		{
			currentPlayer = player;
			currentRow = 0;
			selectedRow = 0;
			holdWasActive = false;
		}
		bool value = ExtraSlots.vanillaHotbarRowsEnabled.Value;
		bool value2 = ExtraSlots.vanillaHotbarGamepadRowSwitching.Value;
		if (!value && !value2)
		{
			currentRow = 0;
			selectedRow = 0;
			holdWasActive = false;
			lastMode = ExtraSlots.vanillaHotbarRowMode.Value;
			return;
		}
		RowMode value3 = ExtraSlots.vanillaHotbarRowMode.Value;
		if (lastMode != value3)
		{
			if (!value2)
			{
				selectedRow = 0;
			}
			lastMode = value3;
		}
		int inventoryHeightPlayer = Slots.InventoryHeightPlayer;
		selectedRow = Mathf.Clamp(selectedRow, 0, inventoryHeightPlayer - 1);
		int num = selectedRow;
		bool flag = player.TakeInput() && !GameCamera.InFreeFly();
		if (CanSwitchRowsWithGamepad(player))
		{
			bool buttonDown = ZInput.GetButtonDown("JoyHotbarLeft");
			bool buttonDown2 = ZInput.GetButtonDown("JoyHotbarRight");
			if (buttonDown != buttonDown2)
			{
				selectedRow = (selectedRow + ((!buttonDown) ? 1 : (inventoryHeightPlayer - 1))) % inventoryHeightPlayer;
			}
		}
		if (value3 == RowMode.Hold && value)
		{
			bool flag2 = flag && PreventSimilarHotkeys.IsShortcutPressed(ExtraSlots.vanillaHotbarRowModifier.Value);
			currentRow = (flag2 ? ResolveRow(ExtraSlots.vanillaHotbarHoldRow.Value, inventoryHeightPlayer) : (value2 ? selectedRow : 0));
			if (flag2 != holdWasActive)
			{
				if (flag2)
				{
					PlayOpenInventorySound(player);
				}
				else if (flag)
				{
					PlayCloseInventorySound(player);
				}
				holdWasActive = flag2;
			}
			else if (!flag2 && selectedRow != num)
			{
				PlayRowChangeSound(player);
			}
			return;
		}
		holdWasActive = false;
		if (flag && value)
		{
			bool flag3 = PreventSimilarHotkeys.IsShortcutDown(ExtraSlots.vanillaHotbarPreviousRow.Value);
			bool flag4 = PreventSimilarHotkeys.IsShortcutDown(ExtraSlots.vanillaHotbarNextRow.Value);
			if (flag3 != flag4)
			{
				selectedRow = (selectedRow + ((!flag3) ? 1 : (inventoryHeightPlayer - 1))) % inventoryHeightPlayer;
			}
			if (ExtraSlots.vanillaHotbarScrollToSwitch.Value && !player.InPlaceMode() && PreventSimilarHotkeys.IsShortcutPressed(ExtraSlots.vanillaHotbarRowModifier.Value))
			{
				readingScroll = true;
				float mouseScrollWheel;
				try
				{
					mouseScrollWheel = ZInput.GetMouseScrollWheel();
				}
				finally
				{
					readingScroll = false;
				}
				if (mouseScrollWheel > 0f)
				{
					selectedRow = (selectedRow + inventoryHeightPlayer - 1) % inventoryHeightPlayer;
				}
				else if (mouseScrollWheel < 0f)
				{
					selectedRow = (selectedRow + 1) % inventoryHeightPlayer;
				}
			}
		}
		currentRow = selectedRow;
		if (selectedRow != num)
		{
			PlayRowChangeSound(player);
		}
	}

	private static void PlayRowChangeSound(Player player)
	{
		InventoryGui instance = InventoryGui.instance;
		if ((bool)instance)
		{
			Vector3 position = player.transform.position;
			instance.m_openInventoryEffects.Create(position, Quaternion.identity);
			if (selectedRow == 0)
			{
				instance.m_setActiveGroupEffects.Create(position, Quaternion.identity);
			}
		}
	}

	private static void PlayOpenInventorySound(Player player)
	{
		InventoryGui instance = InventoryGui.instance;
		if ((bool)instance)
		{
			instance.m_openInventoryEffects.Create(player.transform.position, Quaternion.identity);
		}
	}

	private static void PlayCloseInventorySound(Player player)
	{
		InventoryGui instance = InventoryGui.instance;
		if ((bool)instance)
		{
			instance.m_closeInventoryEffects.Create(player.transform.position, Quaternion.identity);
		}
	}

	private static bool CanSwitchRowsWithGamepad(Player player)
	{
		return ExtraSlots.vanillaHotbarGamepadRowSwitching.Value && ZInput.IsGamepadActive() && ZInput.GetButton("JoyAltKeys") && (bool)player && player.TakeInput() && !player.InPlaceMode() && !Hud.InRadial() && !PlantEasilyCompat.DisableGamepadInput;
	}

	private static bool AllowMinimapZoom()
	{
		return !CanSwitchRowsWithGamepad(Player.m_localPlayer);
	}

	private static int ResolveRow(int configuredRow, int height)
	{
		return Mathf.Clamp((configuredRow < 0) ? (height + configuredRow) : Math.Max(0, configuredRow - 1), 0, height - 1);
	}

	private static int GetRowForInventory(Inventory inventory)
	{
		return (inventory == Player.m_localPlayer?.GetInventory()) ? CurrentRow : 0;
	}

	private static int GetRowForPlayer(Player player)
	{
		return ((object)player == Player.m_localPlayer) ? CurrentRow : 0;
	}

	private static bool ConsumingMouseWheel()
	{
		if (readingScroll || !ExtraSlots.vanillaHotbarRowsEnabled.Value || ExtraSlots.vanillaHotbarRowMode.Value != RowMode.Persistent || !ExtraSlots.vanillaHotbarScrollToSwitch.Value)
		{
			return false;
		}
		Player localPlayer = Player.m_localPlayer;
		return (bool)localPlayer && localPlayer.TakeInput() && !localPlayer.InPlaceMode() && !GameCamera.InFreeFly() && PreventSimilarHotkeys.IsShortcutPressed(ExtraSlots.vanillaHotbarRowModifier.Value);
	}

	private static IEnumerable<ItemDrop.ItemData> FilterHotbarRow(IEnumerable<ItemDrop.ItemData> items, Func<ItemDrop.ItemData, bool> originalFilter)
	{
		if (CurrentRow != 0 && items == Player.m_localPlayer?.GetInventory()?.m_inventory)
		{
			return items.Where(selectedHotbarRowFilter);
		}
		return items.Where(originalFilter);
	}
}
