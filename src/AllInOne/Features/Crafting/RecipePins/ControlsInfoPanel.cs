// Adapted from KadrioS RecipePinner 1.7.0. See Modules.md for provenance.
using UnityEngine;
using UnityEngine.UI;

namespace AllInOne.RecipePins;

internal class ControlsInfoPanel : MonoBehaviour
{
	public Button CloseButton;

	public Transform RowsParent;

	public Button InfoButton;

	private Font _font;

	private Sprite _badgeSprite;

	private bool _listenersWired;

	public static ControlsInfoPanel Instance { get; private set; }

	public static bool IsOpen { get; private set; }

	private void Awake()
	{
		Instance = this;
	}

	private void OnDisable()
	{
		IsOpen = false;
	}

	private void OnDestroy()
	{
		if (Instance == this)
		{
			Instance = null;
		}
		IsOpen = false;
	}

	public void Initialize(Font font, Sprite badgeSprite)
	{
		_font = font;
		_badgeSprite = badgeSprite;
		WireListeners();
	}

	public void Show()
	{
		base.gameObject.SetActive(value: true);
		RefreshContent();
		if (RowsParent != null)
		{
			LayoutRebuilder.ForceRebuildLayoutImmediate(GetComponent<RectTransform>());
		}
		IsOpen = true;
		if (InfoButton != null)
		{
			InfoButton.gameObject.SetActive(value: false);
		}
		DebugLogger.Log("ControlsInfoPanel: opened");
	}

	public void Hide()
	{
		base.gameObject.SetActive(value: false);
		IsOpen = false;
		if (InfoButton != null)
		{
			InfoButton.gameObject.SetActive(value: true);
		}
		DebugLogger.Log("ControlsInfoPanel: closed");
	}

	private void WireListeners()
	{
		if (!_listenersWired)
		{
			if (CloseButton != null)
			{
				CloseButton.onClick.RemoveAllListeners();
				CloseButton.onClick.AddListener(Hide);
				CloseButton.onClick.AddListener(UIBuilder.PlayButtonSFX);
			}
			_listenersWired = true;
		}
	}

	private void RefreshContent()
	{
		if (RowsParent == null)
		{
			return;
		}
		foreach (Transform item in RowsParent)
		{
			Object.Destroy(item.gameObject);
		}
		LocalizationManager localizationManager = PinModule.Instance?.LocalizationMgr;
		string text = FormatKey(PinModule.HotkeyPin?.Value ?? KeyCode.Mouse2);
		string text2 = FormatKey(PinModule.HotkeyUnpin?.Value ?? KeyCode.LeftShift);
		string text3 = AzuAntiArthriticCrafting.BatchCraftSettings.ToggleUIKeyBind.Value.ToString();
		string text4 = FormatKey(PinModule.HotkeyGatheringList?.Value ?? KeyCode.F8);
		string text5 = FormatKey(PinModule.HotkeyPageSwitch?.Value ?? KeyCode.LeftAlt);
		string text6 = FormatKey(PinModule.HotkeyClearAll?.Value ?? KeyCode.P);
		CreateSectionHeader(localizationManager.GetText("howto_header"));
		CreateInstructionRow(string.Format(localizationManager.GetText("howto_pin"), text));
		CreateInstructionRow(string.Format(localizationManager.GetText("howto_unpin"), text2, text));
		CreateInstructionRow(string.Format(localizationManager.GetText("howto_toggle_hud"), text3));
		CreateInstructionRow(string.Format(localizationManager.GetText("howto_gathering"), text4));
		CreateInstructionRow(string.Format(localizationManager.GetText("howto_next_page"), text5));
		CreateInstructionRow(string.Format(localizationManager.GetText("howto_clear_all"), text6));
		CreateSectionHeader(localizationManager.GetText("keybindings_header"));
		CreateRow(localizationManager.GetText("ctrl_pin"), text);
		CreateRow(localizationManager.GetText("ctrl_unpin"), text2);
		CreateRow(localizationManager.GetText("ctrl_toggle_hud"), text3);
		CreateRow(localizationManager.GetText("ctrl_gathering"), text4);
		CreateRow(localizationManager.GetText("ctrl_next_page"), text5);
		CreateRow(localizationManager.GetText("ctrl_clear_all"), text6);
		KeyCode keyCode = PinModule.HotkeyPinCount?.Value ?? KeyCode.None;
		bool flag = keyCode != KeyCode.None && keyCode != (PinModule.HotkeyPin?.Value ?? KeyCode.Mouse2);
		CreateRow(localizationManager.GetText("ctrl_pin_count"), flag ? FormatKey(keyCode) : (Loc.T("pins.hold", text)));
	}

