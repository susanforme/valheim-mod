using SlotSettings = ExtraSlots.ExtraSlots;
using ExtraSlots.HotBars;
using ExtraSlots;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AllInOne.InventoryFeatures;

public static class QuickBars
{
	private readonly struct ElementExtraData(RectTransform bindingRect, TMP_Text bindingText, Image queuedImage)
	{
		public readonly RectTransform BindingRect = bindingRect;

		public readonly TMP_Text BindingText = bindingText;

		public readonly Image QueuedImage = queuedImage;
	}

	private sealed class HotkeyBarRefreshGate
	{
		private const float HeartbeatInterval = 1f;

		private const float ErrorRetryInterval = 1f;

		private const float ErrorLogInterval = 30f;

		private static int inventoryRevision;

		private ItemDrop.ItemData[] items = new ItemDrop.ItemData[8];

		private int[] stacks = new int[8];

		private float[] durabilities = new float[8];

		private bool[] equipped = new bool[8];

		private int[] qualities = new int[8];

		private int[] variants = new int[8];

		private int[] gridX = new int[8];

		private int itemCount;

		private int elementCount = -1;

		private int selected;

		private int hotbarRow;

		private int revision;

		private int actionQueueCount;

		private Player.MinorActionData firstQueuedAction;

		private bool gamepadActive;

		private bool playerAlive;

		private float lastRefreshTime;

		private bool updateFailed;

		private float nextRetryTime;

		private float nextErrorLogTime;

		private int suppressedErrors;

		internal bool CanAttemptUpdate => !updateFailed || Time.unscaledTime >= nextRetryTime;

		internal bool ShouldRefresh(HotkeyBar bar, Player player)
		{
			if (updateFailed)
			{
				return CanAttemptUpdate;
			}
			if (elementCount == -1 || !player.IsDead() != playerAlive || bar.m_elements.Count != elementCount || bar.m_selected != selected || revision != inventoryRevision || (bar.name == "HotKeyBar" && hotbarRow != HotbarRows.CurrentRow) || ZInput.IsGamepadActive() != gamepadActive || player.GetActionQueueCount() != actionQueueCount || ((player.m_actionQueue.Count > 0) ? player.m_actionQueue[0] : null) != firstQueuedAction || Time.unscaledTime - lastRefreshTime > 1f)
			{
				return true;
			}
			for (int i = 0; i < itemCount; i++)
			{
				ItemDrop.ItemData itemData = items[i];
				if (itemData == null || itemData.m_stack != stacks[i] || itemData.m_durability != durabilities[i] || itemData.m_equipped != equipped[i] || itemData.m_quality != qualities[i] || itemData.m_variant != variants[i] || itemData.m_gridPos.x != gridX[i])
				{
					return true;
				}
				if (itemData.m_shared.m_useDurability && itemData.m_durability <= 0f)
				{
					return true;
				}
			}
			return false;
		}

		internal void Resample(HotkeyBar bar, Player player)
		{
			playerAlive = !player.IsDead();
			itemCount = (playerAlive ? bar.m_items.Count : 0);
			if (itemCount > items.Length)
			{
				Grow(itemCount);
			}
			for (int i = 0; i < itemCount; i++)
			{
				ItemDrop.ItemData itemData = bar.m_items[i];
				items[i] = itemData;
				if (itemData != null)
				{
					stacks[i] = itemData.m_stack;
					durabilities[i] = itemData.m_durability;
					equipped[i] = itemData.m_equipped;
					qualities[i] = itemData.m_quality;
					variants[i] = itemData.m_variant;
					gridX[i] = itemData.m_gridPos.x;
				}
			}
			for (int j = itemCount; j < items.Length; j++)
			{
				items[j] = null;
			}
			elementCount = bar.m_elements.Count;
			selected = bar.m_selected;
			hotbarRow = HotbarRows.CurrentRow;
			revision = inventoryRevision;
			actionQueueCount = player.GetActionQueueCount();
			firstQueuedAction = ((actionQueueCount > 0) ? player.m_actionQueue[0] : null);
			gamepadActive = ZInput.IsGamepadActive();
			lastRefreshTime = Time.unscaledTime;
		}

		internal void ReportSuccess()
		{
			updateFailed = false;
			suppressedErrors = 0;
		}

		internal void ReportFailure(HotkeyBar bar, Exception exception)
		{
			updateFailed = true;
			elementCount = -1;
			float unscaledTime = Time.unscaledTime;
			nextRetryTime = unscaledTime + 1f;
			if (bar?.m_elements != null)
			{
				foreach (HotkeyBar.ElementData element in bar.m_elements)
				{
					if (element?.m_go != null)
					{
						elementsExtraData.Remove(element.m_go);
					}
				}
			}
			if (unscaledTime < nextErrorLogTime)
			{
				suppressedErrors++;
				return;
			}
			nextErrorLogTime = unscaledTime + 30f;
			string arg = (bar ? bar.name : "<destroyed>");
			string arg2 = ((bar?.m_items == null) ? "<null>" : string.Join(", ", bar.m_items.Select((ItemDrop.ItemData item) => (item == null) ? "<null>" : string.Format("{0}@{1}", item.m_shared?.m_name ?? "<unknown>", item.m_gridPos))));
			SlotSettings.LogWarning($"Hotbar '{arg}' update failed; retrying in {1f:0} second. " + $"Repeated errors are logged at most once every {30f:0} seconds per bar. " + $"Elements={bar?.m_elements?.Count ?? (-1)}, items={bar?.m_items?.Count ?? (-1)}, suppressed={suppressedErrors}. " + $"Items: [{arg2}].\n{exception}");
			suppressedErrors = 0;
		}

