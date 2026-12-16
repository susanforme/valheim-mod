using System;
using System.Collections.Generic;
using System.Linq;
using Jotunn.Managers;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ImmersiveTrader.Quests;

internal static class QuestSkin
{
	private static bool ready;

	private static bool told;

	private static Sprite panelSprite;

	private static Image.Type panelType;

	private static Color panelColor;

	private static float panelPpu;

	private static Material panelMaterial;

	private static GameObject slotTemplate;

	private static Button buttonTemplate;

	internal static Color ButtonColor = new Color(1f, 0.63f, 0.235f, 1f);

	private static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();

	private static readonly Dictionary<string, Sprite> stateIcons = new Dictionary<string, Sprite>();

	internal static Color EdgeGold => new Color(1f, 0.72f, 0.28f, 0.95f);

	internal static bool Discover()
	{
		ready = false;
		InventoryGui instance = InventoryGui.instance;
		if (!instance || !instance.m_crafting)
		{
			return false;
		}
		try
		{
			List<Image> list = instance.m_crafting.GetComponentsInChildren<Image>(includeInactive: true).ToList();
			Transform parent = instance.m_crafting.parent;
			int num = 0;
			while (num < 3 && (bool)parent)
			{
				Image component = parent.GetComponent<Image>();
				if ((bool)component)
				{
					list.Add(component);
				}
				num++;
				parent = parent.parent;
			}
			bool flag = !told;
			told = true;
			if (flag)
			{
				foreach (Image item in list.Where((Image c) => c.sprite))
				{
					ImmersiveTrader.Plugin.Log.LogDebug("Quest skin candidate: '" + item.name + "' sprite '" + item.sprite.name + "' type " + item.type.ToString() + " size " + item.rectTransform.rect.size.ToString() + " color " + item.color.ToString());
				}
			}
			Image image = (from i in list
				where (bool)i.sprite && !Bad(i) && i.color.a > 0.5f
				orderby i.rectTransform.rect.width * i.rectTransform.rect.height descending
				select i).FirstOrDefault();
			if (image != null)
			{
				panelSprite = image.sprite;
				panelType = image.type;
				panelColor = image.color;
				panelPpu = image.pixelsPerUnitMultiplier;
				panelMaterial = image.material;
				if (flag)
				{
					Plugin.Instance.LoggerGarden("Quest skin: panel image '" + image.name + "' sprite '" + image.sprite.name + "' color " + image.color.ToString());
				}
			}
			slotTemplate = instance.m_recipeRequirementList.FirstOrDefault((GameObject g) => g);
			buttonTemplate = instance.m_craftButton;
			if ((bool)instance.m_recipeName)
			{
				QuestUi.Title = instance.m_recipeName.color;
			}
			if ((bool)instance.m_recipeDecription)
			{
				QuestUi.Body = instance.m_recipeDecription.color;
			}
			ready = image != null;
		}
		catch (Exception ex)
		{
			Plugin.Instance.LoggerGarden("Quest skin discovery failed: " + ex.Message);
		}
		return ready;
		static bool Bad(Image i)
		{
			string text = (i.name + " " + i.sprite.name).ToLowerInvariant();
			if (!text.Contains("darken") && !text.Contains("blob") && !text.Contains("shadow") && !text.Contains("glow") && !text.Contains("select") && !text.Contains("icon") && !text.Contains("scroll") && !text.Contains("handle") && !text.Contains("bar") && !text.Contains("highlight") && !text.Contains("button"))
			{
				return text.Contains("tab");
			}
			return true;
		}
	}

	private static bool Keep(Component c)
	{
		if (!(c is Graphic) && !(c is Selectable) && !(c is Mask) && !(c is RectMask2D) && !(c is LayoutGroup) && !(c is ContentSizeFitter) && !(c is LayoutElement))
		{
			return c is BaseMeshEffect;
		}
		return true;
	}

	private static void Strip(GameObject root)
	{
		foreach (MonoBehaviour item in root.GetComponentsInChildren<MonoBehaviour>(includeInactive: true).ToList())
		{
			if ((bool)item && !Keep(item))
			{
				UnityEngine.Object.DestroyImmediate(item);
			}
		}
		foreach (Selectable item2 in root.GetComponentsInChildren<Selectable>(includeInactive: true).ToList())
		{
			if ((bool)item2)
			{
				UnityEngine.Object.DestroyImmediate(item2);
			}
		}
	}

	internal static GameObject Panel(Transform parent, Vector2 size)
	{
		RectTransform rectTransform = QuestUi.Rect("IT_QuestWindow", parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size);
		Image image = rectTransform.gameObject.AddComponent<Image>();
		if (ready)
		{
			image.sprite = panelSprite;
			image.type = panelType;
			image.color = panelColor;
			image.pixelsPerUnitMultiplier = panelPpu;
			if ((bool)panelMaterial)
			{
				image.material = panelMaterial;
			}
		}
		else
		{
			image.color = new Color(0.25f, 0.17f, 0.1f, 0.97f);
		}
		return rectTransform.gameObject;
	}

