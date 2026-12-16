using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BepInEx.Configuration;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using Valheim.SettingsGui;

namespace HypnoCode;

internal static class HubSettings
{
	private const string Key = "HypnoCode.Hub.Settings.v1";

	private const string TabTitle = "Hypnogoogic Mods";

	private static Dictionary<string, object> State
	{
		get
		{
			if (AppDomain.CurrentDomain.GetData("HypnoCode.Hub.Settings.v1") is Dictionary<string, object> result)
			{
				return result;
			}
			Dictionary<string, object> dictionary = new Dictionary<string, object>
			{
				["mods"] = new List<object[]>(),
				["patched"] = false
			};
			AppDomain.CurrentDomain.SetData("HypnoCode.Hub.Settings.v1", dictionary);
			return dictionary;
		}
	}

	internal static List<object[]> Mods => (List<object[]>)State["mods"];

	internal static void Register(string id, string name, Func<List<object[]>> categories, Func<ConfigEntryBase, bool> locked, Func<ConfigEntryBase, string> note, Action beforeApply, Action afterApply)
	{
		if (Mods.All((object[] m) => (string)m[0] != id))
		{
			Mods.Add(new object[7] { id, name, categories, locked, note, beforeApply, afterApply });
		}
		if (!(bool)State["patched"])
		{
			MethodInfo methodInfo = AccessTools.Method(typeof(Settings), "Awake");
			if (!(methodInfo == null))
			{
				new Harmony("p0kahontazz.hypnocode.hub").Patch(methodInfo, new HarmonyMethod(typeof(HubSettings), "BeforeSettingsAwake"));
				State["patched"] = true;
			}
		}
	}

	private static void BeforeSettingsAwake(Settings __instance)
	{
		try
		{
			Attach(__instance);
		}
		catch (Exception ex)
		{
			Debug.LogWarning("Hypnogoogic Mods: the settings tab could not be added: " + ex);
		}
	}

	private static void Attach(Settings settings)
	{
		TabHandler componentInChildren = settings.GetComponentInChildren<TabHandler>();
		if (componentInChildren == null || Mods.Count == 0)
		{
			return;
		}
		List<TabHandler.Tab> tabs = componentInChildren.m_tabs;
		List<TabHandler.Tab> list = tabs.Where((TabHandler.Tab t) => t.m_button != null && t.m_page != null).ToList();
		GameplaySettings game;
		if (list.Count != 0)
		{
			TabHandler.Tab tab = list.FirstOrDefault((TabHandler.Tab t) => t.m_button.gameObject.activeSelf && t.m_button.transform.Find("KeyHint") == null) ?? list[0];
			TabHandler.Tab tab2 = list.LastOrDefault((TabHandler.Tab t) => t.m_button.gameObject.activeSelf) ?? list[list.Count - 1];
			TMP_Text componentInChildren2 = tab.m_button.GetComponentInChildren<TMP_Text>(includeInactive: true);
			game = settings.GetComponentInChildren<GameplaySettings>(includeInactive: true);
			Toggle toggle = Of<Toggle>("m_toggleRun") ?? settings.GetComponentsInChildren<Toggle>(includeInactive: true).FirstOrDefault();
			Slider slider = Of<Slider>("m_autoBackups") ?? settings.GetComponentsInChildren<Slider>(includeInactive: true).FirstOrDefault();
			Button button = Of<Button>("m_resetTutorial") ?? (AccessTools.Field(typeof(Settings), "m_okButton")?.GetValue(settings) as Button);
			TMP_Text tMP_Text = Of<TMP_Text>("m_language");
			Button button2 = settings.GetComponentsInChildren<Button>(includeInactive: true).FirstOrDefault((Button b) => Calls(b, "OnLanguageLeft"));
			Transform stepper = ((button2 != null && button2.transform.parent.Find("Right") != null && button2.transform.parent.Find("Value") != null) ? button2.transform.parent : null);
			TMP_Text tMP_Text2 = ((!(slider != null)) ? null : slider.transform.Find("Label")?.GetComponent<TMP_Text>());
			RectTransform row = (RectTransform)tab.m_button.transform.parent;
			List<RectTransform> shown = (from t in list
				where t.m_button.gameObject.activeSelf && t.m_button.transform.parent == row
				select (RectTransform)t.m_button.transform).ToList();
			GameObject gameObject = UnityEngine.Object.Instantiate(tab.m_button.gameObject, row);
			gameObject.name = "HypnoModsTab";
			Transform transform = gameObject.transform.Find("KeyHint");
			if (transform != null)
			{
				UnityEngine.Object.DestroyImmediate(transform.gameObject);
			}
			Clean(gameObject);
			SetText(gameObject, "Hypnogoogic Mods");
			Transform transform2 = gameObject.transform.Find("Selected");
			if (transform2 != null)
			{
				transform2.gameObject.SetActive(value: false);
			}
			Button component = gameObject.GetComponent<Button>();
			component.onClick = new Button.ButtonClickedEvent();
			component.interactable = true;
			gameObject.transform.SetSiblingIndex(tab2.m_button.transform.GetSiblingIndex() + 1);
			Transform transform3 = tab2.m_button.transform.Find("KeyHint");
			if (transform3 != null)
			{
				transform3.SetParent(gameObject.transform, worldPositionStays: false);
			}
			MakeRoom(row, shown, (RectTransform)gameObject.transform);
			RectTransform like = tab.m_page;
			RectTransform component2 = new GameObject("HypnoModsPage", typeof(RectTransform)).GetComponent<RectTransform>();
			component2.SetParent(like.parent, worldPositionStays: false);
			component2.anchorMin = like.anchorMin;
			component2.anchorMax = like.anchorMax;
			component2.pivot = like.pivot;
			component2.sizeDelta = like.sizeDelta;
			component2.anchoredPosition = like.anchoredPosition;
			component2.localScale = like.localScale;
			component2.SetSiblingIndex(list.Where((TabHandler.Tab t) => t.m_page.parent == like.parent).Max((TabHandler.Tab t) => t.m_page.GetSiblingIndex()) + 1);
			component2.gameObject.SetActive(value: false);
			HubSettingsPage hubSettingsPage = component2.gameObject.AddComponent<HubSettingsPage>();
			TMP_FontAsset font = ((componentInChildren2 != null) ? componentInChildren2.font : null);
			hubSettingsPage.toggle = toggle;
			hubSettingsPage.slider = slider;
			hubSettingsPage.stepper = stepper;
			hubSettingsPage.button = ((button != null) ? button : component);
			hubSettingsPage.arrow = (from d in settings.GetComponentsInChildren<TMP_Dropdown>(includeInactive: true)
				select d.transform.Find("Arrow")?.GetComponent<Image>()?.sprite).FirstOrDefault((Sprite a) => a != null);
			hubSettingsPage.orange = HubText.Of(tMP_Text2, font, new Color(1f, 0.64f, 0f));
			hubSettingsPage.white = HubText.Of(tMP_Text, font, Color.white);
			Welcome();
			tabs.Add(new TabHandler.Tab
			{
				m_button = component,
				m_page = component2,
				m_default = false,
				m_onClick = new UnityEvent()
			});
		}
		T Of<T>(string field) where T : class
		{
			if (!(game == null))
			{
				return AccessTools.Field(typeof(GameplaySettings), field)?.GetValue(game) as T;
			}
			return null;
		}
	}

