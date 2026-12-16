using HarmonyLib;

namespace ImmersiveTrader.Components;

[HarmonyPatch(typeof(ZNetScene), "AddInstance")]
internal static class GroundReseatObject
{
	private static void Postfix(ZDO zdo, ZNetView nview)
	{
		if (zdo != null && nview != null && !nview.TryGetComponent<Character>(out var _))
		{
			GroundReseat.Appeared(zdo.GetPosition());
		}
	}
}
