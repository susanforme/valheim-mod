using UnityEngine;
using UnityEngine.UI;

namespace PlanBuild.Blueprints;

internal class ActionAppliedOverlay
{
	public Transform ContentHolder { get; set; }

	public Text DisplayText { get; set; }

	public Button OKButton { get; set; }

	public void Show()
	{
		ContentHolder.gameObject.SetActive(value: true);
		OKButton.gameObject.SetActive(value: false);
		DisplayText.text = Localization.instance.Localize("$gui_bpmarket_working");
	}

	public void SetResult(bool success, string message)
	{
		if (success)
		{
			Close();
			return;
		}
		OKButton.gameObject.SetActive(value: true);
		DisplayText.text = message;
	}

	public void Close()
	{
		ContentHolder.gameObject.SetActive(value: false);
	}

	public void Register(Transform overlayTransform)
	{
		ContentHolder = overlayTransform;
		DisplayText = overlayTransform.Find("DisplayText").GetComponent<Text>();
		OKButton = overlayTransform.Find("OKButton").GetComponent<Button>();
		OKButton.onClick.AddListener(Close);
	}
}
