using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace EpicLoot.Compendium;

public class MagicTextList
{
	private readonly GameObject _obj;

	private readonly Image _background;

	private readonly ScrollRect _scrollRect;

	private readonly VerticalLayoutGroup _layout;

	private readonly MagicTextElement _template;

	private readonly RectTransform _overlayRect;

	public readonly List<MagicTextGroup> Elements = new List<MagicTextGroup>();

	public bool IsEnabled => _obj.activeSelf;

	public Transform Root => _obj.transform;

	public bool HasTables => Elements.Any((MagicTextGroup x) => x is MagicTableGroup);

	public MagicTextList(GameObject source, Transform parent)
	{
		_obj = Object.Instantiate(source, parent);
		_obj.name = "EpicLootMagicTextArea";
		_background = _obj.GetComponent<Image>();
		_scrollRect = _obj.transform.Find("ScrollArea").GetComponent<ScrollRect>();
		_layout = _obj.transform.Find("ScrollArea/Content").GetComponent<VerticalLayoutGroup>();
		_layout.childAlignment = TextAnchor.UpperLeft;
		_layout.childControlWidth = true;
		_layout.childControlHeight = false;
		_layout.childForceExpandWidth = true;
		_layout.padding.left = 5;
		_layout.spacing = 0f;
		for (int i = 0; i < _layout.transform.childCount; i++)
		{
			Object.Destroy(_layout.transform.GetChild(i).gameObject);
		}
		GameObject gameObject = new GameObject("overlay");
		gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
		_overlayRect = gameObject.GetComponent<RectTransform>();
		_overlayRect.SetParent(_layout.transform);
		gameObject.AddComponent<Image>().color = Color.clear;
		_overlayRect.sizeDelta = new Vector2(MagicPages.instance.MinWidth, MagicPages.instance.MinHeight);
		_overlayRect.anchoredPosition = Vector2.zero;
		_template = new MagicTextElement(_layout.transform);
	}

	public void ResizeOverlay()
	{
		float num = MagicPages.instance.TitleElement?.GetHeight() ?? 0f;
		num += Elements.Sum((MagicTextGroup x) => x.Title.GetHeight() + x.Content.Sum((IMagicTextPart y) => y.GetHeight()));
		SetOverlayHeight(num);
	}

	private void SetOverlayHeight(float height)
	{
		_overlayRect.sizeDelta = new Vector2(_overlayRect.sizeDelta.x, Mathf.Max(height, MagicPages.instance.MinHeight));
	}

	public void SetTopPadding(int pixels)
	{
		_layout.padding.top = pixels;
	}

	public void ApplyGamepadScroll()
	{
		GamepadScroll.ApplyRightStickY(_scrollRect);
	}

	public void Clear()
	{
		foreach (MagicTextGroup element in Elements)
		{
			element.Title.Destroy();
			IMagicTextPart[] content = element.Content;
			for (int i = 0; i < content.Length; i++)
			{
				content[i].Destroy();
			}
		}
		Elements.Clear();
	}

	public void Add(string title, params string[] content)
	{
		MagicTextElement magicTextElement = _template.Create(title, _layout.transform);
		magicTextElement.EnableOutline(enable: true);
		List<MagicTextElement> list = new List<MagicTextElement>();
		foreach (string line in content)
		{
			MagicTextElement item = _template.Create(line, _layout.transform);
			list.Add(item);
		}
		IMagicTextPart[] content2 = list.ToArray();
		MagicTextGroup item2 = new MagicTextGroup(magicTextElement, content2);
		Elements.Add(item2);
	}

	public MagicTextTable AddTable(params MagicTableColumn[] columns)
	{
		MagicTextTable magicTextTable = new MagicTextTable(_layout.transform, _template, MagicPages.instance.MinWidth - 10f, columns, ResizeOverlay);
		Elements.Add(new MagicTableGroup(magicTextTable));
		return magicTextTable;
	}

	public void SetAllExpanded(bool expanded)
	{
		foreach (MagicTextGroup element in Elements)
		{
			if (element is MagicTableGroup magicTableGroup)
			{
				magicTableGroup.Table.SetAllExpanded(expanded);
			}
		}
		ResizeOverlay();
	}

	public void Enable(bool enable)
	{
		_obj.SetActive(enable);
	}

	public MagicTextElement Create(string line)
	{
		return _template.Create(line, _layout.transform);
	}
}
