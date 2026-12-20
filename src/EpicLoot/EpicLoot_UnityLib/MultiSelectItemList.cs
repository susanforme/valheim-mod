using System;
using System.Collections.Generic;
using System.Linq;
using Auga;
using EpicLoot;
using EpicLoot.CraftingV2;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EpicLoot_UnityLib;

public class MultiSelectItemList : MonoBehaviour, IGamepadFocusPane
{
	public enum SortMode
	{
		Rarity,
		Name,
		Quantity,
		Equipped
	}

	public bool Multiselect = true;

	public bool Filterable = true;

	public bool Sortable = true;

	public bool ReadOnly;

	public bool UseEnchantAsName;

	public Transform ListContainer;

	public MultiSelectItemListElement ElementPrefab;

	public TMP_Dropdown SortByDropdown;

	public TMP_InputField FilterByText;

	public Toggle SelectAllToggle;

	private bool _locked;

	private bool _hasGamepadFocus;

	private ScrollRect _scrollRect;

	private ScrollRectEnsureVisible _scrollRectEnsureVisible;

	private bool _holdSelectionEvent;

	public bool ShowSortHint
	{
		get
		{
			if (Sortable && SortByDropdown != null)
			{
				return SortByDropdown.isActiveAndEnabled;
			}
			return false;
		}
	}

	public bool ShowSelectAllHint
	{
		get
		{
			if (Multiselect && SelectAllToggle != null)
			{
				return SelectAllToggle.isActiveAndEnabled;
			}
			return false;
		}
	}

	public bool ShowSelectHint
	{
		get
		{
			if (!ReadOnly)
			{
				return GetFocusedElement() != null;
			}
			return false;
		}
	}

	public event Action OnSelectedItemsChanged;

	public void Awake()
	{
		_scrollRect = GetComponentInChildren<ScrollRect>();
		_scrollRectEnsureVisible = ((_scrollRect != null) ? _scrollRect.GetComponent<ScrollRectEnsureVisible>() : null);
		if (SelectAllToggle != null)
		{
			SelectAllToggle.onValueChanged.AddListener(OnSelectAllToggled);
		}
		if (SortByDropdown != null)
		{
			foreach (TMP_Dropdown.OptionData option in SortByDropdown.options)
			{
				option.text = Localization.instance.Localize(option.text);
			}
			SortByDropdown.onValueChanged.AddListener(OnSortModeChanged);
		}
		if (FilterByText != null)
		{
			FilterByText.onValueChanged.AddListener(OnFilterChanged);
			SetupFilterTooltip();
		}
		Refresh();
	}

	private void SetupFilterTooltip()
	{
		GameObject gameObject = FilterByText.gameObject;
		UITooltip uITooltip = gameObject.GetComponent<UITooltip>();
		if (uITooltip == null)
		{
			uITooltip = gameObject.AddComponent<UITooltip>();
		}
		if (global::EpicLoot.EpicLoot.HasAuga)
		{
			Auga.API.Tooltip_MakeSimpleTooltip(gameObject);
		}
		else
		{
			uITooltip.m_tooltipPrefab = StoreGui.instance.m_buyButton.GetComponent<UITooltip>().m_tooltipPrefab;
		}
		uITooltip.Set(string.Empty, "$mod_epicloot_enchanting_filter_tooltip");
	}

	public void Update()
	{
		if (!_locked && HasGamepadFocus() && ZInput.IsGamepadActive() && !(ListContainer == null))
		{
			UpdateGamepadNavigation();
			if (Multiselect && SelectAllToggle != null && ZInput.GetButtonDown("JoyLStick"))
			{
				SelectAllToggle.isOn = !SelectAllToggle.isOn;
				ZInput.ResetButtonStatus("JoyLStick");
			}
			if (Sortable && SortByDropdown != null && ZInput.GetButtonDown("JoyRStick"))
			{
				int value = SortByDropdown.value;
				int count = SortByDropdown.options.Count;
				value = (value + 1) % count;
				SortByDropdown.value = value;
				ZInput.ResetButtonStatus("JoyRStick");
			}
		}
	}

