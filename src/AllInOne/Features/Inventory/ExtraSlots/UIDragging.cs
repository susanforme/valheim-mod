using System;
using BepInEx.Configuration;
using ExtraSlots.HotBars;
using UnityEngine;
using UnityEngine.EventSystems;

namespace ExtraSlots;

internal static class UIDragging
{
	internal sealed class DragHandle : MonoBehaviour, IBeginDragHandler, IEventSystemHandler, IDragHandler, IEndDragHandler
	{
		internal Func<bool> CanDrag;

		internal Func<Vector2> GetPosition;

		internal Action<Vector2> PreviewPosition;

		internal Action<Vector2> CommitPosition;

		internal Func<Vector2, Vector2> ConvertDelta;

		internal Func<Vector2, Vector2> SnapPosition;

		private RectTransform movementSpace;

		private bool dragging;

		private float canvasScale = 1f;

		private Vector2 rawPosition;

		private Vector2 previewPosition;

		public void OnBeginDrag(PointerEventData eventData)
		{
			if (dragging || eventData.button != PointerEventData.InputButton.Left)
			{
				return;
			}
			Func<bool> canDrag = CanDrag;
			if (canDrag != null && canDrag() && GetPosition != null)
			{
				dragging = true;
				rawPosition = GetPosition();
				previewPosition = rawPosition;
				movementSpace = base.transform.parent as RectTransform;
				canvasScale = GetComponentInParent<Canvas>()?.scaleFactor ?? 1f;
				if (canvasScale <= 0f)
				{
					canvasScale = 1f;
				}
			}
		}

		public void OnDrag(PointerEventData eventData)
		{
			if (dragging)
			{
				Vector2 vector = eventData.delta / canvasScale;
				if ((bool)movementSpace && RectTransformUtility.ScreenPointToLocalPointInRectangle(movementSpace, eventData.position, eventData.pressEventCamera, out var localPoint) && RectTransformUtility.ScreenPointToLocalPointInRectangle(movementSpace, eventData.position - eventData.delta, eventData.pressEventCamera, out var localPoint2))
				{
					vector = localPoint - localPoint2;
				}
				if (ConvertDelta != null)
				{
					vector = ConvertDelta(vector);
				}
				rawPosition += vector;
				previewPosition = ((SnapPosition != null) ? SnapPosition(rawPosition) : rawPosition);
				PreviewPosition?.Invoke(previewPosition);
			}
		}

		public void OnEndDrag(PointerEventData eventData)
		{
			FinishDrag();
		}

		private void OnDisable()
		{
			FinishDrag();
		}

		private void FinishDrag()
		{
			if (dragging)
			{
				dragging = false;
				CommitPosition?.Invoke(previewPosition);
			}
		}
	}

	internal static DragHandle Configure(GameObject handleObject, Func<bool> canDrag, Func<Vector2> getPosition, Action<Vector2> previewPosition, Action<Vector2> commitPosition, Func<Vector2, Vector2> convertDelta = null, Func<Vector2, Vector2> snapPosition = null)
	{
		if (!handleObject)
		{
			return null;
		}
		DragHandle dragHandle = handleObject.GetComponent<DragHandle>() ?? handleObject.AddComponent<DragHandle>();
		dragHandle.CanDrag = canDrag;
		dragHandle.GetPosition = getPosition;
		dragHandle.PreviewPosition = previewPosition;
		dragHandle.CommitPosition = commitPosition;
		dragHandle.ConvertDelta = convertDelta;
		dragHandle.SnapPosition = snapPosition;
		return dragHandle;
	}

	internal static bool CanDrag(bool alwaysDraggable, KeyboardShortcut dragKey)
	{
		return alwaysDraggable || PreventSimilarHotkeys.IsShortcutPressed(dragKey);
	}
}
