using System;
using System.Linq;
using Auga;
using EpicLoot_UnityLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EpicLoot;

public static class EpicLootAuga
{
	private static TMP_FontAsset _boldTmpFont;

	public static Button ReplaceButton(Button button, bool icon = false, bool keepListeners = false)
	{
		return ReplaceButtonInternal(Auga.API.MediumButton_Create(button.transform.parent, button.name, string.Empty), button, icon, keepListeners);
	}

	public static Button ReplaceButtonFancy(Button button, bool icon = false, bool keepListeners = false)
	{
		return ReplaceButtonInternal(Auga.API.FancyButton_Create(button.transform.parent, button.name, string.Empty), button, icon, keepListeners);
	}

	private static Button ReplaceButtonInternal(Button newButton, Button button, bool icon, bool keepListeners)
	{
		if (newButton == null)
		{
			return button;
		}
		TMP_Text componentInChildren = newButton.GetComponentInChildren<TMP_Text>(includeInactive: true);
		if (icon)
		{
			if (componentInChildren != null)
			{
				UnityEngine.Object.Destroy(componentInChildren.gameObject);
			}
			Transform transform = button.transform.Find("Icon");
			if (transform != null)
			{
				UnityEngine.Object.Instantiate(transform, newButton.transform).name = "Icon";
			}
		}
		else if (componentInChildren != null)
		{
			componentInChildren.text = GetLabel(button);
		}
		RectTransform rectTransform = (RectTransform)button.transform;
		RectTransform rectTransform2 = (RectTransform)newButton.transform;
		CopyPlacement(rectTransform, rectTransform2);
		rectTransform2.SetSiblingIndex(rectTransform.GetSiblingIndex());
		newButton.interactable = button.interactable;
		newButton.navigation = button.navigation;
		if (keepListeners)
		{
			newButton.onClick = button.onClick;
			button.onClick = new Button.ButtonClickedEvent();
		}
		UIGamePad component = button.GetComponent<UIGamePad>();
		if (component != null && component.m_hint != null)
		{
			component.m_hint.transform.SetParent(newButton.transform);
			UIGamePad uIGamePad = newButton.gameObject.AddComponent<UIGamePad>();
			uIGamePad.m_keyCode = component.m_keyCode;
			uIGamePad.m_zinputKey = component.m_zinputKey;
			uIGamePad.m_hint = component.m_hint;
			uIGamePad.m_blockingElements = component.m_blockingElements.ToList();
		}
		for (int num = button.transform.childCount - 1; num >= 0; num--)
		{
			Transform child = button.transform.GetChild(num);
			if (child.name.StartsWith("Hint", StringComparison.Ordinal))
			{
				child.SetParent(newButton.transform);
			}
		}
		newButton.gameObject.SetActive(button.gameObject.activeSelf);
		UnityEngine.Object.DestroyImmediate(button.gameObject);
		return newButton;
	}