	private void UpdateGamepadNavigation()
	{
		GridLayoutGroup component = ListContainer.GetComponent<GridLayoutGroup>();
		int num = ((!(component != null)) ? 1 : GetColumnCount(component));
		bool flag = false;
		int num2;
		if (ZInput.GetButtonDown("JoyLStickUp"))
		{
			num2 = -num;
		}
		else if (ZInput.GetButtonDown("JoyLStickDown"))
		{
			num2 = num;
		}
		else if (num > 1 && ZInput.GetButtonDown("JoyLStickLeft"))
		{
			num2 = -1;
			flag = true;
		}
		else
		{
			if (num <= 1 || !ZInput.GetButtonDown("JoyLStickRight"))
			{
				return;
			}
			num2 = 1;
			flag = true;
		}
		List<MultiSelectItemListElement> visible = new List<MultiSelectItemListElement>();
		ForeachVisibleElement((int _, MultiSelectItemListElement element) =>
		{
			visible.Add(element);
		});
		if (visible.Count == 0)
		{
			return;
		}
		MultiSelectItemListElement focusedElement = GetFocusedElement();
		int num3 = ((focusedElement != null) ? visible.IndexOf(focusedElement) : (-1));
		if (num3 < 0)
		{
			if (focusedElement != null)
			{
				focusedElement.GiveFocus(focused: false);
			}
			visible[0].GiveFocus(focused: true);
			CenterOnItem(visible[0]);
			return;
		}
		int num4 = num3 + num2;
		if (flag)
		{
			if (num4 < 0 || num4 >= visible.Count || num4 / num != num3 / num)
			{
				return;
			}
		}
		else if (num4 >= visible.Count)
		{
			num4 = visible.Count - 1;
		}
		if (num4 >= 0 && num4 != num3)
		{
			focusedElement.GiveFocus(focused: false);
			visible[num4].GiveFocus(focused: true);
			CenterOnItem(visible[num4]);
		}
	}

	private static int GetColumnCount(GridLayoutGroup grid)
	{
		if (grid.constraint != GridLayoutGroup.Constraint.FixedColumnCount)
		{
			return 1;
		}
		return Mathf.Max(1, grid.constraintCount);
	}

	private void CenterOnItem(MultiSelectItemListElement element)
	{
		if (_scrollRectEnsureVisible != null)
		{
			_scrollRectEnsureVisible.CenterOnItem((RectTransform)element.transform);
		}
	}

	public void ScrollWithRightStick()
	{
		GamepadScroll.ApplyRightStickY(_scrollRect);
	}

	private void OnFilterChanged(string _)
	{
		Refresh();
	}

	public void Refresh()
	{
		RefreshFilter();
		RefreshSelectAllToggle();
	}

	private void RefreshFilter()
	{
		if (FilterByText != null && !Filterable && FilterByText.gameObject.activeSelf)
		{
			FilterByText.gameObject.SetActive(value: false);
		}
		if (!Filterable || FilterByText == null || ListContainer == null)
		{
			return;
		}
		ItemSearchFilter.Query query = ItemSearchFilter.Parse(FilterByText.text);
		int childCount = ListContainer.childCount;
		for (int i = 0; i < childCount; i++)
		{
			MultiSelectItemListElement element = GetElement(i);
			if (!(element == null))
			{
				string text = ((element.ItemName == null) ? null : ItemSearchFilter.StripRichText(element.ItemName.text));
				bool active = ItemSearchFilter.Matches(query, text, element.GetEnchantmentSearchNames);
				element.gameObject.SetActive(active);
			}
		}
	}

	public void ClearFilter()
	{
		if (!(FilterByText == null) && !string.IsNullOrEmpty(FilterByText.text))
		{
			FilterByText.text = string.Empty;
		}
	}

	public void RefreshSelectAllToggle()
	{
		if (!(SelectAllToggle != null))
		{
			return;
		}
		if (!Multiselect && SelectAllToggle.gameObject.activeSelf)
		{
			SelectAllToggle.gameObject.SetActive(value: false);
			return;
		}
		int visibleCount = 0;
		int maxSelectedCount = 0;
		ForeachVisibleElement((int _, MultiSelectItemListElement element) =>
		{
			int num = visibleCount + 1;
			visibleCount = num;
			if (element.IsMaxSelected())
			{
				num = maxSelectedCount + 1;
				maxSelectedCount = num;
			}
		});
		SelectAllToggle.SetIsOnWithoutNotify(visibleCount > 0 && maxSelectedCount == visibleCount);
	}

