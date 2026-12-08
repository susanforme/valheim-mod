using System;
using UnityEngine;
using UnityEngine.UI;

namespace ValheimCN;

internal static class UICore
{
	private static Font _font;

	internal static readonly Color PanelColor = new Color(0.09f, 0.11f, 0.13f, 0.97f);

	internal static readonly Color MaskColor = new Color(0f, 0f, 0f, 0.62f);

	internal static readonly Color TabOnColor = new Color(0.15f, 0.28f, 0.32f, 0.97f);

	internal static readonly Color TabOffColor = new Color(0.12f, 0.14f, 0.16f, 0.95f);

	internal static readonly Color RowColor = new Color(0.11f, 0.13f, 0.15f, 0.95f);

	internal static readonly Color RowAltColor = new Color(0.14f, 0.17f, 0.19f, 0.95f);

	internal static readonly Color ButtonColor = new Color(0.17f, 0.25f, 0.29f, 0.95f);

	internal static readonly Color AccentColor = new Color(0.32f, 0.8f, 0.82f, 1f);

	internal static readonly Color TextColor = new Color(0.86f, 0.91f, 0.91f, 1f);

	internal static readonly Color GrayText = new Color(0.64f, 0.7f, 0.72f, 1f);

	internal static readonly Color DimText = new Color(0.44f, 0.49f, 0.51f, 1f);

	internal static readonly Color OkColor = new Color(0.45f, 0.83f, 0.63f, 1f);

	internal static readonly Color WarnColor = new Color(0.93f, 0.68f, 0.38f, 1f);

	internal static Font GetFont()
	{
		if ((object)_font != null)
		{
			return _font;
		}
		try
		{
			_font = Font.CreateDynamicFontFromOSFont(new string[5] { "Microsoft YaHei", "微软雅黑", "SimHei", "Noto Sans CJK SC", "Arial" }, 16);
		}
		catch (Exception)
		{
			_font = null;
		}
		return _font;
	}

	internal static GameObject Make(Transform parent, string name)
	{
		GameObject gameObject = new GameObject(name, typeof(RectTransform));
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		return gameObject;
	}

	internal static RectTransform Rect(GameObject go)
	{
		return go.GetComponent<RectTransform>();
	}

	internal static Image Box(Transform parent, string name, Color color)
	{
		Image image = Make(parent, name).AddComponent<Image>();
		image.color = color;
		return image;
	}

	internal static Image FramedPanel(Transform parent, string name, Color color, Color outline)
	{
		Image image = Box(parent, name, color);
		Outline outline2 = image.gameObject.AddComponent<Outline>();
		outline2.effectColor = outline;
		outline2.effectDistance = new Vector2(2f, -2f);
		return image;
	}

	internal static Text Label(Transform parent, string name, string text, int size, Color color, TextAnchor anchor)
	{
		Text text2 = Make(parent, name).AddComponent<Text>();
		text2.font = GetFont();
		text2.text = text;
		text2.fontSize = size;
		text2.color = color;
		text2.alignment = anchor;
		text2.horizontalOverflow = HorizontalWrapMode.Overflow;
		text2.verticalOverflow = VerticalWrapMode.Overflow;
		text2.raycastTarget = false;
		return text2;
	}

	internal static Text LabelFit(Transform parent, string name, string text, int size, int minSize, Color color, TextAnchor anchor)
	{
		Text text2 = Label(parent, name, text, size, color, anchor);
		text2.resizeTextForBestFit = true;
		text2.resizeTextMaxSize = size;
		text2.resizeTextMinSize = minSize;
		return text2;
	}

	internal static Text Paragraph(Transform parent, string name, string text, int size, Color color, TextAnchor anchor)
	{
		Text text2 = Label(parent, name, text, size, color, anchor);
		text2.horizontalOverflow = HorizontalWrapMode.Wrap;
		text2.verticalOverflow = VerticalWrapMode.Truncate;
		text2.lineSpacing = 1.1f;
		return text2;
	}

	internal static Button MakeButton(Transform parent, string text, float x, float y, float w, float h, Action onClick)
	{
		return MakeButton(parent, text, x, y, w, h, 16, onClick);
	}

	internal static Button MakeButton(Transform parent, string text, float x, float y, float w, float h, int fontSize, Action onClick)
	{
		Image image = Box(parent, "Button", ButtonColor);
		Place(Rect(image.gameObject), x, y, w, h);
		Button button = image.gameObject.AddComponent<Button>();
		button.targetGraphic = image;
		if (onClick != null)
		{
			button.onClick.AddListener(() =>
			{
				onClick();
			});
		}
		Stretch(Rect(Label(image.transform, "Text", text, fontSize, Color.white, TextAnchor.MiddleCenter).gameObject), 4f, 2f, 4f, 2f);
		return button;
	}

	internal static Image MakeRow(Transform parent, string name, float x, float y, float w, float h, Color bg)
	{
		Image image = Box(parent, name, bg);
		Place(Rect(image.gameObject), x, y, w, h);
		return image;
	}

