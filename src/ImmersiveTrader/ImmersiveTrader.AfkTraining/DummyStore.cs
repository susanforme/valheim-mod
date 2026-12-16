using System.Globalization;
using HypnoCode.Dummy;
using UnityEngine;

namespace ImmersiveTrader.AfkTraining;

internal static class DummyStore
{
	private const string Key = "it_afk_minutes";

	internal static float Get()
	{
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null || localPlayer.m_customData == null)
		{
			return 0f;
		}
		if (!localPlayer.m_customData.TryGetValue("it_afk_minutes", out var value) || !float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var result))
		{
			return 0f;
		}
		return result;
	}

	internal static void Set(float minutes)
	{
		Player localPlayer = Player.m_localPlayer;
		if (!(localPlayer == null) && localPlayer.m_customData != null)
		{
			localPlayer.m_customData["it_afk_minutes"] = Mathf.Clamp(minutes, 0f, TrainingItems.Capacity).ToString("0.###", CultureInfo.InvariantCulture);
		}
	}
}