		private void Grow(int size)
		{
			items = new ItemDrop.ItemData[size];
			stacks = new int[size];
			durabilities = new float[size];
			equipped = new bool[size];
			qualities = new int[size];
			variants = new int[size];
			gridX = new int[size];
		}

		internal static void BumpRevision(Humanoid humanoid)
		{
			if (humanoid == Player.m_localPlayer)
			{
				inventoryRevision++;
			}
		}
	}

	private sealed class HotkeyBarLayout
	{
		internal readonly Slots.Slot[] SlotsByColumn;

		internal readonly ItemDrop.ItemData[] ItemsByColumn;

		internal readonly int[] DisplayIndices;

		internal readonly int[] VisibleColumns;

		internal readonly int Width;

		internal int VisibleCount { get; private set; }

		internal (int Columns, bool Up, float Spacing) Geometry;

		internal HotkeyBarLayout(string barName, Inventory inventory)
		{
			Width = inventory.GetWidth();
			if (Width <= 0)
			{
				throw new InvalidOperationException($"Invalid inventory width {Width} for hotbar '{barName}'.");
			}
			SlotsByColumn = new Slots.Slot[Width];
			ItemsByColumn = new ItemDrop.ItemData[Width];
			DisplayIndices = new int[Width];
			for (int i = 0; i < Width; i++)
			{
				DisplayIndices[i] = -1;
			}
			Slots.Slot[] slotsForBar = GetSlotsForBar(barName);
			VisibleColumns = new int[slotsForBar.Length];
			int[] array = new int[slotsForBar.Length];
			bool[] array2 = new bool[Width];
			int num = -1;
			for (int j = 0; j < slotsForBar.Length; j++)
			{
				Slots.Slot slot = slotsForBar[j];
				if (slot == null)
				{
					continue;
				}
				int x = slot.GridPosition.x;
				if (x < 0 || x >= Width || SlotsByColumn[x] != null)
				{
					throw new InvalidOperationException("Hotbar '" + barName + "' cannot map slot '" + slot.ID + "' " + $"at {slot.GridPosition} to a unique inventory column (width={Width}).");
				}
				SlotsByColumn[x] = slot;
				DisplayIndices[x] = j;
				array[j] = x;
				if (!slot.CanUseFromBar)
				{
					continue;
				}
				array2[x] = true;
				ItemDrop.ItemData item = slot.Item;
				if (item != null)
				{
					if (item.m_gridPos != slot.GridPosition)
					{
						throw new InvalidOperationException("Hotbar '" + barName + "' slot '" + slot.ID + "' at " + $"{slot.GridPosition} contains an item at {item.m_gridPos}.");
					}
					ItemsByColumn[x] = item;
					num = j;
				}
			}
			bool flag = ShouldShowEmptySlots(barName);
			for (int k = 0; k < slotsForBar.Length; k++)
			{
				Slots.Slot slot2 = slotsForBar[k];
				if (slot2 != null)
				{
					int num2 = array[k];
					if (array2[num2] && (flag || k <= num))
					{
						VisibleColumns[VisibleCount++] = num2;
					}
				}
			}
		}

		internal Slots.Slot GetSlot(int column)
		{
			return (column >= 0 && column < Width) ? SlotsByColumn[column] : null;
		}

		internal int GetVisibleOrder(int column)
		{
			for (int i = 0; i < VisibleCount; i++)
			{
				if (VisibleColumns[i] == column)
				{
					return i;
				}
			}
			return -1;
		}
	}

	[HarmonyPatch(typeof(HotkeyBar), "ToggleBindingHint")]
	private static class HotkeyBar_ToggleBindingHint_ExtraSlotLabels
	{
		private static void Postfix(HotkeyBar __instance, bool bShouldEnable)
		{
			if (!__instance || !IsExtraSlotsHotBar(__instance.name) || __instance.m_elements == null)
			{
				return;
			}
			HotkeyBarLayout layout = GetLayout(__instance);
			for (int i = 0; i < __instance.m_elements.Count; i++)
			{
				HotkeyBar.ElementData elementData = __instance.m_elements[i];
				if (elementData != null && (bool)elementData.m_go)
				{
					Slots.Slot slot = layout?.GetSlot(i);
					TMP_Text bindingText = GetElementExtraData(elementData).BindingText;
					if ((bool)bindingText)
					{
						bindingText.text = ((bShouldEnable && slot != null) ? slot.GetShortcutText() : string.Empty);
					}
				}
			}
		}
	}

	private sealed class HotkeyBarRenderContext
	{
		internal readonly HotkeyBar Bar;

		internal HotkeyBarLayout Layout;

		internal bool ItemsCollected;

		internal HotkeyBarRenderContext(HotkeyBar bar)
		{
			Bar = bar;
		}

		internal void CollectItems(Inventory inventory, List<ItemDrop.ItemData> items)
		{
			if (ItemsCollected || items != Bar.m_items)
			{
				throw new InvalidOperationException("Unexpected item collection for hotbar '" + Bar.name + "'.");
			}
			items.Clear();
			if (inventory != null && inventory == Slots.PlayerInventory)
			{
				Layout = new HotkeyBarLayout(Bar.name, inventory);
				for (int i = 0; i < Layout.Width; i++)
				{
					ItemDrop.ItemData itemData = Layout.ItemsByColumn[i];
					if (itemData != null)
					{
						items.Add(itemData);
					}
				}
			}
			ItemsCollected = true;
		}
	}

