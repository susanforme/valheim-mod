using System;
using Jotunn.Managers;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ImmersiveTrader.Quests;

internal static class QuestUi
{
	internal static Color Title = new Color(1f, 0.82f, 0.25f, 1f);

	internal static Color Body = new Color(0.98f, 0.95f, 0.9f, 1f);

	internal static readonly Color Orange = new Color(1f, 0.63f, 0.235f, 1f);

	internal static readonly Color Green = new Color(0.45f, 0.9f, 0.45f, 1f);

	internal static readonly Color Grey = new Color(0.65f, 0.62f, 0.58f, 1f);

	internal static readonly Color HudGold = new Color(1f, 0.82f, 0.25f, 1f);

	internal static readonly Color HudBeige = new Color(0.85f, 0.73f, 0.53f, 1f);

	internal static readonly Color HudGreen = new Color(0.35f, 0.85f, 0.35f, 1f);

	internal static readonly Color HudGrey = new Color(0.6f, 0.6f, 0.6f, 1f);

	private static readonly string[] Winds = new string[8] { "N", "NE", "E", "SE", "S", "SW", "W", "NW" };

	private static Font bestBold;

	private static Font bestRegular;

	private static Font chineseFont;

	private static bool chineseFontUnavailable;

	private static Font ChineseFont()
	{
		if (chineseFont != null || chineseFontUnavailable) return chineseFont;
		try
		{
			chineseFont = Font.CreateDynamicFontFromOSFont(new[]
			{
				"Microsoft YaHei", "微软雅黑", "SimHei", "PingFang SC", "Noto Sans CJK SC", "WenQuanYi Micro Hei"
			}, 18);
		}
		catch (ArgumentException)
		{
			// No matching system font. Fall through to the game's installed fonts.
		}
		chineseFontUnavailable = chineseFont == null;
		return chineseFont;
	}

	internal static string Bearing(Vector3 to)
	{
		return Winds[Mathf.RoundToInt(Mathf.Repeat(Mathf.Atan2(to.x, to.z) * 57.29578f, 360f) / 45f) % 8];
	}

	internal static float Scale()
	{
		try
		{
			Canvas canvas = (GUIManager.CustomGUIFront ? GUIManager.CustomGUIFront.GetComponentInParent<Canvas>() : null);
			Canvas canvas2;
			if ((bool)InventoryGui.instance)
			{
				canvas2 = InventoryGui.instance.GetComponentInParent<Canvas>();
			}
			else
			{
				canvas2 = (Hud.instance ? Hud.instance.GetComponentInParent<Canvas>() : null);
			}
			if (!canvas || !canvas2)
			{
				return 1f;
			}
			float scaleFactor = canvas.rootCanvas.scaleFactor;
			float scaleFactor2 = canvas2.rootCanvas.scaleFactor;
			return (scaleFactor > 0.01f) ? Mathf.Clamp(scaleFactor2 / scaleFactor, 0.5f, 4f) : 1f;
		}
		catch (Exception)
		{
			return 1f;
		}
	}

	internal static TextMeshProUGUI Tmp(GameObject go, TMP_FontAsset font)
	{
		bool activeSelf = go.activeSelf;
		go.SetActive(value: false);
		TextMeshProUGUI textMeshProUGUI = go.AddComponent<TextMeshProUGUI>();
		textMeshProUGUI.font = font;
		go.SetActive(activeSelf);
		return textMeshProUGUI;
	}

	internal static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
	{
		GameObject gameObject = new GameObject(name, typeof(RectTransform));
		gameObject.layer = 5;
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		RectTransform rectTransform = (RectTransform)gameObject.transform;
		Vector2 anchorMin = (rectTransform.anchorMax = anchor);
		rectTransform.anchorMin = anchorMin;
		rectTransform.pivot = pivot;
		rectTransform.anchoredPosition = pos;
		rectTransform.sizeDelta = size;
		return rectTransform;
	}

	internal static void Stretch(RectTransform rt, float pad = 0f)
	{
		rt.anchorMin = Vector2.zero;
		rt.anchorMax = Vector2.one;
		rt.offsetMin = new Vector2(pad, pad);
		rt.offsetMax = new Vector2(0f - pad, 0f - pad);
	}

	internal static void NoFade(Graphic face, Color colour)
	{
		face.CrossFadeColor(colour, 0f, ignoreTimeScale: true, useAlpha: true);
	}

	internal static Image Box(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, Color color)
	{
		Image image = Rect(name, parent, anchor, pivot, pos, size).gameObject.AddComponent<Image>();
		image.color = color;
		return image;
	}

	private static bool Draws(Font f)
	{
		try
		{
			return f != null && f.HasCharacter('A') && f.HasCharacter('g') && f.HasCharacter('7');
		}
		catch
		{
			return false;
		}
	}

