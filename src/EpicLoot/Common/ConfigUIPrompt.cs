using System;
using Jotunn.Managers;
using UnityEngine;
using UnityEngine.UI;

namespace Common;

internal static class ConfigUIPrompt
{
	private const float PanelW = 460f;

	private static GameObject overlay;

	internal static void Show(string title, string label, string initial, string warning, Action<string> onAccept)
	{
		Close();
		if (GUIManager.Instance != null && !(GUIManager.CustomGUIFront == null))
		{
			bool flag = !string.IsNullOrEmpty(warning);
			float num = (flag ? 96f : 0f);
			float height = 190f + num;
			overlay = ConfigUI.NewUI("ConfigUIPromptOverlay", GUIManager.CustomGUIFront.transform, typeof(Image));
			RectTransform rectTransform = (RectTransform)overlay.transform;
			rectTransform.anchorMin = Vector2.zero;
			rectTransform.anchorMax = Vector2.one;
			rectTransform.offsetMin = Vector2.zero;
			rectTransform.offsetMax = Vector2.zero;
			overlay.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.45f);
			overlay.AddComponent<ConfigUI.ConfigUIInputGuard>().Hold();
			GameObject gameObject = GUIManager.Instance.CreateWoodpanel(overlay.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 0f), 460f, height, true);
			ConfigUI.AddText(gameObject.transform, 0f, 14f, 460f, 30f, title, 18, TextAnchor.MiddleCenter, GUIManager.Instance.ValheimYellow);
			float num2 = 56f;
			if (flag)
			{
				ConfigUI.AddText(gameObject.transform, 20f, num2, 420f, num - 8f, warning, 13, TextAnchor.UpperLeft, new Color(0.98f, 0.75f, 0.14f));
				num2 += num;
			}
			ConfigUI.AddText(gameObject.transform, 20f, num2, 120f, 28f, label, 15, TextAnchor.MiddleLeft);
			InputField field = ConfigUI.AddTextField(gameObject.transform, 140f, num2, 300f, initial, null, InputField.ContentType.Standard, null, 64);
			num2 += 46f;
			ConfigUI.AddButton(gameObject.transform, 20f, num2, 190f, ConfigUI.L("$menu_cancel", "Cancel"), Close, 34f);
			ConfigUI.AddButton(gameObject.transform, 250f, num2, 190f, ConfigUI.L("$menu_ok", "OK"), () =>
			{
				string text = field.text;
				Close();
				onAccept?.Invoke(text);
			}, 34f);
			field.Select();
			field.ActivateInputField();
		}
	}

	internal static void Close()
	{
		if (!(overlay == null))
		{
			UnityEngine.Object.Destroy(overlay);
			overlay = null;
		}
	}
}
