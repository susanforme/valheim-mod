// Adapted from KadrioS RecipePinner 1.7.0. See Modules.md for provenance.
using System;
using UnityEngine;
using UnityEngine.UI;

namespace AllInOne.RecipePins;

internal class PinCountPanel : MonoBehaviour
{
	public const int SliderMax = 20;

	public const int TypedMax = 99;

	public RectTransform PanelRect;

	public Button BackdropButton;

	public Text TitleText;

	public Slider CountSlider;

	public InputField CountInput;

	public Button ConfirmButton;

	public Button CancelButton;

	public Button RemoveButton;

	private Action<string, int> _onConfirm;

	private Action<string> _onRemove;

	private string _key;

	private int _value;

	private bool _fromInventory;

	private bool _syncing;

	private bool _wired;

	private bool _closeOnEnable;

	private int _enterFrame = -1;

	public static PinCountPanel Instance { get; private set; }

	public static bool IsOpen { get; private set; }

	public static bool FieldFocused
	{
		get
		{
			if (IsOpen && Instance != null && Instance.CountInput != null)
			{
				return Instance.CountInput.isFocused;
			}
			return false;
		}
	}

	private void Awake()
	{
		Instance = this;
	}

	private void OnEnable()
	{
		if (_closeOnEnable)
		{
			_closeOnEnable = false;
			base.gameObject.SetActive(value: false);
		}
	}

	private void OnDisable()
	{
		if (IsOpen)
		{
			IsOpen = false;
			_onConfirm = null;
			_onRemove = null;
			_closeOnEnable = true;
			DebugLogger.Warning("PinCountPanel: disabled while open, input released");
		}
	}

	private void OnDestroy()
	{
		if (Instance == this)
		{
			Instance = null;
			IsOpen = false;
		}
	}

	public static void CloseIfOpen()
	{
		if (IsOpen && Instance != null)
		{
			Instance.Close();
		}
	}

	public void Show(string key, string title, int startValue, Vector2 screenPos, bool fromInventory, Action<string, int> onConfirm, bool canRemove, Action<string> onRemove)
	{
		WireListeners();
		_key = key;
		_onConfirm = onConfirm;
		_onRemove = onRemove;
		_fromInventory = fromInventory;
		if (TitleText != null)
		{
			TitleText.text = title;
		}
		SetValue(Mathf.Clamp(startValue, 1, 99));
		if (RemoveButton != null)
		{
			RemoveButton.gameObject.SetActive(canRemove);
		}
		base.transform.SetAsLastSibling();
		base.gameObject.SetActive(value: true);
		IsOpen = true;
		LayoutRebuilder.ForceRebuildLayoutImmediate(PanelRect);
		PlaceBelow(screenPos);
		DebugLogger.Log($"PinCountPanel: opened for {key} (start {_value}, fromInventory={fromInventory})");
	}

