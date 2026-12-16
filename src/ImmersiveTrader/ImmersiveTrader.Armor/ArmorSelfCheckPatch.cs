using HarmonyLib;

namespace ImmersiveTrader.Armor;

[HarmonyPatch(typeof(ZNetScene), "Awake")]
internal static class ArmorSelfCheckPatch
{
	private static void Postfix(ZNetScene __instance)
	{
		ArmorSelfCheck.Forget();
		if (__instance != null)
		{
			__instance.StartCoroutine(ArmorSelfCheck.After(20f));
		}
	}
}