	[HarmonyPatch(typeof(HotkeyBar), "UpdateIcons")]
	private static class HotkeyBar_UpdateIcons_VanillaLayout
	{
		private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
		{
			List<CodeInstruction> list = instructions.ToList();
			List<CodeInstruction> list2 = list.Select((CodeInstruction instruction) => new CodeInstruction(instruction)).ToList();
			hotbarLayoutPatched = false;
			FieldInfo field = AccessTools.Field(typeof(HotkeyBar), "m_elements");
			MethodInfo method = AccessTools.Method(typeof(Inventory), "GetBoundItems");
			MethodInfo method2 = AccessTools.PropertyGetter(typeof(List<HotkeyBar.ElementData>), "Count");
			MethodInfo operand = AccessTools.Method(typeof(QuickBars), "CollectHotbarItems");
			MethodInfo operand2 = AccessTools.Method(typeof(QuickBars), "ResolveElementCount");
			int num = -1;
			int num2 = -1;
			CodeInstruction item = null;
			for (int num3 = 0; num3 < list2.Count; num3++)
			{
				if (list2[num3].Calls(method))
				{
					if (num >= 0 || list2[num3].blocks.Count != 0)
					{
						return Unsupported(list, "ambiguous item collection");
					}
					num = num3;
				}
				if (num3 + 3 >= list2.Count || !list2[num3].LoadsField(field) || !list2[num3 + 1].Calls(method2))
				{
					continue;
				}
				CodeInstruction codeInstruction = StoreLoadedLocal(list2[num3 + 2]);
				OpCode opcode = list2[num3 + 3].opcode;
				if (codeInstruction != null && (!(opcode != OpCodes.Beq) || !(opcode != OpCodes.Beq_S) || !(opcode != OpCodes.Bne_Un) || !(opcode != OpCodes.Bne_Un_S) || !(opcode != OpCodes.Ceq)))
				{
					if (num2 >= 0 || list2[num3 + 3].blocks.Count != 0)
					{
						return Unsupported(list, "ambiguous element allocation check");
					}
					num2 = num3 + 3;
					item = codeInstruction;
				}
			}
			if (num < 0 || num2 < 0)
			{
				return Unsupported(list, $"collection={num}, allocation={num2}");
			}
			CodeInstruction codeInstruction2 = list2[num];
			codeInstruction2.opcode = OpCodes.Call;
			codeInstruction2.operand = operand;
			CodeInstruction codeInstruction3 = list2[num2];
			List<CodeInstruction> list3 = new List<CodeInstruction>(list2.Count + 5);
			foreach (CodeInstruction item2 in list2)
			{
				if (item2 == codeInstruction2 || item2 == codeInstruction3)
				{
					CodeInstruction codeInstruction4 = new CodeInstruction(OpCodes.Ldarg_0);
					codeInstruction4.labels.AddRange(item2.labels);
					item2.labels.Clear();
					list3.Add(codeInstruction4);
					if (item2 == codeInstruction3)
					{
						list3.Add(new CodeInstruction(OpCodes.Call, operand2));
						list3.Add(new CodeInstruction(OpCodes.Dup));
						list3.Add(item);
					}
				}
				list3.Add(item2);
			}
			hotbarLayoutPatched = true;
			return list3;
		}

		private static IEnumerable<CodeInstruction> Unsupported(List<CodeInstruction> original, string reason)
		{
			SlotSettings.LogWarning("Hotbar layout patch could not be applied (" + reason + "). Extra hotbar icon updates are disabled; native and other mods' bars remain unchanged.");
			return original;
		}

		private static CodeInstruction StoreLoadedLocal(CodeInstruction load)
		{
			if (load.opcode == OpCodes.Ldloc_0)
			{
				return new CodeInstruction(OpCodes.Stloc_0);
			}
			if (load.opcode == OpCodes.Ldloc_1)
			{
				return new CodeInstruction(OpCodes.Stloc_1);
			}
			if (load.opcode == OpCodes.Ldloc_2)
			{
				return new CodeInstruction(OpCodes.Stloc_2);
			}
			if (load.opcode == OpCodes.Ldloc_3)
			{
				return new CodeInstruction(OpCodes.Stloc_3);
			}
			if (load.opcode == OpCodes.Ldloc_S)
			{
				return new CodeInstruction(OpCodes.Stloc_S, load.operand);
			}
			if (load.opcode == OpCodes.Ldloc)
			{
				return new CodeInstruction(OpCodes.Stloc, load.operand);
			}
			return null;
		}
	}

	[HarmonyPatch(typeof(HotkeyBar), "ElementClicked")]
	private static class HotkeyBar_ElementClicked_UseExtraSlot
	{
		private static bool Prefix(HotkeyBar __instance, Player player, int i)
		{
			if (__instance.name == "HotKeyBar" || !IsBarToControl(__instance))
			{
				return true;
			}
			if (player == Slots.CurrentPlayer && ZInput.IsTouchPressedDown() && ZInput.HasDoubleTapped() && IsSelectableElement(__instance, i))
			{
				__instance.m_selected = i;
				ItemDrop.ItemData itemForElement = GetItemForElement(__instance, i);
				if (itemForElement != null)
				{
					player.UseItem(null, itemForElement, fromInventoryGui: false);
				}
			}
			return false;
		}
	}

