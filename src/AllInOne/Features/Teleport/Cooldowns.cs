// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System.Globalization;
using UnityEngine;

namespace AllInOne;

internal static class Cooldowns
{
	private static double Now
	{
		get
		{
			if (!(ZNet.instance != null))
			{
				return Time.time;
			}
			return ZNet.instance.GetTimeSeconds();
		}
	}

	internal static float Remaining(string key, float cooldown)
	{
		if (cooldown <= 0f)
		{
			return 0f;
		}
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null)
		{
			return 0f;
		}
		if (!localPlayer.m_customData.TryGetValue(key, out var value) || !double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var result))
		{
			return 0f;
		}
		double num = Now - result;
		if (num < 0.0)
		{
			return 0f;
		}
		return Mathf.Max(0f, (float)((double)cooldown - num));
	}

	internal static void MarkUsed(string key)
	{
		Player localPlayer = Player.m_localPlayer;
		if (!(localPlayer == null))
		{
			localPlayer.m_customData[key] = Now.ToString("R", CultureInfo.InvariantCulture);
		}
	}

	internal static string Message(float remaining)
	{
		return Loc.F("available_in_time", "Available in {0}", StationTimers.Format(remaining));
	}
}
