using HarmonyLib;

namespace ImmersiveTrader.Weapons;

[HarmonyPatch(typeof(Player), "Awake")]
internal static class StormSwingAimPatch
{
	private static void Postfix(Player __instance)
	{
		if (__instance != null && __instance.GetComponent<StormSwingAim>() == null)
		{
			__instance.gameObject.AddComponent<StormSwingAim>();
		}
	}
}
