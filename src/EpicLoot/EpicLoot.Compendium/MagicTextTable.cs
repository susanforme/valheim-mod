using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace EpicLoot.Compendium;

public class MagicTextTable : IMagicTextPart
{
	private class Row : IMagicTextPart
	{
		private readonly MagicTextTable _table;

		private readonly RectTransform _container;

		private readonly RectTransform _line;

		private readonly RectTransform _detail;

		private readonly RectTransform _arrow;

		private readonly List<MagicTextElement> _texts = new List<MagicTextElement>();

		private bool _expanded;

		public bool Visible { get; private set; } = true;

		public Row(MagicTextTable table, string[] cells, IList<string> detail, bool expanded)
		{
			_table = table;
			GameObject gameObject = new GameObject("row", typeof(RectTransform));
			_container = (RectTransform)gameObject.transform;
			_container.SetParent(table._rect, worldPositionStays: false);
			_container.localScale = Vector3.one;
			_container.sizeDelta = new Vector2(table._rect.sizeDelta.x, 0f);
			ConfigureVertical(gameObject.AddComponent<VerticalLayoutGroup>(), 0);
			_line = CreateLine(_container, "cells");
			Image image = _line.gameObject.AddComponent<Image>();
			image.color = Color.white;
			image.raycastTarget = true;
			Button button = _line.gameObject.AddComponent<Button>();
			button.targetGraphic = image;
			button.transition = Selectable.Transition.ColorTint;
			ColorBlock colors = button.colors;
			colors.normalColor = ((table._rows.Count % 2 == 1) ? StripeColor : Color.clear);
			colors.highlightedColor = HoverColor;
			colors.selectedColor = colors.normalColor;
			colors.pressedColor = PressedColor;
			colors.disabledColor = colors.normalColor;
			colors.colorMultiplier = 1f;
			colors.fadeDuration = 0.08f;
			button.colors = colors;
			button.onClick.AddListener(Toggle);
			GameObject gameObject2 = new GameObject("arrow", typeof(RectTransform));
			_arrow = (RectTransform)gameObject2.transform;
			_arrow.SetParent(_line, worldPositionStays: false);
			_arrow.localScale = Vector3.one;
			Image image2 = gameObject2.AddComponent<Image>();
			image2.sprite = table._arrowSprite;
			image2.preserveAspect = true;
			image2.color = ArrowColor;
			image2.raycastTarget = false;
			image2.enabled = detail.Count > 0 && table._arrowSprite != null;
			LayoutElement layoutElement = gameObject2.AddComponent<LayoutElement>();
			layoutElement.minWidth = (layoutElement.preferredWidth = 14f);
			layoutElement.minHeight = (layoutElement.preferredHeight = 14f);
			float num3 = 24f;
			for (int i = 0; i < cells.Length && i < table._columns.Length; i++)
			{
				MagicTextElement magicTextElement = table.CreateCell(_line, cells[i], i, 18, allowOutline: true);
				_texts.Add(magicTextElement);
				num3 = Mathf.Max(num3, magicTextElement.GetHeight() + 8f);
			}
			_line.sizeDelta = new Vector2(_line.sizeDelta.x, num3);
			GameObject gameObject3 = new GameObject("detail", typeof(RectTransform));
			_detail = (RectTransform)gameObject3.transform;
			_detail.SetParent(_container, worldPositionStays: false);
			_detail.localScale = Vector3.one;
			VerticalLayoutGroup verticalLayoutGroup = gameObject3.AddComponent<VerticalLayoutGroup>();
			ConfigureVertical(verticalLayoutGroup, Mathf.RoundToInt(38f));
			verticalLayoutGroup.padding.bottom = Mathf.RoundToInt(6f);
			float width = table._rect.sizeDelta.x - 8f - 30f;
			float num4 = ((detail.Count > 0) ? 6f : 0f);
			foreach (string item in detail)
			{
				MagicTextElement magicTextElement2 = table._template.Create(item, _detail);
				magicTextElement2.SetFontSize(16);
				magicTextElement2.Fit(width, 18f);
				_texts.Add(magicTextElement2);
				num4 += magicTextElement2.GetHeight();
			}
			_detail.sizeDelta = new Vector2(_detail.sizeDelta.x, num4);
			_expanded = expanded;
			ApplyExpanded();
		}

		public bool IsMatch(string loweredQuery)
		{
			return _texts.Any((MagicTextElement x) => x.IsMatch(loweredQuery));
		}

