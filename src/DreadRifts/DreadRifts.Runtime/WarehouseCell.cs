using System;
using Jotunn.Managers;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DreadRifts.Runtime;

internal sealed class WarehouseCell : MonoBehaviour, IPointerEnterHandler, IEventSystemHandler, IPointerClickHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
{
	public Action Hover;
	public Action Select;
	public Action Transfer;
	public Func<bool> Allowed;
	public RectTransform Destination;
	public Sprite Icon;
	private GameObject ghost;
	public void OnPointerEnter(PointerEventData e)
	{
		Hover?.Invoke();
	}

	public void OnPointerClick(PointerEventData e)
	{
		if (e.button != PointerEventData.InputButton.Left)
		{
			return;
		}
		Select?.Invoke();
		if (e.clickCount == 2 || Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift))
		{
			Func<bool> allowed = Allowed;
			if (allowed != null && allowed())
			{
				Transfer?.Invoke();
			}
		}
	}

	public void OnBeginDrag(PointerEventData e)
	{
		if (e.button == PointerEventData.InputButton.Left)
		{
			Func<bool> allowed = Allowed;
			if (allowed != null && allowed())
			{
				ghost = new GameObject("drag item", typeof(RectTransform), typeof(Image));
				ghost.transform.SetParent(GUIManager.CustomGUIFront.transform, worldPositionStays: false);
				((RectTransform)ghost.transform).sizeDelta = new Vector2(44f, 44f);
				Image component = ghost.GetComponent<Image>();
				component.sprite = Icon;
				component.preserveAspect = true;
				component.raycastTarget = false;
				OnDrag(e);
			}
		}
	}

	public void OnDrag(PointerEventData e)
	{
		if ((bool)ghost && RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)ghost.transform.parent, e.position, e.pressEventCamera, out var localPoint))
		{
			((RectTransform)ghost.transform).anchoredPosition = localPoint;
		}
	}

	public void OnEndDrag(PointerEventData e)
	{
		bool flag = ghost;
		if ((bool)ghost)
		{
			UnityEngine.Object.Destroy(ghost);
		}
		ghost = null;
		if (flag && (bool)Destination)
		{
			Func<bool> allowed = Allowed;
			if (allowed != null && allowed() && RectTransformUtility.RectangleContainsScreenPoint(Destination, e.position, e.pressEventCamera))
			{
				Transfer?.Invoke();
			}
		}
	}

	private void OnDestroy()
	{
		if ((bool)ghost)
		{
			UnityEngine.Object.Destroy(ghost);
		}
	}
}
