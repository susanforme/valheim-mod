using System;
using Jotunn.Entities;
using Jotunn.GUI;
using Jotunn.Managers;
using UnityEngine;
using UnityEngine.UI;
using VNEI.Logic;

namespace VNEI.UI;

public class SelectUITest : MonoBehaviour
{
	public class ToggleUIConsoleCommand : ConsoleCommand
	{
		public override string Name => "vnei_toggle_select_test";

		public override string Help => Loc.T("SelectUITest.Shows_the_selection_test");

		public override void Run(string[] args)
		{
			if (!Plugin.Active) return;
			if (!instance)
			{
				Create();
				return;
			}
			bool flag = instance.background.IsActive();
			instance.background.gameObject.SetActive(!flag);
			instance.root.gameObject.SetActive(!flag);
		}
	}

	private static SelectUITest instance;

	public RectTransform root;

	public Image background;

	public Text text;

	public Button select;

	private SelectUI selection;

	internal static void Close()
	{
		if (!instance) return;
		if (instance.selection) UnityEngine.Object.Destroy(instance.selection.gameObject);
		UnityEngine.Object.Destroy(instance.gameObject);
		instance = null;
	}

	public static void Create()
	{
		GameObject original = Plugin.AssetBundle.LoadAsset<GameObject>("SelectUITest");
		GameObject gameObject = UnityEngine.Object.Instantiate(original, GUIManager.CustomGUIFront.transform);
		instance = gameObject.GetComponent<SelectUITest>();
		instance.text.text = Loc.T("SelectUITest.No_item_selected");
		var label = instance.select.GetComponentInChildren<Text>(true);
		if (label) label.text = Loc.T("SelectUITest.Select");
		instance.background.gameObject.AddComponent<DragWindowCntrl>();
		GUIManager.Instance.ApplyWoodpanelStyle(instance.background.transform);
		GUIManager.Instance.ApplyTextStyle(instance.text);
		GUIManager.Instance.ApplyButtonStyle(instance.select);
	}

	private void Start()
	{
		select.onClick.AddListener(delegate
		{
			if (!selection)
			{
				Action<string> onSelect = delegate(string prefabName)
				{
					text.text = prefabName;
				};
				selection = SelectUI.CreateSelection(GUIManager.CustomGUIFront.transform, onSelect, Vector2.zero, new ItemType[2]
				{
					ItemType.Piece,
					ItemType.Item
				});
			}
		});
	}

	private void Update()
	{
		root.position = background.transform.position;
	}
}
