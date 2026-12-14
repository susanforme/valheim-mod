using System;
using UnityEngine;
using UnityEngine.UI;

namespace PlanBuild.Blueprints;

internal class UIConfirmationOverlay
{
	public Transform ContentHolder { get; set; }

	public Text ConfirmationDisplayText { get; set; }

	public Button CancelButton { get; set; }

	public Button ConfirmButton { get; set; }

	public void Show(string displayText, Action confirmAction)
	{
		ContentHolder.gameObject.SetActive(value: true);
		ConfirmationDisplayText.text = displayText;
		ConfirmButton.onClick.AddListener(delegate
		{
			confirmAction?.Invoke();
			Close();
		});
	}

	public void Close()
	{
		ContentHolder.gameObject.SetActive(value: false);
		ConfirmButton.onClick.RemoveAllListeners();
	}

	public bool IsVisible()
	{
		return ContentHolder.gameObject.activeSelf;
	}

	public void Register(Transform overlayTransform)
	{
		ContentHolder = overlayTransform;
		ConfirmationDisplayText = overlayTransform.Find("ConfirmText").GetComponent<Text>();
		ConfirmButton = overlayTransform.Find("ConfirmationButton").GetComponent<Button>();
		CancelButton = overlayTransform.Find("CancelButton").GetComponent<Button>();
		CancelButton.onClick.AddListener(Close);
	}
}
