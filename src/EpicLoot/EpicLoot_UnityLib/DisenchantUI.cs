using System;
using System.Collections.Generic;
using System.Linq;
using EpicLoot.Compatibility;
using EpicLoot.CraftingV2;
using JetBrains.Annotations;
using TMPro;
using UnityEngine;

namespace EpicLoot_UnityLib;

public class DisenchantUI : EnchantingTableUIPanelBase
{
	public TMP_Text CostLabel;

	public MultiSelectItemList CostList;

	public EnchantBonus BonusPanel;

	[UsedImplicitly]
	public void OnEnable()
	{
		List<InventoryItemListElement> disenchantItems = EnchantingUIController.GetDisenchantItems();
		AvailableItems.SetItemsAndDeselect(disenchantItems.Cast<IListElement>().ToList());
	}

	protected override void DoMainAction()
	{
		Cancel();
		Tuple<IListElement, int> singleSelectedItem = AvailableItems.GetSingleSelectedItem<IListElement>();
		if (singleSelectedItem?.Item1.GetItem() == null)
		{
			return;
		}
		ItemDrop.ItemData item = singleSelectedItem.Item1.GetItem();
		if (ItemFavorites.IsProtected(item))
		{
			return;
		}
		if (!InventoryManagement.Instance.IsEditable(item))
		{
			Debug.LogWarning("[Disenchant Item] Cancelled: the item is no longer held anywhere the change would be saved.");
			EnchantingTableUIPanelBase.NotifyItemsUnavailable(item);
			RefreshAvailableItems();
			return;
		}
		List<InventoryItemListElement> disenchantCost = EnchantingUIController.GetDisenchantCost(item);
		if (!EnchantingTableUIPanelBase.LocalPlayerCanAffordCost(disenchantCost))
		{
			Player.m_localPlayer.Message(MessageHud.MessageType.Center, "$msg_missingrequirement");
			return;
		}
		PayThen(new InventoryManagement.Payment().Cost(disenchantCost), (InventoryManagement.Receipt receipt) =>
		{
			if (!InventoryManagement.Instance.IsEditable(item))
			{
				receipt.Refund();
				EnchantingTableUIPanelBase.NotifyItemsUnavailable(item);
				RefreshAvailableItems();
			}
			else
			{
				List<InventoryItemListElement> list = EnchantingUIController.DisenchantItem(item, out var bonusRolled);
				if (bonusRolled)
				{
					EnchantingTableUI.instance.PlayEnchantBonusSFX();
					BonusPanel.Show();
				}
				if (list.Count > 0)
				{
					EnchantingTableUIPanelBase.GiveItemsToPlayer(list);
				}
				RefreshAvailableItems();
			}
		}, RefreshAvailableItems);
	}

	public void RefreshAvailableItems()
	{
		List<InventoryItemListElement> disenchantItems = EnchantingUIController.GetDisenchantItems();
		AvailableItems.SetItemsAndDeselect(disenchantItems.Cast<IListElement>().ToList());
	}

	protected override void OnSelectedItemsChanged()
	{
		Tuple<InventoryItemListElement, int> singleSelectedItem = AvailableItems.GetSingleSelectedItem<InventoryItemListElement>();
		if (singleSelectedItem != null)
		{
			CostLabel.enabled = true;
			List<InventoryItemListElement> disenchantCost = EnchantingUIController.GetDisenchantCost(singleSelectedItem.Item1.GetItem());
			CostList.SetItems(disenchantCost.Cast<IListElement>().ToList());
			Tuple<float, float> featureCurrentValue = EnchantingTableUI.instance.SourceTable.GetFeatureCurrentValue(EnchantingFeature.Disenchant);
			int num = ((!float.IsNaN(featureCurrentValue.Item2)) ? ((int)featureCurrentValue.Item2) : 0);
			if (num > 0 && disenchantCost.Count > 0)
			{
				CostLabel.text = Localization.instance.Localize("$mod_epicloot_disenchantcost <color=#EAA800>($mod_epicloot_disenchantcostreduction)</color>", num.ToString());
			}
			else
			{
				CostLabel.text = Localization.instance.Localize("$mod_epicloot_disenchantcost");
			}
			bool flag = EnchantingTableUIPanelBase.LocalPlayerCanAffordCost(disenchantCost);
			bool flag2 = EnchantingTableUI.instance.SourceTable.IsFeatureUnlocked(EnchantingFeature.Disenchant);
			MainButton.interactable = flag2 & flag;
		}
		else
		{
			CostList.SetItems(new List<IListElement>());
			CostLabel.enabled = false;
			MainButton.interactable = false;
		}
	}
}
