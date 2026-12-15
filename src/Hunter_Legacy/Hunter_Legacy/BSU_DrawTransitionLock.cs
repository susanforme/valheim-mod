using System;

namespace Hunter_Legacy;

internal static class BSU_DrawTransitionLock
{
	private static int _playerInstanceId;
	private static string _prefabName = "";
	private static bool _pending;
	public static void MarkSecondaryStarted(Humanoid h, string prefabName)
	{
		if (!(h == null))
		{
			_playerInstanceId = h.GetInstanceID();
			_prefabName = prefabName ?? "";
			_pending = true;
		}
	}

	public static bool IsPending(Humanoid h, string prefabName)
	{
		if (!_pending || h == null)
		{
			return false;
		}
		if (_playerInstanceId != h.GetInstanceID())
		{
			return false;
		}
		return string.Equals(_prefabName, prefabName ?? "", StringComparison.Ordinal);
	}

	public static void Clear(Humanoid h = null)
	{
		if (!(h != null) || !_pending || _playerInstanceId == h.GetInstanceID())
		{
			_playerInstanceId = 0;
			_prefabName = "";
			_pending = false;
		}
	}
}
