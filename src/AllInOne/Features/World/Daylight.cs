// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

internal static class Daylight
{
	private const float Vanilla = 70f;

	internal static bool Active
	{
		get
		{
			if (AllInOnePlugin.DaylightPercent != null)
			{
				return Mathf.Abs(AllInOnePlugin.DaylightPercent.Value - 70f) > 0.01f;
			}
			return false;
		}
	}

	internal static float Dawn()
	{
		if (!Active)
		{
			return 0.15f;
		}
		float num = Mathf.Clamp(AllInOnePlugin.DaylightPercent.Value, 30f, 90f);
		return (1f - num / 100f) * 0.5f;
	}

	internal static IEnumerable<CodeInstruction> ReplaceMorning(IEnumerable<CodeInstruction> code, string where)
	{
		int n = 0;
		foreach (CodeInstruction item in code)
		{
			if (item.opcode == OpCodes.Ldc_R4 && item.operand is float && Mathf.Approximately((float)item.operand, 0.15f))
			{
				n++;
				yield return new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(Daylight), "Dawn")).MoveLabelsFrom(item);
			}
			else
			{
				yield return item;
			}
		}
		if (n != 1)
		{
			AllInOnePlugin.Log.LogWarning("Daylight: expected one dawn value in " + where + ", found " + n);
		}
	}
}

[HarmonyPatch(typeof(EnvMan), "RescaleDayFraction")]
internal static class Patch_EnvMan_RescaleDayFraction
{
	private static bool Prefix(float fraction, ref float __result)
	{
		if (!Daylight.Active)
		{
			return true;
		}
		float num = Daylight.Dawn();
		float num2 = 1f - num;
		if (fraction >= num && fraction <= num2)
		{
			__result = 0.25f + (fraction - num) / (num2 - num) * 0.5f;
		}
		else if (fraction < 0.5f)
		{
			__result = fraction / num * 0.25f;
		}
		else
		{
			__result = 0.75f + (fraction - num2) / num * 0.25f;
		}
		return false;
	}
}

[HarmonyPatch(typeof(EnvMan), "GetMorningStartSec")]
internal static class Patch_EnvMan_GetMorningStartSec
{
	private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> code)
	{
		return Daylight.ReplaceMorning(code, "GetMorningStartSec");
	}
}

[HarmonyPatch(typeof(EnvMan), "SkipToMorning")]
internal static class Patch_EnvMan_SkipToMorning
{
	private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> code)
	{
		return Daylight.ReplaceMorning(code, "SkipToMorning");
	}
}

[HarmonyPatch(typeof(EnvMan), "FixedUpdate")]
internal static class Patch_EnvMan_FixedUpdate_FreezeTime
{
	private static bool _applied;

	private static void Prefix(EnvMan __instance)
	{
		if (AllInOnePlugin.FreezeTime != null && AllInOnePlugin.FreezeTime.Value && AllInOnePlugin.FreezeTimeHour != null)
		{
			float num = Mathf.Clamp(AllInOnePlugin.FreezeTimeHour.Value, 0f, 24f);
			__instance.m_debugTimeOfDay = true;
			__instance.m_debugTime = Mathf.Repeat(num / 24f, 1f);
			_applied = true;
		}
		else if (_applied)
		{
			__instance.m_debugTimeOfDay = false;
			_applied = false;
		}
	}
}
