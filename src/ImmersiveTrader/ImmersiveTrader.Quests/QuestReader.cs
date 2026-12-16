using Jotunn.Managers;
using UnityEngine;
using UnityEngine.UI;

namespace ImmersiveTrader.Quests;

internal static class QuestReader
{
	private const float W = 600f;

	private const float H = 520f;

	private const float IconSize = 36f;

	private const float IconGap = 8f;

	private const float TitleMax = 506f;

	private static GameObject root;

	private static Image sheet;

	private static Image icon;

	private static RectTransform panel;

	private static Text title;

	private static Text body;

	private static ScrollRect scroll;

	private static Image picture;

	private static LayoutElement pictureSize;

	private static bool blocked;

	internal static bool IsOpen
	{
		get
		{
			if ((bool)root)
			{
				return root.activeSelf;
			}
			return false;
		}
	}

	internal static bool Show(string name, string text, Sprite drawing = null)
	{
		if (!Player.m_localPlayer || GUIManager.CustomGUIFront == null || GUIManager.IsHeadless() || string.IsNullOrEmpty(text))
		{
			return false;
		}
		if (!root)
		{
			Build();
		}
		if (!root)
		{
			return false;
		}
		bool isOpen = QuestWindow.IsOpen;
		sheet.color = new Color(0f, 0f, 0f, isOpen ? 0.65f : 0f);
		title.text = name ?? "";
		body.text = text;
		picture.sprite = drawing;
		picture.gameObject.SetActive(drawing != null);
		if (drawing != null)
		{
			LayoutElement layoutElement = pictureSize;
			float preferredHeight = (pictureSize.minHeight = 520f * drawing.rect.height / drawing.rect.width);
			layoutElement.preferredHeight = preferredHeight;
		}
		if (icon.sprite == null)
		{
			ItemDrop itemDrop = ((!(ObjectDB.instance != null)) ? null : ObjectDB.instance.GetItemPrefab("IT_MikiLetter")?.GetComponent<ItemDrop>());
			if (itemDrop != null)
			{
				icon.sprite = itemDrop.m_itemData.GetIcon();
			}
		}
		icon.enabled = icon.sprite != null;
		float num2 = (icon.enabled ? 44f : 0f);
		float num3 = Mathf.Min(title.preferredWidth, 506f);
		title.rectTransform.anchoredPosition = new Vector2(num2 / 2f, -16f);
		icon.rectTransform.anchoredPosition = new Vector2(num2 / 2f - num3 / 2f - 8f - 18f, -16f);
		panel.localScale = Vector3.one * QuestUi.Scale();
		root.SetActive(value: true);
		root.transform.SetAsLastSibling();
		LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.content);
		scroll.verticalNormalizedPosition = 1f;
		if (!isOpen && !blocked)
		{
			blocked = true;
			GUIManager.BlockInput(state: true);
			Cursor.visible = true;
			Cursor.lockState = CursorLockMode.None;
		}
		return true;
	}

	internal static void Hide()
	{
		if (!IsOpen)
		{
			return;
		}
		root.SetActive(value: false);
		if (blocked)
		{
			blocked = false;
			if (!QuestWindow.IsOpen)
			{
				GUIManager.BlockInput(state: false);
				Cursor.visible = false;
				Cursor.lockState = CursorLockMode.Locked;
			}
		}
	}

	private static void Build()
	{
		Vector2 vector = new Vector2(0.5f, 0.5f);
		Vector2 vector2 = new Vector2(0.5f, 1f);
		Vector2 vector3 = new Vector2(0f, 1f);
		sheet = QuestUi.Box("IT_QuestReader", GUIManager.CustomGUIFront.transform, vector, vector, Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0f));
		QuestUi.Stretch(sheet.rectTransform);
		sheet.raycastTarget = true;
		root = sheet.gameObject;
		panel = (RectTransform)QuestSkin.Panel(root.transform, new Vector2(600f, 520f)).transform;
		icon = QuestUi.Box("Icon", panel, vector2, new Vector2(0.5f, 1f), new Vector2(0f, -16f), new Vector2(36f, 36f), Color.white);
		icon.preserveAspect = true;
		icon.raycastTarget = false;
		title = QuestUi.Label("Title", panel, vector2, vector2, new Vector2(0f, -16f), new Vector2(506f, 36f), 27, QuestUi.Title, TextAnchor.MiddleCenter, outline: true);
		title.resizeTextForBestFit = true;
		title.resizeTextMaxSize = title.fontSize;
		title.resizeTextMinSize = 14;
		RectTransform rectTransform = QuestSkin.Inset("Box", panel, new Vector2(24f, -62f), new Vector2(552f, 380f)).rectTransform;
		scroll = QuestUi.Scroll("Text", rectTransform, Vector2.zero, Vector2.zero, out RectTransform content, 0f);
		scroll.scrollSensitivity = 150f;
		RectTransform rectTransform2 = (RectTransform)scroll.transform;
		QuestUi.Stretch(rectTransform2);
		rectTransform2.offsetMin = new Vector2(14f, 8f);
		rectTransform2.offsetMax = new Vector2(-4f, -8f);
		scroll.GetComponent<Image>().raycastTarget = true;
		picture = QuestUi.Box("Picture", content, vector3, vector3, Vector2.zero, Vector2.zero, Color.white);
		picture.preserveAspect = true;
		picture.raycastTarget = false;
		pictureSize = picture.gameObject.AddComponent<LayoutElement>();
		picture.gameObject.SetActive(value: false);
		body = QuestUi.Label("Body", content, vector3, vector3, Vector2.zero, Vector2.zero, 18, QuestUi.Body, TextAnchor.UpperLeft, outline: false, bold: false);
		Button button = QuestSkin.Button("ReaderClose", panel, new Vector2(197.5f, 18f), new Vector2(205f, 46f), out Text label);
		label.text = Tr.T("Close");
		button.onClick.AddListener(Hide);
		root.SetActive(value: false);
	}
}
