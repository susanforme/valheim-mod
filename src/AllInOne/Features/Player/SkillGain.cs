// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using UnityEngine;

namespace AllInOne;

internal static class SkillGain
{
	private static float _vanillaRate = 1f;

	private static bool _captured;

	internal static void CaptureVanillaRate()
	{
		_vanillaRate = Game.m_skillGainRate;
		_captured = true;
	}

	internal static void Enforce()
	{
		if (!_captured)
		{
			CaptureVanillaRate();
		}
		float value = AllInOnePlugin.SkillGainRate.Value;
		float num = _vanillaRate * value;
		if (!Mathf.Approximately(Game.m_skillGainRate, num))
		{
			Game.m_skillGainRate = num;
		}
	}
}
