using System;
using Common;
using Jotunn.Managers;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EpicLoot.QuickConfig;

internal static class QuickConfigConfirm
{
	internal const string AssetName = "QuickConfigConfirm";

	private static GameObject overlay;

	private static bool warnedMissing;

	internal static bool IsOpen => overlay != null;

	internal static bool Show(string title, string body, string keepLabel, string discardLabel, string saveCloseLabel, Action onKeep, Action onDiscard, Action onSaveClose)
	{
		Close();
		if (GUIManager.Instance == null || GUIManager.CustomGUIFront == null)
		{
			return false;
		}
		GameObject gameObject = EpicLoot.LoadAsset<GameObject>("QuickConfigConfirm");
		if (gameObject == null)
		{
			if (!warnedMissing)
			{
				warnedMissing = true;
				EpicLoot.LogErrorForce("The QuickConfigConfirm prefab is missing from the asset bundle; confirmations cannot open.");
			}
			return false;
		}
		overlay = UnityEngine.Object.Instantiate(gameObject, GUIManager.CustomGUIFront.transform, worldPositionStays: false);
		overlay.name = "EpicLootQuickConfigConfirm";
		QuickConfigUi.Stretch(overlay);
		overlay.AddComponent<ConfigUI.ConfigUIInputGuard>().Hold();
		overlay.transform.SetAsLastSibling();
		Transform transform = QuickConfigUi.FindChild(overlay.transform, "Panel") ?? overlay.transform;
		TMP_Text tMP_Text = QuickConfigUi.TextAt(transform, "Title");
		if (tMP_Text != null)
		{
			tMP_Text.text = QuickConfigureTool.L(title ?? "");
		}
		TMP_Text tMP_Text2 = QuickConfigUi.TextAt(transform, "Body");
		if (tMP_Text2 != null)
		{
			tMP_Text2.text = QuickConfigureTool.L(body ?? "");
		}
		WireButton(transform, "Keep", keepLabel, onKeep);
		WireButton(transform, "Discard", discardLabel, onDiscard);
		WireButton(transform, "SaveClose", saveCloseLabel, onSaveClose);
		QuickConfigStyle.Apply(overlay);
		return true;
	}

	private static void WireButton(Transform panel, string name, string label, Action onClick)
	{
		Button button = QuickConfigUi.FindComponent<Button>(panel, name);
		if (button == null)
		{
			return;
		}
		if (label == null)
		{
			button.gameObject.SetActive(value: false);
			return;
		}
		button.gameObject.SetActive(value: true);
		QuickConfigUi.SetCaption(button, label);
		QuickConfigUi.Wire(button, () =>
		{
			Close();
			onClick?.Invoke();
		});
	}

	internal static void Close()
	{
		if (overlay != null)
		{
			UnityEngine.Object.Destroy(overlay);
		}
		overlay = null;
	}
}
