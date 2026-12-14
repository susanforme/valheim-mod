// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using HarmonyLib;

namespace AllInOne;

[HarmonyPatch(typeof(WearNTear), "UpdateWear")]
internal static class Patch_WearNTear_UpdateWear_NoRain
{
	private static AccessTools.FieldRef<WearNTear, float> _rainTimer;

	private static void Prefix(WearNTear __instance, float time)
	{
		if (AllInOnePlugin.NoRainDamage != null && AllInOnePlugin.NoRainDamage.Value)
		{
			if (_rainTimer == null)
			{
				_rainTimer = AccessTools.FieldRefAccess<WearNTear, float>("m_rainTimer");
			}
			_rainTimer(__instance) = time;
		}
	}
}