		public void Enable(bool enable)
		{
			Visible = enable;
			_container.gameObject.SetActive(enable);
		}

		public void Destroy()
		{
			UnityEngine.Object.Destroy(_container.gameObject);
		}

		public float GetHeight()
		{
			return _container.sizeDelta.y;
		}

		private void Toggle()
		{
			if (_detail.childCount != 0)
			{
				_expanded = !_expanded;
				ApplyExpanded();
				_table.Relayout();
			}
		}

		public void SetExpanded(bool expanded)
		{
			if (_detail.childCount != 0 && _expanded != expanded)
			{
				_expanded = expanded;
				ApplyExpanded();
			}
		}

		private void ApplyExpanded()
		{
			_detail.gameObject.SetActive(_expanded);
			_arrow.localRotation = Quaternion.Euler(0f, 0f, _expanded ? 0f : 90f);
			float y = _line.sizeDelta.y + (_expanded ? _detail.sizeDelta.y : 0f);
			_container.sizeDelta = new Vector2(_container.sizeDelta.x, y);
		}
	}

	private const float PadX = 8f;

	private const float PadY = 4f;

	private const float CellSpacing = 6f;

	private const float ArrowSize = 14f;

	private const float RowMinHeight = 24f;

	private const float DetailIndent = 30f;

	private const float DetailBottomPad = 6f;

	private const int HeaderFontSize = 15;

	private const int DetailFontSize = 16;

	private const float SeparatorHeight = 2f;

	private static readonly Color HeaderColor = new Color(0.85f, 0.82f, 0.76f, 0.9f);

	private static readonly Color SeparatorColor = new Color(1f, 1f, 1f, 0.22f);

	private static readonly Color StripeColor = new Color(1f, 1f, 1f, 0.05f);

	private static readonly Color HoverColor = new Color(1f, 1f, 1f, 0.14f);

	private static readonly Color PressedColor = new Color(1f, 1f, 1f, 0.2f);

	private static readonly Color ArrowColor = new Color(0.85f, 0.82f, 0.76f, 0.9f);

	private readonly GameObject _obj;

	private readonly RectTransform _rect;

	private readonly MagicTextElement _template;

	private readonly MagicTableColumn[] _columns;

	private readonly float[] _cellWidths;

	private readonly Action _onLayoutChanged;

	private readonly List<Row> _rows = new List<Row>();

	private readonly List<RectTransform> _fixedParts = new List<RectTransform>();

	private readonly Sprite _arrowSprite;

	public MagicTextTable(Transform parent, MagicTextElement template, float width, MagicTableColumn[] columns, Action onLayoutChanged)
	{
		_template = template;
		_columns = columns;
		_onLayoutChanged = onLayoutChanged;
		_arrowSprite = EpicAssets.AssetBundle?.LoadAsset<Sprite>("Assets/EpicLoot/Sprites/Enchanting/DownArrow.png");
		_obj = new GameObject("table", typeof(RectTransform));
		_rect = (RectTransform)_obj.transform;
		_rect.SetParent(parent, worldPositionStays: false);
		_rect.localScale = Vector3.one;
		_rect.sizeDelta = new Vector2(width, 0f);
		ConfigureVertical(_obj.AddComponent<VerticalLayoutGroup>(), 0);
		float inner = width - 16f - 14f - 6f * (float)columns.Length;
		float totalWeight = columns.Sum((MagicTableColumn x) => x.Weight);
		_cellWidths = columns.Select((MagicTableColumn x) => inner * x.Weight / totalWeight).ToArray();
		BuildHeader();
	}

	public void AddRow(string[] cells, IList<string> detail, bool expanded)
	{
		Row item = new Row(this, cells, detail, expanded && detail.Count > 0 && !MagicPages.Collapsed);
		_rows.Add(item);
	}

	public void Finish()
	{
		_fixedParts.Add(CreateSeparator(_rect));
		Relayout();
	}

	public bool IsMatch(string loweredQuery)
	{
		return _rows.Any((Row x) => x.IsMatch(loweredQuery));
	}

	public void Enable(bool enable)
	{
		_obj.SetActive(enable);
	}

	public void Destroy()
	{
		UnityEngine.Object.Destroy(_obj);
	}

	public float GetHeight()
	{
		return _rect.sizeDelta.y;
	}

	public void SetAllExpanded(bool expanded)
	{
		foreach (Row row in _rows)
		{
			row.SetExpanded(expanded);
		}
		Relayout();
	}

