using System;
using JetBrains.Annotations;
using UnityEngine;
using UnityEngine.UI;

namespace EpicLoot.Adventure.Feature;

public abstract class MerchantListPanel<T> : IMerchantListPanel where T : Component, IMerchantPanelListElement
{
	public RectTransform List;

	public Transform Header;

	public T ElementPrefab;

	public Button MainButton;

	public Text RefreshTime;

	private readonly ScrollRectEnsureVisible _ensureVisible;

	protected int _currentInterval = -1;

	protected int _selectedItemIndex = -1;

	private bool _actionInFlight;

	private float _actionStarted;

	private const float ActionTimeout = 60f;

	protected bool TryBeginAction()
	{
		if (_actionInFlight && Time.unscaledTime - _actionStarted <= 60f)
		{
			return false;
		}
		_actionInFlight = true;
		_actionStarted = Time.unscaledTime;
		return true;
	}

	protected void EndAction()
	{
		_actionInFlight = false;
	}

	protected MerchantListPanel(RectTransform list, Transform header, T elementPrefab, Button button, [CanBeNull] Text refreshTime)
	{
		List = list;
		Header = header;
		_ensureVisible = list.GetComponentInParent<ScrollRectEnsureVisible>();
		ElementPrefab = elementPrefab;
		ElementPrefab.gameObject.SetActive(value: false);
		DisableNavigation(elementPrefab);
		MainButton = button;
		MainButton.onClick.AddListener(OnMainButtonClicked);
		RefreshTime = refreshTime;
	}

	private static void DisableNavigation(T elementPrefab)
	{
		Button button = elementPrefab.GetButton();
		if (!(button == null))
		{
			Navigation navigation = button.navigation;
			navigation.mode = Navigation.Mode.None;
			button.navigation = navigation;
		}
	}

	public abstract bool NeedsRefresh();

	public abstract void RefreshItems(Currencies currencies);

	public abstract void UpdateRefreshTime();

	public abstract void RefreshButton(Currencies playerCurrencies);

	protected abstract void OnMainButtonClicked();

	public virtual void UpdateAffordability(Currencies currencies)
	{
	}

	protected void ForEachElement(Action<T> action)
	{
		for (int i = 0; i < List.childCount; i++)
		{
			T component = List.GetChild(i).GetComponent<T>();
			if (component != null)
			{
				action(component);
			}
		}
	}

	public virtual Button GetMainButton()
	{
		return MainButton;
	}

	public virtual Button GetSecondaryButton()
	{
		return null;
	}

	public Transform GetHeader()
	{
		return Header;
	}

	public int GetItemCount()
	{
		return List.childCount;
	}

	public int GetSelectedIndex()
	{
		return _selectedItemIndex;
	}

	public bool SelectIndex(int index)
	{
		if (index < 0 || index >= List.childCount)
		{
			return false;
		}
		OnItemSelected(index);
		T selectedItem = GetSelectedItem();
		if (selectedItem == null)
		{
			return false;
		}
		if (_ensureVisible != null)
		{
			_ensureVisible.CenterOnItem((RectTransform)selectedItem.transform);
		}
		Button button = selectedItem.GetButton();
		if (button != null)
		{
			button.Select();
		}
		return true;
	}

	public void ClearSelection()
	{
		OnItemSelected(-1);
	}

	protected void UpdateRefreshTime(int seconds)
	{
		if (RefreshTime != null)
		{
			RefreshTime.text = Localization.instance.Localize(ConvertSecondsToDisplayTime(seconds));
		}
	}

	protected virtual T GetSelectedItem()
	{
		for (int i = 0; i < List.childCount; i++)
		{
			if (i == _selectedItemIndex)
			{
				return List.GetChild(i).GetComponent<T>();
			}
		}
		return null;
	}

	protected virtual void OnItemSelected(int index)
	{
		_selectedItemIndex = index;
		for (int i = 0; i < List.childCount; i++)
		{
			List.GetChild(i).GetComponent<T>().SetSelected(i == _selectedItemIndex);
		}
	}

	protected static string ConvertSecondsToDisplayTime(int seconds)
	{
		if (seconds < 0)
		{
			return "$mod_epicloot_merchant_unknown";
		}
		TimeSpan timeSpan = new TimeSpan(0, 0, 0, seconds);
		if (timeSpan.Days > 0)
		{
			return timeSpan.ToString("d'$mod_epicloot_merchant_days 'h'$mod_epicloot_merchant_hours 'm'$mod_epicloot_merchant_minutes 's'$mod_epicloot_merchant_seconds'");
		}
		if (timeSpan.Hours > 0)
		{
			return timeSpan.ToString("h'$mod_epicloot_merchant_hours 'm'$mod_epicloot_merchant_minutes 's'$mod_epicloot_merchant_seconds'");
		}
		return timeSpan.ToString("m'$mod_epicloot_merchant_minutes 's'$mod_epicloot_merchant_seconds'");
	}

	protected void DestroyAllListElementsInList()
	{
		for (int num = List.childCount - 1; num >= 0; num--)
		{
			UnityEngine.Object.DestroyImmediate(List.GetChild(num).gameObject);
		}
		_selectedItemIndex = -1;
	}
}
