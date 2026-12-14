// Adapted from shudnal My Little UI 1.2.35. See Modules.md.
using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace AllInOne.Display;

public class AmountScrollHandler : MonoBehaviour, IPointerEnterHandler, IEventSystemHandler, IPointerExitHandler
{
	public static bool hovered;

	private void Start()
	{
		hovered = false;
	}

	private void OnDisable()
	{
		hovered = false;
	}

	public void OnPointerEnter(PointerEventData eventData)
	{
		hovered = true;
	}

	public void OnPointerExit(PointerEventData eventData)
	{
		hovered = false;
	}
}

internal static class RectTransformExtensions
{
	public static void SetAnchor(this RectTransform rectTransform, DisplayModule.ElementAnchor anchor)
	{
		switch (anchor)
		{
		case DisplayModule.ElementAnchor.TopLeft:
			rectTransform.anchorMin = new Vector2(0f, 1f);
			rectTransform.anchorMax = new Vector2(0f, 1f);
			break;
		case DisplayModule.ElementAnchor.Top:
			rectTransform.anchorMin = new Vector2(0.5f, 1f);
			rectTransform.anchorMax = new Vector2(0.5f, 1f);
			break;
		case DisplayModule.ElementAnchor.TopRight:
			rectTransform.anchorMin = new Vector2(1f, 1f);
			rectTransform.anchorMax = new Vector2(1f, 1f);
			break;
		case DisplayModule.ElementAnchor.Right:
			rectTransform.anchorMin = new Vector2(1f, 0.5f);
			rectTransform.anchorMax = new Vector2(1f, 0.5f);
			break;
		case DisplayModule.ElementAnchor.BottomRight:
			rectTransform.anchorMin = new Vector2(1f, 0f);
			rectTransform.anchorMax = new Vector2(1f, 0f);
			break;
		case DisplayModule.ElementAnchor.Bottom:
			rectTransform.anchorMin = new Vector2(0.5f, 0f);
			rectTransform.anchorMax = new Vector2(0.5f, 0f);
			break;
		case DisplayModule.ElementAnchor.BottomLeft:
			rectTransform.anchorMin = new Vector2(0f, 0f);
			rectTransform.anchorMax = new Vector2(0f, 0f);
			break;
		case DisplayModule.ElementAnchor.Left:
			rectTransform.anchorMin = new Vector2(0f, 0.5f);
			rectTransform.anchorMax = new Vector2(0f, 0.5f);
			break;
		case DisplayModule.ElementAnchor.Middle:
			rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
			rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
			break;
		default:
			throw new ArgumentOutOfRangeException("anchor", anchor, null);
		}
	}
}
