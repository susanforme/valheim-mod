using Common;
using EpicLoot.Config;
using UnityEngine;
using UnityEngine.UI;

namespace EpicLoot;

public static class ItemBackgroundHelper
{
	private const string UniqueEmbersName = "uniqueEmbers";

	private const string UniqueBorderName = "uniqueBorder";

	private const string IconSetMarkerName = "EL_SetItemMarker";

	private const float IconSetMarkerDrop = 0.15f;

	private static bool EmbersEnabled => ELConfig.UniqueItemEmbers?.Value ?? false;

	public static Image CreateAndGetMagicItemBackgroundImage(GameObject elementGo, GameObject equipped, bool isInventoryGrid)
	{
		RectTransform rectTransform = (RectTransform)elementGo.transform.Find("magicItem");
		if (rectTransform == null)
		{
			Image image = CloneEquippedOverlay(equipped, "magicItem");
			image.transform.SetSiblingIndex(equipped.transform.GetSiblingIndex());
			image.color = Color.white;
			rectTransform = (RectTransform)image.transform;
		}
		if (isInventoryGrid && elementGo.transform.Find("setItem") == null)
		{
			Image image2 = CloneEquippedOverlay(equipped, "setItem");
			image2.transform.SetAsLastSibling();
			image2.sprite = EpicLoot.GetSetItemSprite();
		}
		return rectTransform.GetComponent<Image>();
	}

	private static Image CloneEquippedOverlay(GameObject equipped, string name)
	{
		GameObject gameObject = Object.Instantiate(equipped, equipped.transform.parent);
		gameObject.name = name;
		gameObject.SetActive(value: true);
		RectTransform rectTransform = (RectTransform)gameObject.transform;
		Vector2 anchorMin = (rectTransform.anchorMax = new Vector2(0.5f, 0.5f));
		rectTransform.anchorMin = anchorMin;
		rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 64f);
		rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 64f);
		rectTransform.pivot = new Vector2(0.5f, 0.5f);
		rectTransform.anchoredPosition = Vector2.zero;
		Image component = rectTransform.GetComponent<Image>();
		component.raycastTarget = false;
		return component;
	}

	public static void UpdateIconSetMarker(Image icon, ItemDrop.ItemData item)
	{
		if (icon == null)
		{
			return;
		}
		Transform transform = icon.transform.Find("EL_SetItemMarker");
		string markerColor = GetMarkerColor(item);
		if (markerColor == null)
		{
			if (transform != null)
			{
				transform.gameObject.SetActive(value: false);
			}
		}
		else
		{
			Image image = ((transform != null) ? transform.GetComponent<Image>() : CreateIconSetMarker(icon));
			StyleMarker(image, markerColor, item.IsUniqueItem());
			image.gameObject.SetActive(value: true);
		}
	}

	public static void StyleMarker(Image marker, string color, bool isUnique)
	{
		UniqueRunePulse.Apply(marker, ParseColor(color), isUnique && EmbersEnabled);
	}

	public static void UpdateUniqueEffects(GameObject slotRoot, bool isUnique)
	{
		bool flag = isUnique && EmbersEnabled;
		Toggle<UniqueItemEmbers>(slotRoot.transform, "uniqueEmbers", flag);
		Toggle<UniqueItemBorder>(slotRoot.transform, "uniqueBorder", flag);
		if (flag)
		{
			Transform transform = slotRoot.transform.Find("setItem");
			if (transform != null && transform.GetSiblingIndex() < slotRoot.transform.childCount - 1)
			{
				transform.SetAsLastSibling();
			}
		}
	}

	public static void HideUniqueEffects(Transform slotRoot)
	{
		Toggle<UniqueItemEmbers>(slotRoot, "uniqueEmbers", show: false);
		Toggle<UniqueItemBorder>(slotRoot, "uniqueBorder", show: false);
	}

	private static void Toggle<T>(Transform slotRoot, string name, bool show) where T : UniqueCellEffect
	{
		Transform transform = slotRoot.Find(name);
		T val = ((transform == null) ? null : transform.GetComponent<T>());
		if (!show)
		{
			if (val != null)
			{
				val.enabled = false;
			}
			return;
		}
		if (val == null)
		{
			val = UniqueCellEffect.Create<T>(slotRoot, name, 64f);
		}
		val.Tint = ParseColor(EpicLoot.GetUniqueItemColor());
		val.enabled = true;
	}

	public static string GetMarkerColor(ItemDrop.ItemData item)
	{
		if (item == null)
		{
			return null;
		}
		if (item.IsSetItem())
		{
			return EpicLoot.GetSetItemColor();
		}
		if (!item.IsUniqueItem())
		{
			return null;
		}
		return EpicLoot.GetUniqueItemColor();
	}

	public static Color ParseColor(string html)
	{
		if (!ColorUtility.TryParseHtmlString(html, out var color))
		{
			return Color.white;
		}
		return color;
	}

	private static Image CreateIconSetMarker(Image icon)
	{
		GameObject gameObject = new GameObject("EL_SetItemMarker", typeof(RectTransform), typeof(Image));
		RectTransform rectTransform = (RectTransform)gameObject.transform;
		rectTransform.SetParent(icon.transform, worldPositionStays: false);
		rectTransform.anchorMin = new Vector2(0f, -0.15f);
		rectTransform.anchorMax = new Vector2(1f, 0.85f);
		rectTransform.offsetMin = Vector2.zero;
		rectTransform.offsetMax = Vector2.zero;
		Image component = gameObject.GetComponent<Image>();
		component.sprite = EpicLoot.GetSetItemSprite();
		component.raycastTarget = false;
		return component;
	}

	public static void ApplyEquippedSprite(GameObject equipped, bool isInventoryGrid)
	{
		if (!(equipped == null) && (!isInventoryGrid || !EpicLoot.HasAuga))
		{
			Image component = equipped.GetComponent<Image>();
			Sprite equippedSprite = EpicLoot.GetEquippedSprite();
			if (!(component == null) && !(equippedSprite == null) && !(component.sprite == equippedSprite))
			{
				component.sprite = equippedSprite;
				component.color = Color.white;
				component.raycastTarget = false;
				RectTransform rectTransform = equipped.RectTransform();
				rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
				rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
				rectTransform.pivot = new Vector2(0.5f, 0.5f);
				rectTransform.anchoredPosition = Vector2.zero;
				rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, equippedSprite.texture.width);
				rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, equippedSprite.texture.height);
			}
		}
	}
}