	private void PlaceBelow(Vector2 screenPos)
	{
		RectTransform rectTransform = (RectTransform)base.transform;
		Canvas componentInParent = rectTransform.GetComponentInParent<Canvas>();
		Camera cam = null;
		if (componentInParent != null && componentInParent.renderMode != RenderMode.ScreenSpaceOverlay)
		{
			cam = componentInParent.worldCamera;
		}
		if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, screenPos, cam, out var localPoint))
		{
			localPoint = rectTransform.rect.center;
		}
		Rect rect = rectTransform.rect;
		Vector2 size = PanelRect.rect.size;
		Vector2 vector = localPoint - rect.center;
		float num = vector.y - 14f;
		if (num - size.y < (0f - rect.height) * 0.5f)
		{
			num = vector.y + 14f + size.y;
		}
		float num2 = Mathf.Max(0f, rect.width * 0.5f - size.x * 0.5f);
		float num3 = Mathf.Clamp(vector.x, 0f - num2, num2);
		float a = (0f - rect.height) * 0.5f + size.y;
		float num4 = rect.height * 0.5f;
		num = Mathf.Clamp(num, Mathf.Min(a, num4), num4);
		PanelRect.anchoredPosition = new Vector2(num3, num);
		DebugLogger.Log(string.Format("PinCountPanel: placed at ({0:0}, {1:0}); root {2:0}x{3:0}, canvas '{4}' {5}", new object[6]
		{
			num3,
			num,
			rect.width,
			rect.height,
			(componentInParent != null) ? componentInParent.name : "none",
			(componentInParent != null) ? componentInParent.renderMode.ToString() : ""
		}));
	}

	private void SetValue(int value)
	{
		_value = value;
		_syncing = true;
		if (CountSlider != null)
		{
			CountSlider.value = Mathf.Clamp(value, 1, 20);
		}
		if (CountInput != null)
		{
			CountInput.text = value.ToString();
		}
		_syncing = false;
	}

	private void WireListeners()
	{
		if (!_wired)
		{
			_wired = true;
			if (CountSlider != null)
			{
				CountSlider.onValueChanged.AddListener(OnSliderChanged);
			}
			if (CountInput != null)
			{
				CountInput.onEndEdit.AddListener(OnFieldEndEdit);
			}
			if (ConfirmButton != null)
			{
				ConfirmButton.onClick.AddListener(Confirm);
			}
			if (CancelButton != null)
			{
				CancelButton.onClick.AddListener(Cancel);
			}
			if (RemoveButton != null)
			{
				RemoveButton.onClick.AddListener(Remove);
			}
			if (BackdropButton != null)
			{
				BackdropButton.onClick.AddListener(Cancel);
			}
		}
	}

	private void OnSliderChanged(float v)
	{
		if (!_syncing)
		{
			_value = Mathf.RoundToInt(v);
			_syncing = true;
			if (CountInput != null)
			{
				CountInput.text = _value.ToString();
			}
			_syncing = false;
		}
	}

	private void OnFieldEndEdit(string text)
	{
		if (!IsOpen)
		{
			return;
		}
		int result;
		bool num = int.TryParse(text, out result);
		int num2 = Mathf.Clamp(num ? result : _value, 1, 99);
		if (!num || num2 != result)
		{
			string msg = PinModule.Instance?.LocalizationMgr.GetText("pin_count_adjusted");
			if (Player.m_localPlayer != null)
			{
				Player.m_localPlayer.Message(MessageHud.MessageType.Center, msg);
			}
		}
		SetValue(num2);
		if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
		{
			_enterFrame = Time.frameCount;
		}
	}

	private void Update()
	{
		if (IsOpen)
		{
			Player localPlayer = Player.m_localPlayer;
			bool num = localPlayer == null || localPlayer.IsDead() || localPlayer.InCutscene() || localPlayer.IsTeleporting();
			bool flag = ((!_fromInventory) ? (localPlayer != null && localPlayer.InPlaceMode() && Hud.InBuildUi()) : (InventoryGui.instance != null && InventoryGui.IsVisible()));
			if (num || !flag)
			{
				Close();
			}
			else if (Input.GetKeyDown(KeyCode.Escape))
			{
				Cancel();
			}
			else if ((Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) && !FieldFocused && _enterFrame != Time.frameCount)
			{
				Confirm();
			}
		}
	}

	private void Confirm()
	{
		if (IsOpen)
		{
			string key = _key;
			int value = _value;
			Action<string, int> onConfirm = _onConfirm;
			DebugLogger.Log($"PinCountPanel: Confirm {key} x{value}");
			Close();
			onConfirm?.Invoke(key, value);
		}
	}

	private void Cancel()
	{
		if (IsOpen)
		{
			DebugLogger.Log("PinCountPanel: Cancel");
			Close();
		}
	}

	private void Remove()
	{
		if (IsOpen)
		{
			string key = _key;
			Action<string> onRemove = _onRemove;
			DebugLogger.Log("PinCountPanel: Remove " + key);
			Close();
			onRemove?.Invoke(key);
		}
	}

	public void Close()
	{
		if (IsOpen)
		{
			IsOpen = false;
			_onConfirm = null;
			_onRemove = null;
			base.gameObject.SetActive(value: false);
		}
	}
}