	internal static Button Button(string name, Transform parent, Vector2 pos, Vector2 size, out Text label)
	{
		Button button2;
		if (ready && (bool)buttonTemplate)
		{
			Button button = buttonTemplate;
			GameObject gameObject = UnityEngine.Object.Instantiate(button.gameObject, parent, worldPositionStays: false);
			gameObject.name = name;
			gameObject.SetActive(value: true);
			ColorBlock colors = button.colors;
			Selectable.Transition transition = button.transition;
			SpriteState spriteState = button.spriteState;
			Strip(gameObject);
			Image component = gameObject.GetComponent<Image>();
			button2 = gameObject.AddComponent<Button>();
			button2.targetGraphic = component;
			button2.transition = transition;
			button2.colors = colors;
			button2.spriteState = spriteState;
			RectTransform rectTransform = (RectTransform)gameObject.transform;
			Vector2 anchorMin = (rectTransform.anchorMax = new Vector2(0f, 0f));
			rectTransform.anchorMin = anchorMin;
			rectTransform.pivot = new Vector2(0f, 0f);
			rectTransform.anchoredPosition = pos;
			rectTransform.sizeDelta = size;
			TMP_Text[] componentsInChildren = gameObject.GetComponentsInChildren<TMP_Text>(includeInactive: true);
			for (int i = 0; i < componentsInChildren.Length; i++)
			{
				componentsInChildren[i].gameObject.SetActive(value: false);
			}
			label = QuestUi.Label("Label", rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size, 24, ButtonColor, TextAnchor.MiddleCenter, outline: true);
			QuestUi.Stretch(label.rectTransform, 6f);
			label.verticalOverflow = VerticalWrapMode.Overflow;
		}
		else
		{
			RectTransform rectTransform2 = QuestUi.Rect(name, parent, Vector2.zero, Vector2.zero, pos, size);
			Image image = rectTransform2.gameObject.AddComponent<Image>();
			image.color = new Color(0.1f, 0.07f, 0.04f, 0.9f);
			button2 = rectTransform2.gameObject.AddComponent<Button>();
			button2.targetGraphic = image;
			label = QuestUi.Label("Label", rectTransform2, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size, 24, ButtonColor, TextAnchor.MiddleCenter, outline: true);
			QuestUi.Stretch(label.rectTransform, 6f);
			label.verticalOverflow = VerticalWrapMode.Overflow;
		}
		Sprite sprite = Find("selection_frame");
		RectTransform rectTransform3 = QuestUi.Rect("Edge", button2.transform, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
		QuestUi.Stretch(rectTransform3, -1f);
		Image image2 = rectTransform3.gameObject.AddComponent<Image>();
		image2.raycastTarget = false;
		image2.color = new Color(1f, 0.72f, 0.28f, 0.95f);
		if ((bool)sprite && sprite.border.sqrMagnitude > 0f)
		{
			image2.sprite = sprite;
			image2.type = Image.Type.Sliced;
		}
		else
		{
			image2.color = new Color(1f, 0.72f, 0.28f, 0f);
			Outline outline = rectTransform3.gameObject.AddComponent<Outline>();
			outline.effectColor = new Color(1f, 0.72f, 0.28f, 0.9f);
			outline.effectDistance = new Vector2(2f, -2f);
		}
		rectTransform3.SetAsFirstSibling();
		button2.onClick.AddListener(Click);
		return button2;
	}

	private static void Click()
	{
		GameObject gameObject = (ZNetScene.instance ? ZNetScene.instance.GetPrefab("sfx_gui_button") : null);
		if ((bool)gameObject && (bool)Utils.GetMainCamera())
		{
			UnityEngine.Object.Instantiate(gameObject, Utils.GetMainCamera().transform.position, Quaternion.identity);
		}
	}

	internal static void Slot(Transform parent, Vector2 pos, Sprite icon, string itemName, int amount, out Vector2 size, string amountText = null)
	{
		size = new Vector2(64f, 64f);
		if (ready && (bool)slotTemplate)
		{
			GameObject gameObject = UnityEngine.Object.Instantiate(slotTemplate, parent, worldPositionStays: false);
			gameObject.name = "Slot";
			gameObject.SetActive(value: true);
			Strip(gameObject);
			RectTransform rectTransform = (RectTransform)gameObject.transform;
			rectTransform.localScale = Vector3.one;
			if (slotTemplate.transform is RectTransform { rect: { width: >1f } } rectTransform2)
			{
				size = new Vector2(rectTransform2.rect.width, rectTransform2.rect.height);
			}
			Vector2 anchorMin = (rectTransform.anchorMax = new Vector2(0f, 1f));
			rectTransform.anchorMin = anchorMin;
			rectTransform.pivot = new Vector2(0f, 1f);
			rectTransform.anchoredPosition = pos;
			rectTransform.sizeDelta = size;
			Image image = gameObject.transform.Find("res_icon")?.GetComponent<Image>();
			if ((bool)image)
			{
				image.gameObject.SetActive(value: true);
				image.sprite = icon;
				image.color = Color.white;
				image.enabled = icon != null;
			}
			TMP_Text tMP_Text = gameObject.transform.Find("res_name")?.GetComponent<TMP_Text>();
			if ((bool)tMP_Text)
			{
				tMP_Text.gameObject.SetActive(value: true);
				tMP_Text.enabled = true;
				tMP_Text.text = itemName;
			}
			TMP_Text tMP_Text2 = gameObject.transform.Find("res_amount")?.GetComponent<TMP_Text>();
			if ((bool)tMP_Text2)
			{
				tMP_Text2.gameObject.SetActive(value: true);
				tMP_Text2.enabled = true;
				tMP_Text2.text = amountText ?? amount.ToString();
				tMP_Text2.color = Color.white;
			}
		}
		else
		{
			Image image2 = QuestUi.Box("Slot", parent, new Vector2(0f, 1f), new Vector2(0f, 1f), pos, size, new Color(0f, 0f, 0f, 0.45f));
			if (icon != null)
			{
				Image image3 = QuestUi.Box("Icon", image2.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(46f, 46f), Color.white);
				image3.sprite = icon;
				image3.preserveAspect = true;
			}
			QuestUi.Label("Amount", image2.transform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-4f, 2f), new Vector2(50f, 20f), 16, Color.white, TextAnchor.LowerRight, outline: true).text = amountText ?? amount.ToString();
		}
	}