	private void OnSelectAllToggled(bool _ = true)
	{
		if (SelectAllToggle == null)
		{
			return;
		}
		if (SelectAllToggle.isOn)
		{
			ForeachVisibleElement((int num, MultiSelectItemListElement x) =>
			{
				x.SelectMaxQuantity(noSound: true);
			});
		}
		else
		{
			ForeachVisibleElement((int num, MultiSelectItemListElement x) =>
			{
				x.Deselect(noSound: true);
			});
		}
		RefreshSelectAllToggle();
	}

	private void OnSortModeChanged(int sortModeValue)
	{
		if (Sortable && !(SortByDropdown == null))
		{
			Dictionary<IListElement, int> currentSelectionAmounts = GetCurrentSelectionAmounts();
			List<IListElement> items = currentSelectionAmounts.Keys.ToList();
			SortMode value = (SortMode)SortByDropdown.value;
			List<IListElement> list = SortItemsOrKeepOrder(value, items);
			for (int i = 0; i < list.Count; i++)
			{
				FillRow(ListContainer.GetChild(i).GetComponent<MultiSelectItemListElement>(), list[i], currentSelectionAmounts);
			}
			Refresh();
		}
	}

	public Dictionary<IListElement, int> GetCurrentSelectionAmounts()
	{
		Dictionary<IListElement, int> dictionary = new Dictionary<IListElement, int>();
		int childCount = ListContainer.childCount;
		for (int i = 0; i < childCount; i++)
		{
			MultiSelectItemListElement component = ListContainer.GetChild(i).GetComponent<MultiSelectItemListElement>();
			if (component != null && component.GetItem() != null)
			{
				dictionary.Add(component.GetListElement(), component.GetSelectedQuantity());
			}
		}
		return dictionary;
	}

	private void MakeEnoughElements(int itemCount)
	{
		int childCount = ListContainer.childCount;
		if (childCount > itemCount)
		{
			for (int num = childCount - 1; num >= itemCount; num--)
			{
				Transform child = ListContainer.GetChild(num);
				child.GetComponent<MultiSelectItemListElement>().OnSelectionChanged -= OnElementSelectionChanged;
				UnityEngine.Object.DestroyImmediate(child.gameObject);
			}
		}
		else if (childCount < itemCount)
		{
			for (int i = childCount; i < itemCount; i++)
			{
				MultiSelectItemListElement multiSelectItemListElement = UnityEngine.Object.Instantiate(ElementPrefab, ListContainer);
				multiSelectItemListElement.SuppressEvents = true;
				multiSelectItemListElement.OnSelectionChanged += OnElementSelectionChanged;
			}
		}
	}

	public void SetItems(List<IListElement> items)
	{
		int count = items.Count;
		Dictionary<IListElement, int> currentSelectionAmounts = GetCurrentSelectionAmounts();
		MultiSelectItemListElement focusedElement = GetFocusedElement();
		MakeEnoughElements(count);
		List<IListElement> list = items;
		if (Sortable && SortByDropdown != null)
		{
			SortMode value = (SortMode)SortByDropdown.value;
			list = SortItemsOrKeepOrder(value, items);
		}
		bool flag = false;
		for (int i = 0; i < count; i++)
		{
			MultiSelectItemListElement component = ListContainer.GetChild(i).GetComponent<MultiSelectItemListElement>();
			component.UseEnchantAsName = UseEnchantAsName;
			FillRow(component, list[i], currentSelectionAmounts);
			bool flag2 = HasGamepadFocus() && ((focusedElement == null && i == 0) || component == focusedElement);
			component.GiveFocus(flag2);
			if (flag2)
			{
				flag = true;
				CenterOnItem(component);
			}
		}
		if (HasGamepadFocus() && !flag && ListContainer.childCount > 0)
		{
			_hasGamepadFocus = false;
			GiveFocus(focused: true, 0);
			CenterOnItem(GetElement(0));
		}
		RefreshFilter();
		if (!_holdSelectionEvent)
		{
			OnSelectedItemsChanged?.Invoke();
		}
		RefreshSelectAllToggle();
	}

