using System;
using HarmonyLib;

namespace ImmersiveTrader.AfkTraining;

[HarmonyPatch(typeof(MonsterAI), "UpdateAI")]
internal static class DummyAiScopePatch
{
	private static void Prefix(MonsterAI __instance)
	{
		DummyAreas.InDummyAi = DummyAreas.IsDummy(__instance);
	}

	private static void Postfix()
	{
		DummyAreas.InDummyAi = false;
	}

	private static Exception Finalizer(Exception __exception)
	{
		DummyAreas.InDummyAi = false;
		return __exception;
	}
}
