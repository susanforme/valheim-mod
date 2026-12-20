using System;
using System.Collections.Generic;
using System.Globalization;
using Jotunn.Managers;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Common;

internal static class ConfigUI
{
	internal class ConfigUIInputGuard : MonoBehaviour
	{
		private bool held;

		internal void Hold()
		{
			if (!held)
			{
				held = true;
				PushInputBlock();
			}
		}

		public void OnDestroy()
		{
			if (held)
			{
				held = false;
				PopInputBlock();
			}
		}
	}

	internal const float RowHeight = 34f;

	internal const float SubRowHeight = 26f;

	internal const float RowGap = 4f;

	internal const float CloseXSize = 28f;

	private static int inputBlockDepth;

	internal static void PushInputBlock()
	{
		if (!(Player.m_localPlayer == null))
		{
			inputBlockDepth++;
			if (inputBlockDepth == 1)
			{
				GUIManager.BlockInput(state: true);
			}
		}
	}

	internal static void PopInputBlock()
	{
		if (inputBlockDepth > 0)
		{
			inputBlockDepth--;
			if (inputBlockDepth == 0)
			{
				GUIManager.BlockInput(state: false);
			}
		}
	}

	internal static GameObject NewUI(string name, Transform parent, params Type[] components)
	{
		GameObject gameObject = new GameObject(name, components)
		{
			layer = 5
		};
		if (gameObject.GetComponent<RectTransform>() == null)
		{
			gameObject.AddComponent<RectTransform>();
		}
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		return gameObject;
	}

	internal static GameObject NewRect(string name, Transform parent, float x, float y, float w, float h)
	{
		GameObject gameObject = NewUI(name, parent, typeof(RectTransform));
		RectTransform rectTransform = (RectTransform)gameObject.transform;
		rectTransform.anchorMin = new Vector2(0f, 1f);
		rectTransform.anchorMax = new Vector2(0f, 1f);
		rectTransform.pivot = new Vector2(0f, 1f);
		rectTransform.sizeDelta = new Vector2(w, h);
		rectTransform.anchoredPosition = new Vector2(x, 0f - y);
		return gameObject;
	}

	internal static GameObject NewRow(Transform parent, float width, float height)
	{
		return NewRect("Row", parent, 0f, 0f, width, height);
	}

	internal static GameObject NewLayoutRow(Transform content, float width, float height)
	{
		GameObject gameObject = NewUI("LayoutRow", content, typeof(RectTransform), typeof(LayoutElement));
		RectTransform rectTransform = (RectTransform)gameObject.transform;
		rectTransform.anchorMin = new Vector2(0f, 1f);
		rectTransform.anchorMax = new Vector2(0f, 1f);
		rectTransform.pivot = new Vector2(0f, 1f);
		rectTransform.sizeDelta = new Vector2(width, height);
		LayoutElement component = gameObject.GetComponent<LayoutElement>();
		component.minHeight = height;
		component.preferredHeight = height;
		component.minWidth = width;
		component.preferredWidth = width;
		return gameObject;
	}

	internal static void LayoutColumn(List<GameObject> rows, float x, float startY, float gap = 4f)
	{
		float num = startY;
		foreach (GameObject row in rows)
		{
			if (!(row == null) && row.activeSelf)
			{
				RectTransform rectTransform = (RectTransform)row.transform;
				rectTransform.anchoredPosition = new Vector2(x, 0f - num);
				num += rectTransform.sizeDelta.y + gap;
			}
		}
	}

	internal static void PositionRow(GameObject row, float x, float y)
	{
		if (!(row == null))
		{
			((RectTransform)row.transform).anchoredPosition = new Vector2(x, 0f - y);
		}
	}

