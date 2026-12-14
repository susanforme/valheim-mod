// Adapted from KadrioS RecipePinner 1.7.0. See Modules.md for provenance.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace AllInOne.RecipePins;

internal class MyPinItemUI : MonoBehaviour
{
	public Image Icon;

	public Transform IconRoot;

	public Transform MaterialsRoot;

	public LayoutElement MaterialsLayout;

	public Transform MaterialsLine2;

	public LayoutElement MaterialsLine2Layout;

	public List<Transform> ExtraLines = new List<Transform>();

	public List<LayoutElement> ExtraLineLayouts = new List<LayoutElement>();

	public List<MyPinMaterialUI> MaterialCells = new List<MyPinMaterialUI>();

	public VerticalLayoutGroup RowLayout;

	public HorizontalLayoutGroup TopRowLayout;

	public LayoutElement RowHeight;

	public Text NameText;

	public Text CountText;

	public StationBadgeUI Badge;

	public Button DeleteButton;

	public Button PlusButton;

	public Button MinusButton;

	public Button ExpandButton;

	public Text ExpandButtonText;

	public RectTransform BorderTop;

	public RectTransform BorderBottom;

	public RectTransform BorderLeft;

	public RectTransform BorderRight;

	public Button DisbandButton;

	public Toggle SelectToggle;

	public string RecipeKey;

	public bool IsGroupItem;

	public bool IsSubItem;

	public string ParentGroupName;

	public static float MaterialsStripHeight => PinModule.MaterialStripHeight?.Value ?? 24f;

	public void SetActive(bool active)
	{
		base.gameObject.SetActive(active);
	}

	public void SetMaterialsVisible(bool visible, int lineCount)
	{
		if (MaterialsRoot != null && MaterialsRoot.gameObject.activeSelf != visible)
		{
			MaterialsRoot.gameObject.SetActive(visible);
		}
		bool flag = visible && lineCount > 1;
		if (MaterialsLine2 != null && MaterialsLine2.gameObject.activeSelf != flag)
		{
			MaterialsLine2.gameObject.SetActive(flag);
		}
		float materialsStripHeight = MaterialsStripHeight;
		float num = materialsStripHeight;
		if (Badge != null && Badge.gameObject.activeSelf)
		{
			num = Mathf.Max(materialsStripHeight, Badge.IconSize);
		}
		if (MaterialsLayout != null)
		{
			MaterialsLayout.minHeight = num;
			MaterialsLayout.preferredHeight = num;
		}
		if (MaterialsLine2Layout != null)
		{
			MaterialsLine2Layout.minHeight = materialsStripHeight;
			MaterialsLine2Layout.preferredHeight = materialsStripHeight;
		}
		int num2 = 0;
		for (int i = 0; i < ExtraLines.Count; i++)
		{
			bool flag2 = visible && lineCount > i + 2;
			if (flag2)
			{
				num2++;
			}
			if (ExtraLines[i] != null && ExtraLines[i].gameObject.activeSelf != flag2)
			{
				ExtraLines[i].gameObject.SetActive(flag2);
			}
			if (ExtraLineLayouts[i] != null)
			{
				ExtraLineLayouts[i].minHeight = materialsStripHeight;
				ExtraLineLayouts[i].preferredHeight = materialsStripHeight;
			}
		}
		if (RowHeight != null)
		{
			RowHeight.minHeight = (IsSubItem ? 32f : 38f) + (visible ? num : 0f) + (flag ? materialsStripHeight : 0f) + (float)num2 * materialsStripHeight;
		}
	}

	public void SetSubItemStyle(bool isSubItem)
	{
		IsSubItem = isSubItem;
		if (RowLayout != null)
		{
			RowLayout.padding = (isSubItem ? new RectOffset(6, 6, 2, 2) : new RectOffset(6, 6, 4, 4));
		}
		LayoutElement component = GetComponent<LayoutElement>();
		if (component != null)
		{
			component.minHeight = (isSubItem ? 32 : 38);
		}
		if (NameText != null)
		{
			NameText.fontSize = (isSubItem ? 13 : 15);
		}
		if (CountText != null)
		{
			CountText.fontSize = (isSubItem ? 13 : 15);
		}
		Image component2 = GetComponent<Image>();
		if (component2 != null)
		{
			component2.color = (isSubItem ? new Color(0.15f, 0.15f, 0.15f, 0.3f) : new Color(0f, 0f, 0f, 0.25f));
		}
	}

	public void SetGroupBorder(bool inBlock, bool top, bool bottom)
	{
		SetBorderEdge(BorderTop, inBlock && top);
		SetBorderEdge(BorderBottom, inBlock && bottom);
		SetBorderEdge(BorderLeft, inBlock);
		SetBorderEdge(BorderRight, inBlock);
		if (inBlock)
		{
			float y = (bottom ? 0f : (-2f));
			float y2 = (top ? 0f : 2f);
			if (BorderLeft != null)
			{
				BorderLeft.offsetMin = new Vector2(1f, y);
				BorderLeft.offsetMax = new Vector2(3f, y2);
			}
			if (BorderRight != null)
			{
				BorderRight.offsetMin = new Vector2(-3f, y);
				BorderRight.offsetMax = new Vector2(-1f, y2);
			}
		}
	}

	private static void SetBorderEdge(RectTransform edge, bool shown)
	{
		if (edge != null && edge.gameObject.activeSelf != shown)
		{
			edge.gameObject.SetActive(shown);
		}
	}

	public void SetSelectionMode(bool selectionMode)
	{
		if (SelectToggle != null)
		{
			SelectToggle.gameObject.SetActive(selectionMode && !IsGroupItem && !IsSubItem);
			if (!selectionMode)
			{
				SelectToggle.isOn = false;
			}
		}
		if (DeleteButton != null && selectionMode)
		{
			DeleteButton.gameObject.SetActive(value: false);
		}
		if (PlusButton != null && selectionMode)
		{
			PlusButton.gameObject.SetActive(value: false);
		}
		if (MinusButton != null && selectionMode)
		{
			MinusButton.gameObject.SetActive(value: false);
		}
		if (ExpandButton != null && IsGroupItem)
		{
			ExpandButton.gameObject.SetActive(!selectionMode);
		}
		if (DisbandButton != null && IsGroupItem)
		{
			DisbandButton.gameObject.SetActive(!selectionMode);
		}
	}
}
