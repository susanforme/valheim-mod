using ExtraSlots;
using System;
using System.Collections.Generic;
using UnityEngine;
using Valheim.UI;

namespace AllInOne.InventoryFeatures;

internal sealed class QuickBarsRadialConfig : IRadialConfig
{
	private sealed class Cell
	{
		internal readonly Slots.Slot Slot;

		internal readonly float Angle;

		internal readonly RadialMenuElement Element;

		internal Cell(Slots.Slot slot, float angle, RadialMenuElement element)
		{
			Slot = slot;
			Angle = angle;
			Element = element;
		}
	}

	private sealed class SlotSnapshot
	{
		internal readonly Slots.Slot[] Slots;

		internal readonly ItemDrop.ItemData[] Items;

		internal readonly bool[] Active;

		internal bool AnyActive { get; private set; }

		internal SlotSnapshot(Slots.Slot[] slots)
		{
			Slots = slots;
			Items = new ItemDrop.ItemData[slots.Length];
			Active = new bool[slots.Length];
			for (int i = 0; i < slots.Length; i++)
			{
				Active[i] = slots[i]?.CanUseFromBar ?? false;
				if (Active[i])
				{
					AnyActive = true;
					Items[i] = slots[i].Item;
				}
			}
		}

		internal bool IsCurrent()
		{
			for (int i = 0; i < Slots.Length; i++)
			{
				Slots.Slot slot = Slots[i];
				if (slot != null && (slot.Index < 0 || slot.Index >= global::ExtraSlots.Slots.slots.Length || global::ExtraSlots.Slots.slots[slot.Index] != slot || slot.CanUseFromBar != Active[i] || (Active[i] ? slot.Item : null) != Items[i]))
				{
					return false;
				}
			}
			return true;
		}
	}

	internal const string NameToken = "$exsl_radial_quick_bars";

	internal const int ElementsPerLayer = 13;

	private const int ShapeSegments = 14;

	private const float CellAngle = 25.714285f;

	private const float GroupGap = 6.428571f;

	private const float FirstRightAngle = 32.142857f;

	private readonly List<Cell> cells = new List<Cell>(13);

	private SlotSnapshot food;

	private SlotSnapshot ammo;

	private SlotSnapshot quick;

	private Inventory inventory;

	private Player player;

	public string LocalizedName => Localization.instance.Localize("$exsl_radial_quick_bars");

	public Sprite Sprite => RadialData.SO.HotbarGroupConfig.Sprite;

	internal bool NeedsRefresh => (object)player != Player.m_localPlayer || inventory != Slots.PlayerInventory || food == null || !food.IsCurrent() || !ammo.IsCurrent() || !quick.IsCurrent();

	internal static bool HasAvailableSlots()
	{
		if (!API.IsReady() || !Player.m_localPlayer || Player.m_localPlayer.IsDead() || Slots.PlayerInventory == null)
		{
			return false;
		}
		Slots.Slot[] slots = Slots.slots;
		foreach (Slots.Slot slot in slots)
		{
			if ((slot.IsQuickSlot || slot.IsFoodSlot || slot.IsAmmoSlot) && slot.CanUseFromBar)
			{
				return true;
			}
		}
		return false;
	}

	public void InitRadialConfig(RadialBase radial)
	{
		Slots.Slot selectedSlot = ((radial.StartItemIndex >= 0 && radial.StartItemIndex < cells.Count) ? cells[radial.StartItemIndex].Slot : null);
		cells.Clear();
		player = Player.m_localPlayer;
		inventory = (player ? player.GetInventory() : null);
		if (inventory == null)
		{
			radial.QueuedClose();
			return;
		}
		food = new SlotSnapshot(Slots.GetFoodSlots());
		ammo = new SlotSnapshot(Slots.GetAmmoSlots());
		quick = new SlotSnapshot(Slots.GetQuickSlots());
		List<RadialMenuElement> list = new List<RadialMenuElement>(13);
		bool flag = false;
		try
		{
			BackElement backElement = UnityEngine.Object.Instantiate(RadialData.SO.BackElement);
			list.Add(backElement);
			backElement.Init(radial);
			cells.Add(new Cell(null, 0f, backElement));
			bool flag2 = food.AnyActive && ammo.AnyActive;
			if (flag2)
			{
				AddSide(list, food, left: true);
				AddSide(list, ammo, left: false);
			}
			else if (food.AnyActive || ammo.AnyActive)
			{
				AddSide(list, food.AnyActive ? food : ammo, left: true);
			}
			int num = Math.Min(6, quick.Slots.Length);
			int num2 = 0;
			for (int i = 0; i < num; i++)
			{
				if (quick.Active[i] && quick.Items[i] != null)
				{
					num2++;
				}
			}
			int num3 = 0;
			for (int j = 0; j < num; j++)
			{
				if (quick.Active[j] && quick.Items[j] != null)
				{
					float angle = (flag2 ? (180f + ((float)(num2 - 1) / 2f - (float)num3) * 25.714285f) : (32.142857f + (float)num3 * 25.714285f));
					AddSlot(list, quick.Slots[j], quick.Items[j], angle);
					num3++;
				}
			}
			radial.StartOffset = 0;
			radial.StartItemIndex = ((selectedSlot != null) ? Math.Max(0, cells.FindIndex((Cell cell) => cell.Slot == selectedSlot)) : 0);
			flag = true;
			radial.ConstructRadial(list);
		}
		finally
		{
			if (!flag)
			{
				foreach (RadialMenuElement item in list)
				{
					if ((bool)item)
					{
						UnityEngine.Object.Destroy(item.gameObject);
					}
				}
			}
		}
	}