	internal static GameObject CreatePanel(string title, float w, float h, out Transform body)
	{
		GameObject gameObject = GUIManager.Instance.CreateWoodpanel(GUIManager.CustomGUIFront.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 0f), w, h, true);
		gameObject.AddComponent<ConfigUIInputGuard>().Hold();
		AddText(gameObject.transform, 0f, 16f, w, 34f, title, 22, TextAnchor.MiddleCenter, GUIManager.Instance.ValheimYellow);
		body = gameObject.transform;
		return gameObject;
	}

	internal static GameObject CreateScroll(Transform parent, float x, float y, float w, float h, out Transform content, out float contentWidth)
	{
		GameObject gameObject = NewRect("ScrollHolder", parent, x, y, w, h);
		GameObject gameObject2 = GUIManager.Instance.CreateScrollView(gameObject.transform, showHorizontalScrollbar: false, showVerticalScrollbar: true, 8f, 4f, GUIManager.Instance.ValheimScrollbarHandleColorBlock, new Color(0f, 0f, 0f, 0.5f), w, h);
		content = gameObject2.transform.Find("Scroll View/Viewport/Content");
		contentWidth = w - 16f;
		ScrollRect componentInChildren = gameObject2.GetComponentInChildren<ScrollRect>();
		if (componentInChildren != null)
		{
			componentInChildren.scrollSensitivity = 200f;
		}
		return gameObject2;
	}

	internal static string L(string text)
	{
		if (string.IsNullOrEmpty(text))
		{
			return "";
		}
		if (Localization.instance == null)
		{
			return text;
		}
		return Localization.instance.Localize(Common.EpicText.Display(text));
	}

	internal static string L(string token, string english)
	{
		string text = L(token);
		if (text.Length == 0 || text == token || text == "[" + token.TrimStart(new char[1] { '$' }) + "]")
		{
			return EpicText.Display(english);
		}
		return text;
	}

	internal static Text AddText(Transform parent, float x, float y, float w, float h, string text, int fontSize, TextAnchor anchor, Color? color = null)
	{
		GameObject gameObject = GUIManager.Instance.CreateText(L(text), parent, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(x, 0f - y), GUIManager.Instance.AveriaSerifBold, fontSize, color ?? GUIManager.Instance.ValheimBeige, outline: true, Color.black, w, h, addContentSizeFitter: false);
		RectTransform rectTransform = (RectTransform)gameObject.transform;
		rectTransform.pivot = new Vector2(0f, 1f);
		rectTransform.anchoredPosition = new Vector2(x, 0f - y);
		Text component = gameObject.GetComponent<Text>();
		component.alignment = anchor;
		component.horizontalOverflow = HorizontalWrapMode.Wrap;
		component.verticalOverflow = VerticalWrapMode.Truncate;
		return component;
	}

	internal static GameObject AddHeaderRow(Transform parent, float colWidth, string text, TextAnchor anchor = TextAnchor.MiddleLeft)
	{
		GameObject gameObject = NewRow(parent, colWidth, 34f);
		AddText(gameObject.transform, 0f, 0f, colWidth, 34f, text, 18, anchor, GUIManager.Instance.ValheimYellow);
		return gameObject;
	}

	internal static GameObject AddTextRow(Transform parent, float colWidth, float height, string text, int fontSize, Color color, TextAnchor anchor = TextAnchor.UpperLeft)
	{
		GameObject gameObject = NewRow(parent, colWidth, height);
		AddText(gameObject.transform, 0f, 0f, colWidth, height, text, fontSize, anchor, color);
		return gameObject;
	}

	internal static GameObject AddSpacerRow(Transform parent, float colWidth, float height)
	{
		return NewRow(parent, colWidth, height);
	}

	internal static GameObject AddDividerRow(Transform parent, float colWidth, float height = 12f)
	{
		GameObject gameObject = NewRow(parent, colWidth, height);
		GameObject gameObject2 = NewUI("Divider", gameObject.transform, typeof(Image));
		RectTransform rectTransform = (RectTransform)gameObject2.transform;
		rectTransform.anchorMin = new Vector2(0f, 1f);
		rectTransform.anchorMax = new Vector2(0f, 1f);
		rectTransform.pivot = new Vector2(0f, 1f);
		rectTransform.sizeDelta = new Vector2(colWidth, 2f);
		rectTransform.anchoredPosition = new Vector2(0f, 0f - height * 0.5f);
		Image component = gameObject2.GetComponent<Image>();
		component.color = new Color(0.6f, 0.5f, 0.35f, 0.6f);
		component.raycastTarget = false;
		return gameObject;
	}

	internal static void SetMessages(Text target, IList<string> errors, IList<string> warnings)
	{
		if (target == null)
		{
			return;
		}
		List<string> list = new List<string>();
		if (errors != null)
		{
			foreach (string error in errors)
			{
				list.Add("<color=#F87171>" + error + "</color>");
			}
		}
		if (warnings != null)
		{
			foreach (string warning in warnings)
			{
				list.Add("<color=#FBBF24>" + warning + "</color>");
			}
		}
		target.text = string.Join("\n", list.ToArray());
	}

	internal static void ClickSoundOnly(GameObject button)
	{
		ButtonSfx component = button.GetComponent<ButtonSfx>();
		if (component != null)
		{
			component.m_selectSfxPrefab = null;
		}
	}

	internal static GameObject AddButton(Transform parent, float x, float y, float w, string text, UnityAction onClick, float h = 40f)
	{
		GameObject gameObject = GUIManager.Instance.CreateButton(L(text), parent, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(x, 0f - y), w, h);
		ClickSoundOnly(gameObject);
		RectTransform rectTransform = (RectTransform)gameObject.transform;
		rectTransform.pivot = new Vector2(0f, 1f);
		rectTransform.anchoredPosition = new Vector2(x, 0f - y);
		if (onClick != null)
		{
			gameObject.GetComponent<Button>().onClick.AddListener(onClick);
		}
		return gameObject;
	}

	internal static GameObject AddCloseX(Transform panel, float panelWidth, UnityAction onClick)
	{
		return AddButton(panel, panelWidth - 28f - 16f, 12f, 28f, "X", onClick, 28f);
	}

	internal static Toggle AddToggle(Transform parent, float x, float y, float size, bool value, Action<bool> onChange)
	{
		GameObject gameObject = GUIManager.Instance.CreateToggle(parent, size, size);
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		RectTransform rectTransform = (RectTransform)gameObject.transform;
		rectTransform.localScale = Vector3.one;
		rectTransform.anchorMin = new Vector2(0f, 1f);
		rectTransform.anchorMax = new Vector2(0f, 1f);
		rectTransform.pivot = new Vector2(0f, 1f);
		rectTransform.anchoredPosition = new Vector2(x, 0f - y);
		Toggle component = gameObject.GetComponent<Toggle>();
		component.isOn = value;
		if (onChange != null)
		{
			component.onValueChanged.AddListener((bool b) =>
			{
				onChange(b);
			});
		}
		return component;
	}

	internal static GameObject AddToggleRow(Transform parent, float colWidth, float labelW, string label, bool value, Action<bool> onChange, bool toggleOnLeft = false)
	{
		GameObject gameObject = NewRow(parent, colWidth, 34f);
		float x = (toggleOnLeft ? 0f : (labelW + 6f));
		float x2 = (toggleOnLeft ? 34f : 0f);
		AddText(gameObject.transform, x2, 0f, labelW, 34f, label, 15, TextAnchor.MiddleLeft);
		AddToggle(gameObject.transform, x, 3f, 26f, value, onChange);
		return gameObject;
	}

	internal static string Fmt(float v, bool whole)
	{
		if (!whole)
		{
			return v.ToString("0.00", CultureInfo.InvariantCulture);
		}
		return ((int)Mathf.Round(v)).ToString(CultureInfo.InvariantCulture);
	}

	internal static Slider BuildSlider(Transform parent, float x, float y, float width, float min, float max, float value, bool wholeNumbers)
	{
		GameObject gameObject = NewUI("Slider", parent, typeof(RectTransform), typeof(Slider));
		RectTransform rectTransform = (RectTransform)gameObject.transform;
		rectTransform.anchorMin = new Vector2(0f, 1f);
		rectTransform.anchorMax = new Vector2(0f, 1f);
		rectTransform.pivot = new Vector2(0f, 1f);
		rectTransform.sizeDelta = new Vector2(width, 20f);
		rectTransform.anchoredPosition = new Vector2(x, 0f - y);
		GameObject gameObject2 = NewUI("Background", gameObject.transform, typeof(Image));
		RectTransform rectTransform2 = (RectTransform)gameObject2.transform;
		rectTransform2.anchorMin = new Vector2(0f, 0.25f);
		rectTransform2.anchorMax = new Vector2(1f, 0.75f);
		rectTransform2.sizeDelta = Vector2.zero;
		rectTransform2.anchoredPosition = Vector2.zero;
		gameObject2.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.6f);
		GameObject gameObject3 = NewUI("Fill Area", gameObject.transform, typeof(RectTransform));
		RectTransform rectTransform3 = (RectTransform)gameObject3.transform;
		rectTransform3.anchorMin = new Vector2(0f, 0.25f);
		rectTransform3.anchorMax = new Vector2(1f, 0.75f);
		rectTransform3.sizeDelta = new Vector2(-20f, 0f);
		rectTransform3.anchoredPosition = Vector2.zero;
		GameObject gameObject4 = NewUI("Fill", gameObject3.transform, typeof(Image));
		RectTransform rectTransform4 = (RectTransform)gameObject4.transform;
		rectTransform4.sizeDelta = new Vector2(10f, 0f);
		gameObject4.GetComponent<Image>().color = new Color(0.7f, 0.6f, 0.4f, 0.9f);
		GameObject gameObject5 = NewUI("Handle Slide Area", gameObject.transform, typeof(RectTransform));
		RectTransform rectTransform5 = (RectTransform)gameObject5.transform;
		rectTransform5.anchorMin = Vector2.zero;
		rectTransform5.anchorMax = Vector2.one;
		rectTransform5.sizeDelta = new Vector2(-20f, 0f);
		rectTransform5.anchoredPosition = Vector2.zero;
		GameObject gameObject6 = NewUI("Handle", gameObject5.transform, typeof(Image));
		RectTransform rectTransform6 = (RectTransform)gameObject6.transform;
		rectTransform6.sizeDelta = new Vector2(20f, 0f);
		Image component = gameObject6.GetComponent<Image>();
		component.sprite = GUIManager.Instance.GetSprite("checkbox_marker");
		component.type = Image.Type.Sliced;
		Slider component2 = gameObject.GetComponent<Slider>();
		component2.fillRect = rectTransform4;
		component2.handleRect = rectTransform6;
		component2.targetGraphic = component;
		component2.direction = Slider.Direction.LeftToRight;
		component2.minValue = min;
		component2.maxValue = max;
		component2.wholeNumbers = wholeNumbers;
		component2.value = Mathf.Clamp(value, min, max);
		GUIManager.Instance.ApplySliderStyle(component2);
		return component2;
	}

	internal static GameObject AddSliderRow(Transform parent, float colWidth, float labelW, float sliderW, float valueW, string label, float min, float max, float value, bool wholeNumbers, Action<float> onChange)
	{
		GameObject gameObject = NewRow(parent, colWidth, 34f);
		AddText(gameObject.transform, 0f, 0f, labelW, 34f, label, 15, TextAnchor.MiddleLeft);
		Slider slider = BuildSlider(gameObject.transform, labelW, 7f, sliderW, min, max, value, wholeNumbers);
		float x = labelW + sliderW + 10f;
		GameObject gameObject2 = GUIManager.Instance.CreateInputField(gameObject.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(x, -3f), wholeNumbers ? InputField.ContentType.IntegerNumber : InputField.ContentType.DecimalNumber, null, 15, valueW, 28f);
		RectTransform rectTransform = (RectTransform)gameObject2.transform;
		rectTransform.pivot = new Vector2(0f, 1f);
		rectTransform.anchoredPosition = new Vector2(x, -3f);
		InputField box = gameObject2.GetComponent<InputField>();
		box.SetTextWithoutNotify(Fmt(slider.value, wholeNumbers));
		slider.onValueChanged.AddListener((float v) =>
		{
			if (wholeNumbers)
			{
				v = Mathf.Round(v);
			}
			box.SetTextWithoutNotify(Fmt(v, wholeNumbers));
			onChange?.Invoke(v);
		});
		box.onEndEdit.AddListener((string str) =>
		{
			if (!float.TryParse(str.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var result))
			{
				result = slider.value;
			}
			result = Mathf.Clamp(result, min, max);
			if (wholeNumbers)
			{
				result = Mathf.Round(result);
			}
			box.SetTextWithoutNotify(Fmt(result, wholeNumbers));
			if (slider.value != result)
			{
				slider.value = result;
			}
			else
			{
				onChange?.Invoke(result);
			}
		});
		return gameObject;
	}

	internal static InputField AddTextField(Transform parent, float x, float y, float w, string value, Action<string> onCommit, InputField.ContentType contentType = InputField.ContentType.Standard, string placeholder = null, int charLimit = 0)
	{
		GameObject gameObject = GUIManager.Instance.CreateInputField(parent, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(x, 0f - y), contentType, placeholder, 15, w, 28f);
		RectTransform rectTransform = (RectTransform)gameObject.transform;
		rectTransform.pivot = new Vector2(0f, 1f);
		rectTransform.anchoredPosition = new Vector2(x, 0f - y);
		InputField component = gameObject.GetComponent<InputField>();
		if (charLimit > 0)
		{
			component.characterLimit = charLimit;
		}
		component.SetTextWithoutNotify(value ?? "");
		if (onCommit != null)
		{
			component.onEndEdit.AddListener((string s) =>
			{
				onCommit(s);
			});
		}
		return component;
	}

	internal static GameObject AddTextFieldRow(Transform parent, float colWidth, float labelW, float fieldW, string label, string value, Action<string> onCommit, string placeholder = null, int charLimit = 0)
	{
		GameObject gameObject = NewRow(parent, colWidth, 34f);
		AddText(gameObject.transform, 0f, 0f, labelW, 34f, label, 15, TextAnchor.MiddleLeft);
		AddTextField(gameObject.transform, labelW + 6f, 3f, fieldW, value, onCommit, InputField.ContentType.Standard, placeholder, charLimit);
		return gameObject;
	}

	internal static GameObject AddEnumCycleRow(Transform parent, float colWidth, float labelW, float ctrlW, string label, string[] options, int currentIndex, Action<int> onChange)
	{
		GameObject gameObject = NewRow(parent, colWidth, 34f);
		AddText(gameObject.transform, 0f, 0f, labelW, 34f, label, 15, TextAnchor.MiddleLeft);
		int idx = Mathf.Clamp(currentIndex, 0, Math.Max(0, options.Length - 1));
		GameObject gameObject2 = GUIManager.Instance.CreateButton((options.Length != 0) ? options[idx] : "", gameObject.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(labelW + 6f, -2f), ctrlW, 28f);
		ClickSoundOnly(gameObject2);
		RectTransform rectTransform = (RectTransform)gameObject2.transform;
		rectTransform.pivot = new Vector2(0f, 1f);
		rectTransform.anchoredPosition = new Vector2(labelW + 6f, -2f);
		Text caption = gameObject2.GetComponentInChildren<Text>();
		gameObject2.GetComponent<Button>().onClick.AddListener(() =>
		{
			if (options.Length != 0)
			{
				idx = (idx + 1) % options.Length;
				caption.text = options[idx];
				onChange?.Invoke(idx);
			}
		});
		return gameObject;
	}

	internal static GameObject AddEnumFlagsRow(Transform parent, float colWidth, float labelW, string label, string[] names, Func<int, bool> isOn, Action<int, bool> set)
	{
		GameObject gameObject = NewRow(parent, colWidth, 34f);
		AddText(gameObject.transform, 0f, 0f, labelW, 34f, label, 15, TextAnchor.MiddleLeft);
		float num = labelW + 6f;
		for (int i = 0; i < names.Length; i++)
		{
			int index = i;
			AddToggle(gameObject.transform, num, 4f, 22f, isOn(index), (bool on) =>
			{
				set(index, on);
			});
			AddText(gameObject.transform, num + 26f, 0f, 90f, 34f, names[index], 13, TextAnchor.MiddleLeft);
			num += 120f;
		}
		return gameObject;
	}

	internal static GameObject AddPickerRow(Transform parent, float colWidth, float labelW, float ctrlW, string label, string current, Func<IList<string>> options, Action<string> onPick, Func<string, bool> isKnown = null)
	{
		GameObject gameObject = NewRow(parent, colWidth, 34f);
		AddText(gameObject.transform, 0f, 0f, labelW, 34f, label, 15, TextAnchor.MiddleLeft);
		float num = ctrlW - 40f;
		InputField field = AddTextField(gameObject.transform, labelW + 6f, 3f, num, current, (string s) =>
		{
			onPick?.Invoke(s);
		});
		Text marker = AddText(gameObject.transform, labelW + 6f + num + 44f, 0f, 20f, 34f, "", 15, TextAnchor.MiddleLeft, new Color(0.98f, 0.75f, 0.14f));
		Action refreshMarker = () =>
		{
			bool flag = isKnown != null && !string.IsNullOrEmpty(field.text) && !isKnown(field.text);
			marker.text = (flag ? "!" : "");
		};
		refreshMarker();
		field.onEndEdit.AddListener((string _) =>
		{
			refreshMarker();
		});
		AddButton(gameObject.transform, labelW + 6f + num + 4f, 3f, 34f, "...", () =>
		{
			string title = label;
			IList<string> options2;
			if (options == null)
			{
				IList<string> list = new List<string>();
				options2 = list;
			}
			else
			{
				options2 = options();
			}
			ConfigUIPicker.ShowPicker(title, options2, field.text, (string picked) =>
			{
				field.SetTextWithoutNotify(picked);
				refreshMarker();
				onPick?.Invoke(picked);
			});
		}, 28f);
		return gameObject;
	}

	internal static GameObject AddStringListEditor(Transform content, float width, string label, List<string> items, Action onChanged, Func<IList<string>> options = null, Func<string, bool> isKnown = null)
	{
		GameObject gameObject = NewLayoutRow(content, width, 26f);
		AddText(gameObject.transform, 0f, 0f, width - 90f, 26f, label, 14, TextAnchor.MiddleLeft, GUIManager.Instance.ValheimOrange);
		AddButton(gameObject.transform, width - 84f, 0f, 80f, L("$piece_smelter_add", "Add"), () =>
		{
			items.Add("");
			onChanged?.Invoke();
		}, 24f);
		for (int num = 0; num < items.Count; num++)
		{
			int index = num;
			GameObject gameObject2 = NewLayoutRow(content, width, 26f);
			InputField field = AddTextField(gameObject2.transform, 12f, 0f, width - 92f, items[index], (string s) =>
			{
				items[index] = s;
			});
			Text marker = AddText(gameObject2.transform, width - 74f, 0f, 16f, 26f, "", 14, TextAnchor.MiddleLeft, new Color(0.98f, 0.75f, 0.14f));
			Action refreshMarker = () =>
			{
				bool flag = isKnown != null && !string.IsNullOrEmpty(field.text) && !isKnown(field.text);
				marker.text = (flag ? "!" : "");
			};
			refreshMarker();
			field.onEndEdit.AddListener((string _) =>
			{
				refreshMarker();
			});
			if (options != null)
			{
				AddButton(gameObject2.transform, width - 56f, 0f, 26f, "...", () =>
				{
					ConfigUIPicker.ShowPicker(label, options(), field.text, (string picked) =>
					{
						field.SetTextWithoutNotify(picked);
						items[index] = picked;
						refreshMarker();
					});
				}, 24f);
			}
			AddButton(gameObject2.transform, width - 26f, 0f, 24f, "x", () =>
			{
				items.RemoveAt(index);
				onChanged?.Invoke();
			}, 24f);
		}
		return gameObject;
	}
}
