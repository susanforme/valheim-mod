using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Jotunn;
using Jotunn.GUI;
using Jotunn.Managers;
using UnityEngine;
using UnityEngine.UI;

namespace PlanBuild.Blueprints;

internal class BlueprintGUI
{
	private class CloseGUIBehaviour : MonoBehaviour
	{
		private void Update()
		{
			if (IsVisible() && Input.GetKeyUp(KeyCode.Escape))
			{
				Instance.Window.SetActive(value: false);
				GUIManager.BlockInput(state: false);
			}
		}
	}

	public static BlueprintGUI Instance;

	private GameObject Prefab;

	public GameObject Window { get; set; }

	public ActionAppliedOverlay ActionAppliedOverlay { get; set; }

	public BlueprintTab CurrentTab { get; set; }

	public BlueprintTab LocalTab { get; set; } = new BlueprintTab();

	public BlueprintTab ClipboardTab { get; set; } = new BlueprintTab();

	public BlueprintTab ServerTab { get; set; } = new BlueprintTab();

	public static void Init(GameObject prefab)
	{
		if (!GUIManager.IsHeadless())
		{
			Instance = new BlueprintGUI();
			Instance.Prefab = prefab;
			GUIManager.OnCustomGUIAvailable += Instance.Register;
		}
	}

	public static bool IsAvailable()
	{
		if (Instance != null)
		{
			return Instance.Window != null;
		}
		return false;
	}

	public static bool IsVisible()
	{
		if (IsAvailable())
		{
			return Instance.Window.activeSelf;
		}
		return false;
	}

	public static bool TextFieldHasFocus()
	{
		if (Instance.CurrentTab == null)
		{
			return false;
		}
		if (!Instance.CurrentTab.DetailDisplay.Name.isFocused && !Instance.CurrentTab.DetailDisplay.Category.isFocused)
		{
			return Instance.CurrentTab.DetailDisplay.Description.isFocused;
		}
		return true;
	}

	public static void ShowTab(BlueprintLocation location)
	{
		if (IsAvailable())
		{
			Instance.LocalTab.TabElements.TabContent.SetActive(location == BlueprintLocation.Local);
			Instance.ClipboardTab.TabElements.TabContent.SetActive(location == BlueprintLocation.Temporary);
			Instance.ServerTab.TabElements.TabContent.SetActive(location == BlueprintLocation.Server);
			switch (location)
			{
			case BlueprintLocation.Local:
				Instance.CurrentTab = Instance.LocalTab;
				break;
			case BlueprintLocation.Temporary:
				Instance.CurrentTab = Instance.ClipboardTab;
				break;
			case BlueprintLocation.Server:
				Instance.CurrentTab = Instance.ServerTab;
				break;
			}
		}
	}

	public static void ClearBlueprints(BlueprintLocation location)
	{
		if (!IsAvailable())
		{
			return;
		}
		if (location == BlueprintLocation.Local || location == BlueprintLocation.All)
		{
			foreach (GameObject category in Instance.LocalTab.ListDisplay.Categories)
			{
				UnityEngine.Object.DestroyImmediate(category);
			}
			foreach (BlueprintDetailContent blueprint in Instance.LocalTab.ListDisplay.Blueprints)
			{
				UnityEngine.Object.DestroyImmediate(blueprint.ContentHolder);
			}
			Instance.LocalTab.ListDisplay.Categories.Clear();
			Instance.LocalTab.ListDisplay.Blueprints.Clear();
			Instance.LocalTab.DetailDisplay.Clear();
		}
		if (location == BlueprintLocation.Temporary || location == BlueprintLocation.All)
		{
			foreach (GameObject category2 in Instance.ClipboardTab.ListDisplay.Categories)
			{
				UnityEngine.Object.DestroyImmediate(category2);
			}
			foreach (BlueprintDetailContent blueprint2 in Instance.ClipboardTab.ListDisplay.Blueprints)
			{
				UnityEngine.Object.DestroyImmediate(blueprint2.ContentHolder);
			}
			Instance.ClipboardTab.ListDisplay.Categories.Clear();
			Instance.ClipboardTab.ListDisplay.Blueprints.Clear();
			Instance.ClipboardTab.DetailDisplay.Clear();
		}
		if (location != BlueprintLocation.Server && location != BlueprintLocation.All)
		{
			return;
		}
		foreach (GameObject category3 in Instance.ServerTab.ListDisplay.Categories)
		{
			UnityEngine.Object.DestroyImmediate(category3);
		}
		foreach (BlueprintDetailContent blueprint3 in Instance.ServerTab.ListDisplay.Blueprints)
		{
			UnityEngine.Object.DestroyImmediate(blueprint3.ContentHolder);
		}
		Instance.ServerTab.ListDisplay.Categories.Clear();
		Instance.ServerTab.ListDisplay.Blueprints.Clear();
		Instance.ServerTab.DetailDisplay.Clear();
	}

