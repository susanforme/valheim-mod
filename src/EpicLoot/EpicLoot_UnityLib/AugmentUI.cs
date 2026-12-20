using System;
using System.Collections.Generic;
using System.Linq;
using EpicLoot;
using EpicLoot.CraftingV2;
using JetBrains.Annotations;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EpicLoot_UnityLib;

public class AugmentUI : EnchantingTableUIPanelBase
{
	public TMP_Text AvailableEffectsText;

	public TMP_Text AvailableEffectsHeader;

	public Scrollbar AvailableEffectsScrollbar;

	public RectTransform EnchantList;

	public GameObject EnchantmentListPrefab;

	[Header("Cost")]
	public TMP_Text CostLabel;

	public MultiSelectItemList CostList;

	private int _augmentIndex;

	private GameObject _choiceDialog;

	private List<Toggle> _AugmentSelectors = new List<Toggle>();

	private ScrollRectEnsureVisible _enchantListEnsureVisible;

	public override void Awake()
	{
		base.Awake();
		AvailableItems.AddEquippedSortMode();
		MagicTextShimmer.Ensure(AvailableEffectsText);
		_enchantListEnsureVisible = EnchantList.GetComponentInParent<ScrollRectEnsureVisible>(includeInactive: true);
	}

	[UsedImplicitly]
	public void OnEnable()
	{
		if (EnchantList.childCount > 0)
		{
			foreach (Transform enchant in EnchantList)
			{
				UnityEngine.Object.Destroy(enchant.gameObject);
			}
		}
		_AugmentSelectors.Clear();
		_augmentIndex = -1;
		if (AvailableEffectsHeader != null)
		{
			int num = 2;
			Tuple<float, float> featureCurrentValue = EnchantingTableUI.instance.SourceTable.GetFeatureCurrentValue(EnchantingFeature.Augment);
			if (!float.IsNaN(featureCurrentValue.Item1))
			{
				num = (int)featureCurrentValue.Item1;
			}
			string text = ((num > 2) ? "<color=#EAA800>" : "");
			string text2 = ((num > 2) ? "</color>" : "");
			AvailableEffectsHeader.text = Localization.instance.Localize("$mod_epicloot_augment_availableeffects " + text + "($mod_epicloot_augment_choices)" + text2, num.ToString());
		}
		OnAugmentIndexChanged();
		List<InventoryItemListElement> augmentableItems = EnchantingUIController.GetAugmentableItems();
		AvailableItems.SetItems(augmentableItems.Cast<IListElement>().ToList());
		DeselectAll();
	}

	public override void Update()
	{
		base.Update();
		if (!_locked && ZInput.IsGamepadActive())
		{
			if (ZInput.GetButtonDown("JoyButtonY"))
			{
				int count = _AugmentSelectors.Count;
				if (count > 0)
				{
					int num = (_augmentIndex + 1) % count;
					for (int i = 0; i < count; i++)
					{
						if (_AugmentSelectors[num].interactable)
						{
							break;
						}
						num = (num + 1) % count;
					}
					_AugmentSelectors[num].isOn = true;
					if (_enchantListEnsureVisible != null)
					{
						_enchantListEnsureVisible.CenterOnItem((RectTransform)_AugmentSelectors[num].transform);
					}
				}
				ZInput.ResetButtonStatus("JoyButtonY");
			}
			GamepadScroll.ApplyRightStickY(AvailableEffectsScrollbar);
		}
		if (!(_choiceDialog != null) || _choiceDialog.activeSelf)
		{
			return;
		}
		Unlock();
		UnityEngine.Object.Destroy(_choiceDialog);
		_choiceDialog = null;
		Cancel();
		AvailableItems.ForeachElement((int num2, MultiSelectItemListElement e) =>
		{
			if (e.IsSelected())
			{
				e.SetItem(e.GetListElement());
				e.Refresh();
			}
		});
		RefreshAugmentSelectors();
		OnAugmentIndexChanged();
	}

	public void SelectAugmentIndex(int index)
	{
		if (index != _augmentIndex)
		{
			_augmentIndex = index;
			OnAugmentIndexChanged();
		}
	}

	public void OnAugmentIndexChanged()
	{
		Tuple<InventoryItemListElement, int> singleSelectedItem = AvailableItems.GetSingleSelectedItem<InventoryItemListElement>();
		if (singleSelectedItem?.Item1.GetItem() == null)
		{
			MainButton.interactable = false;
			AvailableEffectsText.text = "";
			CostLabel.enabled = false;
			CostList.SetItems(new List<IListElement>());
			_augmentIndex = -1;
			return;
		}
		if (_augmentIndex < 0)
		{
			AvailableEffectsText.text = string.Empty;
			CostLabel.enabled = false;
			CostList.SetItems(new List<IListElement>());
			MainButton.interactable = false;
			return;
		}
		ItemDrop.ItemData item = singleSelectedItem.Item1.GetItem();
		string availableAugmentEffects = EnchantingUIController.GetAvailableAugmentEffects(item, _augmentIndex);
		AvailableEffectsText.text = availableAugmentEffects;
		ScrollEnchantInfoToTop();
		CostLabel.enabled = true;
		List<InventoryItemListElement> augmentCost = EnchantingUIController.GetAugmentCost(item, _augmentIndex);
		CostList.SetItems(augmentCost.Cast<IListElement>().ToList());
		Tuple<float, float> featureCurrentValue = EnchantingTableUI.instance.SourceTable.GetFeatureCurrentValue(EnchantingFeature.Augment);
		float num = (float.IsNaN(featureCurrentValue.Item2) ? 0f : featureCurrentValue.Item2);
		if (num > 0f)
		{
			CostLabel.text = Localization.instance.Localize("$mod_epicloot_augmentcost " + $"<color=#EAA800>(-{num}% $item_coins!)</color>");
		}
		else
		{
			CostLabel.text = Localization.instance.Localize("$mod_epicloot_augmentcost");
		}
		bool flag = EnchantingTableUIPanelBase.LocalPlayerCanAffordCost(augmentCost);
		bool flag2 = EnchantingTableUI.instance.SourceTable.IsFeatureUnlocked(EnchantingFeature.Augment);
		MainButton.interactable = (flag2 & flag) && _augmentIndex >= 0;
	}