	[HarmonyPatch(typeof(Hud), "Update")]
	public static class Hud_Update_BarController
	{
		public static void Postfix()
		{
			Player localPlayer = Player.m_localPlayer;
			if (!localPlayer)
			{
				return;
			}
			if (QuickSlotsHotBar.Refresh() | AmmoSlotsHotBar.Refresh() | FoodSlotsHotBar.Refresh())
			{
				ResetBars();
				return;
			}
			if (QuickBars.bars == null)
			{
				QuickBars.bars = GetHotKeyBarsToControl();
			}
			if (!AreBarsValid())
			{
				ResetBars();
			}
			else
			{
				if (NoBarsToControl())
				{
					return;
				}
				bool joyButtonDown = GetJoyButtonDown("JoyHotbarLeft");
				bool joyButtonDown2 = GetJoyButtonDown("JoyHotbarRight");
				bool joyButtonDown3 = GetJoyButtonDown("JoyHotbarUse");
				if ((joyButtonDown || joyButtonDown2 || joyButtonDown3) && !UpdateCurrentHotkeyBar(joyButtonDown, joyButtonDown2, joyButtonDown3))
				{
					ChangeActiveHotkeyBar();
				}
				List<HotkeyBar> bars = QuickBars.bars;
				if (bars == null)
				{
					return;
				}
				for (int i = 0; i < bars.Count; i++)
				{
					if (bars != QuickBars.bars)
					{
						break;
					}
					HotkeyBar hotkeyBar = bars[i];
					if (!hotkeyBar)
					{
						continue;
					}
					if (!refreshGates.TryGetValue(hotkeyBar, out var value))
					{
						value = new HotkeyBarRefreshGate();
						refreshGates[hotkeyBar] = value;
					}
					if (!value.CanAttemptUpdate || renderContexts.ContainsKey(hotkeyBar))
					{
						continue;
					}
					try
					{
						if (_currentBarIndex != i || !IsSelectableElement(hotkeyBar, hotkeyBar.m_selected))
						{
							hotkeyBar.m_selected = -1;
						}
						if (value.ShouldRefresh(hotkeyBar, localPlayer))
						{
							hotkeyBar.UpdateIcons(localPlayer);
							value.Resample(hotkeyBar, localPlayer);
						}
						UpdateQueuedIndicators(hotkeyBar, localPlayer);
						value.ReportSuccess();
					}
					catch (Exception exception)
					{
						value.ReportFailure(hotkeyBar, exception);
					}
				}
			}
		}
	}

	[HarmonyPatch(typeof(Player), "OnInventoryChanged")]
	private static class Player_OnInventoryChanged_BumpHotbarRevision
	{
		private static void Postfix(Player __instance)
		{
			HotkeyBarRefreshGate.BumpRevision(__instance);
		}
	}

	[HarmonyPatch(typeof(Humanoid), "EquipItem")]
	private static class Humanoid_EquipItem_BumpHotbarRevision
	{
		private static void Postfix(Humanoid __instance)
		{
			HotkeyBarRefreshGate.BumpRevision(__instance);
		}
	}

	[HarmonyPatch(typeof(Humanoid), "UnequipItem")]
	private static class Humanoid_UnequipItem_BumpHotbarRevision
	{
		private static void Postfix(Humanoid __instance)
		{
			HotkeyBarRefreshGate.BumpRevision(__instance);
		}
	}

	[HarmonyPatch(typeof(Hud), "OnDestroy")]
	public static class Hud_OnDestroy_ResetBars
	{
		public static void Postfix()
		{
			ResetBars();
		}
	}

	[HarmonyPatch(typeof(HotkeyBar), "Update")]
	public static class HotkeyBar_Update_PreventCall
	{
		[HarmonyPriority(800)]
		public static bool Prefix(HotkeyBar __instance)
		{
			return !IsExtraSlotsHotBar(__instance.name) && (!IsBarToControl(__instance) || NoBarsToControl()) && !PlantEasilyCompat.DisableGamepadInput;
		}
	}

	[HarmonyPatch(typeof(HotkeyBar), "UpdateIcons")]
	public static class HotkeyBar_UpdateIcons_QuickBarsUpdate
	{
		[HarmonyPriority(800)]
		private static bool Prefix(HotkeyBar __instance, out HotkeyBarRenderContext __state)
		{
			__state = null;
			if (!__instance || !IsExtraSlotsHotBar(__instance.name))
			{
				return true;
			}
			if (!hotbarLayoutPatched || renderContexts.ContainsKey(__instance))
			{
				return false;
			}
			__state = new HotkeyBarRenderContext(__instance);
			renderContexts.Add(__instance, __state);
			return true;
		}

		[HarmonyPostfix, HarmonyPriority(800)]
		private static void AllInOne_UpdateQuickBar(HotkeyBar __instance, HotkeyBarRenderContext __state, bool __runOriginal, Player player)
		{
			if (!__runOriginal || !__instance) return;
			AllInOne.SlotStyles.ApplyBar(__instance, player);
			if (__state == null || !__state.ItemsCollected)
			{
				return;
			}
			string name = __instance.name;
			bool value;
			bool value3;
			float value4;
			int value2;
			if (name == "ExtraSlotsFoodHotBar")
			{
				value = SlotSettings.foodSlotsHideStackSize.Value;
				value2 = SlotSettings.foodSlotsWidthInElements.Value;
				value3 = SlotSettings.foodSlotsFillDirectionUp.Value;
				value4 = SlotSettings.foodSlotsElementSpace.Value;
			}
			else if (name == "ExtraSlotsAmmoHotBar")
			{
				value = SlotSettings.ammoSlotsHideStackSize.Value;
				value2 = SlotSettings.ammoSlotsWidthInElements.Value;
				value3 = SlotSettings.ammoSlotsFillDirectionUp.Value;
				value4 = SlotSettings.ammoSlotsElementSpace.Value;
			}
			else
			{
				value = SlotSettings.quickSlotsHideStackSize.Value;
				value2 = SlotSettings.quickSlotsWidthInElements.Value;
				value3 = SlotSettings.quickSlotsFillDirectionUp.Value;
				value4 = SlotSettings.quickSlotsElementSpace.Value;
			}
			value2 = Mathf.Max(1, value2);
			HotkeyBarLayout layout = __state.Layout;
			if (layout == null)
			{
				renderedLayouts.Remove(__instance);
				return;
			}
			// ResetBars clears the previous layout after an anchor, offset or scale change.
			layout.Geometry = (value2, value3, value4);
			bool layoutChanged = !renderedLayouts.TryGetValue(__instance, out var previous) || previous.Geometry != layout.Geometry;
			renderedLayouts[__instance] = layout;
			for (int i = 0; i < __instance.m_elements.Count; i++)
			{
				HotkeyBar.ElementData elementData = __instance.m_elements[i];
				if (elementData == null || !elementData.m_go)
				{
					continue;
				}
				Slots.Slot slot = layout.GetSlot(i);
				bool flag = slot != null && layout.GetVisibleOrder(i) >= 0;
				elementData.m_go.SetActive(flag);
				if (!flag)
				{
					elementData.m_selection.SetActive(value: false);
					TMP_Text bindingText = GetElementExtraData(elementData).BindingText;
					if ((bool)bindingText)
					{
						bindingText.text = string.Empty;
					}
					continue;
				}
				ElementExtraData elementExtraData = GetElementExtraData(elementData);
				EquipmentPanel.SetSlotLabel(elementExtraData.BindingRect, elementExtraData.BindingText, slot, hotbarElement: true);
				if (!elementData.m_used)
				{
					elementData.m_icon.gameObject.SetActive(value: false);
					elementData.m_durability.gameObject.SetActive(value: false);
					elementData.m_equiped.SetActive(value: false);
					elementData.m_queued.SetActive(value: false);
					elementData.m_amount.gameObject.SetActive(value: false);
				}
				elementData.m_selection.SetActive(ZInput.IsGamepadActive() && i == __instance.m_selected);
				if (value && elementData.m_amount.gameObject.activeInHierarchy)
				{
					ItemDrop.ItemData itemData = layout.ItemsByColumn[i];
					if (itemData != null && (itemData.IsEquipable() || itemData.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Consumable))
					{
						elementData.m_amount.SetText(elementData.m_stackText.ToFastString());
					}
				}
				int num = layout.DisplayIndices[i];
				elementData.m_go.transform.localPosition = new Vector3(num % value2, (value3 ? 1 : (-1)) * (num / value2), 0f) * value4;
			}
			if (layoutChanged)
			{
				__instance.SendMessage("OnHotbarLayoutChanged", SendMessageOptions.DontRequireReceiver);
			}
			if (!IsSelectableElement(__instance, __instance.m_selected))
			{
				__instance.m_selected = -1;
			}
		}

