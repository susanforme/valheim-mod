using HarmonyLib;

namespace ImmersiveTrader.Roots;

[HarmonyPatch(typeof(Player), "CanEat")]
internal static class CanEatPatch
{
	private static bool Prefix(Player __instance, ItemDrop.ItemData __0, bool __1, ref bool __result)
	{
		Player.Food food = RootsModule.Twin(__instance, __0);
		if (food == null)
		{
			return true;
		}
		if (food.CanEatAgain())
		{
			__result = true;
			return false;
		}
		if (__1)
		{
			__instance.Message(MessageHud.MessageType.Center, Localization.instance.Localize("$msg_nomore", __0.m_shared.m_name));
		}
		__result = false;
		return false;
	}
}