	private void ScrollEnchantInfoToTop()
	{
		AvailableEffectsScrollbar.value = 1f;
	}

	protected override void DoMainAction()
	{
		Tuple<InventoryItemListElement, int> singleSelectedItem = AvailableItems.GetSingleSelectedItem<InventoryItemListElement>();
		if (singleSelectedItem?.Item1.GetItem() == null)
		{
			Cancel();
			return;
		}
		ItemDrop.ItemData item = singleSelectedItem.Item1.GetItem();
		if (!InventoryManagement.Instance.IsEditable(item))
		{
			Debug.LogWarning("[Augment Item] Cancelled: the item is no longer held anywhere the change would be saved.");
			EnchantingTableUIPanelBase.NotifyItemsUnavailable(item);
			Cancel();
			AvailableItems.SetItems(EnchantingUIController.GetAugmentableItems().Cast<IListElement>().ToList());
			DeselectAll();
			return;
		}
		List<InventoryItemListElement> augmentCost = EnchantingUIController.GetAugmentCost(item, _augmentIndex);
		int augmentIndex = _augmentIndex;
		PayThen(new InventoryManagement.Payment().Cost(augmentCost), (InventoryManagement.Receipt receipt) =>
		{
			if (!InventoryManagement.Instance.IsEditable(item))
			{
				receipt.Refund();
				EnchantingTableUIPanelBase.NotifyItemsUnavailable(item);
				AvailableItems.SetItems(EnchantingUIController.GetAugmentableItems().Cast<IListElement>().ToList());
				DeselectAll();
			}
			else
			{
				if (_choiceDialog != null)
				{
					UnityEngine.Object.Destroy(_choiceDialog);
				}
				_choiceDialog = EnchantingUIController.AugmentItem(item, augmentIndex);
				if (_choiceDialog == null)
				{
					receipt.Refund();
				}
				else
				{
					EnchantingUIController.SetupUIAudioSources(_choiceDialog);
					Lock();
				}
			}
		}, () =>
		{
			Cancel();
		});
	}

	protected override void OnSelectedItemsChanged()
	{
		ItemDrop.ItemData itemData = AvailableItems.GetSingleSelectedItem<InventoryItemListElement>()?.Item1.GetItem();
		RefreshAugmentSelectors();
		if (itemData == null)
		{
			AvailableEffectsText.text = string.Empty;
		}
		_augmentIndex = _AugmentSelectors.FindIndex((Toggle selector) => selector.interactable);
		HighlightSelectedAugment();
		OnAugmentIndexChanged();
	}

	private void RefreshAugmentSelectors()
	{
		Tuple<InventoryItemListElement, int> singleSelectedItem = AvailableItems.GetSingleSelectedItem<InventoryItemListElement>();
		if (EnchantList.childCount > 0)
		{
			foreach (Transform enchant in EnchantList)
			{
				UnityEngine.Object.Destroy(enchant.gameObject);
			}
		}
		_AugmentSelectors.Clear();
		if (singleSelectedItem == null || singleSelectedItem.Item1 == null)
		{
			return;
		}
		foreach (Tuple<string, bool> enchantmentEffect in EnchantingUIController.GetEnchantmentEffects(singleSelectedItem?.Item1.GetItem()))
		{
			GameObject gameObject = UnityEngine.Object.Instantiate(EnchantmentListPrefab, EnchantList);
			TMP_Text componentInChildren = gameObject.GetComponentInChildren<TMP_Text>(includeInactive: true);
			Toggle enchantmentbutton = gameObject.GetComponent<Toggle>();
			EnchantingUIController.SetupUIAudioSources(gameObject);
			_AugmentSelectors.Add(enchantmentbutton);
			enchantmentbutton.onValueChanged.AddListener((bool isOn) =>
			{
				if (isOn)
				{
					SelectAugmentIndex(_AugmentSelectors.IndexOf(enchantmentbutton));
				}
			});
			if (componentInChildren != null)
			{
				componentInChildren.text = enchantmentEffect.Item1;
				MagicTextShimmer.Ensure(componentInChildren);
			}
			if (!enchantmentEffect.Item2)
			{
				enchantmentbutton.interactable = false;
			}
			gameObject.SetActive(value: true);
		}
		HighlightSelectedAugment();
	}

	private void HighlightSelectedAugment()
	{
		for (int i = 0; i < _AugmentSelectors.Count; i++)
		{
			_AugmentSelectors[i].SetIsOnWithoutNotify(i == _augmentIndex);
		}
	}

	public override bool CanCancel()
	{
		if (!base.CanCancel())
		{
			if (_choiceDialog != null)
			{
				return _choiceDialog.activeSelf;
			}
			return false;
		}
		return true;
	}

	public override void Cancel()
	{
		base.Cancel();
		OnAugmentIndexChanged();
	}

	public override void Lock()
	{
		base.Lock();
		foreach (Toggle augmentSelector in _AugmentSelectors)
		{
			augmentSelector.interactable = false;
		}
	}

	public override void Unlock()
	{
		base.Unlock();
		foreach (Toggle augmentSelector in _AugmentSelectors)
		{
			augmentSelector.interactable = true;
		}
	}
}
