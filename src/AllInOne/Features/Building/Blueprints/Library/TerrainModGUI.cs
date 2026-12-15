using System;
using System.Linq;
using Jotunn;
using Jotunn.GUI;
using Jotunn.Managers;
using UnityEngine;
using UnityEngine.UI;

namespace PlanBuild.Blueprints;

internal class TerrainModGUI
{
	private class SaveGUIBehaviour : MonoBehaviour
	{
		private void Update()
		{
			if (IsVisible())
			{
				if (Input.GetKeyUp(KeyCode.Return))
				{
					Instance.OnOk();
				}
				if (Input.GetKeyUp(KeyCode.Escape))
				{
					Instance.OnCancel();
				}
			}
		}
	}

	public static TerrainModGUI Instance;

	private GameObject Prefab;

	private GameObject Window;

	private Dropdown Shape;

	private InputField Radius;

	private InputField Rotation;

	private InputField Smooth;

	private Dropdown Paint;
	private string[] shapes;
	private string[] paints;

	internal static string Label(string value) => value?.ToLowerInvariant() switch
	{
		"circle" => Loc.T("MainConfig.Circle"), "square" => Loc.T("MainConfig.Square"), "none" or "" => Loc.T("MainConfig.value_None"),
		"dirt" => Loc.T("MainConfig.Dirt"), "cultivate" => Loc.T("MainConfig.Cultivated"), "paved" => Loc.T("TerrainModGUI.Paved"), "reset" => Loc.T("TerrainModGUI.Reset"),
		_ => value
	};

	private static string[] Translate(Dropdown list)
	{
		var ids = list.options.Select(item => item.text).ToArray();
		foreach (var option in list.options) option.text = Label(option.text);
		list.RefreshShownValue();
		return ids;
	}

	private Button OkButton;

	private Button CancelButton;

	private Action<string, string, string, string, string> OkAction;

	private Action CancelAction;

	public static void Init(GameObject prefab)
	{
		if (!GUIManager.IsHeadless())
		{
			Instance = new TerrainModGUI();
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

	public void Show(string shape, string radius, string rotation, string smooth, string paint, Action<string, string, string, string, string> okAction, Action cancelAction)
	{
		OkAction = okAction;
		CancelAction = cancelAction;
		Shape.value = Array.FindIndex(shapes, x => x.Equals(shape, StringComparison.OrdinalIgnoreCase));
		Radius.text = radius;
		Rotation.text = rotation;
		Smooth.text = smooth;
		Paint.value = Array.FindIndex(paints, x => x.Equals(paint, StringComparison.OrdinalIgnoreCase));
		Window.SetActive(value: true);
		Shape.Select();
		GUIManager.BlockInput(state: true);
	}

	private void Register()
	{
		if (!Window)
		{
			AllInOne.AllInOnePlugin.Log.LogDebug("Recreating TerrainModGUI");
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
			Dropdown[] componentsInChildren2 = Window.GetComponentsInChildren<Dropdown>(includeInactive: true);
			foreach (Dropdown dropdown in componentsInChildren2)
			{
				GUIManager.Instance.ApplyDropdownStyle(dropdown, 15);
			}
			InputField[] componentsInChildren3 = Window.GetComponentsInChildren<InputField>(includeInactive: true);
			foreach (InputField field in componentsInChildren3)
			{
				GUIManager.Instance.ApplyInputFieldStyle(field, 16);
			}
			Button[] componentsInChildren4 = Window.GetComponentsInChildren<Button>(includeInactive: true);
			foreach (Button button in componentsInChildren4)
			{
				GUIManager.Instance.ApplyButtonStyle(button);
			}
			Shape = Window.transform.Find("Shape/Dropdown").GetComponent<Dropdown>();
			Radius = Window.transform.Find("Radius/InputField").GetComponent<InputField>();
			Radius.textComponent.alignment = TextAnchor.MiddleLeft;
			Rotation = Window.transform.Find("Rotation/InputField").GetComponent<InputField>();
			Rotation.textComponent.alignment = TextAnchor.MiddleLeft;
			Smooth = Window.transform.Find("Smooth/InputField").GetComponent<InputField>();
			Smooth.textComponent.alignment = TextAnchor.MiddleLeft;
			Paint = Window.transform.Find("Paint/Dropdown").GetComponent<Dropdown>();
			shapes = Translate(Shape);
			paints = Translate(Paint);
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
			Instance.Window.AddComponent<SaveGUIBehaviour>();
			Window.SetActive(value: false);
		}
	}

	private void OnOk()
	{
		OkAction(shapes[Shape.value], Radius.text.Trim(), Rotation.text.Trim(), Smooth.text.Trim(), paints[Paint.value]);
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
