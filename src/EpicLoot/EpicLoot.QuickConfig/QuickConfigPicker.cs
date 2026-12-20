using System;
using System.Collections.Generic;
using Common;
using Jotunn.Managers;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EpicLoot.QuickConfig;

internal static class QuickConfigPicker
{
	internal const string AssetName = "QuickConfigPicker";

	private const int MaxVisible = 200;

	private static GameObject overlay;

	private static Transform content;

	private static GameObject entryTemplate;

	private static List<string> all;

	private static string current;

	private static Action<string> onPick;

	private static readonly List<GameObject> clones = new List<GameObject>();

	private static bool warnedMissing;

	internal static bool IsOpen => overlay != null;

	internal static void Show(string title, IList<string> options, string selected, Action<string> pick)
	{
		Close();
		if (GUIManager.Instance == null || GUIManager.CustomGUIFront == null)
		{
			return;
		}
		GameObject gameObject = EpicLoot.LoadAsset<GameObject>("QuickConfigPicker");
		if (gameObject == null)
		{
			if (!warnedMissing)
			{
				warnedMissing = true;
				EpicLoot.LogErrorForce("The QuickConfigPicker prefab is missing from the asset bundle; pickers cannot open.");
			}
			return;
		}
		all = new List<string>();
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
		current = selected;
		onPick = pick;
		overlay = UnityEngine.Object.Instantiate(gameObject, GUIManager.CustomGUIFront.transform, worldPositionStays: false);
		overlay.name = "EpicLootQuickConfigPicker";
		QuickConfigUi.Stretch(overlay);
		overlay.AddComponent<ConfigUI.ConfigUIInputGuard>().Hold();
		overlay.transform.SetAsLastSibling();
		Transform transform = QuickConfigUi.FindChild(overlay.transform, "Panel") ?? overlay.transform;
		TMP_Text tMP_Text = QuickConfigUi.TextAt(transform, "Title");
		if (tMP_Text != null)
		{
			tMP_Text.text = QuickConfigureTool.L(title ?? "");
		}
		TMP_InputField tMP_InputField = QuickConfigUi.FindComponent<TMP_InputField>(transform, "Search");
		if (tMP_InputField != null)
		{
			if (tMP_InputField.placeholder is TMP_Text tMP_Text2)
			{
				tMP_Text2.text = QuickConfigureTool.L("$mod_epicloot_cfg_picker_search");
			}
			tMP_InputField.SetTextWithoutNotify("");
			tMP_InputField.onValueChanged.RemoveAllListeners();
			tMP_InputField.onValueChanged.AddListener(Rebuild);
		}
		ScrollRect scrollRect = QuickConfigUi.FindComponent<ScrollRect>(transform, "List");
		content = ((scrollRect != null && scrollRect.content != null) ? scrollRect.content : (QuickConfigUi.FindChild(transform, "List") ?? transform));
		Transform transform2 = QuickConfigUi.FindChild(content, "Entry");
		entryTemplate = ((transform2 != null) ? transform2.gameObject : null);
		if (entryTemplate == null)
		{
			EpicLoot.LogWarningForce("The QuickConfigPicker prefab has no Entry template under its List; the picker shows nothing.");
		}
		else
		{
			entryTemplate.SetActive(value: false);
		}
		Button button = QuickConfigUi.FindComponent<Button>(transform, "Close");
		QuickConfigUi.SetCaption(button, "$mod_epicloot_cfg_picker_close");
		QuickConfigUi.Wire(button, Close);
		QuickConfigStyle.Apply(overlay);
		Rebuild("");
		if (tMP_InputField != null)
		{
			tMP_InputField.ActivateInputField();
		}
	}

	private static void Rebuild(string filter)
	{
		foreach (GameObject clone in clones)
		{
			if (clone != null)
			{
				UnityEngine.Object.Destroy(clone);
			}
		}
		clones.Clear();
		if (entryTemplate == null || content == null)
		{
			return;
		}
		string text = (filter ?? "").Trim();
		List<string> list = new List<string>();
		foreach (string item in all)
		{
			if (text.Length == 0 || item.IndexOf(text, StringComparison.OrdinalIgnoreCase) >= 0 || Common.EpicText.Display(item).IndexOf(text, StringComparison.OrdinalIgnoreCase) >= 0)
			{
				list.Add(item);
			}
		}
		int num = Mathf.Min(list.Count, 200);
		for (int i = 0; i < num; i++)
		{
			string option = list[i];
			string label = Common.EpicText.Display(option);
			GameObject gameObject2 = MakeEntry((option == current) ? ("<color=#FFE300>" + label + "</color>") : label);
			QuickConfigUi.Wire(gameObject2.GetComponent<Button>() ?? gameObject2.GetComponentInChildren<Button>(includeInactive: true), () =>
			{
				Action<string> action = onPick;
				Close();
				action?.Invoke(option);
			});
		}
		if (list.Count > num)
		{
			GameObject gameObject3 = MakeEntry(Common.EpicText.Format("mod_epicloot_quick_more", list.Count - num));
			Button button = gameObject3.GetComponent<Button>() ?? gameObject3.GetComponentInChildren<Button>(includeInactive: true);
			if (button != null)
			{
				button.interactable = false;
			}
		}
	}

	private static GameObject MakeEntry(string text)
	{
		GameObject gameObject = UnityEngine.Object.Instantiate(entryTemplate, content, worldPositionStays: false);
		gameObject.name = "Entry";
		gameObject.SetActive(value: true);
		TMP_Text componentInChildren = gameObject.GetComponentInChildren<TMP_Text>(includeInactive: true);
		if (componentInChildren != null)
		{
			componentInChildren.text = text;
		}
		clones.Add(gameObject);
		return gameObject;
	}

	internal static void Close()
	{
		if (overlay != null)
		{
			UnityEngine.Object.Destroy(overlay);
		}
		overlay = null;
		content = null;
		entryTemplate = null;
		clones.Clear();
		all = null;
		onPick = null;
	}
}