	public void Filter(string loweredQuery)
	{
		bool flag = false;
		foreach (Row row in _rows)
		{
			bool flag2 = loweredQuery.Length == 0 || row.IsMatch(loweredQuery);
			row.Enable(flag2);
			flag |= flag2;
		}
		Enable(flag);
		Relayout();
	}

	private void Relayout()
	{
		float y = _fixedParts.Sum((RectTransform x) => x.sizeDelta.y) + _rows.Where((Row x) => x.Visible).Sum((Row x) => x.GetHeight());
		_rect.sizeDelta = new Vector2(_rect.sizeDelta.x, y);
		LayoutRebuilder.MarkLayoutForRebuild(_rect);
		_onLayoutChanged?.Invoke();
	}

	private void BuildHeader()
	{
		RectTransform rectTransform = CreateLine(_rect, "header");
		rectTransform.GetComponent<HorizontalLayoutGroup>().padding.left = Mathf.RoundToInt(28f);
		float num = 24f;
		for (int i = 0; i < _columns.Length; i++)
		{
			MagicTextElement magicTextElement = CreateCell(rectTransform, _columns[i].Header, i, 15, allowOutline: false);
			magicTextElement.SetColor(HeaderColor);
			num = Mathf.Max(num, magicTextElement.GetHeight() + 8f);
		}
		rectTransform.sizeDelta = new Vector2(rectTransform.sizeDelta.x, num);
		_fixedParts.Add(rectTransform);
		_fixedParts.Add(CreateSeparator(_rect));
	}

	private MagicTextElement CreateCell(Transform line, string text, int column, int fontSize, bool allowOutline)
	{
		MagicTextElement magicTextElement = _template.Create(text, line);
		magicTextElement.SetFontSize(fontSize);
		magicTextElement.SetAlignment(_columns[column].Alignment);
		magicTextElement.EnableOutline(allowOutline && _columns[column].Outline);
		magicTextElement.Fit(_cellWidths[column], 16f);
		LayoutElement layoutElement = magicTextElement.Rect.gameObject.AddComponent<LayoutElement>();
		float minWidth = (layoutElement.preferredWidth = _cellWidths[column]);
		layoutElement.minWidth = minWidth;
		minWidth = (layoutElement.preferredHeight = magicTextElement.GetHeight());
		layoutElement.minHeight = minWidth;
		layoutElement.flexibleWidth = 0f;
		return magicTextElement;
	}

	private static RectTransform CreateLine(Transform parent, string name)
	{
		GameObject gameObject = new GameObject(name, typeof(RectTransform));
		RectTransform rectTransform = (RectTransform)gameObject.transform;
		rectTransform.SetParent(parent, worldPositionStays: false);
		rectTransform.localScale = Vector3.one;
		rectTransform.sizeDelta = new Vector2(parent.GetComponent<RectTransform>().sizeDelta.x, 24f);
		HorizontalLayoutGroup horizontalLayoutGroup = gameObject.AddComponent<HorizontalLayoutGroup>();
		horizontalLayoutGroup.padding = new RectOffset(Mathf.RoundToInt(8f), Mathf.RoundToInt(8f), Mathf.RoundToInt(4f), Mathf.RoundToInt(4f));
		horizontalLayoutGroup.spacing = 6f;
		horizontalLayoutGroup.childAlignment = TextAnchor.MiddleLeft;
		horizontalLayoutGroup.childControlWidth = true;
		horizontalLayoutGroup.childControlHeight = true;
		horizontalLayoutGroup.childForceExpandWidth = false;
		horizontalLayoutGroup.childForceExpandHeight = false;
		return rectTransform;
	}

	private static RectTransform CreateSeparator(Transform parent)
	{
		GameObject gameObject = new GameObject("separator", typeof(RectTransform));
		RectTransform rectTransform = (RectTransform)gameObject.transform;
		rectTransform.SetParent(parent, worldPositionStays: false);
		rectTransform.localScale = Vector3.one;
		rectTransform.sizeDelta = new Vector2(0f, 2f);
		Image image = gameObject.AddComponent<Image>();
		image.color = SeparatorColor;
		image.raycastTarget = false;
		return rectTransform;
	}

	private static void ConfigureVertical(VerticalLayoutGroup layout, int leftPadding)
	{
		layout.padding = new RectOffset(leftPadding, 0, 0, 0);
		layout.spacing = 0f;
		layout.childAlignment = TextAnchor.UpperLeft;
		layout.childControlWidth = true;
		layout.childControlHeight = false;
		layout.childForceExpandWidth = true;
		layout.childForceExpandHeight = false;
	}
}
