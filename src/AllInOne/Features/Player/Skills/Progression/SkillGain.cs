// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using UnityEngine;

namespace AllInOne;

internal static class SkillGain
{
	private static float _appliedRate;

	private static float _vanillaRate = 1f;

	private static bool _captured;

	internal static void Reset()
	{
		if (_captured && Mathf.Approximately(Game.m_skillGainRate, _appliedRate))
			Game.m_skillGainRate = _vanillaRate;
		_captured = false;
	}

	internal static void CaptureVanillaRate()
	{
		_vanillaRate = Game.m_skillGainRate;
		_captured = true;
	}

	internal static void Enforce()
	{
		if (!Settings.Ready) return;
		if (!_captured)
		{
			CaptureVanillaRate();
		}
		float value = AllInOnePlugin.SkillGainRate.Value;
		if (float.IsNaN(value) || float.IsInfinity(value)) return;
		float num = _vanillaRate * Mathf.Clamp(value, .1f, 20f);
		if (float.IsNaN(num) || float.IsInfinity(num)) return;
		_appliedRate = num;
		if (!Mathf.Approximately(Game.m_skillGainRate, num))
		{
			Game.m_skillGainRate = num;
		}
	}
}