	internal static Font PickFont(bool bold)
	{
		if (Tr.Chinese && ChineseFont() is { } cjk && cjk.HasCharacter('任')) return cjk;
		Font font = (bold ? bestBold : bestRegular);
		if (font != null)
		{
			return font;
		}
		Font font2 = null;
		try
		{
			font2 = (bold ? GUIManager.Instance.AveriaSerifBold : GUIManager.Instance.AveriaSerif);
		}
		catch
		{
		}
		Font font3 = (Draws(font2) ? font2 : null);
		string text = ((font3 != null) ? "the game's own" : null);
		if (font3 == null)
		{
			Font[] array = Resources.FindObjectsOfTypeAll<Font>();
			foreach (Font font4 in array)
			{
				if (font4 != null && font4.name.IndexOf("Averia", StringComparison.OrdinalIgnoreCase) >= 0 && Draws(font4))
				{
					font3 = font4;
					text = "another Averia font";
					break;
				}
			}
		}
		if (font3 == null)
		{
			try
			{
				font3 = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
			}
			catch
			{
			}
			if (!Draws(font3))
			{
				try
				{
					font3 = Resources.GetBuiltinResource<Font>("Arial.ttf");
				}
				catch
				{
				}
			}
			text = "Unity's built-in font";
		}
		if (bold)
		{
			bestBold = font3;
		}
		else
		{
			bestRegular = font3;
		}
		ImmersiveTrader.Plugin.Log.LogDebug("Quest window " + (bold ? "bold" : "regular") + " font: " + ((font3 != null) ? font3.name : "none") + " (" + text + "); the wanted one was " + ((font2 != null) ? font2.name : "null") + (Draws(font2) ? "" : ", it cannot draw plain letters") + ".");
		return font3;
	}

	internal static Text Label(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, int fontSize, Color color, TextAnchor align, bool outline = false, bool bold = true)
	{
		RectTransform rectTransform = Rect(name, parent, anchor, pivot, pos, size);
		Text text = rectTransform.gameObject.AddComponent<Text>();
		text.font = PickFont(bold);
		text.fontSize = fontSize;
		text.color = color;
		text.alignment = align;
		text.horizontalOverflow = HorizontalWrapMode.Wrap;
		text.verticalOverflow = VerticalWrapMode.Truncate;
		text.supportRichText = true;
		text.raycastTarget = false;
		if (outline)
		{
			Outline outline2 = rectTransform.gameObject.AddComponent<Outline>();
			outline2.effectColor = Color.black;
			outline2.effectDistance = new Vector2(1.5f, -1.5f);
		}
		return text;
	}

	internal static ScrollRect Scroll(string name, Transform parent, Vector2 pos, Vector2 size, out RectTransform content, float spacing)
	{
		Vector2 vector = new Vector2(0f, 1f);
		Image image = Box(name, parent, vector, vector, pos, size, new Color(0f, 0f, 0f, 0f));
		RectTransform rectTransform = Rect("Viewport", image.transform, vector, vector, Vector2.zero, Vector2.zero);
		rectTransform.anchorMin = Vector2.zero;
		rectTransform.anchorMax = Vector2.one;
		rectTransform.offsetMin = new Vector2(0f, 0f);
		rectTransform.offsetMax = new Vector2(-14f, 0f);
		rectTransform.gameObject.AddComponent<RectMask2D>();
		content = Rect("Content", rectTransform, vector, new Vector2(0.5f, 1f), Vector2.zero, Vector2.zero);
		content.anchorMin = new Vector2(0f, 1f);
		content.anchorMax = new Vector2(1f, 1f);
		content.offsetMin = Vector2.zero;
		content.offsetMax = Vector2.zero;
		VerticalLayoutGroup verticalLayoutGroup = content.gameObject.AddComponent<VerticalLayoutGroup>();
		verticalLayoutGroup.spacing = spacing;
		verticalLayoutGroup.childControlWidth = true;
		verticalLayoutGroup.childControlHeight = true;
		verticalLayoutGroup.childForceExpandWidth = true;
		verticalLayoutGroup.childForceExpandHeight = false;
		content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
		RectTransform rectTransform2 = Rect("Scrollbar", image.transform, new Vector2(1f, 0f), new Vector2(1f, 0.5f), Vector2.zero, Vector2.zero);
		rectTransform2.anchorMin = new Vector2(1f, 0f);
		rectTransform2.anchorMax = new Vector2(1f, 1f);
		rectTransform2.sizeDelta = new Vector2(5f, 0f);
		rectTransform2.anchoredPosition = new Vector2(-2f, 0f);
		rectTransform2.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.35f);
		RectTransform rectTransform3 = Rect("Handle", rectTransform2, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
		Image image2 = rectTransform3.gameObject.AddComponent<Image>();
		image2.color = new Color(0.77f, 0.59f, 0.35f, 0.9f);
		Scrollbar scrollbar = rectTransform2.gameObject.AddComponent<Scrollbar>();
		scrollbar.direction = Scrollbar.Direction.BottomToTop;
		scrollbar.handleRect = rectTransform3;
		scrollbar.targetGraphic = image2;
		ScrollRect scrollRect = image.gameObject.AddComponent<ScrollRect>();
		scrollRect.viewport = rectTransform;
		scrollRect.content = content;
		scrollRect.horizontal = false;
		scrollRect.vertical = true;
		scrollRect.movementType = ScrollRect.MovementType.Clamped;
		scrollRect.scrollSensitivity = 30f;
		scrollRect.verticalScrollbar = scrollbar;
		scrollRect.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;
		return scrollRect;
	}

	internal static void Tick(Transform parent, Vector2 pos)
	{
		RectTransform parent2 = Rect("Tick", parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, new Vector2(24f, 24f));
		Bar(parent2, new Vector2(-4f, -3f), new Vector2(4f, 10f), 45f);
		Bar(parent2, new Vector2(3f, 1f), new Vector2(4f, 18f), -45f);
	}

	private static void Bar(Transform parent, Vector2 pos, Vector2 size, float angle)
	{
		RectTransform rectTransform = Rect("Bar", parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size);
		rectTransform.localRotation = Quaternion.Euler(0f, 0f, angle);
		Image image = rectTransform.gameObject.AddComponent<Image>();
		image.color = Green;
		image.raycastTarget = false;
	}

	internal static string Hex(Color c)
	{
		return ColorUtility.ToHtmlStringRGB(c);
	}
}
