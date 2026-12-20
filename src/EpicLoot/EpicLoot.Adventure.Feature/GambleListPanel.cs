using System.Collections.Generic;
using EpicLoot.Config;
using UnityEngine;
using UnityEngine.UI;

namespace EpicLoot.Adventure.Feature;

public class GambleListPanel : MerchantListPanel<BuyListElement>
{
	private readonly MerchantPanel _merchantPanel;

	public GambleListPanel(MerchantPanel merchantPanel, BuyListElement elementPrefab)
		: base(merchantPanel.transform.Find("Gamble/Panel/ItemList") as RectTransform, merchantPanel.transform.Find("Gamble/Title"), elementPrefab, merchantPanel.transform.Find("Gamble/GambleBuyButton").GetComponent<Button>(), merchantPanel.transform.Find("Gamble/TimeLeft").GetComponent<Text>())
	{
		_merchantPanel = merchantPanel;
	}

	public override bool NeedsRefresh()
	{
		return _currentInterval != AdventureDataManager.Gamble.GetCurrentInterval();
	}

	public override void UpdateAffordability(Currencies currencies)
	{
		ForEachElement((BuyListElement x) =>
		{
			x.ApplyAffordability(currencies);
		});
	}

	public override void RefreshButton(Currencies playerCurrencies)
	{
		BuyListElement selectedItem = GetSelectedItem();
		MainButton.interactable = selectedItem != null && selectedItem.CanAfford(playerCurrencies);
		UITooltip component = MainButton.GetComponent<UITooltip>();
		if (component != null)
		{
			component.m_text = "";
			if (selectedItem != null && !selectedItem.CanAfford(playerCurrencies))
			{
				component.m_text = "$mod_epicloot_merchant_cannotafford";
			}
		}
	}

	public override void UpdateRefreshTime()
	{
		UpdateRefreshTime(AdventureDataManager.Gamble.GetSecondsUntilRefresh());
	}

	public override void RefreshItems(Currencies currencies)
	{
		List<SecretStashItemInfo> gambleItems = AdventureDataManager.Gamble.GetGambleItems();
		_currentInterval = AdventureDataManager.Gamble.GetCurrentInterval();
		DestroyAllListElementsInList();
		for (int i = 0; i < gambleItems.Count; i++)
		{
			SecretStashItemInfo itemInfo = gambleItems[i];
			BuyListElement buyListElement = Object.Instantiate(ElementPrefab, List);
			buyListElement.gameObject.SetActive(value: true);
			buyListElement.SetItem(itemInfo, currencies);
			int i2 = i;
			buyListElement.OnSelected += (SecretStashItemInfo x) =>
			{
				OnItemSelected(i2);
			};
			buyListElement.SetSelected(i == _selectedItemIndex);
		}
	}

	protected override void OnMainButtonClicked()
	{
		Player localPlayer = Player.m_localPlayer;
		BuyListElement selectedItem = GetSelectedItem();
		if (localPlayer == null || selectedItem == null)
		{
			return;
		}
		SecretStashItemInfo itemInfo = selectedItem.ItemInfo;
		if (_merchantPanel.BuyItem(localPlayer, selectedItem))
		{
			AdventureDataManager.Gamble.RecordGamblePurchase(localPlayer, itemInfo);
			if (ELConfig.RemovePurchasedGambles.Value)
			{
				RefreshItems(_merchantPanel.GetPlayerCurrencies());
			}
		}
	}
}
