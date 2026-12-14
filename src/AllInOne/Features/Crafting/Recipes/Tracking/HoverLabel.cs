// Adapted from KadrioS RecipePinner 1.7.0. See Modules.md for provenance.
using UnityEngine;
using UnityEngine.EventSystems;

namespace AllInOne.RecipePins;

internal class HoverLabel : MonoBehaviour, IPointerEnterHandler, IEventSystemHandler, IPointerExitHandler
{
	public GameObject Label;

	public void OnPointerEnter(PointerEventData eventData)
	{
		if (Label != null)
		{
			Label.SetActive(value: true);
		}
	}

	public void OnPointerExit(PointerEventData eventData)
	{
		if (Label != null)
		{
			Label.SetActive(value: false);
		}
	}

	private void OnDisable()
	{
		if (Label != null)
		{
			Label.SetActive(value: false);
		}
	}
}