		[HarmonyPriority(0)]
		private static void Finalizer(ref HotkeyBarRenderContext __state, Exception __exception)
		{
			HotkeyBarRenderContext hotkeyBarRenderContext = __state;
			__state = null;
			if (hotkeyBarRenderContext != null)
			{
				if (renderContexts.TryGetValue(hotkeyBarRenderContext.Bar, out var value) && value == hotkeyBarRenderContext)
				{
					renderContexts.Remove(hotkeyBarRenderContext.Bar);
				}
				if (__exception != null || !hotkeyBarRenderContext.ItemsCollected)
				{
					renderedLayouts.Remove(hotkeyBarRenderContext.Bar);
				}
			}
		}
	}

	[HarmonyPatch(typeof(Hud), "Awake")]
	public static class Hud_Awake_CreateQuickBars
	{
		public static void Postfix()
		{
			QuickSlotsHotBar.MarkDirty();
			AmmoSlotsHotBar.MarkDirty();
			FoodSlotsHotBar.MarkDirty();
		}
	}

	[HarmonyPatch(typeof(Hud), "OnDestroy")]
	public static class Hud_OnDestroy_ClearQuickBars
	{
		public static void Postfix()
		{
			QuickSlotsHotBar.ClearBar();
			AmmoSlotsHotBar.ClearBar();
			FoodSlotsHotBar.ClearBar();
		}
	}

	[HarmonyPatch(typeof(Player), "Update")]
	private static class Player_Update_SlotsUse
	{
		private static void Prefix(Player __instance)
		{
			if (Slots.IsValidPlayer(__instance))
			{
				HotbarRows.UpdateInput(__instance);
			}
		}

	}

	public const string vanillaBarName = "HotKeyBar";

	private static List<HotkeyBar> bars;

	private static int _currentBarIndex = -1;

	private static readonly HashSet<string> barNames = new HashSet<string> { "HotKeyBar", "ExtraSlotsQuickSlotsHotBar", "ExtraSlotsAmmoHotBar", "ExtraSlotsFoodHotBar" };

	private static readonly Dictionary<GameObject, ElementExtraData> elementsExtraData = new Dictionary<GameObject, ElementExtraData>(32);

	private static readonly Dictionary<HotkeyBar, HotkeyBarRefreshGate> refreshGates = new Dictionary<HotkeyBar, HotkeyBarRefreshGate>();

	private static readonly Dictionary<HotkeyBar, HotkeyBarRenderContext> renderContexts = new Dictionary<HotkeyBar, HotkeyBarRenderContext>();

	private static readonly Dictionary<HotkeyBar, HotkeyBarLayout> renderedLayouts = new Dictionary<HotkeyBar, HotkeyBarLayout>();

	private static bool hotbarLayoutPatched;

	private static readonly List<ItemDrop.ItemData> itemsToUse = new List<ItemDrop.ItemData>();

	private static Vector3 LeftTopPoint => Hud.instance ? new Vector3(0f - Hud.instance.m_rootObject.transform.position.x, Hud.instance.m_rootObject.transform.position.y, 0f) : new Vector3(-1280f, 720f, 0f);

	public static RectTransform InstantiateHotKeyBar(string barName)
	{
		RectTransform component = Hud.instance.m_rootObject.transform.Find("HotKeyBar").GetComponent<RectTransform>();
		RectTransform rectTransform = UnityEngine.Object.Instantiate(component, Hud.instance.m_rootObject.transform, worldPositionStays: true);
		rectTransform.name = barName;
		rectTransform.localPosition = Vector3.zero;
		rectTransform.SetSiblingIndex(component.GetSiblingIndex() + 1);
		return rectTransform;
	}