	private static bool Calls(Button button, string method)
	{
		for (int i = 0; i < button.onClick.GetPersistentEventCount(); i++)
		{
			if (button.onClick.GetPersistentMethodName(i) == method)
			{
				return true;
			}
		}
		return false;
	}

	private static void Welcome()
	{
		try
		{
			Type type = AccessTools.TypeByName("RuneheimUI.ForeignUi");
			if (type != null)
			{
				AccessTools.Method(type, "AddSupportedRoot", new Type[1] { typeof(string) })?.Invoke(null, new object[1] { "HypnoModsPage" });
			}
		}
		catch (Exception ex)
		{
			Debug.LogWarning("Hypnogoogic Mods: RuneheimUI could not be told about the settings page: " + ex.Message);
		}
	}

	private static void MakeRoom(RectTransform row, List<RectTransform> shown, RectTransform ours)
	{
		List<RectTransform> list = shown.OrderBy((RectTransform t) => t.localPosition.x).ToList();
		list.Add(ours);
		if (row.GetComponent<LayoutGroup>() == null && shown.Count > 0)
		{
			Vector3[] array = new Vector3[4];
			float num = float.MaxValue;
			float num2 = float.MinValue;
			foreach (RectTransform item in shown)
			{
				item.GetWorldCorners(array);
				num = Mathf.Min(num, row.InverseTransformPoint(array[0]).x);
				num2 = Mathf.Max(num2, row.InverseTransformPoint(array[2]).x);
			}
			float num3 = (num2 - num) / (float)list.Count;
			float y = list[0].localPosition.y;
			for (int num4 = 0; num4 < list.Count; num4++)
			{
				if (!(num3 > 1f))
				{
					break;
				}
				list[num4].SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, num3 - 2f);
				list[num4].localPosition = new Vector3(num + num3 * ((float)num4 + list[num4].pivot.x), y, list[num4].localPosition.z);
			}
		}
		foreach (TMP_Text item2 in list.SelectMany((RectTransform t) => t.GetComponentsInChildren<TMP_Text>(includeInactive: true)))
		{
			if (!(item2.transform.parent.name == "KeyHint"))
			{
				item2.fontSizeMax = item2.fontSize;
				item2.fontSizeMin = 11f;
				item2.enableAutoSizing = true;
				item2.textWrappingMode = TextWrappingModes.NoWrap;
			}
		}
	}

	internal static void Clean(GameObject go)
	{
		MonoBehaviour[] componentsInChildren = go.GetComponentsInChildren<MonoBehaviour>(includeInactive: true);
		foreach (MonoBehaviour monoBehaviour in componentsInChildren)
		{
			if (monoBehaviour == null)
			{
				continue;
			}
			switch (monoBehaviour.GetType().Name)
			{
			case "UIGamePad":
			{
				GameObject gameObject = AccessTools.Field(monoBehaviour.GetType(), "m_hint")?.GetValue(monoBehaviour) as GameObject;
				if (gameObject != null && gameObject.transform != go.transform && gameObject.transform.IsChildOf(go.transform))
				{
					gameObject.SetActive(value: false);
				}
				UnityEngine.Object.DestroyImmediate(monoBehaviour);
				break;
			}
			case "Localize":
			case "UITooltip":
			case "SettingsTooltip":
			case "KeySetting":
				UnityEngine.Object.DestroyImmediate(monoBehaviour);
				break;
			}
		}
	}

	internal static void SetText(GameObject go, string value)
	{
		TMP_Text[] componentsInChildren = go.GetComponentsInChildren<TMP_Text>(includeInactive: true);
		foreach (TMP_Text tMP_Text in componentsInChildren)
		{
			if (tMP_Text.transform.parent == null || tMP_Text.transform.parent.name != "KeyHint")
			{
				tMP_Text.text = ImmersiveTrader.Tr.T(value);
			}
		}
	}
}