	public static void RefreshBlueprints(BlueprintLocation location)
	{
		if (!IsAvailable())
		{
			return;
		}
		ClearBlueprints(location);
		if (location == BlueprintLocation.Local || location == BlueprintLocation.All)
		{
			foreach (IGrouping<string, KeyValuePair<string, Blueprint>> item in from x in BlueprintManager.LocalBlueprints
				group x by x.Value.Category into x
				orderby x.Key
				select x)
			{
				Instance.LocalTab.ListDisplay.AddCategory(item.Key);
				foreach (KeyValuePair<string, Blueprint> item2 in item.OrderBy((KeyValuePair<string, Blueprint> x) => x.Value.Name))
				{
					Instance.LocalTab.ListDisplay.AddBlueprint(item2.Key, item2.Value);
				}
			}
		}
		if (location == BlueprintLocation.Temporary || location == BlueprintLocation.All)
		{
			foreach (KeyValuePair<string, Blueprint> item3 in BlueprintManager.TemporaryBlueprints.OrderBy((KeyValuePair<string, Blueprint> x) => x.Value.Name))
			{
				Instance.ClipboardTab.ListDisplay.AddBlueprint(item3.Key, item3.Value);
			}
		}
		if (location != BlueprintLocation.Server && location != BlueprintLocation.All)
		{
			return;
		}
		foreach (IGrouping<string, KeyValuePair<string, Blueprint>> item4 in from x in BlueprintManager.ServerBlueprints
			group x by x.Value.Category into x
			orderby x.Key
			select x)
		{
			Instance.ServerTab.ListDisplay.AddCategory(item4.Key);
			foreach (KeyValuePair<string, Blueprint> item5 in item4.OrderBy((KeyValuePair<string, Blueprint> x) => x.Value.Name))
			{
				Instance.ServerTab.ListDisplay.AddBlueprint(item5.Key, item5.Value);
			}
		}
	}

	public void Toggle(bool shutWindow = false, bool openWindow = false)
	{
		bool flag = !shutWindow && (openWindow || !Window.activeSelf);
		Window.SetActive(flag);
		GUIManager.BlockInput(flag);
	}

	public void ReloadBlueprints(BlueprintLocation originTab)
	{
		switch (originTab)
		{
		case BlueprintLocation.Local:
			BlueprintSync.GetLocalBlueprints();
			break;
		case BlueprintLocation.Server:
			Instance.ActionAppliedOverlay.Show();
			BlueprintSync.GetServerBlueprints(delegate(bool success, string message)
			{
				Instance.ActionAppliedOverlay.SetResult(success, message);
			}, useCache: false);
			break;
		}
	}

	public void ShowBlueprint(BlueprintDetailContent blueprint, BlueprintLocation originTab)
	{
		BlueprintTab blueprintTab = null;
		switch (originTab)
		{
		case BlueprintLocation.Local:
			blueprintTab = Instance.LocalTab;
			break;
		case BlueprintLocation.Temporary:
			blueprintTab = Instance.ClipboardTab;
			break;
		case BlueprintLocation.Server:
			blueprintTab = Instance.ServerTab;
			break;
		}
		blueprintTab?.DetailDisplay.SetActive(blueprint);
	}

