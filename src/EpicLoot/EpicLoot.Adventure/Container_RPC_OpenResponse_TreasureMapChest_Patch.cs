using HarmonyLib;

namespace EpicLoot.Adventure;

[HarmonyPatch(typeof(Container), "RPC_OpenResponse")]
public static class Container_RPC_OpenResponse_TreasureMapChest_Patch
{
	[HarmonyPriority(0)]
	public static bool Prefix(Container __instance, bool granted)
	{
		Player localPlayer = Player.m_localPlayer;
		if (!granted || localPlayer == null || !TreasureMapChest.IsLockedFor(__instance, localPlayer.GetPlayerID()))
		{
			return true;
		}
		localPlayer.Message(MessageHud.MessageType.Center, "$msg_cantopen");
		return false;
	}
}
