using UnityEngine;
using UnityEngine.UI;

namespace EpicLoot.Compendium;

public class MagicSearchField
{
	private readonly GameObject _obj;

	private readonly RectTransform _rect;

	private readonly Text _placeholder;

	private readonly Image _background;

	private readonly Image _glow;

	private readonly RectTransform _textRect;

	private readonly RectTransform _placeholderRect;

	public readonly InputField Input;

	private const float WIDTH_PADDING = 20f;

	private readonly bool _hasGlow;

	public MagicSearchField(Transform parent)
	{
		_obj = new GameObject("searchField");
		_rect = _obj.AddComponent<RectTransform>();
		_rect.localScale = Vector3.one;
		_obj.transform.SetParent(parent);
		_background = _obj.AddComponent<Image>();
		Input = _obj.AddComponent<InputField>();
		Input.targetGraphic = _background;
		_glow = new GameObject("glow").AddComponent<Image>();
		Transform transform = ((InventoryGui.instance != null) ? InventoryGui.instance.m_crafting : null);
		Image image = ((!(transform != null)) ? null : transform.Find("RepairButton/Glow")?.GetComponent<Image>());
		_hasGlow = image != null;
		if (_hasGlow)
		{
			_glow.sprite = image.sprite;
			_glow.type = image.type;
			_glow.color = image.color;
			_glow.material = image.material;
		}
		_glow.rectTransform.SetParent(_rect);
		_glow.rectTransform.localScale = Vector3.one;
		_glow.enabled = false;
		GameObject gameObject = new GameObject("Text");
		_textRect = gameObject.AddComponent<RectTransform>();
		gameObject.transform.SetParent(_obj.transform);
		Input.textComponent = gameObject.AddComponent<Text>();
		Input.textComponent.alignment = TextAnchor.MiddleLeft;
		GameObject gameObject2 = new GameObject("Placeholder");
		_placeholderRect = gameObject2.AddComponent<RectTransform>();
		gameObject2.transform.SetParent(_obj.transform);
		_placeholder = gameObject2.AddComponent<Text>();
		_placeholder.text = Localization.instance.Localize("$mod_epicloot_search_placeholder");
		_placeholder.color = Color.gray;
		Input.placeholder = _placeholder;
		_placeholder.alignment = TextAnchor.MiddleLeft;
	}

	public void EnableGlow(bool enable)
	{
		_glow.enabled = enable && _hasGlow;
	}

	public void DockTop(float width, float height, float margin, float xOffset = 0f)
	{
		RectTransform rect = _rect;
		Vector2 anchorMin = (_rect.anchorMax = new Vector2(0.5f, 1f));
		rect.anchorMin = anchorMin;
		_rect.pivot = new Vector2(0.5f, 1f);
		_rect.localScale = Vector3.one;
		_rect.localRotation = Quaternion.identity;
		_rect.anchoredPosition3D = new Vector3(xOffset, 0f - margin, 0f);
		SetSize(width, height);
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
		_rect.localScale = Vector3.one;
		_rect.localRotation = Quaternion.identity;
		_rect.anchoredPosition3D = new Vector3(anchoredPosition.x, anchoredPosition.y, 0f);
	}

	public void SetSize(float x, float y)
	{
		_rect.sizeDelta = new Vector2(x, y);
		_glow.rectTransform.sizeDelta = new Vector2(x, y);
		_textRect.sizeDelta = new Vector2(x - 20f, y);
		_placeholderRect.sizeDelta = new Vector2(x - 20f, y);
	}

	public void SetBackground(Image source)
	{
		_background.sprite = source.sprite;
		_background.material = source.material;
		_background.color = source.color;
		_background.type = source.type;
	}

	public void SetBackground(Sprite sprite)
	{
		_background.sprite = sprite;
	}

	public void SetFont(Font font)
	{
		Input.textComponent.font = font;
		_placeholder.font = font;
	}

	public void Enable(bool enable)
	{
		_obj.SetActive(enable);
	}
}
