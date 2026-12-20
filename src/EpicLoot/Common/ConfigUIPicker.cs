using System;
using System.Collections.Generic;
using Jotunn.Managers;
using UnityEngine;
using UnityEngine.UI;

namespace Common;

internal static class ConfigUIPicker
{
	private const float PanelW = 420f;

	private const float PanelH = 520f;

	private const float RowH = 30f;

	private const int MaxRows = 400;

	private static GameObject overlay;

	internal static bool IsOpen => overlay != null;

	internal static void ShowPicker(string title, IList<string> options, string current, Action<string> onPick)
	{
		Close();
		if (GUIManager.Instance == null || GUIManager.CustomGUIFront == null)
		{
			return;
		}
		List<string> all = new List<string>();
		if (options != null)
		{
			foreach (string option in options)
			{
				if (!string.IsNullOrEmpty(option))
				{
					all.Add(option);
				}
			}
		}
		all.Sort(StringComparer.OrdinalIgnoreCase);
		overlay = ConfigUI.NewUI("ConfigUIPickerOverlay", GUIManager.CustomGUIFront.transform, typeof(Image));
		RectTransform rectTransform = (RectTransform)overlay.transform;
		rectTransform.anchorMin = Vector2.zero;
		rectTransform.anchorMax = Vector2.one;
		rectTransform.offsetMin = Vector2.zero;
		rectTransform.offsetMax = Vector2.zero;
		overlay.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.35f);
		Button button = overlay.AddComponent<Button>();
		button.transition = Selectable.Transition.None;
		button.onClick.AddListener(Close);
		overlay.AddComponent<ConfigUI.ConfigUIInputGuard>().Hold();
		GameObject gameObject = GUIManager.Instance.CreateWoodpanel(overlay.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 0f), 420f, 520f, true);
		ConfigUI.AddText(gameObject.transform, 0f, 14f, 420f, 30f, title, 18, TextAnchor.MiddleCenter, GUIManager.Instance.ValheimYellow);
		InputField inputField = ConfigUI.AddTextField(gameObject.transform, 16f, 52f, 320f, "", null, InputField.ContentType.Standard, ConfigUI.L("$menu_filter", "Filter") + "...");
		ConfigUI.AddButton(gameObject.transform, 344f, 52f, 60f, ConfigUI.L("$menu_close", "Close"), Close, 28f);
		ConfigUI.CreateScroll(gameObject.transform, 16f, 92f, 388f, 404f, out var content, out var contentW);
		if (content == null)
		{
			return;
		}
		Action<string> rebuild = null;
		rebuild = (string needle) =>
		{
			foreach (Transform item in content)
			{
				UnityEngine.Object.Destroy(item.gameObject);
			}
			int num = 0;
			foreach (string item2 in all)
			{
				if (string.IsNullOrEmpty(needle) || item2.IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0)
				{
					if (num >= 400)
					{
						break;
					}
					num++;
					string picked = item2;
					ConfigUI.AddButton(ConfigUI.NewLayoutRow(content, contentW, 30f).transform, 0f, 0f, contentW, picked, () =>
					{
						Close();
						onPick?.Invoke(picked);
					}, 28f);
				}
			}
			if (num == 0)
			{
				ConfigUI.AddText(ConfigUI.NewLayoutRow(content, contentW, 30f).transform, 4f, 0f, contentW, 30f, ConfigUI.L("$modquickconfig_no_matches", "No matches"), 14, TextAnchor.MiddleLeft);
			}
			else if (num >= 400)
			{
				GameObject gameObject2 = ConfigUI.NewLayoutRow(content, contentW, 30f);
				ConfigUI.AddText(text: ConfigUI.L("$modquickconfig_more_matches", "... $1 more, type to narrow").Replace("$1", (all.Count - num).ToString()), parent: gameObject2.transform, x: 4f, y: 0f, w: contentW, h: 30f, fontSize: 13, anchor: TextAnchor.MiddleLeft);
			}
		};
		inputField.onValueChanged.AddListener((string needle) =>
		{
			rebuild(needle);
		});
		rebuild("");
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
