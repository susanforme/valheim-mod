using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;

namespace EpicLoot.Compendium;

public class MagicTextElement : IMagicTextPart
{
	private readonly GameObject _obj;

	private readonly RectTransform _rect;

	private readonly TextMeshProUGUI _text;

	private static readonly Regex RichTextTag = new Regex("<[^>]*>", RegexOptions.Compiled);

	private string _searchText = string.Empty;

	public RectTransform Rect => _rect;

	public MagicTextElement(Transform parent)
	{
		_obj = new GameObject("text");
		_obj.SetActive(value: false);
		_rect = _obj.AddComponent<RectTransform>();
		_rect.sizeDelta = new Vector2(MagicPages.instance.MinWidth - 10f, 35f);
		_rect.SetParent(parent);
		_rect.localScale = Vector3.one;
		_text = _obj.AddComponent<TextMeshProUGUI>();
		ApplyFont(MagicFontManager.TMP_FontOptions.AveriaSerifLibre);
		_text.fontSize = 18f;
		_text.richText = true;
		_text.enableWordWrapping = true;
		_text.overflowMode = TextOverflowModes.Overflow;
		_text.alignment = TextAlignmentOptions.TopLeft;
	}

	private MagicTextElement(GameObject source)
	{
		_obj = source;
		_rect = _obj.GetComponent<RectTransform>();
		_text = _obj.GetComponent<TextMeshProUGUI>();
		Enable(enable: true);
	}

	private void ApplyFont(MagicFontManager.TMP_FontOptions option)
	{
		MagicFontManager.Apply(_text, option);
	}

	public void Resize()
	{
		float textPreferredHeight = GetTextPreferredHeight(_text, _rect);
		_rect.sizeDelta = new Vector2(_rect.sizeDelta.x, Mathf.Max(textPreferredHeight, 35f));
	}

	private static float GetTextPreferredHeight(TMP_Text text, RectTransform rect)
	{
		if (string.IsNullOrEmpty(text.text))
		{
			return 0f;
		}
		return text.GetPreferredValues(text.text, rect.rect.width, 0f).y;
	}

	public float GetHeight()
	{
		return _rect.sizeDelta.y;
	}

	public void Fit(float width, float minHeight)
	{
		_rect.sizeDelta = new Vector2(width, _rect.sizeDelta.y);
		float y = Mathf.Max(GetTextPreferredHeight(_text, _rect), minHeight);
		_rect.sizeDelta = new Vector2(width, y);
	}

	public bool IsMatch(string query)
	{
		return _searchText.Contains(query);
	}

	public void SetFontSize(int size)
	{
		_text.fontSize = size;
	}

	private void Set(string line)
	{
		_text.text = Localization.instance.Localize(line);
		_searchText = RichTextTag.Replace(_text.text, string.Empty).ToLowerInvariant();
		Resize();
	}

	public void Destroy()
	{
		Object.Destroy(_obj);
	}

	public void Enable(bool enable)
	{
		_obj.SetActive(enable);
	}

	public void EnableOutline(bool enable)
	{
		ApplyFont(enable ? MagicFontManager.TMP_FontOptions.AveriaSerifLibreOutline : MagicFontManager.TMP_FontOptions.AveriaSerifLibre);
	}

	public void SetSize(float width, float height)
	{
		_rect.sizeDelta = new Vector2(width, height);
	}

	public void SetColor(Color color)
	{
		_text.color = color;
	}

	public void SetAlignment(TextAnchor alignment)
	{
		_text.alignment = ToTMPAlignment(alignment);
	}

	private static TextAlignmentOptions ToTMPAlignment(TextAnchor alignment)
	{
		return alignment switch
		{
			TextAnchor.UpperCenter => TextAlignmentOptions.Top,
			TextAnchor.UpperRight => TextAlignmentOptions.TopRight,
			TextAnchor.MiddleLeft => TextAlignmentOptions.Left,
			TextAnchor.MiddleCenter => TextAlignmentOptions.Center,
			TextAnchor.MiddleRight => TextAlignmentOptions.Right,
			TextAnchor.LowerLeft => TextAlignmentOptions.BottomLeft,
			TextAnchor.LowerCenter => TextAlignmentOptions.Bottom,
			TextAnchor.LowerRight => TextAlignmentOptions.BottomRight,
			_ => TextAlignmentOptions.TopLeft,
		};
	}

	public MagicTextElement Create(string line, Transform parent)
	{
		MagicTextElement magicTextElement = new MagicTextElement(Object.Instantiate(_obj, parent));
		magicTextElement.Set(line);
		return magicTextElement;
	}
}
