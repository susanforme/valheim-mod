using HarmonyLib;

namespace ImmersiveTrader.AfkTraining;

[HarmonyPatch(typeof(ZNetScene), "OnDestroy")]
internal static class DummyUnregisterPatch
{
	private static void Prefix()
	{
		DummyPrefab.Release();
	}
}
