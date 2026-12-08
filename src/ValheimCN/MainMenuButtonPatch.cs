using System;
using System.Reflection;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace ValheimCN;

[HarmonyPatch(typeof(FejdStartup), "Awake")]
internal static class MainMenuButtonPatch
{
	private const string ButtonName = "ValheimCN_MenuButton";

	private const float AboveGap = 34f;

	private static void Postfix(FejdStartup __instance, GameObject ___m_menuList)
	{
		try
		{
			if (ValheimCNPlugin.CfgShowPanelButton == null || !ValheimCNPlugin.CfgShowPanelButton.Value || ___m_menuList == null)
			{
				return;
			}
			Button[] componentsInChildren = ___m_menuList.GetComponentsInChildren<Button>();
			if (componentsInChildren.Length == 0)
			{
				return;
			}
			Transform transform = ___m_menuList.transform;
			if (transform.Find("ValheimCN_MenuButton") != null)
			{
				return;
			}
			GameObject gameObject = UnityEngine.Object.Instantiate(componentsInChildren[0].gameObject, transform);
			gameObject.name = "ValheimCN_MenuButton";
			gameObject.transform.SetAsLastSibling();
			PlaceAboveFirst(gameObject, componentsInChildren);
			SetButtonText(gameObject, "英灵神殿MOD汉化");
			Button btn = gameObject.GetComponent<Button>();
			if (!(btn == null))
			{
				ClearPersistentCalls(btn);
				btn.onClick.RemoveAllListeners();
				btn.onClick.AddListener(() =>
				{
					Canvas componentInParent = btn.GetComponentInParent<Canvas>();
					CNPanel.OpenOn((componentInParent != null) ? componentInParent.gameObject : btn.gameObject);
				});
				ValheimCNPlugin.Log("已在主菜单「开始游戏」上方插入「英灵汉化」按钮。");
			}
		}
		catch (Exception ex)
		{
			ValheimCNPlugin.Warn("插入主菜单按钮失败：" + ex.Message);
		}
	}

	private static void PlaceAboveFirst(GameObject clone, Button[] buttons)
	{
		RectTransform rectTransform = null;
		for (int i = 0; i < buttons.Length; i++)
		{
			RectTransform rectTransform2 = (RectTransform)buttons[i].transform;
			if (rectTransform == null || rectTransform2.anchoredPosition.y > rectTransform.anchoredPosition.y)
			{
				rectTransform = rectTransform2;
			}
		}
		if (!(rectTransform == null))
		{
			((RectTransform)clone.transform).anchoredPosition = rectTransform.anchoredPosition + new Vector2(0f, rectTransform.sizeDelta.y + 34f);
		}
	}

	private static void SetButtonText(GameObject buttonObject, string text)
	{
		Text componentInChildren = buttonObject.GetComponentInChildren<Text>();
		if (componentInChildren != null)
		{
			componentInChildren.text = text;
			return;
		}
		TMP_Text componentInChildren2 = buttonObject.GetComponentInChildren<TMP_Text>();
		if (componentInChildren2 != null)
		{
			componentInChildren2.text = text;
		}
	}

	private static void ClearPersistentCalls(Button button)
	{
		try
		{
			object obj = typeof(UnityEventBase).GetField("m_PersistentCalls", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(button.onClick);
			obj?.GetType().GetMethod("Clear")?.Invoke(obj, null);
		}
		catch (Exception)
		{
		}
	}
}