	public static void ResetBars()
	{
		elementsExtraData.Clear();
		refreshGates.Clear();
		renderedLayouts.Clear();
		_currentBarIndex = -1;
		bars = null;
	}

	public static void InvalidateRendering()
	{
		if (bars != null)
		{
			foreach (HotkeyBar bar in bars)
			{
				if (!bar)
				{
					continue;
				}
				foreach (HotkeyBar.ElementData element in bar.m_elements)
				{
					if (element != null)
					{
						element.m_stackText = -1;
					}
				}
			}
		}
		elementsExtraData.Clear();
		refreshGates.Clear();
	}

	public static bool IsBarToControl(HotkeyBar bar)
	{
		return (bool)bar && barNames.Contains(bar.name);
	}

	public static void UseCustomBarItem(HotkeyBar bar)
	{
	}

	private static ElementExtraData GetElementExtraData(HotkeyBar.ElementData elementData)
	{
		GameObject go = elementData.m_go;
		if (elementsExtraData.TryGetValue(go, out var value))
		{
			return value;
		}
		if (elementsExtraData.Count > 128)
		{
			(from entry in elementsExtraData
				where !entry.Key
				select entry.Key).ToList().ForEach(delegate(GameObject key)
			{
				elementsExtraData.Remove(key);
			});
		}
		Transform transform = go.transform.Find("binding");
		value = new ElementExtraData(transform.GetComponent<RectTransform>(), transform.GetComponent<TMP_Text>(), go.transform.Find("queued")?.GetComponent<Image>());
		elementsExtraData.Add(go, value);
		return value;
	}

	private static Slots.Slot[] GetSlotsForBar(string name)
	{
		return name switch
		{
			"ExtraSlotsQuickSlotsHotBar" => QuickSlotsHotBar.RegisteredSlots,
			"ExtraSlotsAmmoHotBar" => AmmoSlotsHotBar.RegisteredSlots,
			"ExtraSlotsFoodHotBar" => FoodSlotsHotBar.RegisteredSlots,
			_ => Array.Empty<Slots.Slot>(),
		};
	}

	private static bool ShouldShowEmptySlots(string name)
	{
		return name switch
		{
			"ExtraSlotsFoodHotBar" => SlotSettings.foodSlotsAlwaysShowEmpty.Value,
			"ExtraSlotsAmmoHotBar" => SlotSettings.ammoSlotsAlwaysShowEmpty.Value,
			"ExtraSlotsQuickSlotsHotBar" => SlotSettings.quickSlotsAlwaysShowEmpty.Value,
			_ => false,
		};
	}

	private static HotkeyBarLayout GetLayout(HotkeyBar bar)
	{
		if (!bar)
		{
			return null;
		}
		if (renderContexts.TryGetValue(bar, out var value) && value.Layout != null)
		{
			return value.Layout;
		}
		HotkeyBarLayout value2;
		return renderedLayouts.TryGetValue(bar, out value2) ? value2 : null;
	}

	private static int ResolveElementCount(int occupiedCount, HotkeyBar bar)
	{
		HotkeyBarRenderContext value;
		return ((bool)bar && renderContexts.TryGetValue(bar, out value) && value.Layout != null) ? Math.Max(occupiedCount, value.Layout.Width) : occupiedCount;
	}

	private static bool IsExtraSlotsHotBar(string name)
	{
		return name == "ExtraSlotsQuickSlotsHotBar" || name == "ExtraSlotsAmmoHotBar" || name == "ExtraSlotsFoodHotBar";
	}

	private static void CollectHotbarItems(Inventory inventory, List<ItemDrop.ItemData> items, HotkeyBar bar)
	{
		if (!bar || !IsExtraSlotsHotBar(bar.name))
		{
			inventory.GetBoundItems(items);
			return;
		}
		if (!renderContexts.TryGetValue(bar, out var value))
		{
			throw new InvalidOperationException("Missing render context for hotbar '" + bar.name + "'.");
		}
		value.CollectItems(inventory, items);
	}

	private static ItemDrop.ItemData GetItemForElement(HotkeyBar bar, int index)
	{
		if (IsExtraSlotsHotBar(bar.name))
		{
			Slots.Slot slot = GetLayout(bar)?.GetSlot(index);
			ItemDrop.ItemData itemData = ((slot != null && slot.CanUseFromBar) ? slot.Item : null);
			return (itemData != null && itemData.m_gridPos == slot.GridPosition && itemData.m_gridPos.x == index) ? itemData : null;
		}
		for (int i = 0; i < bar.m_items.Count; i++)
		{
			ItemDrop.ItemData itemData2 = bar.m_items[i];
			if (itemData2 != null && itemData2.m_gridPos.x == index && (bar.name != "HotKeyBar" || itemData2.m_gridPos.y == HotbarRows.CurrentRow))
			{
				return itemData2;
			}
		}
		return null;
	}

	public static bool TryGetElementForItem(HotkeyBar bar, ItemDrop.ItemData item, out HotkeyBar.ElementData element)
	{
		element = null;
		if (!bar || item == null || bar.m_elements == null || bar.m_items == null || (bar.name != "HotKeyBar" && !IsExtraSlotsHotBar(bar.name)))
		{
			return false;
		}
		int x = item.m_gridPos.x;
		if (x < 0 || x >= bar.m_elements.Count || GetItemForElement(bar, x) != item)
		{
			return false;
		}
		bool flag = false;
		for (int i = 0; i < bar.m_items.Count; i++)
		{
			if (bar.m_items[i] == item)
			{
				flag = true;
				break;
			}
		}
		if (!flag)
		{
			return false;
		}
		HotkeyBar.ElementData elementData = bar.m_elements[x];
		if (elementData == null || !elementData.m_go)
		{
			return false;
		}
		element = elementData;
		return true;
	}

