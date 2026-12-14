// Adapted from KadrioS RecipePinner 1.7.0. See Modules.md for provenance.
using System;
using UnityEngine;
using UnityEngine.UI;

namespace AllInOne.RecipePins;

internal class GroupNameDialog : MonoBehaviour
{
	public RectTransform DialogRect;

	public Image BgImage;

	public Image OverlayBg;

	public InputField NameInput;

	public Button ConfirmButton;

	public Button CancelButton;

	public Func<string, bool> OnConfirm;

	public Action OnCancel;

	public static bool IsDialogOpen;

	private bool _inputLocked;

	private bool _listenersWired;

	private int _enterHandledFrame = -1;

	public void SetActive(bool active)
	{
		if (active && NameInput == null)
		{
			base.gameObject.SetActive(value: false);
			UnlockGameInput();
			IsDialogOpen = false;
			DebugLogger.Error("GroupNameDialog: NameInput is null, dialog closed to avoid input lock");
			return;
		}
		base.gameObject.SetActive(active);
		if (active)
		{
			WireButtonListeners();
			LockGameInput();
			ClearInput();
		}
		else
		{
			UnlockGameInput();
		}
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
			if (NameInput != null)
			{
				NameInput.onEndEdit.RemoveAllListeners();
				NameInput.onEndEdit.AddListener(OnInputEndEdit);
			}
			_listenersWired = true;
		}
	}

	private void OnInputEndEdit(string text)
	{
		if (IsDialogOpen && base.gameObject.activeSelf && (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)))
		{
			ConfirmFromEnter("GroupNameDialog: Enter via onEndEdit");
		}
	}

	private void ConfirmFromEnter(string logMessage)
	{
		if (_enterHandledFrame != Time.frameCount)
		{
			_enterHandledFrame = Time.frameCount;
			DebugLogger.Log(logMessage);
			OnConfirmClicked();
		}
	}

	private void OnConfirmClicked()
	{
		if (!IsDialogOpen || !base.gameObject.activeSelf)
		{
			return;
		}
		string text = NameInput?.text?.Trim();
		if (!string.IsNullOrEmpty(text))
		{
			DebugLogger.Log("GroupNameDialog: Confirm clicked with name '" + text + "'");
			Func<string, bool> onConfirm = OnConfirm;
			if (onConfirm == null || onConfirm(text))
			{
				SetActive(active: false);
			}
			else
			{
				ClearInput();
			}
		}
		else
		{
			string msg = (PinModule.Instance?.LocalizationMgr).GetText("group_name_empty");
			if (Player.m_localPlayer != null)
			{
				Player.m_localPlayer.Message(MessageHud.MessageType.Center, msg);
			}
		}
	}

	private void OnCancelClicked()
	{
		if (IsDialogOpen && base.gameObject.activeSelf)
		{
			DebugLogger.Log("GroupNameDialog: Cancel clicked");
			SetActive(active: false);
			OnCancel?.Invoke();
		}
	}

	private void ClearInput()
	{
		if (NameInput != null)
		{
			NameInput.text = "";
			NameInput.ActivateInputField();
			NameInput.Select();
		}
	}

	private void LockGameInput()
	{
		if (!_inputLocked)
		{
			IsDialogOpen = true;
			_inputLocked = true;
			DebugLogger.Log("GroupNameDialog: Game input locked (Harmony patches active)");
		}
	}

	private void UnlockGameInput()
	{
		if (_inputLocked)
		{
			IsDialogOpen = false;
			_inputLocked = false;
			DebugLogger.Log("GroupNameDialog: Game input unlocked");
		}
	}

	private void OnDestroy()
	{
		if (_inputLocked)
		{
			UnlockGameInput();
			DebugLogger.Warning("GroupNameDialog: Force-unlocked input on destroy");
		}
	}

	private void Update()
	{
		if (!base.gameObject.activeSelf)
		{
			return;
		}
		bool keyDown = Input.GetKeyDown(KeyCode.Escape);
		bool flag = Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
		if (IsDialogOpen)
		{
			Input.ResetInputAxes();
		}
		if (IsDialogOpen)
		{
			if (keyDown)
			{
				DebugLogger.Log("GroupNameDialog: Escape pressed, cancelling");
				OnCancelClicked();
			}
			else if (flag)
			{
				ConfirmFromEnter("GroupNameDialog: Enter pressed, confirming");
			}
		}
	}
}
