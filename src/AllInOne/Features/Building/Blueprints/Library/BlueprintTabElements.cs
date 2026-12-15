using System;
using Jotunn;
using Jotunn.Managers;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PlanBuild.Blueprints;

internal class BlueprintTabElements
{
	public Transform TabTransform { get; set; }

	public Button TabButton { get; set; }

	public TMP_Text TabText { get; set; }

	public GameObject TabContent { get; set; }

	public void Register(Transform window, string tabName, string tabText)
	{
		try
		{
			GameObject gameObject = GUIManager.Instance.CreateButton(tabText, window.Find("Tabs"), Vector2.zero, Vector2.zero, Vector2.zero);
			gameObject.name = tabName;
			TabTransform = gameObject.transform;
			TabButton = gameObject.GetComponent<Button>();
			TabText = gameObject.transform.GetComponentInChildren<TMP_Text>();
			TabContent = UnityEngine.Object.Instantiate(window.Find("TabContent").gameObject, window.Find("Content"));
			TabContent.name = tabName;
		}
		catch (Exception arg)
		{
			AllInOne.AllInOnePlugin.Log.LogDebug($"Failed in BlueprintTabElements: {arg}");
		}
	}
}