	private void CreateSectionHeader(string text)
	{
		if (!(_font == null))
		{
			GameObject obj = new GameObject("SectionHeader", typeof(RectTransform));
			obj.layer = 5;
			obj.transform.SetParent(RowsParent, worldPositionStays: false);
			Text text2 = obj.AddComponent<Text>();
			text2.text = text;
			text2.font = _font;
			text2.fontSize = 15;
			text2.fontStyle = FontStyle.Bold;
			text2.alignment = TextAnchor.MiddleLeft;
			text2.color = new Color(1f, 0.718f, 0.357f, 1f);
			text2.raycastTarget = false;
			LayoutElement layoutElement = obj.AddComponent<LayoutElement>();
			layoutElement.flexibleWidth = 1f;
			layoutElement.minHeight = 22f;
			layoutElement.preferredHeight = 22f;
		}
	}

	private void CreateInstructionRow(string text)
	{
		if (!(_font == null))
		{
			GameObject obj = new GameObject("InstructionRow", typeof(RectTransform));
			obj.layer = 5;
			obj.transform.SetParent(RowsParent, worldPositionStays: false);
			Text text2 = obj.AddComponent<Text>();
			text2.text = "• " + text;
			text2.font = _font;
			text2.fontSize = 14;
			text2.fontStyle = FontStyle.Normal;
			text2.alignment = TextAnchor.UpperLeft;
			text2.color = new Color(0.85f, 0.82f, 0.7f, 1f);
			text2.raycastTarget = false;
			text2.horizontalOverflow = HorizontalWrapMode.Wrap;
			text2.verticalOverflow = VerticalWrapMode.Overflow;
			LayoutElement layoutElement = obj.AddComponent<LayoutElement>();
			layoutElement.flexibleWidth = 1f;
			layoutElement.minHeight = 18f;
			layoutElement.preferredHeight = 42f;
		}
	}

	private void CreateRow(string label, string keyText)
	{
		if (!(_font == null))
		{
			GameObject gameObject = new GameObject("ControlRow", typeof(RectTransform))
			{
				layer = 5
			};
			gameObject.transform.SetParent(RowsParent, worldPositionStays: false);
			HorizontalLayoutGroup horizontalLayoutGroup = gameObject.AddComponent<HorizontalLayoutGroup>();
			horizontalLayoutGroup.childControlHeight = true;
			horizontalLayoutGroup.childControlWidth = true;
			horizontalLayoutGroup.childForceExpandWidth = false;
			horizontalLayoutGroup.childForceExpandHeight = false;
			horizontalLayoutGroup.spacing = 8f;
			horizontalLayoutGroup.padding = new RectOffset(0, 0, 2, 2);
			LayoutElement layoutElement = gameObject.AddComponent<LayoutElement>();
			layoutElement.flexibleWidth = 1f;
			layoutElement.minHeight = 26f;
			GameObject obj = new GameObject("Label", typeof(RectTransform));
			obj.layer = 5;
			obj.transform.SetParent(gameObject.transform, worldPositionStays: false);
			Text text = obj.AddComponent<Text>();
			text.text = label;
			text.font = _font;
			text.fontSize = 15;
			text.color = new Color(0.88f, 0.84f, 0.72f, 1f);
			text.alignment = TextAnchor.MiddleLeft;
			text.raycastTarget = false;
			obj.AddComponent<LayoutElement>().flexibleWidth = 1f;
			GameObject gameObject2 = new GameObject("KeyBadge", typeof(RectTransform))
			{
				layer = 5
			};
			gameObject2.transform.SetParent(gameObject.transform, worldPositionStays: false);
			Image image = gameObject2.AddComponent<Image>();
			image.color = new Color(0.1f, 0.08f, 0.04f, 0.9f);
			image.raycastTarget = false;
			if (_badgeSprite != null)
			{
				image.sprite = _badgeSprite;
				image.type = ((_badgeSprite.border != Vector4.zero) ? Image.Type.Sliced : Image.Type.Simple);
			}
			LayoutElement layoutElement2 = gameObject2.AddComponent<LayoutElement>();
			layoutElement2.preferredWidth = 130f;
			layoutElement2.flexibleWidth = 0f;
			layoutElement2.minHeight = 22f;
			GameObject obj2 = new GameObject("KeyText", typeof(RectTransform));
			obj2.layer = 5;
			obj2.transform.SetParent(gameObject2.transform, worldPositionStays: false);
			RectTransform component = obj2.GetComponent<RectTransform>();
			component.anchorMin = Vector2.zero;
			component.anchorMax = Vector2.one;
			component.offsetMin = new Vector2(4f, 2f);
			component.offsetMax = new Vector2(-4f, -2f);
			Text text2 = obj2.AddComponent<Text>();
			text2.text = keyText;
			text2.font = _font;
			text2.fontSize = 13;
			text2.fontStyle = FontStyle.Bold;
			text2.color = new Color(1f, 0.78f, 0.38f, 1f);
			text2.alignment = TextAnchor.MiddleCenter;
			text2.raycastTarget = false;
		}
	}

