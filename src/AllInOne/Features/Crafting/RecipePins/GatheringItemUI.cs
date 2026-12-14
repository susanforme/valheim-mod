// Adapted from KadrioS RecipePinner 1.7.0. See Modules.md for provenance.
using UnityEngine;
using UnityEngine.UI;

namespace AllInOne.RecipePins;

internal class GatheringItemUI : MonoBehaviour
{
	public Image Icon;

	public Text AmountText;

	public int LastHave = int.MinValue;

	public int LastRequired = int.MinValue;

	public bool LastComplete;

	public bool LastInInventory;

	public bool IsOverflow;

	public int LastOverflow;

	public void SetActive(bool active)
	{
		base.gameObject.SetActive(active);
	}
}
