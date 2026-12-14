using UnityEngine;

namespace AllInOne.Logistics;

internal static partial class NearbyStorageWindow
{
	private const string NameField = "AllInOne.NearbyName";
	private static Container editing;
	private static string originalName = "", editedName = "";
	private static bool focusName;
	private static Row pressed;
	private static Vector2 pointer, down;
	private static int pointerControl, dragAmount;
	private static bool dragging, half, direct, releasePointer;
	private static Entry dropTarget;
	private static Vector2i dropSlot;

	private static void DrawBoxSettings(float width, float y, Container box)
	{
		if (!box || box != editing) editing = null;
		var left = new Rect(14, y, width - 230, 23);
		var middle = new Rect(width - 212, y, 111, 23);
		var right = new Rect(width - 97, y, 111, 23);
		if (!editing)
		{
			GUI.Label(left, Loc.T("logistics.window.destination",
				target?.Label ?? Loc.T("logistics.window.noDestination")), labelStyle);
			bool skipped = box && StoragePreferences.IsSkipped(box);
			if (Button(middle, skipped ? Loc.T("logistics.window.unskip") : Loc.T("logistics.window.skip"),
				box && ReadyForAction, Loc.T("logistics.window.skipHint"), skipped))
			{
				StoragePreferences.Toggle(box);
				nextScan = 0;
			}
			if (Button(right, Loc.T("logistics.window.rename"), box && ReadyForAction && LogisticsModule.CanRename(box),
				Loc.T("logistics.window.renameHint")))
			{
				editing = box;
				originalName = editedName = LogisticsModule.Label(box.m_nview.GetZDO());
				focusName = true;
			}
			return;
		}

		var ev = Event.current;
		bool enter = ev.type == EventType.KeyDown && (ev.keyCode == KeyCode.Return || ev.keyCode == KeyCode.KeypadEnter)
			&& GUI.GetNameOfFocusedControl() == NameField;
		if (enter) ev.Use();
		GUI.SetNextControlName(NameField);
		editedName = GUI.TextField(left, editedName, 32, textStyle);
		if (focusName && ev.type == EventType.Repaint)
		{
			GUI.FocusControl(NameField);
			focusName = false;
		}
		bool allowed = ReadyForAction && LogisticsModule.CanRename(box);
		bool save = Button(middle, Loc.T("logistics.window.saveName"), allowed, Loc.T("logistics.window.renameHint"));
		if (Button(right, Loc.T("cancel"))) editing = null;
		else if (allowed && (save || enter))
		{
			bool accepted = LogisticsModule.RequestRename(box, originalName, editedName.Trim());
			if (accepted) editing = null;
			Submit(accepted);
		}
	}

	private static void BeginGestureFrame()
	{
		var ev = Event.current;
		pointer = ev.mousePosition;
		dropTarget = null;
		pointerControl = GUIUtility.GetControlID(WindowId, FocusType.Passive);
		if (pressed == null)
		{
			if (GUIUtility.hotControl == pointerControl) GUIUtility.hotControl = 0;
			return;
		}
		if (GUIUtility.hotControl != pointerControl ||
			ev.type == EventType.Layout && !Input.GetMouseButton(0) && !Input.GetMouseButtonUp(0))
		{
			EndGesture();
			return;
		}
		if (ev.type != EventType.MouseDrag || ev.button != 0) return;
		if ((pointer - down).sqrMagnitude >= 16f) dragging = true;
		ev.Use();
	}

	private static void Press(Row row)
	{
		var ev = Event.current;
		pressed = row;
		down = pointer;
		half = ev.shift;
		direct = ev.control || ev.command;
		dragAmount = half ? (row.Count + 1) / 2 : row.Count;
		if (!half && selected == row && !string.IsNullOrWhiteSpace(quantity))
			int.TryParse(quantity, out dragAmount);
		GUIUtility.hotControl = pointerControl;
		GUI.FocusControl(null);
		ev.Use();
	}

	private static void EndGesture()
	{
		releasePointer |= pressed != null;
		pressed = null;
		dropTarget = null;
		dragging = false;
	}