	private static bool IsSelectableElement(HotkeyBar bar, int column)
	{
		if (!bar || column < 0 || column >= bar.m_elements.Count)
		{
			return false;
		}
		if (!IsExtraSlotsHotBar(bar.name))
		{
			return true;
		}
		HotkeyBarLayout layout = GetLayout(bar);
		HotkeyBar.ElementData elementData = bar.m_elements[column];
		return layout != null && layout.GetVisibleOrder(column) >= 0 && layout.GetSlot(column)?.CanUseFromBar == true
			&& elementData != null && elementData.m_go && elementData.m_go.activeSelf;
	}

	private static int GetBoundaryElement(HotkeyBar bar, bool first)
	{
		if (!bar || !bar.gameObject.activeInHierarchy || bar.m_elements == null || bar.m_elements.Count == 0)
		{
			return -1;
		}
		if (!IsExtraSlotsHotBar(bar.name))
		{
			return (!first) ? (bar.m_elements.Count - 1) : 0;
		}
		HotkeyBarLayout layout = GetLayout(bar);
		if (layout == null)
		{
			return -1;
		}
		for (int i = ((!first) ? (layout.VisibleCount - 1) : 0); i >= 0 && i < layout.VisibleCount; i += (first ? 1 : (-1)))
		{
			if (IsSelectableElement(bar, layout.VisibleColumns[i]))
			{
				return layout.VisibleColumns[i];
			}
		}
		return -1;
	}

	private static int GetAdjacentElement(HotkeyBar bar, int column, bool next)
	{
		if (!IsExtraSlotsHotBar(bar.name))
		{
			int num = column + (next ? 1 : (-1));
			return IsSelectableElement(bar, num) ? num : (-1);
		}
		HotkeyBarLayout layout = GetLayout(bar);
		int num2 = layout?.GetVisibleOrder(column) ?? (-1);
		if (num2 < 0)
		{
			return -1;
		}
		for (int i = num2 + (next ? 1 : (-1)); i >= 0 && i < layout.VisibleCount; i += (next ? 1 : (-1)))
		{
			if (IsSelectableElement(bar, layout.VisibleColumns[i]))
			{
				return layout.VisibleColumns[i];
			}
		}
		return -1;
	}

	private static void UpdateQueuedIndicators(HotkeyBar bar, Player player)
	{
		if (!bar || player == null || player.m_actionQueue.Count == 0)
		{
			return;
		}
		string name = bar.name;
		bool flag = name == "ExtraSlotsQuickSlotsHotBar" || name == "ExtraSlotsAmmoHotBar" || name == "ExtraSlotsFoodHotBar";
		for (int i = 0; i < bar.m_elements.Count; i++)
		{
			HotkeyBar.ElementData elementData = bar.m_elements[i];
			if (!(elementData?.m_go == null) && (!flag || IsSelectableElement(bar, i)))
			{
				QueuedEquipIndicator.UpdateHotbarElement(elementData, GetElementExtraData(elementData).QueuedImage, GetItemForElement(bar, i), player, flag);
			}
		}
	}

	private static List<HotkeyBar> GetHotKeyBarsToControl()
	{
		return Hud.instance ? (from bar in Hud.instance.m_rootObject.GetComponentsInChildren<HotkeyBar>().Where(IsBarToControl)
			orderby Vector3.Distance(bar.transform.localPosition, LeftTopPoint)
			select bar).ToList() : null;
	}

	private static bool UpdateCurrentHotkeyBar(bool joyHotbarLeft, bool joyHotbarRight, bool joyHotbarUse)
	{
		if (!IsHotkeyBarsActive())
		{
			return true;
		}
		if (_currentBarIndex < 0 || _currentBarIndex > bars.Count - 1)
		{
			return false;
		}
		HotkeyBar hotkeyBar = bars[_currentBarIndex];
		if (!IsSelectableElement(hotkeyBar, hotkeyBar.m_selected))
		{
			return false;
		}
		if (joyHotbarLeft || joyHotbarRight)
		{
			bool next = !joyHotbarLeft;
			int adjacentElement = GetAdjacentElement(hotkeyBar, hotkeyBar.m_selected, next);
			if (adjacentElement < 0)
			{
				ChangeActiveHotkeyBar(next);
			}
			else
			{
				hotkeyBar.m_selected = adjacentElement;
			}
		}
		else if (joyHotbarUse)
		{
			if (IsExtraSlotsHotBar(hotkeyBar.name))
			{
				ItemDrop.ItemData itemForElement = GetItemForElement(hotkeyBar, hotkeyBar.m_selected);
				if (itemForElement != null)
				{
					Player.m_localPlayer.UseItem(Slots.PlayerInventory, itemForElement, fromInventoryGui: false);
				}
			}
			else if (hotkeyBar.name == "HotKeyBar")
			{
				Player.m_localPlayer.UseHotbarItem(hotkeyBar.m_selected + 1);
			}
			else
			{
				UseCustomBarItem(hotkeyBar);
			}
		}
		return true;
	}

	private static void ChangeActiveHotkeyBar(bool next = true)
	{
		if (bars == null || bars.Count == 0)
		{
			_currentBarIndex = -1;
			return;
		}
		int num = ((_currentBarIndex >= 0 && _currentBarIndex < bars.Count) ? _currentBarIndex : (next ? (-1) : 0));
		for (int i = 1; i <= bars.Count; i++)
		{
			int num2 = (num + (next ? i : (-i)) + bars.Count) % bars.Count;
			int boundaryElement = GetBoundaryElement(bars[num2], next);
			if (boundaryElement >= 0)
			{
				_currentBarIndex = num2;
				bars[num2].m_selected = boundaryElement;
				return;
			}
		}
		_currentBarIndex = -1;
	}