	private static void CopyPlacement(RectTransform from, RectTransform to)
	{
		to.anchorMin = from.anchorMin;
		to.anchorMax = from.anchorMax;
		to.pivot = from.pivot;
		to.anchoredPosition = from.anchoredPosition;
		to.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, from.rect.width);
	}

	public static string GetLabel(Component obj)
	{
		TMP_Text componentInChildren = obj.GetComponentInChildren<TMP_Text>(includeInactive: true);
		if (componentInChildren != null)
		{
			return componentInChildren.text;
		}
		Text componentInChildren2 = obj.GetComponentInChildren<Text>(includeInactive: true);
		if (!(componentInChildren2 != null))
		{
			return string.Empty;
		}
		return componentInChildren2.text;
	}

	public static void SetLabel(Component obj, string label)
	{
		TMP_Text componentInChildren = obj.GetComponentInChildren<TMP_Text>(includeInactive: true);
		if (componentInChildren != null)
		{
			componentInChildren.text = label;
			return;
		}
		Text componentInChildren2 = obj.GetComponentInChildren<Text>(includeInactive: true);
		if (componentInChildren2 != null)
		{
			componentInChildren2.text = label;
		}
	}

	public static void MakeSimpleTooltip(GameObject obj)
	{
		Auga.API.Tooltip_MakeSimpleTooltip(obj);
	}

	public static void ReplaceBackground(GameObject obj, bool withCornerDecoration)
	{
		GameObject gameObject = Auga.API.Panel_Create(obj.transform, Vector2.one, "AugaBackground", withCornerDecoration);
		if (!(gameObject == null))
		{
			Image component = obj.GetComponent<Image>();
			if (component != null)
			{
				UnityEngine.Object.DestroyImmediate(component);
			}
			RectTransform rectTransform = (RectTransform)gameObject.transform;
			rectTransform.SetSiblingIndex(0);
			rectTransform.anchorMin = Vector2.zero;
			rectTransform.anchorMax = Vector2.one;
			rectTransform.pivot = new Vector2(0.5f, 0.5f);
			rectTransform.anchoredPosition = Vector2.zero;
			rectTransform.sizeDelta = new Vector2(40f, 40f);
		}
	}

	public static void FixItemBG(GameObject obj)
	{
		Transform transform = obj.transform.Find("MagicBG");
		if (transform != null)
		{
			Image component = transform.GetComponent<Image>();
			if (component != null)
			{
				component.sprite = EpicLoot.GetMagicItemBgSprite();
			}
		}
		Sprite itemBackgroundSprite = Auga.API.GetItemBackgroundSprite();
		if (itemBackgroundSprite == null)
		{
			return;
		}
		Transform transform2 = obj.transform.Find("ItemBG");
		Image image = ((transform2 != null) ? transform2.GetComponent<Image>() : null);
		if (image == null)
		{
			image = obj.GetComponent<Image>();
		}
		if (image != null)
		{
			image.sprite = itemBackgroundSprite;
			image.color = new Color(0f, 0f, 0f, 0.5f);
			return;
		}
		Transform transform3 = obj.transform.Find("Icon");
		if (transform3 != null)
		{
			Transform transform4 = UnityEngine.Object.Instantiate(transform3, transform3.parent);
			transform4.name = "AugaItemBG";
			transform4.SetSiblingIndex(transform3.GetSiblingIndex());
			Image component2 = transform4.GetComponent<Image>();
			component2.sprite = itemBackgroundSprite;
			component2.color = new Color(0f, 0f, 0f, 0.5f);
		}
	}

	public static void FixListElementColors(GameObject obj)
	{
		Transform transform = obj.transform.Find("Selected");
		if (transform != null)
		{
			Image component = transform.GetComponent<Image>();
			if (component != null && ColorUtility.TryParseHtmlString(Auga.API.Blue, out var color))
			{
				component.color = color;
			}
		}
		Transform transform2 = obj.transform.Find("Background");
		if (transform2 != null)
		{
			Image component2 = transform2.GetComponent<Image>();
			if (component2 != null)
			{
				component2.color = new Color(0f, 0f, 0f, 0.5f);
			}
		}
		Button component3 = obj.GetComponent<Button>();
		if (component3 != null)
		{
			component3.colors = ColorBlock.defaultColorBlock;
		}
	}

	public static void FixFonts(GameObject obj)
	{
		ColorUtility.TryParseHtmlString(Auga.API.Brown1, out var color);
		ColorUtility.TryParseHtmlString(Auga.API.BrightGold, out var color2);
		string newValue = "<color=" + Auga.API.BrightGold + ">";
		Text[] componentsInChildren = obj.GetComponentsInChildren<Text>(includeInactive: true);
		foreach (Text text in componentsInChildren)
		{
			if (IsHeaderFont((text.font != null) ? text.font.name : null))
			{
				Font boldFont = Auga.API.GetBoldFont();
				if (boldFont != null)
				{
					text.font = boldFont;
				}
				text.color = color;
				text.text = Localization.instance.Localize(text.text).ToUpperInvariant();
			}
			else
			{
				Font semiBoldFont = Auga.API.GetSemiBoldFont();
				if (semiBoldFont != null)
				{
					text.font = semiBoldFont;
				}
			}
			if (IsCountLabel(text.name))
			{
				text.color = color2;
			}
			text.text = text.text.Replace("<color=yellow>", newValue);
		}
		TMP_Text[] componentsInChildren2 = obj.GetComponentsInChildren<TMP_Text>(includeInactive: true);
		foreach (TMP_Text tMP_Text in componentsInChildren2)
		{
			if (IsHeaderFont((tMP_Text.font != null) ? tMP_Text.font.name : null) && tMP_Text.GetComponent<VanillaFont>() == null)
			{
				TMP_FontAsset boldTmpFont = GetBoldTmpFont();
				if (boldTmpFont != null)
				{
					tMP_Text.font = boldTmpFont;
				}
				tMP_Text.color = color;
				tMP_Text.text = Localization.instance.Localize(tMP_Text.text).ToUpperInvariant();
			}
			if (IsCountLabel(tMP_Text.name))
			{
				tMP_Text.color = color2;
			}
			tMP_Text.text = tMP_Text.text.Replace("<color=yellow>", newValue);
		}
	}

	private static bool IsHeaderFont(string fontName)
	{
		if (fontName != null)
		{
			return fontName.IndexOf("Norsebold", StringComparison.OrdinalIgnoreCase) >= 0;
		}
		return false;
	}

	private static bool IsCountLabel(string name)
	{
		if (!(name == "Count") && !(name == "RewardLabel"))
		{
			return name.EndsWith("Count");
		}
		return true;
	}

	private static TMP_FontAsset GetBoldTmpFont()
	{
		if (_boldTmpFont != null)
		{
			return _boldTmpFont;
		}
		GameObject gameObject = new GameObject("EpicLootAugaFontProbe", typeof(RectTransform));
		gameObject.SetActive(value: false);
		Button button = Auga.API.SmallButton_Create(gameObject.transform, "FontProbe", string.Empty);
		TMP_Text tMP_Text = ((button != null) ? button.GetComponentInChildren<TMP_Text>(includeInactive: true) : null);
		_boldTmpFont = ((tMP_Text != null) ? tMP_Text.font : null);
		UnityEngine.Object.Destroy(gameObject);
		return _boldTmpFont;
	}

	public static Button ReplaceVerticalLargeTab(Button button)
	{
		GameObject gameObject = EpicLoot.LoadAsset<GameObject>("EnchantingTabAuga");
		if (gameObject == null)
		{
			return button;
		}
		GameObject gameObject2 = UnityEngine.Object.Instantiate(gameObject, button.transform.parent);
		gameObject2.name = button.name;
		int siblingIndex = button.transform.GetSiblingIndex();
		RectTransform rectTransform = (RectTransform)button.transform;
		RectTransform to = (RectTransform)gameObject2.transform;
		CopyPlacement(rectTransform, to);
		gameObject2.transform.Find("Text").GetComponent<TMP_Text>().text = button.transform.Find("Text").GetComponent<TMP_Text>().text;
		gameObject2.transform.Find("Image").GetComponent<Image>().sprite = button.transform.Find("Image").GetComponent<Image>().sprite;
		FixFonts(gameObject2);
		FeatureStatus component = gameObject2.GetComponent<FeatureStatus>();
		FeatureStatus component2 = button.GetComponent<FeatureStatus>();
		if (component2 == null && component != null)
		{
			UnityEngine.Object.DestroyImmediate(component);
		}
		if (component != null && component2 != null)
		{
			component.Feature = component2.Feature;
			component.Refresh();
		}
		Button component3 = gameObject2.GetComponent<Button>();
		component3.onClick = button.onClick;
		button.onClick = new Button.ButtonClickedEvent();
		gameObject2.SetActive(button.gameObject.activeSelf);
		UnityEngine.Object.DestroyImmediate(button.gameObject);
		gameObject2.transform.SetSiblingIndex(siblingIndex);
		return component3;
	}

	public static void FixupScrollbar(Scrollbar scrollbar)
	{
		Image component = scrollbar.GetComponent<Image>();
		if (component != null)
		{
			UnityEngine.Object.Destroy(component);
		}
		scrollbar.colors = ColorBlock.defaultColorBlock;
		Image image = ((scrollbar.handleRect != null) ? scrollbar.handleRect.GetComponent<Image>() : null);
		if (image != null && ColorUtility.TryParseHtmlString("#8B7C6A", out var color))
		{
			image.color = new Color(color.r, color.g, color.b, 1f);
		}
	}
}
