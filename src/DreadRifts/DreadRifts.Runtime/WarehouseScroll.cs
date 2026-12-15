using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace DreadRifts.Runtime;

internal sealed class WarehouseScroll : MonoBehaviour, IScrollHandler, IEventSystemHandler
{
	public Action<int> Change;
	public void OnScroll(PointerEventData e)
	{
		if (e.scrollDelta.y != 0f)
		{
			Change?.Invoke((e.scrollDelta.y < 0f) ? 1 : (-1));
		}
	}
}
