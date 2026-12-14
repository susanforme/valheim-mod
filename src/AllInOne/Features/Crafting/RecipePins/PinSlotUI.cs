// Adapted from KadrioS RecipePinner 1.7.0. See Modules.md for provenance.
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace AllInOne.RecipePins;

internal class PinSlotUI : MonoBehaviour
{
	public RectTransform Rect;

	public Image IconImage;

	public Text HeaderText;

	public Transform ResourceListRoot;

	public Transform CompactResourceRoot;

	public Image AccentBar;

	public Transform GroupIconContainer;

	public Text GroupCountText;

	public StationBadgeUI Badge;

	public PinnedRecipeData CurrentData;

	public float LastSlotWidth = -1f;

	public bool LastUncap;

	public int LastFitRows;

	public bool HasInventoryBackground;

	public Image PlankInset;

	private Coroutine _layoutCoroutine;

	private Image _cachedBg;

	private ContentSizeFitter _cachedCsf;

	public List<ResourceSlotUI> ResourceSlots = new List<ResourceSlotUI>();

	public List<GatheringItemUI> CompactSlots = new List<GatheringItemUI>();

	private const int CompactOverflowFontSize = 22;

	public Image BgImage
	{
		get
		{
			if (!_cachedBg)
			{
				return _cachedBg = GetComponent<Image>();
			}
			return _cachedBg;
		}
	}

	public ContentSizeFitter Csf
	{
		get
		{
			if (!_cachedCsf)
			{
				return _cachedCsf = GetComponent<ContentSizeFitter>();
			}
			return _cachedCsf;
		}
	}

	private static int CompactThreshold => PinModule.GroupCompactThreshold?.Value ?? 4;

	private static int CompactMaxRows => PinModule.GroupCompactMaxRows?.Value ?? 3;

	public void SetActive(bool active)
	{
		base.gameObject.SetActive(active);
	}