	private static void ScrollDuringDrag(Rect view, Rect content, ref Vector2 scroll)
	{
		if (!dragging || Event.current.type != EventType.Repaint || !view.Contains(pointer)) return;
		float speed = 360f * Mathf.Min(.05f, Time.unscaledDeltaTime);
		if (content.height > view.height)
		{
			if (pointer.y < view.yMin + 18) scroll.y -= speed;
			if (pointer.y > view.yMax - 18) scroll.y += speed;
			scroll.y = Mathf.Clamp(scroll.y, 0, content.height - view.height + 18);
		}
		if (content.width > view.width)
		{
			if (pointer.x < view.xMin + 18) scroll.x -= speed;
			if (pointer.x > view.xMax - 18) scroll.x += speed;
			scroll.x = Mathf.Clamp(scroll.x, 0, content.width - view.width + 18);
		}
	}

	private static bool CanDrop(Entry entry, Vector2i slot)
	{
		if (!ReadyForAction || pressed.Item.m_shared.m_questItem || pressed.Item.m_equipped ||
			pressed.Origin == backpack && Protected(pressed) || dragAmount <= 0 || dragAmount > pressed.Count)
			return false;
		if (entry.Slots.TryGetValue(slot, out var here))
		{
			if (here == pressed || here.Item.m_shared.m_questItem || here.Item.m_equipped) return false;
			if (LogisticsInventory.StackCompatible(pressed.Item, here.Item) ?
				here.Count >= here.Item.m_shared.m_maxStackSize : dragAmount != pressed.Count) return false;
		}
		if (entry == backpack && LogisticsModule.ProtectedSlot(owner, owner.GetInventory(), slot, here?.Item))
			return false;
		var source = pressed.Origin.Box;
		return (pressed.Origin == backpack || LogisticsModule.Access(source, owner)) &&
			(entry == backpack || LogisticsModule.Access(entry.Box, owner)) &&
			(pressed.Origin == backpack || entry == backpack || pressed.Origin == entry || Idle(source) && Idle(entry.Box));
	}

	private static void MarkDrop(Rect rect, Entry entry, Vector2i slot)
	{
		dropTarget = entry;
		dropSlot = slot;
		if (!dragging || Event.current.type != EventType.Repaint) return;
		bool allowed = CanDrop(entry, slot);
		hover = allowed ? Loc.T("logistics.window.dropHere", entry.Label, slot.y + 1, slot.x + 1) :
			Loc.T("logistics.window.dropBlocked");
		var color = GUI.color;
		GUI.color = allowed ? new Color(.3f, .92f, .52f, .4f) : new Color(.91f, .25f, .14f, .4f);
		GUI.DrawTexture(rect, Texture2D.whiteTexture);
		GUI.color = color;
	}

	private static void HandleRelease()
	{
		var ev = Event.current;
		if (pressed == null || ev.rawType != EventType.MouseUp || ev.button != 0) return;
		GUIUtility.hotControl = 0;
		ev.Use();
		try
		{
			if (dropTarget == null || !Current(pressed)) return;
			if (dropTarget == pressed.Origin && dropSlot == pressed.Slot)
			{
				if (dragging) return;
				Select(pressed);
				if (half) quantity = dragAmount.ToString();
				if (direct && ReadyForAction && !pressed.Item.m_shared.m_questItem)
				{
					bool bag = pressed.Origin == backpack;
					if (bag && target == null) Notify(Loc.T("logistics.window.noDestination"));
					else Move(take: !bag);
				}
				return;
			}

			if (!dragging) return;
			if (dragAmount <= 0 || dragAmount > pressed.Count)
			{
				Notify(Loc.T("logistics.window.invalidQuantity", pressed.Count));
				return;
			}
			if (!CanDrop(dropTarget, dropSlot))
			{
				Notify(Loc.T("logistics.window.dropBlocked"));
				return;
			}
			// The destination can become occupied while the pointer is moving.
			// Never swap with an unseen item or silently retarget the transfer.
			if (dropTarget.Slots.TryGetValue(dropSlot, out var expected))
			{
				if (!Current(expected)) return;
			}
			else
			{
				var inventory = dropTarget == backpack ? owner.GetInventory() : dropTarget.Box.GetInventory();
				if (inventory.GetItemAt(dropSlot.x, dropSlot.y) != null)
				{
					nextScan = 0;
					Notify(Loc.T("logistics.window.changed"));
					return;
				}
			}
			Submit(LogisticsModule.RequestDrop(pressed.Origin.Box, pressed.Slot, dropTarget.Box, dropSlot, dragAmount));
		}
		finally { EndGesture(); }
	}
}
