// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using UnityEngine;

namespace AllInOne;

internal static class UiScale
{
	private static Matrix4x4 _saved;

	private static bool _active;

	private static float _cached = 1f;

	private static int _frame = -1;

	internal static float Current
	{
		get
		{
			if (_frame != Time.frameCount)
			{
				_frame = Time.frameCount;
				if (!Input.GetMouseButton(0))
				{
					_cached = Compute();
				}
			}
			return _cached;
		}
	}

	internal static float Width => (float)Screen.width / Current;

	internal static float Height => (float)Screen.height / Current;

	private static float Compute()
	{
		float num = ((AllInOnePlugin.UiScalePercent != null) ? AllInOnePlugin.UiScalePercent.Value : 100f);
		float num2 = 1f;
		if (AllInOnePlugin.UiAutoScale == null || AllInOnePlugin.UiAutoScale.Value)
		{
			num2 = Mathf.Max(1f, (float)Screen.height / 1080f);
		}
		return Mathf.Clamp(num2 * num / 100f, 0.5f, 4f);
	}

	internal static Vector2 Pointer()
	{
		Vector3 pointerPosition = ZInput.pointerPosition;
		float current = Current;
		return new Vector2(pointerPosition.x / current, ((float)Screen.height - pointerPosition.y) / current);
	}

	internal static void Begin()
	{
		_saved = GUI.matrix;
		float current = Current;
		_active = Mathf.Abs(current - 1f) > 0.001f;
		if (_active)
		{
			GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(current, current, 1f));
		}
	}

	internal static void End()
	{
		if (_active)
		{
			GUI.matrix = _saved;
		}
		_active = false;
	}
}
