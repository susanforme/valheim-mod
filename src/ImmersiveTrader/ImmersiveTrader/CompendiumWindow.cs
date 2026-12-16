using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Bootstrap;
using HarmonyLib;
using ImmersiveTrader.Quests;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ImmersiveTrader;

internal static class CompendiumWindow
{
	private struct Topic
	{
		internal string Title;

		internal string Text;
	}

	private sealed class GamepadKeys : MonoBehaviour
	{
		private float wait;

		private void Update()
		{
			if (wait > 0f)
			{
				wait -= Time.unscaledDeltaTime;
			}
			else
			{
				if (!ZInput.IsExclusiveGamepadActive())
				{
					return;
				}
				float joyRightStickY = ZInput.GetJoyRightStickY();
				float joyLeftStickY = ZInput.GetJoyLeftStickY();
				if (ZInput.GetButtonDown("JoyDPadLeft"))
				{
					ShowTab(tab - 1);
				}
				else if (ZInput.GetButtonDown("JoyDPadRight"))
				{
					ShowTab(tab + 1);
				}
				else if ((ZInput.GetButtonDown("JoyDPadDown") || joyLeftStickY > 0.1f) && picked < Rows.Count - 1)
				{
					Step(1);
				}
				else if ((ZInput.GetButtonDown("JoyDPadUp") || joyLeftStickY < -0.1f) && picked > 0)
				{
					Step(-1);
				}
				else
				{
					if (!(textScroll != null) || !(Mathf.Abs(joyRightStickY) > 0.1f))
					{
						return;
					}
					textScroll.verticalNormalizedPosition = Mathf.Clamp01(textScroll.verticalNormalizedPosition - joyRightStickY * 2f * Time.unscaledDeltaTime);
				}
				wait = 0.1f;
			}
		}

		private void Step(int by)
		{
			Pick(picked + by);
			if (!(listScroll == null) && Rows.Count >= 2)
			{
				float num = listContent.rect.height - listScroll.viewport.rect.height;
				if (!(num <= 0f))
				{
					float value = (float)picked * 37f - (listScroll.viewport.rect.height - 34f) / 2f;
					listContent.anchoredPosition = new Vector2(0f, Mathf.Clamp(value, 0f, num));
				}
			}
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "OnOpenTexts")]
	internal static class OpenPatch
	{
		private static bool Prefix(InventoryGui __instance)
		{
			if (Runeheim || !Player.m_localPlayer || __instance.m_textsDialog == null || HiddenByAnother(__instance.m_textsDialog))
			{
				return true;
			}
			try
			{
				Open(__instance);
				return false;
			}
			catch (Exception ex)
			{
				Plugin.Log.LogWarning("Compendium: our window could not be shown, the game's one is used: " + ex);
				Restore();
				return true;
			}
		}
	}

	[HarmonyPatch(typeof(TextsDialog), "Setup")]
	internal static class VanillaPatch
	{
		private static void Prefix()
		{
			Restore();
		}
	}

	private const float W = 1100f;

	private const float H = 700f;

	private const float ListW = 280f;

	private const float RowH = 34f;

	private const float Pad = 28f;

	private const float Head = 128f;

	private const int Valheim = 0;

	private const int Manual = 1;

	private const int Mods = 2;

	private static GameObject? root;

	private static RectTransform? panel;

	private static RectTransform? listContent;

	private static RectTransform? textContent;

	private static ScrollRect? listScroll;

	private static ScrollRect? textScroll;

	private static TextMeshProUGUI? topicTitle;

	private static TextMeshProUGUI? body;

	private static TextsDialog? dialog;

	private static readonly List<GameObject> Switched = new List<GameObject>();

	private static readonly List<Topic>[] Pages = new List<Topic>[3]
	{
		new List<Topic>(),
		new List<Topic>(),
		new List<Topic>()
	};

	private static readonly List<(Image face, GameObject frame, TextMeshProUGUI label)> Rows = new List<(Image, GameObject, TextMeshProUGUI)>();

