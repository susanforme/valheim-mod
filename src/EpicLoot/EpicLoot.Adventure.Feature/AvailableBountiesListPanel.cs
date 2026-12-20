using System.Collections.Generic;
using EpicLoot.Config;
using UnityEngine;
using UnityEngine.UI;

namespace EpicLoot.Adventure.Feature;

public class AvailableBountiesListPanel : MerchantListPanel<BountyListElement>
{
	private readonly MerchantPanel _merchantPanel;

	public AvailableBountiesListPanel(MerchantPanel merchantPanel, BountyListElement elementPrefab)
		: base(merchantPanel.transform.Find("Bounties/AvailableBountiesPanel/ItemList") as RectTransform, merchantPanel.transform.Find("Bounties/AvailableLabel"), elementPrefab, merchantPanel.transform.Find("Bounties/AcceptBountyButton").GetComponent<Button>(), merchantPanel.transform.Find("Bounties/TimeLeft").GetComponent<Text>())
	{
		_merchantPanel = merchantPanel;
	}

	public override bool NeedsRefresh()
	{
		return _currentInterval != AdventureDataManager.Bounties.GetCurrentInterval();
	}

	public override void RefreshButton(Currencies playerCurrencies)
	{
		BountyListElement selectedItem = GetSelectedItem();
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null)
		{
			MainButton.interactable = false;
			return;
		}
		int count = localPlayer.GetAdventureSaveData().GetInProgressBounties().Count;
		bool flag = !ELConfig.EnableLimitedBountiesInProgress.Value || count < ELConfig.MaxInProgressBounties.Value;
		MerchantPanel.SetAcceptBountyLabel(Localization.instance.Localize((!flag) ? $"$mod_epicloot_merchant_max_bounties ({ELConfig.MaxInProgressBounties.Value})" : "$mod_epicloot_merchant_acceptbounty"));
		MainButton.interactable = (selectedItem != null && selectedItem.CanAccept) & flag;
	}

	protected override void OnMainButtonClicked()
	{
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null)
		{
			return;
		}
		BountyListElement selectedItem = GetSelectedItem();
		if (selectedItem == null || selectedItem.BountyInfo.State != BountyState.Available || !TryBeginAction())
		{
			return;
		}
		EpicLoot.Log("Trying to accept bounty...");
		AdventureCacheDriver.Run(AdventureDataManager.Bounties.AcceptBounty(localPlayer, selectedItem.BountyInfo, (bool success, Vector3 position) =>
		{
			if (success && StoreGui.instance != null && _merchantPanel != null)
			{
				RefreshItems(_merchantPanel.GetPlayerCurrencies());
				if (StoreGui.instance.m_trader != null)
				{
					StoreGui.instance.m_trader.OnBought(new Trader.TradeItem
					{
						m_price = 0
					});
				}
				Player localPlayer2 = Player.m_localPlayer;
				if (localPlayer2 != null)
				{
					StoreGui.instance.m_buyEffects?.Create(localPlayer2.transform.position, Quaternion.identity);
				}
			}
			EndAction();
			EpicLoot.Log($"Done trying to accept bounty. Success: {success}");
		}));
	}

	public override void RefreshItems(Currencies currencies)
	{
		List<BountyInfo> availableBounties = AdventureDataManager.Bounties.GetAvailableBounties();
		_currentInterval = AdventureDataManager.Bounties.GetCurrentInterval();
		DestroyAllListElementsInList();
		for (int i = 0; i < availableBounties.Count; i++)
		{
			BountyInfo item = availableBounties[i];
			BountyListElement bountyListElement = Object.Instantiate(ElementPrefab, List);
			bountyListElement.gameObject.SetActive(value: true);
			bountyListElement.SetItem(item);
			int i2 = i;
			bountyListElement.OnSelected += (BountyInfo x) =>
			{
				OnItemSelected(i2);
			};
			bountyListElement.SetSelected(i2 == _selectedItemIndex);
		}
	}

	public override void UpdateRefreshTime()
	{
		UpdateRefreshTime(AdventureDataManager.Bounties.GetSecondsUntilRefresh());
	}
}