	public void SetItemsAndDeselect(List<IListElement> items)
	{
		_holdSelectionEvent = true;
		try
		{
			SetItems(items);
			DeselectAll();
		}
		finally
		{
			_holdSelectionEvent = false;
		}
		OnSelectedItemsChanged?.Invoke();
	}

	private void OnElementSelectionChanged(MultiSelectItemListElement element, bool isSelected, int selectedQuantity)
	{
		if (!Multiselect)
		{
			ForeachElement((int _, MultiSelectItemListElement x) =>
			{
				if (x != element)
				{
					x.SuppressEvents = true;
					x.Deselect(noSound: true);
					x.SuppressEvents = false;
				}
			});
		}
		OnSelectedItemsChanged?.Invoke();
		RefreshSelectAllToggle();
	}

	private static void FillRow(MultiSelectItemListElement element, IListElement item, Dictionary<IListElement, int> previousSelectionAmounts)
	{
		element.SuppressEvents = true;
		try
		{
			element.SetItem(item);
			if (previousSelectionAmounts.TryGetValue(item, out var value))
			{
				element.SelectQuantity(value, noSound: true);
			}
		}
		catch (Exception e)
		{
			MultiSelectItemListElement.ReportItemFailure(item?.GetItem(), e, shownPlainly: false);
		}
		finally
		{
			element.SuppressEvents = false;
		}
	}

	private List<IListElement> SortItemsOrKeepOrder(SortMode mode, List<IListElement> items)
	{
		try
		{
			return SortItems(mode, items).OrderBy(IsBlocked).ToList();
		}
		catch (Exception e)
		{
			MultiSelectItemListElement.ReportOnce($"sort {mode}", e, $"Could not sort an enchanting table list by {mode}, so it keeps its original order. " + "Reading an item's name or rarity (usually another mod's patch on it) threw:");
			return items;
		}
	}

	private static bool IsBlocked(IListElement element)
	{
		if (element is InventoryItemListElement inventoryItemListElement)
		{
			return inventoryItemListElement.BlockedReason != null;
		}
		return false;
	}

	public List<IListElement> SortItems(SortMode mode, List<IListElement> items)
	{
		return mode switch
		{
			SortMode.Rarity => EnchantingUIController.SortByRarity(items),
			SortMode.Name => EnchantingUIController.SortByName(items),
			SortMode.Quantity => (from x in items
				orderby x.GetItem().m_stack descending, Localization.instance.Localize(x.GetItem().m_shared.m_name)
				select x).ToList(),
			SortMode.Equipped => EnchantingUIController.SortByEquipped(items),
			_ => throw new ArgumentOutOfRangeException("mode", mode, null),
		};
	}

	public void AddEquippedSortMode()
	{
		if (!(SortByDropdown == null) && SortByDropdown.options.Count == 3)
		{
			SortByDropdown.options.Add(new TMP_Dropdown.OptionData(Localization.instance.Localize("$mod_epicloot_enchanting_equipped")));
		}
	}

	public List<Tuple<T, int>> GetSelectedItems<T>()
	{
		List<Tuple<T, int>> list = new List<Tuple<T, int>>();
		int childCount = ListContainer.childCount;
		for (int i = 0; i < childCount; i++)
		{
			MultiSelectItemListElement element = GetElement(i);
			if (IsVisible(element))
			{
				int selectedQuantity = element.GetSelectedQuantity();
				if (selectedQuantity > 0)
				{
					list.Add(new Tuple<T, int>((T)element.GetListElement(), selectedQuantity));
				}
			}
		}
		return list;
	}

	public Tuple<T, int> GetSingleSelectedItem<T>()
	{
		int childCount = ListContainer.childCount;
		for (int i = 0; i < childCount; i++)
		{
			MultiSelectItemListElement element = GetElement(i);
			if (IsVisible(element))
			{
				int selectedQuantity = element.GetSelectedQuantity();
				if (selectedQuantity > 0)
				{
					return new Tuple<T, int>((T)element.GetListElement(), selectedQuantity);
				}
			}
		}
		return null;
	}

	public void Lock()
	{
		_locked = true;
		if (SortByDropdown != null)
		{
			SortByDropdown.interactable = false;
		}
		if (FilterByText != null)
		{
			FilterByText.interactable = false;
		}
		if (SelectAllToggle != null)
		{
			SelectAllToggle.interactable = false;
		}
		ForeachElement((int _, MultiSelectItemListElement e) =>
		{
			e.Lock();
		});
	}

