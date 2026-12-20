using UnityEngine;
using UnityEngine.EventSystems;

namespace EpicLoot_UnityLib;

public class EffectRowFocus : MonoBehaviour, IPointerEnterHandler, IEventSystemHandler, IPointerExitHandler
{
	public GameObject Glow;

	public bool Hovered { get; private set; }

	public void SetGlow(bool on)
	{
		if (Glow != null && Glow.activeSelf != on)
		{
			Glow.SetActive(on);
		}
	}

	public void OnPointerEnter(PointerEventData eventData)
	{
		Hovered = true;
	}

	public void OnPointerExit(PointerEventData eventData)
	{
		Hovered = false;
	}
}
