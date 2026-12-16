using HarmonyLib;

namespace ImmersiveTrader.Roots;

[HarmonyPatch(typeof(Player), "EatFood")]
internal static class EatFoodPatch
{
	private static void Prefix(Player __instance, ItemDrop.ItemData __0)
	{
		Player.Food food = RootsModule.Twin(__instance, __0);
		if (food != null && food.CanEatAgain())
		{
			__instance.GetFoods().Remove(food);
		}
	}
}
