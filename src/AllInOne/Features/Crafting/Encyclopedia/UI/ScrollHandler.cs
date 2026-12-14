using UnityEngine;
using UnityEngine.EventSystems;

namespace VNEI.UI;

public class ScrollHandler : MonoBehaviour, IScrollHandler, IEventSystemHandler
{
	public SearchUI searchUi;

	public void OnScroll(PointerEventData eventData)
	{
		if (searchUi.gameObject.activeSelf)
		{
			float f = ((!Plugin.normalizeScroll.Value) ? eventData.scrollDelta.y : eventData.scrollDelta.normalized.y);
			int num = -Mathf.RoundToInt(f);
			num *= ((!Plugin.invertScroll.Value) ? 1 : (-1));
			if (num != 0)
			{
				searchUi.SwitchPage(num);
			}
		}
	}
}
