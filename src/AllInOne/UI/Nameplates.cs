// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using HarmonyLib;

namespace AllInOne;

internal static class Nameplates
{
	internal static bool Enabled
	{
		get
		{
			if (AllInOnePlugin.PlayerNameplateDistance != null)
			{
				return AllInOnePlugin.PlayerNameplateDistance.Value > 10f;
			}
			return false;
		}
	}
}

[HarmonyPatch(typeof(EnemyHud), "TestShow")]
internal static class Patch_EnemyHud_TestShow
{
	private static void Prefix(EnemyHud __instance, Character c, out float __state)
	{
		__state = -1f;
		if (Nameplates.Enabled && !(c == null) && c.IsPlayer() && !c.IsBoss())
		{
			__state = __instance.m_maxShowDistance;
			__instance.m_maxShowDistance = AllInOnePlugin.PlayerNameplateDistance.Value;
		}
	}

	private static void Postfix(EnemyHud __instance, float __state)
	{
		if (!(__state < 0f))
		{
			__instance.m_maxShowDistance = __state;
		}
	}
}
