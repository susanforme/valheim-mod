using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Jotunn.Managers;
using UnityEngine;
using UnityEngine.UI;
using VNEI.Logic;

namespace VNEI.UI;

public class SearchUI : MonoBehaviour
{
	private class ListItem
	{
		public readonly Item item;

		public bool isActive;

		public ListItem(Item item)
		{
			this.item = item;
			isActive = false;
		}

		public static int Comparer(ListItem a, ListItem b)
		{
			return string.Compare(a.item.GetPrimaryName(), b.item.GetPrimaryName(), StringComparison.Ordinal);
		}
	}

	public Transform spawnRect;

	public InputField searchField;

	public Text pageText;

	public BaseUI baseUI;

	private readonly List<ListItem> listItems = new List<ListItem>();

	private readonly List<DisplayItem> displayItems = new List<DisplayItem>();

	private bool hasInit;

	private readonly Vector2 itemSpacing = Vector2.one * PanelLayout.Cell;

	private Action typeToggleOnChange;

	private Action updateKnownHandler;

	private int currentPage;

	private int maxPages;

	private bool isFilterDirty;

	public void Awake()
	{
		hasInit = false;
		typeToggleOnChange = delegate
		{
			UpdateSearch(recalculateActive: true);
		};
		BaseUI obj = baseUI;
		obj.typeToggleChange = (Action)Delegate.Combine(obj.typeToggleChange, typeToggleOnChange);
		baseUI.RebuildedSize += RebuildCells;
		updateKnownHandler = delegate
		{
			if (base.gameObject.activeSelf)
			{
				UpdateSearch(recalculateActive: true);
			}
		};
		Indexing.AfterUpdateKnownItems += updateKnownHandler;
		for (int num = 0; num < spawnRect.childCount; num++)
		{
			UnityEngine.Object.Destroy(spawnRect.GetChild(num).gameObject);
		}
	}

	private void LateUpdate()
	{
		if (!isFilterDirty)
		{
			return;
		}
		isFilterDirty = false;
		float num = -20f;
		foreach (ItemTypeToggle item in baseUI.typeToggles.OrderBy((ItemTypeToggle i) => i.order))
		{
			item.gameObject.SetActive(item.IsEnabled);
			if (item.IsEnabled)
			{
				RectTransform rectTransform = (RectTransform)item.transform;
				float y = rectTransform.anchoredPosition.y;
				rectTransform.anchoredPosition = new Vector2(num, y);
				num -= 30f;
			}
		}
		RectTransform rectTransform2 = (RectTransform)baseUI.favoriteToggle.transform;
		float y2 = rectTransform2.anchoredPosition.y;
		rectTransform2.anchoredPosition = new Vector2(num, y2);
	}

	private void RebuildCells()
	{
		foreach (DisplayItem displayItem in displayItems)
		{
			UnityEngine.Object.Destroy(displayItem.gameObject);
		}
		displayItems.Clear();
		for (int i = 0; i < baseUI.ItemSizeX; i++)
		{
			for (int j = 0; j < baseUI.ItemSizeY; j++)
			{
				GameObject gameObject = UnityEngine.Object.Instantiate(baseUI.itemPrefab, spawnRect);
				gameObject.SetActive(value: false);
				DisplayItem component = gameObject.GetComponent<DisplayItem>();
				component.Init(baseUI);
				displayItems.Add(component);
			}
		}
		// A layout change must not navigate away from an open recipe.
		RefreshPage();
	}

	private void Update()
	{
		if (!hasInit && Indexing.HasIndexed() && (bool)Player.m_localPlayer)
		{
			hasInit = true;
			Init();
		}
	}

	public void Init()
	{
		foreach (KeyValuePair<string, Item> activeItem in Indexing.GetActiveItems())
		{
			listItems.Add(new ListItem(activeItem.Value));
		}
		RebuildCells();
		searchField.onValueChanged.AddListener(delegate
		{
			UpdateSearch(recalculateActive: true);
		});
		foreach (ItemTypeToggle typeToggle in baseUI.typeToggles)
		{
			switch (typeToggle.itemType)
			{
			case ItemType.Undefined:
				typeToggle.SetIcon(Plugin.Instance.noIconSprite);
				break;
			case ItemType.Creature:
				typeToggle.SetIcon(GUIManager.Instance.GetSprite("texts_button"));
				break;
			case ItemType.Piece:
				typeToggle.SetIcon(GUIManager.Instance.GetSprite("mapicon_bed"));
				break;
			case ItemType.Item:
				typeToggle.SetIcon(GUIManager.Instance.GetSprite("mapicon_trader"));
				break;
			case ItemType.Food:
				typeToggle.SetIcon(GUIManager.Instance.GetSprite("food_icon"));
				break;
			case ItemType.Weapon:
				typeToggle.SetIcon(GUIManager.Instance.GetSprite("pvp_on"));
				break;
			case ItemType.Armor:
				typeToggle.SetIcon(GUIManager.Instance.GetSprite("ac_bkg"));
				break;
			default:
				throw new ArgumentOutOfRangeException();
			}
		}
		UpdateSearch(recalculateActive: true);
	}

