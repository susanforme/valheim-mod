using EpicLoot_UnityLib;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace EpicLoot.Compendium;

public class MagicCollapseButton
{
	private const string GamepadKey = "JoyRStick";

	private const float HintSize = 22f;

	private const float HintMargin = 4f;

	private readonly GameObject _obj;

	private readonly RectTransform _rect;

	private readonly Image _background;

	private readonly Button _button;

	private readonly TextMeshProUGUI _label;

	private readonly TextMeshProUGUI _hint;

	private bool _hintShown;

	public bool IsEnabled => _obj.activeInHierarchy;

	public MagicCollapseButton(Transform parent, UnityAction onClick)
	{
		_obj = new GameObject("collapseAll", typeof(RectTransform));
		_rect = (RectTransform)_obj.transform;
		_rect.SetParent(parent, worldPositionStays: false);
		_rect.localScale = Vector3.one;
		_background = _obj.AddComponent<Image>();
		_button = _obj.AddComponent<Button>();
		_button.targetGraphic = _background;
		_button.navigation = new Navigation
		{
			mode = Navigation.Mode.None
		};
		_button.onClick.AddListener(onClick);
		_label = CreateText("label", 18, TextAlignmentOptions.Center);
		RectTransform rectTransform = _label.rectTransform;
		rectTransform.anchorMin = Vector2.zero;
		rectTransform.anchorMax = Vector2.one;
		rectTransform.offsetMin = new Vector2(8f, 0f);
		rectTransform.offsetMax = new Vector2(-8f, 0f);
		_hint = CreateText("JoyRStick", 16, TextAlignmentOptions.Center);
		RectTransform rectTransform2 = _hint.rectTransform;
		rectTransform2.anchorMin = (rectTransform2.anchorMax = new Vector2(1f, 1f));
		rectTransform2.pivot = new Vector2(0.5f, 0.5f);
		rectTransform2.sizeDelta = new Vector2(22f, 22f);
		rectTransform2.anchoredPosition = new Vector2(-4f, 4f);
		_hint.gameObject.AddComponent<GamepadGlyph>().ZInputKey = "JoyRStick";
		_hint.gameObject.SetActive(value: false);
	}

	private TextMeshProUGUI CreateText(string name, int size, TextAlignmentOptions alignment)
	{
		GameObject gameObject = new GameObject(name, typeof(RectTransform));
		gameObject.transform.SetParent(_rect, worldPositionStays: false);
		gameObject.transform.localScale = Vector3.one;
		TextMeshProUGUI textMeshProUGUI = gameObject.AddComponent<TextMeshProUGUI>();
		MagicFontManager.Apply(textMeshProUGUI, MagicFontManager.TMP_FontOptions.AveriaSerifLibreOutline);
		textMeshProUGUI.fontSize = size;
		textMeshProUGUI.alignment = alignment;
		textMeshProUGUI.enableWordWrapping = false;
		textMeshProUGUI.overflowMode = TextOverflowModes.Overflow;
		textMeshProUGUI.raycastTarget = false;
		textMeshProUGUI.richText = true;
		return textMeshProUGUI;
	}

	public void SetBackground(Image source)
	{
		_background.sprite = source.sprite;
		_background.material = source.material;
		_background.color = source.color;
		_background.type = source.type;
	}

	public void SetBackgroundColor(Color color)
	{
		_background.sprite = null;
		_background.color = color;
	}

	public void Dock(Vector2 anchor, Vector2 pivot, Vector2 anchoredPosition)
	{
		RectTransform rect = _rect;
		Vector2 anchorMin = (_rect.anchorMax = anchor);
		rect.anchorMin = anchorMin;
		_rect.pivot = pivot;
		_rect.anchoredPosition3D = new Vector3(anchoredPosition.x, anchoredPosition.y, 0f);
	}

	public void SetSize(float width, float height)
	{
		_rect.sizeDelta = new Vector2(width, height);
	}

	public void Enable(bool enable)
	{
		_obj.SetActive(enable);
	}

	public void SetCollapsed(bool collapsed)
	{
		_label.text = Localization.instance.Localize(collapsed ? "$mod_epicloot_expand_all" : "$mod_epicloot_collapse_all");
	}

	public void ShowHint(bool gamepadActive)
	{
		if (_hintShown != gamepadActive)
		{
			_hintShown = gamepadActive;
			_hint.gameObject.SetActive(gamepadActive);
		}
	}
}
