using HarmonyLib;

namespace ImmersiveTrader.Quests.StoneBeasts;

[HarmonyPatch(typeof(Humanoid), "GiveDefaultItems")]
internal static class StoneGiveItemsPatch
{
	private static void Prefix(Humanoid __instance)
	{
		if (__instance.GetComponent<RnrStoneCreature>() != null)
		{
			StoneKit.RegisterItems(ObjectDB.instance);
		}
	}
}