	public void UpdateData(PinnedRecipeData data, Font font, float slotWidth, bool uncap, int fitRows)
	{
		if (data.IsGroup && data.GroupRef != null && GroupIconContainer != null)
		{
			if (IconImage != null)
			{
				IconImage.gameObject.SetActive(value: false);
			}
			GroupIconContainer.gameObject.SetActive(value: true);
			if (GroupCountText != null)
			{
				GroupCountText.text = data.GroupRef.MemberRecipeKeys.Count.ToString();
			}
		}
		else
		{
			if (IconImage != null)
			{
				IconImage.gameObject.SetActive(value: true);
			}
			if (GroupIconContainer != null)
			{
				GroupIconContainer.gameObject.SetActive(value: false);
			}
			if (IconImage != null)
			{
				IconImage.sprite = data.Icon;
			}
		}
		HeaderText.text = data.CachedHeader;
		HeaderText.font = font;
		HeaderText.fontSize = PinModule.FontSizeRecipeName.Value;
		HeaderText.color = PinModule.ColorHeader.Value;
		if (Badge != null)
		{
			Badge.Apply(data, HeaderText.fontSize);
		}
		PinnedResData anyOneRow = data.AnyOneRow;
		int num = ((anyOneRow != null) ? 1 : data.Resources.Count);
		bool flag = data.IsGroup && num > CompactThreshold && CompactResourceRoot != null;
		if (ResourceListRoot != null)
		{
			ResourceListRoot.gameObject.SetActive(!flag);
		}
		if (CompactResourceRoot != null)
		{
			CompactResourceRoot.gameObject.SetActive(flag);
		}
		if (flag)
		{
			int num2 = num;
			int num3 = 0;
			float minHeight = 65f;
			int fontSize = ((PinModule.GatheringListFontSizeMaterials != null) ? PinModule.GatheringListFontSizeMaterials.Value : 15);
			GridLayoutGroup component = CompactResourceRoot.GetComponent<GridLayoutGroup>();
			if (component != null && slotWidth > 0f)
			{
				VerticalLayoutGroup component2 = GetComponent<VerticalLayoutGroup>();
				float num4 = ((component2 != null) ? ((float)(component2.padding.left + component2.padding.right)) : 22f);
				float x = component.cellSize.x;
				float x2 = component.spacing.x;
				minHeight = component.cellSize.y;
				int num5 = Mathf.Max(1, Mathf.FloorToInt((slotWidth - num4 + x2 + 4f) / (x + x2)));
				if (component.constraintCount != num5)
				{
					component.constraintCount = num5;
				}
				int num6 = ((!uncap) ? CompactMaxRows : 0);
				if (fitRows > 0 && (num6 == 0 || fitRows < num6))
				{
					num6 = fitRows;
				}
				int num7 = num5 * num6;
				if (num6 > 0 && num > num7)
				{
					num2 = num7 - 1;
					num3 = num - num2;
				}
			}
			int num8 = num2 + ((num3 > 0) ? 1 : 0);
			while (CompactSlots.Count < num8)
			{
				CompactSlots.Add(UIBuilder.CreateGatheringItemSlot(CompactResourceRoot, font));
			}
			for (int i = 0; i < CompactSlots.Count; i++)
			{
				if (CompactSlots[i] == null)
				{
					continue;
				}
				if (i < num2)
				{
					PinnedResData pinnedResData = data.Resources[i];
					CompactSlots[i].SetActive(active: true);
					if (CompactSlots[i].Icon != null)
					{
						if (!CompactSlots[i].Icon.gameObject.activeSelf)
						{
							CompactSlots[i].Icon.gameObject.SetActive(value: true);
						}
						CompactSlots[i].Icon.sprite = pinnedResData.Icon;
					}
					if (CompactSlots[i].AmountText != null)
					{
						CompactSlots[i].AmountText.fontSize = fontSize;
						LayoutElement component3 = CompactSlots[i].AmountText.GetComponent<LayoutElement>();
						if (component3 != null)
						{
							component3.minHeight = 16f;
						}
						CompactSlots[i].AmountText.text = pinnedResData.CachedAmountString ?? "";
					}
				}
				else if (num3 > 0 && i == num2)
				{
					CompactSlots[i].SetActive(active: true);
					if (CompactSlots[i].Icon != null)
					{
						CompactSlots[i].Icon.gameObject.SetActive(value: false);
					}
					if (CompactSlots[i].AmountText != null)
					{
						CompactSlots[i].AmountText.text = "+" + num3;
						CompactSlots[i].AmountText.fontSize = 22;
						LayoutElement component4 = CompactSlots[i].AmountText.GetComponent<LayoutElement>();
						if (component4 != null)
						{
							component4.minHeight = minHeight;
						}
					}
				}
				else
				{
					CompactSlots[i].SetActive(active: false);
				}
			}
		}
		else
		{
			while (ResourceSlots.Count < num)
			{
				ResourceSlots.Add(UIBuilder.CreateResourceSlot(ResourceListRoot, font));
			}
			for (int j = 0; j < ResourceSlots.Count; j++)
			{
				if (j < num)
				{
					ResourceSlots[j].SetActive(active: true);
					ResourceSlots[j].UpdateResource((anyOneRow != null) ? anyOneRow : data.Resources[j]);
				}
				else
				{
					ResourceSlots[j].SetActive(active: false);
				}
			}
		}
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
		if (ResourceListRoot != null && ResourceListRoot.gameObject.activeSelf)
		{
			LayoutRebuilder.ForceRebuildLayoutImmediate(ResourceListRoot as RectTransform);
		}
		if (CompactResourceRoot != null && CompactResourceRoot.gameObject.activeSelf)
		{
			LayoutRebuilder.ForceRebuildLayoutImmediate(CompactResourceRoot as RectTransform);
		}
		if (Rect != null)
		{
			LayoutRebuilder.ForceRebuildLayoutImmediate(Rect);
		}
		if (base.transform.parent != null)
		{
			LayoutRebuilder.ForceRebuildLayoutImmediate(base.transform.parent as RectTransform);
		}
	}
}
