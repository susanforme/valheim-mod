using UnityEngine;
using UnityEngine.EventSystems;

namespace HypnoCode.Pack;

internal sealed class PackRightClick : MonoBehaviour, IPointerClickHandler, IEventSystemHandler
{
	internal PackAction Action;

	public void OnPointerClick(PointerEventData click)
	{
		if (click.button == PointerEventData.InputButton.Right && Player.m_localPlayer != null)
		{
			PackBar.Do(Player.m_localPlayer, Action);
		}
	}
}
