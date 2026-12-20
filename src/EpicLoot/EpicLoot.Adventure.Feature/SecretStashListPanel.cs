using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace EpicLoot.Adventure.Feature;

public class SecretStashListPanel : MerchantListPanel<BuyListElement>
{
	private readonly MerchantPanel _merchantPanel;

	public SecretStashListPanel(MerchantPanel merchantPanel, BuyListElement elementPrefab)
		: base(merchantPanel.transform.Find("SecretStash/Panel/ItemList") as RectTransform, merchantPanel.transform.Find("SecretStash/Title"), elementPrefab, merchantPanel.transform.Find("SecretStash/SecretStashBuyButton").GetComponent<Button>(), merchantPanel.transform.Find("SecretStash/TimeLeft").GetComponent<Text>())
	{
		_merchantPanel = merchantPanel;
	}

	public override bool NeedsRefresh()
	{
		return _currentInterval != AdventureDataManager.SecretStash.GetCurrentInterval();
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
		UpdateRefreshTime(AdventureDataManager.SecretStash.GetSecondsUntilRefresh());
	}

	public override void RefreshItems(Currencies currencies)
	{
		List<SecretStashItemInfo> secretStashItems = AdventureDataManager.SecretStash.GetSecretStashItems();
		List<SecretStashItemInfo> forestTokenItems = AdventureDataManager.SecretStash.GetForestTokenItems();
		List<SecretStashItemInfo> list = secretStashItems.Concat(forestTokenItems).ToList();
		_currentInterval = AdventureDataManager.SecretStash.GetCurrentInterval();
		DestroyAllListElementsInList();
		for (int i = 0; i < list.Count; i++)
		{
			SecretStashItemInfo itemInfo = list[i];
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
		if (localPlayer != null && selectedItem != null)
		{
			_merchantPanel.BuyItem(localPlayer, selectedItem);
		}
	}
}