	public void SaveBlueprint(BlueprintDetailContent detail, BlueprintLocation originTab)
	{
		switch (originTab)
		{
		case BlueprintLocation.Local:
		{
			if (detail != null && BlueprintManager.LocalBlueprints.TryGetValue(detail.ID, out var value2))
			{
				value2.Name = (string.IsNullOrEmpty(detail.Name) ? value2.Name : detail.Name);
				value2.Category = (string.IsNullOrEmpty(detail.Category) ? "Blueprints" : detail.Category);
				value2.Description = detail.Description;
				BlueprintSync.SaveLocalBlueprint(value2.ID);
			}
			break;
		}
		case BlueprintLocation.Temporary:
		{
			if (detail != null && BlueprintManager.TemporaryBlueprints.TryGetValue(detail.ID, out var value3))
			{
				string name = (string.IsNullOrEmpty(detail.Name) ? value3.Name : detail.Name);
				string category = ((string.IsNullOrEmpty(detail.Category) || detail.Category.Equals("Clipboard")) ? "Blueprints" : detail.Category);
				string description = detail.Description;
				BlueprintSync.SaveTempBlueprint(value3.ID, name, category, description);
			}
			break;
		}
		case BlueprintLocation.Server:
		{
			if (detail != null && BlueprintManager.ServerBlueprints.TryGetValue(detail.ID, out var value))
			{
				value.Name = (string.IsNullOrEmpty(detail.Name) ? value.Name : detail.Name);
				value.Category = (string.IsNullOrEmpty(detail.Category) ? "Blueprints" : detail.Category);
				value.Description = detail.Description;
				Instance.ActionAppliedOverlay.Show();
				BlueprintSync.PushServerBlueprint(value.ID, delegate(bool success, string message)
				{
					Instance.ActionAppliedOverlay.SetResult(success, message);
				});
			}
			break;
		}
		}
	}

	public void TransferBlueprint(BlueprintDetailContent detail, BlueprintLocation originTab)
	{
		switch (originTab)
		{
		case BlueprintLocation.Local:
			if (detail != null && BlueprintManager.LocalBlueprints.ContainsKey(detail.ID))
			{
				string iD = detail.ID;
				SaveBlueprint(detail, BlueprintLocation.Local);
				Instance.ActionAppliedOverlay.Show();
				BlueprintSync.PushLocalBlueprint(iD, delegate(bool success, string message)
				{
					Instance.ActionAppliedOverlay.SetResult(success, message);
				});
			}
			break;
		case BlueprintLocation.Server:
			if (detail != null && BlueprintManager.ServerBlueprints.ContainsKey(detail.ID))
			{
				BlueprintSync.SaveServerBlueprint(detail.ID);
			}
			break;
		}
	}

	public void DeleteBlueprint(BlueprintDetailContent detail, BlueprintLocation originTab)
	{
		switch (originTab)
		{
		case BlueprintLocation.Local:
			if (detail != null && BlueprintManager.LocalBlueprints.ContainsKey(detail.ID))
			{
				BlueprintSync.RemoveLocalBlueprint(detail.ID);
			}
			break;
		case BlueprintLocation.Temporary:
			if (detail != null && BlueprintManager.TemporaryBlueprints.ContainsKey(detail.ID))
			{
				BlueprintSync.RemoveTempBlueprint(detail.ID);
			}
			break;
		case BlueprintLocation.Server:
			if (detail != null && BlueprintManager.ServerBlueprints.ContainsKey(detail.ID))
			{
				Instance.ActionAppliedOverlay.Show();
				BlueprintSync.RemoveServerBlueprint(detail.ID, delegate(bool success, string message)
				{
					Instance.ActionAppliedOverlay.SetResult(success, message);
				});
			}
			break;
		}
	}

	public void CreateThumbnail(BlueprintDetailContent detail, BlueprintLocation originTab)
	{
		switch (originTab)
		{
		case BlueprintLocation.Local:
		{
			if (detail != null && BlueprintManager.LocalBlueprints.TryGetValue(detail.ID, out var value3))
			{
				PlanningModule.Instance.StartCoroutine(CreateRoutine(value3));
			}
			break;
		}
		case BlueprintLocation.Temporary:
		{
			if (detail != null && BlueprintManager.TemporaryBlueprints.TryGetValue(detail.ID, out var value2))
			{
				PlanningModule.Instance.StartCoroutine(CreateRoutine(value2));
			}
			break;
		}
		case BlueprintLocation.Server:
		{
			if (detail != null && BlueprintManager.ServerBlueprints.TryGetValue(detail.ID, out var value))
			{
				PlanningModule.Instance.StartCoroutine(CreateRoutine(value));
			}
			break;
		}
		}
		IEnumerator CreateRoutine(Blueprint bp)
		{
			yield return null;
			bool preview = originTab == BlueprintLocation.Server && bp.PiecePrefab == null;
			if (preview) bp.CreatePiece(preview: true);
			else bp.CreatePiece();
			yield return null;
			bool success;
			try { success = bp.CreateThumbnail(detail.AdditionalRotation, flush: false); }
			finally { if (preview) bp.DestroyPreview(); }
			if (success)
			{
				if ((bool)detail.Icon)
				{
					UnityEngine.Object.Destroy(detail.Icon);
				}
				detail.Icon = Sprite.Create(bp.Thumbnail, new Rect(0f, 0f, bp.Thumbnail.width, bp.Thumbnail.height), Vector2.zero);
				ShowBlueprint(detail, originTab);
			}
		}
	}