	public static string FormatKey(KeyCode key)
	{
		return key switch
		{
			KeyCode.Mouse0 => Loc.T("ControlsInfoPanel.Left_mouse"),
			KeyCode.Mouse1 => Loc.T("ControlsInfoPanel.Right_mouse"),
			KeyCode.None => Loc.T("ControlsInfoPanel.Unbound"),
			KeyCode.Mouse2 => Loc.T("ControlsInfoPanel.Middle_mouse"),
			KeyCode.Mouse3 => Loc.T("ControlsInfoPanel.Mouse_4"),
			KeyCode.Mouse4 => Loc.T("ControlsInfoPanel.Mouse_5"),
			KeyCode.LeftShift => Loc.T("ControlsInfoPanel.Left_Shift"),
			KeyCode.RightShift => Loc.T("ControlsInfoPanel.Right_Shift"),
			KeyCode.LeftAlt => Loc.T("ControlsInfoPanel.Left_Alt"),
			KeyCode.RightAlt => Loc.T("ControlsInfoPanel.Right_Alt"),
			KeyCode.LeftControl => Loc.T("ControlsInfoPanel.Left_Ctrl"),
			KeyCode.RightControl => Loc.T("ControlsInfoPanel.Right_Ctrl"),
			KeyCode.Return => Loc.T("keyboard.enter"),
			KeyCode.KeypadEnter => Loc.T("ControlsInfoPanel.Numpad_Enter"),
			KeyCode.Space => Loc.T("ControlsInfoPanel.Space"),
			KeyCode.Backspace => Loc.T("keyboard.backspace"),
			KeyCode.Delete => Loc.T("keyboard.delete"),
			KeyCode.Tab => Loc.T("keyboard.tab"),
			KeyCode.Escape => Loc.T("keyboard.escape"),
			KeyCode.UpArrow => "↑",
			KeyCode.DownArrow => "↓",
			KeyCode.LeftArrow => "←",
			KeyCode.RightArrow => "→",
			KeyCode.Keypad0 => Loc.T("ControlsInfoPanel.Numpad_0"),
			KeyCode.Keypad1 => Loc.T("ControlsInfoPanel.Numpad_1"),
			KeyCode.Keypad2 => Loc.T("ControlsInfoPanel.Numpad_2"),
			KeyCode.Keypad3 => Loc.T("ControlsInfoPanel.Numpad_3"),
			KeyCode.Keypad4 => Loc.T("ControlsInfoPanel.Numpad_4"),
			KeyCode.Keypad5 => Loc.T("ControlsInfoPanel.Numpad_5"),
			KeyCode.Keypad6 => Loc.T("ControlsInfoPanel.Numpad_6"),
			KeyCode.Keypad7 => Loc.T("ControlsInfoPanel.Numpad_7"),
			KeyCode.Keypad8 => Loc.T("ControlsInfoPanel.Numpad_8"),
			KeyCode.Keypad9 => Loc.T("ControlsInfoPanel.Numpad_9"),
			KeyCode.PageUp => Loc.T("ControlsInfoPanel.Page_Up"),
			KeyCode.PageDown => Loc.T("ControlsInfoPanel.Page_Down"),
			KeyCode.Home => Loc.T("keyboard.home"),
			KeyCode.End => Loc.T("keyboard.end"),
			KeyCode.Insert => Loc.T("keyboard.insert"),
			_ => key.ToString(),
		};
	}
}