	private static readonly Button?[] Tabs = new Button[3];

	private static readonly Text?[] TabLabels = new Text[3];

	private static readonly string?[] LastTopic = new string[3];

	private static int tab;

	private static int picked;

	private static Color rowColour = Color.white;

	private static bool Runeheim => Chainloader.PluginInfos.ContainsKey("daytreee.runeheimui");

	private static bool HiddenByAnother(TextsDialog texts)
	{
		CanvasGroup component = texts.GetComponent<CanvasGroup>();
		if (component != null)
		{
			return component.alpha < 0.01f;
		}
		return false;
	}

	private static void Open(InventoryGui gui)
	{
		dialog = gui.m_textsDialog;
		dialog.gameObject.SetActive(value: true);
		Collect();
		foreach (Transform item in dialog.transform)
		{
			if (!(item.gameObject == root) && item.gameObject.activeSelf)
			{
				item.gameObject.SetActive(value: false);
				Switched.Add(item.gameObject);
			}
		}
		if (root == null || root.transform.parent != dialog.transform)
		{
			Build();
		}
		root.SetActive(value: true);
		root.transform.SetAsLastSibling();
		Place();
		ShowTab(tab);
		if (gui.m_uiGroups.Length > 2)
		{
			AccessTools.Method(typeof(InventoryGui), "SetActiveGroup", new Type[2]
			{
				typeof(UIGroupHandler),
				typeof(bool)
			})?.Invoke(gui, new object[2]
			{
				gui.m_uiGroups[2],
				true
			});
		}
	}

	private static void Restore()
	{
		foreach (GameObject item in Switched)
		{
			if (item != null)
			{
				item.SetActive(value: true);
			}
		}
		Switched.Clear();
		if (root != null)
		{
			root.SetActive(value: false);
		}
	}

	private static void Collect()
	{
		List<Topic>[] pages = Pages;
		for (int i = 0; i < pages.Length; i++)
		{
			pages[i].Clear();
		}
		List<TextsDialog.TextInfo> list = (List<TextsDialog.TextInfo>)AccessTools.Field(typeof(TextsDialog), "m_texts").GetValue(dialog);
		foreach (TextsDialog.TextInfo item in list)
		{
			if (item.m_listElement != null)
			{
				UnityEngine.Object.Destroy(item.m_listElement);
			}
		}
		list.Clear();
		try
		{
			AccessTools.Method(typeof(TextsDialog), "UpdateTextsList").Invoke(dialog, null);
			foreach (TextsDialog.TextInfo item2 in list)
			{
				if (!item2.m_topic.StartsWith("IT: ", StringComparison.Ordinal))
				{
					Pages[0].Add(new Topic
					{
						Title = Localization.instance.Localize(item2.m_topic),
						Text = Localization.instance.Localize(item2.m_text)
					});
				}
			}
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning("Compendium: the game's texts could not be read: " + ex.Message);
		}
		list.Clear();
		foreach (KeyValuePair<string, string> item3 in Compendium.Manual())
		{
			Pages[1].Add(new Topic
			{
				Title = item3.Key,
				Text = item3.Value
			});
		}
		foreach (KeyValuePair<string, string> item4 in Compendium.ModList())
		{
			Pages[2].Add(new Topic
			{
				Title = item4.Key,
				Text = item4.Value
			});
		}
	}