	private static Sprite Find(string name)
	{
		if (sprites.TryGetValue(name, out Sprite value) && (bool)value)
		{
			return value;
		}
		try
		{
			value = GUIManager.Instance.GetSprite(name);
		}
		catch (Exception)
		{
			value = null;
		}
		sprites[name] = value;
		return value;
	}

	internal static Sprite Named(string name)
	{
		return Find(name);
	}

	internal static Image Inset(string name, Transform parent, Vector2 pos, Vector2 size, float alpha = 0.5f)
	{
		Vector2 vector = new Vector2(0f, 1f);
		Image image = QuestUi.Box(name, parent, vector, vector, pos, size, new Color(0f, 0f, 0f, alpha));
		image.raycastTarget = false;
		Sprite sprite = Find("item_background");
		if ((bool)sprite && sprite.border.sqrMagnitude > 0f)
		{
			image.sprite = sprite;
			image.type = Image.Type.Sliced;
		}
		return image;
	}

	internal static void Braid(Transform parent, Vector2 pos, Vector2 size)
	{
		Sprite sprite = Find("BraidLineHorisontalMedium");
		if ((bool)sprite)
		{
			Vector2 vector = new Vector2(0.5f, 1f);
			Image image = QuestUi.Box("Braid", parent, vector, vector, pos, size, new Color(1f, 1f, 1f, 0.55f));
			image.sprite = sprite;
			image.preserveAspect = false;
			image.raycastTarget = false;
		}
	}