	public void Register()
	{
		if ((bool)Window)
		{
			return;
		}
		AllInOne.AllInOnePlugin.Log.LogDebug("Recreating BlueprintGUI");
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
		InputField[] componentsInChildren2 = Window.GetComponentsInChildren<InputField>(includeInactive: true);
		foreach (InputField field in componentsInChildren2)
		{
			GUIManager.Instance.ApplyInputFieldStyle(field, 16);
		}
		Button[] componentsInChildren3 = Window.GetComponentsInChildren<Button>(includeInactive: true);
		foreach (Button button in componentsInChildren3)
		{
			if (!button.name.Equals("ListEntry", StringComparison.Ordinal))
			{
				GUIManager.Instance.ApplyButtonStyle(button);
				if (button.name.Equals("CreateThumbnail", StringComparison.Ordinal))
				{
					button.GetComponentInChildren<Text>(includeInactive: true).fontSize = 13;
				}
			}
		}
		ScrollRect[] componentsInChildren4 = Window.GetComponentsInChildren<ScrollRect>(includeInactive: true);
		foreach (ScrollRect scrollRect in componentsInChildren4)
		{
			GUIManager.Instance.ApplyScrollRectStyle(scrollRect);
		}
		try
		{
			ActionAppliedOverlay = new ActionAppliedOverlay();
			ActionAppliedOverlay.Register(Window.transform.Find("ActionAppliedOverlay"));
		}
		catch (Exception arg)
		{
			AllInOne.AllInOnePlugin.Log.LogDebug($"Failed in the action overlay: {arg}");
		}
		try
		{
			LocalTab.TabElements.Register(Window.transform, "Local", "$gui_bpmarket_localblueprints");
			if (LocalTab.TabElements.TabContent.transform == null)
			{
				AllInOne.AllInOnePlugin.Log.LogFatal("Tabcontent is null");
			}
			LocalTab.ListDisplay.Register(LocalTab.TabElements.TabContent.transform, BlueprintLocation.Local);
			LocalTab.DetailDisplay.Register(LocalTab.TabElements.TabContent.transform, BlueprintLocation.Local);
			LocalTab.TabElements.TabButton.onClick.AddListener(delegate
			{
				ShowTab(BlueprintLocation.Local);
			});
		}
		catch (Exception arg2)
		{
			AllInOne.AllInOnePlugin.Log.LogDebug($"Failed in LocalTab: {arg2}");
		}
		try
		{
			ClipboardTab.TabElements.Register(Window.transform, "Clipboard", "$gui_bpmarket_clipboardblueprints");
			ClipboardTab.ListDisplay.Register(ClipboardTab.TabElements.TabContent.transform, BlueprintLocation.Temporary);
			ClipboardTab.DetailDisplay.Register(ClipboardTab.TabElements.TabContent.transform, BlueprintLocation.Temporary);
			ClipboardTab.TabElements.TabButton.onClick.AddListener(delegate
			{
				ShowTab(BlueprintLocation.Temporary);
			});
		}
		catch (Exception arg3)
		{
			AllInOne.AllInOnePlugin.Log.LogDebug($"Failed in ClipboardTab: {arg3}");
		}
		try
		{
			ServerTab.TabElements.Register(Window.transform, "Server", "$gui_bpmarket_serverblueprints");
			ServerTab.ListDisplay.Register(ServerTab.TabElements.TabContent.transform, BlueprintLocation.Server);
			ServerTab.DetailDisplay.Register(ServerTab.TabElements.TabContent.transform, BlueprintLocation.Server);
			ServerTab.TabElements.TabButton.onClick.AddListener(delegate
			{
				ShowTab(BlueprintLocation.Server);
			});
		}
		catch (Exception arg4)
		{
			AllInOne.AllInOnePlugin.Log.LogDebug($"Failed in ServerTab: {arg4}");
		}
		Localization.instance.Localize(Instance.Window.transform);
		Instance.Window.AddComponent<CloseGUIBehaviour>();
		ShowTab(BlueprintLocation.Local);
		RefreshBlueprints(BlueprintLocation.All);
		Window.SetActive(value: false);
	}
}
