using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace EpicLoot.QuickConfig;

internal static class QuickConfigUi
{
	internal static Transform FindChild(Transform root, string name)
	{
		if (root == null || string.IsNullOrEmpty(name))
		{
			return null;
		}
		Queue<Transform> queue = new Queue<Transform>();
		foreach (Transform item3 in root)
		{
			queue.Enqueue(item3);
		}
		while (queue.Count > 0)
		{
			Transform transform = queue.Dequeue();
			if (transform.name == name)
			{
				return transform;
			}
			foreach (Transform item4 in transform)
			{
				queue.Enqueue(item4);
			}
		}
		return null;
	}

	internal static T FindComponent<T>(Transform root, string name) where T : Component
	{
		Transform transform = FindChild(root, name);
		if (!(transform != null))
		{
			return null;
		}
		return transform.GetComponent<T>();
	}

	internal static TMP_Text TextAt(Transform root, string name)
	{
		Transform transform = FindChild(root, name);
		if (!(transform != null))
		{
			return null;
		}
		return transform.GetComponentInChildren<TMP_Text>(includeInactive: true);
	}

	internal static TMP_Text CaptionOf(Component widget)
	{
		if (!(widget != null))
		{
			return null;
		}
		return widget.GetComponentInChildren<TMP_Text>(includeInactive: true);
	}

	internal static void SetCaption(Component widget, string text)
	{
		TMP_Text tMP_Text = CaptionOf(widget);
		if (tMP_Text != null)
		{
			tMP_Text.text = QuickConfigureTool.L(text);
		}
	}

	internal static void Stretch(GameObject go)
	{
		if (!(go == null) && go.transform is RectTransform rectTransform)
		{
			rectTransform.anchorMin = Vector2.zero;
			rectTransform.anchorMax = Vector2.one;
			rectTransform.offsetMin = Vector2.zero;
			rectTransform.offsetMax = Vector2.zero;
			rectTransform.localScale = Vector3.one;
		}
	}

	internal static void LocalizeTexts(GameObject root)
	{
		if (root == null)
		{
			return;
		}
		TMP_Text[] componentsInChildren = root.GetComponentsInChildren<TMP_Text>(includeInactive: true);
		foreach (TMP_Text tMP_Text in componentsInChildren)
		{
			if (tMP_Text.text != null && tMP_Text.text.StartsWith("$"))
			{
				tMP_Text.text = QuickConfigureTool.L(tMP_Text.text);
			}
		}
	}

	internal static void Wire(Button button, UnityAction onClick)
	{
		if (!(button == null))
		{
			button.onClick.RemoveAllListeners();
			button.onClick.AddListener(onClick);
		}
	}
}
