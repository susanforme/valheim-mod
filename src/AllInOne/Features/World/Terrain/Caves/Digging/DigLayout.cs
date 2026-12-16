using System.Text;
using BepInEx.Configuration;
using AllInOne.Terrain.Caves.Patches;
using AllInOne.Terrain.Caves.Util;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AllInOne.Terrain.Caves.Digging;

internal static partial class DigHud
{
	private static void EnsureUi()
	{
		if (!(_bar != null))
		{
			Hud instance = Hud.instance;
			if (!(instance == null) && !(instance.m_rootObject == null) && !(instance.m_hoverName == null))
			{
				TMP_FontAsset font = instance.m_hoverName.font;
				Material fontSharedMaterial = instance.m_hoverName.fontSharedMaterial;
				BuildBar(instance, font, fontSharedMaterial);
				BuildStatus(instance, font, fontSharedMaterial);
			}
		}
	}

	private static void BuildBar(Hud hud, TMP_FontAsset font, Material fontMaterial)
	{
		GameObject gameObject = NewRect("HearthBelow_DigBar", hud.m_rootObject.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f));
		RectTransform rectTransform = (RectTransform)gameObject.transform;
		rectTransform.sizeDelta = new Vector2(360f, 122f);
		rectTransform.anchoredPosition = new Vector2(0f, 280f);
		Image image = gameObject.AddComponent<Image>();
		image.color = new Color(0f, 0f, 0f, 0.72f);
		image.raycastTarget = false;
		_bar = gameObject.AddComponent<CanvasGroup>();
		_bar.alpha = 0f;
		_bar.interactable = false;
		_bar.blocksRaycasts = false;
		(_shapeSphere, _shapeSphereText) = MakeChip(rectTransform, font, fontMaterial, "$hearthbelow_shape_sphere", new Vector2(-84f, 38f));
		(_shapeCube, _shapeCubeText) = MakeChip(rectTransform, font, fontMaterial, "$hearthbelow_shape_cube", new Vector2(84f, 38f));
		(_modeGradual, _modeGradualText) = MakeChip(rectTransform, font, fontMaterial, "$hearthbelow_mode_gradual", new Vector2(-84f, 6f));
		(_modeBlast, _modeBlastText) = MakeChip(rectTransform, font, fontMaterial, "$hearthbelow_mode_blast", new Vector2(84f, 6f));
		MakeRadiusRow(rectTransform, font, fontMaterial);
		_hintText = MakeText(rectTransform, font, fontMaterial, "", new Vector2(0f, -46f), new Vector2(344f, 18f), 12f);
		_hintText.color = Dim;
		gameObject.SetActive(value: false);
	}

	private static void BuildStatus(Hud hud, TMP_FontAsset font, Material fontMaterial)
	{
		GameObject gameObject = NewRect("HearthBelow_DigStatus", hud.m_rootObject.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f));
		RectTransform rectTransform = (RectTransform)gameObject.transform;
		rectTransform.sizeDelta = new Vector2(900f, 58f);
		rectTransform.anchoredPosition = new Vector2(0f, 208f);
		_status = gameObject.AddComponent<CanvasGroup>();
		_status.alpha = 0f;
		_status.interactable = false;
		_status.blocksRaycasts = false;
		_statusText = MakeText(rectTransform, font, fontMaterial, "", new Vector2(0f, 14f), new Vector2(880f, 26f), 16f);
		_statusText.color = TextOff;
		_statusHint = MakeText(rectTransform, font, fontMaterial, "", new Vector2(0f, -13f), new Vector2(880f, 20f), 12f);
		_statusHint.color = Dim;
		gameObject.SetActive(value: false);
	}

	private static void MakeRadiusRow(RectTransform parent, TMP_FontAsset font, Material fontMaterial)
	{
		_radiusLabel = MakeText(parent, font, fontMaterial, "", new Vector2(-130f, -25f), new Vector2(84f, 20f), 14f);
		_radiusLabel.alignment = TextAlignmentOptions.Left;
		_radiusLabel.color = TextOff;
		GameObject gameObject = NewRect("TrackFrame", parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
		RectTransform rectTransform = (RectTransform)gameObject.transform;
		rectTransform.sizeDelta = new Vector2(178f, 16f);
		rectTransform.anchoredPosition = new Vector2(-1f, -25f);
		Image image = gameObject.AddComponent<Image>();
		image.color = TrackFrame;
		image.raycastTarget = false;
		GameObject gameObject2 = NewRect("Track", rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
		RectTransform rectTransform2 = (RectTransform)gameObject2.transform;
		rectTransform2.sizeDelta = new Vector2(174f, 12f);
		rectTransform2.anchoredPosition = Vector2.zero;
		Image image2 = gameObject2.AddComponent<Image>();
		image2.color = TrackGroove;
		image2.raycastTarget = false;
		GameObject gameObject3 = NewRect("Blocked", rectTransform2, Vector2.zero, Vector2.one, new Vector2(0f, 0.5f));
		RectTransform rectTransform3 = (RectTransform)gameObject3.transform;
		rectTransform3.offsetMin = Vector2.zero;
		rectTransform3.offsetMax = Vector2.zero;
		_radiusBlocked = gameObject3.AddComponent<Image>();
		_radiusBlocked.color = Blocked;
		_radiusBlocked.raycastTarget = false;
		gameObject3.SetActive(value: false);
		GameObject gameObject4 = NewRect("Fill", rectTransform2, Vector2.zero, Vector2.one, new Vector2(0f, 0.5f));
		RectTransform rectTransform4 = (RectTransform)gameObject4.transform;
		rectTransform4.offsetMin = Vector2.zero;
		rectTransform4.offsetMax = Vector2.zero;
		_radiusFill = gameObject4.AddComponent<Image>();
		_radiusFill.color = ChipOn;
		_radiusFill.raycastTarget = false;
		_radiusText = MakeText(parent, font, fontMaterial, "", new Vector2(134f, -25f), new Vector2(66f, 20f), 14f);
		_radiusText.alignment = TextAlignmentOptions.Right;
		_radiusText.color = TextOff;
	}

	private static (Image, TMP_Text) MakeChip(RectTransform parent, TMP_FontAsset font, Material fontMaterial, string key, Vector2 position)
	{
		GameObject gameObject = NewRect("Chip", parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
		RectTransform rectTransform = (RectTransform)gameObject.transform;
		rectTransform.sizeDelta = new Vector2(160f, 26f);
		rectTransform.anchoredPosition = position;
		Image image = gameObject.AddComponent<Image>();
		image.color = ChipOff;
		image.raycastTarget = false;
		TMP_Text item = MakeText(rectTransform, font, fontMaterial, key, Vector2.zero, new Vector2(156f, 24f), 15f);
		return (image, item);
	}

	private static TMP_Text MakeText(RectTransform parent, TMP_FontAsset font, Material fontMaterial, string key, Vector2 position, Vector2 size, float fontSize)
	{
		GameObject gameObject = NewRect("Text", parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
		RectTransform rectTransform = (RectTransform)gameObject.transform;
		rectTransform.sizeDelta = size;
		rectTransform.anchoredPosition = position;
		gameObject.SetActive(value: false);
		TextMeshProUGUI textMeshProUGUI = gameObject.AddComponent<TextMeshProUGUI>();
		textMeshProUGUI.font = font;
		textMeshProUGUI.fontSharedMaterial = fontMaterial;
		textMeshProUGUI.fontSize = fontSize;
		textMeshProUGUI.enableAutoSizing = true;
		textMeshProUGUI.fontSizeMax = fontSize;
		textMeshProUGUI.fontSizeMin = Mathf.Max(7f, fontSize * 0.6f);
		textMeshProUGUI.alignment = TextAlignmentOptions.Center;
		textMeshProUGUI.textWrappingMode = TextWrappingModes.NoWrap;
		textMeshProUGUI.overflowMode = TextOverflowModes.Ellipsis;
		textMeshProUGUI.raycastTarget = false;
		textMeshProUGUI.text = (string.IsNullOrEmpty(key) ? "" : global::Localization.instance.Localize(key));
		gameObject.SetActive(value: true);
		return textMeshProUGUI;
	}

	private static GameObject NewRect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot)
	{
		GameObject gameObject = new GameObject(name, typeof(RectTransform));
		RectTransform rectTransform = (RectTransform)gameObject.transform;
		rectTransform.SetParent(parent, worldPositionStays: false);
		rectTransform.anchorMin = anchorMin;
		rectTransform.anchorMax = anchorMax;
		rectTransform.pivot = pivot;
		rectTransform.localScale = Vector3.one;
		return gameObject;
	}
}
