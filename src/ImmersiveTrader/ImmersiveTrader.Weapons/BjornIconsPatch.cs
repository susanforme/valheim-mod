using HarmonyLib;

namespace ImmersiveTrader.Weapons;

[HarmonyPatch(typeof(Player), "Start")]
internal static class BjornIconsPatch
{
	private static void Postfix()
	{
		BjornIcons.Make();
	}
}