	private void AddSide(List<RadialMenuElement> elements, SlotSnapshot group, bool left)
	{
		for (int i = 0; i < Math.Min(3, group.Slots.Length); i++)
		{
			float num = 32.142857f + (float)i * 25.714285f;
			AddSlot(elements, group.Slots[i], group.Items[i], left ? (360f - num) : num);
		}
	}

	private void AddSlot(List<RadialMenuElement> elements, Slots.Slot slot, ItemDrop.ItemData item, float angle)
	{
		RadialMenuElement element;
		if (item == null)
		{
			EmptyElement emptyElement = UnityEngine.Object.Instantiate(RadialData.SO.EmptyElement);
			elements.Add(emptyElement);
			emptyElement.Init();
			emptyElement.Name = slot?.Name ?? string.Empty;
			element = emptyElement;
		}
		else
		{
			ItemElement itemElement = UnityEngine.Object.Instantiate(RadialData.SO.ItemElement);
			elements.Add(itemElement);
			itemElement.Init(item);
			Func<bool> interact = itemElement.Interact;
			Func<bool> secondaryInteract = itemElement.SecondaryInteract;
			Func<RadialBase, int, bool> openSubRadial = itemElement.TryOpenSubRadial;
			itemElement.Interact = () => IsCurrentItem(slot, item) && (interact?.Invoke() ?? false);
			itemElement.SecondaryInteract = () => IsCurrentItem(slot, item) && (secondaryInteract?.Invoke() ?? false);
			itemElement.TryOpenSubRadial = (RadialBase menu, int index) => IsCurrentItem(slot, item) && (openSubRadial?.Invoke(menu, index) ?? false);
			itemElement.CloseOnInteract = () => true;
			itemElement.AdvancedCloseOnInteract = null;
			element = itemElement;
		}
		cells.Add(new Cell(slot, angle, element));
	}

	private bool IsCurrentItem(Slots.Slot slot, ItemDrop.ItemData item)
	{
		return Slots.IsValidPlayer(player) && !player.IsDead() && slot != null && slot.CanUseFromBar && slot.Item == item && player.GetInventory() == inventory && inventory.ContainsItem(item);
	}

	internal void ApplyLayout(RadialBase radial)
	{
		if (!HasConstructedElements(radial))
		{
			return;
		}
		foreach (Cell cell in cells)
		{
			cell.Element.LocalPosition = UIMath.AngleToDirection(cell.Angle) * RadialData.SO.ElementsDistance;
			cell.Element.SetSegment(cell.Angle / 360f, 14);
			if (cell.Element is BackElement)
			{
				cell.Element.ElementTransform.GetChild(1).localRotation = UIMath.DirectionToRotation(cell.Element.LocalPosition.normalized);
			}
		}
	}

	private bool HasConstructedElements(RadialBase radial)
	{
		if (radial.m_elements == null || radial.m_elements.Count != cells.Count)
		{
			return false;
		}
		for (int i = 0; i < cells.Count; i++)
		{
			if ((object)radial.m_elements.GetElement(i) != cells[i].Element)
			{
				return false;
			}
		}
		return true;
	}

	internal bool SelectStart(RadialBase radial)
	{
		if (!HasConstructedElements(radial))
		{
			return false;
		}
		int num = ((radial.StartItemIndex >= 0 && radial.StartItemIndex < cells.Count) ? radial.StartItemIndex : 0);
		radial.m_currentLayer = 0;
		radial.m_cursorLocked = false;
		radial.m_previousClosestPoint = (radial.m_closestPoint = num);
		radial.m_index = num;
		radial.m_previousCursorTarget = (radial.m_cursorTarget = cells[num].Angle);
		radial.UpdateSelection();
		radial.UpdateCursorPosition(instant: true);
		radial.StartItemIndex = -1;
		return true;
	}

	internal bool UpdateCursor(RadialBase radial, Vector2 input)
	{
		if (!HasConstructedElements(radial))
		{
			return false;
		}
		radial.m_cursor.gameObject.SetActive(value: true);
		radial.m_inputAngle = UIMath.DirectionToAngleDegrees(input.normalized);
		int num = -1;
		float num2 = 12.857142f;
		for (int i = 0; i < cells.Count; i++)
		{
			float num3 = Mathf.Abs(Mathf.DeltaAngle(radial.m_inputAngle, cells[i].Angle));
			if (num3 <= num2)
			{
				num = i;
				num2 = num3;
			}
		}
		radial.m_inputDirection = UIMath.RadialDirection(radial.m_previousInput.normalized, input.normalized);
		radial.m_previousClosestPoint = radial.m_closestPoint;
		radial.m_closestPoint = num;
		radial.m_index = num;
		radial.UpdateSelection();
		radial.m_previousCursorTarget = radial.m_cursorTarget;
		radial.m_cursorTarget = ((num >= 0) ? cells[num].Angle : radial.m_inputAngle);
		if (!Mathf.Approximately(radial.m_previousCursorTarget, radial.m_cursorTarget))
		{
			radial.UpdateCursorPosition();
		}
		return true;
	}
}
