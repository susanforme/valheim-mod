using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace EpicLoot.Adventure.Feature;

public class ClaimableBountiesListPanel : MerchantListPanel<BountyListElement>
{
	private readonly MerchantPanel _merchantPanel;

	public Button AbandonButton;

	public Image AbandonButtonIcon;

	public ClaimableBountiesListPanel(MerchantPanel merchantPanel, BountyListElement elementPrefab)
		: base(merchantPanel.transform.Find("Bounties/ClaimableBountiesPanel/ItemList") as RectTransform, merchantPanel.transform.Find("Bounties/ClaimLabel"), elementPrefab, merchantPanel.transform.Find("Bounties/ClaimBountyButton").GetComponent<Button>(), (Text)null)
	{
		_merchantPanel = merchantPanel;
		AbandonButton = merchantPanel.transform.Find("Bounties/AbandonBountyButton").GetComponent<Button>();
		AbandonButton.onClick.AddListener(OnAbandonButtonClicked);
		AbandonButtonIcon = AbandonButton.transform.Find("Icon").GetComponent<Image>();
	}

	public override Button GetSecondaryButton()
	{
		return AbandonButton;
	}

	public override bool NeedsRefresh()
	{
		return _currentInterval != AdventureDataManager.Bounties.GetCurrentInterval();
	}

	public override void RefreshButton(Currencies playerCurrencies)
	{
		BountyListElement selectedItem = GetSelectedItem();
		MainButton.interactable = selectedItem != null && selectedItem.CanClaim;
		UITooltip component = MainButton.GetComponent<UITooltip>();
		if (component != null)
		{
			component.m_text = "";
			if (selectedItem != null && !selectedItem.CanClaim)
			{
				component.m_text = "$mod_epicloot_bounties_notcompletetooltip";
			}
		}
		bool flag = selectedItem != null && selectedItem.BountyInfo.State == BountyState.InProgress;
		AbandonButton.interactable = flag;
		AbandonButtonIcon.color = (flag ? Color.red : Color.grey);
	}

	protected override void OnMainButtonClicked()
	{
		Player localPlayer = Player.m_localPlayer;
		if (!(localPlayer == null))
		{
			BountyListElement selectedItem = GetSelectedItem();
			if (selectedItem != null && selectedItem.BountyInfo.State == BountyState.Complete)
			{
				AdventureDataManager.Bounties.ClaimBountyReward(selectedItem.BountyInfo);
				_merchantPanel.RefreshAll();
				StoreGui.instance.m_trader.OnBought(new Trader.TradeItem
				{
					m_price = 0
				});
				StoreGui.instance.m_buyEffects.Create(localPlayer.transform.position, Quaternion.identity);
			}
		}
	}

	private void OnAbandonButtonClicked()
	{
		if (!(Player.m_localPlayer == null))
		{
			BountyListElement selectedItem = GetSelectedItem();
			if (selectedItem != null && selectedItem.BountyInfo.State == BountyState.InProgress)
			{
				_merchantPanel.AbandonBountyDialog.Show(selectedItem.BountyInfo);
			}
		}
	}

	public override void RefreshItems(Currencies currencies)
	{
		List<BountyInfo> claimableBounties = AdventureDataManager.Bounties.GetClaimableBounties();
		_currentInterval = AdventureDataManager.Bounties.GetCurrentInterval();
		DestroyAllListElementsInList();
		for (int i = 0; i < claimableBounties.Count; i++)
		{
			BountyInfo item = claimableBounties[i];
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
	}
}