	public void Unlock()
	{
		_locked = false;
		if (SortByDropdown != null)
		{
			SortByDropdown.interactable = Sortable && !ReadOnly;
		}
		if (FilterByText != null)
		{
			FilterByText.interactable = Filterable && !ReadOnly;
		}
		if (SelectAllToggle != null)
		{
			SelectAllToggle.interactable = Multiselect && !ReadOnly;
		}
		ForeachElement((int _, MultiSelectItemListElement e) =>
		{
			e.Unlock();
		});
	}

	private MultiSelectItemListElement GetElement(int index)
	{
		Transform child = ListContainer.GetChild(index);
		if (!(child == null))
		{
			return child.GetComponent<MultiSelectItemListElement>();
		}
		return null;
	}

	private static bool IsVisible(MultiSelectItemListElement element)
	{
		if (element != null)
		{
			return element.gameObject.activeSelf;
		}
		return false;
	}

	public void ForeachElement(Action<int, MultiSelectItemListElement> func)
	{
		if (ListContainer == null)
		{
			return;
		}
		int childCount = ListContainer.childCount;
		for (int i = 0; i < childCount; i++)
		{
			MultiSelectItemListElement element = GetElement(i);
			if (element != null)
			{
				func(i, element);
			}
		}
	}

	public void ForeachVisibleElement(Action<int, MultiSelectItemListElement> func)
	{
		ForeachElement((int i, MultiSelectItemListElement element) =>
		{
			if (IsVisible(element))
			{
				func(i, element);
			}
		});
	}

	public void DeselectAll()
	{
		SuppressEvents(suppress: true);
		ForeachElement((int _, MultiSelectItemListElement e) =>
		{
			e.Deselect(noSound: true);
		});
		SuppressEvents(suppress: false);
		if (!_holdSelectionEvent)
		{
			OnSelectedItemsChanged?.Invoke();
		}
		RefreshSelectAllToggle();
	}

	public void SuppressEvents(bool suppress)
	{
		ForeachElement((int _, MultiSelectItemListElement e) =>
		{
			e.SuppressEvents = suppress;
		});
	}

	public void GiveFocus(bool focused, int tryFocusIndex)
	{
		if (_hasGamepadFocus == focused)
		{
			return;
		}
		_hasGamepadFocus = focused;
		int focusIndex = (focused ? Mathf.Clamp(tryFocusIndex, 0, ListContainer.childCount - 1) : (-1));
		ForeachElement((int i, MultiSelectItemListElement e) =>
		{
			bool flag = i == focusIndex;
			e.GiveFocus(flag);
			if (flag)
			{
				CenterOnItem(e);
			}
		});
	}

	public bool HasGamepadFocus()
	{
		return _hasGamepadFocus;
	}

	public MultiSelectItemListElement GetFocusedElement()
	{
		if (ListContainer == null || !ZInput.IsGamepadActive())
		{
			return null;
		}
		int childCount = ListContainer.childCount;
		for (int i = 0; i < childCount; i++)
		{
			Transform child = ListContainer.GetChild(i);
			if (!(child == null))
			{
				MultiSelectItemListElement component = child.GetComponent<MultiSelectItemListElement>();
				if (component != null && component.HasGamepadFocus())
				{
					return component;
				}
			}
		}
		return null;
	}

	public int GetItemCount()
	{
		if (ListContainer == null)
		{
			return 0;
		}
		int childCount = ListContainer.childCount;
		int num = 0;
		for (int i = 0; i < childCount; i++)
		{
			Transform child = ListContainer.GetChild(i);
			if (child != null && child.gameObject.activeSelf)
			{
				num++;
			}
		}
		return num;
	}

	public bool IsGrid()
	{
		if (ListContainer != null)
		{
			return ListContainer.GetComponent<GridLayoutGroup>() != null;
		}
		return false;
	}

	public int GetFocusedIndex()
	{
		MultiSelectItemListElement focusedElement = GetFocusedElement();
		if (!(focusedElement != null))
		{
			return -1;
		}
		return focusedElement.transform.GetSiblingIndex();
	}
}
