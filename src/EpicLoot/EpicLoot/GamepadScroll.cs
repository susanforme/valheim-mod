using System;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.UI;

namespace EpicLoot;

internal static class GamepadScroll
{
	private const float Deadzone = 0.5f;

	private const float Step = -0.1f;

	private const float PixelsPerSecond = 1000f;

	private static bool _stickReadUnavailable;

	public static void ApplyRightStickY(Scrollbar scrollbar)
	{
		if (!(scrollbar == null) && TryReadRightStickY(out var axis))
		{
			scrollbar.value = Mathf.Clamp01(scrollbar.value + axis * -0.1f);
		}
	}

	public static void ApplyRightStickY(ScrollRect scrollRect)
	{
		if (!(scrollRect == null) && !(scrollRect.content == null))
		{
			RectTransform rectTransform = ((scrollRect.viewport != null) ? scrollRect.viewport : ((RectTransform)scrollRect.transform));
			float num = scrollRect.content.rect.height - rectTransform.rect.height;
			if (!(num <= 0f) && TryReadRightStickY(out var axis))
			{
				float num2 = (0f - axis) * 1000f * Time.unscaledDeltaTime;
				scrollRect.verticalNormalizedPosition = Mathf.Clamp01(scrollRect.verticalNormalizedPosition + num2 / num);
			}
		}
	}

	private static bool TryReadRightStickY(out float axis)
	{
		axis = 0f;
		if (_stickReadUnavailable)
		{
			return false;
		}
		try
		{
			axis = ReadRightStickY();
		}
		catch (Exception ex)
		{
			_stickReadUnavailable = true;
			EpicLoot.LogWarningForce("Gamepad stick scrolling disabled: ZInput.GetJoyRightStickY() could not be called (" + ex.GetType().Name + ": " + ex.Message + "). EpicLoot needs a rebuild against the current Valheim version.");
			return false;
		}
		return Mathf.Abs(axis) > 0.5f;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static float ReadRightStickY()
	{
		return ZInput.GetJoyRightStickY();
	}
}
