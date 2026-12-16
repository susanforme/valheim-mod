using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace HypnoCode;

internal sealed class HubFold
{
	private const float Speed = 5f;

	internal HashSet<string> open;

	internal string key;

	internal RectTransform rows;

	internal RectTransform mark;

	internal LayoutElement body;

	internal CanvasGroup fade;

	internal float shut;

	internal float wide;

	private float at;

	internal void Toggle()
	{
		if (!open.Remove(key))
		{
			open.Add(key);
		}
	}

	internal void Snap()
	{
		at = (open.Contains(key) ? 1f : 0f);
		Apply();
	}

	internal void Tick()
	{
		if (!(body == null))
		{
			at = Mathf.MoveTowards(at, open.Contains(key) ? 1f : 0f, Time.unscaledDeltaTime * 5f);
			Apply();
		}
	}

	private void Apply()
	{
		float num = Mathf.SmoothStep(0f, 1f, at);
		mark.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(shut, wide, num));
		bool flag = at > 0f;
		if (body.gameObject.activeSelf != flag)
		{
			body.gameObject.SetActive(flag);
		}
		if (flag)
		{
			float num2 = LayoutUtility.GetPreferredHeight(rows) * num;
			if (Mathf.Abs(body.preferredHeight - num2) > 0.5f || body.preferredHeight < 0f)
			{
				LayoutElement layoutElement = body;
				float preferredHeight = (body.minHeight = num2);
				layoutElement.preferredHeight = preferredHeight;
			}
			fade.alpha = num;
			CanvasGroup canvasGroup = fade;
			bool interactable = (fade.blocksRaycasts = at > 0.6f);
			canvasGroup.interactable = interactable;
		}
	}
}
