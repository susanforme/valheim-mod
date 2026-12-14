// Adapted from KadrioS RecipePinner 1.7.0. See Modules.md for provenance.
using UnityEngine;
using UnityEngine.UI;

namespace AllInOne.RecipePins;

internal class ResourceSlotUI : MonoBehaviour
{
	public Image ResIcon;

	public Text ResName;

	public Text ResAmount;

	public void SetActive(bool active)
	{
		base.gameObject.SetActive(active);
	}

	public void UpdateResource(PinnedResData res)
	{
		if (ResIcon != null)
		{
			ResIcon.sprite = res.Icon;
		}
		if (ResName != null)
		{
			ResName.text = res.CachedName;
		}
		if (ResAmount != null)
		{
			ResAmount.text = res.CachedAmountString ?? "";
		}
		if (PinModule.FontSizeMaterials != null)
		{
			int value = PinModule.FontSizeMaterials.Value;
			if (ResName != null)
			{
				ResName.fontSize = value;
			}
			if (ResAmount != null)
			{
				ResAmount.fontSize = value;
			}
		}
	}
}
