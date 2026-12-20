using System.Collections.Generic;
using EpicLoot_UnityLib;
using UnityEngine;
using UnityEngine.UI;

namespace EpicLoot.Adventure.Feature;

internal class TreasureMapListPanel : MerchantListPanel<TreasureMapListElement>
{
	private readonly MerchantPanel _merchantPanel;

	public TreasureMapListPanel(MerchantPanel merchantPanel, TreasureMapListElement elementPrefab)
		: base(merchantPanel.transform.Find("TreasureMap/Panel/ItemList") as RectTransform, merchantPanel.transform.Find("TreasureMap/Title"), elementPrefab, merchantPanel.transform.Find("TreasureMap/TreasureMapBuyButton").GetComponent<Button>(), merchantPanel.transform.Find("TreasureMap/TimeLeft").GetComponent<Text>())
	{
		_merchantPanel = merchantPanel;
	}

	public override bool NeedsRefresh()
	{
		return _currentInterval != AdventureDataManager.TreasureMaps.GetCurrentInterval();
	}

	public override void UpdateAffordability(Currencies currencies)
	{
		ForEachElement((TreasureMapListElement x) =>
		{
			x.ApplyAffordability(currencies.Coins);
		});
	}

	public override void RefreshButton(Currencies playerCurrencies)
	{
		TreasureMapListElement selectedItem = GetSelectedItem();
		MainButton.interactable = selectedItem != null && selectedItem.CanAfford && !selectedItem.AlreadyPurchased;
		UITooltip component = MainButton.GetComponent<UITooltip>();
		if (component != null)
		{
			component.m_text = "";
			if (selectedItem != null && !selectedItem.CanAfford)
			{
				component.m_text = "$mod_epicloot_merchant_cannotafford";
			}
			else if (selectedItem != null && selectedItem.AlreadyPurchased)
			{
				component.m_text = "$mod_epicloot_merchant_purchasedtooltip";
			}
		}
	}

	protected override void OnMainButtonClicked()
	{
		Player localPlayer = Player.m_localPlayer;
		if (!(localPlayer == null))
		{
			TreasureMapListElement selectedItem = GetSelectedItem();
			if (!(selectedItem == null) && TryBeginAction())
			{
				AdventureCacheDriver.Run(AdventureDataManager.TreasureMaps.SpawnTreasureChest(selectedItem.Biome, localPlayer, selectedItem.Price, OnSpawnTreasureChest));
			}
		}
	}

	private void OnSpawnTreasureChest(int price, bool success, Vector3 position)
	{
		if (success && StoreGui.instance != null)
		{
			InventoryManagement.Instance.RemoveItem(MerchantPanel.GetCoinsName(), price);
			MerchantPanel.RefreshCurrenciesSoon();
			if (StoreGui.instance.m_trader != null)
			{
				StoreGui.instance.m_trader.OnBought(new Trader.TradeItem
				{
					m_price = 0
				});
			}
			Player localPlayer = Player.m_localPlayer;
			if (localPlayer != null)
			{
				StoreGui.instance.m_buyEffects?.Create(localPlayer.transform.position, Quaternion.identity);
			}
			if (_merchantPanel != null)
			{
				RefreshItems(_merchantPanel.GetPlayerCurrencies());
			}
		}
		EndAction();
	}

	public override void RefreshItems(Currencies currencies)
	{
		List<TreasureMapItemInfo> treasureMaps = AdventureDataManager.TreasureMaps.GetTreasureMaps();
		_currentInterval = AdventureDataManager.TreasureMaps.GetCurrentInterval();
		DestroyAllListElementsInList();
		for (int i = 0; i < treasureMaps.Count; i++)
		{
			TreasureMapItemInfo itemInfo = treasureMaps[i];
			TreasureMapListElement treasureMapListElement = Object.Instantiate(ElementPrefab, List);
			treasureMapListElement.gameObject.SetActive(value: true);
			treasureMapListElement.SetItem(itemInfo, currencies.Coins);
			int i2 = i;
			treasureMapListElement.OnSelected += (TreasureMapItemInfo x) =>
			{
				OnItemSelected(i2);
			};
			treasureMapListElement.SetSelected(i2 == _selectedItemIndex);
		}
	}

	public override void UpdateRefreshTime()
	{
		UpdateRefreshTime(AdventureDataManager.TreasureMaps.GetSecondsUntilRefresh());
	}
}