	internal static void Place(RectTransform rt, float x, float y, float w, float h)
	{
		rt.anchorMin = new Vector2(0f, 1f);
		rt.anchorMax = new Vector2(0f, 1f);
		rt.pivot = new Vector2(0f, 1f);
		rt.anchoredPosition = new Vector2(x, y);
		rt.sizeDelta = new Vector2(w, h);
	}

	internal static Image MakeRowStretch(Transform parent, string name, float y, float h, Color bg)
	{
		Image image = Box(parent, name, bg);
		RectTransform rectTransform = Rect(image.gameObject);
		rectTransform.anchorMin = new Vector2(0f, 1f);
		rectTransform.anchorMax = new Vector2(1f, 1f);
		rectTransform.pivot = new Vector2(0.5f, 1f);
		rectTransform.anchoredPosition = new Vector2(0f, y);
		rectTransform.sizeDelta = new Vector2(0f, h);
		return image;
	}

	internal static void PlaceRight(RectTransform rt, float rightOffset, float y, float w, float h)
	{
		rt.anchorMin = new Vector2(1f, 1f);
		rt.anchorMax = new Vector2(1f, 1f);
		rt.pivot = new Vector2(1f, 1f);
		rt.anchoredPosition = new Vector2(0f - rightOffset, y);
		rt.sizeDelta = new Vector2(w, h);
	}

	internal static void PlaceFill(RectTransform rt, float leftIndent, float rightIndent, float y, float h)
	{
		rt.anchorMin = new Vector2(0f, 1f);
		rt.anchorMax = new Vector2(1f, 1f);
		rt.pivot = new Vector2(0f, 1f);
		rt.offsetMin = new Vector2(leftIndent, y - h);
		rt.offsetMax = new Vector2(0f - rightIndent, y);
	}

	internal static void Stretch(RectTransform rt, float left, float bottom, float right, float top)
	{
		rt.anchorMin = Vector2.zero;
		rt.anchorMax = Vector2.one;
		rt.offsetMin = new Vector2(left, bottom);
		rt.offsetMax = new Vector2(0f - right, 0f - top);
	}

	internal static void ClearChildren(Transform parent)
	{
		for (int num = parent.childCount - 1; num >= 0; num--)
		{
			UnityEngine.Object.Destroy(parent.GetChild(num).gameObject);
		}
	}

	internal static RectTransform MakeScroll(Transform parent, string name)
	{
		GameObject gameObject = Make(parent, name);
		Stretch(Rect(gameObject), 0f, 0f, 0f, 0f);
		GameObject gameObject2 = Make(Rect(gameObject), "Viewport");
		RectTransform rectTransform = Rect(gameObject2);
		Stretch(rectTransform, 0f, 0f, 10f, 0f);
		gameObject2.AddComponent<RectMask2D>();
		RectTransform rectTransform2 = Rect(Make(rectTransform, "Content"));
		rectTransform2.anchorMin = new Vector2(0f, 1f);
		rectTransform2.anchorMax = new Vector2(1f, 1f);
		rectTransform2.pivot = new Vector2(0.5f, 1f);
		rectTransform2.anchoredPosition = Vector2.zero;
		rectTransform2.sizeDelta = new Vector2(0f, 0f);
		GameObject gameObject3 = Make(Rect(gameObject), "Scrollbar");
		RectTransform rectTransform3 = Rect(gameObject3);
		rectTransform3.anchorMin = new Vector2(1f, 0f);
		rectTransform3.anchorMax = new Vector2(1f, 1f);
		rectTransform3.pivot = new Vector2(1f, 0.5f);
		rectTransform3.anchoredPosition = Vector2.zero;
		rectTransform3.sizeDelta = new Vector2(8f, 0f);
		Image image = gameObject3.AddComponent<Image>();
		image.color = RowColor;
		image.raycastTarget = true;
		GameObject gameObject4 = Make(rectTransform3, "Sliding Area");
		Stretch(Rect(gameObject4), 0f, 0f, 0f, 0f);
		Image image2 = gameObject4.AddComponent<Image>();
		image2.color = ButtonColor;
		image2.raycastTarget = true;
		Scrollbar scrollbar = gameObject3.AddComponent<Scrollbar>();
		scrollbar.handleRect = Rect(gameObject4);
		scrollbar.targetGraphic = image2;
		scrollbar.direction = Scrollbar.Direction.BottomToTop;
		ScrollRect scrollRect = gameObject.AddComponent<ScrollRect>();
		scrollRect.viewport = rectTransform;
		scrollRect.content = rectTransform2;
		scrollRect.vertical = true;
		scrollRect.horizontal = false;
		scrollRect.movementType = ScrollRect.MovementType.Clamped;
		scrollRect.scrollSensitivity = 200f;
		scrollRect.verticalScrollbar = scrollbar;
		scrollRect.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;
		scrollRect.verticalScrollbarSpacing = 1f;
		return rectTransform2;
	}
}