	public void UpdateSearch(bool recalculateActive)
	{
		baseUI.ShowSearch(trackHistory: false);
		if (recalculateActive)
		{
			RecalculateActive();
		}
		RefreshPage();
	}

	private void RefreshPage()
	{
		if (displayItems.Count == 0) return;
		int num = listItems.Count((ListItem i) => i.isActive && i.item.IsKnown);
		maxPages = Mathf.Max(Mathf.CeilToInt((float)num / (float)displayItems.Count) - 1, 0);
		currentPage = Mathf.Clamp(currentPage, 0, maxPages);
		List<ListItem> list = (from i in listItems
			where i.isActive && i.item.IsKnown
			orderby !i.item.IsKnown
			select i).Skip(currentPage * displayItems.Count).Take(displayItems.Count).ToList();
		pageText.text = $"{currentPage + 1}/{maxPages + 1}";
		for (int num3 = 0; num3 < displayItems.Count; num3++)
		{
			displayItems[num3].gameObject.SetActive(value: true);
			if (num3 < list.Count)
			{
				displayItems[num3].SetItem(list[num3].item, 1);
			}
			else
			{
				displayItems[num3].SetItem(null, 1);
			}
			RectTransform rectTransform = (RectTransform)displayItems[num3].transform;
			rectTransform.anchorMin = new Vector2(0f, 1f);
			rectTransform.anchorMax = new Vector2(0f, 1f);
			int num4 = num3 % baseUI.ItemSizeX;
			int num5 = num3 / baseUI.ItemSizeX;
			rectTransform.anchoredPosition = new Vector2((float)num4 + 0.5f, (float)(-num5) - 0.5f) * itemSpacing;
		}
	}

	private void RecalculateActive()
	{
		bool useBlacklist = Plugin.useBlacklist.Value;
		SearchKey[] searchKeys = (from i in searchField.text.Split(Array.Empty<char>())
			select new SearchKey(i)).ToArray();
		Parallel.ForEach(listItems, delegate(ListItem i)
		{
			i.isActive = CalculateActive(i.item, useBlacklist, searchKeys);
		});
	}

	public void SwitchPage(int skip = 1)
	{
		currentPage = Mathf.Clamp(currentPage, 0, maxPages);
		currentPage += skip;
		currentPage = Mathf.Clamp(currentPage, 0, maxPages);
		UpdateSearch(recalculateActive: false);
	}

	public void FirstPage()
	{
		currentPage = 0;
		UpdateSearch(recalculateActive: false);
	}

	public void LastPage()
	{
		currentPage = maxPages;
		UpdateSearch(recalculateActive: false);
	}

	private static bool IsItemSearched(Item item, SearchKey search)
	{
		return item.GetPrimaryName().IndexOf(search.key, StringComparison.OrdinalIgnoreCase) >= 0 || item.internalName.IndexOf(search.key, StringComparison.OrdinalIgnoreCase) >= 0 || item.localizedDescription.IndexOf(search.key, StringComparison.OrdinalIgnoreCase) >= 0;
	}

	private bool CalculateActive(Item item, bool useBlacklist, SearchKey[] searchKeys)
	{
		if (useBlacklist && item.isOnBlacklist)
		{
			return false;
		}
		if (baseUI.typeToggles.Any((ItemTypeToggle toggle) => toggle.IsDisabled(item.itemType)) || (baseUI.favoriteToggle.IsOn && !item.isFavorite))
		{
			return false;
		}
		foreach (SearchKey search in searchKeys)
		{
			bool flag = (search.isMod ? (item.GetModName().IndexOf(search.key, StringComparison.OrdinalIgnoreCase) >= 0) : (search.isItemDropType ? (item.itemDropType.ToString().IndexOf(search.key, StringComparison.OrdinalIgnoreCase) >= 0) : ((!search.isIngredient) ? IsItemSearched(item, search) : item.result.Any((RecipeInfo r) => r.Ingredients.Values.Any((List<Part> i) => i.Any((Part v) => IsItemSearched(v.item, search)))))));
			if (search.isNegative)
			{
				flag = !flag;
			}
			if (!flag)
			{
				return false;
			}
		}
		return true;
	}

	private void OnDestroy()
	{
		BaseUI obj = baseUI;
		obj.typeToggleChange = (Action)Delegate.Remove(obj.typeToggleChange, typeToggleOnChange);
		baseUI.RebuildedSize -= RebuildCells;
		Indexing.AfterUpdateKnownItems -= updateKnownHandler;
	}

	public void UpdateFilters()
	{
		isFilterDirty = true;
	}
}
