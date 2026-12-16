using HarmonyLib;
using HypnoCode.Sea;

namespace ImmersiveTrader.Quests;

[HarmonyPatch(typeof(SeaEventServer), "Room")]
internal static class WaterSpotsRoom
{
	internal static SeaDen Den;

	private static void Postfix(SeaDen den)
	{
		Den = den;
	}
}
