using SlotSettings = ExtraSlots.ExtraSlots;
using ExtraSlots;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AllInOne.InventoryFeatures;

public static class EquipmentPanel
{
	public class SidePanelDefaults
	{
		public bool active;

		public Vector2 anchoredPosition = Vector2.zero;

		public Vector2 anchorMin = Vector2.zero;

		public Vector2 anchorMax = Vector2.zero;
	}

	private static class SlotPositions
	{
		private static int Column(int i)
		{
			return i / 3;
		}

		private static int Row(int i)
		{
			return i % 3;
		}

		private static int LastEquipmentRow()
		{
			return Row(equipmentSlotsCount - 1);
		}

		internal static int LastEquipmentColumn()
		{
			return (equipmentSlotsCount == 0) ? (-1) : Column(equipmentSlotsCount - 1);
		}

		internal static Vector2 GetEquipmentTileOffset(int i)
		{
			int x = Column(i) * 4 + ((SlotSettings.equipmentSlotsAlignment.Value == SlotSettings.SlotsAlignment.VerticalTopHorizontalMiddle && Row(i) > LastEquipmentRow()) ? 1 : 0) * 2 + Math.Max(quickSlotsCount - 1 - LastEquipmentColumn(), 0) * 2;
			int y = Row(i) * 4 + Math.Max((SlotSettings.equipmentSlotsAlignment.Value == SlotSettings.SlotsAlignment.VerticalMiddleHorizontalLeft && Column(i) == LastEquipmentColumn()) ? (2 - LastEquipmentRow()) : 0, 0) * 2;
			return GetSlotPosition(x, y);
		}

		internal static Vector2 GetQuickSlotTileOffset(int i)
		{
			int x = i * 4 + Math.Max(SlotSettings.quickSlotsAlignmentCenter.Value ? (LastEquipmentColumn() + 1 - quickSlotsCount) : 0, 0);
			int y = EquipmentHeight * 4 + 1;
			return GetSlotPosition(x, y);
		}

		internal static Vector2 GetFoodSlotTileOffset(int i)
		{
			int x = Math.Max(LastEquipmentColumn() + 1, quickSlotsCount) * 4 + 1;
			int y = i * 4;
			return GetSlotPosition(x, y);
		}

		internal static Vector2 GetAmmoSlotTileOffset(int i)
		{
			int x = Math.Max(LastEquipmentColumn() + 1, quickSlotsCount) * 4 + 1 + (Slots.IsFoodSlotAvailable() ? 4 : 0);
			int y = i * 4;
			return GetSlotPosition(x, y);
		}

		internal static Vector2 GetMiscSlotTileOffset(int i)
		{
			int x = Math.Max(LastEquipmentColumn() + 1, quickSlotsCount) * 4 + i * 4 + 1;
			int y = EquipmentHeight * 4 + 1;
			return GetSlotPosition(x, y);
		}

		private static Vector2 GetSlotPosition(int x, int y)
		{
			return PanelPosition + new Vector2((float)x * 70f / 4f, (float)(-y) * 70f / 4f);
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "Show")]
	private static class InventoryGui_Show_UpdatePanel
	{
		private static void Postfix()
		{
			if (!(Player.m_localPlayer == null))
			{
				BagScroll.Top();
				UpdatePanel();
			}
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "OnDestroy")]
	private static class InventoryGui_OnDestroy_ClearObjects
	{
		private static void Postfix()
		{
			ClearPanel();
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "Update")]
	private static class InventoryGui_Update_UpdateEquipmentPanel
	{
		private static void Postfix()
		{
			if ((bool)Player.m_localPlayer && InventoryGui.IsVisible())
			{
				UpdateEquipmentBackground();
			}
		}
	}

	[HarmonyPatch(typeof(InventoryGrid), "UpdateGui")]
	internal static class InventoryGrid_UpdateGui_UpdateSlotsOnDirty
	{
		// Vanilla resizes the root to include all equipment and scrolled rows
		// every frame. Let UpdateInventorySlots set the visible height once.
		private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions) =>
			instructions.MethodReplacer(typeof(RectTransform).GetMethod(nameof(RectTransform.SetSizeWithCurrentAnchors)),
				typeof(InventoryGrid_UpdateGui_UpdateSlotsOnDirty).GetMethod(nameof(SizeGrid), BindingFlags.NonPublic | BindingFlags.Static));

		private static void SizeGrid(RectTransform root, RectTransform.Axis axis, float size)
		{
			var gui = InventoryGui.instance;
			if (axis == RectTransform.Axis.Vertical && gui && gui.m_playerGrid && root == gui.m_playerGrid.m_gridRoot) return;
			root.SetSizeWithCurrentAnchors(axis, size);
		}

		private static void Prefix(InventoryGrid __instance, out int __state) =>
			__state = __instance.m_elements?.Count ?? 0;

