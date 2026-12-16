using HarmonyLib;

namespace ImmersiveTrader;

[HarmonyPatch(typeof(Room), "Awake")]
internal static class AliveRooms
{
	private static void Postfix(Room __instance)
	{
		Alive<Room>.Add(__instance);
	}
}