	private static bool IsHotkeyBarsActive()
	{
		return !InventoryGui.IsVisible() && !Menu.IsVisible() && !GameCamera.InFreeFly() && !Minimap.IsOpen() && !Hud.IsPieceSelectionVisible() && !StoreGui.IsVisible() && !Console.IsVisible() && !Chat.instance.HasFocus() && !PlayerCustomizaton.IsBarberGuiVisible() && !Hud.InRadial();
	}

	internal static void UpdateItemUse()
	{
		if (!Slots.IsValidPlayer(Player.m_localPlayer)) return;
		bool dedicated = PreventSimilarHotkeys.IsAnyExtraSlotsHotkeyDown();
		if (!dedicated || !SlotSettings.useSingleHotbarItem.Value)
			AllInOne.QuickSlots.HandleInput();
		if (!dedicated) return;
		if (!SlotSettings.useSingleHotbarItem.Value)
		{
			List<ItemDrop.ItemData> list = GetItemsToUse();
			for (int i = 0; i < list.Count; i++)
			{
				Player.m_localPlayer.UseItem(Slots.PlayerInventory, list[i], fromInventoryGui: false);
			}
		}
		else
		{
			ItemDrop.ItemData itemToUse = GetItemToUse();
			if (itemToUse != null)
			{
				Player.m_localPlayer.UseItem(Slots.PlayerInventory, itemToUse, fromInventoryGui: false);
			}
		}
	}

	private static ItemDrop.ItemData GetItemToUse()
	{
		Slots.Slot slotWithShortcutDown = QuickSlotsHotBar.GetSlotWithShortcutDown();
		Slots.Slot slotWithShortcutDown2 = AmmoSlotsHotBar.GetSlotWithShortcutDown();
		Slots.Slot slotWithShortcutDown3 = FoodSlotsHotBar.GetSlotWithShortcutDown();
		if (slotWithShortcutDown != null && slotWithShortcutDown2 != null && slotWithShortcutDown3 != null)
		{
			int num = slotWithShortcutDown.GetShortcut().Modifiers.Count();
			int num2 = slotWithShortcutDown2.GetShortcut().Modifiers.Count();
			int num3 = slotWithShortcutDown3.GetShortcut().Modifiers.Count();
			if (num >= num2 && num >= num3)
			{
				return slotWithShortcutDown.Item;
			}
			if (num2 >= num && num2 >= num3)
			{
				return slotWithShortcutDown2.Item;
			}
			return slotWithShortcutDown3.Item;
		}
		if (slotWithShortcutDown != null && slotWithShortcutDown2 != null)
		{
			if (slotWithShortcutDown.GetShortcut().Modifiers.Count() >= slotWithShortcutDown2.GetShortcut().Modifiers.Count())
			{
				return slotWithShortcutDown.Item;
			}
			return slotWithShortcutDown2.Item;
		}
		if (slotWithShortcutDown != null && slotWithShortcutDown3 != null)
		{
			if (slotWithShortcutDown.GetShortcut().Modifiers.Count() >= slotWithShortcutDown3.GetShortcut().Modifiers.Count())
			{
				return slotWithShortcutDown.Item;
			}
			return slotWithShortcutDown3.Item;
		}
		if (slotWithShortcutDown2 != null && slotWithShortcutDown3 != null)
		{
			if (slotWithShortcutDown2.GetShortcut().Modifiers.Count() >= slotWithShortcutDown3.GetShortcut().Modifiers.Count())
			{
				return slotWithShortcutDown2.Item;
			}
			return slotWithShortcutDown3.Item;
		}
		if (slotWithShortcutDown != null)
		{
			return slotWithShortcutDown.Item;
		}
		if (slotWithShortcutDown2 != null)
		{
			return slotWithShortcutDown2.Item;
		}
		return slotWithShortcutDown3?.Item;
	}

	private static List<ItemDrop.ItemData> GetItemsToUse()
	{
		itemsToUse.Clear();
		IEnumerable<Slots.Slot> slotsWithShortcutDown = QuickSlotsHotBar.GetSlotsWithShortcutDown();
		if (slotsWithShortcutDown != null)
		{
			foreach (Slots.Slot item in slotsWithShortcutDown)
			{
				itemsToUse.Add(item.Item);
			}
		}
		IEnumerable<Slots.Slot> slotsWithShortcutDown2 = AmmoSlotsHotBar.GetSlotsWithShortcutDown();
		if (slotsWithShortcutDown2 != null)
		{
			foreach (Slots.Slot item2 in slotsWithShortcutDown2)
			{
				itemsToUse.Add(item2.Item);
			}
		}
		IEnumerable<Slots.Slot> slotsWithShortcutDown3 = FoodSlotsHotBar.GetSlotsWithShortcutDown();
		if (slotsWithShortcutDown3 != null)
		{
			foreach (Slots.Slot item3 in slotsWithShortcutDown3)
			{
				itemsToUse.Add(item3.Item);
			}
		}
		return itemsToUse;
	}

	private static bool GetJoyButtonDown(string name)
	{
		return !PlantEasilyCompat.DisableGamepadInput && ZInput.GetButtonDown(name) && !ZInput.GetButton("JoyAltKeys");
	}

	private static bool NoBarsToControl()
	{
		if (bars == null || bars.Count == 0)
		{
			return true;
		}
		if (bars.Count != 1)
		{
			return false;
		}
		HotkeyBar hotkeyBar = bars[0];
		return !hotkeyBar || hotkeyBar.name == "HotKeyBar";
	}

	private static bool AreBarsValid()
	{
		if (bars == null)
		{
			return false;
		}
		for (int i = 0; i < bars.Count; i++)
		{
			HotkeyBar hotkeyBar = bars[i];
			if (!hotkeyBar || hotkeyBar.m_elements == null || hotkeyBar.m_items == null)
			{
				return false;
			}
		}
		return true;
	}
}