	internal static void Frame(RectTransform row)
	{
		Sprite sprite = Find("selection_frame");
		if ((bool)sprite && !(sprite.border.sqrMagnitude <= 0f))
		{
			RectTransform rectTransform = QuestUi.Rect("Frame", row, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
			QuestUi.Stretch(rectTransform);
			Image image = rectTransform.gameObject.AddComponent<Image>();
			image.sprite = sprite;
			image.type = Image.Type.Sliced;
			image.color = new Color(1f, 0.78f, 0.4f, 0.9f);
			image.raycastTarget = false;
		}
	}

	internal static void Edge(RectTransform box, Color colour)
	{
		Sprite sprite = Find("selection_frame");
		RectTransform rectTransform = QuestUi.Rect("Edge", box, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
		QuestUi.Stretch(rectTransform, -1f);
		Image image = rectTransform.gameObject.AddComponent<Image>();
		image.raycastTarget = false;
		image.color = colour;
		if ((bool)sprite && sprite.border.sqrMagnitude > 0f)
		{
			image.sprite = sprite;
			image.type = Image.Type.Sliced;
			return;
		}
		image.color = new Color(colour.r, colour.g, colour.b, 0f);
		Outline outline = rectTransform.gameObject.AddComponent<Outline>();
		outline.effectColor = colour;
		outline.effectDistance = new Vector2(2f, -2f);
	}

	internal static void Mark(Transform parent, Vector2 pos, float side, bool done, bool dot, float alpha)
	{
		Vector2 vector = new Vector2(0f, 1f);
		Vector2 vector2 = new Vector2(0.5f, 0.5f);
		Sprite sprite = Find("checkbox");
		Sprite sprite2 = Find("checkbox_marker");
		Image image = QuestUi.Box("Mark", parent, vector, vector, pos, new Vector2(side, side), sprite ? new Color(1f, 1f, 1f, alpha) : new Color(0f, 0f, 0f, 0.45f * alpha));
		image.raycastTarget = false;
		if ((bool)sprite)
		{
			image.sprite = sprite;
		}
		if (done || dot)
		{
			float num;
			if (done)
			{
				num = (((bool)sprite && (bool)sprite2) ? side : (side * 0.7f));
			}
			else
			{
				num = side * 0.55f;
			}
			Image image2 = QuestUi.Box("Fill", image.transform, vector2, vector2, Vector2.zero, new Vector2(num, num), done ? QuestUi.Green : QuestUi.Orange);
			image2.raycastTarget = false;
			if ((bool)sprite2)
			{
				image2.sprite = sprite2;
			}
		}
	}

	internal static void Stars(Transform parent, int level)
	{
		Vector2 vector = new Vector2(1f, 1f);
		level = Mathf.Clamp(level, 0, 5);
		TMP_FontAsset tMP_AveriaSansLibre = GUIManager.Instance.TMP_AveriaSansLibre;
		if (tMP_AveriaSansLibre == null)
		{
			QuestUi.Label("Stars", parent, vector, vector, new Vector2(-8f, -6f), new Vector2(60f, 20f), 14, QuestUi.Title, TextAnchor.MiddleRight, outline: true).text = level + " / 5";
			return;
		}
		TextMeshProUGUI textMeshProUGUI = QuestUi.Tmp(QuestUi.Rect("Stars", parent, vector, vector, new Vector2(-8f, -5f), new Vector2(100f, 22f)).gameObject, tMP_AveriaSansLibre);
		textMeshProUGUI.fontSize = 17f;
		textMeshProUGUI.alignment = TextAlignmentOptions.MidlineRight;
		textMeshProUGUI.raycastTarget = false;
		textMeshProUGUI.enableWordWrapping = false;
		textMeshProUGUI.richText = true;
		textMeshProUGUI.text = "<color=#" + QuestUi.Hex(QuestUi.Title) + ">" + new string('★', level) + "</color><color=#6E6A62>" + new string('☆', 5 - level) + "</color>";
	}

	internal static void StateIcon(Transform row, string resource, string words)
	{
		if (!stateIcons.TryGetValue(resource, out Sprite value) || !value)
		{
			Dictionary<string, Sprite> dictionary = stateIcons;
			string resource2 = "ImmersiveTrader.Assets." + resource + ".png";
			string spriteName = "ImmersiveTrader" + resource;
			string missing = "Quest log icon " + resource + " missing; the row shows words.";
			value = (dictionary[resource] = EmbeddedAssets.LoadSprite(resource2, spriteName, null, missing));
		}
		Vector2 vector = new Vector2(1f, 0.5f);
		if (value == null)
		{
			QuestUi.Label("Standing", row, vector, vector, new Vector2(-8f, 0f), new Vector2(96f, 20f), 13, QuestUi.Grey, TextAnchor.MiddleRight, outline: true).text = words;
			return;
		}
		Image image = QuestUi.Box("Standing", row, vector, vector, new Vector2(-10f, 0f), new Vector2(30f, 30f), new Color(0.78f, 0.75f, 0.7f, 0.9f));
		image.sprite = value;
		image.preserveAspect = true;
		image.raycastTarget = false;
	}

	internal static void Dump(Terminal context)
	{
		InventoryGui instance = InventoryGui.instance;
		if (!instance || !instance.m_crafting)
		{
			context.AddString("Open a world first.");
			return;
		}
		int num = 0;
		Graphic[] componentsInChildren = instance.m_crafting.GetComponentsInChildren<Graphic>(includeInactive: true);
		foreach (Graphic graphic in componentsInChildren)
		{
			string text = graphic.name;
			Transform parent = graphic.transform.parent;
			while ((bool)parent && parent != instance.m_crafting.parent)
			{
				text = parent.name + "/" + text;
				parent = parent.parent;
			}
			string text2 = ((graphic is Image image && (bool)image.sprite) ? Tr.F(" sprite={0} type={1}", image.sprite.name, image.type) : "");
			Plugin.Instance.LoggerGarden("UIDUMP " + text + " [" + graphic.GetType().Name + "] rect=" + graphic.rectTransform.rect.size.ToString() + " color=" + graphic.color.ToString() + text2);
			num++;
		}
		context.AddString("Dumped " + num + " graphics to the BepInEx log (UIDUMP).");
	}
}
