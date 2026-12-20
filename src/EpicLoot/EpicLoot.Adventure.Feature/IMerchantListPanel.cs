using UnityEngine;
using UnityEngine.UI;

namespace EpicLoot.Adventure.Feature;

public interface IMerchantListPanel
{
	bool NeedsRefresh();

	void UpdateAffordability(Currencies currencies);

	void RefreshButton(Currencies playerCurrencies);

	void UpdateRefreshTime();

	void RefreshItems(Currencies currencies);

	Button GetMainButton();

	Button GetSecondaryButton();

	Transform GetHeader();

	int GetItemCount();

	int GetSelectedIndex();

	bool SelectIndex(int index);

	void ClearSelection();
}
