// Adapted from KadrioS RecipePinner 1.7.0. See Modules.md for provenance.
using UnityEngine;
using UnityEngine.UI;

namespace AllInOne.RecipePins;

internal class ScrollbarViewportFitter : MonoBehaviour
{
	public Scrollbar VerticalScrollbar;

	public RectTransform Viewport;

	public float ScrollbarWidth = 10f;

	private bool _lastVisible;

	private void LateUpdate()
	{
		if (!(VerticalScrollbar == null) && !(Viewport == null))
		{
			bool flag = VerticalScrollbar.gameObject.activeInHierarchy && VerticalScrollbar.size < 0.999f;
			if (flag != _lastVisible)
			{
				_lastVisible = flag;
				Vector2 offsetMax = Viewport.offsetMax;
				offsetMax.x = (flag ? (0f - ScrollbarWidth) : 0f);
				Viewport.offsetMax = offsetMax;
			}
		}
	}
}
