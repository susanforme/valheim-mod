using UnityEngine.UI;

namespace EpicLoot.Adventure;

public interface IMerchantPanelListElement
{
	void SetSelected(bool selected);

	Button GetButton();
}
