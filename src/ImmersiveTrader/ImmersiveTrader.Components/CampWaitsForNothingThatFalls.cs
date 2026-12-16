using HarmonyLib;

namespace ImmersiveTrader.Components;

[HarmonyPatch(typeof(ZNetScene), "AddInstance")]
internal static class CampWaitsForNothingThatFalls
{
	private static void Postfix(ZNetView nview)
	{
		if (nview != null)
		{
			TraderCampBlueprint.Appeared(nview);
		}
	}
}
