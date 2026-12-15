using System;
using System.Linq;
using Jotunn;
using Jotunn.GUI;
using Jotunn.Managers;
using UnityEngine;
using UnityEngine.UI;

namespace PlanBuild.Blueprints;

internal class SelectionSaveGUI
{
	private class SelectionSaveGUIBehaviour : MonoBehaviour
	{
		private void Update()
		{
			if (IsVisible())
			{
				if (Input.GetKeyUp(KeyCode.Return) && !Instance.Description.isFocused)
				{
					Instance.OnOk();
				}
				if (Input.GetKeyUp(KeyCode.Escape))
				{
					Instance.OnCancel();
				}
				if (Input.GetKeyDown(KeyCode.Tab) && Instance.Name.isFocused)
				{
					Instance.Category.Select();
				}
				if (Input.GetKeyDown(KeyCode.Tab) && Instance.Category.isFocused)
				{
					Instance.Description.Select();
				}
			}
		}
	}

	public static SelectionSaveGUI Instance;

	private GameObject Prefab;

	private GameObject Window;

	private Text Pieces;

	private Text SnapPoints;

	private Text CenterMarkers;

	private Text TerrainMods;

	private InputField Name;

	private InputField Category;

	private InputField Description;

	private Button OkButton;

	private Button CancelButton;

	private Action<string, string, string> OkAction;

	private Action CancelAction;

	public static void Init(GameObject prefab)
	{
		if (!GUIManager.IsHeadless())
		{
			Instance = new SelectionSaveGUI();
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

	public void Show(Selection selection, string bpname, Action<string, string, string> okAction, Action cancelAction)
	{
		OkAction = okAction;
		CancelAction = cancelAction;
		Pieces.text = Localization.instance.Localize("$gui_bpsave_pieces", selection.Count().ToString());
		SnapPoints.text = Localization.instance.Localize("$gui_bpsave_snappoints", selection.SnapPoints.ToString());
		CenterMarkers.text = Localization.instance.Localize("$gui_bpsave_centermarkers", selection.CenterMarkers.ToString());
		TerrainMods.text = Localization.instance.Localize("$gui_bpsave_terrainmods", selection.TerrainMods.ToString());
		Name.text = bpname;
		Category.text = "Blueprints";
		Description.text = null;
		Window.SetActive(value: true);
		Name.Select();
		GUIManager.BlockInput(state: true);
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
			InputField[] componentsInChildren2 = Window.GetComponentsInChildren<InputField>(includeInactive: true);
			foreach (InputField field in componentsInChildren2)
			{
				GUIManager.Instance.ApplyInputFieldStyle(field, 16);
			}
			Button[] componentsInChildren3 = Window.GetComponentsInChildren<Button>(includeInactive: true);
			foreach (Button button in componentsInChildren3)
			{
				GUIManager.Instance.ApplyButtonStyle(button);
			}
			Pieces = Window.transform.Find("Details/Pieces").GetComponent<Text>();
			CenterMarkers = Window.transform.Find("Details/CenterMarkers").GetComponent<Text>();
			SnapPoints = Window.transform.Find("Details/SnapPoints").GetComponent<Text>();
			TerrainMods = Window.transform.Find("Details/TerrainMods").GetComponent<Text>();
			Name = Window.transform.Find("Name/InputField").GetComponent<InputField>();
			Name.textComponent.alignment = TextAnchor.MiddleLeft;
			Category = Window.transform.Find("Category/InputField").GetComponent<InputField>();
			Category.textComponent.alignment = TextAnchor.MiddleLeft;
			Description = Window.transform.Find("Description/InputField").GetComponent<InputField>();
			OkButton = Window.transform.Find("Buttons/OkButton").GetComponent<Button>();
			CancelButton = Window.transform.Find("Buttons/CancelButton").GetComponent<Button>();
			OkButton.onClick.AddListener(delegate
			{
				OnOk();
			});
			CancelButton.onClick.AddListener(delegate
			{
				OnCancel();
			});
			Localization.instance.Localize(Instance.Window.transform);
			Instance.Window.AddComponent<SelectionSaveGUIBehaviour>();
			Window.SetActive(value: false);
		}
	}

	private void OnOk()
	{
		OkAction(Name.text.Trim(), Category.text.Trim(), Description.text.Trim());
		Window.SetActive(value: false);
		GUIManager.BlockInput(state: false);
	}

	private void OnCancel()
	{
		CancelAction();
		Window.SetActive(value: false);
		GUIManager.BlockInput(state: false);
	}
}