		[HarmonyPriority(Priority.Last)]
		private static void Postfix(InventoryGrid __instance, int __state, Player player)
		{
			if (__instance.m_inventory == null || __instance.m_elements == null) return;
			if (InventoryGui.instance && __instance == InventoryGui.instance.m_playerGrid)
			{
				if (__state != __instance.m_elements.Count) MarkDirty();
				UpdateInventorySlots();
			}
			AllInOne.SlotHighlight.Apply(__instance, player);
			AllInOne.SlotStyles.ApplyGrid(__instance);
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "SetupDragItem")]
	private static class InventoryGui_SetupDragItem_UpdateSlotsOnItemDrag
	{
		private static void Prefix(InventoryGui __instance, ref bool __state)
		{
			__state = __instance.m_dragGo;
		}

		private static void Postfix(InventoryGui __instance, bool __state)
		{
			MarkDirty();
			if (!__instance.m_dragGo && __state)
			{
				UpdateSidePanels();
			}
		}
	}

	[HarmonyPatch(typeof(InventoryGrid), "UpdateGamepad")]
	public static class InventoryGrid_UpdateGamepad_GamepadSupport
	{
		public static Vector2i FindEquipmentSlot(int row = -1, Slots.Slot slotRow = null, int col = -1, Slots.Slot slotCol = null, bool right = false, Slots.Slot before = null, Slots.Slot after = null)
		{
			Slots.Slot[] equipmentSlots = Slots.GetEquipmentSlots();
			if (row == -1 && slotRow != null)
			{
				row = Array.IndexOf(equipmentSlots, slotRow) % 3;
			}
			if (col == -1 && slotCol != null)
			{
				col = Array.IndexOf(equipmentSlots, slotCol) / 3;
			}
			int num = ((before == null) ? (-1) : Array.IndexOf(equipmentSlots, before));
			int num2 = ((after == null) ? (-1) : Array.IndexOf(equipmentSlots, after));
			int num3 = (right ? equipmentSlots.Length : (-1));
			while (true)
			{
				num3 = ((!right) ? (num3 + 1) : (num3 - 1));
				if (num3 < 0 || num3 == equipmentSlots.Length)
				{
					break;
				}
				if ((num <= -1 || num3 < num) && (num2 <= -1 || num3 > num2))
				{
					if (row == -1 && col == -1)
					{
						return equipmentSlots[num3].GridPosition;
					}
					if ((row != -1 && row == num3 % 3) || (col != -1 && col == num3 / 3))
					{
						return equipmentSlots[num3].GridPosition;
					}
				}
			}
			return Slots.emptyPosition;
		}

		private static Vector2i BottomNeighbor(Slots.Slot current, bool right)
		{
			var next = Slots.emptyPosition;
			float best = float.PositiveInfinity;
			foreach (var other in Slots.slots)
			{
				if (!(other.IsQuickSlot || other.IsMiscSlot || other.IsCoinSlot) || !other.IsActive) continue;
				float distance = (other.Position.x - current.Position.x) * (right ? 1 : -1);
				if (distance <= 0 || distance >= best) continue;
				next = other.GridPosition;
				best = distance;
			}
			if (next != Slots.emptyPosition) return next;
			return right ? current.GridPosition : new Vector2i(Slots.InventoryWidth - 1, Math.Min(3, Slots.InventoryHeightPlayer - 1));
		}

		[HarmonyPrefix]
		private static bool AllInOne_NavigateSlots(InventoryGrid __instance)
		{
			if (__instance != InventoryGui.instance.m_playerGrid || !__instance.m_uiGroup.IsActive || Console.IsVisible() || ZInput.IsTouchActive() || !ZInput.IsExclusiveGamepadActive())
			{
				return true;
			}
			Slots.Slot slot = Slots.GetSlotInGrid(__instance.m_selected);
			if (slot != null && !slot.IsActive)
			{
				__instance.m_selected = new Vector2i(Mathf.Clamp(__instance.m_selected.x, 0, Slots.InventoryWidth - 1), Slots.InventoryHeightPlayer - 1);
				slot = null;
			}
			if (ZInput.GetButtonDown("JoyDPadLeft") || ZInput.GetButtonDown("JoyLStickLeft"))
			{
				SlotSettings.LogDebug($"From {__instance.m_selected} {slot} left");
				if (slot != null)
				{
					if (slot.IsAmmoSlot)
					{
						__instance.m_selected.x += 3;
						Slots.Slot slotInGrid = Slots.GetSlotInGrid(__instance.m_selected);
						if (slotInGrid == null || !slotInGrid.IsActive)
						{
							int num = __instance.m_selected.x % 3;
							__instance.m_selected = FindEquipmentSlot(num, null, -1, null, right: true);
							if (__instance.m_selected == Slots.emptyPosition)
							{
								__instance.m_selected = new Vector2i(Slots.InventoryWidth - 1, num);
							}
						}
					}
					else if (slot.IsFoodSlot)
					{
						int num2 = __instance.m_selected.x % 3;
						__instance.m_selected = FindEquipmentSlot(num2, null, -1, null, right: true);
						if (__instance.m_selected == Slots.emptyPosition)
						{
							__instance.m_selected = new Vector2i(Slots.InventoryWidth - 1, num2);
						}
					}
					else if (slot.IsQuickSlot || slot.IsMiscSlot || slot.IsCoinSlot)
					{
						__instance.m_selected = BottomNeighbor(slot, false);
					}
					else
					{
						__instance.m_selected = FindEquipmentSlot(-1, slot, -1, null, right: true, slot);
						if (__instance.m_selected.x < 0)
						{
							__instance.m_selected = new Vector2i(Slots.InventoryWidth - 1, Array.IndexOf(Slots.GetEquipmentSlots(), slot) % 3);
						}
					}
					return false;
				}
			}
			if (ZInput.GetButtonDown("JoyDPadRight") || ZInput.GetButtonDown("JoyLStickRight"))
			{
				SlotSettings.LogDebug($"From {__instance.m_selected} {slot} right");
				if (slot != null)
				{
					if (slot.IsFoodSlot)
					{
						Slots.Slot slotInGrid3 = Slots.GetSlotInGrid(new Vector2i(__instance.m_selected.x - 3, __instance.m_selected.y));
						if (slotInGrid3 != null && slotInGrid3.IsActive)
						{
							__instance.m_selected = slotInGrid3.GridPosition;
						}
					}
					else
					{
						if (slot.IsAmmoSlot)
						{
							return false;
						}
						if (slot.IsQuickSlot || slot.IsMiscSlot || slot.IsCoinSlot)
						{
							__instance.m_selected = BottomNeighbor(slot, true);
						}
						else
						{
							__instance.m_selected = FindEquipmentSlot(-1, slot, -1, null, right: false, null, slot);
							if (__instance.m_selected.x < 0)
							{
								Slots.Slot[] array = (from slot5 in Slots.GetFoodSlots()
									where slot5.IsActive
									select slot5).ToArray();
								if (array.Length == 3)
								{
									__instance.m_selected = array[Array.IndexOf(Slots.GetEquipmentSlots(), slot) % 3].GridPosition;
									return false;
								}
								Slots.Slot[] array2 = (from slot5 in Slots.GetAmmoSlots()
									where slot5.IsActive
									select slot5).ToArray();
								if (array2.Length == 3)
								{
									__instance.m_selected = array2[Array.IndexOf(Slots.GetEquipmentSlots(), slot) % 3].GridPosition;
									return false;
								}
							}
							if (__instance.m_selected.x < 0)
							{
								__instance.m_selected = slot.GridPosition;
							}
						}
					}
					return false;
				}
				if (__instance.m_selected.x >= Slots.InventoryWidth - 1)
				{
					Slots.Slot slot2 = Slots.GetQuickSlots().FirstOrDefault((Slots.Slot slot5) => slot5.IsActive)
						?? (Slots.CoinSlot.IsActive ? Slots.CoinSlot : null);
					if (__instance.m_selected.y > 2 && slot2 != null)
					{
						__instance.m_selected = slot2.GridPosition;
						return false;
					}
					int num3 = Math.Min(__instance.m_selected.y, 2);
					Vector2i vector2i = FindEquipmentSlot(Math.Min(num3, equipmentSlotsCount - 1));
					if (vector2i != Slots.emptyPosition)
					{
						__instance.m_selected = vector2i;
					}
					else if (Slots.IsFoodSlotAvailable())
					{
						__instance.m_selected = Slots.GetFoodSlots()[num3].GridPosition;
					}
					else if (Slots.IsAmmoSlotAvailable())
					{
						__instance.m_selected = Slots.GetAmmoSlots()[num3].GridPosition;
					}
					else if (slot2 != null)
					{
						__instance.m_selected = slot2.GridPosition;
					}
					return false;
				}
			}
			if (ZInput.GetButtonDown("JoyDPadUp") || ZInput.GetButtonDown("JoyLStickUp"))
			{
				SlotSettings.LogDebug($"From {__instance.m_selected} {slot} up");
				if (slot != null)
				{
					if (slot.IsFoodSlot)
					{
						__instance.m_selected.x--;
						if (__instance.m_selected.x < 3)
						{
							__instance.m_selected = slot.GridPosition;
						}
					}
					else if (slot.IsAmmoSlot)
					{
						__instance.m_selected.x--;
						if (__instance.m_selected.x < 0)
						{
							__instance.m_selected = slot.GridPosition;
						}
					}
					else if (slot.IsCoinSlot)
					{
						var above = Slots.GetAmmoSlots().LastOrDefault(s => s.IsActive)
							?? Slots.GetFoodSlots().LastOrDefault(s => s.IsActive)
							?? Slots.GetEquipmentSlots().LastOrDefault();
						if (above != null) __instance.m_selected = above.GridPosition;
					}
					else if (slot.IsMiscSlot)
					{
						if (slot.Index == 6)
						{
							Slots.Slot slot3 = Slots.GetFoodSlots().Last();
							__instance.m_selected = ((slot3 != null && slot3.IsActive) ? slot3 : Slots.GetAmmoSlots().Last()).GridPosition;
						}
						else if (slot.Index == 7)
						{
							__instance.m_selected = Slots.GetAmmoSlots().Last().GridPosition;
						}
						Slots.Slot slotInGrid6 = Slots.GetSlotInGrid(__instance.m_selected);
						if (slotInGrid6 == null || !slotInGrid6.IsActive)
						{
							__instance.m_selected = slot.GridPosition;
						}
					}
					else if (slot.IsQuickSlot)
					{
						__instance.m_selected = FindEquipmentSlot(-1, null, Math.Min(__instance.m_selected.x, equipmentSlotsCount / 3), null, right: true);
						if (__instance.m_selected.x < 0)
						{
							__instance.m_selected = FindEquipmentSlot(-1, null, -1, null, right: true);
						}
						if (__instance.m_selected.x < 0)
						{
							__instance.m_selected = slot.GridPosition;
						}
					}
					else
					{
						__instance.m_selected = FindEquipmentSlot(-1, null, Array.IndexOf(Slots.GetEquipmentSlots(), slot) / 3, null, right: true, slot);
						if (__instance.m_selected.x < 0)
						{
							__instance.m_selected = slot.GridPosition;
						}
					}
					return false;
				}
			}
			if (ZInput.GetButtonDown("JoyDPadDown") || ZInput.GetButtonDown("JoyLStickDown"))
			{
				SlotSettings.LogDebug($"From {__instance.m_selected} {slot} down");
				if (slot != null)
				{
					if (slot.IsQuickSlot || slot.IsMiscSlot || slot.IsCoinSlot)
					{
						if (!__instance.jumpToNextContainer)
						{
							return false;
						}
						__instance.OnMoveToLowerInventoryGrid?.Invoke(__instance.m_selected);
						return false;
					}
					if (slot.IsAmmoSlot)
					{
						__instance.m_selected.x++;
						if (__instance.m_selected.x > 2)
						{
							Slots.Slot slot4 = Slots.GetMiscSlots()[1];
							__instance.m_selected = ((slot4 != null && slot4.IsActive) ? slot4 : Slots.GetMiscSlots()[0]).GridPosition;
						}
					}
					else if (slot.IsFoodSlot)
					{
						__instance.m_selected.x++;
						if (__instance.m_selected.x > 5)
						{
							__instance.m_selected = Slots.GetMiscSlots()[0].GridPosition;
						}
					}
					else if (slot.IsEquipmentSlot)
					{
						int num4 = Array.IndexOf(Slots.GetEquipmentSlots(), slot) / 3;
						__instance.m_selected = FindEquipmentSlot(-1, null, num4, null, right: false, null, slot);
						if (__instance.m_selected.x < 0)
						{
							__instance.m_selected = Slots.GetQuickSlots().ElementAtOrDefault(num4)?.GridPosition ?? Slots.emptyPosition;
						}
					}
					Slots.Slot slotInGrid7 = Slots.GetSlotInGrid(__instance.m_selected);
					if (slotInGrid7 == null || !slotInGrid7.IsActive)
					{
						if (Slots.CoinSlot.IsActive)
						{
							__instance.m_selected = Slots.CoinSlot.GridPosition;
							return false;
						}
						if (!__instance.jumpToNextContainer)
						{
							return false;
						}
						__instance.OnMoveToLowerInventoryGrid?.Invoke(__instance.m_selected);
					}
					return false;
				}
				if (__instance.m_selected.y >= Slots.InventoryHeightPlayer - 1)
				{
					__instance.OnMoveToLowerInventoryGrid?.Invoke(__instance.m_selected);
					return false;
				}
			}
			return true;
		}

		private static void Postfix(InventoryGrid __instance, bool __runOriginal)
		{
			if (!__runOriginal)
			{
				SlotSettings.LogDebug($"Selected {__instance.m_selected}");
			}
		}
	}

	[HarmonyPatch(typeof(InventoryGrid), "SetGamepadSelection")]
	public static class InventoryGrid_SetSelection_GamepadSupport
	{
		private static void Prefix(InventoryGrid __instance, ref Vector2i pos)
		{
			if ((bool)InventoryGui.instance && !(__instance != InventoryGui.instance.m_playerGrid))
			{
				Slots.Slot slotInGrid = Slots.GetSlotInGrid(pos);
				if (slotInGrid == null || slotInGrid.IsEmptySlot || !slotInGrid.IsActive)
				{
					pos.x = Mathf.Clamp(pos.x, 0, Slots.InventoryWidth - 1);
					pos.y = Mathf.Clamp(pos.y, 0, Slots.InventoryHeightPlayer - 1);
				}
			}
		}
	}

	[HarmonyPatch(typeof(RectTransformUtility), "RectangleContainsScreenPoint", new Type[]
	{
		typeof(RectTransform),
		typeof(Vector2)
	})]
	public static class RectTransformUtility_RectangleContainsScreenPoint_BackpacksCompat
	{
		private static void Postfix(RectTransform rect, Vector2 screenPoint, ref bool __result)
		{
			if (!InventoryGui.instance || rect != InventoryGui.instance.m_playerGrid.m_gridRoot)
			{
				return;
			}
			for (int i = 0; i < Math.Min(Slots.slots.Length, InventoryGui.instance.m_playerGrid.m_elements.Count - Slots.InventorySizePlayer); i++)
			{
				InventoryElement inventoryElement = InventoryGui.instance.m_playerGrid.m_elements[Slots.InventorySizePlayer + i];
				if ((bool)inventoryElement && inventoryElement.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(inventoryElement.GetElementRectTransform(), screenPoint))
				{
					__result = true;
					break;
				}
			}
		}
	}

	private const string BackgroundName = "ExtraSlotsEquipmentPanel";

	private const float tileSpace = 6f;

	private const float tileSize = 70f;

	private const float interslotSpaceInTiles = 0.25f;

	private const float inventoryPanelOffset = 100f;

	private static int equipmentSlotsCount = 0;

	internal static int quickSlotsCount = 0;

	private static Vector2? draggedPanelOffset;

	private static readonly Vector3[] dragRectCorners = new Vector3[4];

	public static RectTransform inventoryDarken = null;

	public static RectTransform inventoryBackground = null;

	public static Image inventoryBackgroundImage = null;

	public static RectTransform equipmentBackground = null;

	public static Image equipmentBackgroundImage = null;

	public static RectTransform selectedFrame = null;

	public static RectTransform inventorySelectedFrame = null;

	private static bool isDirty = true;

	private static int updateSidePanelsInFrames;

	private static int updateSidePanelsPreviousExtraRows = -10;

	private static Color normalColor = Color.clear;

	private static Color highlightedColor = Color.clear;

	private static Color normalColorUnfit = Color.clear;

	private static Color highlightedColorUnfit = Color.clear;

	private static bool[] blockedBagCells = Array.Empty<bool>();

	private static readonly Dictionary<Image, Image> hints = new();
	private static InventoryElement firstCell;

	private static Vector2 originalTooltipPosition = Vector2.zero;

	internal static Sprite ammoSlot;

	internal static Sprite miscSlot;

	private static Sprite coinIcon;

	internal static Sprite quickSlot;

	internal static Sprite lightenedSlot;

	internal static Sprite background;

	private static readonly Dictionary<string, SidePanelDefaults> defaultPositionsSidePanels = new Dictionary<string, SidePanelDefaults>();

	private static float InventoryPanelWidth => InventoryGui.instance ? InventoryGui.instance.m_player.rect.width : 0f;

	private static float PanelWidth => ((float)Math.Max(quickSlotsCount, SlotPositions.LastEquipmentColumn() + 1) + FoodAmmoSlotsWidthInTiles) * 70f + 3f;

	private static float PanelHeight => (((quickSlotsCount > 0 || Slots.CoinSlot.IsActive) ? 1.25f : 0f) + EquipmentHeight) * 70f + 3f;

	private static Vector2 CurrentPanelOffset => draggedPanelOffset ?? SlotSettings.equipmentPanelOffset.Value;

	private static Vector2 PanelOffset => new Vector2(CurrentPanelOffset.x, 0f - CurrentPanelOffset.y);

	private static Vector2 PanelPosition => GetPanelPosition(CurrentPanelOffset);

	private static int MiscCount => Slots.IsSecondMiscSlotAvailable() ? 2 : Slots.IsFirstMiscSlotAvailable() ? 1 : 0;

	private static float FoodAmmoSlotsWidthInTiles
	{
		get
		{
			int top = (Slots.IsFoodSlotAvailable() ? 1 : 0) + (Slots.IsAmmoSlotAvailable() ? 1 : 0);
			int bottom = MiscCount + (Slots.CoinSlot.IsActive ? 1 : 0);
			return top + bottom == 0 ? 0f : Math.Max(top, bottom) + .25f;
		}
	}

	private static int EquipmentHeight => (equipmentSlotsCount > 3 || Slots.IsFoodSlotAvailable() || Slots.IsAmmoSlotAvailable()) ? 3 : equipmentSlotsCount;

	private static bool CanDragPanel => UIDragging.CanDrag(SlotSettings.panelsDraggable.Value, SlotSettings.panelsDragKey.Value);

	private static bool HasVisibleSlots => equipmentSlotsCount > 0 || quickSlotsCount > 0 || Slots.IsFoodSlotAvailable() || Slots.IsAmmoSlotAvailable() || Slots.CoinSlot.IsActive;

	private static RectTransform SelectedFrameArmor => InventoryGui.instance.m_player.Find("selected_frame/selected (2)") as RectTransform;

	private static RectTransform SelectedFrameWeight => InventoryGui.instance.m_player.Find("selected_frame/selected (3)") as RectTransform;

	private static Vector2 GetPanelPosition(Vector2 offset)
	{
		return new Vector2(InventoryPanelWidth + 100f + offset.x, 0f - offset.y);
	}

	private static Vector2 SnapPanelOffset(Vector2 offset)
	{
		if (!SlotSettings.equipmentPanelSticky.Value || SlotSettings.equipmentPanelStickyDistance.Value <= 0f)
		{
			return offset;
		}
		float value = SlotSettings.equipmentPanelStickyDistance.Value;
		bool flag = Mathf.Abs(offset.x) <= value;
		bool flag2 = Mathf.Abs(offset.y) <= value;
		if (flag)
		{
			offset.x = 0f;
		}
		if (flag2)
		{
			offset.y = 0f;
		}
		if (!InventoryGui.instance || !InventoryGui.instance.m_player)
		{
			return offset;
		}
		Rect predictedPanelRect = GetPredictedPanelRect(offset);
		RectTransform[] array = new RectTransform[5]
		{
			inventoryBackground,
			InventoryGui.instance.m_player,
			InventoryGui.instance.m_crafting,
			InventoryGui.instance.m_info,
			InventoryGui.instance.m_container
		};
		float bestDelta = 0f;
		float bestDistance = value + 1f;
		RectTransform[] array2 = array;
		foreach (RectTransform target in array2)
		{
			if (TryGetRectInPlayerSpace(target, out var rect) && RangesOverlap(predictedPanelRect.yMin, predictedPanelRect.yMax, rect.yMin, rect.yMax))
			{
				ConsiderSnap(rect.xMin - predictedPanelRect.xMax, ref bestDelta, ref bestDistance, value);
				ConsiderSnap(rect.xMax - predictedPanelRect.xMin, ref bestDelta, ref bestDistance, value);
			}
		}
		if (!flag && bestDistance <= value)
		{
			offset.x += bestDelta;
			predictedPanelRect.x += bestDelta;
		}
		float bestDelta2 = 0f;
		float bestDistance2 = value + 1f;
		RectTransform[] array3 = array;
		foreach (RectTransform target2 in array3)
		{
			if (TryGetRectInPlayerSpace(target2, out var rect2) && RangesOverlap(predictedPanelRect.xMin, predictedPanelRect.xMax, rect2.xMin, rect2.xMax))
			{
				ConsiderSnap(rect2.yMin - predictedPanelRect.yMax, ref bestDelta2, ref bestDistance2, value);
				ConsiderSnap(rect2.yMax - predictedPanelRect.yMin, ref bestDelta2, ref bestDistance2, value);
			}
		}
		if (!flag2 && bestDistance2 <= value)
		{
			offset.y -= bestDelta2;
		}
		return offset;
	}

	private static Rect GetPredictedPanelRect(Vector2 offset)
	{
		Vector2 panelPosition = GetPanelPosition(offset);
		return new Rect(panelPosition.x, panelPosition.y - PanelHeight, PanelWidth, PanelHeight);
	}

	private static bool TryGetRectInPlayerSpace(RectTransform target, out Rect rect)
	{
		rect = default(Rect);
		RectTransform rectTransform = InventoryGui.instance?.m_player;
		if (!target || !rectTransform || target == equipmentBackground || !target.gameObject.activeInHierarchy)
		{
			return false;
		}
		target.GetWorldCorners(dragRectCorners);
		Vector3 vector = rectTransform.InverseTransformPoint(dragRectCorners[0]);
		float num = vector.x;
		float num2 = vector.x;
		float num3 = vector.y;
		float num4 = vector.y;
		for (int i = 1; i < dragRectCorners.Length; i++)
		{
			vector = rectTransform.InverseTransformPoint(dragRectCorners[i]);
			num = Mathf.Min(num, vector.x);
			num2 = Mathf.Max(num2, vector.x);
			num3 = Mathf.Min(num3, vector.y);
			num4 = Mathf.Max(num4, vector.y);
		}
		rect = Rect.MinMaxRect(num, num3, num2, num4);
		return rect.width > 0f && rect.height > 0f;
	}

	private static bool RangesOverlap(float minA, float maxA, float minB, float maxB)
	{
		return maxA >= minB && maxB >= minA;
	}

	private static void ConsiderSnap(float delta, ref float bestDelta, ref float bestDistance, float maxDistance)
	{
		float num = Mathf.Abs(delta);
		if (num <= maxDistance && num < bestDistance)
		{
			bestDelta = delta;
			bestDistance = num;
		}
	}

	private static void PreviewPanelOffset(Vector2 offset)
	{
		draggedPanelOffset = offset;
		UpdateBackground();
		SetSlotsPositions();
		MarkDirty();
	}

	private static void CommitPanelOffset(Vector2 offset)
	{
		draggedPanelOffset = null;
		SlotSettings.equipmentPanelOffset.Value = offset;
	}

	private static void ConfigurePanelDragHandle(GameObject handle)
	{
		UIDragging.Configure(handle, () => CanDragPanel, () => SlotSettings.equipmentPanelOffset.Value, PreviewPanelOffset, CommitPanelOffset, (Vector2 delta) => new Vector2(delta.x, 0f - delta.y), SnapPanelOffset);
	}

	public static void MarkDirty()
	{
		isDirty = true;
	}

	public static void UpdateSidePanels()
	{
		updateSidePanelsInFrames = 3;
	}

	internal static void UpdateSlotsCount()
	{
		equipmentSlotsCount = Slots.GetEquipmentSlotsCount();
		quickSlotsCount = Slots.GetQuickSlotsCount();
	}

	internal static void ReorderVanillaSlots()
	{
		using (PlayerInventoryOperations.Batch(Slots.PlayerInventory))
		{
			List<string> list = Slots.VanillaOrder.Split(',').ToList();
			List<string> list2 = (from s in SlotSettings.vanillaSlotsOrder.Value.Split(',')
				select s.Trim() into s
				where Slots.Slot.IsVanillaSlotID(s)
				select s).Distinct().ToList();
			foreach (string item in list)
			{
				if (!list2.Contains(item))
				{
					list2.Add(item);
				}
			}
			List<Slots.Slot> list3 = Slots.slots.Where((Slots.Slot s) => s?.IsVanillaEquipment() ?? false).ToList();
			list3.Do(delegate(Slots.Slot slot2)
			{
				slot2.CacheItem();
			});
			List<Slots.Slot> list4 = new List<Slots.Slot>();
			foreach (string id in list2)
			{
				Slots.Slot slot = list3.FirstOrDefault((Slots.Slot s) => s.ID == id);
				if (slot != null)
				{
					list4.Add(slot);
				}
			}
			list4.AddRange(list3.Except(list4));
			int num = 0;
			for (int num2 = 0; num2 < Slots.slots.Length; num2++)
			{
				if (Slots.slots[num2] != null && Slots.slots[num2].IsVanillaEquipment())
				{
					Slots.slots[num2] = list4[num++];
				}
			}
			for (int num3 = 0; num3 < Slots.slots.Length; num3++)
			{
				if (Slots.slots[num3] != null && Slots.slots[num3].IsVanillaEquipment())
				{
					Slots.slots[num3].SetSlotIndex(num3);
					Slots.slots[num3].UpdateGridPosition();
				}
			}
			Slots.ClearCachedItems();
			SetSlotsPositions();
			PlayerInventoryOperations.MarkChanged(Slots.PlayerInventory);
			if (SlotSettings.vanillaSlotsOrder.Value != Slots.VanillaOrder)
			{
				SlotSettings.LogInfo("Vanilla slots reordered: " + list2.Join());
			}
		}
	}

	internal static void UpdatePanel()
	{
		UpdateSlotsCount();
		UpdateBackground();
		SetSlotsPositions();
		MarkDirty();
		UpdateSidePanels();
	}

	internal static void UpdateInventorySlots()
	{
		var grid = InventoryGui.instance.m_playerGrid;
		var layout = new BagRows(Slots.InventoryHeightPlayer);
		float height = Math.Min(layout.Count, BagRows.Full) * grid.m_elementSpace;
		if (!Mathf.Approximately(grid.m_gridRoot.rect.height, height))
			grid.m_gridRoot.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
		BagScroll.Update(InventoryGui.instance, layout);
		if (grid.m_elements.Count == 0) return;
		if (firstCell != grid.m_elements[0])
		{
			firstCell = grid.m_elements[0];
			hints.Clear();
			MarkDirty();
		}
		var focused = grid.m_uiGroup.IsActive && (ZInput.IsExclusiveGamepadActive() || ZInput.IsTouchActive())
			? grid.GetElement(grid.m_selected.x, grid.m_selected.y, grid.m_width)
			: grid.GetHoveredElement();
		int inventorySizePlayer = layout.Count * grid.m_width;
		for (int i = 0; i < Math.Min(Slots.slots.Length, InventoryGui.instance.m_playerGrid.m_elements.Count - inventorySizePlayer); i++)
		{
			var cell = grid.m_elements[inventorySizePlayer + i];
			SetSlotBackgroundImage(cell, Slots.slots[i], focused == cell);
		}
		for (int row = 0; row < layout.Count; row++)
		{
			if (!BagScroll.Visible(row)) continue;
			bool lightened = LightenedSlots.IsRowAffected(row);
			int end = Math.Min((row + 1) * grid.m_width, grid.m_elements.Count);
			for (int j = row * grid.m_width; j < end; j++)
				SetInventorySlotBackgroundImage(grid.m_elements[j], lightened, focused == grid.m_elements[j]);
		}
		if (isDirty && Slots.PlayerInventory != null && (bool)InventoryGui.instance.m_playerGrid)
		{
			var gui = InventoryGui.instance;
			var source = gui.m_dragInventory == Slots.PlayerInventory ? Slots.GetItemSlot(gui.m_dragItem) : null;
			bool fromGear = source is { IsEquipmentSlot: true };
			if (fromGear)
			{
				if (blockedBagCells.Length != inventorySizePlayer) blockedBagCells = new bool[inventorySizePlayer];
				EquipmentDrop.MarkBlockedBagCells(source, Slots.PlayerInventory.GetAllItems(), grid.m_width, blockedBagCells);
			}
			for (int k = 0; k < Math.Min(grid.m_elements.Count, inventorySizePlayer); k++)
			{
				SetSlotColor(grid.m_elements[k]?.m_button, fromGear && blockedBagCells[k]);
			}
			bool restrictExtraSlots = fromGear && Slots.CurrentPlayer.IsItemEquiped(gui.m_dragItem);
			for (int l = 0; l < Math.Min(Slots.slots.Length, InventoryGui.instance.m_playerGrid.m_elements.Count - inventorySizePlayer); l++)
			{
				SetSlotElement(grid.m_elements[inventorySizePlayer + l], Slots.slots[l], restrictExtraSlots);
			}
			for (int m = inventorySizePlayer + Slots.slots.Length; m < InventoryGui.instance.m_playerGrid.m_elements.Count; m++)
			{
				InventoryGui.instance.m_playerGrid.m_elements[m]?.gameObject?.SetActive(value: false);
			}
			if (originalTooltipPosition == Vector2.zero)
			{
				originalTooltipPosition = InventoryGui.instance.m_playerGrid.m_tooltipAnchor.anchoredPosition;
			}
			if (!HasVisibleSlots)
			{
				InventoryGui.instance.m_playerGrid.m_tooltipAnchor.anchoredPosition = originalTooltipPosition;
			}
			else if (SlotSettings.equipmentPanelTooltipOffset.Value == Vector2.zero)
			{
				InventoryGui.instance.m_playerGrid.m_tooltipAnchor.anchoredPosition = originalTooltipPosition - new Vector2(0f, PanelHeight + 21f);
			}
			else
			{
				InventoryGui.instance.m_playerGrid.m_tooltipAnchor.anchoredPosition = originalTooltipPosition + new Vector2(SlotSettings.equipmentPanelTooltipOffset.Value.x, 0f - SlotSettings.equipmentPanelTooltipOffset.Value.y);
			}
			isDirty = false;
		}
	}

	public static void UpdateBackground()
	{
		if ((bool)equipmentBackground)
		{
			bool hasVisibleSlots = HasVisibleSlots;
			equipmentBackground.gameObject.SetActive(hasVisibleSlots);
			if ((bool)selectedFrame)
			{
				selectedFrame.gameObject.SetActive(hasVisibleSlots);
			}
			equipmentBackground.sizeDelta = new Vector2(PanelWidth, PanelHeight);
			equipmentBackground.anchoredPosition = PanelPosition + new Vector2(PanelWidth / 2f, (0f - PanelHeight) / 2f);
			if ((bool)selectedFrame)
			{
				selectedFrame.sizeDelta = equipmentBackground.sizeDelta + Vector2.one * 26f;
				selectedFrame.anchoredPosition = equipmentBackground.anchoredPosition;
			}
			PathOfValheimanCompat.UpdateButtonPosition();
		}
	}

	internal static void SetSlotElement(InventoryElement element, Slots.Slot slot, bool restrictExtraSlots)
	{
		GameObject gameObject = element?.gameObject;
		if ((bool)gameObject)
		{
			gameObject.gameObject.SetActive(slot.IsActive);
			gameObject.GetComponent<RectTransform>().anchoredPosition = slot.Position;
			SetSlotLabel(gameObject.transform.Find("binding"), slot);
			SetSlotColor(gameObject.GetComponent<Button>(), InventoryGui.instance.m_dragItem != null && slot.IsActive && (!slot.ItemFits(InventoryGui.instance.m_dragItem) || (!slot.IsEquipmentSlot && restrictExtraSlots)));
			SetSlotStackColor(element.m_amount, slot);
		}
	}

	internal static void SetSlotLabel(Transform binding, Slots.Slot slot, bool hotbarElement = false)
	{
		if ((bool)binding && slot.IsActive)
		{
			SetSlotLabel(binding.GetComponent<RectTransform>(), binding.GetComponent<TMP_Text>(), slot, hotbarElement);
		}
	}

	internal static void SetSlotLabel(RectTransform rectTransform, TMP_Text textComponent, Slots.Slot slot, bool hotbarElement = false)
	{
		rectTransform.anchorMin = Vector2.zero;
		rectTransform.anchorMax = Vector2.one;
		rectTransform.offsetMin = Vector2.zero;
		rectTransform.offsetMax = Vector2.zero;
		rectTransform.sizeDelta = Vector2.zero;
		rectTransform.anchoredPosition = Vector2.zero;
		textComponent.enableAutoSizing = true;
		textComponent.text = ((!hotbarElement) ? slot.Name : (ZInput.IsGamepadActive() ? "" : slot.GetShortcutText()));
		textComponent.enabled = true;
		textComponent.overflowMode = TextOverflowModes.Overflow;
		textComponent.fontSizeMin = ((!slot.IsHotkeySlot) ? SlotSettings.equipmentSlotLabelFontSize.Value.x : (slot.IsAmmoSlot ? SlotSettings.ammoSlotLabelFontSize.Value.x : SlotSettings.quickSlotLabelFontSize.Value.x));
		textComponent.fontSizeMax = ((!slot.IsHotkeySlot) ? SlotSettings.equipmentSlotLabelFontSize.Value.y : (slot.IsAmmoSlot ? SlotSettings.ammoSlotLabelFontSize.Value.y : SlotSettings.quickSlotLabelFontSize.Value.y));
		textComponent.color = ((!slot.IsHotkeySlot) ? SlotSettings.equipmentSlotLabelFontColor.Value : (slot.IsAmmoSlot ? SlotSettings.ammoSlotLabelFontColor.Value : SlotSettings.quickSlotLabelFontColor.Value));
		textComponent.margin = ((!slot.IsHotkeySlot) ? SlotSettings.equipmentSlotLabelMargin.Value : (slot.IsAmmoSlot ? SlotSettings.ammoSlotLabelMargin.Value : SlotSettings.quickSlotLabelMargin.Value));
		textComponent.textWrappingMode = ((!slot.IsHotkeySlot) ? SlotSettings.equipmentSlotLabelWrappingMode.Value : (slot.IsAmmoSlot ? SlotSettings.ammoSlotLabelWrappingMode.Value : SlotSettings.quickSlotLabelWrappingMode.Value));
		textComponent.horizontalAlignment = ((!slot.IsHotkeySlot) ? SlotSettings.equipmentSlotLabelAlignment.Value : (slot.IsAmmoSlot ? SlotSettings.ammoSlotLabelAlignment.Value : SlotSettings.quickSlotLabelAlignment.Value));
		textComponent.verticalAlignment = VerticalAlignmentOptions.Top;
	}

	internal static void SetSlotColor(Button button, bool useUnfitColor)
	{
		if ((bool)button)
		{
			if (normalColor == Color.clear)
			{
				normalColor = button.colors.normalColor;
			}
			if (highlightedColor == Color.clear)
			{
				highlightedColor = button.colors.highlightedColor;
			}
			if (normalColorUnfit == Color.clear)
			{
				normalColorUnfit = button.colors.normalColor + new Color(0.3f, 0f, 0f, 0.1f);
			}
			if (highlightedColorUnfit == Color.clear)
			{
				highlightedColorUnfit = button.colors.highlightedColor + new Color(0.3f, 0f, 0f, 0.1f);
			}
			ColorBlock colors = button.colors;
			colors.normalColor = (useUnfitColor ? normalColorUnfit : normalColor);
			colors.highlightedColor = (useUnfitColor ? highlightedColorUnfit : highlightedColor);
			button.colors = colors;
			if (button.TryGetComponent<InventoryElement>(out var component))
			{
				component.HighlightOriginalColor = colors.highlightedColor;
				component.UpdateHighlightColor();
			}
		}
	}

	// Vanilla disables empty item graphics each frame. Keep the hint on a
	// separate child, so a stationary empty slot never toggles its Image.
	private static void Hint(Image source, bool show, Sprite sprite = null, float scale = 1f, float alpha = 1f)
	{
		if (!hints.TryGetValue(source, out var hint) || !hint)
		{
			if (!show) return;
			hint = SlotOverlay.Child(source.transform, "AllInOne.SlotHint");
			hints[source] = hint;
		}
		if (hint.enabled != show) hint.enabled = show;
		if (!show) return;
		hint.sprite = sprite;
		hint.color = new Color(.5f, .5f, .5f, alpha);
		if (hint.transform.localScale != Vector3.one * scale) hint.transform.localScale = Vector3.one * scale;
	}

	private static void SetInventorySlotBackgroundImage(InventoryElement element, bool weightReduction, bool focused)
	{
		bool empty = !element.m_used && weightReduction;
		Hint(element.m_icon, empty && SlotSettings.lightenedSlotsShowHintImage.Value, lightenedSlot, .7f, .3f);
		if (focused && empty && SlotSettings.lightenedSlotsShowTooltip.Value)
		{
			element.m_tooltip.Set("$exsl_slot_lightened", Localization.instance.Localize("$exsl_slot_lightened_desc", $"{1f - LightenedSlots.WeightFactor:P0}"), InventoryGui.instance.m_playerGrid.m_tooltipAnchor);
		}
	}

	private static void SetSlotBackgroundImage(InventoryElement element, Slots.Slot slot, bool focused)
	{
		bool isFree = !element.m_used;
		if (isFree && slot.IsCoinSlot && slot.IsActive && ObjectDB.instance)
		{
			if (!coinIcon)
			{
				var prefab = ObjectDB.instance.GetItemPrefab("Coins");
				if (prefab && prefab.TryGetComponent(out ItemDrop coins)) coinIcon = coins.m_itemData.GetIcon();
			}
			Hint(element.m_icon, coinIcon != null, coinIcon, .78f, .75f);
		}
		else if (isFree && slot.IsAmmoSlot)
			Hint(element.m_icon, SlotSettings.ammoSlotsShowHintImage.Value, ammoSlot, .8f, .9f);
		else if (isFree && slot.IsQuickSlot)
			Hint(element.m_icon, SlotSettings.quickSlotsShowHintImage.Value, quickSlot, .6f, .4f);
		else if (isFree && slot.IsMiscSlot)
			Hint(element.m_icon, SlotSettings.miscSlotsShowHintImage.Value, miscSlot, .8f, .9f);
		else Hint(element.m_icon, false);
		Hint(element.m_food, isFree && slot.IsFoodSlot && SlotSettings.foodSlotsShowHintImage.Value, element.m_food.sprite, 1f, .9f);
		if (!isFree)
		{
			// InventoryGrid already renders the tooltip for the focused item.
			if (!slot.IsEquipmentSlot || !EpicLootCompat.isEnabled || SlotSettings.epicLootMagicItemUnequippedAlpha.Value == 1f || slot.Item?.m_equipped != false)
			{
				return;
			}
			Transform transform = element.gameObject.transform.Find("magicItem");
			if ((object)transform != null)
			{
				Image component = transform.GetComponent<Image>();
				if ((object)component != null)
				{
					component.color = new Color(component.color.r, component.color.g, component.color.b, SlotSettings.epicLootMagicItemUnequippedAlpha.Value);
				}
			}
		}
		else if (!focused) return;
		else if (slot.IsCoinSlot)
		{
			SetTooltip("$exsl_slot_coins", "$exsl_slot_coins_desc");
		}
		else if (slot.IsEquipmentSlot)
		{
			if (SlotSettings.equipmentSlotsShowTooltip.Value)
			{
				SetTooltip("$exsl_slot_equipment", "$exsl_slot_equipment_desc");
			}
		}
		else if (slot.IsAmmoSlot)
		{
			if (SlotSettings.ammoSlotsShowTooltip.Value)
			{
				SetTooltip(string.Format(SlotSettings.ammoSlotsTooltipNameFormat.Value, "$exsl_slot_ammo", slot.GetShortcutText()), "$exsl_slot_ammo_desc");
			}
		}
		else if (slot.IsQuickSlot)
		{
			if (SlotSettings.quickSlotsShowTooltip.Value)
			{
				SetTooltip(string.Format(SlotSettings.quickSlotsTooltipNameFormat.Value, "$exsl_slot_quick", slot.GetShortcutText()), "$exsl_slot_quick_desc");
			}
		}
		else if (slot.IsMiscSlot)
		{
			if (SlotSettings.miscSlotsShowTooltip.Value)
			{
				SetTooltip("$exsl_slot_misc", "$exsl_slot_misc_desc");
			}
		}
		else if (slot.IsFoodSlot && isFree)
		{
			if (SlotSettings.foodSlotsShowTooltip.Value)
			{
				SetTooltip(string.Format(SlotSettings.foodSlotsTooltipNameFormat.Value, "$exsl_slot_food", slot.GetShortcutText()), "$exsl_slot_food_desc");
			}
		}
		void SetTooltip(string topic, string description)
		{
			element.m_tooltip.Set(topic, GetCombinedTooltip(description, slot), InventoryGui.instance.m_playerGrid.m_tooltipAnchor);
		}
	}

	private static string GetCombinedTooltip(string tooltip, Slots.Slot slot)
	{
		float itemWeightFactor = SlotWeight.Factor(slot);
		if (itemWeightFactor == 1f)
		{
			return tooltip;
		}
		return (tooltip + "\n" + Localization.instance.Localize("$exsl_slot_lightened_desc", $"{1f - itemWeightFactor:P0}")).Trim();
	}

	private static void SetSlotStackColor(TMP_Text text, Slots.Slot slot)
	{
		Color slotStackSizeColor = GetSlotStackSizeColor(slot);
		if (slotStackSizeColor != Color.clear)
		{
			text.color = slotStackSizeColor;
		}
	}

	internal static void SetSlotsPositions()
	{
		SetPosition(Slots.GetEquipmentSlots(), SlotPositions.GetEquipmentTileOffset);
		SetPosition(Slots.GetQuickSlots(), SlotPositions.GetQuickSlotTileOffset);
		SetPosition(Slots.GetFoodSlots(), SlotPositions.GetFoodSlotTileOffset);
		SetPosition(Slots.GetAmmoSlots(), SlotPositions.GetAmmoSlotTileOffset);
		SetPosition(Slots.GetMiscSlots(), SlotPositions.GetMiscSlotTileOffset);
		Slots.CoinSlot.SetPosition(SlotPositions.GetMiscSlotTileOffset(MiscCount));
		Slots.GetInactiveSlots().Do(delegate(Slots.Slot slot)
		{
			slot.SetPosition(Vector2.zero);
		});
		static void SetPosition(Slots.Slot[] collection, Func<int, Vector2> offsetFunc)
		{
			for (int i = 0; i < collection.Length; i++)
			{
				collection[i].SetPosition(offsetFunc(i));
			}
		}
	}

	private static Color GetSlotStackSizeColor(Slots.Slot slot)
	{
		if (slot.IsMiscSlot)
		{
			return SlotSettings.miscSlotsStackColor.Value;
		}
		if (slot.IsFoodSlot)
		{
			return SlotSettings.foodSlotsStackColor.Value;
		}
		if (slot.IsAmmoSlot)
		{
			return SlotSettings.ammoSlotsStackColor.Value;
		}
		if (slot.IsQuickSlot)
		{
			return SlotSettings.quickSlotsStackColor.Value;
		}
		return Color.clear;
	}

	internal static void UpdateEquipmentBackground()
	{
		if (!InventoryGui.instance)
		{
			return;
		}
		if ((object)inventoryBackground == null)
		{
			inventoryBackground = InventoryGui.instance.m_player?.Find("Bkg")?.GetComponent<RectTransform>();
		}
		if (inventoryBackground == null)
		{
			return;
		}
		if (!equipmentBackground && (bool)InventoryGui.instance.m_player)
		{
			Transform transform = InventoryGui.instance.m_player.GetComponent<UIGroupHandler>()?.m_enableWhenActiveAndGamepad.transform;
			inventoryDarken = InventoryGui.instance.m_player.Find("Darken").GetComponent<RectTransform>();
			equipmentBackground = new GameObject("ExtraSlotsEquipmentPanel", typeof(RectTransform)).GetComponent<RectTransform>();
			equipmentBackground.gameObject.layer = inventoryBackground.gameObject.layer;
			equipmentBackground.SetParent(InventoryGui.instance.m_player, worldPositionStays: false);
			equipmentBackground.SetSiblingIndex(1 + ((transform == null) ? inventoryDarken.GetSiblingIndex() : transform.GetSiblingIndex()));
			equipmentBackground.offsetMin = Vector2.zero;
			equipmentBackground.offsetMax = Vector2.zero;
			equipmentBackground.sizeDelta = Vector2.zero;
			equipmentBackground.anchoredPosition = Vector2.zero;
			equipmentBackground.anchorMin = new Vector2(0f, 1f);
			equipmentBackground.anchorMax = new Vector2(0f, 1f);
			RectTransform rectTransform = UnityEngine.Object.Instantiate(inventoryDarken, equipmentBackground);
			rectTransform.name = "Darken";
			rectTransform.sizeDelta = Vector2.one * 70f;
			Transform transform2 = UnityEngine.Object.Instantiate(inventoryBackground.transform, equipmentBackground);
			transform2.name = "Bkg";
			equipmentBackgroundImage = transform2.GetComponent<Image>();
			if ((bool)equipmentBackgroundImage)
			{
				equipmentBackgroundImage.raycastTarget = true;
				ConfigurePanelDragHandle(transform2.gameObject);
			}
			inventoryBackgroundImage = inventoryBackground.transform.GetComponent<Image>();
			if (transform != null)
			{
				inventorySelectedFrame = transform.GetChild(0) as RectTransform;
				selectedFrame = UnityEngine.Object.Instantiate(inventorySelectedFrame, transform);
				selectedFrame.name = "selected (ExtraSlots)";
				selectedFrame.offsetMin = equipmentBackground.offsetMin;
				selectedFrame.offsetMax = equipmentBackground.offsetMax;
				selectedFrame.sizeDelta = equipmentBackground.sizeDelta;
				selectedFrame.anchoredPosition = equipmentBackground.anchoredPosition;
				selectedFrame.anchorMin = equipmentBackground.anchorMin;
				selectedFrame.anchorMax = equipmentBackground.anchorMax;
			}
			UpdateBackground();
		}
		if ((bool)equipmentBackgroundImage)
		{
			if ((bool)inventoryBackgroundImage)
			{
				equipmentBackgroundImage.sprite = inventoryBackgroundImage.sprite;
				equipmentBackgroundImage.overrideSprite = inventoryBackgroundImage.overrideSprite;
				equipmentBackgroundImage.color = inventoryBackgroundImage.color;
			}
			if ((bool)background)
			{
				equipmentBackgroundImage.sprite = background;
				equipmentBackgroundImage.overrideSprite = background;
			}
		}
		var layout = new BagRows(Slots.InventoryHeightPlayer);
		int num = Math.Min(0, layout.Count - BagRows.Full);
		float expansion = layout.Height - BagRows.Full;
		if ((bool)inventoryBackground)
		{
			inventoryBackground.anchorMin = new Vector2(0f, -expansion / BagRows.Full);
			if ((bool)inventorySelectedFrame)
			{
				inventorySelectedFrame.anchorMin = inventoryBackground.anchorMin;
			}
			if ((bool)inventoryDarken)
			{
				inventoryDarken.anchorMin = inventoryBackground.anchorMin;
			}
		}
		if (SlotSettings.fixContainerPosition.Value)
		{
			InventoryGui.instance.m_container.pivot = new Vector2(0f, 1f + expansion * 0.2f);
		}
		if (updateSidePanelsInFrames >= 0)
		{
			updateSidePanelsInFrames--;
		}
		if (updateSidePanelsInFrames != 0)
		{
			return;
		}
		if (updateSidePanelsPreviousExtraRows == -10)
		{
			UpdateSidePanelsDefaultPositions();
			updateSidePanelsPreviousExtraRows = num;
		}
		if (num < 0 || updateSidePanelsPreviousExtraRows < 0)
			MoveSidePanels(num);
		updateSidePanelsPreviousExtraRows = num;
	}

	private static void MoveSidePanels(int extraRows)
	{
		List<List<RectTransform>> list = new List<List<RectTransform>>();
		AddPanelGroup(list, SlotSettings.reducedInventoryPanel1.Value);
		AddPanelGroup(list, SlotSettings.reducedInventoryPanel2.Value);
		AddPanelGroup(list, SlotSettings.reducedInventoryPanel3.Value);
		if (extraRows >= 0)
		{
			list.Do(delegate(List<RectTransform> group)
			{
				group.Do(RestorePositionAndVisibility);
			});
			RestorePositionAndVisibility(SelectedFrameArmor);
			RestorePositionAndVisibility(SelectedFrameWeight);
			return;
		}
		list.Do(delegate(List<RectTransform> group)
		{
			group.Do(CheckVisibility);
		});
		list.RemoveAll((List<RectTransform> group) => !group.Any((RectTransform g) => g.gameObject.activeSelf));
		RectTransform rectTransform = null;
		RectTransform rectTransform2 = null;
		for (int num = 0; num < list.Count; num++)
		{
			for (int num2 = 0; num2 < list[num].Count; num2++)
			{
				RectTransform rectTransform3 = list[num][num2];
				if (extraRows == -3)
				{
					rectTransform3.anchorMin = Vector2.one;
					rectTransform3.anchorMax = Vector2.one;
					rectTransform3.anchoredPosition = new Vector2(rectTransform3.anchoredPosition.x, -37f);
				}
				else if (extraRows == -2)
				{
					rectTransform3.anchorMin = Vector2.one;
					rectTransform3.anchorMax = Vector2.one;
					if (num == 0)
					{
						rectTransform3.anchoredPosition = new Vector2(rectTransform3.anchoredPosition.x, -37f);
					}
					else
					{
						rectTransform3.anchoredPosition = new Vector2(rectTransform3.anchoredPosition.x, -107f);
					}
				}
				else if (extraRows == -1)
				{
					rectTransform3.anchorMin = Vector2.one;
					rectTransform3.anchorMax = Vector2.one;
					if (list.Count == 3)
					{
						switch (num)
						{
						case 0:
							rectTransform3.anchoredPosition = new Vector2(rectTransform3.anchoredPosition.x, -33f);
							break;
						case 1:
							rectTransform3.anchoredPosition = new Vector2(rectTransform3.anchoredPosition.x, -107f);
							break;
						default:
							rectTransform3.anchoredPosition = new Vector2(rectTransform3.anchoredPosition.x, -183f);
							break;
						}
					}
					else if (num == 0)
					{
						rectTransform3.anchoredPosition = new Vector2(rectTransform3.anchoredPosition.x, -42f);
					}
					else
					{
						rectTransform3.anchoredPosition = new Vector2(rectTransform3.anchoredPosition.x, -172f);
					}
				}
				if (rectTransform3.name == "Armor")
				{
					rectTransform = rectTransform3;
				}
				else if (rectTransform3.name == "Weight")
				{
					rectTransform2 = rectTransform3;
				}
			}
		}
		if (rectTransform != null)
		{
			RectTransform selectedFrameArmor = SelectedFrameArmor;
			if ((object)selectedFrameArmor != null)
			{
				selectedFrameArmor.gameObject.SetActive(rectTransform.gameObject.activeSelf);
				selectedFrameArmor.anchorMin = rectTransform.anchorMin;
				selectedFrameArmor.anchorMax = rectTransform.anchorMax;
				selectedFrameArmor.anchoredPosition = rectTransform.anchoredPosition + new Vector2(-2f, 0f);
			}
		}
		if (rectTransform2 != null)
		{
			RectTransform selectedFrameWeight = SelectedFrameWeight;
			if ((object)selectedFrameWeight != null)
			{
				selectedFrameWeight.gameObject.SetActive(rectTransform2.gameObject.activeSelf);
				selectedFrameWeight.anchorMin = rectTransform2.anchorMin;
				selectedFrameWeight.anchorMax = rectTransform2.anchorMax;
				selectedFrameWeight.anchoredPosition = rectTransform2.anchoredPosition + new Vector2(1f, 0f);
			}
		}
		void CheckVisibility(RectTransform panel)
		{
			bool flag = true;
			if (defaultPositionsSidePanels.TryGetValue(panel.name, out var value))
			{
				flag = value.active;
			}
			if (extraRows < -2)
			{
				flag = flag && Enumerable.Contains<string>(SlotSettings.reducedInventoryPanelVisibility1.Value.Split(','), panel.name, StringComparer.OrdinalIgnoreCase);
			}
			else if (extraRows < -1)
			{
				flag = flag && Enumerable.Contains<string>(SlotSettings.reducedInventoryPanelVisibility2.Value.Split(','), panel.name, StringComparer.OrdinalIgnoreCase);
			}
			else if (extraRows < 0)
			{
				flag = flag && Enumerable.Contains<string>(SlotSettings.reducedInventoryPanelVisibility3.Value.Split(','), panel.name, StringComparer.OrdinalIgnoreCase);
			}
			panel.gameObject.SetActive(flag);
		}
	}

	private static void RestorePositionAndVisibility(RectTransform panel)
	{
		if (!(panel == null) && defaultPositionsSidePanels.TryGetValue(panel.name, out var value))
		{
			panel.anchorMin = value.anchorMin;
			panel.anchorMax = value.anchorMax;
			panel.anchoredPosition = value.anchoredPosition;
			panel.gameObject.SetActive(value.active);
		}
	}

	private static void AddPanelGroup(List<List<RectTransform>> groups, string config)
	{
		List<RectTransform> list = new List<RectTransform>();
		string[] array = config.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
		foreach (string text in array)
		{
			if (!string.IsNullOrWhiteSpace(text) && InventoryGui.instance.m_player.Find(text) is RectTransform item)
			{
				list.Add(item);
			}
		}
		if (list.Count > 0)
		{
			groups.Add(list);
		}
	}

	private static void UpdateSidePanelsDefaultPositions()
	{
		defaultPositionsSidePanels.Clear();
		if (!InventoryGui.instance.m_player)
		{
			return;
		}
		List<string> list = new List<string>();
		list.AddRange(SlotSettings.reducedInventoryPanel1.Value.Split(','));
		list.AddRange(SlotSettings.reducedInventoryPanel2.Value.Split(','));
		list.AddRange(SlotSettings.reducedInventoryPanel3.Value.Split(','));
		foreach (string item in list)
		{
			if (InventoryGui.instance.m_player.Find(item) is RectTransform rectTransform)
			{
				defaultPositionsSidePanels[item] = new SidePanelDefaults
				{
					active = rectTransform.gameObject.activeSelf,
					anchoredPosition = rectTransform.anchoredPosition,
					anchorMax = rectTransform.anchorMax,
					anchorMin = rectTransform.anchorMin
				};
			}
		}
		RectTransform selectedFrameArmor = SelectedFrameArmor;
		if ((object)selectedFrameArmor != null)
		{
			defaultPositionsSidePanels[selectedFrameArmor.name] = new SidePanelDefaults
			{
				active = selectedFrameArmor.gameObject.activeSelf,
				anchoredPosition = selectedFrameArmor.anchoredPosition,
				anchorMax = selectedFrameArmor.anchorMax,
				anchorMin = selectedFrameArmor.anchorMin
			};
		}
		RectTransform selectedFrameWeight = SelectedFrameWeight;
		if ((object)selectedFrameWeight != null)
		{
			defaultPositionsSidePanels[selectedFrameWeight.name] = new SidePanelDefaults
			{
				active = selectedFrameWeight.gameObject.activeSelf,
				anchoredPosition = selectedFrameWeight.anchoredPosition,
				anchorMax = selectedFrameWeight.anchorMax,
				anchorMin = selectedFrameWeight.anchorMin
			};
		}
	}

	internal static void ClearPanel()
	{
		BagScroll.Clear();
		coinIcon = null;
		inventoryDarken = null;
		inventoryBackground = null;
		equipmentBackground = null;
		equipmentBackgroundImage = null;
		inventoryBackgroundImage = null;
		selectedFrame = null;
		inventorySelectedFrame = null;
		normalColor = Color.clear;
		highlightedColor = Color.clear;
		normalColorUnfit = Color.clear;
		highlightedColorUnfit = Color.clear;
		firstCell = null;
		hints.Clear();
		SlotHighlight.Clear();
		AllInOne.Storage.BorderRenderer.Clear();
		Reclaim.InventoryGridUpdateGuiPatch.Borders.Clear();
		draggedPanelOffset = null;
		updateSidePanelsInFrames = 0;
		updateSidePanelsPreviousExtraRows = -10;
	}
}
