using BepInEx.Configuration;
using Common;
using Jotunn.Managers;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EpicLoot.QuickConfig;

internal static class QuickConfigTooltip
{
	internal class TooltipTarget : MonoBehaviour, IPointerEnterHandler, IEventSystemHandler, IPointerExitHandler
	{
		internal string Text;

		public void OnPointerEnter(PointerEventData eventData)
		{
			Show(this);
		}

		public void OnPointerExit(PointerEventData eventData)
		{
			Hide(this);
		}

		public void OnDisable()
		{
			Hide(this);
		}
	}

	private class TooltipFollower : MonoBehaviour
	{
		public void Update()
		{
			Reposition();
		}
	}

	private const float MaxWidth = 360f;

	private const float Padding = 10f;

	private const float CursorGap = 18f;

	private static GameObject root;

	private static Text label;

	private static RectTransform rect;

	private static TooltipTarget active;

	internal static GameObject Attach(GameObject target, string text)
	{
		if (target == null || string.IsNullOrEmpty(text))
		{
			return target;
		}
		if (target.GetComponent<Graphic>() == null)
		{
			Image image = target.AddComponent<Image>();
			image.color = new Color(0f, 0f, 0f, 0f);
			image.raycastTarget = true;
		}
		TooltipTarget tooltipTarget = target.GetComponent<TooltipTarget>();
		if (tooltipTarget == null)
		{
			tooltipTarget = target.AddComponent<TooltipTarget>();
		}
		tooltipTarget.Text = text;
		return target;
	}

	internal static string Of(ConfigEntryBase entry)
	{
		if (entry == null)
		{
			return "";
		}
		var tag = ConfigDrawHelpers.GetAttributes(entry);
		return Compose(tag?.DispName ?? entry.Definition?.Key, tag?.Description ?? entry.Description?.Description);
	}

	internal static string Text(string key, string description)
	{
		return Compose(key, description);
	}

	private static string Compose(string key, string description)
	{
		key = EpicText.Display(key);
		description = QuickConfigureTool.L(description);
		if (string.IsNullOrEmpty(description))
		{
			if (!string.IsNullOrEmpty(key))
			{
				return key;
			}
			return "";
		}
		if (string.IsNullOrEmpty(key))
		{
			return description;
		}
		return "<color=#FFCB6B>" + key + "</color>\n" + description;
	}

	internal static void Show(TooltipTarget target)
	{
		if (!(target == null) && !string.IsNullOrEmpty(target.Text))
		{
			EnsureRoot();
			if (!(root == null))
			{
				active = target;
				label.text = target.Text;
				Layout();
				root.SetActive(value: true);
				root.transform.SetAsLastSibling();
				Reposition();
			}
		}
	}

	internal static void Hide(TooltipTarget target)
	{
		if (!(active != target))
		{
			active = null;
			if (root != null)
			{
				root.SetActive(value: false);
			}
		}
	}

	internal static void Close()
	{
		active = null;
		if (root != null)
		{
			Object.Destroy(root);
		}
		root = null;
		label = null;
		rect = null;
	}

	private static void EnsureRoot()
	{
		if (!(root != null) && GUIManager.Instance != null && !(GUIManager.CustomGUIFront == null))
		{
			root = ConfigUI.NewUI("EpicLootQuickConfigTooltip", GUIManager.CustomGUIFront.transform, typeof(Image));
			rect = (RectTransform)root.transform;
			RectTransform rectTransform = rect;
			Vector2 anchorMin = (rect.anchorMax = new Vector2(0.5f, 0.5f));
			rectTransform.anchorMin = anchorMin;
			rect.pivot = new Vector2(0f, 1f);
			Image component = root.GetComponent<Image>();
			component.color = new Color(0.06f, 0.05f, 0.04f, 0.96f);
			component.raycastTarget = false;
			label = ConfigUI.AddText(root.transform, 10f, 10f, 340f, 20f, "", 14, TextAnchor.UpperLeft, GUIManager.Instance.ValheimBeige);
			label.raycastTarget = false;
			root.AddComponent<TooltipFollower>();
			root.SetActive(value: false);
		}
	}

	private static void Layout()
	{
		float num = Mathf.Min(340f, label.preferredWidth);
		label.rectTransform.sizeDelta = new Vector2(num, 20f);
		float preferredHeight = label.preferredHeight;
		label.rectTransform.sizeDelta = new Vector2(num, preferredHeight);
		rect.sizeDelta = new Vector2(num + 20f, preferredHeight + 20f);
	}

	private static void Reposition()
	{
		if (root == null || !root.activeSelf)
		{
			return;
		}
		RectTransform rectTransform = root.transform.parent as RectTransform;
		if (rectTransform == null)
		{
			return;
		}
		Canvas componentInParent = rectTransform.GetComponentInParent<Canvas>();
		Camera cam = ((componentInParent != null && componentInParent.renderMode != RenderMode.ScreenSpaceOverlay) ? componentInParent.worldCamera : null);
		if (RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, Input.mousePosition, cam, out var localPoint))
		{
			Vector2 sizeDelta = QuickConfigTooltip.rect.sizeDelta;
			Rect rect = rectTransform.rect;
			float num = localPoint.x + 18f;
			float num2 = localPoint.y - 18f;
			if (num + sizeDelta.x > rect.xMax)
			{
				num = localPoint.x - 18f - sizeDelta.x;
			}
			if (num2 - sizeDelta.y < rect.yMin)
			{
				num2 = localPoint.y + 18f + sizeDelta.y;
			}
			QuickConfigTooltip.rect.anchoredPosition = new Vector2(Mathf.Clamp(num, rect.xMin, Mathf.Max(rect.xMin, rect.xMax - sizeDelta.x)), Mathf.Clamp(num2, Mathf.Min(rect.yMax, rect.yMin + sizeDelta.y), rect.yMax));
		}
	}
}
