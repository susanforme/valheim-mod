// Adapted from KadrioS RecipePinner 1.7.0. See Modules.md for provenance.
using System;
using UnityEngine;
using UnityEngine.UI;

namespace AllInOne.RecipePins;

internal class ConfirmDialog : MonoBehaviour
{
	public RectTransform DialogRect;

	public Image BgImage;

	public Image OverlayBg;

	public Text MessageText;

	public Button ConfirmButton;

	public Button CancelButton;

	public Action OnConfirm;

	public Action OnCancel;

	public static bool IsDialogOpen;

	private bool _listenersWired;

	public void SetActive(bool active)
	{
		base.gameObject.SetActive(active);
		IsDialogOpen = active;
	}

	public void Show(string message, Action onConfirm, Action onCancel = null)
	{
		OnConfirm = onConfirm;
		OnCancel = onCancel;
		if (MessageText != null)
		{
			MessageText.text = message;
		}
		WireButtonListeners();
		base.transform.SetAsLastSibling();
		SetActive(active: true);
		DebugLogger.Log("ConfirmDialog shown: " + message);
	}

	private void WireButtonListeners()
	{
		if (!_listenersWired)
		{
			if (ConfirmButton != null)
			{
				ConfirmButton.onClick.RemoveAllListeners();
				ConfirmButton.onClick.AddListener(OnConfirmClicked);
				ConfirmButton.onClick.AddListener(UIBuilder.PlayButtonSFX);
			}
			if (CancelButton != null)
			{
				CancelButton.onClick.RemoveAllListeners();
				CancelButton.onClick.AddListener(OnCancelClicked);
				CancelButton.onClick.AddListener(UIBuilder.PlayButtonSFX);
			}
			_listenersWired = true;
		}
	}

	private void OnConfirmClicked()
	{
		if (IsDialogOpen && base.gameObject.activeSelf)
		{
			DebugLogger.Log("ConfirmDialog: Confirm clicked");
			SetActive(active: false);
			OnConfirm?.Invoke();
		}
	}

	private void OnCancelClicked()
	{
		if (IsDialogOpen && base.gameObject.activeSelf)
		{
			DebugLogger.Log("ConfirmDialog: Cancel clicked");
			SetActive(active: false);
			OnCancel?.Invoke();
		}
	}

	private void Update()
	{
		if (base.gameObject.activeSelf)
		{
			bool keyDown = Input.GetKeyDown(KeyCode.Escape);
			bool flag = Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
			if (keyDown)
			{
				OnCancelClicked();
			}
			else if (flag)
			{
				OnConfirmClicked();
			}
		}
	}

	private void OnDestroy()
	{
		if (IsDialogOpen)
		{
			IsDialogOpen = false;
			DebugLogger.Warning("ConfirmDialog: Force-closed on destroy");
		}
	}
}