	private static void Build()
	{
		QuestSkin.Discover();
		new Vector2(0f, 1f);
		Vector2 vector = new Vector2(0.5f, 0.5f);
		root = QuestUi.Box("IT_Compendium", dialog.transform, vector, vector, Vector2.zero, new Vector2(6000f, 4000f), new Color(0f, 0f, 0f, 0.45f)).gameObject;
		root.AddComponent<GamepadKeys>();
		GameObject gameObject = QuestSkin.Panel(root.transform, new Vector2(1100f, 700f));
		gameObject.name = "Panel";
		panel = (RectTransform)gameObject.transform;
		TMP_Text tMP_Text = dialog.m_elementPrefab.GetComponentsInChildren<TMP_Text>(includeInactive: true).FirstOrDefault((TMP_Text t) => t.name == "name");
		rowColour = ((tMP_Text != null) ? tMP_Text.color : dialog.m_textArea.color);
		TextMeshProUGUI textMeshProUGUI = Words("Heading", panel, new Vector2(28f, -16f), new Vector2(320f, 40f), dialog.m_textAreaTopic, 32f, TextAlignmentOptions.MidlineLeft);
		string text = Localization.instance.Localize("$inventory_texts");
		textMeshProUGUI.text = (text.StartsWith("[", StringComparison.Ordinal) ? "Compendium" : text);
		topicTitle = Words("Topic", panel, new Vector2(324f, -16f), new Vector2(748f, 40f), dialog.m_textAreaTopic, 26f, TextAlignmentOptions.MidlineRight);
		QuestSkin.Braid(panel, new Vector2(0f, -56f), new Vector2(1044f, 14f));
		string[] array = new string[3]
		{
			"Valheim",
			"Immersive Trader",
			Tr.T("Mods")
		};
		for (int num = 0; num < 3; num++)
		{
			int index = num;
			Tabs[num] = QuestSkin.Button("Tab" + num, panel, new Vector2(28f + (float)num * 228f, 582f), new Vector2(220f, 42f), out Text label);
			TabLabels[num] = label;
			label.text = array[num];
			label.fontSize = 20;
			Tabs[num].onClick.AddListener(() =>
			{
				ShowTab(index);
			});
		}
		float num2 = 498f;
		QuestSkin.Inset("ListBox", panel, new Vector2(28f, -128f), new Vector2(280f, num2), 0.35f);
		listScroll = QuestUi.Scroll("List", panel, new Vector2(34f, -134f), new Vector2(272f, num2 - 12f), out RectTransform content, 3f);
		listContent = content;
		listScroll.scrollSensitivity = 150f;
		float num3 = 324f;
		float num4 = 1100f - num3 - 28f;
		QuestSkin.Inset("TextBox", panel, new Vector2(num3, -128f), new Vector2(num4, num2), 0.55f);
		textScroll = QuestUi.Scroll("Text", panel, new Vector2(num3 + 16f, -140f), new Vector2(num4 - 20f, num2 - 24f), out RectTransform content2, 0f);
		textContent = content2;
		GameObject gameObject2 = new GameObject("Body", typeof(RectTransform));
		gameObject2.layer = root.layer;
		gameObject2.transform.SetParent(textContent, worldPositionStays: false);
		body = QuestUi.Tmp(gameObject2, dialog.m_textArea.font);
		Dress(body, dialog.m_textArea, 18f);
		body.alignment = TextAlignmentOptions.TopLeft;
		body.textWrappingMode = TextWrappingModes.Normal;
		body.richText = true;
		Button button = QuestSkin.Button("Close", panel, new Vector2(440f, 18f), new Vector2(220f, 42f), out Text label2);
		label2.text = Tr.T("Close");
		label2.fontSize = 20;
		button.onClick.AddListener(() =>
		{
			dialog.OnClose();
		});
	}

	private static TextMeshProUGUI Words(string name, Transform parent, Vector2 pos, Vector2 size, TMP_Text like, float points, TextAlignmentOptions align)
	{
		Vector2 vector = new Vector2(0f, 1f);
		TextMeshProUGUI textMeshProUGUI = QuestUi.Tmp(QuestUi.Rect(name, parent, vector, vector, pos, size).gameObject, like.font);
		Dress(textMeshProUGUI, like, points);
		textMeshProUGUI.alignment = align;
		textMeshProUGUI.textWrappingMode = TextWrappingModes.NoWrap;
		textMeshProUGUI.overflowMode = TextOverflowModes.Ellipsis;
		return textMeshProUGUI;
	}

