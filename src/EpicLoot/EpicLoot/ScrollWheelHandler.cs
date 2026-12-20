using UnityEngine;
using UnityEngine.UI;

namespace EpicLoot;

public class ScrollWheelHandler : MonoBehaviour
{
	private ScrollRect _scrollRect;

	public void Awake()
	{
		_scrollRect = GetComponent<ScrollRect>();
		if (_scrollRect == null)
		{
			EpicLoot.LogWarning("ScrollWheelHandler: No ScrollRect found on " + gameObject.name);
		}
		else
		{
			_scrollRect.verticalNormalizedPosition = 1f;
		}
	}

	public void Update()
	{
		if (gameObject.activeInHierarchy && !(_scrollRect == null))
		{
			if (ZInput.IsGamepadActive() && TooltipBoxPatches.IsInventoryTooltip(UITooltip.m_current))
			{
				GamepadScroll.ApplyRightStickY(_scrollRect);
			}
			float axis = Input.GetAxis("Mouse ScrollWheel");
			if (Mathf.Abs(axis) > float.Epsilon)
			{
				float value = _scrollRect.verticalNormalizedPosition + axis * 0.7f;
				_scrollRect.verticalNormalizedPosition = Mathf.Clamp01(value);
			}
		}
	}
}
