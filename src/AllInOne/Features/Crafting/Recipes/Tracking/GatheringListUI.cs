// Adapted from KadrioS RecipePinner 1.7.0. See Modules.md for provenance.
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace AllInOne.RecipePins;

internal class GatheringListUI : MonoBehaviour
{
	public RectTransform PanelRect;

	public Image BgImage;

	public bool HasInventoryBackground;

	public Image PlankInset;

	public Transform ItemListRoot;

	public Text HintText;

	public List<GatheringItemUI> ItemSlots = new List<GatheringItemUI>();

	private Coroutine _layoutCoroutine;

	public void SetActive(bool active)
	{
		base.gameObject.SetActive(active);
	}

	public void RefreshLayout()
	{
		if (base.gameObject.activeInHierarchy)
		{
			if (_layoutCoroutine != null)
			{
				StopCoroutine(_layoutCoroutine);
			}
			_layoutCoroutine = StartCoroutine(FixLayout());
		}
	}

	private void OnDisable()
	{
		_layoutCoroutine = null;
	}

	private IEnumerator FixLayout()
	{
		yield return null;
		if (ItemListRoot != null)
		{
			LayoutRebuilder.ForceRebuildLayoutImmediate(ItemListRoot as RectTransform);
		}
		if (PanelRect != null)
		{
			LayoutRebuilder.ForceRebuildLayoutImmediate(PanelRect);
		}
	}

	public void ApplyColumns(int configCols)
	{
		if (ItemListRoot == null)
		{
			return;
		}
		GridLayoutGroup component = ItemListRoot.GetComponent<GridLayoutGroup>();
		if (!(component == null))
		{
			VerticalLayoutGroup component2 = GetComponent<VerticalLayoutGroup>();
			float num = ((component2 != null) ? ((float)(component2.padding.left + component2.padding.right)) : 22f);
			float x = component.cellSize.x;
			float x2 = component.spacing.x;
			if (configCols > 0)
			{
				component.constraintCount = configCols;
				float x3 = (float)configCols * (x + x2) - x2 + num;
				PanelRect.sizeDelta = new Vector2(x3, PanelRect.sizeDelta.y);
			}
			else
			{
				float num2 = PanelRect.sizeDelta.x - num;
				int constraintCount = Mathf.Max(1, Mathf.FloorToInt((num2 + x2) / (x + x2)));
				component.constraintCount = constraintCount;
			}
		}
	}

	public int ColumnsForWidth(float width, int maxCols)
	{
		if (ItemListRoot == null)
		{
			return maxCols;
		}
		GridLayoutGroup component = ItemListRoot.GetComponent<GridLayoutGroup>();
		if (component == null)
		{
			return maxCols;
		}
		VerticalLayoutGroup component2 = GetComponent<VerticalLayoutGroup>();
		float num = ((component2 != null) ? ((float)component2.padding.left) : 14f);
		float num2 = component.cellSize.x + component.spacing.x;
		if (num2 <= 0f)
		{
			return maxCols;
		}
		return Mathf.Clamp(Mathf.FloorToInt((width - num + component.spacing.x) / num2), 1, maxCols);
	}
}