	private static void Dress(TextMeshProUGUI words, TMP_Text like, float points)
	{
		words.fontSharedMaterial = like.fontSharedMaterial;
		words.color = like.color;
		words.fontSize = points;
		words.raycastTarget = false;
	}

	private static void Place()
	{
		Canvas componentInParent = dialog.GetComponentInParent<Canvas>();
		if (!(componentInParent == null) && !(root == null) && !(panel == null))
		{
			RectTransform rectTransform = (RectTransform)componentInParent.rootCanvas.transform;
			root.transform.position = rectTransform.TransformPoint(rectTransform.rect.center);
			float num = Mathf.Min(1f, rectTransform.rect.width / 1140f, rectTransform.rect.height / 740f);
			panel.localScale = Vector3.one * num;
		}
	}

	private static void ShowTab(int index)
	{
		tab = Mathf.Clamp(index, 0, 2);
		for (int i = 0; i < 3; i++)
		{
			Transform transform = Tabs[i].transform.Find("Edge");
			if (transform != null)
			{
				transform.gameObject.SetActive(i == tab);
			}
			TabLabels[i].color = ((i == tab) ? QuestSkin.ButtonColor : new Color(0.72f, 0.68f, 0.6f, 1f));
		}
		foreach (Transform item in listContent)
		{
			UnityEngine.Object.Destroy(item.gameObject);
		}
		listContent.DetachChildren();
		Rows.Clear();
		List<Topic> list = Pages[tab];
		for (int j = 0; j < list.Count; j++)
		{
			Row(j, list[j].Title);
		}
		listContent.anchoredPosition = Vector2.zero;
		int b = list.FindIndex((Topic t) => t.Title == LastTopic[tab]);
		Pick(Mathf.Max(0, b));
	}

	private static void Row(int index, string title)
	{
		RectTransform rectTransform = QuestUi.Rect("Row", listContent, new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, new Vector2(258f, 34f));
		rectTransform.gameObject.AddComponent<LayoutElement>().preferredHeight = 34f;
		Image image = rectTransform.gameObject.AddComponent<Image>();
		image.color = Color.clear;
		Button button = rectTransform.gameObject.AddComponent<Button>();
		button.targetGraphic = image;
		button.transition = Selectable.Transition.None;
		button.onClick.AddListener(() =>
		{
			Pick(index);
		});
		TextMeshProUGUI textMeshProUGUI = Words("Name", rectTransform, Vector2.zero, Vector2.zero, dialog.m_textArea, 17f, TextAlignmentOptions.MidlineLeft);
		QuestUi.Stretch(textMeshProUGUI.rectTransform);
		textMeshProUGUI.rectTransform.offsetMin = new Vector2(10f, 0f);
		textMeshProUGUI.rectTransform.offsetMax = new Vector2(-6f, 0f);
		textMeshProUGUI.text = title;
		QuestSkin.Frame(rectTransform);
		Transform transform = rectTransform.Find("Frame");
		if (transform == null)
		{
			transform = QuestUi.Rect("Frame", rectTransform, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
		}
		Rows.Add((image, transform.gameObject, textMeshProUGUI));
	}

	private static void Pick(int index)
	{
		List<Topic> list = Pages[tab];
		if (list.Count == 0)
		{
			topicTitle.text = "";
			body.text = "";
			return;
		}
		picked = Mathf.Clamp(index, 0, list.Count - 1);
		for (int i = 0; i < Rows.Count; i++)
		{
			bool flag = i == picked;
			Rows[i].face.color = (flag ? new Color(1f, 0.63f, 0.235f, 0.18f) : Color.clear);
			Rows[i].frame.SetActive(flag);
			Rows[i].label.color = (flag ? QuestSkin.ButtonColor : rowColour);
		}
		Topic topic = list[picked];
		LastTopic[tab] = topic.Title;
		topicTitle.text = topic.Title;
		body.text = topic.Text;
		Canvas.ForceUpdateCanvases();
		textContent.anchoredPosition = Vector2.zero;
	}
}
