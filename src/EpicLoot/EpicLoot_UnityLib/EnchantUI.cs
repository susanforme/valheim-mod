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

public class EnchantUI : EnchantingTableUIPanelBase
{
	public TMP_Text EnchantInfo;

	public Scrollbar EnchantInfoScrollbar;

	public List<Toggle> RarityButtons;

	[Header("Cost")]
	public TMP_Text CostLabel;

	public MultiSelectItemList CostList;

	public AudioClip[] EnchantCompleteSFX;

	private ItemRarity _rarity;

	private GameObject _successDialog;

	public override void Awake()
	{
		base.Awake();
		MagicTextShimmer.Ensure(EnchantInfo);
		if (RarityButtons.Count > 0)
		{
			RarityButtons[0].group.EnsureValidState();
		}
		for (int i = 0; i < RarityButtons.Count; i++)
		{
			RarityButtons[i].onValueChanged.AddListener((bool isOn) =>
			{
				if (isOn)
				{
					RefreshRarity();
				}
			});
		}
	}

	[UsedImplicitly]
	public void OnEnable()
	{
		EnchantingUIController.SetupUIAudioSources(gameObject);
		_rarity = ItemRarity.Magic;
		OnRarityChanged();
		RarityButtons[0].isOn = true;
		List<InventoryItemListElement> enchantableItems = EnchantingUIController.GetEnchantableItems();
		AvailableItems.SetItems(enchantableItems.Cast<IListElement>().ToList());
	}

	public override void Update()
	{
		base.Update();
		if (!_locked && ZInput.IsGamepadActive())
		{
			if (ZInput.GetButtonDown("JoyButtonY"))
			{
				int index = (int)(_rarity + 1) % RarityButtons.Count;
				RarityButtons[index].isOn = true;
				ZInput.ResetButtonStatus("JoyButtonY");
			}
			GamepadScroll.ApplyRightStickY(EnchantInfoScrollbar);
		}
		if (_successDialog != null && !_successDialog.activeSelf)
		{
			Unlock();
			UnityEngine.Object.Destroy(_successDialog);
			_successDialog = null;
		}
	}

	public void RefreshRarity()
	{
		ItemRarity rarity = _rarity;
		for (int i = 0; i < RarityButtons.Count; i++)
		{
			if (RarityButtons[i].isOn)
			{
				_rarity = (ItemRarity)i;
			}
		}
		if (rarity != _rarity)
		{
			OnRarityChanged();
		}
	}

	public void OnRarityChanged()
	{
		Tuple<InventoryItemListElement, int> singleSelectedItem = AvailableItems.GetSingleSelectedItem<InventoryItemListElement>();
		if (singleSelectedItem?.Item1.GetItem() == null)
		{
			MainButton.interactable = false;
			EnchantInfo.text = "";
			CostLabel.enabled = false;
			CostList.SetItems(new List<IListElement>());
			return;
		}
		ItemDrop.ItemData item = singleSelectedItem.Item1.GetItem();
		string enchantInfo = EnchantingUIController.GetEnchantInfo(item, _rarity);
		EnchantInfo.text = enchantInfo;
		ScrollEnchantInfoToTop();
		CostLabel.enabled = true;
		List<InventoryItemListElement> enchantCost = EnchantingUIController.GetEnchantCost(item, _rarity);
		CostList.SetItems(enchantCost.Cast<IListElement>().ToList());
		bool flag = EnchantingTableUIPanelBase.LocalPlayerCanAffordCost(enchantCost);
		bool flag2 = EnchantingTableUI.instance.SourceTable.IsFeatureUnlocked(EnchantingFeature.Enchant);
		MainButton.interactable = flag2 & flag;
	}

	private void ScrollEnchantInfoToTop()
	{
		EnchantInfoScrollbar.value = 1f;
	}

	protected override void DoMainAction()
	{
		Tuple<InventoryItemListElement, int> tuple = AvailableItems.GetSelectedItems<InventoryItemListElement>().FirstOrDefault();
		Cancel();
		if (tuple?.Item1.GetItem() == null)
		{
			return;
		}
		ItemDrop.ItemData item = tuple.Item1.GetItem();
		if (!InventoryManagement.Instance.IsEditable(item))
		{
			Debug.LogWarning("[Enchant Item] Cancelled: the item is no longer held anywhere the change would be saved.");
			EnchantingTableUIPanelBase.NotifyItemsUnavailable(item);
			RefreshAvailableItems();
			return;
		}
		List<InventoryItemListElement> enchantCost = EnchantingUIController.GetEnchantCost(item, _rarity);
		ItemRarity rarity = _rarity;
		PayThen(new InventoryManagement.Payment().Cost(enchantCost), (InventoryManagement.Receipt receipt) =>
		{
			if (!InventoryManagement.Instance.IsEditable(item))
			{
				receipt.Refund();
				EnchantingTableUIPanelBase.NotifyItemsUnavailable(item);
				RefreshAvailableItems();
			}
			else
			{
				if (_successDialog != null)
				{
					UnityEngine.Object.Destroy(_successDialog);
				}
				DeselectAll();
				Lock();
				_successDialog = EnchantingUIController.EnchantItemAndReturnSuccessDialog(item, rarity);
				RefreshAvailableItems();
			}
		}, RefreshAvailableItems);
	}

	protected override AudioClip GetCompleteAudioClip()
	{
		return EnchantCompleteSFX[Mathf.Min((int)_rarity, EnchantCompleteSFX.Length - 1)];
	}

	public void RefreshAvailableItems()
	{
		List<InventoryItemListElement> enchantableItems = EnchantingUIController.GetEnchantableItems();
		AvailableItems.SetItemsAndDeselect(enchantableItems.Cast<IListElement>().ToList());
	}

	protected override void OnSelectedItemsChanged()
	{
		OnRarityChanged();
	}

	public override bool CanCancel()
	{
		if (!base.CanCancel())
		{
			if (_successDialog != null)
			{
				return _successDialog.activeSelf;
			}
			return false;
		}
		return true;
	}

	public override void Cancel()
	{
		base.Cancel();
		if (_successDialog != null && _successDialog.activeSelf)
		{
			UnityEngine.Object.Destroy(_successDialog);
			_successDialog = null;
		}
		OnRarityChanged();
	}

	public override void Lock()
	{
		base.Lock();
		foreach (Toggle rarityButton in RarityButtons)
		{
			rarityButton.interactable = false;
		}
	}

	public override void Unlock()
	{
		base.Unlock();
		foreach (Toggle rarityButton in RarityButtons)
		{
			rarityButton.interactable = true;
		}
	}
}
