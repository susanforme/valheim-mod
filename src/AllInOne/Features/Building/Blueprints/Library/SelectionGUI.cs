using System;
using Jotunn;
using Jotunn.GUI;
using Jotunn.Managers;
using UnityEngine;
using UnityEngine.UI;

namespace PlanBuild.Blueprints;

internal class SelectionGUI
{
	private class SelectionGUIBehaviour : MonoBehaviour
	{
		private void Update()
		{
			if (IsVisible() && Input.GetKeyUp(KeyCode.Escape))
			{
				Instance.Cancel();
			}
		}
	}

	public static SelectionGUI Instance;

	private GameObject Prefab;

	private GameObject Window;

	private Button CopyButton;

	private Button CutButton;

	private Button SaveButton;

	private Toggle SnapPointsToggle;

	private Toggle MarkersToggle;

	private Button DeleteButton;

	private Button ClearButton;

	private Button CancelButton;

	public static void Init(GameObject prefab)
	{
		if (!GUIManager.IsHeadless())
		{
			Instance = new SelectionGUI();
			Instance.Prefab = prefab;
			GUIManager.OnCustomGUIAvailable += Instance.Register;
		}
	}

	public static bool IsAvailable()
	{
		return Instance != null;
	}

	public static bool IsVisible()
	{
		if (IsAvailable() && Instance.Window != null)
		{
			return Instance.Window.activeSelf;
		}
		return false;
	}

	public void Show()
	{
		if ((bool)Player.m_localPlayer)
		{
			SnapPointsToggle.SetIsOnWithoutNotify(value: false);
			MarkersToggle.SetIsOnWithoutNotify(value: false);
			Window.SetActive(value: true);
			GUIManager.BlockInput(state: true);
		}
	}

	private void Register()
	{
		if (!Window)
		{
			AllInOne.AllInOnePlugin.Log.LogDebug("Recreating SaveGUI");
			Window = UnityEngine.Object.Instantiate(Prefab, GUIManager.CustomGUIFront.transform);
			Window.AddComponent<DragWindowCntrl>();
			Image component = Window.GetComponent<Image>();
			component.sprite = GUIManager.Instance.GetSprite("woodpanel_settings");
			component.type = Image.Type.Sliced;
			component.material = PrefabManager.Cache.GetPrefab<Material>("litpanel");
			Text[] componentsInChildren = Window.GetComponentsInChildren<Text>(includeInactive: true);
			foreach (Text text in componentsInChildren)
			{
				text.font = GUIManager.Instance.AveriaSerif;
			}
			Button[] componentsInChildren2 = Window.GetComponentsInChildren<Button>(includeInactive: true);
			foreach (Button button in componentsInChildren2)
			{
				GUIManager.Instance.ApplyButtonStyle(button);
			}
			Toggle[] componentsInChildren3 = Window.GetComponentsInChildren<Toggle>(includeInactive: true);
			foreach (Toggle toggle in componentsInChildren3)
			{
				GUIManager.Instance.ApplyToogleStyle(toggle);
			}
			CopyButton = Window.transform.Find("CopyButton").GetComponent<Button>();
			CopyButton.onClick.AddListener(delegate
			{
				OnClick(Copy);
			});
			CutButton = Window.transform.Find("CutButton").GetComponent<Button>();
			CutButton.onClick.AddListener(delegate
			{
				OnClick(Cut);
			});
			SaveButton = Window.transform.Find("SaveButton").GetComponent<Button>();
			SaveButton.onClick.AddListener(delegate
			{
				OnClick(SaveGUI);
			});
			SnapPointsToggle = Window.transform.Find("SnapPointsToggle").GetComponent<Toggle>();
			MarkersToggle = Window.transform.Find("MarkersToggle").GetComponent<Toggle>();
			DeleteButton = Window.transform.Find("DeleteButton").GetComponent<Button>();
			DeleteButton.onClick.AddListener(delegate
			{
				OnClick(Delete);
			});
			ClearButton = Window.transform.Find("ClearButton").GetComponent<Button>();
			ClearButton.onClick.AddListener(delegate
			{
				OnClick(Clear);
			});
			CancelButton = Window.transform.Find("CancelButton").GetComponent<Button>();
			CancelButton.onClick.AddListener(delegate
			{
				OnClick(Cancel);
			});
			Localization.instance.Localize(Instance.Window.transform);
			Instance.Window.AddComponent<SelectionGUIBehaviour>();
			Window.SetActive(value: false);
		}
		void OnClick(Action action)
		{
			action?.Invoke();
			Window.SetActive(value: false);
			GUIManager.BlockInput(state: false);
		}
	}

	private void Cancel()
	{
		Window.SetActive(value: false);
		GUIManager.BlockInput(state: false);
	}

	private void Copy()
	{
		SelectionTools.Copy(Selection.Instance, SnapPointsToggle.isOn, MarkersToggle.isOn);
		Selection.Instance.Clear();
	}

	private void Cut()
	{
		if (!PlanAuthority.Admin)
		{
			MessageHud.instance.ShowMessage(MessageHud.MessageType.Center, "$msg_select_cut_disabled");
			return;
		}
		SelectionTools.Cut(Selection.Instance, SnapPointsToggle.isOn, MarkersToggle.isOn);
	}

	private void SaveGUI()
	{
		SelectionTools.SaveWithGUI(Selection.Instance, SnapPointsToggle.isOn, MarkersToggle.isOn);
	}

	private void Delete()
	{
		if (!PlanAuthority.Admin)
		{
			MessageHud.instance.ShowMessage(MessageHud.MessageType.Center, "$msg_select_delete_disabled");
			return;
		}
		SelectionTools.Delete(Selection.Instance);
	}

	private void Clear()
	{
		Selection.Instance.Clear();
	}
}
